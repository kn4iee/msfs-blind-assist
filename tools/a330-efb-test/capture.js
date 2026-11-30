// Captures the iniBuilds A330 tablet as a fixture. ES5 ONLY (Coherent GT is Chromium 49: var, no
// arrow functions, no template literals, no includes/Array.from/Object.assign).
//   tools/coherent-eval.ps1 -Title iniEfbA330 -PreFile MSFSBlindAssist/Resources/coherent-a330-efb-agent.js -ExprFile tools/a330-efb-test/capture.js
// Returns the root's outerHTML from a deep CLONE; the live page is never touched.
(function () {
  // The ONE place the lists live: secrets.test.js and harness.js read them from this file with
  // JSON.parse, so each is a JSON array literal (double quotes, no comments inside the brackets,
  // closed by "];" at the end of a line) and a list that does not parse fails the tests loudly.
  //
  // REDACT_IDS: the SimBrief pilot ID and the Hoppie logon code fields. Redacted anywhere.
  var REDACT_IDS = ["simbrief_ident", "simbrief", "hoppie"];
  //
  // REDACT_SECTIONS: CSS selectors; every input under a match is redacted, anywhere. Task 2 fills
  // this with the Options page third-party section once that page is captured.
  var REDACT_SECTIONS = [];
  //
  // KEEP_IDS: ids of typed fields under #options (the Options page) that are NOT redacted. Every
  // other typed field there is redacted, because an Options field may hold something the pilot
  // typed for a third party. Task 2 adds only fields proven not to hold such a thing.
  var KEEP_IDS = [];
  //
  // KEEP_SECTIONS: CSS selectors; a typed field under #options that sits under a match is NOT
  // redacted either (REDACT_IDS, REDACT_SECTIONS and password fields still win). #throttlePanel:
  // throttle-axis calibration percentages (measured 2026-11-29: twelve number boxes, nothing a
  // pilot types for a third party).
  var KEEP_SECTIONS = ["#throttlePanel"];
  //
  // OFP_MAX_LINES: every pre under the OFP page is cut to this many lines on the clone: the
  // plan's header, weights and fuel. The route starts after it (measured 2026-11-29), and a
  // route is never put in a fixture. Before committing a plan, redact it by hand (README).
  var OFP_MAX_LINES = 53;
  //
  // SIMVARS: [name, unit] of the sim variables the agent reads. Read-only here: this file never
  // writes one. The values land in the clone root data-simvars attribute, which the harness replays.
  var SIMVARS = [
    ["L:IS2024", "number"], ["A:SIM ON GROUND", "bool"],
    ["A:COVER ON:0", "bool"], ["A:COVER ON:1", "bool"], ["A:COVER ON:2", "bool"],
    ["L:INI_GPU_AVAIL", "number"], ["L:INI_CHOCKS_ENABLED", "number"], ["L:INI_COVERS_ENABLED", "number"]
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

  // Stamp and copy state across a live subtree and its clone (same element order).
  function stampTree(live, copy) {
    stamp(live, copy);
    copyState(live, copy);
    var liveAll = live.getElementsByTagName('*');
    var cloneAll = copy.getElementsByTagName('*');
    for (var i = 0; i < liveAll.length; i++) {
      stamp(liveAll[i], cloneAll[i]);
      copyState(liveAll[i], cloneAll[i]);
    }
  }
  stampTree(root, clone);

  // The tablet's notices (notie toasts) are appended straight to body, outside the root; the agent
  // reads them from the document, so they ride along after the root, treated the same way.
  var trees = [clone];
  var toasts = document.querySelectorAll('.notie-container');
  for (var t = 0; t < toasts.length; t++) {
    if (root.contains(toasts[t])) continue;
    var toastClone = toasts[t].cloneNode(true);
    stampTree(toasts[t], toastClone);
    trees.push(toastClone);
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
  var TYPED = { "": 1, text: 1, password: 1, number: 1, email: 1, search: 1, tel: 1, url: 1 };
  function inKeptSection(tree, el) {
    for (var q = 0; q < KEEP_SECTIONS.length; q++) {
      var kept = tree.querySelectorAll(KEEP_SECTIONS[q]);
      for (var m = 0; m < kept.length; m++) if (kept[m].contains(el)) return true;
    }
    return false;
  }
  function cutPlan(tree) {
    var pres = tree.querySelectorAll('#OFPViewer pre, #ofp_viewer pre, #ofp pre');
    for (var p = 0; p < pres.length; p++) {
      var lines = pres[p].textContent.split('\n');
      if (lines.length > OFP_MAX_LINES) pres[p].textContent = lines.slice(0, OFP_MAX_LINES).join('\n');
    }
  }
  function redactTree(tree) {
    cutPlan(tree);
    var fields = tree.querySelectorAll('input, textarea');
    for (var f = 0; f < fields.length; f++) {
      var fl = fields[f];
      var isPassword = fl.tagName === 'INPUT' && String(fl.getAttribute('type') || '').toLowerCase() === 'password';
      if (isPassword || REDACT_IDS.indexOf(fl.id) >= 0) redact(fl);
    }
    // Fail-safe: every typed field under the Options page is redacted unless KEEP_IDS names it.
    var optionsPage = tree.querySelector("#options");
    if (optionsPage) {
      var optFields = optionsPage.querySelectorAll("input, textarea");
      for (var o = 0; o < optFields.length; o++) {
        var fld = optFields[o];
        var otype = fld.tagName === "TEXTAREA" ? "" : String(fld.getAttribute("type") || "").toLowerCase();
        if (TYPED.hasOwnProperty(otype) && KEEP_IDS.indexOf(fld.id) < 0 && !inKeptSection(tree, fld)) redact(fld);
      }
    }
    for (var s = 0; s < REDACT_SECTIONS.length; s++) {
      var sections = tree.querySelectorAll(REDACT_SECTIONS[s]);
      for (var k = 0; k < sections.length; k++) {
        redact(sections[k]);
        var inner = sections[k].querySelectorAll('input, textarea');
        for (var n = 0; n < inner.length; n++) redact(inner[n]);
      }
    }
  }
  var out = '';
  for (var r = 0; r < trees.length; r++) {
    redactTree(trees[r]);
    out += trees[r].outerHTML;
  }
  return out;
})()
