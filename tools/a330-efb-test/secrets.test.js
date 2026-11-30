'use strict';
// Fails when a fixture holds a credential: (a) a value left in a password field or a field the
// redaction lists in capture.js name, (b) a key-or-token-looking run, (c) an e-mail address.
// The detector is self-tested on inline HTML first, then scans every file in fixtures/.
const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const path = require('path');
const { JSDOM } = require('jsdom');
const { redactionLists } = require('./harness');

const LISTS = redactionLists();
const FIXTURES = path.join(__dirname, 'fixtures');

// (a) fields that must read REDACTED (or be empty)
function unredactedFields(html) {
  const doc = new JSDOM(html).window.document;
  const found = [];
  const seen = new Set();
  function check(el, why) {
    if (seen.has(el)) return;
    seen.add(el);
    const v = el.getAttribute('value') || (el.tagName === 'TEXTAREA' ? el.textContent : '');
    if (v !== '' && v !== 'REDACTED') found.push(why + ': ' + (el.id || el.tagName));
  }
  for (const el of doc.querySelectorAll('input, textarea')) {
    if (String(el.getAttribute('type') || '').toLowerCase() === 'password') check(el, 'password field');
    if (LISTS.ids.indexOf(el.id) >= 0) check(el, 'redacted id');
  }
  // Fail-safe rule: a typed field under #options is redacted unless KEEP_IDS names it.
  const TYPED = ['', 'text', 'password', 'number', 'email', 'search', 'tel', 'url'];
  for (const el of doc.querySelectorAll('#options input, #options textarea')) {
    const type = el.tagName === 'TEXTAREA' ? '' : String(el.getAttribute('type') || '').toLowerCase();
    const kept = LISTS.keepSections.some(sel => [...doc.querySelectorAll(sel)].some(s => s.contains(el)));
    if (TYPED.indexOf(type) >= 0 && LISTS.keep.indexOf(el.id) < 0 && !kept) check(el, 'typed field under #options');
  }
  for (const sel of LISTS.sections) {
    for (const sec of doc.querySelectorAll(sel)) {
      if (sec.matches('input, textarea')) check(sec, 'redacted section ' + sel);
      for (const el of sec.querySelectorAll('input, textarea')) check(el, 'redacted section ' + sel);
    }
  }
  return found;
}

// (b) A key or token: 20 or more letters and digits in one run, with at least 3 digits (a long
// camelCase id with one digit is a name, not a secret). Hyphens, underscores, commas, dots and
// spaces break a run, so Bootstrap/Tailwind class lists, data-rect numbers and kebab ids never
// count. data: URIs (inline images) are dropped first.
function tokenLike(html) {
  const text = html.replace(/data:[^"'\s)]*/g, '');
  const found = [];
  const re = /[A-Za-z0-9]{20,}/g;
  let m;
  while ((m = re.exec(text))) {
    const run = m[0];
    if (/[A-Za-z]/.test(run) && (run.match(/[0-9]/g) || []).length >= 3) found.push(run);
  }
  return found;
}

// (c) e-mail addresses
function emails(html) {
  return html.match(/[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}/g) || [];
}

test('the redaction lists are read from capture.js', () => {
  assert.ok(LISTS.ids.indexOf('simbrief_ident') >= 0);
  assert.ok(LISTS.ids.indexOf('simbrief') >= 0);
  assert.ok(LISTS.ids.indexOf('hoppie') >= 0);
  assert.ok(Array.isArray(LISTS.sections));
});

test('detector (a): finds a value in a redacted field or password field', () => {
  assert.strictEqual(unredactedFields('<input id="hoppie" value="abc">').length, 1);
  assert.strictEqual(unredactedFields('<input type="password" value="x">').length, 1);
  assert.strictEqual(unredactedFields('<textarea id="simbrief">code</textarea>').length, 1);
});

test('detector (a): finds a value in a typed #options field that KEEP_IDS does not name', () => {
  assert.strictEqual(unredactedFields('<div id="options"><input id="whatever" value="abc"></div>').length, 1);
  assert.strictEqual(unredactedFields('<div id="options"><textarea id="t">abc</textarea></div>').length, 1);
  assert.strictEqual(unredactedFields('<div id="options"><input type="email" value="x"></div>').length, 1);
});

test('detector (a): accepts #options fields that are redacted, kept, untyped-by-kind or outside #options', () => {
  assert.deepStrictEqual(unredactedFields('<div id="options"><input id="a" value="REDACTED"><input id="b"></div>'), []);
  assert.deepStrictEqual(unredactedFields('<div id="options"><input type="checkbox" value="on"><input type="range" value="7"></div>'), []);
  assert.deepStrictEqual(unredactedFields('<div id="x"><input id="whatever" value="abc"></div>'), []);
  LISTS.keep.push('kept');
  try { assert.deepStrictEqual(unredactedFields('<div id="options"><input id="kept" value="abc"></div>'), []); }
  finally { LISTS.keep.pop(); }
});

test('detector (a): KEEP_SECTIONS exempts only the fields inside it, and REDACT_IDS still wins', () => {
  const kept = '<div id="options"><div id="throttlePanel"><input type="number" value="12"></div></div>';
  assert.deepStrictEqual(unredactedFields(kept), []);
  assert.strictEqual(unredactedFields(kept + '<div id="options"><input id="other" value="abc"></div>').length, 1);
  assert.strictEqual(unredactedFields('<div id="options"><div id="throttlePanel"><input id="simbrief" value="abc"></div></div>').length, 1);
});

test('detector (a): accepts REDACTED, empty fields and ordinary fields', () => {
  assert.deepStrictEqual(unredactedFields('<input id="hoppie" value="REDACTED"><input type="password">'), []);
  assert.deepStrictEqual(unredactedFields('<input id="hoppie"><input id="other" value="12.5">'), []);
});

test('detector (a): checks the fields under every redaction section selector', () => {
  const saved = LISTS.sections.slice();
  LISTS.sections.push('#third');
  try {
    assert.strictEqual(unredactedFields('<div id="third"><input id="k" value="v"></div>').length, 1);
    assert.deepStrictEqual(unredactedFields('<div id="third"><input id="k" value="REDACTED"></div>'), []);
  } finally { LISTS.sections.length = 0; saved.forEach(s => LISTS.sections.push(s)); }
});

test('detector (b): finds a key or token', () => {
  assert.strictEqual(tokenLike('<input value="a1b2c3d4e5f6g7h8i9j0k1l2">').length, 1);
  assert.strictEqual(tokenLike('<p>sk9Zk3Qw8Lm2Xv7Rt4Yp6Bn1Hc</p>').length, 1);
});

test('detector (b): ignores ordinary fixture content', () => {
  const ordinary =
    '<div id="takeOffPerfViewerCardLeftColumn2" class="row col-md-6 flex-grow-1 [&>div]:bg-red-800/50 hover:bg-zinc-600 w-1/2" ' +
    'data-rect="1080,1920,1920,1080" data-simvars=\'{"A:COVER ON:0":1}\' id="flight-plan-row-12-departure-airport-input">' +
    'AbcdefghijklmnopqrstuvwxyzAbcdef <img src="data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="> 12345678901234567890123 </div>';
  assert.deepStrictEqual(tokenLike(ordinary), []);
});

test('detector (c): finds an e-mail address', () => {
  assert.deepStrictEqual(emails('<p>write to pilot.name+efb@example.co.uk now</p>'), ['pilot.name+efb@example.co.uk']);
});

test('detector (c): ignores things that only look like one', () => {
  assert.deepStrictEqual(emails('<style>@media (min-width:1px){a{}}</style><p>user@ host @home a@b</p>'), []);
});

// (d) A flight plan's route. The capture cuts the OFP's pre to its header, weights and fuel (the
// first OFP_MAX_LINES lines; keep it equal to OFP_MAX_LINES in capture.js), and a plan kept in a
// fixture must have its flight line redacted by hand: it starts with XXX0000.
const OFP_MAX_LINES = 53;
// The pre elements capture.js cuts (its cutPlan), every one of them and no other.
const OFP_PRES = '#OFPViewer pre, #ofp_viewer pre, #ofp pre';
function ofpProblems(html) {
  const doc = new JSDOM(html).window.document;
  const found = [];
  for (const pre of doc.querySelectorAll(OFP_PRES)) {
    const lines = pre.textContent.replace(/\n$/, '').split('\n');
    if (lines.length > OFP_MAX_LINES) found.push('OFP has ' + lines.length + ' lines');
    const flight = lines.map(l => l.trim()).find(l => l !== '' && !/^-+$/.test(l) && l !== '[ OFP ]');
    if (flight !== undefined && !flight.startsWith('XXX0000')) found.push('OFP flight line not redacted: ' + flight.slice(0, 12));
  }
  return found;
}

test('capture.js cuts the OFP at the same line count as the detector', () => {
  assert.ok(fs.readFileSync(path.join(__dirname, 'capture.js'), 'utf8').indexOf('var OFP_MAX_LINES = ' + OFP_MAX_LINES + ';') >= 0);
});

test('capture.js cuts the same pre elements as the detector reads', () => {
  assert.ok(fs.readFileSync(path.join(__dirname, 'capture.js'), 'utf8').indexOf("querySelectorAll('" + OFP_PRES + "')") >= 0);
});

test('detector (d): reads a plan under #OFPViewer, and a flight line set in by spaces', () => {
  const long = Array.from({ length: 54 }, () => 'x').join('\n');
  assert.strictEqual(ofpProblems('<div id="OFPViewer"><pre>XXX0000 DDDD-AAAA\n' + long + '</pre></div>').length, 1);
  assert.strictEqual(ofpProblems('<div id="OFPViewer"><pre>[ OFP ]\nABC1234   29NOV2026\n</pre></div>').length, 1);
  assert.strictEqual(ofpProblems('<div id="ofp"><pre>[ OFP ]\n   ABC1234   29NOV2026\n</pre></div>').length, 1);
  assert.deepStrictEqual(ofpProblems('<div id="ofp"><pre>[ OFP ]\n   XXX0000   29NOV2026\n</pre></div>'), []);
});

test('detector (d): finds a plan that is too long or whose flight line is not redacted', () => {
  const long = Array.from({ length: 54 }, () => 'x').join('\n');
  assert.strictEqual(ofpProblems('<div id="ofp"><pre>XXX0000 DDDD-AAAA\n' + long + '</pre></div>').length, 1);
  assert.strictEqual(ofpProblems('<div id="ofp_viewer"><pre>[ OFP ]\n------\nABC1234   29NOV2026\nrest</pre></div>').length, 1);
});

test('detector (d): accepts a short redacted plan, an empty OFP and other pre elements', () => {
  assert.deepStrictEqual(ofpProblems('<div id="ofp"><pre>[ OFP ]\n--------\nXXX0000   29NOV2026    DDDD-AAAA\nrest\n</pre></div>'), []);
  assert.deepStrictEqual(ofpProblems('<div id="ofp"><pre></pre></div><div id="ofp"></div>'), []);
  assert.deepStrictEqual(ofpProblems('<div id="other"><pre>ABC1234\n' + 'x\n'.repeat(80) + '</pre></div>'), []);
});

test('no fixture holds a credential', () => {
  const files = fs.readdirSync(FIXTURES).filter(f => f.endsWith('.html'));
  for (const f of files) {
    const html = fs.readFileSync(path.join(FIXTURES, f), 'utf8');
    assert.deepStrictEqual(unredactedFields(html), [], f + ': unredacted field');
    assert.deepStrictEqual(tokenLike(html), [], f + ': key or token');
    assert.deepStrictEqual(emails(html), [], f + ': e-mail address');
    assert.deepStrictEqual(ofpProblems(html), [], f + ': flight plan');
  }
});
