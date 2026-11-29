// Captures the iniBuilds A330 tablet as a fixture. ES5 ONLY (Coherent GT is Chromium 49: var, no
// arrow functions, no template literals, no includes/Array.from/Object.assign).
//   tools/coherent-eval.ps1 -Title iniEfbA330 -PreFile MSFSBlindAssist/Resources/coherent-a330-efb-agent.js -ExprFile tools/a330-efb-test/capture.js
// Returns the root's outerHTML from a deep CLONE; the live page is never touched.
(function () {
  // The ONE place the redaction lists live (secrets.test.js reads them from this file's text, so
  // keep each list a plain 'quoted' string array, with no quote marks inside comments).
  // REDACT_IDS: the SimBrief pilot ID and the Hoppie logon code fields.
  var REDACT_IDS = ['simbrief_ident', 'simbrief', 'hoppie'];
  // REDACT_SECTIONS: CSS selectors; every input under a match is redacted. Task 2 fills this with
  // the Options page's third-party section once that page is captured.
  var REDACT_SECTIONS = [];
  // SIMVARS: the sim variables the agent reads (name, unit). Read-only here: this file never writes
  // one. The values land in the clone root's data-simvars attribute, which the harness replays.
  var SIMVARS = [
    ['L:IS2024', 'number'], ['A:SIM ON GROUND', 'bool'],
    ['A:COVER ON:0', 'bool'], ['A:COVER ON:1', 'bool'], ['A:COVER ON:2', 'bool'],
    ['L:INI_GPU_AVAIL', 'number'], ['L:INI_CHOCKS_ENABLED', 'number'], ['L:INI_COVERS_ENABLED', 'number']
  ];

  var A = window.__MSFSBA_A330_EFB;
  if (!A) return 'NO_AGENT';
  var root = A.findRoot();
  if (!root) return 'NO_ROOT';
  var clone = root.cloneNode(true);

  // Geometry and visibility come from the LIVE element, written onto its clone (same order).
  function stamp(live, copy) {
    copy.removeAttribute('data-vis');
    try {
      if (A.isVisible && A.isVisible(live)) copy.setAttribute('data-vis', '1');
      var r = live.getBoundingClientRect();
      copy.setAttribute('data-rect', Math.round(r.top) + ',' + Math.round(r.left) + ',' + Math.round(r.right) + ',' + Math.round(r.bottom));
    } catch (e) {}
  }

  // outerHTML drops live properties, so write what the tablet shows into attributes.
  function copyState(live, copy) {
    var tag = live.tagName;
    if (tag === 'INPUT') {
      var type = String(live.type || '').toLowerCase();
      if (type === 'checkbox' || type === 'radio') {
        if (live.checked) copy.setAttribute('checked', 'checked'); else copy.removeAttribute('checked');
      } else {
        copy.setAttribute('value', live.value);
      }
    } else if (tag === 'TEXTAREA') {
      copy.setAttribute('value', live.value);
      copy.textContent = live.value;
    } else if (tag === 'OPTION') {
      if (live.selected) copy.setAttribute('selected', 'selected'); else copy.removeAttribute('selected');
    }
  }

  stamp(root, clone);
  copyState(root, clone);
  var liveAll = root.getElementsByTagName('*');
  var cloneAll = clone.getElementsByTagName('*');
  for (var i = 0; i < liveAll.length; i++) {
    stamp(liveAll[i], cloneAll[i]);
    copyState(liveAll[i], cloneAll[i]);
  }

  // Sim variables: a failed read is left out.
  var snapshot = {};
  for (var v = 0; v < SIMVARS.length; v++) {
    try { snapshot[SIMVARS[v][0]] = SimVar.GetSimVarValue(SIMVARS[v][0], SIMVARS[v][1]); } catch (e) {}
  }
  clone.setAttribute('data-simvars', JSON.stringify(snapshot));

  // Redaction: a non-empty value becomes REDACTED (an empty field stays empty, as the tablet shows).
  function redact(el) {
    var tag = el.tagName;
    if (tag !== 'INPUT' && tag !== 'TEXTAREA') return;
    var val = el.getAttribute('value');
    if (val === null || val === '') return;
    el.setAttribute('value', 'REDACTED');
    if (tag === 'TEXTAREA') el.textContent = 'REDACTED';
  }
  var fields = clone.querySelectorAll('input, textarea');
  for (var f = 0; f < fields.length; f++) {
    var fl = fields[f];
    var isPassword = fl.tagName === 'INPUT' && String(fl.getAttribute('type') || '').toLowerCase() === 'password';
    if (isPassword || REDACT_IDS.indexOf(fl.id) >= 0) redact(fl);
  }
  for (var s = 0; s < REDACT_SECTIONS.length; s++) {
    var sections = clone.querySelectorAll(REDACT_SECTIONS[s]);
    for (var k = 0; k < sections.length; k++) {
      redact(sections[k]);
      var inner = sections[k].querySelectorAll('input, textarea');
      for (var n = 0; n < inner.length; n++) redact(inner[n]);
    }
  }
  return clone.outerHTML;
})()
