'use strict';
// The tablet's notices (notie toasts appended to <body>), on every page: checklist point 6. Measured
// 2026-11-29 on the SimBrief download: "SimBrief Plan Requested" stayed about half a second and the
// error after it about 3.3 s, while BA's window polls every 600 ms (1500 ms when idle).
const test = require('node:test');
const assert = require('node:assert');
const { loadHtml } = require('./harness');

const PAGE = '<div id="iniEFB"><div id="renderer"><div class="visiblePage"><div id="dashboard">' +
  '<p>Flight Details</p></div></div></div></div>';
const BASE = ['heading|Dashboard', 'static|Flight Details'];

const tick = () => new Promise(resolve => setImmediate(resolve));
const scrape = h => {
  const r = JSON.parse(h.agent.scrape());
  assert.ok(r.ok && r.elements, 'a full scrape');
  return r.elements;
};
const lines = els => els.map(e => (e.kind || ('/' + e.controlType)) + '|' + e.text).join('\n');
const alertKeys = els => els.filter(e => e.kind === 'alert').map(e => e.key);

// A notice as notie draws it: appended straight to <body>, a fresh element for every appearance.
let seq = 0;
function showNotice(doc, text) {
  const n = doc.createElement('div');
  n.id = 'notie-synthetic-' + (++seq);
  n.className = 'notie-textbox notie-background-info notie-alert notie-container';
  n.setAttribute('data-vis', '1');
  const inner = doc.createElement('div');
  inner.className = 'notie-textbox-inner';
  inner.setAttribute('data-vis', '1');
  inner.textContent = text;
  n.appendChild(inner);
  doc.body.appendChild(n);
  return n;
}

function later(ms, fn) {
  const real = Date.now;
  Date.now = () => real() + ms;
  try { return fn(); } finally { Date.now = real; }
}

test('a_notice_shorter_than_a_poll_is_still_read', async () => {
  const h = loadHtml(PAGE, { autoVis: true });
  assert.strictEqual(lines(scrape(h)), BASE.join('\n'));

  const n = showNotice(h.document, 'SimBrief Plan Requested');   // shown and gone between two polls
  await tick();
  n.remove();
  await tick();

  const first = scrape(h);
  assert.strictEqual(lines(first), ['alert|SimBrief Plan Requested'].concat(BASE).join('\n'));
  const second = scrape(h);                                       // the next poll: the same one notice
  assert.strictEqual(lines(second), lines(first));
  assert.deepStrictEqual(alertKeys(second), alertKeys(first));

  assert.strictEqual(later(10000, () => lines(scrape(h))), BASE.join('\n'), 'let go a few seconds after it went');
});

// The scrape disconnects the observer while it reads, and disconnect() drops records not yet delivered.
test('a_notice_gone_before_the_observer_ran_is_still_read', () => {
  const h = loadHtml(PAGE, { autoVis: true });
  showNotice(h.document, 'SimBrief Plan Requested').remove();    // no tick: its record is still queued
  assert.strictEqual(lines(scrape(h)), ['alert|SimBrief Plan Requested'].concat(BASE).join('\n'));
});

test('a_notice_on_screen_is_listed_once', async () => {
  const h = loadHtml(PAGE, { autoVis: true });
  showNotice(h.document, 'GPU Removed');
  await tick();
  const els = scrape(h);
  assert.strictEqual(lines(els), ['alert|GPU Removed'].concat(BASE).join('\n'));
  assert.strictEqual(els[0].live, 'assertive');
});

test('the_same_notice_shown_again_is_read_again', async () => {
  const h = loadHtml(PAGE, { autoVis: true });
  const n = showNotice(h.document, 'GPU Removed');
  await tick();
  const first = alertKeys(scrape(h));
  n.remove();
  showNotice(h.document, 'GPU Removed');                         // a second appearance, same words
  await tick();
  const els = scrape(h);
  assert.strictEqual(lines(els), ['alert|GPU Removed'].concat(BASE).join('\n'));
  assert.strictEqual(alertKeys(els).length, 1);
  assert.notStrictEqual(alertKeys(els)[0], first[0], 'a new appearance is a new notice');
});
