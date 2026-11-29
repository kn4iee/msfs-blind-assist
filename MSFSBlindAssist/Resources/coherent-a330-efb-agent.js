// iniBuilds A330 (MSFS 2024) EFB in-page agent — installed at runtime into the EFB's Coherent GT view
// ("VCockpitNN - iniEfbA330", window.__MSFSBA_A330_EFB). No Community mod, no HTML patching.
//
// The EFB is msfs-sdk FSComponent markup with Bootstrap classes: plain buttons, inputs, divs, NO
// React. Every page is mounted at once under #iniEFB > #renderer, one wrapper per page; the page on
// screen is the wrapper carrying class "visiblePage" (the rest "hiddenPage"). The handlers are plain
// el.onclick / el.onkeyup / el.onmousemove properties, so el.click() and dispatched events reach
// them exactly as the touch screen does.
//
// ES5 ONLY. Coherent GT is Chromium 49: var (no const/let), no arrow functions, no template
// literals, no String.includes / Array.from / Object.assign.
//
// Contract, identical to coherent-pmdg-efb-agent.js / coherent-md11-efb-agent.js so the shared
// FbwEfbForm consumes it unchanged:
//   scrape()            -> JSON string {ok, unchanged?, page, elements:[...]}
//   clickElement(idx)   -> press the element carrying that stamped idx
//   setValue(idx, text) -> type into it / pick a choice / move a slider
// Element: {idx,text,value,controlType,kind,clickable,level,live,disabled,options,min,max,step,key,announceChange}
//   kind: 'button' | 'heading' (+level) | 'static' | 'alert'
//   controlType: 'text' | 'checkbox' | 'select' | 'range'
//
// key / announceChange follow the MD-11 EFB rules exactly (CLAUDE.md, TFDi MD-11 invariants):
//   key            stamped on every element whose LABEL carries changing state, so the shell patches
//                  the node in place instead of rebuilding it under the pilot's focus:
//                    'door:<id>'  'slide:<id>'  'equip:<id>'  'toggle:<id>'  'runway:<id>'
//                    'readout:<id>'  'field:<id>'  'choice:<name>'
//   announceChange ONLY on a control whose own label carries its own NEW state after the press —
//                  a door ("Door 1L: open"), a slide arm, a ground-equipment attach/remove, a
//                  perf-page cycle toggle ("Runway surface: WET"). Never on a navigation tile, a
//                  plain action button, or a control the screen reader has just read.
//
// What cannot be made accessible (said once on the page, never silently dropped):
//   - the enroute map (OpenLayers canvas), the Navigraph chart image, the checklist (an image),
//     the brake/tyre wear indicators (colour only), the weight-and-balance hold diagram.
(function () {
  var A = {};
  A.INSTALLED = 'MSFSBA_A330_EFB_INSTALLED';
  A.ATTR = 'data-a330-efb-idx';
  A.CLAIM = 'data-a330-efb-label';

  // ---------------------------------------------------------------------------------
  // names — the EFB carries almost no accessible names, so the reader brings its own
  // ---------------------------------------------------------------------------------

  // Page wrapper -> spoken page name, keyed by the id of the wrapper's content root.
  A.PAGES = {
    dashboard: 'Dashboard', OFPViewer: 'OFP', groundViewer: 'Ground', panelState: 'Panel State',
    payloadViewer: 'Payload', takeOffPerfViewer: 'Take Off', options: 'Options'
  };

  A.DOORS = {
    left_door_1: 'Door 1L', right_door_1: 'Door 1R', left_door_2: 'Door 2L', right_door_2: 'Door 2R',
    left_door_3: 'Door 3L', right_door_3: 'Door 3R', left_door_4: 'Door 4L', right_door_4: 'Door 4R',
    left_door_cargo: 'Upper cargo door', front_cargo: 'Forward cargo door', rear_cargo: 'Aft cargo door',
    rear_bulk: 'Bulk cargo door'
  };

  A.SLIDES = {
    door1Larmed: 'Door 1L slide', door1Rarmed: 'Door 1R slide', door2Larmed: 'Door 2L slide',
    door2Rarmed: 'Door 2R slide', door3Larmed: 'Door 3L slide', door3Rarmed: 'Door 3R slide',
    door4Larmed: 'Door 4L slide', door4Rarmed: 'Door 4R slide'
  };

  // Attach/Remove buttons: the EFB renders the ACTION ("Attach GPU" / "Remove GPU"); the reader
  // speaks the STATE that action implies ("GPU: not attached").
  // Ground equipment: the button names the ACTION ("Toggle GPU"); the reader speaks the STATE from the
  // variables the EFB's own JS reads (with SimVar in the page). The chocks and covers have two sources,
  // as in the EFB's code: in MSFS 2024 (L:IS2024 = 1) its Chocks, Engine Covers and Pitot Covers buttons
  // are the SIMULATOR's chocks and covers, A:COVER ON:0 / 1 / 2 (measured 2026-11-19: with all three on,
  // L:INI_CHOCKS_ENABLED and L:INI_COVERS_ENABLED read 0); otherwise the aircraft's own L:vars. The two
  // cover buttons share one element id, so the label tells them apart.
  A.EQUIP_STATE = {
    groundEquip_GPU: { name: 'GPU', lvar: 'L:INI_GPU_AVAIL', on: 'connected', off: 'not connected', noticed: true },
    groundEquip_CHOCKS: { name: 'Chocks', lvar: 'L:INI_CHOCKS_ENABLED', cover: 0, on: 'placed', off: 'not placed' },
    groundEquip_COVERS: { name: 'Covers', lvar: 'L:INI_COVERS_ENABLED', cover: 1, pitotCover: 2, on: 'on', off: 'off' }
  };
  A.EQUIP = {};

  // TEMPORARY: BA's own chock and cover presses (INI-9). In MSFS 2024 the EFB's Chocks, Engine Covers and
  // Pitot Covers buttons do nothing: they send K:COVER_SET:n, which the simulator ignores (measured
  // 2026-11-19 with a real mouse press). While this is true, a press of one of them here, on the ground,
  // writes that cover's state itself (A:COVER ON:n, measured to take both ways). Switch it off once BA's
  // own simulator tablet removes chocks and covers for every aircraft: the three rows then read as plain
  // status lines, so a screen reader never offers a button that does nothing.
  A.COVER_REMOVAL = true;

  // Perf-page cycle toggles (input type=button whose VALUE is the setting; a press steps it).
  A.TOGGLES = {
    input_surface: 'Runway surface', input_flaps: 'Flaps/slats', input_aircond: 'Air conditioning',
    input_antiice: 'Anti-ice', input_toga: 'Force TOGA',
    land_input_surface: 'Runway condition', land_input_flaps: 'Configuration', land_input_brake: 'Brakes'
  };

  A.RUNWAY_PICKERS = { show_runway_select: 'Runway', land_show_runway_select: 'Runway' };

  // One key per element id: an object literal keeps only the LAST duplicate, and a stray second
  // 'zfw' entry once renamed the cargo slider "Zero fuel weight". Units come from the
  // page's own unit box (kg or lb, as the EFB is set), never from the name.
  A.FIELDS = {
    pax: 'Passengers', paxText: 'Passengers', zfw: 'Cargo', zfwText: 'Cargo', fuel: 'Fuel', fuelText: 'Fuel',
    zfwDirect: 'Zero fuel weight', zfwDirectText: 'Zero fuel weight', enterZFWText: 'Zero fuel weight',
    paxLights: 'Cabin lights', wxsearchquery: 'METAR airport ICAO', simbrief_ident: 'SimBrief pilot ID',
    weight1: 'Weight units', roa1: 'Throttle 1 reverse on axis', roa2: 'Throttle 2 reverse on axis',
    input_pax: 'Passengers', input_payload: 'Load', weight_fuel: 'Fuel',
    weight_freight_fwd: 'Forward cargo', weight_freight_mid: 'Mid cargo', weight_freight_aft: 'Aft cargo',
    output_maczfw: 'MAC at zero fuel weight', output_maccg: 'MAC at gross weight',
    output_zfw: 'Zero fuel weight', output_tow: 'Takeoff weight', output_payload: 'Payload',
    output_blkfuel: 'Block fuel',
    output_tora: 'TORA', output_heading: 'Runway heading', input_wind: 'Wind (direction/speed)',
    input_temp: 'Outside air temperature', input_alt: 'Altimeter', input_weight: 'Takeoff weight',
    output_flex: 'Flex temperature', output_v1: 'V1', output_vr: 'VR', output_v2: 'V2',
    output_mtow: 'Maximum takeoff weight (performance)', output_gwcg: 'Gross weight CG',
    output_ths: 'Stabilizer trim (THS)',
    land_output_tora: 'Runway length', land_output_heading: 'Runway heading',
    land_input_wind: 'Wind (direction/speed)', land_input_temp: 'Temperature',
    land_input_weight: 'Landing weight', land_input_vls: 'Extra speed',
    land_output_dist: 'Landing distance', land_output_fdist: 'Factored landing distance',
    simbrief: 'SimBrief pilot ID', hoppie: 'Hoppie logon code',
    fuelload: 'Fuel load (kg)', towatch: 'Variable to watch',
    towatch_type: 'Value type', ng_search: 'Airport ICAO',
    brightness: 'Screen brightness', lights_cargo: 'Cargo lighting', fuelLoad: 'Fuel load'
  };

  // Sliders with no way of being set from here: the Payload page's three run their handler on mousemove
  // only while their own mouse-down flag is set, and the Fuel and Cargo ones read a bare 0 to 100
  // position (measured live 2026-11-29). The box beside each takes the same value with its unit and
  // commits on keyup, so the sliders are not offered. (The Ground page's cabin lights slider commits on
  // mousemove and stays.)
  // zfwDirect, the slider of the page's zero fuel weight mode, has the same guard (measured live
  // 2026-11-29 after the page's own SimBrief import). Only ranges under #payloadViewer are dropped.
  A.NO_SET_PATH = { pax: 1, zfw: 1, fuel: 1, zfwDirect: 1 };
  A.noSetPath = function (el) {
    var p = A.byId('payloadViewer');
    return !!A.NO_SET_PATH[el.id] && !!p && p.contains(el);
  };

  A.BUTTONS = {
    simbriefDlButtonDash: 'Import from SimBrief', simbriefDlButtonOFP: 'Download OFP from SimBrief', simbriefDlButton: 'Import from SimBrief',
    refreshDeparture: 'Update departure weather', refreshArrival: 'Update arrival weather', wxsearch: 'Search METAR',
    configs_CloseAll: 'Close all doors', configs_LoadingConfig: 'Doors to loading configuration',
    groundEquip_JETWAY: 'Toggle jetway', groundEquip_Catering: 'Toggle catering', groundEquip_Luggage: 'Toggle luggage',
    startLoad_instant: 'Load instantly', startLoad_fast: 'Load fast (up to 5 minutes)', startLoad_real: 'Load realistically (up to 40 minutes)',
    enterZFW: 'Enter zero fuel weight', hideEnterZFW: 'Close zero fuel weight entry', enterZFWSet: 'Set zero fuel weight',
    applyLoadButton: 'Apply load', button_scrolldown: 'Scroll down', button_scrollup: 'Scroll up', button_scrolltop: 'Scroll to top',
    setCalibration: 'Start guided throttle calibration', resetCalibration: 'Reset throttle calibration', hideThrottle: 'Close',
    pb_left: 'Pushback left', pb_aft: 'Pushback straight', pb_right: 'Pushback right', pb_stop: 'Pushback stop',
    refreshMetar: 'Refresh METARs', filter_pinned: 'Pinned charts', ng_search_button: 'Search',
    hide_runway_select: 'Cancel', land_hide_runway_select: 'Cancel',
    'toggle-maintenance': 'Maintenance timers', syncMetar: 'Sync conditions from METAR',
    land_syncMetar: 'Sync conditions from METAR', calculate: 'Calculate', land_calculate: 'Calculate',
    send: 'Send to FMS'
  };

  // Value boxes on My Flight that carry no caption of their own.
  A.STATICS = { dep_icao: 'Departure', depcit: 'Departure city', arr_icao: 'Arrival', arrcit: 'Arrival city',
                'payload-name': 'Load type' };

  // The Dashboard's two weather boxes and its METAR search result carry no caption either: each is
  // named after the button beside it, keyed here by that button's id.
  A.WX_VALUES = { refreshDeparture: 'Departure weather', refreshArrival: 'Arrival weather', wxsearch: 'Search result' };

  // SimBrief fetches with the SimBrief Pilot ID typed on the Options page (#simbrief_ident, its only
  // SimBrief field). With that box empty a press of the Dashboard's import seemed to do nothing in BA's
  // window (2026-11-20); its handler and the OFP page's download, which run the same code (read
  // 2026-11-29), read the ID the page saved and, when it is empty, stop after a short error notice. So
  // the reader says why right after the button, before the press. The Payload page's import is left to
  // that page's own check. The ID itself is never read out. The Payload page's import (simbriefDlButton)
  // reads the same saved ID and shows "SimBrief Pilot ID Not Set. Check Options Page." when it is empty
  // (its handler, read 2026-11-29), so it gets the same line.
  A.SIMBRIEF_FETCH = { simbriefDlButtonDash: 1, simbriefDlButtonOFP: 1, simbriefDlButton: 1 };
  A.SIMBRIEF_ID_NOTE = 'Needs the SimBrief Pilot ID, which is empty on the Options page.';

  A.GAUGES = { APU_OIL_val: 'APU oil', ENG1_OIL_val: 'Engine 1 oil', ENG2_OIL_val: 'Engine 2 oil',
              HYD_BLU_val: 'Blue hydraulic quantity', HYD_GRE_val: 'Green hydraulic quantity',
              HYD_YEL_val: 'Yellow hydraulic quantity' };

  // 'T': the Take Off weight in kg mode is typed in tonnes (170.6 for 170,588 kg); a bare "T" reads as the
  // letter. Only that box's unit cell reads "T" in the captures.
  A.UNITS = { 'M': 'm', 'hpa': 'hPa', 'Kts': 'knots', '°': 'degrees', 'kg': 'kg', 'lb': 'lb', 'lbs': 'lb', 'T': 'tonnes' };

  // Panel states (the gear menu). The confirm box does not say WHICH state it confirms — that
  // lives only in the EFB's JS — so the reader remembers the one the pilot just pressed.
  A.PANEL_STATES = {
    panelstate_0: 'Cold and Dark', panelstate_1: 'Ready for Takeoff',
    panelstate_2: 'On APU', panelstate_3: 'On GPU'
  };
  A._pendingPanel = '';

  // Presses that change the aircraft wholesale (measured live 2026-11-29): a Panel State card loads that
  // state at once and the tablet asks nothing; Apply Load empties the aircraft before it asks a speed;
  // the pushback starts were not pressed. BA asks Yes or No first, in its own listing (the shell is
  // frozen): a guarded press does not click, the next scrape lists ONLY the question, and Yes performs
  // the press once. The speed buttons after Apply Load, STOP and the cover rows ask nothing.
  // The question replaces the page, so the shell's focus falls on its first button, and the alert can be
  // cut off by that focus move: No comes first, and each answer says what it does, so a second Enter never
  // starts what the pilot was asked about.
  A.PANEL_CARD = /^panelstate_[0-3]$/;
  A.GUARDED = {
    applyLoadButton: { text: 'Apply the load? The tablet first empties the aircraft, then asks the loading speed.',
                       no: 'No, do not apply the load', yes: 'Yes, apply the load' },
    pb_left: { text: 'Start the pushback to the left?', no: 'No, do not push back', yes: 'Yes, start the pushback to the left' },
    pb_right: { text: 'Start the pushback to the right?', no: 'No, do not push back', yes: 'Yes, start the pushback to the right' },
    pb_aft: { text: 'Start the pushback straight?', no: 'No, do not push back', yes: 'Yes, start the pushback straight' }
  };
  A._ask = null;        // { id, page, text, no, yes, seq }: the press waiting for Yes or No
  A._askSeq = 0;        // bumped with every question, so each has its own Yes and No idx
  A.VIRTUAL_BASE = 1000000000;   // far beyond any stamp (a stamp counts the elements of one listing)
  A._virtual = {};      // idx -> 'yes' | 'no', rebuilt by every collect; no element on the page
  // After Yes or No: { id, idx }, the pressed element and the answered button's idx. The question's rows
  // then go and no row of the page stayed, so the shell gives the focus to the control rebuilt in their
  // place that carries the agent idx of the button pressed: the first listing after the answer stamps
  // that element with it (A.stamp), and only that listing. A press of it then only asks again.
  A._answered = null;
  A._stampAs = null;    // the answer the listing being built stamps for
  A.panelCaption = function (el) {
    var h = el.querySelector('h1, h2, h3, h4, h5, h6');
    return (h ? A.txt(h) : '') || A.PANEL_STATES[el.id] || 'Panel state';
  };
  // The question a press of this element asks, { text, no, yes }, or null when it asks nothing.
  A.guard = function (el) {
    if (!el || !el.id) return null;
    if (A.PANEL_CARD.test(el.id)) {
      var name = A.panelCaption(el);
      return { text: 'Load the panel state ' + name + '? The tablet sets the cockpit at once.',
               no: 'No, keep the cockpit as it is', yes: 'Yes, load ' + name };
    }
    return A.GUARDED.hasOwnProperty(el.id) ? A.GUARDED[el.id] : null;
  };

  A.MAINT_MODES = { maint_disabled: 'DISABLED', maint_real: 'REALISTIC', maint_fast: 'FAST' };

  // ---------------------------------------------------------------------------------
  // helpers
  // ---------------------------------------------------------------------------------

  A.hasClass = function (el, c) {
    if (!el || !el.className || typeof el.className !== 'string') return false;
    return (' ' + el.className + ' ').indexOf(' ' + c + ' ') >= 0;
  };

  A.clean = function (s) { return String(s == null ? '' : s).replace(/\s+/g, ' ').trim(); };

  // Text runs joined with a SPACE: textContent glues "WEIGHT AND BALANCE [kg]" to the
  // "Passenger Flight" box inside the same heading, and "LIGHTING" to its "CARGO" span.
  A.txt = function (el) {
    if (!el) return '';
    var parts = [];
    (function w(n) {
      for (var i = 0; i < n.childNodes.length; i++) {
        var c = n.childNodes[i];
        if (c.nodeType === 3) parts.push(c.textContent);
        else if (c.nodeType === 1 && c.tagName !== 'SCRIPT' && c.tagName !== 'STYLE') { parts.push(' '); w(c); parts.push(' '); }
      }
    })(el);
    return A.clean(parts.join('')).replace(/\[ /g, '[').replace(/ \]/g, ']');
  };

  A.ownText = function (el) {
    var s = '';
    for (var i = 0; i < el.childNodes.length; i++) {
      var n = el.childNodes[i];
      if (n.nodeType === 3) s += n.textContent + ' ';
    }
    return A.clean(s);
  };

  // Visibility by STYLE only, never by geometry: the page wrappers lay out absolutely and the
  // weights sub-pages are slid off-screen, so rectangles say nothing useful here.
  A.isHidden = function (el) {
    if (!el || el.nodeType !== 1) return true;
    if (A.hasClass(el, 'hiddenPage')) return true;
    var st = null;
    try { st = window.getComputedStyle(el); } catch (e) { return false; }
    if (!st) return false;
    return st.display === 'none' || st.visibility === 'hidden';
  };

  A.shownChain = function (el) {
    for (var n = el; n && n.nodeType === 1; n = n.parentElement) if (A.isHidden(n)) return false;
    return true;
  };

  A.root = function () { return document.getElementById('iniEFB') || document.body; };
  // tools/coherent.ps1 `capture` looks for these two on whichever agent is installed.
  A.findRoot = function () { return A.root(); };
  A.isVisible = function (el) { return !!el && !A.isHidden(el); };

  A.byId = function (id) { return document.getElementById(id); };

  A.unit = function (input) {
    var n = input.nextElementSibling;
    if (!n || !A.hasClass(n, 'input-group-text')) return '';
    var u = A.txt(n);
    u = A.UNITS.hasOwnProperty(u) ? A.UNITS[u] : u.replace(/�/g, '°');
    var m = A.multiplierEl(input);
    return m ? u + ' ' + A.clean(A.txt(m)) : u;
  };

  // The scale word the page shows beside a box ("x1000": the Take Off weight in pounds is typed in
  // thousands), a small note right after the box's input group. Only while shown. It is part of the box's
  // unit, so the pilot typing into the field hears the scale in its name.
  A.multiplierEl = function (input) {
    var g = input.parentElement, s = g ? g.nextElementSibling : null;
    if (!s || s.tagName !== 'SMALL' || A.isHidden(s)) return null;
    return /^x\s*\d+$/i.test(A.clean(A.txt(s))) ? s : null;
  };

  // The caption of a field: the label cell in its Bootstrap row (".flight-value-title" on the
  // perf pages, ".ini-input-label" on Weight and Balance). Used only when the id map has nothing.
  A.rowLabelEl = function (input) {
    for (var n = input.parentElement, up = 0; n && up < 5; n = n.parentElement, up++) {
      if (!A.hasClass(n, 'row')) continue;
      for (var i = 0; i < n.children.length; i++) {
        var c = n.children[i];
        if (A.hasClass(c, 'flight-value-title') || A.hasClass(c, 'ini-input-label')) return c;
      }
      return null;
    }
    return null;
  };

  A.fieldName = function (el) {
    if (el.id && A.FIELDS[el.id]) return A.FIELDS[el.id];
    var l = A.rowLabelEl(el);
    if (l) return A.txt(l);
    return el.getAttribute('placeholder') || el.id || 'Field';
  };

  // The caption of a Dashboard value box (".flight-value"): the title cell just before it in its row
  // ("Flight Number" then "----"), else the title cell in the same column of the row above ("Departure"
  // over the departure box). Null when neither is a title with text.
  A.flightValueCaption = function (el) {
    var c = el.previousElementSibling;
    if (!c || !A.hasClass(c, 'flight-value-title')) {
      var row = el.parentElement, above = row ? row.previousElementSibling : null;
      c = above ? above.children[Array.prototype.indexOf.call(row.children, el)] : null;
    }
    return c && A.hasClass(c, 'flight-value-title') && A.txt(c) ? c : null;
  };

  // The name of a Dashboard weather box: the button sharing its column or card (A.WX_VALUES), or ''.
  A.wxValueName = function (el) {
    for (var n = el.parentElement, up = 0; n && up < 3; n = n.parentElement, up++) {
      for (var id in A.WX_VALUES) {
        if (!A.WX_VALUES.hasOwnProperty(id)) continue;
        var b = A.byId(id);
        if (b && n.contains(b)) return A.WX_VALUES[id];
      }
    }
    return '';
  };

  A.simbriefIdEmpty = function () {
    var box = A.byId('simbrief_ident');
    return !!box && A.clean(box.value) === '';
  };

  // Claim captions (label cells, unit boxes, a choice group's heading) BEFORE the walk: the caption
  // is reached before its control in DOM order, so it must be known as claimed up front or every
  // field reads its caption twice.
  A.markClaims = function () {
    var was = A.root().querySelectorAll('[' + A.CLAIM + ']');
    for (var w = 0; w < was.length; w++) was[w].removeAttribute(A.CLAIM);
    var ins = A.root().querySelectorAll('input');
    for (var i = 0; i < ins.length; i++) {
      var l = A.rowLabelEl(ins[i]);
      if (l) l.setAttribute(A.CLAIM, '1');
      var u = ins[i].nextElementSibling;
      if (u && A.hasClass(u, 'input-group-text')) u.setAttribute(A.CLAIM, '1');
      var mu = A.multiplierEl(ins[i]);
      if (mu) mu.setAttribute(A.CLAIM, '1');
    }
    var rg = A.root().querySelectorAll('input[type="range"]');
    for (var r = 0; r < rg.length; r++) {
      if (A.FIELDS[rg[r].id]) continue;
      var col = rg[r].parentElement, cap = col ? col.previousElementSibling : null;
      if (cap && A.txt(cap)) cap.setAttribute(A.CLAIM, '1');
    }
    var gs = A.root().querySelectorAll('div.btn-group');
    for (var g = 0; g < gs.length; g++) {
      if (!A.isChoiceGroup(gs[g])) continue;
      var h = A.groupHeadingEl(gs[g]);
      if (h) h.setAttribute(A.CLAIM, '1');
    }
    var fv = A.root().querySelectorAll('.flight-value');
    for (var f = 0; f < fv.length; f++) {
      var fc = A.flightValueCaption(fv[f]);
      if (fc) fc.setAttribute(A.CLAIM, '1');
    }
  };

  // ---------------------------------------------------------------------------------
  // element records
  // ---------------------------------------------------------------------------------

  A._idx = 0;
  // The element a question came from carries the answered button's idx in the first listing after the
  // answer (A._answered), once; the count goes on as usual, so every other stamp is what it would have been.
  A.stamp = function (node) {
    var n = ++A._idx;
    var s = A._stampAs;
    if (s && !s.done && node.id && node.id === s.id) { n = s.idx; s.done = true; }
    node.setAttribute(A.ATTR, String(n));
    return n;
  };

  A.el = function (node, f) {
    var o = { idx: node ? A.stamp(node) : ++A._idx, text: '', value: '', controlType: '', kind: '',
              clickable: false, level: 0, live: '', disabled: false, options: null };
    for (var k in f) if (f.hasOwnProperty(k)) o[k] = f[k];
    return o;
  };

  A.button = function (node, text, extra) {
    var f = { kind: 'button', clickable: true, text: text, disabled: !!node.disabled };
    if (extra) for (var k in extra) if (extra.hasOwnProperty(k)) f[k] = extra[k];
    return A.el(node, f);
  };

  A.readout = function (el) {
    var name = A.fieldName(el), unit = A.unit(el);
    var v = A.clean(el.value);
    if (!v) v = el.getAttribute('placeholder') || '';
    if (!v) v = '(empty)';
    var dashed = /^[-.\s]*$/.test(v);
    return A.el(el, { kind: 'static', text: name + ': ' + v + (unit && !dashed && v !== '(empty)' ? ' ' + unit : ''),
                      key: 'readout:' + (el.id || name) });
  };

  // ---------------------------------------------------------------------------------
  // choice groups — Bootstrap radio button groups (Settings, Throttle Calibration)
  // ---------------------------------------------------------------------------------

  A.isChoiceGroup = function (el) {
    if (!el || el.tagName !== 'DIV' || !A.hasClass(el, 'btn-group')) return false;
    var rs = el.querySelectorAll('input[type="radio"]');
    return rs.length >= 2;
  };

  A.radioLabel = function (r) {
    if (!r.id) return '';
    var l = document.querySelector('label[for="' + r.id + '"]');
    return l ? A.txt(l) : '';
  };

  // The group's caption is the heading just before the row that holds it ("Reverse On Axis"), or, on the
  // Settings page, the only child of the column beside the group's own column ("IRS Align Time").
  A.groupHeadingEl = function (g) {
    for (var n = g, up = 0; n && up < 5; n = n.parentElement, up++) {
      var p = n.previousElementSibling;
      if (p && /^H[1-6]$/.test(p.tagName)) return p;
      if (p && p.children.length === 1 && /^H[1-6]$/.test(p.children[0].tagName)) return p.children[0];
      if (p) return null;
    }
    return null;
  };

  A.choiceRecord = function (g) {
    var rs = g.querySelectorAll('input[type="radio"]'), opts = [], cur = '', dis = true;
    for (var i = 0; i < rs.length; i++) {
      var t = A.radioLabel(rs[i]) || rs[i].id;
      opts.push(t);
      if (rs[i].checked) cur = t;
      if (!rs[i].disabled) dis = false;
    }
    var h = A.groupHeadingEl(g);
    var name = h ? A.txt(h) : (rs[0].getAttribute('name') || 'Option');
    return A.el(g, { controlType: 'select', text: name, value: cur, options: opts, disabled: dis,
                     key: 'choice:' + (rs[0].getAttribute('name') || name) });
  };

  // ---------------------------------------------------------------------------------
  // control classification
  // ---------------------------------------------------------------------------------

  A.isControl = function (el) { var t = el.tagName; return t === 'BUTTON' || t === 'INPUT' || t === 'SELECT' || t === 'TEXTAREA'; };

  A.unitText = function (s) {
    return String(s).replace(/(\d)'(\d)/g, '$1,$2').replace(/Kgs\b/g, ' kg').replace(/Lbs\b/g, ' lb');
  };

  // Boxes that hold a credential though they are plain text boxes: listed as set or not set, never by
  // value (a password box is masked by its type). The SimBrief pilot ID is the Options page's only one in
  // the captures; simbrief and hoppie are the other ids A.FIELDS names and capture.js redacts.
  A.CREDENTIALS = { simbrief_ident: 1, simbrief: 1, hoppie: 1 };

  // The throttle calibration's buffer boxes carry no id or caption: each is named by the button of its
  // row ("Set TOGA") and its side, left box first (the page's "Buffer L/R %"), read from the row itself.
  A.bufferName = function (el) {
    var row = el.parentElement ? el.parentElement.parentElement : null, tp = A.byId('throttlePanel');
    if (!row || !A.hasClass(row, 'row') || !tp || !tp.contains(el)) return null;
    var b = row.querySelector('button'), boxes = row.querySelectorAll('input[type="number"]');
    var cap = b ? A.txt(b).replace(/^Set\s+/i, '') : '';
    if (!cap || boxes.length !== 2) return null;
    var side = boxes[0] === el ? 'left' : 'right';
    return { text: cap + ' buffer ' + side + ' (%)', key: 'field:buffer:' + (b.id || cap) + ':' + side };
  };

  A.controlFor = function (el) {
    var id = el.id || '';

    if (el.tagName === 'BUTTON') {
      if (A.DOORS[id]) {
        var st = A.hasClass(el, 'door-transit') ? 'moving' : (A.hasClass(el, 'door-open') ? 'open' : 'closed');
        return A.button(el, A.DOORS[id] + ': ' + st, { key: 'door:' + id, announceChange: true });
      }
      if (A.SLIDES[id]) {
        return A.button(el, A.SLIDES[id] + ': ' + (A.hasClass(el, 'armed') ? 'armed' : 'disarmed'),
                        { key: 'slide:' + id, announceChange: true });
      }
      if (A.EQUIP[id]) {
        var on = /^remove/i.test(A.txt(el));
        return A.button(el, A.EQUIP[id] + ': ' + (on ? 'attached' : 'not attached'),
                        { key: 'equip:' + id, announceChange: true });
      }
      if (A.PANEL_STATES[id]) return A.button(el, A.PANEL_STATES[id]);
      if (A.MAINT_MODES[id]) {
        // "(selected)" is a state suffix the shell already strips from its reconcile key.
        var cur = A.txt(A.byId('maint_state')).toUpperCase();
        return A.button(el, A.txt(el) + (cur === A.MAINT_MODES[id] ? ' (selected)' : ''));
      }
      if (A.hasClass(el, 'payload-button')) {
        var sp = el.getElementsByTagName('span');
        if (sp.length >= 2) {
          var detail = A.unitText(A.txt(sp[0])), nm = A.txt(sp[1]);
          return A.button(el, nm + ' (' + detail + ')');
        }
      }
      if (A.hasClass(el, 'rwy-select') || A.hasClass(el, 'land-rwy-select')) {
        var small = el.getElementsByTagName('small')[0];
        var rn = A.ownText(el).replace(/^RWY\s*/i, 'Runway ');
        var len = small ? A.txt(small).replace(/^\[|\]$/g, '').replace(/(\d)(m|ft)\b/g, '$1 $2') : '';
        return A.button(el, rn + (len ? ', ' + len : ''));
      }
      if (id === 'dep_button') return A.button(el, 'Departure charts: ' + A.txt(el));
      if (id === 'arr_button') return A.button(el, 'Arrival charts: ' + A.txt(el));
      var bt = A.BUTTONS[id] || A.txt(el) || el.getAttribute('title') || '';
      if (/^[<>]$/.test(bt)) bt = 'Toggle sidebar';
      if (!bt) return null;                       // truly anonymous icon button — drop it (PMDG-EFB rule)
      return A.button(el, bt);
    }

    if (el.tagName !== 'INPUT') return null;
    var ty = String(el.getAttribute('type') || el.type || 'text').toLowerCase();

    if (ty === 'button' || ty === 'submit') {
      if (A.TOGGLES[id]) return A.button(el, A.TOGGLES[id] + ': ' + A.clean(el.value), { key: 'toggle:' + id, announceChange: true });
      if (A.RUNWAY_PICKERS[id]) {
        // A press opens the runway list; it does not change this label, so no announceChange.
        var cur = A.clean(el.value).replace(/^RWY\s*/i, '');
        return A.button(el, 'Runway: ' + (cur || 'none') + ', choose', { key: 'runway:' + id });
      }
      return A.button(el, A.BUTTONS[id] || A.clean(el.value) || id || 'Button');
    }

    if (ty === 'radio') return null;              // read through its choice group
    if (ty === 'checkbox') {
      var cl = el.id ? document.querySelector('label[for="' + el.id + '"]') : null;
      if (!cl && el.nextElementSibling && el.nextElementSibling.tagName === 'LABEL') cl = el.nextElementSibling;
      if (cl) cl.setAttribute(A.CLAIM, '1');
      return A.el(el, { controlType: 'checkbox', text: (cl ? A.txt(cl) : '') || A.FIELDS[id] || id || 'Option',
                        value: el.checked ? 'true' : 'false', disabled: !!el.disabled });
    }
    if (ty === 'range') {
      if (A.noSetPath(el)) return null;
      var rname = A.FIELDS[id] || A.rangeName(el);
      if (id === 'lights_cargo') {
        // The same slider is the CABIN lights on a passenger airframe; the EFB says which in #lighting_title.
        var lt = A.txt(A.byId('lighting_title'));
        if (lt) rname = lt.charAt(0) + lt.slice(1).toLowerCase() + ' lighting';
      }
      var rf = { controlType: 'range', text: rname, value: String(el.value),
                 disabled: !!el.disabled };
      if (el.min !== '') rf.min = Number(el.min);
      if (el.max !== '') rf.max = Number(el.max);
      if (el.step !== '') rf.step = Number(el.step);
      return A.el(el, rf);
    }

    var name = A.fieldName(el), unit = A.unit(el);
    if (unit) name += ' (' + unit + ')';
    if (ty === 'password' || A.CREDENTIALS[id]) {
      // Never put a logon code on screen or in a log: say whether one is stored. Tested before the
      // disabled/read-only read-out below, so a password field never exposes its value in any state.
      return A.el(el, { controlType: 'text', text: name + (el.value ? ', set' : ', not set'), value: '',
                        key: 'field:' + (id || name) });
    }
    var buf = A.bufferName(el);
    if (buf) return A.el(el, { controlType: 'text', text: buf.text, value: String(el.value == null ? '' : el.value), key: buf.key });
    // A disabled or read-only box is a read-out, never an edit field.
    if (el.disabled || el.readOnly || el.hasAttribute('readonly')) return A.readout(el);
    return A.el(el, { controlType: 'text', text: name, value: String(el.value == null ? '' : el.value) });
  };

  // Audio volume sliders sit beside a <p> caption in the previous Bootstrap column.
  A.rangeName = function (el) {
    var col = el.parentElement;
    var p = col ? col.previousElementSibling : null;
    if (p) {
      var t = A.txt(p);
      if (t) return t + ' volume';
    }
    return el.id || 'Slider';
  };

  // ---------------------------------------------------------------------------------
  // building blocks — tried before the generic rules; the first match owns its subtree
  // ---------------------------------------------------------------------------------

  A.BLOCKS = [];
  A.block = function (name, match, emit) { A.BLOCKS.push({ name: name, match: match, emit: emit }); };
  A.runBlocks = function (el, els) {
    for (var i = 0; i < A.BLOCKS.length; i++) if (A.BLOCKS[i].match(el)) { A.BLOCKS[i].emit(el, els, A._pageName); return true; }
    return false;
  };

  A.UNREADABLE = 'This is a picture and cannot be read.';

  // A330 side bar: one clickable DIV per page (onclick), the open page carries class "active".
  A.block('sidebar',
    function (el) { return el.id === 'side-bar'; },
    function (el, els) {
      var bs = el.querySelectorAll('.sidebar-button');
      for (var i = 0; i < bs.length; i++) {
        var title = bs[i].querySelector('.sidebar-button-title');
        var name = A.txt(title || bs[i]);
        if (!name) continue;
        var on = A.hasClass(bs[i], 'active');
        els.push(A.button(bs[i], name + (on ? ' (current page)' : ''), { key: 'nav:' + name }));
      }
    });

  // A330 door buttons: state from the door-open / door-transit classes, else the fill gradient's percent.
  A.doorState = function (el) {
    if (A.hasClass(el, 'door-transit')) return 'moving';
    if (A.hasClass(el, 'door-open')) return 'open';
    var m = /(\d+(?:\.\d+)?)%\s*\)?\s*$/.exec(String(el.style.backgroundImage || ''));
    var pct = m ? parseFloat(m[1]) : 0;
    return pct >= 99 ? 'open' : pct > 0 ? 'moving' : 'closed';
  };
  A.block('a330door',
    function (el) { return el.tagName === 'BUTTON' && !!A.DOORS[el.id]; },
    function (el, els) {
      if (A.isHidden(el)) return;
      els.push(A.button(el, A.DOORS[el.id] + ': ' + A.doorState(el), { key: 'door:' + el.id, announceChange: true }));
    });

  A.is2024 = function () {
    try { return SimVar.GetSimVarValue('L:IS2024', 'number') > 0.5; } catch (e) { return false; }
  };
  // The simulator cover an equipment button stands for in MSFS 2024 (0 chocks, 1 engine, 2 pitot), or -1:
  // the GPU, or outside MSFS 2024, where the buttons are the aircraft's own L:vars.
  A.coverIndex = function (s, label) {
    if (!s || s.cover == null || !A.is2024()) return -1;
    return /pitot/i.test(label || '') && s.pitotCover != null ? s.pitotCover : s.cover;
  };
  // The variable an equipment button's state is read from (see A.EQUIP_STATE).
  A.equipVar = function (s, label) {
    var index = A.coverIndex(s, label);
    return index < 0 ? { name: s.lvar, unit: 'number' } : { name: 'A:COVER ON:' + index, unit: 'bool' };
  };
  A.onGround = function () {
    try { return SimVar.GetSimVarValue('A:SIM ON GROUND', 'bool') > 0.5; } catch (e) { return false; }
  };
  // True when BA itself works this chock/cover button (A.COVER_REMOVAL, MSFS 2024, on the ground).
  A.coverPressable = function (el) {
    var s = A.EQUIP_STATE[el.id];
    return A.COVER_REMOVAL && A.coverIndex(s, A.txt(el)) >= 0 && A.onGround();
  };
  // A press of a chock/cover button BA works: flip that cover. True when it handled the press.
  A.coverPress = function (el) {
    if (!A.coverPressable(el)) return false;
    var index = A.coverIndex(A.EQUIP_STATE[el.id], A.txt(el));
    var on = SimVar.GetSimVarValue('A:COVER ON:' + index, 'bool') > 0.5;
    SimVar.SetSimVarValue('A:COVER ON:' + index, 'bool', on ? 0 : 1);
    return true;
  };
  A.equipState = function (id, label) {
    var s = A.EQUIP_STATE[id];
    try {
      var v = A.equipVar(s, label);
      return SimVar.GetSimVarValue(v.name, v.unit) > 0.5 ? s.on : s.off;
    } catch (e) { return ''; }
  };
  A.block('a330equip',
    function (el) { return el.tagName === 'BUTTON' && !!A.EQUIP_STATE[el.id]; },
    function (el, els) {
      if (A.isHidden(el)) return;
      var s = A.EQUIP_STATE[el.id];
      var label = A.txt(el) || s.name;
      if (/cover/i.test(label)) label = label.replace(/^\s+|\s+$/g, '');
      var st = A.equipState(el.id, label);
      var text = st ? (s.name === 'Covers' ? label : s.name) + ': ' + st : label;
      var key = 'equip:' + el.id + ':' + label;
      // In MSFS 2024 the EFB's own chock/cover buttons do nothing, so unless BA works the press itself
      // (A.coverPressable) the row is a status line, never a button that does nothing.
      if (A.coverIndex(s, label) >= 0 && !A.coverPressable(el)) {
        els.push(A.el(el, { kind: 'static', text: text, key: key }));
        return;
      }
      // The GPU press is confirmed by the tablet's own notice ("GPU Available" / "GPU Removed", listed as
      // an alert), so its row carries no announceChange: one confirmation, never two (CORE-7, MD11-26).
      els.push(A.button(el, text, s.noticed ? { key: key } : { key: key, announceChange: true }));
    });

  // Dashboard tile: a clickable DIV with rel="<page>".
  A.block('tile',
    function (el) { return A.hasClass(el, 'menu-row-item') && A.hasClass(el, 'is-button'); },
    function (el, els) {
      var t = A.txt(el.querySelector('.home-button-text')) || A.txt(el) || el.getAttribute('rel') || 'Page';
      els.push(A.button(el, t, { disabled: A.hasClass(el, 'disabled') }));
    });

  // A Panel State card is a button named by its caption ("Cold & Dark"); a press goes through the question.
  A.block('panelcard',
    function (el) { return el.tagName === 'DIV' && A.PANEL_CARD.test(el.id || '') && A.hasClass(el, 'panelstate'); },
    function (el, els) {
      els.push(A.button(el, A.panelCaption(el), { key: 'panelstate:' + el.id }));
    });

  // The door column has no caption of its own.
  A.block('doors',
    function (el) { return el.id === 'equip-doors'; },
    function (el, els, pageName) {
      els.push(A.el(null, { kind: 'heading', level: 2, text: 'Doors and slides' }));
      for (var i = 0; i < el.children.length; i++) A.walkInto(el.children[i], els, pageName);
    });

  A.block('choice', A.isChoiceGroup, function (el, els) { els.push(A.choiceRecord(el)); });

  // The colour legend under the door buttons ("Red - Armed // Green - Disarmed"): the reader puts
  // the state in each label instead, so the legend is noise.
  A.block('slide-legend',
    function (el) { return /^H[1-6]$/.test(el.tagName) && el.querySelector('span.text-danger') && el.querySelector('span.text-success'); },
    function () {});

  // A heading paired with a value box ("DEP TIME" / "-", "METAR EGNT" / the report): one line.
  A.block('pair',
    function (el) {
      return el.tagName === 'DIV' && el.children.length === 2 && /^H[1-6]$/.test(el.children[0].tagName) &&
             el.children[1].tagName === 'DIV' && !!el.children[1].id && el.children[1].children.length === 0 &&
             A.txt(el.children[1]) !== '';      // an empty box is a drawing (the throttle track), not a value
    },
    function (el, els) {
      var h = A.txt(el.children[0]), v = A.txt(el.children[1]) || '-';
      els.push(A.el(el.children[1], { kind: 'static', text: h + ': ' + v, key: 'readout:' + el.children[1].id }));
    });

  // Perf diagrams: the V-speed / distance graphic is drawn, but its message box is text.
  A.block('perf-diagram',
    function (el) { return el.id === 'diagram'; },
    function (el, els) {
      var codes = el.querySelector('#codes, #land_codes');
      if (codes && !A.isHidden(codes)) {
        els.push(A.el(codes, { kind: 'static', text: 'Performance messages: ' + (A.txt(codes) || '-'),
                               key: 'readout:' + codes.id }));
      }
    });

  A.block('enroute-map',
    function (el) { return el.id === 'enroute'; },
    function (el, els) { els.push(A.el(null, { kind: 'static', text: 'The enroute map is a picture and cannot be read.' })); });

  A.block('chart-image',
    function (el) { return el.id === 'chart_image_box'; },
    function (el, els) { els.push(A.el(null, { kind: 'static', text: 'Charts are pictures and cannot be read.' })); });

  // Chart zoom and pan buttons only move that picture.
  A.block('chart-controls',
    function (el) { return el.id === 'chart_ctrl_zoom' || el.id === 'chart_ctrl_pan'; },
    function () {});

  A.block('wear-indicators',
    function (el) { return el.id === 'Brake_Wear_Indicator_LFI'; },
    function (el, els) { els.push(A.el(null, { kind: 'static', text: 'Brake and tyre wear are shown as colours only and cannot be read.' })); });

  A.block('wear-indicator',
    function (el) { return A.hasClass(el, 'brake-wear-indicator') || A.hasClass(el, 'tire-wear-indicator'); },
    function () {});

  // Oil / hydraulic level gauges: name, a bar, then the value.
  A.block('level-gauge',
    function (el) {
      return el.tagName === 'DIV' && el.children.length === 3 && el.children[1].className &&
             A.hasClass(el.children[1], 'condition-bar');
    },
    function (el, els) {
      var v = el.children[2];
      var nm = A.GAUGES[v.id] || A.txt(el.children[0]);
      els.push(A.el(v, { kind: 'static', text: nm + ': ' + (A.txt(v) || '-'), key: 'readout:' + (v.id || nm) }));
    });

  // Throttle-calibration position marks: graphic labels beside the lever track.
  A.block('throttle-marks',
    function (el) { return A.hasClass(el, 'indicator'); },
    function () {});

  // The two lever readings beside the throttle track ("50%"): ids position_percent_1 and _2, named in page
  // order and keyed on the lever, so a lever that moves is patched in place. The page does not say which
  // lever is the left one, so the names do not either (not proven).
  A.block('lever-position',
    function (el) { return /^position_percent_\d+$/.test(el.id); },
    function (el, els) {
      var n = el.id.replace(/^position_percent_/, '');
      els.push(A.el(el, { kind: 'static', text: 'Lever ' + n + ': ' + (A.txt(el) || '-'), key: 'readout:lever:' + n }));
    });

  // The hold diagram on Weight and Balance draws the loaded hold, no text.
  A.block('weight-image',
    function (el) { return A.hasClass(el, 'weight-image'); },
    function () {});

  // Dashboard value boxes, each read with its caption under a key of its own, so a value the plan import
  // fills in is patched in place: before a plan all seven read "----" and would share one content key.
  A.block('flight-value',
    function (el) { return el.tagName === 'DIV' && A.hasClass(el, 'flight-value') && !!A.flightValueCaption(el); },
    function (el, els) {
      var cap = A.txt(A.flightValueCaption(el));
      els.push(A.el(el, { kind: 'static', text: cap + ': ' + (A.txt(el) || '-'), key: 'readout:flight-value:' + cap }));
    });

  A.block('wx-value',
    function (el) { return A.hasClass(el, 'wx-flight-value') && !!A.wxValueName(el); },
    function (el, els) {
      var name = A.wxValueName(el);
      els.push(A.el(el, { kind: 'static', text: name + ': ' + (A.txt(el) || '-'), key: 'readout:wx:' + name }));
    });

  // A SimBrief button, then, while the Options page's SimBrief Pilot ID box is empty, why a press does
  // nothing (A.SIMBRIEF_FETCH). The line goes once the box holds an ID; the ID is never listed.
  A.block('simbrief-fetch',
    function (el) { return el.tagName === 'BUTTON' && !!A.SIMBRIEF_FETCH[el.id]; },
    function (el, els) {
      var b = A.controlFor(el);
      if (b) els.push(b);
      if (A.simbriefIdEmpty()) els.push(A.el(null, { kind: 'static', text: A.SIMBRIEF_ID_NOTE, key: 'note:simbrief-ident' }));
    });

  // Payload's Load Sheet and Planned Weight: a row of two plain cells, a caption and its value
  // ("Live Gross Weight" / "170588 kg"), is ONE line keyed on the caption, so a value that changes (the
  // gross weight while boarding) is patched in place. The words are the tablet's own.
  A.weightRowParts = function (el) {
    if (el.tagName !== 'DIV' || !A.hasClass(el, 'row') || !A.hasClass(el, 'acdata') || el.children.length !== 2) return null;
    var c = el.children[0], v = el.children[1];
    if (c.children.length || v.children.length) return null;
    var cap = A.txt(c), val = A.txt(v);
    return cap && val ? { cap: cap, val: val, valueEl: v } : null;
  };
  // After the Planned Weight rows: when the planned total (ZFW plus Fuel Wgt) passes the page's own Max
  // Weight, one line says so in the page's unit (the owner's ruling, 2026-11-20: never convert).
  A.maxWeightNote = function (el, els) {
    var rows = el.ownerDocument.querySelectorAll('#payloadViewer .row.acdata'), got = {};
    for (var i = 0; i < rows.length; i++) {
      var w = A.weightRowParts(rows[i]);
      if (w) got[w.cap] = w.val;
    }
    var re = /^(\d+(?:\.\d+)?)\s*(\S*)$/;
    var z = re.exec(got['ZFW'] || ''), f = re.exec(got['Fuel Wgt'] || ''), m = re.exec(got['Max Weight'] || '');
    if (!z || !f || !m || z[2] !== f[2] || z[2] !== m[2]) return;
    var total = Math.round((parseFloat(z[1]) + parseFloat(f[1])) * 100) / 100;
    if (total <= parseFloat(m[1])) return;
    var u = z[2] ? ' ' + z[2] : '';
    els.push(A.el(null, { kind: 'static', key: 'note:max-weight',
      text: 'Planned weight ' + total + u + ' is over the Max Weight ' + m[1] + u }));
  };
  A.block('weight-row',
    function (el) { return !!A.weightRowParts(el); },
    function (el, els) {
      var w = A.weightRowParts(el);
      els.push(A.el(w.valueEl, { kind: 'static', text: w.cap + ': ' + w.val, key: 'readout:weight:' + w.cap }));
      if (w.cap === 'Fuel Wgt') A.maxWeightNote(el, els);
    });

  // Payload's "CG OUT OF LIMITS" (#cgerror), hidden until the CG leaves the limits: one alert, said at
  // once (checklist point 10), under a key of its own so the shell speaks it once while it stays.
  A.block('cg-error',
    function (el) { return el.id === 'cgerror'; },
    function (el, els) {
      var t = A.txt(el);
      if (t) els.push(A.el(el, { kind: 'alert', live: 'assertive', text: t, key: 'alert:cgerror' }));
    });

  // The OFP page once a plan is downloaded: #ofp holds three scroll buttons and a PRE with the whole plan as
  // plain text, a line a row (measured 2026-11-29: 1,020 lines, 40,463 characters, which the generic walk
  // listed as ONE row). One static row a plan line, runs of spaces collapsed, in the plan's order. An empty
  // line and a line with no letter or digit (a dashes, equals or plus separator) are not listed. The
  // scroll buttons are not offered: every line is listed, so scrolling the tablet's view gives nothing.
  // Key: the line's position in the plan and its text, so an unchanged plan keeps its keys and a line the
  // plan repeats never shares one (not the scrape idx, FPD-4).
  A.block('ofp-plan',
    function (el) { return el.id === 'ofp' && !!el.querySelector('pre'); },
    function (el, els) {
      var pre = el.querySelector('pre');
      var lines = String(pre.textContent || '').split(/\r?\n/);
      for (var i = 0; i < lines.length; i++) {
        var t = A.clean(lines[i]);
        if (!t || !/[0-9A-Za-z]/.test(t)) continue;
        els.push(A.el(null, { kind: 'static', text: t, key: 'ofp:' + (i + 1) + ':' + t }));
      }
    });

  // Payload's boarding card: "0:00 FUEL" and "8:52 PAYLOAD" count down. Each is a text row keyed on its
  // caption, so the time updates in place.
  A.block('loading-time',
    function (el) { return /^H[1-6]$/.test(el.tagName) && !!el.querySelector('#loading-time-fuel, #loading-time-payload'); },
    function (el, els) {
      var cap = A.ownText(el);
      els.push(A.el(el, { kind: 'static', text: A.txt(el), key: 'readout:loading:' + cap }));
    });

  // The Dashboard's red WARNING card, shown only while a simulator assistance function is on (hidden in
  // every capture): ONE alert, said at once (PEFB-6), its bullet list read as a comma list.
  A.block('assist-warning',
    function (el) { return el.id === 'assistWarn'; },
    function (el, els) {
      var head = A.txt(el.querySelector('h1, h2, h3, h4, h5, h6'));
      var parts = A.txt(el.querySelector('p')).split('\u2022'), items = [];
      for (var i = 1; i < parts.length; i++) { var t = A.clean(parts[i]); if (t) items.push(t); }
      var body = A.clean(parts[0]) + (items.length ? ' ' + items.join(', ') : '');
      var text = head && body ? head + ': ' + body : (head || body);
      if (text) els.push(A.el(el, { kind: 'alert', live: 'assertive', text: text, key: 'alert:assistWarn' }));
    });

  // ---------------------------------------------------------------------------------
  // the walk
  // ---------------------------------------------------------------------------------

  A.headingLevel = function (el) {
    var t = el.tagName;
    if (t === 'H1' || t === 'H5') return 2;
    if (t === 'H2' || t === 'H3' || t === 'H4') return 3;
    if (t === 'H6') return 4;
    return 0;
  };

  A.INLINE = { SPAN: 1, SMALL: 1, B: 1, I: 1, STRONG: 1, EM: 1, BR: 1, A: 1 };
  A.onlyInline = function (el) {
    for (var i = 0; i < el.children.length; i++) if (!A.INLINE[el.children[i].tagName]) return false;
    return true;
  };

  // One static row right after a Take Off button, in measured facts only (2026-11-20, 2026-11-29): where
  // Sync takes each value, and that the MCDU still has to confirm what Send to FMS sent. Listed only while
  // the button is (a hidden button is never reached).
  A.NOTES = {
    syncMetar: { key: 'note:sync-metar',
      text: 'Sync fills the wind, temperature and altimeter from the departure\'s METAR, and the take-off weight from the FMS\'s INIT B (0.0 when INIT B holds no weights); the runway, its length and heading come from the runway list.' },
    send: { key: 'note:send-to-fms',
      text: 'After Send to FMS, the MCDU\'s PERF TAKE OFF page offers the speeds: confirm them there (CONFIRM TO DATA).' }
  };

  A.walkInto = function (root, els, pageName) {
    A._pageName = pageName;
    function walk(el) {
      if (!el || el.nodeType !== 1) return;
      var tag = el.tagName;
      if (tag === 'SCRIPT' || tag === 'STYLE' || tag === 'IMG' || tag === 'svg' || tag === 'SVG' || tag === 'CANVAS' || tag === 'HR') return;
      if (A.isHidden(el)) return;
      if (A.runBlocks(el, els)) return;

      if (A.isControl(el)) {
        var c = A.controlFor(el);
        if (c && (c.text || c.value || c.controlType)) {
          els.push(c);
          var note = el.id && A.NOTES.hasOwnProperty(el.id) ? A.NOTES[el.id] : null;
          if (note) els.push(A.el(null, { kind: 'static', text: note.text, key: note.key }));
        }
        return;
      }

      var lvl = A.headingLevel(el);
      if (lvl > 0) {
        if (el.hasAttribute(A.CLAIM)) return;
        // Controls inside a heading (the perf cards' SYNC button, the runway list's Cancel) are
        // still controls: read the heading's own text, then walk its children.
        var hasCtrl = el.querySelector('button, input, div');
        var ht = hasCtrl ? A.ownText(el) : A.txt(el);
        // A page's own title repeated as its first heading ("SETTINGS" under Settings) reads twice;
        // the same words as a SECTION heading further down (Ground Equipment's card) are kept.
        var last = els.length ? els[els.length - 1] : null;
        var dup = last && last.kind === 'heading' && last.level === 1 && ht.toLowerCase() === String(pageName).toLowerCase();
        if (ht && !dup) els.push(A.el(el, { kind: 'heading', text: ht, level: lvl }));
        if (hasCtrl) for (var h = 0; h < el.children.length; h++) walk(el.children[h]);
        return;
      }

      if (el.hasAttribute(A.CLAIM)) return;

      // A paragraph or a box of inline runs is ONE line ("Maintenance system is currently set to:
      // REALISTIC"), not one line per span.
      if (A.onlyInline(el) && !el.querySelector('button, input')) {
        var t = A.txt(el);
        if (el.id && A.STATICS[el.id]) t = A.STATICS[el.id] + ': ' + (t || '-');
        if (t && !(t.length <= 1 && !/[0-9A-Za-z]/.test(t))) {
          els.push(A.el(el, { kind: 'static', text: t, key: el.id ? 'readout:' + el.id : undefined }));
        }
        return;
      }

      var own = A.ownText(el);
      if (own) els.push(A.el(el, { kind: 'static', text: own }));
      for (var k = 0; k < el.children.length; k++) walk(el.children[k]);
    }
    walk(root);
  };

  // ---------------------------------------------------------------------------------
  // the screen in front of the pilot
  // ---------------------------------------------------------------------------------

  A.currentPageWrapper = function () {
    var r = A.byId('renderer');
    if (!r) return null;
    for (var i = 0; i < r.children.length; i++) if (A.hasClass(r.children[i], 'visiblePage')) return r.children[i];
    return null;
  };

  A.pageNameOf = function (wrap) {
    if (!wrap) return '';
    for (var i = 0; i < wrap.children.length; i++) {
      var c = wrap.children[i];
      if (c.id && A.PAGES[c.id]) return A.PAGES[c.id];
      if (A.hasClass(c, 'page-title')) {
        var t = A.txt(c);
        return t ? t.charAt(0) + t.slice(1).toLowerCase() + ' Map' : 'Map';
      }
    }
    return 'Page';
  };

  A.currentPage = function () {
    if (A.overlayShown('powered-off')) return 'Powered off';
    if (A.overlayShown('confirm-box')) return 'Confirm Panel State';
    if (A.overlayShown('control-box')) return 'EFB Menu';
    return A.pageNameOf(A.currentPageWrapper());
  };

  A.overlayShown = function (id) { var e = A.byId(id); return !!e && A.shownChain(e); };

  // ---------------------------------------------------------------------------------
  // notices — the tablet's notie toasts, held until read
  // ---------------------------------------------------------------------------------
  // notie appends each notice ("Panel State Set - Cold and Dark") straight to <body>, a fresh element
  // every time, and removes it a moment later. Measured 2026-11-29 on the SimBrief download: "SimBrief
  // Plan Requested" stayed about half a second and the error after it about 3.3 s, while BA's window
  // polls every 600 ms (1500 ms when idle), so a notice read only at scrape time could come and go
  // unheard. The observer copies each one the moment the page adds it (A.captureNotice), and a scrape
  // lists it from that held list while it is on screen and for A.NOTICE_HOLD_MS after it goes. One
  // appearance is ONE alert under its own key (notice:<n>), so the shell speaks it once; the same
  // words shown again later are a new notice, spoken again, and replace the old one.
  // While BA's window is hidden nothing scrapes, so a notice's going is never seen: one that has gone is
  // also let go once A.NOTICE_HOLD_MS + A.NOTICE_SHOWN_MAX_MS after the agent first saw it (the longest
  // measured stayed about 3.3 s, shown 295 ms to 3,588 ms after its press), so a reopened window does not
  // read every notice of the time it was hidden at once. One still on screen stays, however old.
  A.NOTICE_HOLD_MS = 4000;
  A.NOTICE_SHOWN_MAX_MS = 5000;
  A.NOTICE_MAX = 10;
  A._notices = [];      // { id, node, text, seen, gone }  seen: when first seen; gone: first seen off screen, else 0
  A._noticeSeq = 0;

  A.isNotice = function (n) { return !!n && n.nodeType === 1 && A.hasClass(n, 'notie-container'); };

  // Marked on the node, which outlives this agent: a re-install never takes one appearance twice.
  A.captureNotice = function (n) {
    if (!A.isNotice(n) || n.__msfsbaA330Notice) return;
    var text = A.txt(n.querySelector('.notie-textbox-inner') || n);
    if (!text) return;                              // no words yet: the next scrape's sweep takes it
    n.__msfsbaA330Notice = true;
    var keep = [];
    for (var i = 0; i < A._notices.length; i++) if (A._notices[i].text !== text) keep.push(A._notices[i]);
    keep.push({ id: ++A._noticeSeq, node: n, text: text, seen: Date.now(), gone: 0 });
    while (keep.length > A.NOTICE_MAX) keep.shift();
    A._notices = keep;
    A._dirty = true;
  };

  A.noticeRecords = function (records) {
    for (var i = 0; records && i < records.length; i++) {
      var added = records[i].addedNodes;
      for (var j = 0; added && j < added.length; j++) {
        var n = added[j];
        if (!n || n.nodeType !== 1) continue;
        if (A.isNotice(n)) { A.captureNotice(n); continue; }
        var inner = n.querySelectorAll ? n.querySelectorAll('.notie-container') : [];
        for (var k = 0; k < inner.length; k++) A.captureNotice(inner[k]);
      }
    }
  };

  A.toasts = function (els) {
    var ts = document.querySelectorAll('.notie-container');
    for (var i = 0; i < ts.length; i++) A.captureNotice(ts[i]);   // one shown before the observer saw it
    var now = Date.now(), keep = [];
    for (var j = 0; j < A._notices.length; j++) {
      var n = A._notices[j];
      var shown = document.documentElement.contains(n.node) && A.shownChain(n.node);
      if (!n.seen) n.seen = now;                    // taken over from an agent that did not stamp it
      if (shown) n.gone = 0;
      else if (!n.gone) n.gone = now;
      if (!shown && (now - n.gone > A.NOTICE_HOLD_MS || now - n.seen > A.NOTICE_HOLD_MS + A.NOTICE_SHOWN_MAX_MS)) continue;
      keep.push(n);
      els.push(A.el(null, { kind: 'alert', live: 'assertive', text: n.text, key: 'notice:' + n.id }));
      if (!shown) continue;                         // a notice that has gone has no button to press
      var bs = n.node.querySelectorAll('.notie-button');
      for (var b = 0; b < bs.length; b++) els.push(A.button(bs[b], A.txt(bs[b]) || 'OK'));
    }
    A._notices = keep;
  };

  A.headerControls = function (els) {
    var sb = A.byId('side-bar');
    if (sb && A.shownChain(sb)) {
      els.push(A.el(null, { kind: 'heading', level: 2, text: 'Pages' }));
      A.runBlocks(sb, els);
    }
    var home = A.byId('menu-home-button');
    if (home && A.shownChain(home)) els.push(A.button(home, 'Home'));
    var maint = A.byId('toggle-maintenance');
    if (maint && A.shownChain(maint)) els.push(A.button(maint, 'Maintenance timers'));
    var gear = A.byId('control-box-button-icon');
    if (gear && A.shownChain(gear)) els.push(A.button(gear, 'EFB menu (power, lock, brightness, panel states)'));
  };

  // The clock and the maintenance timers close the page, so they never stand between the pilot and
  // the page's own content.
  A.footer = function (els, pageName) {
    var times = A.root().querySelectorAll('#right-menu-bar .time');
    for (var i = 0; i < times.length; i++) {
      var small = times[i].querySelector('.time-small');
      var label = small ? A.txt(small) : '';
      var val = A.ownText(times[i]);
      if (!val) continue;
      if (/^\d{4}$/.test(val)) val = val.slice(0, 2) + ':' + val.slice(2);
      var name = /zulu/i.test(label) ? 'Zulu time' : (/local/i.test(label) ? 'Local time' : 'Time');
      els.push(A.el(times[i], { kind: 'static', text: name + ': ' + val, key: 'readout:time-' + i }));
    }
    var timers = A.byId('timerContainer');
    if (timers && A.shownChain(timers)) {
      els.push(A.el(null, { kind: 'heading', level: 2, text: 'Maintenance timers' }));
      A.walkInto(timers, els, pageName);
    }
  };

  // A full-screen overlay inside a page (runway list, OFP viewer, checklist): shown modally, since
  // it covers the page — reading the page behind it would offer buttons the pilot cannot reach.
  A.pageOverlay = function (wrap) {
    // applyingLoad (Payload's loading-speed dialog) and enterZFWForm (Enter a ZFW) are boxes the size of the
    // whole screen (measured 2026-11-29: 0,0 to the screen's corner), so they cover the page behind them.
    // So does throttlePanel (Options; its box is 0,0 to 2048,1476 in the capture, the whole screen).
    var ids = ['runwayPanel', 'land_runwayPanel', 'ofp_viewer', 'checklist_viewer', 'applyingLoad', 'enterZFWForm',
               'throttlePanel'];
    for (var i = 0; i < ids.length; i++) {
      var e = A.byId(ids[i]);
      if (e && wrap.contains(e) && A.shownChain(e)) return e;
    }
    return null;
  };

  // The overlays whose box is the whole screen (measured 2026-11-29), shown over the side bar too.
  A.FULL_SCREEN = { applyingLoad: 1, enterZFWForm: 1, throttlePanel: 1 };
  A.fullScreenOverlay = function (wrap) {
    var lock = A.byId('lockscreen');
    if (lock && wrap.contains(lock)) return null;
    var ov = A.pageOverlay(wrap);
    return ov && A.FULL_SCREEN.hasOwnProperty(ov.id) ? ov : null;
  };

  A.weightsSubPage = function (wrap) {
    var p2 = A.byId('page2');
    if (!p2 || !wrap.contains(p2)) return null;
    var left = String(p2.style.left || '');
    return /^0(px|vw|%)?$/.test(left) ? 'page2' : 'page1';
  };

  A.collectPage = function (wrap, els, pageName) {
    if (A.byId('lockscreen') && wrap.contains(A.byId('lockscreen'))) {
      els.push(A.el(null, { kind: 'static', text: 'The EFB is locked.' }));
      var un = A.byId('lockscreen').querySelector('.home-button');
      if (un) els.push(A.button(un, 'Unlock'));
      return;
    }

    var ov = A.pageOverlay(wrap);
    if (ov) {
      if (ov.id === 'ofp_viewer') {
        els.push(A.el(null, { kind: 'heading', level: 2, text: 'Flight plan (OFP)' }));
        var pre = ov.querySelector('pre');
        var lines = pre ? String(pre.textContent || '').split(/\r?\n/) : [];
        for (var l = 0; l < lines.length; l++) {
          var ln = A.clean(lines[l]);
          if (ln) els.push(A.el(null, { kind: 'static', text: ln }));
        }
        var cl = ov.querySelector('button');
        if (cl) els.push(A.button(cl, 'Close'));
        return;
      }
      if (ov.id === 'checklist_viewer') {
        els.push(A.el(null, { kind: 'heading', level: 2, text: 'Checklist' }));
        els.push(A.el(null, { kind: 'static', text: 'The checklist is a picture and cannot be read.' }));
        var cc = ov.querySelector('button');
        if (cc) els.push(A.button(cc, 'Close'));
        return;
      }
      if (ov.id === 'applyingLoad') {
        // The dialog's headings are ONE assertive alert in the tablet's words (PEFB-6), then its buttons.
        var dl = [], heads = [];
        A.walkInto(ov, dl, pageName);
        for (var d = 0; d < dl.length; d++) if (dl[d].kind === 'heading') heads.push(dl[d].text);
        if (heads.length) {
          els.push(A.el(null, { kind: 'alert', live: 'assertive', text: heads.join('. ') + '.', key: 'alert:loading-speed' }));
        }
        for (var d2 = 0; d2 < dl.length; d2++) if (dl[d2].kind !== 'heading') els.push(dl[d2]);
        return;
      }
      A.walkInto(ov, els, pageName);              // the runway list
      // The picker lists nothing but Cancel when the FMS holds no departure (measured 2026-11-29): say so,
      // in words that name no cause. Take Off's list only; the landing list is not captured.
      if (ov.id === 'runwayPanel' && !ov.querySelector('.rwy-select')) {
        els.push(A.el(null, { kind: 'static', text: 'No runways listed.' }));
      }
      return;
    }

    var sub = A.weightsSubPage(wrap);
    if (sub) {
      var sw1 = A.byId('switcher_page1'), sw2 = A.byId('switcher_page2');
      if (sub === 'page1') {
        if (sw2 && A.shownChain(sw2)) els.push(A.button(sw2, 'Show weight and balance'));
        A.walkInto(A.byId('page1'), els, pageName);
      } else {
        if (sw1 && A.shownChain(sw1)) els.push(A.button(sw1, 'Show payload selection'));
        A.walkInto(A.byId('page2'), els, pageName);
      }
      return;
    }

    for (var k = 0; k < wrap.children.length; k++) {
      var c = wrap.children[k];
      if (c.id && /-bg$/.test(c.id)) continue;      // background art
      if (A.hasClass(c, 'page-title')) continue;    // already the page heading
      A.walkInto(c, els, pageName);
    }
  };

  A.collect = function () {
    var els = [];
    A._idx = 0;
    A._virtual = {};                               // every listing, the powered-off one included
    A._stampAs = A._answered;                      // the first listing after an answer, and only it
    A._answered = null;
    var stale = document.querySelectorAll('[' + A.ATTR + ']');
    for (var s = 0; s < stale.length; s++) stale[s].removeAttribute(A.ATTR);
    A.markClaims();

    var page = A.currentPage();
    A.toasts(els);

    if (A.overlayShown('powered-off')) {
      els.push(A.el(null, { kind: 'static', text: 'The EFB is powered off.' }));
      els.push(A.button(A.byId('powered-off'), 'Power on'));
      return els;
    }

    if (A._ask) {
      // Dropped, and nothing pressed, when the page the press came from is no longer on screen or the
      // pressed element is gone.
      if (!A.askStillValid()) A._ask = null;
      else {
        els.push(A.el(null, { kind: 'alert', live: 'assertive', text: A._ask.text, key: 'confirm:question' }));
        // idx numbers no page stamp can reach, unique per question: a click posted from an older listing
        // (a stale page idx, or an earlier question's Yes) never answers this one. No first (A.GUARDED).
        var vb = A.VIRTUAL_BASE + 2 * A._ask.seq;
        var no = A.el(null, { kind: 'button', clickable: true, text: A._ask.no, key: 'confirm:no', idx: vb + 1 });
        var yes = A.el(null, { kind: 'button', clickable: true, text: A._ask.yes, key: 'confirm:yes', idx: vb });
        A._virtual[yes.idx] = 'yes';
        A._virtual[no.idx] = 'no';
        els.push(no, yes);
        return els;
      }
    }

    if (A.overlayShown('confirm-box')) {
      var cb = A.byId('confirm-box');
      els.push(A.el(null, { kind: 'heading', level: 1, text: 'Confirm New Panel State' }));
      if (A._pendingPanel) els.push(A.el(null, { kind: 'static', text: 'Load panel state: ' + A._pendingPanel + '?' }));
      var bs = cb.querySelectorAll('button');
      for (var b = 0; b < bs.length; b++) if (!A.isHidden(bs[b])) els.push(A.button(bs[b], A.txt(bs[b])));
      return els;
    }

    if (A.overlayShown('control-box')) {
      els.push(A.el(null, { kind: 'heading', level: 1, text: 'EFB Menu' }));
      A.walkInto(A.byId('control-box'), els, page);
      var gear = A.byId('control-box-button-icon');
      if (gear) els.push(A.button(gear, 'Close menu'));
      return els;
    }

    var wrap = A.currentPageWrapper();
    // A full-screen overlay covers the side bar and the header controls, so they are not listed: the
    // overlay's own first control is then the first one, and the shell's focus lands there.
    var full = wrap ? A.fullScreenOverlay(wrap) : null;
    if (!full) A.headerControls(els);
    if (!wrap) {
      els.push(A.el(null, { kind: 'static', text: 'No EFB page is showing.' }));
      return els;
    }
    // The loading-speed dialog opens with its own alert; no page heading stands before it.
    if (!(full && full.id === 'applyingLoad')) els.push(A.el(null, { kind: 'heading', level: 1, text: page }));
    A.collectPage(wrap, els, page);
    A.footer(els, page);

    var off = A.byId('inputDisabled');
    if (off && A.shownChain(off)) els.push(A.el(off, { kind: 'alert', live: 'assertive', text: A.txt(off) }));
    return els;
  };

  // ---------------------------------------------------------------------------------
  // scrape, with the dirty gate
  // ---------------------------------------------------------------------------------

  A._everScraped = false;
  A._dirty = true;
  A._pollCount = 0;
  A._obs = null;
  A._sig = '';
  A.OBSERVER_OPTS = { childList: true, subtree: true, characterData: true, attributes: true };
  A.FORCE_FULL_EVERY = 10;

  // The EFB writes most of its values through the .value / .checked PROPERTIES, which no
  // MutationObserver sees (a calculated V1 would sit stale until the forced full scrape). So the
  // gate also compares a cheap signature of every input's live value.
  A.valueSig = function () {
    var ins = A.root().querySelectorAll('input'), s = '';
    for (var i = 0; i < ins.length; i++) s += (ins[i].checked ? '1' : '0') + ins[i].value + '\u001f';
    return s;
  };

  // SELF-TRIGGER TRAP (MD-11 lesson): collect() stamps and clears attributes inside the observed
  // subtree, so the observer is disconnected for exactly its duration.
  A.scrape = function () {
    try {
      A._pollCount++;
      var sig = A.valueSig();
      if (sig !== A._sig) { A._sig = sig; A._dirty = true; }
      if (A._notices.length) A._dirty = true;        // a held notice leaves the list with no mutation
      var forceFull = !A._everScraped || (A._pollCount % A.FORCE_FULL_EVERY === 0);
      if (!A._dirty && !forceFull) return JSON.stringify({ ok: true, unchanged: true });
      A._dirty = false;
      A._everScraped = true;

      var els;
      A.disconnect();
      try { els = A.collect(); }
      finally { A.observe(); }
      return JSON.stringify({ ok: true, page: A.currentPage(), elements: els });
    } catch (e) {
      return JSON.stringify({ ok: false, error: String(e && e.message ? e.message : e) });
    }
  };

  // ---------------------------------------------------------------------------------
  // input
  // ---------------------------------------------------------------------------------

  A.find = function (idx) { return document.querySelector('[' + A.ATTR + '="' + idx + '"]'); };

  // Coherent GT exposes some event constructors (PointerEvent) whose instances dispatchEvent then
  // rejects ("must be an instance of Event", seen live 2026-10-07), so anything that is not a real
  // Event falls back to a plain one — and a failed preamble event never blocks the click itself.
  A.fire = function (el, type, Ctor) {
    var ev = null;
    try { if (Ctor) ev = new Ctor(type, { bubbles: true, cancelable: true, view: window }); } catch (e) { ev = null; }
    if (!ev || !(ev instanceof window.Event)) { ev = document.createEvent('Event'); ev.initEvent(type, true, true); }
    try { el.dispatchEvent(ev); } catch (e2) {}
  };

  // ONE click event (the MD-11 lesson: a synthetic 'click' beside el.click() runs onclick twice,
  // and every handler here is a toggle — twice is no press at all).
  A.click = function (el) {
    A.fire(el, 'pointerdown', window.PointerEvent || window.MouseEvent);
    A.fire(el, 'mousedown', window.MouseEvent);
    A.fire(el, 'pointerup', window.PointerEvent || window.MouseEvent);
    A.fire(el, 'mouseup', window.MouseEvent);
    if (typeof el.click === 'function') el.click();
    else A.fire(el, 'click', window.MouseEvent);
  };

  // The pressed element is still there, shown, and on the page the press came from.
  A.askShows = function (q) {
    var el = A.byId(q.id);
    return !!el && document.documentElement.contains(el) && A.shownChain(el) && A.currentPage() === q.page;
  };
  A.askStillValid = function () { return !!A._ask && A.askShows(A._ask); };

  // The press itself: one click of the tablet's element. The chock/cover press is clickElement's own, before
  // any question (no cover is guarded, so Yes never reaches one).
  A.press = function (el) {
    if (A.PANEL_STATES[el.id]) A._pendingPanel = A.PANEL_STATES[el.id];
    A.click(el);
  };

  A.clickElement = function (idx) {
    if (A._virtual[idx]) {                       // Yes or No: no element on the tablet's page
      var answer = A._virtual[idx], q = A._ask;
      A._virtual = {};
      A._ask = null;
      A._dirty = true;
      if (!q) return true;
      A._answered = { id: q.id, idx: Number(idx) };   // the focus comes back to the pressed element
      if (answer !== 'yes') return true;         // No drops the press
      if (!A.askShows(q)) return false;          // the page or the element has gone: press nothing
      var target = A.byId(q.id);
      if (target.disabled || A.hasClass(target, 'disabled')) return false;   // greyed out since: refuse
      try { A.press(target); return true; } catch (e) { return false; }
    }
    var el = A.find(idx);
    if (!el) return false;
    if (el.disabled || A.hasClass(el, 'disabled')) return false;   // greyed out: refuse, never claim a press
    if (A.isChoiceGroup(el)) return false;                          // a dropdown is set, not pressed
    try {
      if (A.coverPress(el)) { A._dirty = true; return true; }   // the EFB's own chock/cover press does nothing
      var g = A.guard(el);
      if (g) {                                   // asks first: nothing is pressed until Yes
        A._ask = { id: el.id, page: A.currentPage(), text: g.text, no: g.no, yes: g.yes, seq: ++A._askSeq };
        A._dirty = true;
        return true;
      }
      A.press(el);
      A._dirty = true;
      return true;
    } catch (e) { return false; }
  };

  A.setValue = function (idx, text) {
    var el = A.find(idx);
    if (!el) return false;
    try {
      var want = A.clean(text);
      if (A.isChoiceGroup(el)) {
        var rs = el.querySelectorAll('input[type="radio"]');
        for (var i = 0; i < rs.length; i++) {
          if ((A.radioLabel(rs[i]) || rs[i].id) !== want) continue;
          if (rs[i].disabled) return false;
          if (rs[i].checked) return true;           // already there: nothing to press
          A.click(rs[i]);                           // the EFB's onclick on the radio commits it
          A._dirty = true;
          return true;
        }
        return false;
      }
      if (el.tagName !== 'INPUT') return false;
      var ty = String(el.getAttribute('type') || el.type || 'text').toLowerCase();
      if (el.disabled || el.readOnly || el.hasAttribute('readonly')) return false;
      if (ty === 'button' || ty === 'submit' || ty === 'radio') return false;
      if (ty === 'checkbox') {
        var on = String(text).toLowerCase() === 'true';
        if (el.checked === on) return true;
        A.click(el);
        A._dirty = true;
        return true;
      }

      // Never focus(): an EFB input's onfocus grabs the sim keyboard (FOCUS_INPUT_FIELD) and pops
      // the on-screen keyboard. Write the value, then fire what the page listens to.
      el.value = String(text);
      if (ty === 'range') {
        // The sliders commit on onmousemove (brightness, cargo lights, volumes), not change.
        A.fire(el, 'input', window.Event);
        A.fire(el, 'change', window.Event);
        A.fire(el, 'mousemove', window.MouseEvent);
        A.fire(el, 'mouseup', window.MouseEvent);
      } else {
        A.fire(el, 'input', window.Event);
        A.fire(el, 'change', window.Event);
        // LOAD-BEARING: SimBrief ID, Hoppie code and the Weight and Balance boxes save ONLY on
        // onkeyup. Without it the text shows and is never committed.
        A.fire(el, 'keyup', window.KeyboardEvent || window.Event);
        A.fire(el, 'blur', window.FocusEvent || window.Event);
      }
      A._dirty = true;
      return true;
    } catch (e) { return false; }
  };

  // ---------------------------------------------------------------------------------
  // install
  // ---------------------------------------------------------------------------------

  // Measured live (2026-10-07, two seconds parked on the Home page): the ONLY mutations were the
  // maintenance-timer spinner (#maint-spin, style.transform every 250 ms), the enroute map's aircraft
  // icon (#position-icon img, style ~4 Hz) and the hidden Development page's variable watcher
  // (#watcherList, rebuilt every few hundred ms). Counted, they kept every poll dirty. So:
  //   - an attribute change on an IMG is a picture moving, never text the reader shows;
  //   - anything inside a page that is not on screen is read when that page is shown (its wrapper's
  //     class change to visiblePage is itself a record that counts).
  A.inHiddenPage = function (n) {
    for (; n && n.nodeType === 1; n = n.parentElement) if (A.hasClass(n, 'hiddenPage')) return true;
    return false;
  };
  A.relevant = function (records) {
    for (var i = 0; i < records.length; i++) {
      var r = records[i], t = r.target;
      if (t && t.nodeType !== 1) t = t.parentElement;           // characterData: the text node's element
      if (r.type === 'attributes' && t && t.tagName === 'IMG') continue;
      if (t && A.inHiddenPage(t)) continue;
      return true;
    }
    return false;
  };

  A.observe = function () {
    if (!A._obs) return;
    try {
      A._obs.observe(A.root(), A.OBSERVER_OPTS);
      // notie toasts are appended directly to <body>.
      if (document.body && A.root() !== document.body) A._obs.observe(document.body, { childList: true });
    } catch (e) {}
  };
  // Records not yet delivered are dropped by disconnect(): a notice among them is taken first.
  A.disconnect = function () {
    if (!A._obs) return;
    try { A.noticeRecords(A._obs.takeRecords()); } catch (e) {}
    try { A._obs.disconnect(); } catch (e2) {}
  };

  try {
    if (window.__MSFSBA_A330_EFB_OBS && typeof window.__MSFSBA_A330_EFB_OBS.disconnect === 'function') {
      window.__MSFSBA_A330_EFB_OBS.disconnect();
    }
  } catch (e) {}

  // The client re-installs over a live agent: take over the notices it holds and its counter, so a
  // notice not read yet is not lost and a key the window has already spoken is never reused; and the
  // question counter, so a Yes or No idx the window has already listed is never reused either.
  var previous = window.__MSFSBA_A330_EFB;
  if (previous && previous._notices instanceof Array) {
    A._notices = previous._notices;
    A._noticeSeq = previous._noticeSeq || 0;
  }
  if (previous) A._askSeq = previous._askSeq || 0;

  try {
    A._obs = new MutationObserver(function (records) {
      A.noticeRecords(records);
      if (A.relevant(records)) A._dirty = true;
    });
    A.observe();
    window.__MSFSBA_A330_EFB_OBS = A._obs;
  } catch (e) {
    // No observer -> never gate. Slower, but a stale screen is far worse than a busy one.
    A._obs = null;
    A._dirty = true;
    A.scrape = (function (inner) {
      return function () { A._dirty = true; return inner.apply(A, arguments); };
    })(A.scrape);
  }

  window.__MSFSBA_A330_EFB = A;
  return A.INSTALLED;
})();
