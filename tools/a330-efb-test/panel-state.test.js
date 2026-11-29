'use strict';
// The Panel State page against the EFB checklist (spec section 4; the table in
// docs/a330/evidence/07-efb.md). The four states are buttons named by their caption; a press loads a
// state at once and the tablet asks nothing (measured 2026-11-29), so BA asks Yes or No first
// (confirm.test.js).
const test = require('node:test');
const assert = require('node:assert');
const { load } = require('./harness');

const GOLDEN = [
  'heading|Pages',
  'button|Dashboard',
  'button|OFP',
  'button|Ground',
  'button|Payload',
  'button|Panel State (current page)',
  'button|Take Off',
  'button|Options',
  'heading|Panel State',
  'button|Cold & Dark',
  'button|On GPU',
  'button|On APU',
  'button|Ready for Takeoff',
  'static|Local time: 14:30',
  'static|Zulu time: 19:30'
];

test('lists_the_panel_state_page_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('panel-state').listing(), GOLDEN.join('\n'));
});
