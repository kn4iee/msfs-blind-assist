'use strict';
// Offline harness for the iniBuilds A330 EFB agent (MSFSBlindAssist/Resources/coherent-a330-efb-agent.js).
// A fixture is the #iniEFB element's outerHTML, captured live by capture.js. Visible elements carry
// data-vis="1" (anything without it is hidden), data-rect="top,left,right,bottom", and the root
// carries data-simvars, a JSON object of the sim variables the agent reads.
const fs = require('fs');
const path = require('path');
const { JSDOM } = require('jsdom');

const AGENT = path.join(__dirname, '..', '..', 'MSFSBlindAssist', 'Resources', 'coherent-a330-efb-agent.js');
const CAPTURE = path.join(__dirname, 'capture.js');

// Load fixture HTML and the real agent into jsdom.
// opts.autoVis   small synthetic fixture: mark every element under #iniEFB visible unless it or an
//                ancestor has class "hidden" or data-vis="0"
// opts.simvars   {name: value} sim variables, overriding or adding to the fixture's data-simvars
function loadHtml(html, opts) {
  opts = opts || {};
  const dom = new JSDOM('<!DOCTYPE html><html><body>' + html + '</body></html>');
  const { window } = dom;
  const doc = window.document;
  global.window = window; global.document = doc;
  // window.eval() resolves bare identifiers against the Node global (a jsdom quirk): expose
  // MutationObserver so the agent's dirty gate is not silently disabled (same as the MD-11 harness).
  global.MutationObserver = window.MutationObserver;

  const root = doc.getElementById('iniEFB');
  if (opts.autoVis) {
    const mark = (el, hiddenAbove) => {
      const hidden = hiddenAbove || el.classList.contains('hidden') || el.getAttribute('data-vis') === '0';
      if (hidden) el.removeAttribute('data-vis'); else el.setAttribute('data-vis', '1');
      for (const c of el.children) mark(c, hidden);
    };
    if (root) mark(root, false);
    for (const t of doc.querySelectorAll('.notie-container')) if (!(root && root.contains(t))) mark(t, false);
  }

  const vis = el => el.getAttribute && el.getAttribute('data-vis') === '1';
  // The agent judges visibility by style only (class hiddenPage, then computed display/visibility),
  // so computed style comes from data-vis. Elements outside #iniEFB (html, body) are always shown.
  // The notie toasts the capture keeps sit beside the root in body, and are judged by data-vis too.
  const inRoot = el => (!!root && root.contains(el)) || !!(el.closest && el.closest('.notie-container'));

  window.getComputedStyle = function (el) {
    const shown = !inRoot(el) || vis(el);
    return { display: shown ? 'block' : 'none', visibility: 'visible', opacity: '1' };
  };
  window.Element.prototype.getBoundingClientRect = function () {
    const r = this.getAttribute('data-rect') || (vis(this) ? '0,0,100,20' : '0,0,0,0');
    const p = r.split(',').map(Number);
    return { top: p[0], left: p[1], right: p[2], bottom: p[3], width: p[2] - p[1], height: p[3] - p[0], x: p[1], y: p[0] };
  };

  // jsdom has no innerText. Chromium's skips display:none subtrees, breaks lines around block
  // elements and applies text-transform: all three emulated, as in the MD-11 harness.
  const BLOCK = new Set(['P', 'DIV', 'H1', 'H2', 'H3', 'H4', 'H5', 'H6', 'LI', 'UL', 'OL', 'PRE', 'HR', 'TR', 'TABLE', 'SECTION', 'LABEL']);
  function hasUpper(el) {
    for (let n = el; n && n.nodeType === 1; n = n.parentElement) if (n.classList.contains('uppercase')) return true;
    return false;
  }
  Object.defineProperty(window.HTMLElement.prototype, 'innerText', {
    configurable: true,
    get() {
      let s = '';
      (function walk(n, up) {
        for (const c of n.childNodes) {
          if (c.nodeType === 3) s += up ? c.data.toUpperCase() : c.data;
          else if (c.nodeType === 1 && c.tagName === 'BR') s += '\n';
          else if (c.nodeType === 1 && vis(c)) {
            const block = BLOCK.has(c.tagName);
            if (block) s += '\n';
            walk(c, up || c.classList.contains('uppercase'));
            if (block) s += '\n';
          }
        }
      })(this, hasUpper(this));
      return s;
    }
  });

  // The sim variables the agent reads through SimVar.GetSimVarValue. A name the fixture does not
  // hold throws, as a failed read does on the live page, so a test notices an unrecorded read.
  const values = {};
  try { Object.assign(values, JSON.parse((root && root.getAttribute('data-simvars')) || '{}')); } catch (e) { /* none */ }
  Object.assign(values, opts.simvars || {});
  const simWrites = [];
  const SimVar = {
    GetSimVarValue(name) {
      if (!Object.prototype.hasOwnProperty.call(values, name)) throw new Error('sim variable not recorded: ' + name);
      return values[name];
    },
    SetSimVarValue(name, unit, value) {
      simWrites.push({ name, unit, value });
      values[name] = value;
      return Promise.resolve();
    }
  };
  window.SimVar = SimVar;
  global.SimVar = SimVar;

  window.eval(fs.readFileSync(AGENT, 'utf8'));
  const agent = window.__MSFSBA_A330_EFB;
  return {
    agent, document: doc, window, simWrites,
    listing: () => listing(agent),
    simvars: (name, value) => { values[name] = value; }   // set a sim variable mid-test
  };
}

function load(fixtureName, opts) {
  return loadHtml(fs.readFileSync(path.join(__dirname, 'fixtures', fixtureName + '.html'), 'utf8'), opts);
}

// One string a element, in the shape the golden listings compare against.
function listing(agent) {
  const r = JSON.parse(agent.scrape());
  if (!r.ok) throw new Error('scrape failed: ' + r.error);
  return r.elements.map(e =>
    (e.kind || ('/' + e.controlType)) + '|' + e.text + (e.value ? '=' + e.value : '') + (e.disabled ? ' [disabled]' : '')
  ).join('\n');
}

// The lists live in capture.js and nowhere else. Each is a JSON array literal closed by "];" at the
// end of a line; one that is missing or does not parse throws, naming the list.
function redactionLists() {
  const text = fs.readFileSync(CAPTURE, "utf8");
  function list(name) {
    const m = new RegExp("var " + name + " = (\\[[\\s\\S]*?\\]);").exec(text);
    if (!m) throw new Error("capture.js: list " + name + " not found");
    let v;
    try { v = JSON.parse(m[1]); } catch (e) { throw new Error("capture.js: list " + name + " is not a JSON array: " + e.message); }
    if (!Array.isArray(v)) throw new Error("capture.js: list " + name + " is not an array");
    return v;
  }
  return { ids: list("REDACT_IDS"), sections: list("REDACT_SECTIONS"), keep: list("KEEP_IDS"), keepSections: list("KEEP_SECTIONS"),simvars: list("SIMVARS") };
}

module.exports = { load, loadHtml, listing, redactionLists, CAPTURE };
