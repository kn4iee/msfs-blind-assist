'use strict';
// The OFP page against the EFB checklist (spec section 4; the table in
// docs/a330/evidence/07-efb.md, "Task 3: the pages against the EFB checklist"). Only the page with no
// plan is captured; the page with a downloaded plan waits for its capture.
const test = require('node:test');
const assert = require('node:assert');
const { load } = require('./harness');

const NOTE = 'static|Needs the SimBrief Pilot ID, which is empty on the Options page.';

// What a sighted pilot sees on the captured OFP page (the yardstick), top to bottom, with the
// SimBrief Pilot ID box on the Options page empty.
const GOLDEN = [
  'heading|Pages',
  'button|Dashboard',
  'button|OFP (current page)',
  'button|Ground',
  'button|Payload',
  'button|Panel State',
  'button|Take Off',
  'button|Options',
  'heading|OFP',
  'heading|OFP Not Downloaded',
  'button|Download OFP from SimBrief',
  NOTE,
  'static|Local time: 14:29',
  'static|Zulu time: 19:29'
];

const lines = els => els.map(e =>
  (e.kind || ('/' + e.controlType)) + '|' + e.text + (e.value ? '=' + e.value : '') + (e.disabled ? ' [disabled]' : '')
).join('\n');

test('lists_the_ofp_page_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('ofp-none').listing(), GOLDEN.join('\n'));
});

// Point 3: the download reads the same SimBrief Pilot ID as the Dashboard's import (the page's
// handlers, read 2026-11-29), so with the Options box empty the window says why, after the button.
test('the_download_says_why_it_cannot_run', () => {
  const listed = load('ofp-none').listing().split('\n');
  const at = listed.indexOf('button|Download OFP from SimBrief');
  assert.ok(at >= 0);
  assert.strictEqual(listed[at + 1], NOTE);
  assert.strictEqual(listed.filter(l => l === NOTE).length, 1);
});

test('the_download_note_goes_once_the_pilot_id_is_set', () => {
  const h = load('ofp-none');
  const id = 'SYNTHETIC-ID-0000';                       // never a real identifier
  h.document.getElementById('simbrief_ident').value = id;
  const raw = h.agent.scrape();
  assert.ok(raw.indexOf(id) < 0, 'the ID is never listed');
  assert.strictEqual(lines(JSON.parse(raw).elements), GOLDEN.filter(l => l !== NOTE).join('\n'));
});

// ---- With a plan downloaded (ofp-plan: the first 53 lines of the owner's A332 plan, redacted) ----

const planLines = h => h.document.querySelector('#ofp pre').textContent.split('\n').map(l => l.replace(/\s+/g, ' ').trim());
const isRow = l => /[0-9A-Za-z]/.test(l);           // empty and punctuation-only separator lines are not listed
const rowsOf = h => { h.agent._dirty = true; return JSON.parse(h.agent.scrape()).elements; };

// The plan, one row a line, in order, under the page heading; the scroll buttons are not offered.
const PLAN_TOP = [
  'heading|Pages',
  'button|Dashboard',
  'button|OFP (current page)',
  'button|Ground',
  'button|Payload',
  'button|Panel State',
  'button|Take Off',
  'button|Options',
  'heading|OFP'
];
const PLAN_BOTTOM = ['static|Local time: 15:30', 'static|Zulu time: 20:30'];

test('lists_the_ofp_with_a_plan_as_the_tablet_shows_it', () => {
  const h = load('ofp-plan');
  const want = PLAN_TOP.concat(planLines(h).filter(isRow).map(l => 'static|' + l), PLAN_BOTTOM);
  const got = h.listing();
  assert.strictEqual(got, want.join('\n'));
  // Literal checks, so the golden is not only derived from the same text the agent reads: the first plan
  // row, a fuel row as listed (spaces collapsed), and how many plan rows there are.
  const plan = got.split('\n').slice(PLAN_TOP.length, -PLAN_BOTTOM.length);
  assert.strictEqual(plan[0], 'static|[ OFP ]');
  assert.strictEqual(plan.filter(l => l === 'static|BLOCK FUEL DDD 12480').length, 1);
  assert.strictEqual(plan.length, 38);
  assert.ok(got.indexOf('static|[ OFP ]') >= 0);
  assert.ok(got.indexOf('Top') < 0, 'no scroll button');
});

test('the_ofp_reads_in_pieces', () => {
  const h = load('ofp-plan');
  const base = planLines(h).filter(isRow);
  const rows = rowsOf(h).filter(e => e.kind === 'static' && !/^(Local|Zulu) time/.test(e.text));
  assert.strictEqual(rows.length, base.length);
  rows.forEach(e => assert.ok(e.text.length < 200, 'a row is one plan line: ' + e.text.length));

  // a long plan, built in memory: the lines repeated to about 1,000
  const raw = h.document.querySelector('#ofp pre').textContent.split('\n');
  const long = [];
  while (long.length < 1000) long.push.apply(long, raw);
  h.document.querySelector('#ofp pre').textContent = long.join('\n');
  const els = rowsOf(h).filter(e => e.kind === 'static' && !/^(Local|Zulu) time/.test(e.text));
  assert.strictEqual(els.length, long.filter(l => isRow(l.replace(/\s+/g, ' ').trim())).length);
  const keys = els.map(e => e.key);
  assert.ok(keys.every(Boolean));
  assert.strictEqual(new Set(keys).size, keys.length, 'a repeated line never reuses a key');
  assert.deepStrictEqual(rowsOf(h).map(e => e.key), rowsOf(h).map(e => e.key), 'keys are stable across scrapes');
});

test('the_ofp_keys_hold_for_an_unchanged_plan', () => {
  const h = load('ofp-plan');
  const k1 = rowsOf(h).map(e => e.key), k2 = rowsOf(h).map(e => e.key);
  assert.deepStrictEqual(k1, k2);
});

test('the_ofp_scroll_buttons_and_separators_are_not_listed', () => {
  const l = load('ofp-plan').listing().split('\n');
  assert.ok(!l.some(x => /^button\|(Top|Scroll)/i.test(x)));
  assert.ok(!l.some(x => x.indexOf('static|') === 0 && !/[0-9A-Za-z]/.test(x)));
  assert.ok(!l.some(x => x === 'static|'));
});
