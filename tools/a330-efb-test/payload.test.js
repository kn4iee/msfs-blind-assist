'use strict';
// The Payload page against the EFB checklist (spec section 4; the table in
// docs/a330/evidence/07-efb.md, "Task 3: the pages against the EFB checklist"). Five captures: empty in
// kg and in lb, the loading-speed dialog, the boarding countdown, and the Enter a ZFW entry.
const test = require('node:test');
const assert = require('node:assert');
const { load } = require('./harness');

const PAGES = [
  'heading|Pages',
  'button|Dashboard',
  'button|OFP',
  'button|Ground',
  'button|Payload (current page)',
  'button|Panel State',
  'button|Take Off',
  'button|Options'
];
const NOTE = 'static|Needs the SimBrief Pilot ID, which is empty on the Options page.';
const clocks = (l, z) => ['static|Local time: ' + l, 'static|Zulu time: ' + z];

// The three boxes (and the Apply load button) as a sighted pilot sees them, in a unit.
const boxes = (unit, pax, cargoMax, cargo, fuelMax, fuel) => [
  'button|Enter zero fuel weight',
  'static|PAX Max 406',
  '/text|Passengers=' + pax,
  'static|Cargo Max ' + cargoMax + ' ' + unit,
  '/text|Cargo (' + unit + ')=' + cargo,
  'static|Fuel Max ' + fuelMax + ' ' + unit,
  '/text|Fuel (' + unit + ')=' + fuel,
  'button|Apply load'
];
// The Load Sheet, the Planned Weight and the CG: each caption and its value is one row.
const sheet = (unit, gross, dry, max, zfw, fuel, cg, extra) => [
  'heading|Load Sheet',
  'static|Live Gross Weight: ' + gross + ' ' + unit,
  'static|Dry Weight: ' + dry + ' ' + unit,
  'static|Max Weight: ' + max + ' ' + unit,
  'heading|Planned Weight',
  'static|ZFW: ' + zfw + ' ' + unit,
  'static|Fuel Wgt: ' + fuel + ' ' + unit,
  'heading|CG',
  'static|' + cg
].concat(extra || []);

const KG = PAGES.concat(['heading|Payload', 'button|Import from SimBrief', NOTE, 'heading|Payload'],
  boxes('kg', 0, 18397, 0, 109176, 54587),
  sheet('kg', 170588, 116000, 230000, 116000, 54587, '27% - 4.0UP'), clocks('14:30', '19:30'));
const LB = PAGES.concat(['heading|Payload', 'button|Import from SimBrief', NOTE, 'heading|Payload'],
  boxes('lb', 0, 40558, 0, 240691, 120345),
  sheet('lb', 376081, 255736, 507063, 255735, 120345, '27% - 4.0UP'), clocks('14:32', '19:32'));
// The loading-speed dialog covers the whole screen (its box is 0,0 to the screen's corner), so it
// stands alone: the page behind it is not reachable.
const DIALOG = ['alert|Preparing Aircraft. Select Loading Speed.',
  'button|Load instantly', 'button|Load fast (up to 5 minutes)', 'button|Load realistically (up to 40 minutes)'].concat(
  clocks('14:40', '19:40'));
// The boarding card is a card in the page's flow (it pushes the page down), so the page stays; the
// countdowns are text rows.
const BOARDING = PAGES.concat(['heading|Payload', 'heading|Aircraft Loading', 'static|0:00 FUEL',
  'static|8:52 PAYLOAD', 'button|Import from SimBrief', NOTE, 'heading|Payload'],
  boxes('kg', 150, 18397, 0, 109176, 54587),
  sheet('kg', 171116, 116000, 230000, 128750, 54587, '25.5% - 4.8UP', ['static|ZFWCG 25.3%']),
  clocks('14:40', '19:40'));
// Enter a ZFW covers the whole screen too.
const ENTER = (['heading|Payload', 'button|Close zero fuel weight entry', 'heading|Enter a ZFW',
  '/text|Zero fuel weight (kg)', 'button|Set zero fuel weight']).concat(clocks('15:22', '20:22'));

const rows = h => { h.agent._dirty = true; return JSON.parse(h.agent.scrape()).elements; };
const row = (h, text) => {
  const r = rows(h).filter(e => e.text === text);
  assert.strictEqual(r.length, 1, 'one row "' + text + '"');
  return r[0];
};
// The value cell of a Load Sheet row, found by its caption in the page.
const valueCell = (h, caption) => {
  for (const r of h.document.querySelectorAll('#payloadViewer .row.acdata')) {
    if (r.children.length === 2 && r.children[0].textContent.trim() === caption) return r.children[1];
  }
  throw new Error('no row ' + caption);
};

test('lists_the_payload_page_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('payload-empty-kg').listing(), KG.join('\n'));
});
test('lists_the_payload_page_in_pounds', () => {
  assert.strictEqual(load('payload-empty-lb').listing(), LB.join('\n'));
});
test('lists_the_loading_speed_dialog_alone', () => {
  assert.strictEqual(load('payload-load-dialog').listing(), DIALOG.join('\n'));
});
test('lists_the_boarding_countdown_as_text', () => {
  assert.strictEqual(load('payload-boarding').listing(), BOARDING.join('\n'));
});
test('lists_the_enter_zfw_entry_alone', () => {
  assert.strictEqual(load('payload-enter-zfw').listing(), ENTER.join('\n'));
});

// Point 2: a caption and its value are one row, keyed on the caption, so a value that changes (the
// live gross weight while boarding) updates the row in place.
test('a_caption_and_its_value_are_one_row', () => {
  const h = load('payload-empty-kg');
  const gross = row(h, 'Live Gross Weight: 170588 kg');
  assert.strictEqual(gross.kind, 'static');
  assert.strictEqual(gross.key, 'readout:weight:Live Gross Weight');
  valueCell(h, 'Live Gross Weight').textContent = '171116 kg';
  const after = row(h, 'Live Gross Weight: 171116 kg');
  assert.strictEqual(after.key, gross.key, 'the key does not carry the value');
  const keys = rows(h).filter(e => /^readout:weight:/.test(e.key || '')).map(e => e.key);
  assert.strictEqual(new Set(keys).size, keys.length, 'one key a row');
  assert.strictEqual(keys.length, 5);
});

test('a_countdown_is_text_keyed_on_its_caption', () => {
  const h = load('payload-boarding');
  const fuel = row(h, '0:00 FUEL'), pay = row(h, '8:52 PAYLOAD');
  assert.strictEqual(fuel.kind, 'static');
  assert.strictEqual(pay.kind, 'static');
  assert.strictEqual(fuel.key, 'readout:loading:FUEL');
  assert.strictEqual(pay.key, 'readout:loading:PAYLOAD');
  h.document.getElementById('loading-time-payload').textContent = '8:51';
  assert.strictEqual(row(h, '8:51 PAYLOAD').key, pay.key);
});

// Point 9: every weight on the page carries the unit the page itself shows, read from the page.
test('weights_carry_the_pages_unit', () => {
  [['payload-empty-kg', 'kg', 'lb'], ['payload-empty-lb', 'lb', 'kg']].forEach(([name, unit, other]) => {
    const h = load(name);
    const all = rows(h).map(e => e.text);
    const weights = all.filter(t => /^(Live Gross Weight|Dry Weight|Max Weight|ZFW|Fuel Wgt): |Max \d|\((kg|lb)\)/.test(t) &&
                                    !/^PAX/.test(t));
    assert.ok(weights.length >= 8, name + ': found the weights');
    weights.forEach(t => {
      assert.ok(t.indexOf(unit) >= 0, name + ': "' + t + '" carries ' + unit);
      assert.ok(t.indexOf(other) < 0, name + ': "' + t + '" never the other unit');
    });
    // a unit the page changes is followed, never assumed
    h.document.querySelector('#fuelText').nextElementSibling.textContent = 'lbs';
    assert.ok(rows(h).some(e => e.text === 'Fuel (lb)'), name + ': the box follows its own unit box');
  });
});

// The three sliders have no way of being set from here (their handler runs on mousemove only while
// their own mouse-down flag is set; measured live 2026-11-29). Their boxes take the value, so the
// sliders are not offered; the cabin lights slider on Ground, which commits on mousemove, stays.
test('a_slider_with_no_set_path_is_not_offered', () => {
  [['payload-empty-kg', 'kg'], ['payload-empty-lb', 'lb'], ['payload-boarding', 'kg']].forEach(([name, unit]) => {
    const h = load(name);
    assert.deepStrictEqual(rows(h).filter(e => e.controlType === 'range'), [], name + ': no slider');
    ['Passengers', 'Cargo (' + unit + ')', 'Fuel (' + unit + ')'].forEach(t => {
      assert.strictEqual(rows(h).filter(e => e.controlType === 'text' && e.text === t).length, 1, name + ': box ' + t);
    });
  });
  const g = load('ground-doors-closed-gpu-on');
  assert.strictEqual(rows(g).filter(e => e.controlType === 'range').length, 1, 'the cabin lights slider stays');
});

test('the_boxes_are_the_set_path', () => {
  const h = load('payload-empty-kg');
  const r = rows(h).filter(e => e.text === 'Cargo (kg)')[0];
  const el = h.agent.find(r.idx);
  let keyup = 0;
  el.addEventListener('keyup', () => { keyup++; });
  assert.strictEqual(h.agent.setValue(r.idx, '1000'), true);
  assert.strictEqual(el.value, '1000');
  assert.strictEqual(keyup, 1, 'the box commits on keyup');
});

// Enter a ZFW: the box is named with its unit and the X has a name.
test('the_zfw_entry_names_its_box_and_close_button', () => {
  const h = load('payload-enter-zfw');
  const all = rows(h);
  assert.strictEqual(all.filter(e => e.controlType === 'text' && e.text === 'Zero fuel weight (kg)').length, 1);
  const x = all.filter(e => e.text === 'Close zero fuel weight entry');
  assert.strictEqual(x.length, 1);
  assert.strictEqual(x[0].kind, 'button');
  assert.ok(all.filter(e => e.kind === 'button' && !e.text).length === 0, 'no unnamed button');
});

// The Payload page's own import reads the saved ID the Dashboard's does.
test('the_payload_import_says_why_it_cannot_run', () => {
  const listed = load('payload-empty-kg').listing().split('\n');
  const at = listed.indexOf('button|Import from SimBrief');
  assert.ok(at >= 0);
  assert.strictEqual(listed[at + 1], NOTE);
  assert.strictEqual(listed.filter(l => l === NOTE).length, 1);
});

test('the_payload_import_note_goes_once_the_pilot_id_is_set', () => {
  const h = load('payload-empty-kg');
  const id = 'SYNTHETIC-ID-0000';                       // never a real identifier
  h.document.getElementById('simbrief_ident').value = id;
  const raw = h.agent.scrape();
  assert.ok(raw.indexOf(id) < 0, 'the ID is never listed');
  assert.strictEqual(JSON.parse(raw).elements.filter(e => /Pilot ID/.test(e.text)).length, 0);
});

// The owner's ruling of 2026-11-20: the window never converts or changes the unit; when the planned
// weight (ZFW plus fuel) passes the page's own Max Weight it says so, in the page's unit.
test('says_when_the_planned_weight_is_over_the_max_weight', () => {
  const h = load('payload-empty-kg');
  valueCell(h, 'ZFW').textContent = '220209 kg';
  const note = rows(h).filter(e => e.key === 'note:max-weight');
  assert.strictEqual(note.length, 1);
  assert.strictEqual(note[0].kind, 'static');
  assert.strictEqual(note[0].text, 'Planned weight 274796 kg is over the Max Weight 230000 kg');
  const t = rows(h).map(e => e.text);
  assert.ok(t.indexOf('Fuel Wgt: 54587 kg') < t.indexOf(note[0].text), 'the note follows the planned weights');

  const l = load('payload-empty-lb');
  valueCell(l, 'ZFW').textContent = '500000 lb';
  assert.strictEqual(rows(l).filter(e => e.key === 'note:max-weight')[0].text,
    'Planned weight 620345 lb is over the Max Weight 507063 lb');
});

test('says_nothing_when_the_planned_weight_is_within_the_max_weight', () => {
  ['payload-empty-kg', 'payload-empty-lb', 'payload-boarding'].forEach(name => {
    assert.deepStrictEqual(rows(load(name)).filter(e => /over the Max Weight/.test(e.text)), [], name);
  });
  const h = load('payload-empty-kg');
  valueCell(h, 'ZFW').textContent = '175413 kg';        // 175413 + 54587 = 230000: not over
  assert.deepStrictEqual(rows(h).filter(e => /over the Max Weight/.test(e.text)), []);
});

// The speeds and the ZFW button only click the tablet's own buttons and ask nothing (Apply load asks
// first: confirm.test.js).
test('the_load_buttons_click_the_tablets_own_buttons', () => {
  [['payload-load-dialog', 'Load instantly'],
   ['payload-load-dialog', 'Load fast (up to 5 minutes)'], ['payload-enter-zfw', 'Set zero fuel weight']].forEach(([f, text]) => {
    const h = load(f);
    const r = row(h, text);
    let clicked = 0;
    h.agent.find(r.idx).addEventListener('click', () => { clicked++; });
    assert.strictEqual(h.agent.clickElement(r.idx), true);
    assert.strictEqual(clicked, 1, text);
    assert.deepStrictEqual(h.simWrites, [], text + ' writes no SimVar');
    assert.ok(!r.announceChange, text + ' announces nothing');
  });
});

// Zero fuel weight mode, as captured live after the page's own SimBrief import (the tablet's notices
// "SimBrief Weights Requested", then "SimBrief Weights Loaded", were on screen only for a moment; the
// capture holds the second). The ZFW slider has the same dead handler, so it is not offered either.
const IMPORTED = ['alert|SimBrief Weights Loaded'].concat(PAGES, [
  'heading|Payload', 'button|Import from SimBrief', 'heading|Payload',
  'static|ZFW Max 168000 kg',
  '/text|Zero fuel weight (kg)=132224',
  'static|Fuel Max 109176 kg',
  '/text|Fuel (kg)=12480',
  'button|Apply load'],
  sheet('kg', 170587, 116000, 230000, 132224, 12480, '25.5% - 4.8UP', ['static|ZFWCG 25.5%']),
  clocks('15:32', '20:32'));

test('lists_the_payload_page_after_its_simbrief_import', () => {
  assert.strictEqual(load('payload-imported').listing(), IMPORTED.join('\n'));
});

test('no_max_weight_note_after_the_import_when_within_the_max_weight', () => {
  // 132224 + 12480 = 144704, under the page's Max Weight 230000
  assert.deepStrictEqual(rows(load('payload-imported')).filter(e => e.key === 'note:max-weight'), []);
});

test('the_four_payload_sliders_are_dropped_and_a_range_elsewhere_is_kept', () => {
  const h = load('payload-imported');
  assert.deepStrictEqual(rows(h).filter(e => e.controlType === 'range'), [], 'zfwDirect is not offered');
  ['pax', 'zfw', 'fuel', 'zfwDirect'].forEach(id =>
    assert.ok(h.document.querySelector('#payloadViewer #' + id), id + ' is in the page'));
  const wrap = h.document.getElementById('payloadViewer').parentElement;
  const extra = h.document.createElement('div');
  extra.setAttribute('data-vis', '1');
  extra.innerHTML = '<input type="range" id="fuel" min="0" max="100" value="40" data-vis="1">';
  wrap.appendChild(extra);
  const ranges = rows(h).filter(e => e.controlType === 'range');
  assert.strictEqual(ranges.length, 1, 'the range outside #payloadViewer is kept');
  assert.strictEqual(ranges[0].value, '40');
});

// Checklist point 10: the page's "CG OUT OF LIMITS" is an alert when shown (no capture shows it).
test('cg_out_of_limits_is_an_alert_when_shown', () => {
  const h = load('payload-empty-kg');
  assert.deepStrictEqual(rows(h).filter(e => e.kind === 'alert'), [], 'hidden: no alert');
  const box = h.document.getElementById('cgerror');
  box.style.display = 'block';
  box.setAttribute('data-vis', '1');
  const a = rows(h).filter(e => e.kind === 'alert');
  assert.strictEqual(a.length, 1);
  assert.strictEqual(a[0].text, 'CG OUT OF LIMITS');
  assert.strictEqual(a[0].live, 'assertive');
  assert.strictEqual(a[0].key, 'alert:cgerror');
  assert.strictEqual(rows(h).filter(e => e.kind === 'alert')[0].key, 'alert:cgerror', 'the key is stable');
});

// A full-screen overlay covers the side bar and the header, so their buttons are not listed: the
// overlay's own first control is the first focusable one, and that is where the shell's focus lands.
const PAGE_LIST = ['Dashboard', 'OFP', 'Ground', 'Payload', 'Panel State', 'Take Off', 'Options'];
const pageListed = l => l.some(e => e.kind === 'button' && PAGE_LIST.some(p => e.text === p || e.text === p + ' (current page)'));

test('the_loading_speed_dialog_is_said_at_once_and_focus_starts_on_its_first_speed', () => {
  const l = rows(load('payload-load-dialog'));
  assert.strictEqual(l[0].kind, 'alert');
  assert.strictEqual(l[0].live, 'assertive');
  assert.strictEqual(l[0].text, 'Preparing Aircraft. Select Loading Speed.');
  assert.strictEqual(l[0].key, 'alert:loading-speed');
  assert.ok(!l[0].announceChange);
  const first = l.find(e => e.kind === 'button');
  assert.strictEqual(first.text, 'Load instantly');
  assert.ok(!pageListed(l), 'no page-list button');
  assert.ok(l.every(e => e.kind !== 'heading' || e.text !== 'Pages'));
});

test('enter_a_zfw_lists_no_page_list_and_no_alert', () => {
  const l = rows(load('payload-enter-zfw'));
  assert.ok(!pageListed(l));
  assert.strictEqual(l.filter(e => e.kind === 'alert').length, 0);
  assert.strictEqual(l.find(e => e.kind === 'button').text, 'Close zero fuel weight entry');
});

test('every_other_page_still_lists_the_page_list', () => {
  ['dashboard', 'ground-door1l-open', 'ofp-plan', 'options', 'panel-state', 'payload-empty-kg', 'payload-boarding',
   'takeoff-before', 'takeoff-computed', 'takeoff-runway-list-empty'].forEach(f => {
    assert.ok(pageListed(rows(load(f))), f);
  });
});
