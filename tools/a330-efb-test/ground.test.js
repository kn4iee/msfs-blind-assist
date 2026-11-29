'use strict';
// The Ground page against the EFB checklist (spec section 4; the table in
// docs/a330/evidence/07-efb.md, "Task 3: the pages against the EFB checklist"). Four captures: doors
// closed with the GPU on, door 1L open, the GPU off (door 1L open too), and the tablet's notice.
const test = require('node:test');
const assert = require('node:assert');
const { load } = require('./harness');

// What a sighted pilot sees on the captured Ground page (the yardstick), top to bottom, doors closed,
// GPU connected, chocks and both covers on.
const GOLDEN = [
  'heading|Pages',
  'button|Dashboard',
  'button|OFP',
  'button|Ground (current page)',
  'button|Payload',
  'button|Panel State',
  'button|Take Off',
  'button|Options',
  'heading|Ground',
  'heading|Door Control',
  'button|Door 1L: closed',
  'button|Door 1R: closed',
  'button|Door 2L: closed',
  'button|Door 2R: closed',
  'button|Door 3L: closed',
  'button|Door 3R: closed',
  'button|Door 4L: closed',
  'button|Door 4R: closed',
  'button|Forward cargo door: closed',
  'button|Aft cargo door: closed',
  'button|Bulk cargo door: closed',
  'heading|Configs',
  'button|Close all doors',
  'button|Doors to loading configuration',
  'heading|CABIN LIGHTS',
  '/range|Cabin lights=0',
  'heading|Equipment',
  'button|GPU: connected',
  'button|Chocks: placed',
  'button|Engine Covers: on',
  'button|Pitot Covers: on',
  'button|Toggle jetway',
  'button|Toggle catering',
  'button|Toggle luggage',
  'heading|Pushback',
  'button|Pushback left',
  'button|Pushback stop',
  'button|Pushback right',
  'button|Pushback straight',
  'static|Local time: 14:29',
  'static|Zulu time: 19:29'
];

const swap = (list, from, to) => list.map(l => l === from ? to : l);
const OPEN = swap(GOLDEN, 'button|Door 1L: closed', 'button|Door 1L: open');
const GPU_OFF = swap(OPEN, 'button|GPU: connected', 'button|GPU: not connected');
// The notice capture: the tablet's alert first, the clocks a minute or three later.
const NOTICE = ['alert|GPU Available'].concat(
  GOLDEN.map(l => l === 'static|Local time: 14:29' ? 'static|Local time: 14:32'
    : l === 'static|Zulu time: 19:29' ? 'static|Zulu time: 19:32' : l));

const rows = h => { h.agent._dirty = true; return JSON.parse(h.agent.scrape()).elements; };   // a repeat scrape reads "unchanged"
const row = (h, text) => {
  const r = rows(h).filter(e => e.text === text);
  assert.strictEqual(r.length, 1, 'one row "' + text + '"');
  return r[0];
};

test('lists_the_ground_page_as_the_tablet_shows_it', () => {
  assert.strictEqual(load('ground-doors-closed-gpu-on').listing(), GOLDEN.join('\n'));
});

test('lists_an_open_door_as_open', () => {
  assert.strictEqual(load('ground-door1l-open').listing(), OPEN.join('\n'));
});

test('lists_the_gpu_off', () => {
  assert.strictEqual(load('ground-gpu-off').listing(), GPU_OFF.join('\n'));
});

test('lists_the_gpu_notice_once_as_an_alert', () => {
  const listed = load('ground-gpu-on-notice').listing();
  assert.strictEqual(listed, NOTICE.join('\n'));
  assert.strictEqual(listed.split('\n').filter(l => l === 'alert|GPU Available').length, 1);
});

// Point 7: the tablet's own notice confirms a GPU press ("GPU Available" / "GPU Removed", measured
// 2026-11-29 on both presses), so the GPU row does not also announce its change. A door shows no
// notice, so its row does. The cover rows belong to the temporary press ([INI-9]) and stay as they were.
test('a_press_is_confirmed_once', () => {
  const h = load('ground-doors-closed-gpu-on');
  assert.ok(!row(h, 'GPU: connected').announceChange, 'the GPU row carries no announceChange');
  assert.strictEqual(row(h, 'Door 1L: closed').announceChange, true);
  assert.strictEqual(row(h, 'Forward cargo door: closed').announceChange, true);
  for (const t of ['Chocks: placed', 'Engine Covers: on', 'Pitot Covers: on']) {
    assert.strictEqual(row(h, t).announceChange, true, t + ' is as before');
  }
});

// Point 2: the two cover buttons share one element id (groundEquip_COVERS); each row reads its own
// label, has its own key and presses its own cover, and no table keyed by id drops one.
test('the_two_cover_rows_are_told_apart', () => {
  const h = load('ground-doors-closed-gpu-on');
  const ids = Array.from(h.document.querySelectorAll('#groundEquip_COVERS')).length;
  assert.strictEqual(ids, 2, 'the fixture holds two buttons with the one id');
  const eng = row(h, 'Engine Covers: on');
  const pit = row(h, 'Pitot Covers: on');
  assert.strictEqual(eng.key, 'equip:groundEquip_COVERS:Engine Covers');
  assert.strictEqual(pit.key, 'equip:groundEquip_COVERS:Pitot Covers');
  assert.notStrictEqual(eng.key, pit.key);
  assert.notStrictEqual(eng.idx, pit.idx);
  assert.strictEqual(row(h, 'Chocks: placed').key, 'equip:groundEquip_CHOCKS:Chocks');
  // each row's state is its own cover's: switch the pitot cover off, the engine row is unmoved
  h.simvars('A:COVER ON:2', 0);
  const after = rows(h).map(e => e.text);
  assert.ok(after.indexOf('Engine Covers: on') >= 0);
  assert.ok(after.indexOf('Pitot Covers: off') >= 0);
});

// What a press does today, pinned for the plan that removes the temporary cover press ([INI-9]): each
// cover row writes its own A:COVER ON:n through the sim, and the GPU and door rows write no SimVar,
// they click the tablet's own button.
test('each_cover_row_presses_its_own_cover', () => {
  const want = { 'Chocks: placed': 0, 'Engine Covers: on': 1, 'Pitot Covers: on': 2 };
  Object.keys(want).forEach(text => {
    const h = load('ground-doors-closed-gpu-on');
    assert.strictEqual(h.agent.clickElement(row(h, text).idx), true);
    assert.strictEqual(h.simWrites.length, 1, text);
    assert.deepStrictEqual(h.simWrites[0], { name: 'A:COVER ON:' + want[text], unit: 'bool', value: 0 });
  });
});

test('the_gpu_and_door_rows_click_the_tablets_own_button', () => {
  ['GPU: connected', 'Door 1L: closed', 'Forward cargo door: closed'].forEach(text => {
    const h = load('ground-doors-closed-gpu-on');
    const r = row(h, text);
    let clicked = 0;
    const el = h.agent.find(r.idx);
    el.addEventListener('click', () => { clicked++; });
    assert.strictEqual(h.agent.clickElement(r.idx), true);
    assert.strictEqual(clicked, 1, text);
    assert.deepStrictEqual(h.simWrites, [], text + ' writes no SimVar');
  });
});
