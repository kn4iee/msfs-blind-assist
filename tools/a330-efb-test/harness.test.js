'use strict';
const test = require('node:test');
const assert = require('node:assert');
const { loadHtml, redactionLists } = require('./harness');

const PAGE = '<div id="iniEFB" data-simvars=\'{"A:SIM ON GROUND":1}\'><div id="renderer"></div></div>';

test('the SimVar stub replays the fixture and the opts override', () => {
  const h = loadHtml(PAGE, { simvars: { 'L:IS2024': 1 } });
  assert.strictEqual(h.window.SimVar.GetSimVarValue('A:SIM ON GROUND', 'bool'), 1);
  assert.strictEqual(h.window.SimVar.GetSimVarValue('L:IS2024', 'number'), 1);
  assert.strictEqual(h.window.eval("SimVar.GetSimVarValue('L:IS2024', 'number')"), 1);
});

test('the SimVar stub throws for an unrecorded name', () => {
  const h = loadHtml(PAGE);
  assert.throws(() => h.window.SimVar.GetSimVarValue('A:COVER ON:0', 'bool'), /not recorded/);
});

test('SetSimVarValue is recorded and updates the stub', () => {
  const h = loadHtml(PAGE);
  h.window.SimVar.SetSimVarValue('A:COVER ON:1', 'bool', 1);
  assert.deepStrictEqual(h.simWrites, [{ name: 'A:COVER ON:1', unit: 'bool', value: 1 }]);
  assert.strictEqual(h.window.SimVar.GetSimVarValue('A:COVER ON:1', 'bool'), 1);
});

test('listing() lists the agent\'s elements, one a line', () => {
  const h = loadHtml(PAGE, { autoVis: true });
  const text = h.listing();
  assert.strictEqual(typeof text, 'string');
  assert.ok(text.length > 0);
});

test('a captured toast beside the root is listed once as an alert', () => {
  const html = PAGE +
    '<div class="notie-container" data-vis="1" data-rect="0,0,10,10"><div class="notie-textbox" data-vis="1">' +
    '<div class="notie-textbox-inner" data-vis="1">GPU Removed</div></div></div>';
  const h = loadHtml(html, { autoVis: true });
  assert.strictEqual(h.document.querySelectorAll('#iniEFB .notie-container').length, 0);
  const lines = h.listing().split('\n').filter(l => l === 'alert|GPU Removed');
  assert.strictEqual(lines.length, 1);
});

test('every list in capture.js parses as the array it should be', () => {
  const l = redactionLists();
  assert.deepStrictEqual(l.ids, ['simbrief_ident', 'simbrief', 'hoppie']);
  assert.ok(Array.isArray(l.sections));
  assert.ok(Array.isArray(l.keep));
  assert.deepStrictEqual(l.keepSections, ['#throttlePanel']);
  assert.strictEqual(l.simvars.length, 8);
  for (const e of l.simvars) {
    assert.ok(Array.isArray(e) && e.length === 2 && typeof e[0] === 'string');
    assert.ok(e[1] === 'number' || e[1] === 'bool');
  }
  assert.deepStrictEqual(l.simvars.map(e => e[0]), ['L:IS2024', 'A:SIM ON GROUND', 'A:COVER ON:0', 'A:COVER ON:1',
    'A:COVER ON:2', 'L:INI_GPU_AVAIL', 'L:INI_CHOCKS_ENABLED', 'L:INI_COVERS_ENABLED']);
});
