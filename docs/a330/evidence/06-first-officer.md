# A330 First Officer: evidence (plan 06)

## The written sweep (Task 1 Step 1, read from the code at 80071e81c, 2026-11-30)

Read from the code only; nothing was run. Read: the flows, checklists, evaluator, executor and keys in `MSFSBlindAssist/FirstOfficer/IniAirbus/`; `FoWriteRoute` in `Aircraft/IniA330Definition.FirstOfficer.cs`; the panel write path (`HandleUIVariableSet`, `HandlePanelSet`, `A330Write`); the shared `FlowManager` and `ChecklistManager`; the control map and plan 04's evidence.

Counts: 14 flows, 150 steps, 94 of them writes. 24 checklist groups, 171 items, 91 of them with a write. The phase monitor makes 3 kinds of automatic write.

### How to read a line

Each line gives, in this order: the step or item id; the control key; the route; the value sent and the map's name for it, with its proof; what the evaluator reads to call it done; the risk.

Routes:

- toggle: a push-button the aircraft toggles. One input-event set of its press value, sent only when its read is known and differs. Refused while the read is unknown (a5219c55f, 3b4c45d95).
- input event: a set of the position's input value. Sent only when the read differs (ce6dbaa57). Written blind while unread.
- calculator, guarded: the engine masters. A calculator write of the value, sent only when the read is known and differs.
- push: a momentary key, its `_Push` then `_Release` over the calculator. Nothing to read.
- calculator: APU START's calculator line.
- none: the step only reads, or is a Captain reminder.
- Every calculator route is refused while the MobiFlight path is down.

When a flow step is done:

- Before writing, the step reads its skip condition and says "Already set" when it holds. That read is named in each line.
- After the write, the step is done once sent. Only ES_MODE, ES_ENG1, ES_ENG2 and ES_MODE_NORM read back, for 2.6 s.
- A sent step ticks its checklist line. The line can un-tick on the next pass while its read disagrees. When the flow ends, every line it did not skip is ticked and latched.

When a checklist tick is done: by the item's own read. A tick whose write still reads wrong 10 s after the write drained un-ticks and says "Unable to complete" (FO-9, FO-10).

Settle times from plan 04: every swept control in these lines settled within 1 s, except the batteries from cold, 2.1 to 2.3 s. The masters, the start selector and the ADIRS were never swept.

Proof words: "proven" with a date is the map's `proven` flag. "Unproven" means the map's flag is false. "Measured" with a date is a measurement outside the map's proof. "Its own read" means the evaluator reads the control's own variable, not the proof.

Risk words:

- not read: done when sent. A write that did nothing reads as done: the label is said, the line ticked, and latched when the flow ends (defect 3).
- name: the position's name is unproven. A write that landed reads as done even if the name is wrong.
- echo: the read is the control's own input event. A write the aircraft ignored still reads as done, in the checklist too.
- unseen: the read is a variable never seen to follow this control.
- lag: the read can settle after the step looks, so a write that worked can read as failed.
- group: a group step fails as a whole when one key is refused, after the others were pressed (defect 8).
- none: nothing beyond the route's own.

### Flow: Electrical Power Up (ELECTRICAL_POWER_UP)

- EPU_ENGINES_STOPPED: FO_ENGINES_OFF, none (guard, 5 s, stops the flow); sends nothing; done when both N2 read below 10 % and neither ENGINE_n_AVAIL reads 1; risk: no on-ground read (defect 10).
- EPU_CHK_MASTER1: A330_ENG1_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when sent, already set when INI_MIXTURE_RATIO1_HANDLE reads 0 (its own read); risk: not read; runs in flight (defect 10).
- EPU_CHK_MASTER2: A330_ENG2_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when sent, already set when INI_MIXTURE_RATIO2_HANDLE reads 0 (its own read); risk: not read; runs in flight (defect 10).
- EPU_CHK_MODE: A330_ENG_MODE, input event; sends 1 = "Norm" (unproven; measured 2026-11-19); done when sent, already set when INI_IGNITION_KNOB reads 1 (its own read); risk: not read.
- EPU_CHK_GEAR: A330_GEAR, none (read-only, 5 s); sends nothing; done when INI_GEAR_HANDLE_STATUS reads 1; risk: none.
- EPU_CHK_PARK: A330_PARKBRK, none (read-only, 5 s); sends nothing; done when INI_PARKING_BRAKE_STATUS reads 1 (proven 2026-11-29: the PARK BRK memo); risk: none.
- EPU_CHK_WIPERS: A330_CPT_WIPER and A330_FO_WIPER, input event (group); sends 0 = "Off" to each (the captain's proven 2026-11-29, the first officer's unproven); done when sent, already set when CPT_WIPER_SWITCH and FO_WIPER_SWITCH both read 0; risk: not read; unseen, the first officer's (defect 4).
- EPU_CHK_WXR: A330_WX_SYS, input event; sends 1 = "Off" (proven 2026-11-29); done when sent, already set when INI_WX_SYS_SWITCH reads 1 (its own read; the proof is the ND); risk: not read.
- EPU_BATS: A330_BAT1, A330_BAT2 and A330_APU_BAT, toggle (group); sends 1 = "Auto" to each (unproven); done when sent, already set when all three INI_OVHD_ELEC_BAT_n_PB_IS_AUTO read 1; risk: not read; name; lag, 2.1 to 2.3 s from cold, so the line can un-tick once; group.
- EPU_EXTPWR: A330_EXT_A, toggle; sends 1 = "On" (unproven); done when sent, already set when INI_GEN_EXT_A_ONLINE or INI_GEN_EXT_B_ONLINE reads 1, left alone when the AVAIL lamp INI_GPU_AVAIL reads 0; risk: not read; name; lag, the lamp is read about 2 s after the batteries' write (not settled, below).
- EPU_NAVLOGO: A330_NAV_LOGO, input event; sends 1 = "1" (unproven); done when sent, already set when INI_LOGO_LIGHT_SWITCH reads below 1.5 ("2" or "1"); risk: not read; name.
- EPU_ANN: A330_ANN_LT, input event; sends 1 = "Bright" (unproven); done when sent, already set when INI_ANNLT_SWITCH reads 1; risk: not read; name.
- EPU_DOME: A330_DOME, input event; sends 0 = "On" (proven 2026-11-29); done when sent, already set when INI_DOME_LIGHT_SWITCH reads 0 (its own read); risk: not read; the brightness is never set (defect 2).
- EPU_STBYCOMPASS: A330_STBY_COMPASS_LT, input event; sends 1 = "On" (unproven); done when sent, already set when INI_STANDBY_COMPASS_SWITCH reads 1; risk: not read; name.

### Flow: Preflight (PREFLIGHT)

- PF_IRS_CAPT: no key, none (Captain reminder); sends nothing; skipped when all three INI_IRSn_STATE read 1; risk: none.
- PF_IRS_CHECK: FO_IRS_NAV, none (read-only, 20 s); sends nothing; done when INI_IRS1_STATE, INI_IRS2_STATE and INI_IRS3_STATE read 1 = "Nav" (unproven; measured 2026-11-20); risk: name.
- PF_OXY: A330_CREW_OXY, toggle; sends 1 = "On" (unproven); done when sent, already set when INI_CREW_SUPPLY reads 1; risk: not read; name.
- PF_FIRE_APU: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- PF_FIRE_ENG: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- PF_ECAMDOOR: A330_ECAM_DOOR, push; sends a press (the map's key selects page 11); done when sent, left alone when INI_ECAM_ACTIVE_PAGE reads 11; risk: not read (defect 5).
- PF_PACKS: A330_PACK1 and A330_PACK2, toggle (group); sends 1 = "On" to each (unproven); done when sent, already set when INI_PACK1_BUTTON and INI_PACK2_BUTTON read 1; risk: not read; name; group.
- PF_XBLEED: A330_XBLEED, input event; sends 1 = "Auto" (unproven; "Close" at 0 proven 2026-11-29); done when sent, already set when INI_XBLEED_MODE reads 1; risk: not read; name.
- PF_PACKFLOW: A330_PACK_FLOW, input event; sends 1 = "Norm" (unproven); done when sent, already set when INI_PACK_FLOW reads 1; risk: not read; name.
- PF_HOTAIR: A330_HOT_AIR1 and A330_HOT_AIR2, toggle (group); sends 1 = "On" to each (unproven); done when sent, already set when INI_HOT_AIR_SUPPLY1_ON and INI_HOT_AIR_SUPPLY2_ON read 1; risk: not read; name; group.
- PF_PRESSMODE: A330_PRESS_MODE, toggle; sends 0 = "Auto" (unproven; measured 2026-11-28: one press moved INI_CABIN_MAN_PRESS from 0 to 1); done when sent, already set when INI_CABIN_MAN_PRESS reads 0; risk: not read; name.
- PF_STROBE: A330_STROBE, input event; sends 1 = "Auto" (unproven; Auto and Off read alike on the ground); done when sent, already set when INI_STROBE_LIGHT_SWITCH reads 1; risk: not read; name.
- PF_WING_LT: A330_WING_LT, input event; sends 0 = "Off" (unproven); done when sent, already set when INI_WING_LIGHT_SWITCH reads 0; risk: not read; name.
- PF_NOSMOKE: A330_NO_SMOKING, input event; sends 1 = "Auto" (unproven; "On" at 0 proven 2026-11-29); done when sent, already set when INI_NO_SMOKING_SWITCH reads 1; risk: not read; name.
- PF_EMEREXIT: A330_EMER_EXIT_LT, input event; sends 1 = "Arm" (unproven); done when sent, already set when INI_EMER_EXIT_SWITCH reads 1; risk: not read; name.
- PF_ALTRPTG: A330_XPDR_ALT_RPTG, input event; sends 1 = "On" (unproven); done when sent, already set when B:AIRLINER_TCAS_ALT reads 1 (read is its own input event); risk: not read; echo; name (defect 4).
- PF_TCASTRAFFIC: A330_TCAS_TRAFFIC, input event; sends 1 = "All" (unproven); done when sent, already set when INI_TCAS_MODE reads 1; risk: not read; name.
- PF_FDS: A330_CPT_FD and A330_FO_FD, toggle (group); sends 1 = "On" to each (unproven); done when sent, already set when INI_FD1_ON and INI_FD2_ON read 1; risk: not read; name; group.
- PF_BARO: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- PF_FCUALT: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- PF_SQUAWK: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- PF_EFB: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- PF_MCDU: no key, none (Captain reminder); sends nothing; done when said; risk: none.

### Flow: Before Start (BEFORE_START)

- BS_ECAMAPU: A330_ECAM_APU, push; sends a press (selects page 9); done when sent, left alone when INI_ECAM_ACTIVE_PAGE reads 9; risk: not read (defect 5).
- BS_APU_MASTER: A330_APU_MASTER, toggle; sends 1 = "On" (unproven); done when sent, no line, skipped when INI_APU_MASTER_SWITCH or INI_APU_AVAILABLE reads 1; risk: none, BS_APU_AVAIL reads the result.
- BS_APU_DWELL: no key, none (3 s wait); sends nothing; skipped when INI_APU_AVAILABLE reads 1; risk: none.
- BS_APU_START: A330_APU_START, calculator (`1 (>L:INI_APU_START_BUTTON_CMD)`); sends the press (measured, no position); done when sent, no line, skipped when INI_APU_AVAILABLE reads 1; risk: none, BS_APU_AVAIL reads the result.
- BS_APU_AVAIL: A330_APU_START_LAMP2, none (read-only, 180 s, stops the flow); sends nothing; done when INI_APU_AVAILABLE reads 1; ticks BS_APU; risk: none.
- BS_APUBLEED: A330_APU_BLEED, toggle; sends 1 = "On" (unproven); done when sent, already set when INI_APU_BLEED_BUTTON reads 1; risk: not read; name.
- BS_FUELPUMPS: the six wing pumps, toggle, and A330_FUEL_CTR_L and A330_FUEL_CTR_R, input event (group); sends 1 = "On" to the wing pumps (A330_FUEL1L1 proven 2026-11-29, the other five unproven) and 0 = "On" to the centre pumps (unproven); done when sent, already set when the six wing reads are 1 and B:AIRLINER_FUEL_CTR_L and B:AIRLINER_FUEL_CTR_R read 0; risk: not read; name; echo, the centre pumps (defect 1); group.
- BS_EXTPWR_OFF: A330_EXT_A and A330_EXT_B, toggle (group); sends 0 = "Off" to each, pressing only one that reads on (unproven); done when sent, already set when INI_GEN_EXT_A_ONLINE and INI_GEN_EXT_B_ONLINE read 0; risk: not read; name; group.
- BS_SEATBELTS: A330_SEAT_BELTS, input event; sends 1 = "On" (proven 2026-11-29); done when sent, already set when INI_SEATBELTS_SWITCH reads 1 (its own read; the proof is the SEAT BELTS memo); risk: not read.
- BS_BEACON: A330_BEACON, input event; sends 1 = "On" (unproven); done when sent, already set when INI_BEACON_LIGHT_SWITCH reads 1; also ticks BSC_BEACON; risk: not read; name.
- BS_FCU: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- BS_DOORS: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- BS_THRLEVERS: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- BS_CLEARANCE: no key, none (Captain reminder); sends nothing; done when said; risk: none.

### Flow: Engine Start (ENGINE_START)

- ES_ON_GROUND: SIM_ON_GROUND, none (guard, 5 s, stops the flow); sends nothing; done when SIM ON GROUND reads 1; risk: none.
- ES_ECAMENG: A330_ECAM_ENG, push; sends a press (selects page 1); done when sent, left alone when INI_ECAM_ACTIVE_PAGE reads 1; risk: not read (defect 5).
- ES_MODE: A330_ENG_MODE, input event; sends 2 = "Ign Start" (unproven; measured 2026-11-19); done when INI_IGNITION_KNOB reads 2 within 2.6 s (its own read), stops the flow otherwise; risk: lag (defect 7).
- ES_ENG2: A330_ENG2_MASTER, calculator, guarded; sends 1 = "On" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO2_HANDLE reads 1 within 2.6 s (its own read), stops the flow otherwise; skipped when the master reads on or engine 2 runs; needs ES_MODE; risk: lag (defect 7).
- ES_ENG2_WAIT: FO_ENG2_STARTED, none (read-only, 180 s, stops the flow); sends nothing; done when ENGINE_2_AVAIL has read 1 for 3 s with N2 moving less than 0.3 % a second; ticks ES_ENG2_RUN; risk: none.
- ES_ENG1: A330_ENG1_MASTER, calculator, guarded; sends 1 = "On" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO1_HANDLE reads 1 within 2.6 s (its own read), stops the flow otherwise; skipped when the master reads on or engine 1 runs; needs ES_MODE; risk: lag (defect 7).
- ES_ENG1_WAIT: FO_ENG1_STARTED, none (read-only, 180 s, stops the flow); sends nothing; done when ENGINE_1_AVAIL has read 1 for 3 s with N2 moving less than 0.3 % a second; ticks ES_ENG1_RUN; risk: none.
- ES_MODE_NORM: A330_ENG_MODE, input event; sends 1 = "Norm" (unproven; measured 2026-11-19); done when INI_IGNITION_KNOB reads 1 within 2.6 s (its own read), skipped otherwise, no line; risk: lag (defect 7).

### Flow: After Start (AFTER_START)

- AS_MODE_NORM: A330_ENG_MODE, input event; sends 1 = "Norm" (unproven; measured 2026-11-19); done when sent, already set when INI_IGNITION_KNOB reads 1; risk: not read.
- AS_APUBLEED_OFF: A330_APU_BLEED, toggle; sends 0 = "Off" (unproven); done when sent, already set when INI_APU_BLEED_BUTTON reads 0; risk: not read; name.
- AS_APUMASTER_OFF: A330_APU_MASTER, toggle; sends 0 = "Off" (unproven); done when sent, already set when INI_APU_MASTER_SWITCH reads 0; risk: not read; name.
- AS_SPOILERS_CAPT: no key, none (Captain reminder); sends nothing; skipped when INI_SPOILERS_ARMED reads 1; risk: none.
- AS_SPOILERS_CHECK: A330_SPLR_ARM, none (read-only, 15 s); sends nothing; done when INI_SPOILERS_ARMED reads 1 (the definition's own control; measured 2026-11-28); risk: none.
- AS_FLAPS_CAPT: no key, none (Captain reminder); sends nothing; skipped when FLAPS HANDLE INDEX reads 1 to 3; risk: none.
- AS_FLAPS_CHECK: A330_FLAPS, none (read-only, 20 s); sends nothing; done when FLAPS HANDLE INDEX reads 1 to 3 (measured 2026-11-28); risk: none.
- AS_NOSE_TAXI: A330_NOSE_LT, input event; sends 1 = "Taxi" (unproven; T.O. and Taxi read alike, "Off" at 2 proven 2026-11-29); done when sent, already set when INI_TAXI_LIGHT_SWITCH reads 1; risk: not read; name.
- AS_ANTIICE: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- AS_PITCHTRIM: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- AS_ANN: A330_ANN_LT, input event; sends 2 = "Dim" (unproven); done when sent, already set when INI_ANNLT_SWITCH reads 2; risk: not read; name.
- AS_DOME: A330_DOME, input event; sends 2 = "Position 2" (unproven; the aircraft's own "Off" is 1, proven 2026-11-29); done when sent, already set when INI_DOME_LIGHT_SWITCH reads 2; risk: not read; a dome at its own Off reads as not done (defect 2).
- AS_ECAMSTS: A330_ECAM_STS, push; sends a press (the executor's page 14; the map's key names no page); done when sent, left alone when INI_ECAM_ACTIVE_PAGE reads 14; risk: not read (defects 5 and 6).

### Flow: Taxi (TAXI)

- TX_AUTOBRAKE: A330_AUTOBRAKE, input event AIRLINER_AUTOBRK_HI pressed by value (a set of 1, then 0 after 150 ms); sends 3 = "MAX" (the definition's own control, not swept); done when sent, already set when INI_AUTOBRAKE_LEVEL reads 3, left alone while it is unread; also ticks TXC_MEMO_AUTOBRK; risk: not read; the route does not call it a toggle (defect 15).
- TX_WXR: A330_WX_SYS, input event; sends 0 = "1" (unproven; the ND showed WX at 0 on 2026-11-29); done when sent, already set when INI_WX_SYS_SWITCH reads 0; risk: not read; name, which system only.
- TX_PWS: A330_WX_PWS, input event; sends 0 = "Auto" (proven 2026-11-22); done when sent, already set when INI_WX_PWS_SWITCH reads 0 (its own read; the proof is the PRED W/S OFF memo); risk: not read.
- TX_WXR_PWS_CHECK: FO_WXR_ON_AUTO, none (read-only, 5 s); sends nothing; done when INI_WX_SYS_SWITCH reads other than 1 and INI_WX_PWS_SWITCH reads 0; ticks TXC_WXR; risk: none.
- TX_XPDRAUTO: A330_XPDR_MODE, input event; sends 1 = "Auto" (proven 2026-11-29); done when sent, already set when INI_TCAS_STBY_STATE reads 1 (its own read; the proof is TRANSPONDER STATE:1); risk: not read.
- TX_MEMO_CHECK: FO_TAXI_MEMO_OK, none (read-only, 5 s); sends nothing; done when INI_SPOILERS_ARMED reads 1, FLAPS HANDLE INDEX 1 to 3, INI_SEATBELTS_SWITCH 1 and INI_NO_SMOKING_SWITCH 0 or 1; ticks TXC_MEMO_SPLRS, TXC_MEMO_FLAPS, TXC_FLAPS and TXC_MEMO_SIGNS; risk: none.
- TX_CONFIG: A330_TO_CONFIG, push, held 3 s; sends a press; done when sent; also ticks TXC_MEMO_TOCFG, "T.O config: NORMAL"; risk: the test's result is never read (the same on every Airbus profile).

### Flow: Line-up (LINEUP)

- LU_CABIN: A330_CALL_ALL, push; sends a press; done when sent; also ticks LUC_CABIN, "Cabin: READY"; risk: nothing to read (the same on every Airbus profile).
- LU_TCAS: A330_TCAS_MODE, input event; sends 2 = "TA/RA" (proven 2026-11-29); done when sent, already set when INI_TCAS_MODE_PEDESTAL reads 2 (its own read; the proof is INI_TCAS_TARA); also ticks LUC_TCAS; risk: not read.
- LU_STROBE: A330_STROBE, input event; sends 0 = "On" (proven 2026-11-29); done when sent, already set when INI_STROBE_LIGHT_SWITCH reads 0 (its own read; the proof is LIGHT STROBE); risk: not read.
- LU_TURNOFF: A330_RWY_TURNOFF, input event; sends 1 = "On" (unproven); done when sent, already set when INI_TURNOFF_LIGHT_SWITCH reads 1; risk: not read; name.
- LU_NOSE_TO: A330_NOSE_LT, input event; sends 0 = "T.O." (unproven); done when sent, already set when INI_TAXI_LIGHT_SWITCH reads 0; risk: not read; name.
- LU_LANDING_LT: A330_LANDING_LT, input event; sends 1 = "On" (proven 2026-11-29); done when sent, already set when INI_LANDING_LIGHT_SWITCH reads 1 (its own read; the proof is LIGHT LANDING); risk: not read.
- LU_CLEARANCE: no key, none (Captain reminder); sends nothing; done when said; risk: none.

### Flow: After Takeoff (AFTER_TAKEOFF)

- AT_SPOILERS_CAPT: no key, none (Captain reminder); sends nothing; skipped when INI_SPOILERS_ARMED reads 0; risk: its line is ticked with nothing read (defect 11).
- AT_PACKS: A330_PACK1 and A330_PACK2, toggle (group); sends 1 = "On" to each (unproven); done when sent, already set when INI_PACK1_BUTTON and INI_PACK2_BUTTON read 1; risk: not read; name; group.
- AT_TURNOFF_OFF: A330_RWY_TURNOFF, input event; sends 0 = "Off" (unproven); done when sent, already set when INI_TURNOFF_LIGHT_SWITCH reads 0; risk: not read; name.
- AT_GEAR_UP_CHECK: FO_GEAR_UP, none (read-only, 20 s); sends nothing; done when INI_GEAR_HANDLE_STATUS reads 0 and the three legs read under 5 %; no line; risk: none.

### Flow: Descent (DESCENT)

- DC_AUTOBRAKE: no key, none (Captain reminder, FO-14); sends nothing; done when said; risk: none.
- DC_SEATBELTS: A330_SEAT_BELTS, input event; sends 1 = "On" (proven 2026-11-29); done when sent, already set when INI_SEATBELTS_SWITCH reads 1 (its own read); risk: not read.
- DC_MCDU: no key, none (Captain reminder); sends nothing; done when said; risk: none.

### Flow: Approach (APPROACH)

- AP_LS: A330_CPT_LS and A330_FO_LS, toggle (group); sends 1 = "On" to each (unproven); done when sent, already set when INI_LS_CAPTAIN and INI_LS_FO read 1; risk: not read; name; group.
- AP_SEATBELTS: A330_SEAT_BELTS, input event; sends 1 = "On" (proven 2026-11-29); done when sent, already set when INI_SEATBELTS_SWITCH reads 1 (its own read); also ticks APC_SEATBELTS; risk: not read.
- AP_CABIN: A330_CALL_ALL, push; sends a press; done when sent; risk: nothing to read.
- AP_BARO: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- AP_MINIMUMS: no key, none (Captain reminder); sends nothing; done when said; risk: none.
- AP_ENGMODE: no key, none (Captain reminder); sends nothing; done when said; risk: none.

### Flow: Landing (LANDING)

- LD_SPOILERS_CAPT: no key, none (Captain reminder); sends nothing; skipped when INI_SPOILERS_ARMED reads 1; risk: never reads the speed brake (defect 12).
- LD_SPOILERS_CHECK: A330_SPLR_ARM, none (read-only, 15 s); sends nothing; done when INI_SPOILERS_ARMED reads 1; ticks LD_SPOILERS_ARM and LDC_MEMO_SPLRS; risk: none.
- LD_MEMO_CHECK: FO_LDG_MEMO_OK, none (read-only, 5 s); sends nothing; done when INI_SEATBELTS_SWITCH reads 1 and FLAPS HANDLE INDEX reads 4; ticks LDC_MEMO_SIGNS and LDC_MEMO_FLAPS; risk: a CONF 3 landing never reads done (by design: the evaluator's comment).
- LD_GEAR_DOWN_CHECK: FO_GEAR_DOWN, none (read-only, 20 s); sends nothing; done when INI_GEAR_HANDLE_STATUS reads 1 and the three legs read over 95 %; ticks LDC_MEMO_GEAR; risk: none.

### Flow: After Landing (AFTER_LANDING)

- AL_SPOILERS_CAPT: no key, none (Captain reminder); sends nothing; skipped when INI_SPOILERS_ARMED reads 0; risk: its line is ticked with nothing read (defect 11).
- AL_FLAPS_CAPT: no key, none (Captain reminder); sends nothing; skipped when FLAPS HANDLE INDEX reads 0; risk: its line is ticked with nothing read (defect 11).
- AL_WXR_OFF: A330_WX_SYS, input event; sends 1 = "Off" (proven 2026-11-29); done when sent, already set when INI_WX_SYS_SWITCH reads 1 (its own read); risk: not read.
- AL_PWS_OFF: A330_WX_PWS, input event; sends 1 = "Off" (proven 2026-11-22); done when sent, already set when INI_WX_PWS_SWITCH reads 1 (its own read); risk: not read.
- AL_WXR_PWS_CHECK: FO_WXR_PWS_OFF, none (read-only, 5 s); sends nothing; done when INI_WX_SYS_SWITCH and INI_WX_PWS_SWITCH both read 1; ticks ALC_WXR; risk: none.
- AL_STROBE_AUTO: A330_STROBE, input event; sends 1 = "Auto" (unproven); done when sent, already set when INI_STROBE_LIGHT_SWITCH reads 1; risk: not read; name.
- AL_LANDING_OFF: A330_LANDING_LT, input event; sends 0 = "Off" (proven 2026-11-29); done when sent, already set when INI_LANDING_LIGHT_SWITCH reads 0 (its own read); risk: not read.
- AL_NOSE_TAXI: A330_NOSE_LT, input event; sends 1 = "Taxi" (unproven); done when sent, already set when INI_TAXI_LIGHT_SWITCH reads 1; risk: not read; name.
- AL_APU_MASTER: A330_APU_MASTER, toggle; sends 1 = "On" (unproven); done when sent, no line, skipped when INI_APU_MASTER_SWITCH or INI_APU_AVAILABLE reads 1; risk: none, AL_APU_AVAIL reads the result.
- AL_APU_DWELL: no key, none (3 s wait); sends nothing; skipped when INI_APU_AVAILABLE reads 1; risk: none.
- AL_APU_START: A330_APU_START, calculator; sends the press; done when sent, no line, skipped when INI_APU_AVAILABLE reads 1; risk: none, AL_APU_AVAIL reads the result.
- AL_APU_AVAIL: A330_APU_START_LAMP2, none (read-only, 180 s, skipped on a timeout); sends nothing; done when INI_APU_AVAILABLE reads 1; ticks AL_APU; risk: none.
- AL_ANTIICE_OFF: A330_ENG1_ANTI_ICE, A330_ENG2_ANTI_ICE and A330_WING_ANTI_ICE, toggle (group); sends 0 = "Off" to each (unproven); done when sent, already set when INI_ENG1_ANTI_ICE, INI_ENG2_ANTI_ICE and INI_WING_ANTI_ICE read 0; risk: not read; name; group.

### Flow: Shutdown (SHUTDOWN)

- SD_ON_GROUND: SIM_ON_GROUND, none (guard, 5 s, stops the flow); sends nothing; done when SIM ON GROUND reads 1; risk: none.
- SD_PARKBRAKE_CAPT: no key, none (Captain reminder); sends nothing; skipped when INI_PARKING_BRAKE_STATUS reads 1; risk: none.
- SD_PARKBRAKE: A330_PARKBRK, none (read-only, 20 s); sends nothing; done when INI_PARKING_BRAKE_STATUS reads 1 (proven 2026-11-29); risk: none.
- SD_APUBLEED_ON: A330_APU_BLEED, toggle; sends 1 = "On" (unproven); done when sent, already set when INI_APU_BLEED_BUTTON reads 1; risk: not read; name.
- SD_POWER_SOURCE: FO_APU_OR_EXT_POWER, none (read-only, 120 s, stops the flow); sends nothing; done when INI_APU_AVAILABLE, INI_GEN_EXT_A_ONLINE or INI_GEN_EXT_B_ONLINE reads 1; skipped when the engines read stopped; risk: name, the external power reads.
- SD_ENG1_OFF: A330_ENG1_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when sent, already set when INI_MIXTURE_RATIO1_HANDLE reads 0; needs SD_PARKBRAKE; risk: not read, but SD_ENGINES_OFF stops the flow if the engines do not stop.
- SD_ENG2_OFF: A330_ENG2_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when sent, already set when INI_MIXTURE_RATIO2_HANDLE reads 0; needs SD_PARKBRAKE; risk: not read, but SD_ENGINES_OFF stops the flow if the engines do not stop.
- SD_ENGINES_OFF: FO_ENGINES_OFF, none (read-only, 120 s, stops the flow); sends nothing; done when both N2 read below 10 % and neither ENGINE_n_AVAIL reads 1; risk: none.
- SD_XPDR_STBY: A330_XPDR_MODE, input event; sends 0 = "Standby" (proven 2026-11-29); done when sent, already set when INI_TCAS_STBY_STATE reads 0 (its own read); risk: not read.
- SD_TCAS_STBY: A330_TCAS_MODE, input event; sends 0 = "Standby" (proven 2026-11-29); done when sent, already set when INI_TCAS_MODE_PEDESTAL reads 0 (its own read); risk: not read.
- SD_LS_OFF: A330_CPT_LS and A330_FO_LS, toggle (group); sends 0 = "Off" to each (unproven); done when sent, already set when INI_LS_CAPTAIN and INI_LS_FO read 0; risk: not read; name; group.
- SD_SEATBELTS_OFF: A330_SEAT_BELTS, input event; sends 0 = "Off" (proven 2026-11-29); done when sent, already set when INI_SEATBELTS_SWITCH reads 0 (its own read); risk: not read.
- SD_BEACON_OFF: A330_BEACON, input event; sends 0 = "Off" (unproven); done when sent, already set when INI_BEACON_LIGHT_SWITCH reads 0; risk: not read; name.
- SD_WING_LT_OFF: A330_WING_LT, input event; sends 0 = "Off" (unproven); done when sent, already set when INI_WING_LIGHT_SWITCH reads 0; risk: not read; name.
- SD_FUELPUMPS_OFF: the six wing pumps, toggle, and A330_FUEL_CTR_L and A330_FUEL_CTR_R, input event (group); sends 0 = "Off" to the wing pumps (A330_FUEL1L1 proven 2026-11-29, the other five unproven) and 1 = "Off" to the centre pumps (unproven); done when sent, already set when the six wing reads are 0 and both centre reads are 1; risk: not read; name; echo, the centre pumps (defect 1); group.
- SD_NOSE_OFF: A330_NOSE_LT, input event; sends 2 = "Off" (proven 2026-11-29); done when sent, already set when INI_TAXI_LIGHT_SWITCH reads 2 (its own read; the proof is LIGHT TAXI); risk: not read.
- SD_TURNOFF_OFF: A330_RWY_TURNOFF, input event; sends 0 = "Off" (unproven); done when sent, already set when INI_TURNOFF_LIGHT_SWITCH reads 0; risk: not read; name.
- SD_ANN: A330_ANN_LT, input event; sends 1 = "Bright" (unproven); done when sent, already set when INI_ANNLT_SWITCH reads 1; risk: not read; name.
- SD_DOME: A330_DOME, input event; sends 0 = "On" (proven 2026-11-29); done when sent, already set when INI_DOME_LIGHT_SWITCH reads 0; risk: not read; the brightness is never set (defect 2).
- SD_ECAMDOOR: A330_ECAM_DOOR, push; sends a press (selects page 11); done when sent, left alone when INI_ECAM_ACTIVE_PAGE reads 11; risk: not read (defect 5).

### Flow: Securing (SECURE)

- SC_ON_GROUND: SIM_ON_GROUND, none (guard, 5 s, stops the flow); sends nothing; done when SIM ON GROUND reads 1; risk: none.
- SC_ENGINES_STOPPED: FO_ENGINES_OFF, none (guard, 5 s, stops the flow); sends nothing; done when both N2 read below 10 % and neither ENGINE_n_AVAIL reads 1; risk: none.
- SC_ADIRS_CAPT: no key, none (Captain reminder); sends nothing; skipped when all three INI_IRSn_STATE read 0; risk: none.
- SC_ADIRS_CHECK: FO_IRS_OFF, none (read-only, 20 s); sends nothing; done when all three INI_IRSn_STATE read 0 = "Off" (unproven); ticks SC_ADIRS; risk: name.
- SC_OXY: A330_CREW_OXY, toggle; sends 0 = "Off" (unproven); done when sent, already set when INI_CREW_SUPPLY reads 0; also ticks SCC_OXY; risk: not read; name.
- SC_EMEREXIT: A330_EMER_EXIT_LT, input event; sends 2 = "Off" (unproven); done when sent, already set when INI_EMER_EXIT_SWITCH reads 2; also ticks SCC_EMEREXIT; risk: not read; name.
- SC_NOSMOKE: A330_NO_SMOKING, input event; sends 2 = "Off" (unproven); done when sent, already set when INI_NO_SMOKING_SWITCH reads 2; risk: not read; name.
- SC_APUBLEED: A330_APU_BLEED, toggle; sends 0 = "Off" (unproven); done when sent, already set when INI_APU_BLEED_BUTTON reads 0; risk: not read; name.
- SC_APUMASTER: A330_APU_MASTER, toggle; sends 0 = "Off" (unproven); done when sent, already set when INI_APU_MASTER_SWITCH reads 0; risk: not read; name.
- SC_APU_WAIT: A330_FO_APU_FLAP, none (read-only, 150 s, carries on after); sends nothing; done when INI_APU_FLAP_PERCENT reads below 0.05; no line; risk: an unread flap costs 150 s.
- SC_EXTPWR_OFF: A330_EXT_A and A330_EXT_B, toggle (group); sends 0 = "Off" to each, pressing only one that reads on (unproven); done when sent, already set when INI_GEN_EXT_A_ONLINE and INI_GEN_EXT_B_ONLINE read 0; risk: not read; name; group.
- SC_BATS: A330_BAT1, A330_BAT2 and A330_APU_BAT, toggle (group); sends 0 = "Off" to each (unproven); done when sent, already set when all three INI_OVHD_ELEC_BAT_n_PB_IS_AUTO read 0; also ticks SCC_BAT; risk: not read; name; group.
- SC_DOME: A330_DOME, input event; sends 2 = "Position 2" (unproven; the aircraft's own "Off" is 1, proven 2026-11-29); done when sent, already set when INI_DOME_LIGHT_SWITCH reads 2; risk: not read; a dome at its own Off reads as not done (defect 2).
- SC_STBYCOMPASS: A330_STBY_COMPASS_LT, input event; sends 0 = "Off" (unproven); done when sent, already set when INI_STANDBY_COMPASS_SWITCH reads 0; risk: not read; name.

### The phase monitor's writes

- 10,000 ft climbing: A330_LANDING_LT and A330_NOSE_LT, input event; sends 0 = "Off" (proven 2026-11-29) and 2 = "Off" (proven 2026-11-29); nothing read, says "Above ten thousand. Landing lights off."; risk: not read (the same on every profile).
- 10,000 ft descending: A330_LANDING_LT and A330_NOSE_LT, input event; sends 1 = "On" (proven 2026-11-29) and 0 = "T.O." (unproven); nothing read, says "Below ten thousand. Landing lights on."; risk: not read; name.
- Seat belt automation: A330_SEAT_BELTS, input event; sends 1 = "On" or 0 = "Off" (proven 2026-11-29); nothing read, says the change; risk: not read.

### Checklist: Electrical Power Up (ELEC_POWER_UP)

- EPU_CHK_MASTER1: A330_ENG1_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO1_HANDLE reads 0 (its own read); left alone unless on the ground with every engine stopped; risk: none.
- EPU_CHK_MASTER2: A330_ENG2_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO2_HANDLE reads 0 (its own read); left alone unless on the ground with every engine stopped; risk: none.
- EPU_CHK_MODE: A330_ENG_MODE, input event; sends 1 = "Norm" (unproven; measured 2026-11-19); done when INI_IGNITION_KNOB reads 1 (its own read); risk: none.
- EPU_CHK_GEAR: A330_GEAR, none (read-only); sends nothing; done when INI_GEAR_HANDLE_STATUS reads 1; risk: none.
- EPU_CHK_PARK: A330_PARKBRK, none (read-only); sends nothing; done when INI_PARKING_BRAKE_STATUS reads 1 (proven 2026-11-29); risk: none.
- EPU_CHK_WIPERS: A330_CPT_WIPER and A330_FO_WIPER, input event (both); sends 0 = "Off" (the captain's proven 2026-11-29, the first officer's unproven); done when CPT_WIPER_SWITCH and FO_WIPER_SWITCH read 0; risk: unseen, the first officer's (defect 4).
- EPU_CHK_WXR: A330_WX_SYS, input event; sends 1 = "Off" (proven 2026-11-29); done when INI_WX_SYS_SWITCH reads 1 (its own read); risk: none.
- EPU_BATS: A330_BAT1, A330_BAT2 and A330_APU_BAT, toggle (each); sends 1 = "Auto" (unproven); done when all three INI_OVHD_ELEC_BAT_n_PB_IS_AUTO read 1; risk: name.
- EPU_EXTPWR: A330_EXT_A, toggle; sends 1 = "On" (unproven); done when INI_GEN_EXT_A_ONLINE or INI_GEN_EXT_B_ONLINE reads 1; left alone when INI_GPU_AVAIL reads 0; risk: name.
- EPU_NAVLOGO: A330_NAV_LOGO, input event; sends 1 = "1" (unproven); done when INI_LOGO_LIGHT_SWITCH reads below 1.5; risk: name.
- EPU_ANN: A330_ANN_LT, input event; sends 1 = "Bright" (unproven); done when INI_ANNLT_SWITCH reads 1; risk: name.
- EPU_DOME: A330_DOME, input event; sends 0 = "On" (proven 2026-11-29); done when INI_DOME_LIGHT_SWITCH reads 0 (its own read); risk: the brightness is never set (defect 2).
- EPU_STBYCOMPASS: A330_STBY_COMPASS_LT, input event; sends 1 = "On" (unproven); done when INI_STANDBY_COMPASS_SWITCH reads 1; risk: name.

### Checklist: Preflight (PREFLIGHT)

- PF_IRS: FO_IRS_NAV, none (read-only; the Captain's selectors); sends nothing; done when all three INI_IRSn_STATE read 1 = "Nav" (unproven; measured 2026-11-20); risk: name.
- PF_OXY: A330_CREW_OXY, toggle; sends 1 = "On" (unproven); done when INI_CREW_SUPPLY reads 1; risk: name.
- PF_FIRE_APU: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- PF_FIRE_ENG: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- PF_ECAMDOOR: A330_ECAM_DOOR, push; sends a press; done when ticked, nothing read; risk: nothing read (defect 5).
- PF_PACKS: A330_PACK1 and A330_PACK2, toggle (each); sends 1 = "On" (unproven); done when INI_PACK1_BUTTON and INI_PACK2_BUTTON read 1; risk: name.
- PF_XBLEED: A330_XBLEED, input event; sends 1 = "Auto" (unproven); done when INI_XBLEED_MODE reads 1; risk: name.
- PF_PACKFLOW: A330_PACK_FLOW, input event; sends 1 = "Norm" (unproven); done when INI_PACK_FLOW reads 1; risk: name.
- PF_HOTAIR: A330_HOT_AIR1 and A330_HOT_AIR2, toggle (each); sends 1 = "On" (unproven); done when INI_HOT_AIR_SUPPLY1_ON and INI_HOT_AIR_SUPPLY2_ON read 1; risk: name.
- PF_PRESSMODE: A330_PRESS_MODE, toggle; sends 0 = "Auto" (unproven; measured 2026-11-28); done when INI_CABIN_MAN_PRESS reads 0; risk: name.
- PF_STROBE: A330_STROBE, input event; sends 1 = "Auto" (unproven); done when INI_STROBE_LIGHT_SWITCH reads 1; risk: name.
- PF_WING_LT: A330_WING_LT, input event; sends 0 = "Off" (unproven); done when INI_WING_LIGHT_SWITCH reads 0; risk: name.
- PF_NOSMOKE: A330_NO_SMOKING, input event; sends 1 = "Auto" (unproven); done when INI_NO_SMOKING_SWITCH reads 1; risk: name.
- PF_EMEREXIT: A330_EMER_EXIT_LT, input event; sends 1 = "Arm" (unproven); done when INI_EMER_EXIT_SWITCH reads 1; risk: name.
- PF_ALTRPTG: A330_XPDR_ALT_RPTG, input event; sends 1 = "On" (unproven); done when B:AIRLINER_TCAS_ALT reads 1 (read is its own input event); risk: echo; name (defect 4).
- PF_TCASTRAFFIC: A330_TCAS_TRAFFIC, input event; sends 1 = "All" (unproven); done when INI_TCAS_MODE reads 1; risk: name.
- PF_FDS: A330_CPT_FD and A330_FO_FD, toggle (each); sends 1 = "On" (unproven); done when INI_FD1_ON and INI_FD2_ON read 1; risk: name.
- PF_BARO: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- PF_FCUALT: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- PF_SQUAWK: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- PF_EFB: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- PF_MCDU: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.

### Checklist: Cockpit Preparation Checklist (COCKPIT_PREP_CL)

No flow latches this group.

- CPC_PINS: no key, none (reminder); sends nothing; nothing read, ticked by hand; risk: none.
- CPC_FUEL: no key, none (reminder, live total fuel from A330_FUEL_TOTAL_LB and INI_IS_METRIC); sends nothing; ticked by hand; risk: none.
- CPC_SEATBELTS: FO_SEAT_BELTS_ON, none (read-only); sends nothing; done when INI_SEATBELTS_SWITCH reads 1 (proven 2026-11-29); risk: none.
- CPC_ADIRS: FO_IRS_NAV, none (read-only); sends nothing; done when all three INI_IRSn_STATE read 1 (unproven; measured 2026-11-20); risk: name.
- CPC_BARO: no key, none (reminder, live altimeter from XMLVAR_Baro1_Mode and KOHLSMAN SETTING MB:1); sends nothing; ticked by hand; risk: none.

### Checklist: Before Start (BEFORE_START)

- BS_ECAMAPU: A330_ECAM_APU, push; sends a press; done when ticked, nothing read; risk: nothing read (defect 5).
- BS_APU: A330_APU_MASTER, toggle, then A330_APU_START, calculator; sends 1 = "On" (unproven) to the master when it reads off, then after 3 s the START line when not available; done when INI_APU_AVAILABLE reads 1, the tick held open up to 180 s (FO-11); risk: none.
- BS_APUBLEED: A330_APU_BLEED, toggle; sends 1 = "On" (unproven); done when INI_APU_BLEED_BUTTON reads 1; risk: name.
- BS_FUELPUMPS: the six wing pumps, toggle, and the two centre pumps, input event (each); sends 1 = "On" to the wing pumps (A330_FUEL1L1 proven 2026-11-29) and 0 = "On" to the centre pumps (unproven); done when the wing reads are 1 and B:AIRLINER_FUEL_CTR_L and B:AIRLINER_FUEL_CTR_R read 0; risk: name; echo (defect 1).
- BS_EXTPWR_OFF: A330_EXT_A and A330_EXT_B, toggle (each); sends 0 = "Off" (unproven); done when INI_GEN_EXT_A_ONLINE and INI_GEN_EXT_B_ONLINE read 0; left alone unless INI_APU_AVAILABLE reads 1; risk: name.
- BS_SEATBELTS: A330_SEAT_BELTS, input event; sends 1 = "On" (proven 2026-11-29); done when INI_SEATBELTS_SWITCH reads 1 (its own read); risk: none.
- BS_BEACON: A330_BEACON, input event; sends 1 = "On" (unproven); done when INI_BEACON_LIGHT_SWITCH reads 1; risk: name.
- BS_FCU: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- BS_DOORS: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- BS_THRLEVERS: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- BS_CLEARANCE: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.

### Checklist: Before Start Checklist (BEFORE_START_CL)

The Before Start flow latches this group.

- BSC_PARKBRK: no key, none (reminder, live parking brake from INI_PARKING_BRAKE_STATUS); sends nothing; ticked by hand or when the flow ends; risk: none.
- BSC_TOSPEEDS: no key, none (reminder, live V1, VR and V2); sends nothing; ticked by hand or when the flow ends; risk: none.
- BSC_WINDOWS: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- BSC_BEACON: A330_BEACON, none (read-only); sends nothing; done when INI_BEACON_LIGHT_SWITCH reads 1; risk: name.
- BSC_ACARS: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.

### Checklist: Engine Start (ENGINE_START)

- ES_ECAMENG: A330_ECAM_ENG, push; sends a press; done when ticked, nothing read; risk: nothing read (defect 5).
- ES_MODE: A330_ENG_MODE, input event; sends 2 = "Ign Start" (unproven; measured 2026-11-19); done when INI_IGNITION_KNOB reads 2 (its own read); left alone in the air; risk: none.
- ES_ENG2: A330_ENG2_MASTER, calculator, guarded; sends 1 = "On" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO2_HANDLE reads 1 (its own read); left alone unless on the ground, the selector at IGN START and engine 2 not running; risk: both masters can open together (defect 13).
- ES_ENG1: A330_ENG1_MASTER, calculator, guarded; sends 1 = "On" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO1_HANDLE reads 1 (its own read); left alone unless on the ground, the selector at IGN START and engine 1 not running; risk: both masters can open together (defect 13).
- ES_ENG2_RUN: FO_ENG2_RUNNING, none (read-only); sends nothing; done when ENGINE_2_AVAIL reads 1 (N2 at or over 45 % while it is unread); risk: none.
- ES_ENG1_RUN: FO_ENG1_RUNNING, none (read-only); sends nothing; done when ENGINE_1_AVAIL reads 1 (N2 at or over 45 % while it is unread); risk: none.

### Checklist: After Start (AFTER_START)

- AS_MODE_NORM: A330_ENG_MODE, input event; sends 1 = "Norm" (unproven; measured 2026-11-19); done when INI_IGNITION_KNOB reads 1; risk: none.
- AS_APUBLEED_OFF: A330_APU_BLEED, toggle; sends 0 = "Off" (unproven); done when INI_APU_BLEED_BUTTON reads 0; risk: name.
- AS_APUMASTER_OFF: A330_APU_MASTER, toggle; sends 0 = "Off" (unproven); done when INI_APU_MASTER_SWITCH reads 0; risk: name.
- AS_SPOILERS_ARM: A330_SPLR_ARM, none (read-only); sends nothing; done when INI_SPOILERS_ARMED reads 1 (measured 2026-11-28); risk: none.
- AS_FLAPS: A330_FLAPS, none (read-only); sends nothing; done when FLAPS HANDLE INDEX reads 1 to 3; risk: none.
- AS_NOSE_TAXI: A330_NOSE_LT, input event; sends 1 = "Taxi" (unproven); done when INI_TAXI_LIGHT_SWITCH reads 1; risk: name.
- AS_ANTIICE: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- AS_PITCHTRIM: no key, none (reminder); sends nothing; nothing read, ticked by hand or when the flow ends; risk: none.
- AS_ANN: A330_ANN_LT, input event; sends 2 = "Dim" (unproven); done when INI_ANNLT_SWITCH reads 2; risk: name.
- AS_DOME: A330_DOME, input event; sends 2 = "Position 2" (unproven); done when INI_DOME_LIGHT_SWITCH reads 2; risk: a dome at its own Off reads as not done (defect 2).
- AS_ECAMSTS: A330_ECAM_STS, push; sends a press; done when ticked, nothing read; risk: nothing read (defects 5 and 6).

### Checklist: After Start Checklist (AFTER_START_CL)

The After Start flow latches this group.

- ASC_ANTIICE: no key, none (reminder, live engine and wing anti-ice); sends nothing; ticked by hand or when the flow ends; risk: none.
- ASC_ECAMSTS: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- ASC_PITCH: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- ASC_RUDDER: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none. Its comment says no rudder trim can be read; A330_RUD_TRIM_POS now reads it (plan 04, measured 2026-11-29).

### Checklist: Taxi (TAXI)

- TX_AUTOBRAKE: A330_AUTOBRAKE, input event AIRLINER_AUTOBRK_HI pressed by value; sends 3 = "MAX" (the definition's own control, not swept); done when INI_AUTOBRAKE_LEVEL reads 3; left alone while it is unread; risk: the route does not call it a toggle (defect 15).
- TX_WXR: A330_WX_SYS, input event; sends 0 = "1" (unproven); done when INI_WX_SYS_SWITCH reads 0; risk: name, which system only.
- TX_PWS: A330_WX_PWS, input event; sends 0 = "Auto" (proven 2026-11-22); done when INI_WX_PWS_SWITCH reads 0 (its own read); risk: none.
- TX_XPDRAUTO: A330_XPDR_MODE, input event; sends 1 = "Auto" (proven 2026-11-29); done when INI_TCAS_STBY_STATE reads 1 (its own read); risk: none.
- TX_CONFIG: A330_TO_CONFIG, push, held 3 s; sends a press; done when ticked, nothing read; risk: nothing read.

### Checklist: Taxi Checklist (TAXI_CL)

The Taxi flow latches this group.

- TXC_FCTEST: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- TXC_FLAPS: no key, none (reminder, live flap lever); sends nothing; ticked by TX_MEMO_CHECK; risk: none.
- TXC_WXR: FO_WXR_ON_AUTO, none (read-only); sends nothing; done when INI_WX_SYS_SWITCH reads other than 1 and INI_WX_PWS_SWITCH reads 0; risk: none.
- TXC_ENGMODE: no key, none (reminder, no live value); sends nothing; ticked by hand or when the flow ends; risk: says nothing of the selector it could read (defect 14).
- TXC_MEMO_AUTOBRK: A330_AUTOBRAKE, none (read-only); sends nothing; done when INI_AUTOBRAKE_LEVEL reads 3; risk: none.
- TXC_MEMO_SIGNS: FO_SIGNS_ON, none (read-only); sends nothing; done when INI_SEATBELTS_SWITCH reads 1 and INI_NO_SMOKING_SWITCH reads 0 or 1; risk: name, the no smoking Auto.
- TXC_MEMO_SPLRS: A330_SPLR_ARM, none (read-only); sends nothing; done when INI_SPOILERS_ARMED reads 1; risk: none.
- TXC_MEMO_FLAPS: A330_FLAPS, none (read-only); sends nothing; done when FLAPS HANDLE INDEX reads 1 to 3; risk: none.
- TXC_MEMO_TOCFG: no key, none (reminder, "T.O config: NORMAL"); sends nothing; ticked by the TX_CONFIG press; risk: the result is never read (the same on every Airbus profile).

### Checklist: Line-up (LINEUP)

- LU_CABIN: A330_CALL_ALL, push; sends a press; done when ticked, nothing read; risk: nothing to read.
- LU_TCAS: A330_TCAS_MODE, input event; sends 2 = "TA/RA" (proven 2026-11-29); done when INI_TCAS_MODE_PEDESTAL reads 2 (its own read); risk: none.
- LU_STROBE: A330_STROBE, input event; sends 0 = "On" (proven 2026-11-29); done when INI_STROBE_LIGHT_SWITCH reads 0 (its own read); risk: none.
- LU_TURNOFF: A330_RWY_TURNOFF, input event; sends 1 = "On" (unproven); done when INI_TURNOFF_LIGHT_SWITCH reads 1; risk: name.
- LU_NOSE_TO: A330_NOSE_LT, input event; sends 0 = "T.O." (unproven); done when INI_TAXI_LIGHT_SWITCH reads 0; risk: name.
- LU_LANDING_LT: A330_LANDING_LT, input event; sends 1 = "On" (proven 2026-11-29); done when INI_LANDING_LIGHT_SWITCH reads 1 (its own read); risk: none.
- LU_CLEARANCE: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.

### Checklist: Line-up Checklist (LINEUP_CL)

The Line-up flow latches this group.

- LUC_RUNWAY: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- LUC_CABIN: no key, none (reminder, "Cabin: READY"); sends nothing; ticked by the LU_CABIN press; risk: nothing to read (the same on every Airbus profile).
- LUC_TCAS: A330_TCAS_MODE, none (read-only, live TCAS mode); sends nothing; done when INI_TCAS_MODE_PEDESTAL reads 2 (proven 2026-11-29; its own read); risk: none.
- LUC_PACKS: no key, none (reminder, live packs from INI_PACK1_BUTTON and INI_PACK2_BUTTON); sends nothing; ticked by hand or when the flow ends; risk: none.

### Checklist: After Takeoff (AFTER_TAKEOFF)

- AT_SPOILERS_CAPT: no key, none (reminder); sends nothing; ticked when the flow ends, nothing read; risk: INI_SPOILERS_ARMED could be read (defect 11).
- AT_PACKS: A330_PACK1 and A330_PACK2, toggle (each); sends 1 = "On" (unproven); done when INI_PACK1_BUTTON and INI_PACK2_BUTTON read 1; risk: name.
- AT_TURNOFF_OFF: A330_RWY_TURNOFF, input event; sends 0 = "Off" (unproven); done when INI_TURNOFF_LIGHT_SWITCH reads 0; risk: name.

### Checklist: Descent (DESCENT)

- DC_AUTOBRAKE: no key, none (reminder, FO-14); sends nothing; ticked by hand or when the flow ends; risk: none.
- DC_SEATBELTS: A330_SEAT_BELTS, input event; sends 1 = "On" (proven 2026-11-29); done when INI_SEATBELTS_SWITCH reads 1 (its own read); risk: none.
- DC_MCDU: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.

### Checklist: Approach (APPROACH)

- AP_LS: A330_CPT_LS and A330_FO_LS, toggle (each); sends 1 = "On" (unproven); done when INI_LS_CAPTAIN and INI_LS_FO read 1; risk: name.
- AP_SEATBELTS: A330_SEAT_BELTS, input event; sends 1 = "On" (proven 2026-11-29); done when INI_SEATBELTS_SWITCH reads 1 (its own read); risk: none.
- AP_CABIN: A330_CALL_ALL, push; sends a press; done when ticked, nothing read; risk: nothing to read.
- AP_BARO: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- AP_MINIMUMS: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- AP_ENGMODE: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.

### Checklist: Approach Checklist (APPROACH_CL)

The Approach flow latches this group.

- APC_BARO: no key, none (reminder, live altimeter); sends nothing; ticked by hand or when the flow ends; risk: none.
- APC_SEATBELTS: FO_SEAT_BELTS_ON, none (read-only); sends nothing; done when INI_SEATBELTS_SWITCH reads 1 (proven 2026-11-29); risk: none.
- APC_MINIMUM: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- APC_AUTOBRAKE: no key, none (reminder, live level from INI_AUTOBRAKE_LEVEL); sends nothing; ticked by hand or when the flow ends; risk: none.
- APC_ENGMODE: no key, none (reminder, no live value); sends nothing; ticked by hand or when the flow ends; risk: says nothing of the selector it could read (defect 14).

### Checklist: Landing (LANDING)

- LD_SPOILERS_ARM: A330_SPLR_ARM, none (read-only); sends nothing; done when INI_SPOILERS_ARMED reads 1 (measured 2026-11-28); risk: none.

### Checklist: Landing Checklist (LANDING_CL)

The Landing flow latches this group.

- LDC_MEMO_GEAR: FO_GEAR_DOWN, none (read-only); sends nothing; done when INI_GEAR_HANDLE_STATUS reads 1 and the three legs read over 95 %; risk: none.
- LDC_MEMO_SIGNS: FO_SEAT_BELTS_ON, none (read-only); sends nothing; done when INI_SEATBELTS_SWITCH reads 1 (proven 2026-11-29); risk: none.
- LDC_MEMO_CABIN: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- LDC_MEMO_SPLRS: A330_SPLR_ARM, none (read-only); sends nothing; done when INI_SPOILERS_ARMED reads 1; risk: none.
- LDC_MEMO_FLAPS: FO_LDG_FLAPS_SET, none (read-only, live flap lever); sends nothing; done when FLAPS HANDLE INDEX reads 4; risk: a CONF 3 landing is left for the pilot's tick (by design).

### Checklist: After Landing (AFTER_LANDING)

- AL_SPOILERS_CAPT: no key, none (reminder); sends nothing; ticked when the flow ends, nothing read; risk: INI_SPOILERS_ARMED could be read (defect 11).
- AL_FLAPS_CAPT: no key, none (reminder); sends nothing; ticked when the flow ends, nothing read; risk: FLAPS HANDLE INDEX could be read (defect 11).
- AL_WXR_OFF: A330_WX_SYS, input event; sends 1 = "Off" (proven 2026-11-29); done when INI_WX_SYS_SWITCH reads 1 (its own read); risk: none.
- AL_PWS_OFF: A330_WX_PWS, input event; sends 1 = "Off" (proven 2026-11-22); done when INI_WX_PWS_SWITCH reads 1 (its own read); risk: none.
- AL_STROBE_AUTO: A330_STROBE, input event; sends 1 = "Auto" (unproven); done when INI_STROBE_LIGHT_SWITCH reads 1; risk: name.
- AL_LANDING_OFF: A330_LANDING_LT, input event; sends 0 = "Off" (proven 2026-11-29); done when INI_LANDING_LIGHT_SWITCH reads 0 (its own read); risk: none.
- AL_NOSE_TAXI: A330_NOSE_LT, input event; sends 1 = "Taxi" (unproven); done when INI_TAXI_LIGHT_SWITCH reads 1; risk: name.
- AL_APU: A330_APU_MASTER, toggle, then A330_APU_START, calculator; sends 1 = "On" (unproven) to the master when it reads off, then the START line; done when INI_APU_AVAILABLE reads 1, the tick held open up to 180 s; risk: none.
- AL_ANTIICE_OFF: A330_ENG1_ANTI_ICE, A330_ENG2_ANTI_ICE and A330_WING_ANTI_ICE, toggle (each); sends 0 = "Off" (unproven); done when INI_ENG1_ANTI_ICE, INI_ENG2_ANTI_ICE and INI_WING_ANTI_ICE read 0; risk: name.

### Checklist: After Landing Checklist (AFTER_LANDING_CL)

- ALC_WXR: FO_WXR_PWS_OFF, none (read-only); sends nothing; done when INI_WX_SYS_SWITCH and INI_WX_PWS_SWITCH both read 1 (both proven); risk: none.

### Checklist: Shutdown (SHUTDOWN)

- SD_PARKBRAKE_CAPT: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- SD_PARKBRAKE: A330_PARKBRK, none (read-only); sends nothing; done when INI_PARKING_BRAKE_STATUS reads 1 (proven 2026-11-29); risk: none.
- SD_APUBLEED_ON: A330_APU_BLEED, toggle; sends 1 = "On" (unproven); done when INI_APU_BLEED_BUTTON reads 1; risk: name.
- SD_ENG1_OFF: A330_ENG1_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO1_HANDLE reads 0 (its own read); left alone unless on the ground with the parking brake set and the APU or external power on; risk: none.
- SD_ENG2_OFF: A330_ENG2_MASTER, calculator, guarded; sends 0 = "Off" (unproven; measured 2026-11-19); done when INI_MIXTURE_RATIO2_HANDLE reads 0 (its own read); left alone as SD_ENG1_OFF; risk: none.
- SD_ENGINES_OFF: FO_ENGINES_OFF, none (read-only); sends nothing; done when both N2 read below 10 % and neither ENGINE_n_AVAIL reads 1; risk: none.
- SD_XPDR_STBY: A330_XPDR_MODE, input event; sends 0 = "Standby" (proven 2026-11-29); done when INI_TCAS_STBY_STATE reads 0 (its own read); risk: none.
- SD_TCAS_STBY: A330_TCAS_MODE, input event; sends 0 = "Standby" (proven 2026-11-29); done when INI_TCAS_MODE_PEDESTAL reads 0 (its own read); risk: none.
- SD_LS_OFF: A330_CPT_LS and A330_FO_LS, toggle (each); sends 0 = "Off" (unproven); done when INI_LS_CAPTAIN and INI_LS_FO read 0; risk: name.
- SD_SEATBELTS_OFF: A330_SEAT_BELTS, input event; sends 0 = "Off" (proven 2026-11-29); done when INI_SEATBELTS_SWITCH reads 0 (its own read); risk: none.
- SD_BEACON_OFF: A330_BEACON, input event; sends 0 = "Off" (unproven); done when INI_BEACON_LIGHT_SWITCH reads 0; left alone until the engines read stopped; risk: name.
- SD_WING_LT_OFF: A330_WING_LT, input event; sends 0 = "Off" (unproven); done when INI_WING_LIGHT_SWITCH reads 0; risk: name.
- SD_FUELPUMPS_OFF: the six wing pumps, toggle, and the two centre pumps, input event (each); sends 0 = "Off" to the wing pumps (A330_FUEL1L1 proven 2026-11-29) and 1 = "Off" to the centre pumps (unproven); done when the wing reads are 0 and both centre reads are 1; left alone unless on the ground with every engine stopped; risk: name; echo (defect 1).
- SD_NOSE_OFF: A330_NOSE_LT, input event; sends 2 = "Off" (proven 2026-11-29); done when INI_TAXI_LIGHT_SWITCH reads 2 (its own read); risk: none.
- SD_TURNOFF_OFF: A330_RWY_TURNOFF, input event; sends 0 = "Off" (unproven); done when INI_TURNOFF_LIGHT_SWITCH reads 0; risk: name.
- SD_ANN: A330_ANN_LT, input event; sends 1 = "Bright" (unproven); done when INI_ANNLT_SWITCH reads 1; risk: name.
- SD_DOME: A330_DOME, input event; sends 0 = "On" (proven 2026-11-29); done when INI_DOME_LIGHT_SWITCH reads 0 (its own read); risk: the brightness is never set (defect 2).
- SD_ECAMDOOR: A330_ECAM_DOOR, push; sends a press; done when ticked, nothing read; risk: nothing read (defect 5).

### Checklist: Parking Checklist (PARKING_CL)

No flow latches this group.

- PKC_PARKBRK: no key, none (reminder, live parking brake); sends nothing; ticked by hand; risk: none.
- PKC_ENGINES: FO_ENGINES_OFF, none (read-only); sends nothing; done when both N2 read below 10 % and neither ENGINE_n_AVAIL reads 1; risk: none.
- PKC_WINGLT: A330_WING_LT, none (read-only); sends nothing; done when INI_WING_LIGHT_SWITCH reads 0 (unproven); risk: name.
- PKC_FUELPUMPS: FO_FUEL_PUMPS_OFF, none (read-only); sends nothing; done when the six wing reads are 0 and both centre reads are 1; risk: name; echo (defect 1).

### Checklist: Securing (SECURE)

- SC_ADIRS: FO_IRS_OFF, none (read-only; the Captain's selectors); sends nothing; done when all three INI_IRSn_STATE read 0 = "Off" (unproven); risk: name.
- SC_OXY: A330_CREW_OXY, toggle; sends 0 = "Off" (unproven); done when INI_CREW_SUPPLY reads 0; left alone in the air; risk: name.
- SC_EMEREXIT: A330_EMER_EXIT_LT, input event; sends 2 = "Off" (unproven); done when INI_EMER_EXIT_SWITCH reads 2; left alone in the air; risk: name.
- SC_NOSMOKE: A330_NO_SMOKING, input event; sends 2 = "Off" (unproven); done when INI_NO_SMOKING_SWITCH reads 2; risk: name.
- SC_APUBLEED: A330_APU_BLEED, toggle; sends 0 = "Off" (unproven); done when INI_APU_BLEED_BUTTON reads 0; risk: name.
- SC_APUMASTER: A330_APU_MASTER, toggle; sends 0 = "Off" (unproven); done when INI_APU_MASTER_SWITCH reads 0; left alone in the air; risk: name.
- SC_EXTPWR_OFF: A330_EXT_A and A330_EXT_B, toggle (each); sends 0 = "Off" (unproven) after waiting up to 150 s for INI_APU_FLAP_PERCENT to read below 0.05; done when INI_GEN_EXT_A_ONLINE and INI_GEN_EXT_B_ONLINE read 0; risk: name.
- SC_BATS: A330_BAT1, A330_BAT2 and A330_APU_BAT, toggle (each); sends 0 = "Off" (unproven); done when all three INI_OVHD_ELEC_BAT_n_PB_IS_AUTO read 0; left alone unless on the ground with every engine stopped; risk: name.
- SC_DOME: A330_DOME, input event; sends 2 = "Position 2" (unproven); done when INI_DOME_LIGHT_SWITCH reads 2; risk: a dome at its own Off reads as not done (defect 2).
- SC_STBYCOMPASS: A330_STBY_COMPASS_LT, input event; sends 0 = "Off" (unproven); done when INI_STANDBY_COMPASS_SWITCH reads 0; risk: name.

### Checklist: Securing Checklist (SECURING_CL)

The Securing flow latches this group.

- SCC_OXY: A330_CREW_OXY, none (read-only); sends nothing; done when INI_CREW_SUPPLY reads 0 (unproven); risk: name.
- SCC_EMEREXIT: A330_EMER_EXIT_LT, none (read-only); sends nothing; done when INI_EMER_EXIT_SWITCH reads 2 (unproven); risk: name.
- SCC_EFBS: no key, none (reminder); sends nothing; ticked by hand or when the flow ends; risk: none.
- SCC_BAT: FO_BATTERIES_OFF, none (read-only); sends nothing; done when all three INI_OVHD_ELEC_BAT_n_PB_IS_AUTO read 0 (unproven); risk: name.

## Defects found

No unproven value the First Officer writes makes aviation sense only the other way round. Defect 1 is flagged for plan 04's sweep first all the same: nothing today can show which way its values read.

1. The centre tank pumps cannot be read, and may toggle. For plan 04's sweep first.
   - Steps: BS_FUELPUMPS and SD_FUELPUMPS_OFF, flow and checklist; PKC_FUELPUMPS.
   - What is wrong: the First Officer writes A330_FUEL_CTR_L and A330_FUEL_CTR_R by value (0 "On", 1 "Off", both unproven) and reads them back from their own input events. Each read shows the last value written, whether a pump moved or not. They are push-buttons: the aircraft's strings say PRESS. Every push-button of that kind plan 04's sweep reached toggled, and on those the input event's own value started at 0 whatever the switch showed. If these toggle too, a freshly loaded aircraft reads 0 ("On"): "Fuel pumps: ALL ON" sends them nothing, and "ALL OFF" presses each once, whichever way that flips it.
   - For plan 04: whether a set of these events is a press, and which variable follows each pump (the left pump 1's `_PUMP_ON` family is a candidate).
   - Evidence: `FirstOfficer/IniAirbus/IniAirbusKeys.cs:67-70, 187-188`; `IniAirbusStateEvaluator.cs:310-320`; `IniAirbusChecklistDefinitions.cs:70-73`; `Resources/a330_control_map.json:2088, 2112` (mode set, read `B:AIRLINER_FUEL_CTR_L` and `_R`); `tools/a330-gen/README.md:233`; `docs/a330/evidence/04-panels.md:828, 907, 1559-1560`.
   - Test: `A_centre_pump_step_is_not_done_by_its_own_input_event`.

2. The dome light: OFF aims at a position with no name, and BRIGHT never sets the brightness.
   - Steps: AS_DOME and SC_DOME (OFF at 2); EPU_DOME and SD_DOME (BRIGHT at 0); flow and checklist.
   - What is wrong: A330_DOME is the aircraft's CTL TOGGLE. 0 "On" and 1 "Off" are proven (2026-11-29). 2 has no aircraft string ("Position 2", unproven) and only happens to leave the lights off. The switch read 1, its own Off, on the cold load of 2026-11-29, and 1 reads as not done for "Dome light: OFF": the flow presses it to 2, and a tick on a switch that is right stays open. BRIGHT writes CTL TOGGLE 0 but leaves the brightness to DOME LTS (A330_STORM_LT: Bright at 1 and Dim at 2, both proven 2026-11-29), which the First Officer never writes; it is not among its write keys. IniAirbusKeys' comment still says "0 Bright, 1 Dim, 2 Off".
   - The fix, from plan 04's handoff: OFF at 1; BRIGHT at CTL TOGGLE 0 with DOME LTS at 1. The position test's dome rows follow.
   - Evidence: `IniAirbusFlowDefinitions.cs:92, 258, 454, 488`; `IniAirbusChecklistDefinitions.cs:100, 195, 321, 353`; `IniAirbusKeys.cs:98, 206, 236-263`; `a330_control_map.json:3389, 3509`; `docs/a330/plans/04-panels.md:253`; `docs/a330/evidence/04-panels.md:1049, 1746-1747, 2353-2354`; `tests/MSFSBlindAssist.Tests/FirstOfficer/IniAirbusFoTests.cs:213`.
   - Tests: `Dome_light_off_is_the_aircrafts_own_off`, `Dome_light_bright_sets_dome_lts_bright`.

3. A switch step is done when sent. 2026-11-22 review: still present.
   - Steps: 90 of the 94 flow writes, every switch step but ES_MODE, ES_ENG1, ES_ENG2 and ES_MODE_NORM.
   - What is wrong: the flow says the step's label ("Seat belts: ON") as it writes, calls the step done once sent, and ticks its line. Nothing reads the switch afterwards. The line can un-tick on the next pass, but when the flow ends every line it did not skip is ticked and latched, so a switch that never moved is latched done. Almost every one could be read: each has a skip condition that reads it.
   - Evidence: `FirstOfficer/FlowManager.cs:503-541` (a read after the write only with `VerifyFieldName`); `IniAirbusFlowDefinitions.cs:191-193, 200-201, 209-211` (the only `Verify` calls); `FirstOfficer/ChecklistManager.cs:193-247`.
   - Tests: `A_step_with_no_read_back_says_sent_not_set`; per switch, `A_pushbutton_that_went_on_reads_done`.

4. Two reads cannot see their switch. 2026-11-22 review: altitude reporting still present; the wipers fixed by 2181e8a2d for the captain's only.
   - Steps: PF_ALTRPTG and EPU_CHK_WIPERS, flow and checklist.
   - What is wrong: altitude reporting reads its own input event (`B:AIRLINER_TCAS_ALT`), so it reads On after any write of 1. The first officer's wiper now reads FO_WIPER_SWITCH, a variable seen only at rest, never written; the captain's CPT_WIPER_SWITCH follows 0 to 2 (measured 2026-11-29). Each needs a downstream read, still to find.
   - Evidence: `a330_control_map.json:3245, 7985`; `IniAirbusFlowDefinitions.cs:77-78, 131-132`; `IniAirbusChecklistDefinitions.cs:88, 126`; `IniAirbusStateEvaluator.cs:280`; `docs/a330/evidence/04-panels.md:1030`.
   - Test: `A_step_read_from_its_own_input_event_says_sent_not_set`.

5. An ECAM page press is never read back. 2026-11-22 review: still present.
   - Steps: PF_ECAMDOOR, BS_ECAMAPU, ES_ECAMENG, AS_ECAMSTS and SD_ECAMDOOR, flow and checklist.
   - What is wrong: the executor reads INI_ECAM_ACTIVE_PAGE only before the press, to leave a page already showing alone, and answers true once the press is sent.
   - Evidence: `IniAirbusActionExecutor.cs:94-101`; `IniAirbusKeys.cs:163-166`.
   - Test: `An_ecam_page_press_reads_its_page_back`.

6. The status page's number is not the map's.
   - Steps: AS_ECAMSTS, flow and checklist.
   - What is wrong: the executor's own table gives STS page 14. The map's A330_ECAM_STS has no `state` and no `selects`: it is not one of the 13 page keys, and plan 04 ruled that no key selects Status. Nothing has shown that STS sets INI_ECAM_ACTIVE_PAGE to 14. If it does not, the read-back defect 5 asks for would fail a press that worked.
   - Evidence: `IniAirbusKeys.cs:163-166`; `a330_control_map.json:7497`; `tools/a330-gen/PanelSweep/README.md:166`; `docs/a330/evidence/04-panels.md:1760`.
   - Test: `Every_ecam_page_the_first_officer_presses_is_one_the_map_names`.

7. The start flow's read-back window is a fixed 2.6 s. 2026-11-22 review: still present.
   - Steps: ES_MODE, ES_ENG2, ES_ENG1, ES_MODE_NORM.
   - What is wrong: the verify gives up 2.6 s after the write (the shared FlowManager window), and ES_MODE, ES_ENG2 and ES_ENG1 then stop the flow. The masters and the start selector were never swept, so their settle time is unmeasured. The one lag plan 04 measured on a push-button is the batteries from cold, 2.1 to 2.3 s. A write that worked but settled late reads as failed and stops the start.
   - Evidence: `FlowManager.cs:26-34, 559-570`; `IniAirbusFlowDefinitions.cs:191-211`; `docs/a330/evidence/04-panels.md:1016, 1022`.
   - Test: `The_start_flow_waits_the_measured_settle_time`.

8. A group step refused on one key is reported skipped, though it pressed the others.
   - Steps: every group step with a toggle: EPU_BATS, PF_PACKS, PF_HOTAIR, PF_FDS, BS_FUELPUMPS, BS_EXTPWR_OFF, AT_PACKS, AP_LS, AL_ANTIICE_OFF, SD_LS_OFF, SD_FUELPUMPS_OFF, SC_EXTPWR_OFF, SC_BATS.
   - What is wrong: the executor writes every key of the group and combines the results. A toggle whose read is unknown is refused, so the step fails and the flow says, for example, "Skipping: Batteries: ON" after it pressed the other batteries. Their line stays out of the latch though they moved. The skip condition is unread in the same case, so the step is never "already set" first.
   - Evidence: `IniAirbusActionExecutor.cs:62-71, 143-153`; `IniAirbusStateEvaluator.cs:178-189`.
   - Test: `A_group_step_says_which_switches_it_could_not_press`.

9. A write the panel refuses still answers true.
   - Steps: every write; latent today.
   - What is wrong: `HandlePanelSet` marks a selector or toggle pick handled even when the planner refused it, so `HandleUIVariableSet` answers true. A window's press checks `_writeRefused`; the First Officer does not. The executor's own `Refusal` catches the same cases first, with one gap: it calls a cached value unread only when it is null, while the planner also treats a reading that is not a finite number as unread.
   - Evidence: `Aircraft/IniA330Definition.Panels.cs:379-386, 691-693, 713-715`; `Aircraft/IniA330Definition.Handlers.cs:70-76`; `IniAirbusActionExecutor.cs:116-128`; `Aircraft/A330/A330Write.cs:64, 81-83`.
   - Test: `A_write_the_panel_refuses_fails_the_step`.

10. Electrical Power Up can switch the engine masters off in flight. 2026-11-22 review: still present (Task 2 Step 0).
    - Steps: EPU_ENGINES_STOPPED, EPU_CHK_MASTER1, EPU_CHK_MASTER2, flow.
    - What is wrong: the flow's only guard is engines stopped. With both engines flamed out in the air it passes, and the masters go OFF. The checklist tick already refuses off the ground.
    - Evidence: `IniAirbusFlowDefinitions.cs:66-69`; `IniAirbusChecklistDefinitions.cs:81-83`.
    - Test: this profile in `FoCutGuardSweepTests`; `Electrical_power_up_stops_in_the_air`.

11. Three Captain lines are ticked with nothing read. 2026-11-22 review: still present (Task 3 Step 7).
    - Steps: AT_SPOILERS_CAPT, AL_SPOILERS_CAPT, AL_FLAPS_CAPT, checklist.
    - What is wrong: plain reminders, ticked and latched when the flow ends (FO-7), though A330_SPLR_ARM and A330_FLAPS can be read. After Start does it right: a reminder, then a read-only check.
    - Evidence: `IniAirbusChecklistDefinitions.cs:235, 278-279`; `IniAirbusFlowDefinitions.cs:317, 383-384`.
    - Test: `A_captain_line_that_can_be_read_is_ticked_by_its_read`.

12. The Landing reminder says ARM over an extended speed brake. 2026-11-22 review: still present.
    - Steps: LD_SPOILERS_CAPT, flow.
    - What is wrong: it never reads A330_SPDBRK, which the definition registers ([FOA-11]).
    - Evidence: `IniAirbusFlowDefinitions.cs:366`; `Aircraft/IniA330Definition.Panels.cs:132-141`.
    - Test: `Spoiler_arm_reminder_is_left_alone_over_an_extended_speed_brake`.

13. The engine start checklist lets both masters open together. 2026-11-22 review: still present (Task 6 Step 1).
    - Steps: ES_ENG2, ES_ENG1, ES_ENG2_RUN, ES_ENG1_RUN, checklist.
    - What is wrong: master 2, master 1, then running 2, running 1. A master's tick checks only the ground, the selector and its own engine.
    - Evidence: `IniAirbusChecklistDefinitions.cs:171-176`.
    - Test: `A_master_tick_waits_for_the_engine_before_it`.

14. Lines the Headwind A330 has and this profile lacks. 2026-11-22 review: still present (Task 3 Step 7).
    - Steps: none yet; TXC_ENGMODE and APC_ENGMODE.
    - What is wrong: no recorder ground control step (A330_CVR_GND_CTL is in the map: read its own input event, unproven); no Before Start FCU managed pushes. TXC_ENGMODE and APC_ENGMODE give no live value, though the First Officer reads A330_ENG_MODE.
    - Evidence: `IniAirbusChecklistDefinitions.cs:407, 436`; `IniAirbusFlowDefinitions.cs:145-177`.
    - Test: `Engine_mode_lines_say_the_selector`.

15. The autobrake's route does not call it a toggle.
    - Steps: TX_AUTOBRAKE, flow and checklist.
    - What is wrong: the flow calls MAX "a toggling key", and the definition turns a level off by pressing it again. `FoWriteRoute` returns Toggle false for the autobrake, so the executor would press HI over an unread level; only the two steps' own leave-alone rule stops it. The press is a set of 1 then a set of 0. Plan 04 found that on the push-buttons it measured every set is a press; the autobrake keys were not in that sweep.
    - Evidence: `Aircraft/IniA330Definition.FirstOfficer.cs:36-37`; `Aircraft/IniA330Definition.Panels.cs:77-88, 681-683`; `Aircraft/IniA330Definition.Handlers.cs:31-39`; `IniAirbusFlowDefinitions.cs:269-274`; `IniAirbusChecklistDefinitions.cs:204-208`.
    - Test: `The_autobrake_is_refused_while_its_level_is_unread`.

### The 2026-11-22 review's findings fixed since

- The weather radar system selector: fixed by 13d9d21fd where it matters. Off at 1 is proven (2026-11-29), and the ND shows WX at 0. Which system 0 is stays unproven.
- The transponder and TCAS selectors crossed: fixed by 13d9d21fd. Not crossed; every position proven.
- Push-buttons written as groups without a read: fixed by a5219c55f (packs, hot air, the wing fuel pumps, anti-ice, LS, the flight directors, APU bleed, crew oxygen) and 3b4c45d95 (the batteries, external power, the APU master). A selector reads first since ce6dbaa57. A switch already right is left alone, so the external power OFF steps press only a button that reads on. Not fixed for the centre tank pumps (defect 1); a group still fails as a whole on an unread key (defect 8).
- Packs and hot air toggled under the old write (2026-11-20): fixed by a5219c55f.
- The cabin pressure MODE SEL's read: fixed by 7ce90f8cd.
- Predictive windshear: fixed by 302fdad9d.
- "What Task 2 will see": predictions about tests. Not checked here: this step runs none.

### The convention-name writes of 2026-11-22, today

- Weather radar system: Off proven (13d9d21fd); system 1 unproven.
- Transponder and TCAS mode: all positions proven (13d9d21fd).
- Centre tank pumps: unproven, read is their own input event (defect 1).
- External power A and B: unproven; toggles since 3b4c45d95.
- APU bleed: unproven; a toggle since a5219c55f. Its read and the engine bleeds' both say 1 is On, so the two input conventions no longer meet in a write.
- Wing fuel pumps: left pump 1 proven (2026-11-29); the other five unproven.
- LS buttons: unproven; toggles, so only the read's 1 = On matters, as for the flight directors.
- Landing lights: proven (13d9d21fd).
- Altitude reporting: unproven, read is its own input event (defect 4).
- Engine and wing anti-ice: unproven; toggles.
- The rest: seat belts proven; the dome's On and Off proven (743d07817; defect 2); the captain's wiper Off and the nose light Off proven (13d9d21fd); runway turn-off, beacon, the APU master and the batteries unproven.

### The same on every Airbus profile (not counted)

- TX_CONFIG ticks "T.O config: NORMAL" on the test's press, LU_CABIN ticks "Cabin: READY" on CALL ALL, and the 10,000 ft call-outs say "Landing lights off" with nothing read. The FlyByWire A32NX, FlyByWire A380, Fenix and Headwind A330 profiles do the same.
- APU START is pressed even when the master's write failed, then the flow waits up to 180 s. The Fenix's flow has the same shape.

### Not settled from the code

- External power's AVAIL lamp: EPU_EXTPWR reads INI_GPU_AVAIL about 2 s after the batteries' write, and the batteries settle in 2.1 to 2.3 s from cold. If the lamp reads dark until they do, external power is left off with "No external power available".
- The right fuel pumps' reads: right pump 1 reads INNER and right pump 2 OUTER, the left side the other way round. Only left pump 1 is measured. A crossed read on a toggle presses the pump that is already right whenever the two differ.
- The autobrake's press (defect 15), the STS page (defect 6) and the start flow's settle times (defect 7) need the sim.

## Since the sweep (2026-11-30)

### The defects

- 1, the centre tank pumps: their read is never taken as the pumps. It is never read back, never "Already set", and ticks no line (ddb9ff425); where it already shows the position the panel sends nothing, and the pumps are the Captain's to check (54d76584a, which replaced 54ad9713b's failed step). Still open, for Task 4: whether a set of these events is a press, and a read that follows each pump.
- 2, the dome light: fixed by 343062574.
- 3, a switch step done when sent: fixed by 719f7e285.
- 4, altitude reporting and the first officer's wiper: said "sent", no line is ticked from their reads, and a read already at the position is the Captain's to check (ddb9ff425, 54d76584a). Still open, for Task 4: a read of each that follows the switch.
- 5, the ECAM page presses: fixed by ab876901b.
- 6, the status page's number: fixed by ab876901b. The number is now the map's, and the map names none for STS, so an STS press is said "sent"; it is left alone while the page row reads its Status, 14 (cde5e260e). Still open, for Task 4: whether STS shows page 14.
- 7, the start flow's 2.6 s window: fixed by 33ff1c74c, with a provisional 5 s window. Still open, for Task 4: the masters' and the start selector's measured settle time.
- 8, a group refused on one key: fixed by 657e0bc51.
- 9, a write the panel refuses: fixed by 667f040c6.
- 10, Electrical Power Up in flight: fixed by d9dbaa40b. The cut-guard sweep's opening-guard check pins it; no separate test.
- 11, three Captain lines ticked with nothing read: fixed by 0af1d78b2. After Takeoff's and After Landing's "Ground spoilers: DISARM" and After Landing's "Flaps: UP" are each a Captain reminder followed by a read-only check, and the line is ticked only when its state reads true (`A_captain_line_is_ticked_only_when_its_state_reads_true`).
- 12, the Landing reminder over an extended speed brake: fixed by e56550200. While the arm is the Captain's, the reminder reads `A330_SPDBRK` and says the shared leave-alone words over an extended speed brake instead of ARM (`The_arm_reminder_warns_over_an_extended_speed_brake`). The First Officer's own arm, as the Fenix's, waits for Task 4 to measure it.
- 13, both masters open together: for Task 6 (Step 1).
- 14, the lines the Headwind A330 has and this profile lacks: fixed by a2d5ff582 (Preflight's "Recorder ground control: ON"), 3b20d0d87 (Before Start's FCU managed pushes) and 03f4ff8ed with 0ee15753e (the Taxi and Approach engine mode lines say the selector, in the panel's words). Below, "Task 3's parity items".
- 15, the autobrake's route: fixed by 3364fa8e6.

### What is read back now

- Every write is read back by the First Officer itself, never by the shared flow's 2.6 s verify; no A330 flow step uses that verify any more.
- A switch's window is 4 s: the batteries from cold, the slowest switch plan 04 measured, settle in 2.1 to 2.3 s. The ECAM page presses use it too.
- The engine masters and the start selector, wherever they are written, have 5 s. It is provisional until Task 4 measures them in the sim.
- A step is done only once its control reads the position written. Otherwise it fails: the flow says "Skipping: <step>" and keeps its lines out of the latch. A group names a switch that never moved: "Battery 2 not set; the others went through."
- An ECAM page press is done once INI_ECAM_ACTIVE_PAGE shows the page the map's key selects; a page already showing is still left alone.
- A momentary key (APU START, T.O CONFIG, CALL ALL) has no position: its press is the step, as on the other Airbus profiles. APU START is followed by the AVAIL wait.
- The 10,000 ft landing and nose light writes are read back too; the call-out itself is still said as the altitude is crossed.

### What says "sent"

- The reads that cannot show their switch: the centre tank pumps (their own input event), altitude reporting (its own input event), recorder ground control (its own input event, since a2d5ff582) and the first officer's wiper (a variable never seen to follow a write). None has a read elsewhere in the app yet; the FUEL page and the ND are later plans.
- The FCU's knob pushes before start (since 3b20d0d87): nothing reads a push back yet, as plan 05's managed and selected reads are not registered (`IniAirbusKeys.PressesNotReadBack`).
- The STS page press: the map names no page for it. It is left alone while INI_ECAM_ACTIVE_PAGE reads 14, the number the map's page row names Status (unproven: if it is wrong, the guard only never fires).
- A write of one of these is said "<row> sent, not confirmed." It is a step-by-step line, so "Speak flow progress" silences it.
- Where one of the three switches already reads the position wanted, the panel would send nothing: nothing is sent and the step is the Captain's to check, in a Captain reminder's words ("Captain action required: Check the centre tank pumps ON"). It is neither failed nor done: no "Skipping", and its line stays unticked and out of the latch. Nothing is forced: if these controls toggle, a send would flip one that is right. A hand tick names the rows ("Captain action required: Check Center L and Center R").
- The mixed groups are split so their readable switches keep their read-back: Before Start and Shutdown write the wing pumps first (BS_FUELPUMPS_WING "Wing tank pumps: ON", SD_FUELPUMPS_OFF_WING "Wing tank pumps: OFF"), then the centre pumps; Electrical Power Up writes the captain's wiper (EPU_CHK_WIPER_CPT), then the first officer's. Only the echo-read step carries the line, and when the readable step did not complete it is the Captain's too, so a line is never ticked over a readable switch that failed.
- The steps: BS_FUELPUMPS and SD_FUELPUMPS_OFF (the centre pumps, flow and checklist), PF_ALTRPTG (flow and checklist), EPU_CHK_WIPERS (the first officer's wiper, flow and checklist), AS_ECAMSTS (flow and checklist).
- Lines never ticked from those reads: BS_FUELPUMPS, SD_FUELPUMPS_OFF, PKC_FUELPUMPS, PF_ALTRPTG, EPU_CHK_WIPERS. Only the flow's send or a hand tick ticks them.
- "Sent, not confirmed" is the A330's own sentence; the Fenix and the FlyByWire A32NX have none for a write nothing can read. The Captain check uses the words every profile's Captain reminder says. A failed single switch says the same as theirs: "Skipping: <step>" in a flow, "Unable to complete: <line>" on a hand tick.

### The proof gate

- `AwaitingProof` lists 77 pairs for Task 4. Task 3 added four: GND CTL at On (its read is its own input event), and the speed, heading and altitude knob pushes (the definition's own controls, not in the map). The rudder trim reset is a momentary key, with no position to prove.
- `ProofNotReadable` lists 2: A330_FUEL1L1 and A330_TCAS_MODE, whose proof variables the definition does not register.

### The cross-profile tests

The A330 joined these:

- FoCutGuardSweepTests: the A320 family sweep, and the securing and cold-and-dark opening guards.
- FoDepartureGroupsTests.
- FlowStepDependencyIdTests and FlowStepRunOnlyIfSentIdTests.
- RelatedFlowTests.
- BeforeStartAcarsReadbackTests.
- FoChecklistRefinementTests.
- FoEngineAndGroundGuardTests.
- A320FamilyLabelWordingTests.
- A320FamilyTaxiAndRunwayEntryFlowTests.
- A320FamilyTaxiMemoCheckTests.
- A320FamilyReadbackLinkTests and A320FamilyReadbackLinkBehaviourTests.
- AirbusSecuringPowerOffTests and AirbusSecuringApuBehaviourTests.
- Already covering it before: FirstOfficerWindowsTests, FoPollSilenceTests, TransitionAltimetersTests.

Left out, each with its reason:

- A320FamilyLandingFlowTests and A320FamilyLandingFlowBehaviourTests: the Landing flow writes no spoiler arm; the spoilers stay the Captain's until Task 4 measures the arm.
- A320FamilyTakeoffFlapsNoPlanTests: no takeoff flaps write; the flaps stay the Captain's.
- A320FamilyLabelWordingTests' cockpit lights and CVR theory: the aircraft has no cockpit lighting scene and no CVR test control.
- The behaviour tests' LD_SPOILERS_ARM row: no spoiler arm write until Task 4. The rudder trim rows left this list with 0a55b8998, which added the reset.
- FoEngineAndGroundGuardTests' engine and IRS ticks: the two master ticks only; SC_ADIRS writes nothing, as the ADIRS are the Captain's.
- A320FamilyParityTests: it compares a Fenix side with an A32NX side, and the A330 is a copy of neither.

### Task 3's parity items

- The take-off configuration verdict: not built. The FlyByWire A32NX presses the test and ticks its lines, with no verdict; the Fenix speaks one from fresh reads of its master warning and caution, "normal" only once both read dark past its measured press-to-light time. The A330 has both lights' reads (`INI_MASTER_WARNING_ACTIVE`, lit by the engine fire test on 2026-11-28; `INI_MASTER_CAUTION_ACTIVE`, unmeasured, and lit on batteries by four cautions that have nothing to do with the take-off configuration), but nobody has measured whether the T.O CONFIG test lights either over a bad configuration, or how soon. A verdict from them could say "normal" over a bad configuration. The E/WD's own result is read only through plan 08's display windows, not started. So TX_CONFIG stays the A32NX's press-and-tick, as on every Airbus profile but the Fenix; f17233f1d pins it.
- The emergency exit lights: nothing to build. The Fenix and the A32NX arm them in Preflight and switch them off in Securing, a plain switch, and the A330 already does both (PF_EMEREXIT at Arm, SC_EMEREXIT at Off, each read back). The guard sequence is the PMDG 777's; the A330's EMER EXIT LT has no guard. f17233f1d pins it.
- The centre tank pumps (Step 6): no automation added. `CenterFuelPumpAutomation` runs only on the Boeing profiles (both PMDG jets, the iFly 737, the BlueBird 757); the Fenix and the A32NX have none. The simulator's procedures switch the centre pumps on in cockpit preparation (FUEL PUMPS: ON) and off at parking, with nothing between; the First Officer already does both. The fuel panel's only other centre-tank control, CTR XFR, is a non-normal item there. And the pumps' read is their own input event (defect 1): an automation that switches them on a read of their state would act on the last value written, not on the pumps.
- Step 7(c), the CVR test: no control (no CVR test key in the map, and no input event for one).
- Step 7(c), the cockpit lighting scene: no control. The interior lights are separate knobs, which the simulator's preliminary cockpit preparation leaves "AS REQUIRED"; the annunciator and dome steps are already the First Officer's.
- Step 7(c), the rudder trim reset: control found, `A330_RUD_TRIM_RESET` (plan 04; one set of its input event resets the trim with the hydraulics on). Added by 0a55b8998: After Start's "Rudder trim: RESET" after the ground spoilers, as the Headwind A330's, completing "Rudder trim: NEUTRAL" too, as on the Fenix, the A32NX and the Headwind A330. NEUTRAL stays a line the pilot confirms. `FoWriteRoute` now gives a push key with a press value the panel's own route (one set through its input event).
- Step 7(c), the cockpit door: control found, `A330_CKPT_DOOR_LOCK` (Unlock and Lock proven, Norm unproven). Not added: the switch rests at NORM, so a step would write Lock and then NORM, an unproven position; its read is the switch, not the door, and the door's own read (`INI_COCKPIT_DOOR_OPEN`) is not registered; and the simulator's procedures never touch it.
- The engine mode lines (Step 7(d)) say the selector in the panel's own words, the map's position labels (Crank, Norm, Ign Start): a selector position is a cockpit word, said as the aircraft writes it, inside the line the Fenix and the A32NX have.
- Left for Task 4: the T.O CONFIG test's master lights (press it with the flaps up, time both reads), then the Fenix's verdict; a read that follows GND CTL; a read-back for the FCU pushes once plan 05 registers its managed and selected reads; the door (prove NORM, register the door's read, then the Headwind A330's Before Start and Shutdown steps); and "Rudder trim: NEUTRAL" from `RUDDER_TRIM_ACTUAL_ANGLE` (registered as `A330_RUD_TRIM_POS`) once the angle a reset leaves is measured.
