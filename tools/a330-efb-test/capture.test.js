'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const { JSDOM } = require('jsdom');
const { loadHtml, CAPTURE } = require('./harness');

const PLAN = Array.from({ length: 120 }, (_, i) => 'plan line ' + (i + 1)).join('\n');

const PAGE =
  '<div id="iniEFB"><div id="renderer">' +
  '<div id="dashboardWrap" class="visiblePage">' +
  '<button id="go">Go</button>' +
  '<input id="plain" type="text" value="attr">' +
  '<input id="simbrief_ident" type="text">' +
  '<input id="hoppie" type="text">' +
  '<input id="emptyone" type="text">' +
  '<input id="pw" type="password">' +
  '<input id="chk" type="checkbox">' +
  '<input id="chk2" type="checkbox" checked>' +
  '<textarea id="note"></textarea>' +
  '<select id="sel"><option value="1" selected>One</option><option value="2">Two</option></select>' +
  '<div id="secbox"><input id="in_section" type="text"></div>' +
  '<div id="options"><input id="mystery" type="text"><input id="notype"><input id="keepme" type="text">' +
  '<input id="opt_chk" type="checkbox"><input id="opt_range" type="range" value="7"><textarea id="opt_note"></textarea>' +
  '<div id="throttlePanel"><input type="number" id="buffer_l"><input type="number"><input id="simbrief" type="text"></div></div>' +
  '</div>' +
  '<div id="hiddenWrap" class="hiddenPage" data-vis="0"><button id="nope">Hidden</button></div>' +
  '<div id="OFPViewer" class="hiddenPage"><div id="ofp"><pre>' + PLAN + '</pre></div></div>' +
  '</div></div>' +
  '<div class="notie-container"><div class="notie-textbox"><div class="notie-textbox-inner">GPU Removed</div></div></div>';

// Run capture.js on a live page; sections optionally replaces the (empty) REDACT_SECTIONS list.
function capture(sections, keep) {
  const h = loadHtml(PAGE, { autoVis: true });
  const d = h.document;
  d.getElementById('plain').value = 'typed';
  d.getElementById('simbrief_ident').value = 'SB-123456';
  d.getElementById('hoppie').value = 'logon-code';
  d.getElementById('pw').value = 'hunter2';
  d.getElementById('chk').checked = true;
  d.getElementById('chk2').checked = false;
  d.getElementById('note').value = 'pilot wrote this';
  d.getElementById('sel').value = '2';
  d.getElementById('in_section').value = 'third-party-secret';
  d.getElementById('mystery').value = 'unknown-field-value';
  d.getElementById('notype').value = 'no-type-value';
  d.getElementById('keepme').value = 'kept-value';
  d.getElementById('opt_note').value = 'typed note';
  d.getElementById('opt_chk').checked = true;
  d.getElementById('buffer_l').value = '12';
  d.querySelector('#throttlePanel input:nth-child(2)').value = '30';
  d.getElementById('simbrief').value = 'pilot-id-9';
  h.simvars('A:SIM ON GROUND', 1);
  let src = fs.readFileSync(CAPTURE, 'utf8');
  if (sections) src = src.replace(/var REDACT_SECTIONS = \[[\s\S]*?\];/, 'var REDACT_SECTIONS = ' + JSON.stringify(sections) + ';');
  if (keep) src = src.replace(/var KEEP_IDS = \[[\s\S]*?\];/, 'var KEEP_IDS = ' + JSON.stringify(keep) + ';');
  const before = d.documentElement.outerHTML;
  const props = ['plain', 'simbrief_ident', 'chk', 'chk2', 'note', 'sel'].map(i => d.getElementById(i)).map(e => [e.value, e.checked]);
  const html = h.window.eval(src);
  assert.strictEqual(d.documentElement.outerHTML, before, 'live DOM must be unchanged');
  assert.deepStrictEqual(
    ['plain', 'simbrief_ident', 'chk', 'chk2', 'note', 'sel'].map(i => d.getElementById(i)).map(e => [e.value, e.checked]), props);
  assert.deepStrictEqual(h.simWrites, [], 'capture must never write a sim variable');
  return new JSDOM(html).window.document;
}

test('stamps data-vis and data-rect from the live element', () => {
  const c = capture();
  assert.strictEqual(c.getElementById('go').getAttribute('data-vis'), '1');
  assert.strictEqual(c.getElementById('go').getAttribute('data-rect'), '0,0,100,20');
  assert.strictEqual(c.getElementById('nope').hasAttribute('data-vis'), false);
  assert.strictEqual(c.getElementById('nope').getAttribute('data-rect'), '0,0,0,0');
  assert.strictEqual(c.getElementById('iniEFB').getAttribute('data-vis'), '1');
});

test('copies live values, checked state and selected option into attributes', () => {
  const c = capture();
  assert.strictEqual(c.getElementById('plain').getAttribute('value'), 'typed');
  assert.strictEqual(c.getElementById('chk').hasAttribute('checked'), true);
  assert.strictEqual(c.getElementById('chk2').hasAttribute('checked'), false);
  assert.strictEqual(c.getElementById('note').getAttribute('value'), 'pilot wrote this');
  assert.strictEqual(c.getElementById('note').textContent, 'pilot wrote this');
  const opts = c.querySelectorAll('#sel option');
  assert.strictEqual(opts[0].hasAttribute('selected'), false);
  assert.strictEqual(opts[1].hasAttribute('selected'), true);
});

test('redacts password fields, listed ids and listed sections; leaves empty fields empty', () => {
  const c = capture(['#secbox']);
  assert.strictEqual(c.getElementById('simbrief_ident').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('hoppie').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('pw').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('in_section').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('plain').getAttribute('value'), 'typed');
  assert.strictEqual(c.getElementById('emptyone').getAttribute('value'), '');
});

test('without a section list the section field is not redacted', () => {
  const c = capture();
  assert.strictEqual(c.getElementById('in_section').getAttribute('value'), 'third-party-secret');
});

test('records the sim variables it can read in data-simvars, skipping failed reads', () => {
  const c = capture();
  const snap = JSON.parse(c.getElementById('iniEFB').getAttribute('data-simvars'));
  assert.strictEqual(snap['A:SIM ON GROUND'], 1);
  assert.strictEqual('L:IS2024' in snap, false, 'a variable the page cannot read is left out');
});

test('every typed field under #options is redacted unless KEEP_IDS names it', () => {
  const c = capture(null, ['keepme']);
  assert.strictEqual(c.getElementById('mystery').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('notype').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('opt_note').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('opt_note').textContent, 'REDACTED');
  assert.strictEqual(c.getElementById('keepme').getAttribute('value'), 'kept-value');
  assert.strictEqual(c.getElementById('opt_chk').hasAttribute('checked'), true);
  assert.strictEqual(c.getElementById('opt_range').getAttribute('value'), '7');
  assert.strictEqual(c.getElementById('plain').getAttribute('value'), 'typed', 'outside #options the rule does not apply');
});

test('keeps the notie toast outside the root, after the root, stamped like the root', () => {
  const c = capture();
  const kids = c.body.children;
  assert.strictEqual(kids.length, 2);
  assert.strictEqual(kids[0].id, 'iniEFB');
  assert.ok(kids[1].classList.contains('notie-container'));
  const inner = kids[1].querySelector('.notie-textbox-inner');
  assert.strictEqual(inner.textContent, 'GPU Removed');
  assert.strictEqual(inner.getAttribute('data-vis'), '1');
  assert.strictEqual(inner.getAttribute('data-rect'), '0,0,100,20');
  assert.strictEqual(c.querySelectorAll('.notie-container').length, 1);
});

test('fields under the KEEP_SECTIONS match keep their values, but REDACT_IDS still wins there', () => {
  const c = capture();
  assert.strictEqual(c.getElementById('buffer_l').getAttribute('value'), '12');
  assert.strictEqual(c.querySelector('#throttlePanel input:nth-child(2)').getAttribute('value'), '30');
  assert.strictEqual(c.getElementById('simbrief').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('mystery').getAttribute('value'), 'REDACTED', 'outside the kept section');
});

test('cuts the OFP plan to its first 53 lines on the clone, never on the live page', () => {
  const c = capture();   // capture() already asserts the live DOM is unchanged
  const lines = c.querySelector('#ofp pre').textContent.split('\n');
  assert.strictEqual(lines.length, 53);
  assert.strictEqual(lines[0], 'plan line 1');
  assert.strictEqual(lines[52], 'plan line 53');
  const live = loadHtml(PAGE, { autoVis: true });
  assert.strictEqual(live.document.querySelector('#ofp pre').textContent.split('\n').length, 120);
});

test('with the shipped (empty) KEEP_IDS an unknown Options field is redacted', () => {
  const c = capture();
  assert.strictEqual(c.getElementById('mystery').getAttribute('value'), 'REDACTED');
  assert.strictEqual(c.getElementById('keepme').getAttribute('value'), 'REDACTED');
});
