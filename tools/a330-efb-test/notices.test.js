'use strict';
// The tablet's notices (notie toasts appended to <body>), on every page: checklist point 6. Measured
// 2026-11-29 on the SimBrief download: "SimBrief Plan Requested" stayed about half a second and the
// error after it about 3.3 s, while BA's window polls every 600 ms (1500 ms when idle).
const test = require('node:test');
const assert = require('node:assert');
const { loadHtml } = require('./harness');

const PAGE = '<div id="iniEFB"><div id="renderer"><div class="visiblePage"><div id="dashboard">' +
  '<p>Flight Details</p></div></div></div></div>';
const BASE = ['heading|Dashboard', 'static|Flight Details'];

const tick = () => new Promise(resolve => setImmediate(resolve));
const scrape = h => {
  const r = JSON.parse(h.agent.scrape());
  assert.ok(r.ok && r.elements, 'a full scrape');
  return r.elements;
};
const lines = els => els.map(e => (e.kind || ('/' + e.controlType)) + '|' + e.text).join('\n');
const alertKeys = els => els.filter(e => e.kind === 'alert').map(e => e.key);

// A notice as notie draws it: appended straight to <body>, a fresh element for every appearance.
let seq = 0;
function showNotice(doc, text) {
  const n = doc.createElement('div');
  n.id = 'notie-synthetic-' + (++seq);
  n.className = 'notie-textbox notie-background-info notie-alert notie-container';
  n.setAttribute('data-vis', '1');
  const inner = doc.createElement('div');
  inner.className = 'notie-textbox-inner';
  inner.setAttribute('data-vis', '1');
  inner.textContent = text;
  n.appendChild(inner);
  doc.body.appendChild(n);
  return n;
}

function later(ms, fn) {
  const real = Date.now;
  Date.now = () => real() + ms;
  try { return fn(); } finally { Date.now = real; }
}

test('a_notice_shorter_than_a_poll_is_still_read', async () => {
  const h = loadHtml(PAGE, { autoVis: true });
  assert.strictEqual(lines(scrape(h)), BASE.join('\n'));

  const n = showNotice(h.document, 'SimBrief Plan Requested');   // shown and gone between two polls
  await tick();
  n.remove();
  await tick();

  const first = scrape(h);
  assert.strictEqual(lines(first), ['alert|SimBrief Plan Requested'].concat(BASE).join('\n'));
  const second = scrape(h);                                       // the next poll: the same one notice
  assert.strictEqual(lines(second), lines(first));
  assert.deepStrictEqual(alertKeys(second), alertKeys(first));

  assert.strictEqual(later(10000, () => lines(scrape(h))), BASE.join('\n'), 'let go a few seconds after it went');
});

// The scrape disconnects the observer while it reads, and disconnect() drops records not yet delivered.
test('a_notice_gone_before_the_observer_ran_is_still_read', () => {
  const h = loadHtml(PAGE, { autoVis: true });
  showNotice(h.document, 'SimBrief Plan Requested').remove();    // no tick: its record is still queued
  assert.strictEqual(lines(scrape(h)), ['alert|SimBrief Plan Requested'].concat(BASE).join('\n'));
});

test('a_notice_on_screen_is_listed_once', async () => {
  const h = loadHtml(PAGE, { autoVis: true });
  showNotice(h.document, 'GPU Removed');
  await tick();
  const els = scrape(h);
  assert.strictEqual(lines(els), ['alert|GPU Removed'].concat(BASE).join('\n'));
  assert.strictEqual(els[0].live, 'assertive');
});

test('the_same_notice_shown_again_is_read_again', async () => {
  const h = loadHtml(PAGE, { autoVis: true });
  const n = showNotice(h.document, 'GPU Removed');
  await tick();
  const first = alertKeys(scrape(h));
  n.remove();
  showNotice(h.document, 'GPU Removed');                         // a second appearance, same words
  await tick();
  const els = scrape(h);
  assert.strictEqual(lines(els), ['alert|GPU Removed'].concat(BASE).join('\n'));
  assert.strictEqual(alertKeys(els).length, 1);
  assert.notStrictEqual(alertKeys(els)[0], first[0], 'a new appearance is a new notice');
});

// While BA's window is hidden nothing scrapes, so a notice's gone time is never recorded and every notice
// seen meanwhile would be read at once on reopen. Each notice is stamped when the agent first sees it and
// let go once older than the hold plus the longest a notie toast stays up (measured about 3.3 s; the
// agent's NOTICE_HOLD_MS + NOTICE_SHOWN_MAX_MS), gone time seen or not; one still on screen stays.
function fakeClock(start) {
  const real = Date.now;
  const c = { now: start, restore: () => { Date.now = real; } };
  Date.now = () => c.now;
  return c;
}

test('notices_that_came_and_went_while_the_window_was_hidden_are_not_read_on_reopen', async () => {
  const t = fakeClock(5000000);
  try {
    const h = loadHtml(PAGE, { autoVis: true });
    assert.strictEqual(lines(scrape(h)), BASE.join('\n'));
    const a = showNotice(h.document, 'GPU Removed');              // the window hidden: no scrape from here
    await tick();
    t.now += 3000; a.remove(); await tick();
    const b = showNotice(h.document, 'GPU Available');
    await tick();
    t.now += 3000; b.remove(); await tick();
    t.now += 20000;                                                // the window shown again
    assert.strictEqual(lines(scrape(h)), BASE.join('\n'));
  } finally { t.restore(); }
});

test('a_notice_still_on_screen_stays_however_long_it_has_been_up', async () => {
  const t = fakeClock(5000000);
  try {
    const h = loadHtml(PAGE, { autoVis: true });
    showNotice(h.document, 'GPU Removed');
    await tick();
    t.now += 60000;
    assert.strictEqual(lines(scrape(h)), ['alert|GPU Removed'].concat(BASE).join('\n'));
  } finally { t.restore(); }
});

test('a_notice_seen_going_is_held_after_it_goes_and_let_go_by_its_age', async () => {
  const t = fakeClock(5000000);
  try {
    const h = loadHtml(PAGE, { autoVis: true });
    const held = ['alert|SimBrief Plan Requested'].concat(BASE).join('\n');
    const n = showNotice(h.document, 'SimBrief Plan Requested');
    await tick();
    assert.strictEqual(lines(scrape(h)), held, 'on screen');
    t.now += 3000; n.remove(); await tick();
    t.now += 500;
    assert.strictEqual(lines(scrape(h)), held, 'seen gone at 3.5 s');
    t.now += 3000;
    assert.strictEqual(lines(scrape(h)), held, '3 s after it went: still held');
    t.now += 1500;
    assert.strictEqual(lines(scrape(h)), BASE.join('\n'), 'let go 4 s after it went');
  } finally { t.restore(); }
});

test('a_notice_up_long_is_let_go_by_its_age_before_its_hold_ends', async () => {
  const t = fakeClock(5000000);
  try {
    const h = loadHtml(PAGE, { autoVis: true });
    const n = showNotice(h.document, 'GPU Removed');
    await tick();
    scrape(h);
    t.now += 7000; n.remove(); await tick();                      // up 7 s, longer than a toast stays
    assert.strictEqual(lines(scrape(h)), ['alert|GPU Removed'].concat(BASE).join('\n'), 'just gone: held');
    t.now += 2500;                                                 // 9.5 s after it came, 2.5 s after it went
    assert.strictEqual(lines(scrape(h)), BASE.join('\n'));
  } finally { t.restore(); }
});
