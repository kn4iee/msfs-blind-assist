'use strict';
// The Take Off page against the EFB checklist (spec section 4; the table in
// docs/a330/evidence/07-efb.md). Five captures: before a computation in kg and in lb, the runway picker
// open with nothing in it, and the tablet's notice after Calculate with no runway.
const test = require('node:test');
const assert = require('node:assert');
const { load } = require('./harness');

const FRAME_TOP = [
  'heading|Pages',
  'button|Dashboard',
  'button|OFP',
  'button|Ground',
  'button|Payload',
  'button|Panel State',
  'button|Take Off (current page)',
  'button|Options',
  'heading|Take Off'
];

const PERFORMANCE = [
  'heading|Performance',
  'static|Flex temperature: --',
  'static|V1: ---',
  'static|VR: ---',
  'static|V2: ---',
  'static|Maximum takeoff weight (performance): ---',
  'static|Gross weight CG: ---',
  'static|Stabilizer trim (THS): ---'
];

const clocks = (l, z) => ['static|Local time: ' + l, 'static|Zulu time: ' + z];

const SYNC_NOTE = "static|Sync fills the wind, temperature and altimeter from the departure's METAR, and the take-off weight from the FMS's INIT B (0.0 when INIT B holds no weights); the runway, its length and heading come from the runway list.";
const SEND_NOTE = "static|After Send to FMS, the MCDU's PERF TAKE OFF page offers the speeds: confirm them there (CONFIRM TO DATA).";

const BEFORE = FRAME_TOP.concat([
  'heading|Conditions',
  'button|Sync conditions from METAR',
  SYNC_NOTE,
  'button|Runway: SELECT, choose',
  '/text|TORA (m)',
  '/text|Runway heading (degrees)',
  'button|Runway surface: DRY',
  '/text|Wind (direction/speed)',
  '/text|Outside air temperature (°C)',
  '/text|Altimeter (hPa)',
  'heading|Config',
  '/text|Takeoff weight (tonnes)',
  'button|Flaps/slats: CONF 1+F',
  'button|Air conditioning: ON',
  'button|Anti-ice: OFF',
  'button|Force TOGA: OFF',
  'button|Calculate'
], PERFORMANCE, ['static|Performance messages: ---'], clocks('14:31', '19:31'));

const BEFORE_LB = FRAME_TOP.concat([
  'heading|Conditions',
  'button|Sync conditions from METAR',
  SYNC_NOTE,
  'button|Runway: SELECT, choose',
  '/text|TORA (ft)',
  '/text|Runway heading (degrees)',
  'button|Runway surface: DRY',
  '/text|Wind (direction/speed)',
  '/text|Outside air temperature (°C)',
  '/text|Altimeter (inHg)',
  'heading|Config',
  '/text|Takeoff weight (lb x1000)',
  'button|Flaps/slats: CONF 1+F',
  'button|Air conditioning: ON',
  'button|Anti-ice: OFF',
  'button|Force TOGA: OFF',
  'button|Calculate'
], PERFORMANCE, ['static|Performance messages: ----'], clocks('15:46', '20:46'));

const RUNWAY_EMPTY = FRAME_TOP.concat([
  'heading|Select Runway',
  'button|Cancel',
  'static|No runways listed.'
], clocks('15:19', '20:19'));

const MISSING = ['alert|Missing Data For Calculation'].concat(FRAME_TOP, [
  'heading|Conditions',
  'button|Sync conditions from METAR',
  SYNC_NOTE,
  'button|Runway: SELECT, choose',
  '/text|TORA (m)=3000',
  '/text|Runway heading (degrees)=270',
  'button|Runway surface: DRY',
  '/text|Wind (direction/speed)=270/10',
  '/text|Outside air temperature (°C)=15',
  '/text|Altimeter (hPa)=1013',
  'heading|Config',
  '/text|Takeoff weight (tonnes)=170.6',
  'button|Flaps/slats: CONF 1+F',
  'button|Air conditioning: ON',
  'button|Anti-ice: OFF',
  'button|Force TOGA: OFF',
  'button|Calculate'
], PERFORMANCE, ['static|Performance messages: ----'], clocks('15:19', '20:19'));

const rows = h => { h.agent._dirty = true; return JSON.parse(h.agent.scrape()).elements; };
const row = (h, text) => {
  const r = rows(h).filter(e => e.text === text);
  assert.strictEqual(r.length, 1, 'one row "' + text + '"');
  return r[0];
};

test('lists_the_take_off_page_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('takeoff-before').listing(), BEFORE.join('\n'));
});

test('lists_the_take_off_page_in_pounds_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('takeoff-before-lb').listing(), BEFORE_LB.join('\n'));
});

test('lists_the_empty_runway_list_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('takeoff-runway-list-empty').listing(), RUNWAY_EMPTY.join('\n'));
});

test('lists_the_missing_data_notice_once_as_an_alert', () => {
  const listed = load('takeoff-missing-data').listing();
  assert.strictEqual(listed, MISSING.join('\n'));
  assert.strictEqual(listed.split('\n').filter(l => l === 'alert|Missing Data For Calculation').length, 1);
});

// Point 9: TORA, the altimeter and the weight carry the unit the page itself shows, read from the page.
// The kg page's weight unit box reads "T", the weight typed in tonnes: named "tonnes", as a bare "T"
// reads as the letter.
test('units_follow_the_pages_unit_setting', () => {
  const kg = load('takeoff-before').listing().split('\n');
  ['/text|TORA (m)', '/text|Altimeter (hPa)', '/text|Takeoff weight (tonnes)'].forEach(l => assert.ok(kg.indexOf(l) >= 0, l));
  assert.ok(kg.every(l => !/\(T\)/.test(l)), 'no bare "T"');
  const lb = load('takeoff-before-lb').listing().split('\n');
  ['/text|TORA (ft)', '/text|Altimeter (inHg)', '/text|Takeoff weight (lb x1000)'].forEach(l => assert.ok(lb.indexOf(l) >= 0, l));
  // the page's own "x1000" (the weight is typed in thousands) is shown only in pounds, and is part of the
  // weight's name; in kg the name stays "(tonnes)", and no row of its own lists the multiplier
  assert.ok(lb.indexOf('static|x1000') < 0);
  assert.ok(kg.indexOf('static|x1000') < 0);
  assert.ok(kg.every(l => !/x1000/.test(l)));
});

// The picker with nothing but Cancel says so, in words that invent no cause; with runways it does not.
test('an_empty_runway_list_says_so', () => {
  const h = load('takeoff-runway-list-empty');
  assert.strictEqual(rows(h).filter(e => e.text === 'No runways listed.').length, 1);
  const opts = h.document.getElementById('runway_opts');
  opts.innerHTML = '<button class="btn rwy-select" data-vis="1">RWY 27L <small data-vis="1">[3000m]</small></button>';
  const after = rows(h).map(e => e.text);
  assert.ok(after.indexOf('No runways listed.') < 0, 'no row once the list has a runway');
  assert.ok(after.some(t => /^Runway 27L/.test(t)), 'the runway is offered: ' + after.join(' | '));
});

// Cycle toggles (surface, flaps, air conditioning, anti-ice, force TOGA): the press shows its new value in
// its own label, so each carries announceChange ([MD11-26]), under a key that does not move with the value.
test('a_cycle_toggle_confirms_its_new_value_under_a_stable_key', () => {
  const h = load('takeoff-before');
  const cases = [['input_surface', 'Runway surface: DRY', 'WET'], ['input_flaps', 'Flaps/slats: CONF 1+F', 'CONF 2'],
                 ['input_aircond', 'Air conditioning: ON', 'OFF'], ['input_antiice', 'Anti-ice: OFF', 'ENG'],
                 ['input_toga', 'Force TOGA: OFF', 'ON']];
  cases.forEach(c => {
    const before = row(h, c[1]);
    assert.strictEqual(before.announceChange, true, c[1]);
    assert.strictEqual(before.key, 'toggle:' + c[0]);
    h.document.getElementById(c[0]).value = c[2];
    const name = c[1].split(':')[0];
    const after = row(h, name + ': ' + c[2]);
    assert.strictEqual(after.key, before.key, name + ' keeps its key');
    assert.strictEqual(after.announceChange, true);
  });
});

// The runway picker button opens a list and does not change its own label: no announceChange.
test('the_runway_picker_button_does_not_announce', () => {
  assert.ok(!row(load('takeoff-before'), 'Runway: SELECT, choose').announceChange);
});

// The page after a computation, as captured live 2026-11-29 (runway 15L, V1 142, VR 144, V2 145): the Send
// to FMS button is shown, and one row right after it says the MCDU still has to confirm. No such row
// while the button is not listed. The Sync note says where Sync takes each value.
const COMPUTED = FRAME_TOP.concat([
  'heading|Conditions',
  'button|Sync conditions from METAR',
  SYNC_NOTE,
  'button|Runway: 15L, choose',
  '/text|TORA (m)=3369',
  '/text|Runway heading (degrees)=136.6',
  'button|Runway surface: DRY',
  '/text|Wind (direction/speed)=130/6',
  '/text|Outside air temperature (°C)=8',
  '/text|Altimeter (hPa)=1008',
  'heading|Config',
  '/text|Takeoff weight (tonnes)=144.2',
  'button|Flaps/slats: CONF 1+F',
  'button|Air conditioning: ON',
  'button|Anti-ice: OFF',
  'button|Force TOGA: OFF',
  'button|Calculate',
  'button|Send to FMS',
  SEND_NOTE,
  'heading|Performance',
  'static|Flex temperature: 72 °C',
  'static|V1: 142',
  'static|VR: 144',
  'static|V2: 145',
  'static|Maximum takeoff weight (performance): 244.3',
  'static|Gross weight CG: 24.4%',
  'static|Stabilizer trim (THS): 5.3UP',
  'static|Performance messages: LIMITATIONS - 2nd Segment - Runway Length'
], clocks('17:59', '22:59'));

test('lists_the_computed_take_off_page_with_where_its_values_come_from', () => {
  assert.strictEqual(load('takeoff-computed').listing(), COMPUTED.join('\n'));
});

test('no_send_row_while_the_send_button_is_not_listed', () => {
  ['takeoff-before', 'takeoff-before-lb', 'takeoff-missing-data'].forEach(f => {
    const l = load(f).listing().split('\n');
    assert.ok(l.indexOf('button|Send to FMS') < 0, f);
    assert.ok(l.every(x => !/Send to FMS/.test(x)), f + ': no mention');
  });
});

test('the_two_notes_are_static_rows_with_stable_keys_that_announce_nothing', () => {
  ['takeoff-before', 'takeoff-computed'].forEach(f => {
    const r = rows(load(f)), i = r.findIndex(e => e.text === 'Sync conditions from METAR');
    assert.strictEqual(r[i + 1].text, SYNC_NOTE.slice('static|'.length));
    assert.strictEqual(r[i + 1].kind, 'static');
    assert.strictEqual(r[i + 1].key, 'note:sync-metar');
    assert.ok(!r[i + 1].announceChange);
  });
  const s = rows(load('takeoff-computed')).find(e => /^After Send to FMS/.test(e.text));
  assert.strictEqual(s.key, 'note:send-to-fms');
  assert.ok(!s.announceChange);
});
