'use strict';
const test = require('node:test');
const assert = require('node:assert');
const { loadHtml } = require('./harness');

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
