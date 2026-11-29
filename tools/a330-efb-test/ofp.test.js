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
