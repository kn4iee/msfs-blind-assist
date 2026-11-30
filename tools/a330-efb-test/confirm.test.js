'use strict';
// Task 5: presses that change the aircraft wholesale ask Yes or No in BA's window first (the table in
// docs/a330/evidence/07-efb.md, "Presses that change the aircraft wholesale"). The question is part of
// the agent's listing; its Yes and No are virtual (no element is added to the tablet's page). The question
// replaces the page, so the shell's focus falls on its first button: that is No, and each answer says what
// it does, so a stray second Enter never starts what the pilot was asked about.
const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const path = require('path');
const { load, loadHtml } = require('./harness');

const AGENT = path.join(__dirname, '..', '..', 'MSFSBlindAssist', 'Resources', 'coherent-a330-efb-agent.js');
const VIRTUAL_BASE = 1000000000;

// A scrape that follows an unchanged page answers unchanged: force a full one.
const els = h => { h.agent._dirty = true; return JSON.parse(h.agent.scrape()).elements; };
// One scrape a call (the failure message reuses it): the listing after an answer is not the one after it.
const row = (h, text) => {
  const l = els(h);
  const r = l.find(e => e.text === text);
  assert.ok(r, 'no row "' + text + '" in:\n' + l.map(e => e.kind + '|' + e.text).join('\n'));
  return r;
};
// The row of the tablet's own element with this id.
const rowOf = (h, id) => {
  const r = els(h).find(e => e.kind === 'button' && h.agent.find(e.idx) === h.document.getElementById(id));
  assert.ok(r, 'no row for #' + id);
  return r;
};
// The question's own Yes or No button, found by its key (its words name the action).
const answer = (h, which) => {
  const r = els(h).find(e => e.key === 'confirm:' + which);
  assert.ok(r, 'no ' + which + ' button');
  return r;
};
// A counter on the tablet's own element: how often the tablet's button was really pressed.
const count = (h, id) => {
  const c = { n: 0 };
  h.document.getElementById(id).onclick = () => { c.n++; };
  return c;
};
const asks = h => els(h).some(e => e.key === 'confirm:question');
const PS = [['panelstate_0', 'Cold & Dark'], ['panelstate_3', 'On GPU'], ['panelstate_2', 'On APU'], ['panelstate_1', 'Ready for Takeoff']];

// Every guarded press: fixture, element id, the question, then the No and the Yes it offers.
const KEEP = 'No, keep the cockpit as it is';
const PANEL_Q = name => 'Load the panel state ' + name + '? The tablet sets the cockpit at once.';
const QUESTIONS = [
  ['panel-state', 'panelstate_0', PANEL_Q('Cold & Dark'), KEEP, 'Yes, load Cold & Dark'],
  ['panel-state', 'panelstate_3', PANEL_Q('On GPU'), KEEP, 'Yes, load On GPU'],
  ['panel-state', 'panelstate_2', PANEL_Q('On APU'), KEEP, 'Yes, load On APU'],
  ['panel-state', 'panelstate_1', PANEL_Q('Ready for Takeoff'), KEEP, 'Yes, load Ready for Takeoff'],
  ['payload-empty-kg', 'applyLoadButton', 'Apply the load? The tablet first empties the aircraft, then asks the loading speed.',
    'No, do not apply the load', 'Yes, apply the load'],
  ['ground-doors-closed-gpu-on', 'pb_left', 'Start the pushback to the left?', 'No, do not push back', 'Yes, start the pushback to the left'],
  ['ground-doors-closed-gpu-on', 'pb_right', 'Start the pushback to the right?', 'No, do not push back', 'Yes, start the pushback to the right'],
  ['ground-doors-closed-gpu-on', 'pb_aft', 'Start the pushback straight?', 'No, do not push back', 'Yes, start the pushback straight']
];

test('a_panel_state_load_asks_first', () => {
  PS.forEach(([id, name]) => {
    const h = load('panel-state');
    const c = count(h, id);
    const card = row(h, name);
    assert.strictEqual(card.kind, 'button', name + ' is a button');
    assert.ok(!card.announceChange, name + ' announces nothing of its own');
    assert.strictEqual(h.agent.clickElement(card.idx), true);
    assert.strictEqual(c.n, 0, name + ' is not pressed before Yes');
    const l = els(h);
    assert.deepStrictEqual(l.map(e => e.kind + '|' + e.text), [
      'alert|' + PANEL_Q(name), 'button|' + KEEP, 'button|Yes, load ' + name]);
    assert.strictEqual(l[0].live, 'assertive');
    assert.strictEqual(h.agent.clickElement(answer(h, 'yes').idx), true);
    assert.strictEqual(c.n, 1, name + ' pressed exactly once after Yes');
    assert.ok(!asks(h), 'the question is gone');
    assert.deepStrictEqual(h.simWrites, []);
  });
});

// The first button of every question is No, and both answers name the action.
test('the_question_offers_no_first_and_each_answer_says_what_it_does', () => {
  QUESTIONS.forEach(([fixture, id, question, no, yes]) => {
    const h = load(fixture);
    h.agent.clickElement(rowOf(h, id).idx);
    const l = els(h);
    assert.deepStrictEqual(l.map(e => e.kind + '|' + e.text), ['alert|' + question, 'button|' + no, 'button|' + yes], id);
    assert.deepStrictEqual(l.map(e => e.key), ['confirm:question', 'confirm:no', 'confirm:yes'], id);
    assert.strictEqual(l.filter(e => e.kind === 'button')[0].key, 'confirm:no', id + ': the first button is No');
  });
});

test('the_question_rows_have_stable_keys_and_no_element_on_the_page', () => {
  const h = load('panel-state');
  const before = h.document.querySelectorAll('*').length;
  h.agent.clickElement(row(h, 'On GPU').idx);
  const l = els(h);
  assert.deepStrictEqual(l.map(e => e.key), ['confirm:question', 'confirm:no', 'confirm:yes']);
  assert.strictEqual(h.document.querySelectorAll('*').length, before, 'nothing added to the tablet page');
  assert.ok(l.every(e => !e.announceChange));
});

// The shell's dirty gate: the question is listed by the very next scrape, not only a forced one.
test('the_question_shows_on_the_very_next_unforced_scrape', () => {
  const h = load('panel-state');
  const scrape = () => JSON.parse(h.agent.scrape());
  const first = scrape();
  assert.ok(first.elements, 'the first scrape is full');
  assert.strictEqual(scrape().unchanged, true, 'an unchanged page answers unchanged');
  assert.strictEqual(h.agent.clickElement(first.elements.find(e => e.text === 'On GPU').idx), true);
  const next = scrape();
  assert.ok(next.elements, 'the scrape after the press is full');
  assert.deepStrictEqual(next.elements.map(e => e.key), ['confirm:question', 'confirm:no', 'confirm:yes']);
  assert.strictEqual(h.agent.clickElement(next.elements.find(e => e.key === 'confirm:no').idx), true);
  const after = scrape();
  assert.ok(after.elements && after.elements.some(e => e.text === 'On GPU'), 'the page is back on the next scrape');
});

test('no_presses_nothing_and_the_page_returns', () => {
  const h = load('panel-state');
  const c = count(h, 'panelstate_2');
  h.agent.clickElement(row(h, 'On APU').idx);
  assert.strictEqual(h.agent.clickElement(answer(h, 'no').idx), true);
  assert.strictEqual(c.n, 0);
  assert.strictEqual(row(h, 'On APU').kind, 'button');
  assert.ok(!asks(h));
  assert.deepStrictEqual(h.simWrites, []);
});

// After an answer the question's rows go and no row of the page stayed, so the shell gives the focus to
// the control rebuilt in their place that carries the agent idx of the button pressed (FbwEfbForm, the
// render's holderIdx rule). So the first listing after an answer stamps the element the question came
// from with the answered button's idx; every later listing stamps it as usual.
['no', 'yes'].forEach(which => {
  test('after_' + which + '_the_pressed_element_carries_its_idx_in_the_next_listing_only', () => {
    [['panel-state', 'panelstate_3'], ['ground-doors-closed-gpu-on', 'pb_left'], ['payload-empty-kg', 'applyLoadButton']].forEach(([fixture, id]) => {
      const h = load(fixture);
      const c = count(h, id);
      h.agent.clickElement(rowOf(h, id).idx);
      const answered = answer(h, which).idx;
      assert.strictEqual(h.agent.clickElement(answered), true);
      assert.strictEqual(c.n, which === 'yes' ? 1 : 0, id);
      const next = els(h);
      const r = next.find(e => h.agent.find(e.idx) === h.document.getElementById(id));
      assert.ok(r, id + ' is listed');
      assert.strictEqual(r.idx, answered, id + ' carries the ' + which + ' idx');
      assert.strictEqual(next.filter(e => e.idx === answered).length, 1, id + ': no other row carries it');
      const later = els(h);
      assert.ok(later.every(e => e.idx !== answered), id + ': no later listing carries it');
      assert.ok(rowOf(h, id).idx < VIRTUAL_BASE, id + ' is stamped as usual again');
    });
  });
});

// The focus lands on that element: a press of it only asks again, never presses.
test('a_click_on_the_element_carrying_the_answered_idx_asks_again', () => {
  ['no', 'yes'].forEach(which => {
    const h = load('ground-doors-closed-gpu-on');
    const c = count(h, 'pb_left');
    h.agent.clickElement(rowOf(h, 'pb_left').idx);
    const first = [answer(h, 'no').idx, answer(h, 'yes').idx];
    h.agent.clickElement(first[which === 'no' ? 0 : 1]);
    const pressed = c.n;
    const r = rowOf(h, 'pb_left');
    assert.strictEqual(r.idx, first[which === 'no' ? 0 : 1], which);
    assert.strictEqual(h.agent.clickElement(r.idx), true, which);
    assert.strictEqual(c.n, pressed, which + ': nothing pressed');
    assert.ok(asks(h), which + ': asked again');
    [answer(h, 'no').idx, answer(h, 'yes').idx].forEach(i => assert.ok(first.indexOf(i) < 0, which + ': a new question has new idx'));
  });
});

test('apply_load_asks_first_and_yes_presses_it_once', () => {
  const h = load('payload-empty-kg');
  const c = count(h, 'applyLoadButton');
  assert.strictEqual(h.agent.clickElement(row(h, 'Apply load').idx), true);
  assert.strictEqual(c.n, 0);
  assert.strictEqual(els(h).find(e => e.kind === 'alert').text,
    'Apply the load? The tablet first empties the aircraft, then asks the loading speed.');
  h.agent.clickElement(answer(h, 'yes').idx);
  assert.strictEqual(c.n, 1);
  h.agent.clickElement(row(h, 'Apply load').idx);       // a second press asks again
  assert.strictEqual(c.n, 1);
  assert.ok(asks(h));
  assert.deepStrictEqual(h.simWrites, []);
});

test('apply_load_no_presses_nothing', () => {
  const h = load('payload-empty-kg');
  const c = count(h, 'applyLoadButton');
  h.agent.clickElement(row(h, 'Apply load').idx);
  h.agent.clickElement(answer(h, 'no').idx);
  assert.strictEqual(c.n, 0);
});

test('a_loading_speed_button_asks_nothing', () => {
  ['startLoad_instant', 'startLoad_fast', 'startLoad_real'].forEach(id => {
    const h = load('payload-load-dialog');
    const c = count(h, id);
    h.agent.clickElement(rowOf(h, id).idx);
    assert.strictEqual(c.n, 1, id);
    assert.ok(!asks(h), id + ' asks nothing');
  });
});

test('pushback_left_right_and_aft_ask_and_stop_does_not', () => {
  const Q = { pb_left: 'Start the pushback to the left?', pb_right: 'Start the pushback to the right?',
              pb_aft: 'Start the pushback straight?' };
  Object.keys(Q).forEach(id => {
    const h = load('ground-doors-closed-gpu-on');
    const c = count(h, id);
    h.agent.clickElement(rowOf(h, id).idx);
    assert.strictEqual(c.n, 0, id);
    assert.strictEqual(els(h).find(e => e.kind === 'alert').text, Q[id]);
    h.agent.clickElement(answer(h, 'yes').idx);
    assert.strictEqual(c.n, 1, id);
  });
  const h = load('ground-doors-closed-gpu-on');
  const c = count(h, 'pb_stop');
  h.agent.clickElement(rowOf(h, 'pb_stop').idx);
  assert.strictEqual(c.n, 1);
  assert.ok(!asks(h));
  assert.deepStrictEqual(h.simWrites, []);
});

test('a_question_whose_page_has_gone_presses_nothing', () => {
  const h = load('panel-state');
  const c = count(h, 'panelstate_1');
  h.agent.clickElement(row(h, 'Ready for Takeoff').idx);
  const yes = answer(h, 'yes');
  h.document.getElementById('panelstate_1').removeAttribute('data-vis');   // the page is no longer on screen
  assert.strictEqual(h.agent.clickElement(yes.idx), false);
  assert.strictEqual(c.n, 0);
  h.document.getElementById('panelstate_1').setAttribute('data-vis', '1');
  assert.ok(!asks(h), 'the question is dropped for good');
});

test('a_question_is_dropped_when_the_pressed_element_is_gone', () => {
  const h = load('panel-state');
  const c = count(h, 'panelstate_0');
  h.agent.clickElement(row(h, 'Cold & Dark').idx);
  const yes = answer(h, 'yes');
  h.document.getElementById('panelstate_0').remove();
  assert.strictEqual(h.agent.clickElement(yes.idx), false);
  assert.strictEqual(c.n, 0);
  assert.ok(!asks(h));
});

// Yes refuses an element greyed out since the question, as clickElement refuses one on the page.
test('yes_refuses_an_element_greyed_out_since_the_question', () => {
  [['ground-doors-closed-gpu-on', 'pb_left', 'disabled', el => { el.disabled = true; }],
   ['ground-doors-closed-gpu-on', 'pb_left', 'class', el => { el.classList.add('disabled'); }],
   ['panel-state', 'panelstate_3', 'class', el => { el.classList.add('disabled'); }]].forEach(([fixture, id, how, grey]) => {
    const h = load(fixture);
    const c = count(h, id);
    h.agent.clickElement(rowOf(h, id).idx);
    const yes = answer(h, 'yes').idx;
    grey(h.document.getElementById(id));
    assert.strictEqual(h.agent.clickElement(yes), false, id + ' ' + how);
    assert.strictEqual(c.n, 0, id + ' ' + how + ': not pressed');
    assert.ok(!asks(h), id + ' ' + how + ': the question is dropped');
  });
});

test('the_tablets_own_question_is_read_and_answered', () => {
  const box = '<div id="confirm-box" data-vis="1" data-rect="0,0,100,100">' +
    '<button id="cb_yes" data-vis="1" data-rect="0,0,10,10">Confirm</button>' +
    '<button id="cb_no" data-vis="1" data-rect="0,0,10,10">Cancel</button></div>';
  const html = fs.readFileSync(path.join(__dirname, 'fixtures', 'panel-state.html'), 'utf8')
    .replace(/^(<div id="iniEFB"[^>]*>)/, (m) => m + box);
  const h = loadHtml(html);
  h.agent._pendingPanel = 'On GPU';
  assert.deepStrictEqual(els(h).map(e => e.kind + '|' + e.text),
    ['heading|Confirm New Panel State', 'static|Load panel state: On GPU?', 'button|Confirm', 'button|Cancel']);
  const c = count(h, 'cb_yes');
  assert.strictEqual(h.agent.clickElement(row(h, 'Confirm').idx), true);
  assert.strictEqual(c.n, 1, "the tablet's own button is pressed once");
  assert.ok(!asks(h), 'BA asks nothing of its own');
});

test('the_chocks_and_covers_press_asks_nothing', () => {
  const h = load('ground-doors-closed-gpu-on');
  const covers = els(h).filter(e => e.kind === 'button' && /cover|chock/i.test(e.text));
  assert.ok(covers.length > 0);
  covers.forEach(r => { h.agent.clickElement(r.idx); assert.ok(!asks(h)); });
});

// [INI-9] and plan 07's Global Constraints: the temporary chock and cover press is not touched, so its
// call stays where it always was, first in clickElement's press path, before the guarded-press check.
test('the_cover_press_is_called_from_clickElement_before_the_question', () => {
  const h = load('ground-doors-closed-gpu-on');
  const src = h.agent.clickElement.toString();
  const line = "if (A.coverPress(el)) { A._dirty = true; return true; }   // the EFB's own chock/cover press does nothing";
  const at = src.indexOf(line);
  assert.ok(at >= 0, 'the cover press line is in clickElement');
  assert.ok(at < src.indexOf('A.guard'), 'before the guarded-press check');
  assert.ok(h.agent.press.toString().indexOf('coverPress') < 0, 'the press after Yes never reaches a cover');
});

// A press posted from the page listing can reach the agent after the question scrape: its idx must
// never answer the question.
test('a_stale_page_idx_clicked_after_the_question_scrape_presses_nothing', () => {
  const h = load('panel-state');
  const stale = els(h).filter(e => e.kind === 'button').map(e => e.idx);   // the page listing's idx numbers
  const c = count(h, 'panelstate_3');
  h.agent.clickElement(row(h, 'On GPU').idx);
  els(h);                                                                  // the question scrape
  stale.forEach(i => assert.strictEqual(h.agent.clickElement(i), false, 'stale idx ' + i));
  assert.strictEqual(c.n, 0);
  assert.ok(asks(h), 'the question is still waiting');
  assert.strictEqual(h.agent.clickElement(answer(h, 'yes').idx), true);
  assert.strictEqual(c.n, 1);
});

test('an_earlier_questions_idx_never_answers_a_later_one', () => {
  const h = load('panel-state');
  const c = count(h, 'panelstate_3');
  h.agent.clickElement(row(h, 'On GPU').idx);
  const yes1 = answer(h, 'yes').idx, no1 = answer(h, 'no').idx;
  h.agent.clickElement(no1);
  h.agent.clickElement(row(h, 'On GPU').idx);                              // the second question
  const yes2 = answer(h, 'yes').idx;
  assert.notStrictEqual(yes2, yes1);
  assert.strictEqual(h.agent.clickElement(yes1), false);
  assert.strictEqual(h.agent.clickElement(no1), false);
  assert.strictEqual(c.n, 0);
  assert.ok(asks(h));
});

// The client re-installs the agent over a live one: the question counter is taken over, as the notice
// counter is, so a later question never gets an earlier one's Yes or No idx.
test('a_reinstall_never_reuses_a_question_idx', () => {
  const h = load('panel-state');
  h.agent.clickElement(row(h, 'On GPU').idx);
  const old = [answer(h, 'yes').idx, answer(h, 'no').idx];
  h.window.eval(fs.readFileSync(AGENT, 'utf8'));
  assert.notStrictEqual(h.window.__MSFSBA_A330_EFB, h.agent, 'a new agent');
  h.agent = h.window.__MSFSBA_A330_EFB;
  h.agent.clickElement(row(h, 'On GPU').idx);
  [answer(h, 'yes').idx, answer(h, 'no').idx].forEach(i => assert.ok(old.indexOf(i) < 0, 'idx ' + i + ' was the earlier question\'s'));
});

// Every listing starts with no virtual button, the powered-off one included.
test('the_powered_off_listing_clears_the_question_buttons', () => {
  const h = load('panel-state');
  const c = count(h, 'panelstate_3');
  h.agent.clickElement(row(h, 'On GPU').idx);
  const yes = answer(h, 'yes').idx;
  const off = h.document.createElement('div');
  off.id = 'powered-off';
  off.setAttribute('data-vis', '1');
  h.document.getElementById('iniEFB').appendChild(off);
  assert.deepStrictEqual(els(h).map(e => e.kind + '|' + e.text), ['static|The EFB is powered off.', 'button|Power on']);
  assert.deepStrictEqual(Object.keys(h.agent._virtual), [], 'no virtual button outlives its listing');
  assert.strictEqual(h.agent.clickElement(yes), false);
  assert.strictEqual(c.n, 0);
});

test('a_virtual_idx_is_beyond_any_stamp_however_long_the_page', () => {
  const h = load('panel-state');
  h.agent.clickElement(row(h, 'On GPU').idx);
  const virtual = els(h).filter(e => /^confirm:(yes|no)$/.test(e.key)).map(e => e.idx);
  assert.strictEqual(virtual.length, 2);
  virtual.forEach(i => assert.ok(i >= VIRTUAL_BASE, 'idx ' + i));   // far beyond the stamps of any page
});

// After Yes on Apply load the tablet shows its full-screen loading-speed dialog (measured live 2026-11-29):
// built here in memory from the dialog capture, the listing then starts with the dialog's alert.
test('after_yes_on_apply_load_the_dialog_is_said_first', () => {
  const h = load('payload-empty-kg');
  h.agent.clickElement(row(h, 'Apply load').idx);
  h.agent.clickElement(answer(h, 'yes').idx);
  const dlg = h.document.getElementById('applyingLoad');
  const src = load('payload-load-dialog').document.getElementById('applyingLoad');
  dlg.innerHTML = src.innerHTML;
  dlg.setAttribute('style', 'display: block;');
  dlg.setAttribute('data-vis', '1');
  dlg.setAttribute('data-rect', '0,0,2048,1476');
  dlg.querySelectorAll('*').forEach(n => n.setAttribute('data-vis', '1'));
  const l = els(h);
  assert.strictEqual(l[0].kind, 'alert');
  assert.strictEqual(l[0].text, 'Preparing Aircraft. Select Loading Speed.');
  assert.strictEqual(l.find(e => e.kind === 'button').text, 'Load instantly');
  assert.ok(l.every(e => e.text !== 'Dashboard'));
});
