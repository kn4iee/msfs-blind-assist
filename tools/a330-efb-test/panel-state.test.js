'use strict';
// The Panel State page against the EFB checklist (spec section 4; the table in
// docs/a330/evidence/07-efb.md). The four states read as headings today: they become pressable only in
// Task 5, together with BA's own confirmation (a press loads a state at once and the tablet asks
// nothing, measured 2026-11-29), never unconfirmed. This pins today's listing.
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
  'heading|Cold & Dark',
  'heading|On GPU',
  'heading|On APU',
  'heading|Ready for Takeoff',
  'static|Local time: 14:30',
  'static|Zulu time: 19:30'
];

test('lists_the_panel_state_page_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('panel-state').listing(), GOLDEN.join('\n'));
});
