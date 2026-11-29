'use strict';
// The Options page against the EFB checklist (spec section 4; the table in docs/a330/evidence/07-efb.md).
// Two captures: Settings, and the throttle settings panel open over it.
const test = require('node:test');
const assert = require('node:assert');
const { load, loadHtml } = require('./harness');

const FRAME_TOP = [
  'heading|Pages',
  'button|Dashboard',
  'button|OFP',
  'button|Ground',
  'button|Payload',
  'button|Panel State',
  'button|Take Off',
  'button|Options (current page)',
  'heading|Options'
];

const clocks = (l, z) => ['static|Local time: ' + l, 'static|Zulu time: ' + z];

const SETTINGS = [
  'heading|Settings',
  'heading|SimBrief Pilot ID',
  '/text|SimBrief pilot ID, not set',
  '/select|Units=Metric - kgs',
  '/select|IRS Align Time=Real',
  '/select|Link Instruments=No',
  '/select|Rudder Controls Tiller=Yes',
  '/select|Auto Tiller Disconnect=Yes',
  '/select|Use ZFW Entry=No',
  'static|Enter Zero Fuel Weight on payload page instead of PAX and Cargo values',
  '/select|Default Thr Red/Acc Alt=1500AAL',
  'heading|Reset Brake Temp',
  'button|Tap to Reset',
  'heading|Throttle Settings',
  'button|Open Throttle Settings'
];

const OPTIONS = FRAME_TOP.concat(SETTINGS, clocks('14:31', '19:31'));

const ROWS = ['TOGA', 'FLX/MCT', 'CLB', 'IDLE', 'IDLE REV', 'MAX REV'];
const buffers = [];
ROWS.forEach(r => {
  buffers.push('button|Set ' + r, '/text|' + r + ' buffer left (%)=5', '/text|' + r + ' buffer right (%)=5');
});

// The panel covers the whole screen (its box is the screen's size), so the Settings behind it are not listed.
const THROTTLE = [].concat(['heading|Options',
  'heading|Throttle Calibration',
  '/select|Reverse On Axis=Yes',
  'button|Reset throttle calibration',
  'static|You are about to calibrate the throttle axis. This is only required for throttle axis type devices. Adjusting these values whilst using an Xbox controller may result in loss of control of throttle inputs.',
  'heading|Direct Set',
  'heading|Buffer L/R %'
], buffers, [
  'button|Close',
  'static|MAX REV',
  'static|IDLE REV',
  'static|IDLE',
  'static|CLB',
  'static|FLX/MCT',
  'static|TOGA',
  'static|Lever 1: 50%',
  'static|Lever 2: 50%'
], clocks('14:35', '19:35'));

const rows = h => { h.agent._dirty = true; return JSON.parse(h.agent.scrape()).elements; };
const rawScrape = h => { h.agent._dirty = true; return h.agent.scrape(); };

test('lists_the_options_page_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('options').listing(), OPTIONS.join('\n'));
});

test('lists_the_throttle_settings_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('options-throttle').listing(), THROTTLE.join('\n'));
});

// Point 10: a choice is named by the heading the page shows above it, and that heading is not listed again.
test('a_choice_is_named_by_its_heading', () => {
  const h = load('options');
  const l = h.listing().split('\n');
  ['Units', 'IRS Align Time', 'Link Instruments', 'Rudder Controls Tiller', 'Auto Tiller Disconnect',
    'Use ZFW Entry', 'Default Thr Red/Acc Alt'].forEach(name => {
    assert.strictEqual(l.filter(x => x === 'heading|' + name).length, 0, name + ' is not a line of its own');
    const c = rows(h).filter(e => e.controlType === 'select' && e.text === name);
    assert.strictEqual(c.length, 1, name);
    assert.ok(c[0].options.length >= 2 && c[0].options.indexOf(c[0].value) >= 0, name + ' marks its selected option');
  });
  assert.ok(l.every(x => !/^\/select\|(weight|irs|li|nws|atd|zfw|tred)=/.test(x)));
});

test('a_choice_keeps_its_key_when_the_selection_changes', () => {
  const h = load('options');
  const before = rows(h).filter(e => e.controlType === 'select').map(e => e.key);
  assert.strictEqual(before.length, 7);
  assert.strictEqual(new Set(before).size, 7);
  const irs = rows(h).filter(e => e.text === 'IRS Align Time')[0];
  assert.strictEqual(h.agent.setValue(irs.idx, 'Fast'), true);
  const after = rows(h).filter(e => e.controlType === 'select');
  assert.deepStrictEqual(after.map(e => e.key), before);
  assert.strictEqual(after.filter(e => e.text === 'IRS Align Time')[0].value, 'Fast');
});

// Point 2 / 10: each buffer box is named for its row's button and its side, read from the page's layout.
test('the_buffer_boxes_are_told_apart', () => {
  const h = load('options-throttle');
  const boxes = rows(h).filter(e => /buffer/.test(e.text));
  assert.strictEqual(boxes.length, 12);
  assert.strictEqual(new Set(boxes.map(e => e.text)).size, 12);
  assert.strictEqual(new Set(boxes.map(e => e.key)).size, 12);
  // the name follows the DOM: renaming a row's button renames its two boxes
  h.document.getElementById('setclb').textContent = 'Set CLIMB';
  const again = rows(h).filter(e => /buffer/.test(e.text)).map(e => e.text);
  assert.ok(again.indexOf('CLIMB buffer left (%)') >= 0 && again.indexOf('CLIMB buffer right (%)') >= 0);
  // and a box typed into still takes the value
  const left = rows(h).filter(e => e.text === 'TOGA buffer left (%)')[0];
  assert.strictEqual(h.agent.setValue(left.idx, '7'), true);
  assert.strictEqual(rows(h).filter(e => e.text === 'TOGA buffer left (%)')[0].value, '7');
});

test('the_lever_readings_are_keyed_on_the_lever_not_the_value', () => {
  const h = load('options-throttle');
  const lv = rows(h).filter(e => /^Lever \d/.test(e.text));
  assert.strictEqual(lv.length, 2);
  assert.strictEqual(new Set(lv.map(e => e.key)).size, 2);
  h.document.getElementById('position_percent_1').textContent = '80%';
  const moved = rows(h).filter(e => /^Lever \d/.test(e.text));
  assert.strictEqual(moved[0].text, 'Lever 1: 80%');
  assert.deepStrictEqual(moved.map(e => e.key), lv.map(e => e.key));
});

test('the_throttle_panel_stands_alone_with_its_close_button', () => {
  const l = load('options-throttle').listing().split('\n');
  assert.ok(l.indexOf('button|Close') >= 0);
  assert.ok(l.indexOf('heading|Settings') < 0);
  assert.ok(l.indexOf('button|Open Throttle Settings') < 0);
  assert.strictEqual(l.filter(x => /^static\|You are about to calibrate/.test(x)).length, 1);
});

// Point 11: the SimBrief Pilot ID is a credential: the scrape says whether one is stored, never the value.
test('a_credential_field_is_masked', () => {
  const h = load('options');
  const box = h.document.getElementById('simbrief_ident');
  box.value = 'SECRET-123456';
  const raw = rawScrape(h);
  assert.ok(raw.indexOf('SECRET-123456') < 0, 'the value is nowhere in the scrape');
  assert.ok(JSON.stringify(rows(h)).indexOf('SECRET') < 0);
  const r = rows(h).filter(e => e.text === 'SimBrief pilot ID, set');
  assert.strictEqual(r.length, 1);
  assert.strictEqual(r[0].value, '');
  assert.strictEqual(rows(h).filter(e => e.text === 'SimBrief pilot ID, not set').length, 0);
  box.value = '';
  assert.strictEqual(rows(h).filter(e => e.text === 'SimBrief pilot ID, not set').length, 1);
  assert.strictEqual(rows(h).filter(e => e.text === 'SimBrief pilot ID, set').length, 0);
});

// The two other ids the agent names and capture.js redacts (no capture shows either box): the Hoppie
// logon code and the second SimBrief box are masked the same way.
test('the_hoppie_code_and_the_other_simbrief_box_are_masked_too', () => {
  const page = '<div id="iniEFB"><div id="renderer"><div class="visiblePage"><div id="options">' +
    '<input id="hoppie" type="text" value="SECRET-HOPPIE"><input id="simbrief" type="text" value="SECRET-SIMBRIEF">' +
    '</div></div></div></div>';
  const h = loadHtml(page, { autoVis: true });
  assert.ok(rawScrape(h).indexOf('SECRET') < 0, 'no value anywhere in the scrape');
  const boxes = () => rows(h).filter(e => e.controlType === 'text').map(e => e.text + '=' + e.value);
  assert.deepStrictEqual(boxes(), ['Hoppie logon code, set=', 'SimBrief pilot ID, set=']);
  h.document.getElementById('hoppie').value = '';
  h.document.getElementById('simbrief').value = '';
  assert.deepStrictEqual(boxes(), ['Hoppie logon code, not set=', 'SimBrief pilot ID, not set=']);
});

// setValue still types into it, and fires keyup, which saves it (measured).
test('a_credential_field_still_takes_typing', () => {
  const h = load('options');
  const box = h.document.getElementById('simbrief_ident');
  let keyups = 0;
  box.addEventListener('keyup', () => { keyups++; });
  const idx = rows(h).filter(e => /^SimBrief pilot ID/.test(e.text))[0].idx;
  assert.strictEqual(h.agent.setValue(idx, '123456'), true);
  assert.strictEqual(box.value, '123456');
  assert.strictEqual(keyups, 1);
  assert.ok(rawScrape(h).indexOf('123456') < 0);
});

// No other page reads the hidden Options page or the throttle panel.
test('the_hidden_options_page_stays_out_of_other_pages', () => {
  ['dashboard', 'ofp-plan', 'ground-doors-closed-gpu-on', 'payload-empty-kg', 'panel-state', 'takeoff-before'].forEach(f => {
    const l = load(f).listing();
    assert.ok(!/Throttle Calibration|SimBrief pilot ID, |Reset Brake Temp/.test(l), f);
  });
});

// The throttle panel covers the whole screen: no side bar, no header controls, no alert (the pilot opened it).
test('the_throttle_panel_lists_no_page_list_and_no_alert', () => {
  const l = rows(load('options-throttle'));
  assert.ok(l.every(e => !(e.kind === 'button' && /^(Dashboard|OFP|Ground|Payload|Panel State|Take Off|Options)( \(current page\))?$/.test(e.text))));
  assert.ok(l.every(e => !(e.kind === 'heading' && e.text === 'Pages')));
  assert.strictEqual(l.filter(e => e.kind === 'alert').length, 0);
});
