'use strict';
// Task 5: presses that change the aircraft wholesale ask Yes or No in BA's window first (the table in
// docs/a330/evidence/07-efb.md, "Presses that change the aircraft wholesale"). The question is part of
// the agent's listing; its Yes and No are virtual (no element is added to the tablet's page).
const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const path = require('path');
const { load, loadHtml } = require('./harness');

// A scrape that follows an unchanged page answers unchanged: force a full one.
const els = h => { h.agent._dirty = true; return JSON.parse(h.agent.scrape()).elements; };
const row = (h, text) => {
  const r = els(h).find(e => e.text === text);
  assert.ok(r, 'no row "' + text + '" in:\n' + els(h).map(e => e.kind + '|' + e.text).join('\n'));
  return r;
};
// The row of the tablet's own element with this id.
const rowOf = (h, id) => {
  const r = els(h).find(e => e.kind === 'button' && h.agent.find(e.idx) === h.document.getElementById(id));
  assert.ok(r, 'no row for #' + id);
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
      'alert|Load the panel state ' + name + '? The tablet sets the cockpit at once.', 'button|Yes', 'button|No']);
    assert.strictEqual(l[0].live, 'assertive');
    assert.strictEqual(h.agent.clickElement(row(h, 'Yes').idx), true);
    assert.strictEqual(c.n, 1, name + ' pressed exactly once after Yes');
    assert.ok(!asks(h), 'the question is gone');
    assert.deepStrictEqual(h.simWrites, []);
  });
});

test('the_question_rows_have_stable_keys_and_no_element_on_the_page', () => {
  const h = load('panel-state');
  const before = h.document.querySelectorAll('*').length;
  h.agent.clickElement(row(h, 'On GPU').idx);
  const l = els(h);
  assert.deepStrictEqual(l.map(e => e.key), ['confirm:question', 'confirm:yes', 'confirm:no']);
  assert.strictEqual(h.document.querySelectorAll('*').length, before, 'nothing added to the tablet page');
  assert.ok(l.every(e => !e.announceChange));
});

test('no_presses_nothing_and_the_page_returns', () => {
  const h = load('panel-state');
  const c = count(h, 'panelstate_2');
  h.agent.clickElement(row(h, 'On APU').idx);
  assert.strictEqual(h.agent.clickElement(row(h, 'No').idx), true);
  assert.strictEqual(c.n, 0);
  assert.strictEqual(row(h, 'On APU').kind, 'button');
  assert.ok(!asks(h));
  assert.deepStrictEqual(h.simWrites, []);
});

test('apply_load_asks_first_and_yes_presses_it_once', () => {
  const h = load('payload-empty-kg');
  const c = count(h, 'applyLoadButton');
  assert.strictEqual(h.agent.clickElement(row(h, 'Apply load').idx), true);
  assert.strictEqual(c.n, 0);
  assert.strictEqual(els(h).find(e => e.kind === 'alert').text,
    'Apply the load? The tablet first empties the aircraft, then asks the loading speed.');
  h.agent.clickElement(row(h, 'Yes').idx);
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
  h.agent.clickElement(row(h, 'No').idx);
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
    h.agent.clickElement(row(h, 'Yes').idx);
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
  const yes = row(h, 'Yes');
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
  const yes = row(h, 'Yes');
  h.document.getElementById('panelstate_0').remove();
  assert.strictEqual(h.agent.clickElement(yes.idx), false);
  assert.strictEqual(c.n, 0);
  assert.ok(!asks(h));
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
  assert.strictEqual(h.agent.clickElement(row(h, 'Yes').idx), true);
  assert.strictEqual(c.n, 1);
});

test('an_earlier_questions_idx_never_answers_a_later_one', () => {
  const h = load('panel-state');
  const c = count(h, 'panelstate_3');
  h.agent.clickElement(row(h, 'On GPU').idx);
  const yes1 = row(h, 'Yes').idx, no1 = row(h, 'No').idx;
  h.agent.clickElement(no1);
  h.agent.clickElement(row(h, 'On GPU').idx);                              // the second question
  const yes2 = row(h, 'Yes').idx;
  assert.notStrictEqual(yes2, yes1);
  assert.strictEqual(h.agent.clickElement(yes1), false);
  assert.strictEqual(h.agent.clickElement(no1), false);
  assert.strictEqual(c.n, 0);
  assert.ok(asks(h));
});

test('a_virtual_idx_is_beyond_any_stamp_however_long_the_page', () => {
  const h = load('panel-state');
  h.agent.clickElement(row(h, 'On GPU').idx);
  const virtual = els(h).filter(e => /^confirm:(yes|no)$/.test(e.key)).map(e => e.idx);
  assert.strictEqual(virtual.length, 2);
  virtual.forEach(i => assert.ok(i >= 1000000000, 'idx ' + i));   // far beyond the stamps of any page
});
