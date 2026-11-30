'use strict';
// The Dashboard page against the EFB checklist (spec section 4; the table in
// docs/a330/evidence/07-efb.md, "Task 3: the pages against the EFB checklist").
const test = require('node:test');
const assert = require('node:assert');
const { load } = require('./harness');

const PAGES = [
  'heading|Pages',
  'button|Dashboard (current page)',
  'button|OFP',
  'button|Ground',
  'button|Payload',
  'button|Panel State',
  'button|Take Off',
  'button|Options'
];
const CLOCKS = ['static|Local time: 14:28', 'static|Zulu time: 19:28'];
const NOTE = 'static|Needs the SimBrief Pilot ID, which is empty on the Options page.';

// What a sighted pilot sees on the captured Dashboard (the yardstick), top to bottom, with the
// SimBrief Pilot ID box on the Options page empty.
const GOLDEN = PAGES.concat([
  'heading|Dashboard',
  'button|Import from SimBrief',
  NOTE,
  'heading|Flight Details',
  'heading|// GE CF6-80E',
  'static|Flight Number: ----',
  'static|Alternate: ----',
  'static|Departure: ----',
  'static|Arrival: ----',
  'static|Departure weather: ----',
  'button|Update departure weather',
  'static|Arrival weather: ----',
  'button|Update arrival weather',
  'heading|METAR Search',
  '/text|METAR airport ICAO',
  'button|Search METAR',
  'static|Search result: ----'
], CLOCKS);

// The elements as the harness's listing() prints them, from one scrape's JSON.
const lines = els => els.map(e =>
  (e.kind || ('/' + e.controlType)) + '|' + e.text + (e.value ? '=' + e.value : '') + (e.disabled ? ' [disabled]' : '')
).join('\n');

test('lists_the_dashboard_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('dashboard').listing(), GOLDEN.join('\n'));
});

// Point 2: each value sits with its caption under a key of its own, so a value the plan import fills
// in is patched in place, not rebuilt (seven rows read "----" and shared one content key).
test('a_value_row_keeps_its_key_when_the_value_changes', () => {
  const h = load('dashboard');
  const values = els => els.filter(e => e.kind === 'static' && /: (----|EGLL)$/.test(e.text));
  const before = values(h.agent.collect());
  assert.deepStrictEqual(before.map(e => e.text), [
    'Flight Number: ----', 'Alternate: ----', 'Departure: ----', 'Arrival: ----',
    'Departure weather: ----', 'Arrival weather: ----', 'Search result: ----'
  ]);
  const keys = before.map(e => e.key);
  assert.ok(keys.every(k => typeof k === 'string' && k.length > 0), 'every value row has a key');
  assert.strictEqual(new Set(keys).size, keys.length, 'no two value rows share a key');

  h.document.querySelector('#dashboard .fvDep').textContent = 'EGLL';   // synthetic: the import filled it
  const after = values(h.agent.collect());
  assert.deepStrictEqual(after.map(e => e.key), keys);
  assert.strictEqual(after[2].text, 'Departure: EGLL');
});

// Point 3: with the SimBrief Pilot ID box empty the import seemed to do nothing in BA's window
// (2026-11-20; its handler, read 2026-11-29, stops after a short error notice), so the window says
// why, right after the button, before the press.
test('the_import_says_why_it_cannot_run', () => {
  const listed = load('dashboard').listing().split('\n');
  const at = listed.indexOf('button|Import from SimBrief');
  assert.ok(at >= 0);
  assert.strictEqual(listed[at + 1], NOTE);
  assert.strictEqual(listed.filter(l => l === NOTE).length, 1);
});

test('the_import_note_goes_once_the_pilot_id_is_set', () => {
  const h = load('dashboard');
  const id = 'SYNTHETIC-ID-0000';                       // never a real identifier
  h.document.getElementById('simbrief_ident').value = id;
  const raw = h.agent.scrape();
  assert.ok(raw.indexOf(id) < 0, 'the ID is never listed');
  assert.strictEqual(lines(JSON.parse(raw).elements), GOLDEN.filter(l => l !== NOTE).join('\n'));
});

// Point 10: the red WARNING card the page shows while an assistance function is on (hidden in the
// capture) is one alert, said at once, not a heading and a line the pilot has to find.
test('the_assistance_warning_is_said_at_once', () => {
  assert.strictEqual(load('dashboard').agent.collect().filter(e => e.kind === 'alert').length, 0,
    'no alert while the card is hidden');

  const h = load('dashboard');
  const card = h.document.getElementById('assistWarn');
  card.style.display = 'block';                         // synthetic: the page shows it
  card.setAttribute('data-vis', '1');
  const els = h.agent.collect();
  const expected = GOLDEN.slice();
  expected.splice(expected.indexOf('heading|Dashboard') + 1, 0,
    'alert|WARNING: Ensure you have disabled the following assistance functions: AUTO-RUDDER, ASSISTED YOKE, ' +
    'ASSISTED LANDING, ASSISTED TAKEOFF, AI ANTI-STALL PROTECTION, AI AUTO-TRIM, ASSISTED CONTROLLER SENSITIVITY');
  assert.strictEqual(lines(els), expected.join('\n'));
  assert.strictEqual(els.filter(e => e.kind === 'alert')[0].live, 'assertive');
});
