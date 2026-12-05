# A330 First Officer: evidence (plan 06)

## The written sweep (Task 1 Step 1, read from the code at 80071e81c, 2026-11-30)

Read from the code only; nothing was run. Read: the flows, checklists, evaluator, executor and keys in `MSFSBlindAssist/FirstOfficer/IniAirbus/`; `FoWriteRoute` in `Aircraft/IniA330Definition.FirstOfficer.cs`; the panel write path (`HandleUIVariableSet`, `HandlePanelSet`, `A330Write`); the shared `FlowManager` and `ChecklistManager`; the control map and plan 04's evidence.

Counts: 14 flows, 150 steps, 94 of them writes. 24 checklist groups, 171 items, 91 of them with a write. The phase monitor makes 3 kinds of automatic write.

A snapshot, kept as written. Since the owner's ruling of 2026-12-03 (below, "The owner's ruling of 2026-12-03: the A32NX's order and words") the ids, order and words in these lines have changed: the engines start 1 then 2 (the Engine Start lines below list engine 2 first, and `ES_MODE_NORM`, which After Start's `AS_MODE_NORM` replaces); `EPU_ANN`, `AS_ANN` and `SD_ANN` are `EPU_COCKPITLT`, `AS_COCKPITLT` and `SD_COCKPITLT`; every step and line says the A32NX's words; and `AS_DOME` writes the dome dim, not off. The reads, routes and risks are still the sweep's.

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
- EPU_CHK_WIPERS: A330_CPT_WIPER and A330_FO_WIPER, input event (group); sends 0 = "Off" to each (the captain's proven 2026-11-29, the first officer's unproven); done when sent, already set when CPT_WIPER_SWITCH and FO_WIPER_SWITCH both read 0; risk: not read; unseen, the first officer's (defect 4). Since fadde2d51 the first officer's wiper is read back on FO_WIPER_SWITCH and the step is one group step over both wipers (below, "The wipers and altitude reporting (2026-12-01)").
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
- PF_ALTRPTG: A330_XPDR_ALT_RPTG, input event; sends 1 = "On" (unproven); done when sent, already set when B:AIRLINER_TCAS_ALT reads 1 (read is its own input event); risk: not read; echo; name (defect 4). Since 43a4b8069 its own input value is its read and the step is a normal read-back step.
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
- EPU_CHK_WIPERS: A330_CPT_WIPER and A330_FO_WIPER, input event (both); sends 0 = "Off" (the captain's proven 2026-11-29, the first officer's unproven); done when CPT_WIPER_SWITCH and FO_WIPER_SWITCH read 0; risk: unseen, the first officer's (defect 4). Since fadde2d51 both are read back and the line ticks from both reads.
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
- PF_ALTRPTG: A330_XPDR_ALT_RPTG, input event; sends 1 = "On" (unproven); done when B:AIRLINER_TCAS_ALT reads 1 (read is its own input event); risk: echo; name (defect 4). Since 43a4b8069 the line ticks from that read, which is the only state the aircraft keeps for the switch.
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
   - Test: `A_step_read_from_its_own_input_event_says_sent_not_set`, then; since fadde2d51 and 43a4b8069 both are read back (`The_first_officers_wiper_is_read_back_on_its_switch`, `Altitude_reporting_is_a_normal_step_read_on_its_own_switch`).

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
    - What is wrong: master 2, master 1, then running 2, running 1 (the order then; the engines start 1 then 2 since 8e40e616b, so the lines now run master 1, engine 1 running, master 2, engine 2 running). A master's tick checks only the ground, the selector and its own engine.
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
- 4, altitude reporting and the first officer's wiper: said "sent" then, no line ticked from their reads, and a read already at the position the Captain's to check (ddb9ff425, 54d76584a); since fadde2d51 the first officer's wiper is read back on FO_WIPER_SWITCH, which follows the switch, and since 43a4b8069 altitude reporting is read back on its own input value, the only state the aircraft keeps for it (both measured 2026-12-01, below).
- 5, the ECAM page presses: fixed by ab876901b.
- 6, the status page's number: fixed by ab876901b. The number is the map's, and the map names none for STS, so an STS press was said "sent" then, left alone while the page row read its Status, 14 (cde5e260e), with whether STS shows page 14 left for Task 4; since 0e9d1fc45 it is measured (14, 2026-11-30) and the press is read back on it.
- 7, the start flow's 2.6 s window: fixed by 33ff1c74c, with a provisional 5 s window. Still open, for Task 4: the masters' and the start selector's measured settle time.
- 8, a group refused on one key: fixed by 657e0bc51.
- 9, a write the panel refuses: fixed by 667f040c6.
- 10, Electrical Power Up in flight: fixed by d9dbaa40b. The cut-guard sweep's opening-guard check pins it; no separate test.
- 11, three Captain lines ticked with nothing read: fixed by 0af1d78b2, which made After Takeoff's and After Landing's "Ground spoilers: DISARM" and After Landing's "Flaps: UP" each a Captain reminder followed by a read-only check then; since cc548dd53 and cc2c803e4 (Task 4's measurements) they are First Officer writes, read back, as the Fenix's (`A_first_officer_line_writes_and_reads_back_its_control_as_the_fenixs`).
- 12, the Landing reminder over an extended speed brake: fixed by e56550200, which made the Captain's reminder read `A330_SPDBRK` and say the shared leave-alone words instead of ARM then; since 975c31c85 the arm is the First Officer's, as the Fenix's, and is left alone over an extended speed brake (`The_arm_is_already_set_only_when_armed_and_left_alone_over_an_extended_speed_brake`).
- 13, both masters open together: for Task 6 (Step 1).
- 14, the lines the Headwind A330 has and this profile lacks: fixed by a2d5ff582 (Preflight's "Recorder ground control: ON"), 3b20d0d87 (Before Start's FCU managed pushes) and 03f4ff8ed with 0ee15753e (the Taxi and Approach engine mode lines say the selector, in the panel's words). Below, "Task 3's parity items".
- 15, the autobrake's route: fixed by 3364fa8e6.

### What is read back now

- Every write is read back by the First Officer itself, never by the shared flow's 2.6 s verify; no A330 flow step uses that verify any more.
- A switch's window is 4 s: the batteries from cold, the slowest switch plan 04 measured, settle in 2.1 to 2.3 s. The ECAM page presses use it too.
- The engine masters and the start selector, wherever they are written, have 5 s. It is provisional until Task 4 measures them in the sim.
- A step is done only once its control reads the position written. Otherwise it fails: the flow says "Skipping: <step>" and keeps its lines out of the latch. A group names a switch that never moved: "Battery 2 not set; the others went through."
- An ECAM page press is done once INI_ECAM_ACTIVE_PAGE shows the page the map's key selects (STS: its measured 14, since 0e9d1fc45); a page already showing is still left alone.
- The checklist lines of those pages (PF_ECAMDOOR, BS_ECAMAPU, ES_ECAMENG, SD_ECAMDOOR, and AS_ECAMSTS since 0e9d1fc45) read the same page, so a hand tick whose page never shows is undone and said "Unable to complete" (FO-9), where it once stayed ticked in silence; a tick over the page already showing presses nothing. The STS line read nothing then (the map names no number for its page) and its press was said "sent"; since 0e9d1fc45 it reads its measured page.
- A momentary key (APU START, T.O CONFIG, CALL ALL) has no position: its press is the step, as on the other Airbus profiles. APU START is followed by the AVAIL wait. The fire tests, the First Officer's since b55250f2e, are read back on their test's state during their hold (below, "Measured during the owner's run").
- The 10,000 ft landing and nose light writes are read back too; the call-out itself is still said as the altitude is crossed.

### What says "sent"

- The reads that cannot show their switch: the centre tank pumps (their own input event); altitude reporting (its own input event) and the first officer's wiper (a variable never seen to follow a write) were two more then, and are read back since 43a4b8069 and fadde2d51. Neither centre pump has a read elsewhere in the app yet; the FUEL page is a later plan. Recorder ground control was one (its own input event, since a2d5ff582) until the owner's run found `INI_GND_CTL`; since 58031595e it is read back there (below).
- The FCU's knob pushes before start (since 3b20d0d87): nothing reads a push back yet (`IniAirbusKeys.PressesNotReadBack`). Of plan 05's managed reads only the speed's is registered (`A330_M_SPD_MANAGED`, INI_SPEED_MANAGED), unmeasured on the ground then, and Task 4's first lead; since 0aeac305a it is measured (2026-11-30): the push moved nothing readable before take-off speeds were in, so the pushes stay "sent". The heading and the altitude have no read.
- The STS page press: said "sent" then, since the map names no page for it, and left alone while INI_ECAM_ACTIVE_PAGE read 14 (unproven); since 0e9d1fc45 it is read back on its measured page, 14, and still left alone while 14 shows.
- A write of one of these is said "<row> sent, not confirmed." It is the write's result, not a step-by-step line, so it is said whatever "Speak flow progress" is (FO-26), in a flow and on a hand tick alike; on a hand tick it is the only confirmation the pilot gets.
- Where one of the three switches already reads the position wanted, the panel would send nothing: nothing is sent and the step is the Captain's to check, in a Captain reminder's words ("Captain action required: Check Center L and R ON"). It is neither failed nor done: no "Skipping", and its line stays unticked and out of the latch. Nothing is forced: if these controls toggle, a send would flip one that is right. A hand tick names the rows and the position wanted, as the flow step does ("Captain action required: Check Center L and Center R ON").
- The mixed groups are split so their readable switches keep their read-back: Before Start and Shutdown write the wing pumps first (BS_FUELPUMPS_WING "Fuel pumps engine 1 and 2: ON", SD_FUELPUMPS_OFF_WING "Fuel pumps engine 1 and 2: OFF"), then the centre pumps; Electrical Power Up wrote the captain's wiper (EPU_CHK_WIPER_CPT), then the first officer's, then; since fadde2d51 it is one step over both. Only the echo-read step carries the line, and when the readable step did not complete it is the Captain's too, so a line is never ticked over a readable switch that failed.
- The steps: BS_FUELPUMPS and SD_FUELPUMPS_OFF (the centre pumps, flow and checklist), PF_ALTRPTG (flow and checklist; read back since 43a4b8069), EPU_CHK_WIPERS (the first officer's wiper, flow and checklist; read back since fadde2d51); AS_ECAMSTS (flow and checklist) was one then, and is read back since 0e9d1fc45.
- Lines never ticked from those reads: BS_FUELPUMPS, SD_FUELPUMPS_OFF, PKC_FUELPUMPS, and then PF_ALTRPTG and EPU_CHK_WIPERS (both tick from their reads since 43a4b8069 and fadde2d51). Only the flow's send or a hand tick ticks the pump lines.
- "Sent, not confirmed" is the A330's own sentence; the Fenix and the FlyByWire A32NX have none for a write nothing can read. The Captain check uses the words every profile's Captain reminder says. A failed single switch says the same as theirs: "Skipping: <step>" in a flow, "Unable to complete: <line>" on a hand tick.

### The proof gate

- `AwaitingProof` lists 77 pairs for Task 4. Task 3 added four: GND CTL at On (its read is its own input event), and the speed, heading and altitude knob pushes (the definition's own controls, not in the map). The rudder trim reset is a momentary key, with no position to prove. GND CTL at On left the list with 58031595e: the gate accepts it as measured by plan 06 (`MeasuredMapWrites`, dated, beside the map's own proof; the map is unchanged), as it does the two fire test keys since b55250f2e.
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

- A320FamilyLandingFlowTests and A320FamilyLandingFlowBehaviourTests: left out then, as the Landing flow wrote no spoiler arm; since 975c31c85 (the behaviour runs) and 60bdb88e5 (the structure, once After Start's arm was the First Officer's too) the A330 is in both.
- A320FamilyTakeoffFlapsNoPlanTests: left out then, as there was no take-off flaps write; since e22f6c3a5 (every flap detent measured) the A330 is in it.
- A320FamilyLabelWordingTests' cockpit lights and CVR theory: the aircraft has no cockpit lighting scene and no CVR test control.
- The behaviour tests' LD_SPOILERS_ARM row: left out then, with no spoiler arm write; since 975c31c85 the A330 runs it. The rudder trim rows left this list with 0a55b8998, which added the reset.
- FoEngineAndGroundGuardTests' engine and IRS ticks: the two master ticks only; SC_ADIRS writes nothing, as the ADIRS are the Captain's.
- A320FamilyParityTests: it compares a Fenix side with an A32NX side, and the A330 is a copy of neither.

### Task 3's parity items

- The take-off configuration verdict: not built. The FlyByWire A32NX presses the test and ticks its lines, with no verdict; the Fenix speaks one from fresh reads of its master warning and caution, "normal" only once both read dark past its measured press-to-light time. The A330 has both lights' reads (`INI_MASTER_WARNING_ACTIVE`, lit by the engine fire test on 2026-11-28; `INI_MASTER_CAUTION_ACTIVE`, unmeasured, and lit on batteries by four cautions that have nothing to do with the take-off configuration), but nobody has measured whether the T.O CONFIG test lights either over a bad configuration, or how soon. A verdict from them could say "normal" over a bad configuration. The E/WD's own result is read only through plan 08's display windows, not started. So TX_CONFIG stays the A32NX's press-and-tick, as on every Airbus profile but the Fenix; f17233f1d pins it.
- The emergency exit lights: nothing to build. The Fenix and the A32NX arm them in Preflight and switch them off in Securing, a plain switch, and the A330 already does both (PF_EMEREXIT at Arm, SC_EMEREXIT at Off, each read back). The guard sequence is the PMDG 777's; the A330's EMER EXIT LT has no guard. f17233f1d pins it.
- The centre tank pumps (Step 6): no automation added. `CenterFuelPumpAutomation` runs only on the Boeing profiles (both PMDG jets, the iFly 737, the BlueBird 757); the Fenix and the A32NX have none. The simulator's procedures switch the centre pumps on in cockpit preparation (FUEL PUMPS: ON) and off at parking, with nothing between; the First Officer already does both. The fuel panel's only other centre-tank control, CTR XFR, is a non-normal item there. And the pumps' read is their own input event (defect 1): an automation that switches them on a read of their state would act on the last value written, not on the pumps.
- Step 7(c), the CVR test: no control (no CVR test key in the map, and no input event for one).
- Step 7(c), the cockpit lighting scene: no control. The interior lights are separate knobs, which the simulator's preliminary cockpit preparation leaves "AS REQUIRED"; the annunciator and dome steps are already the First Officer's. REVERSED on 2026-12-04 (4901df31c, the owner's ruling of 2026-12-03): the A32NX's scene is separate knobs too (`FbwA320ActionExecutor.SetCockpitLighting`), so the A330 builds one the same way. `EPU_LTSCENE`, `AS_LTSCENE`, `SD_LTSCENE` and `SC_LTSCENE` each write the four continuous knobs (`A330_INTEG_LT`, `A330_FCU_INTEG_LT`, `A330_MAIN_PNL_FLOOD_LT`, `A330_PED_FLOOD_LT`) in one group at the A32NX's levels (integral 100, 50, 100, 0; flood 50, 30, 50, 0), in the words "Panel and integral brightness: SET", with the A32NX's action lines. The annunciator, dome and compass keep their own steps; the console lights are left out. The levels are the A32NX's, which its own code calls tunable in-sim.
- Step 7(c), the rudder trim reset: control found, `A330_RUD_TRIM_RESET` (plan 04; one set of its input event resets the trim with the hydraulics on). Added by 0a55b8998: After Start's "Rudder trim: RESET" after the ground spoilers, as the Headwind A330's, completing "Rudder trim: NEUTRAL" too, as on the Fenix, the A32NX and the Headwind A330. NEUTRAL stays a line the pilot confirms. `FoWriteRoute` now gives a push key with a press value the panel's own route (one set through its input event).
- Step 7(c), the cockpit door: control found, `A330_CKPT_DOOR_LOCK` (Unlock and Lock proven, Norm unproven). Not added: the switch rests at NORM, so a step would write Lock and then NORM, an unproven position; its read is the switch, not the door, and the door's own read (`INI_COCKPIT_DOOR_OPEN`) is not registered; and the simulator's procedures never touch it. REVERSED on 2026-12-04 (4901df31c, the owner's ruling of 2026-12-03): the door's own read (`A330_CKPT_DOOR_OPEN`, 0 Closed, 1 Open, measured 2026-11-29) is registered, so `BS_COCKPITDOOR` ("Cockpit door: closed and locked", Lock = 2, then a read-only wait until the door reads Closed) and `SD_COCKPITDOOR` ("Cockpit door: unlocked", Unlock = 0) are First Officer steps, with the A32NX's lines "Cockpit door: LOCKED" and "Cockpit door: UNLOCKED". The lines and the write's read-back read the DOOR, never the switch, which is right whether or not the switch springs back to NORM by itself; no NORM is written. For the owner's sim check: after Lock and after Unlock, does the switch go back to NORM by itself?
- The engine mode lines (Step 7(d)) say the selector in the panel's own words, the map's position labels (Crank, Norm, Ign Start): a selector position is a cockpit word, said as the aircraft writes it, inside the line the Fenix and the A32NX have. Changed on 2026-12-03 (eef226cd3): the A330 says the selector as every A320-family line does, through `AirbusReadbackFormat.EngineMode` ("crank", "normal", "ignition start"); the encoding is the same (0 Crank, 1 Norm, 2 Ign Start).
- Left for Task 4: the T.O CONFIG test's master lights (press it with the flaps up, time both reads), then the Fenix's verdict; a read that follows GND CTL (found on the owner's run: `INI_GND_CTL`, below); a read-back for the FCU pushes, starting from the speed's managed read (`A330_M_SPD_MANAGED`, registered but unmeasured on the ground; the heading and the altitude have no managed read); the door (prove NORM, register the door's read, then the Headwind A330's Before Start and Shutdown steps: the steps and the door's read are done, 4901df31c, and NORM stays unproven and unwritten until the owner's sim check); and "Rudder trim: NEUTRAL" from `RUDDER_TRIM_ACTUAL_ANGLE` (registered as `A330_RUD_TRIM_POS`) once the angle a reset leaves is measured.

### The panels' names (Task 5 Step 2)

Superseded on 2026-12-03: the owner's ruling dropped this rule. The First Officer says the A32NX's words, and the panels keep the aircraft's labels (below, "The owner's ruling of 2026-12-03: the A32NX's order and words"). `IniAirbusPanelNamesTests` is retired (62bed59ab); its read-back test moved to `IniAirbusParityLinesTests`. What follows is what Task 5 did then.

- Every flow step and every action or state checklist line that acts on or reads panel controls now says each control by its panel name and each position by the panel's word (aef7a6806 the flows, ac448c4d2 the checklists; `IniAirbusPanelNamesTests`), and so do their leave-alone, skip, wait and Captain reminder lines that name one control (92f6428da). The read-back groups keep the Airbus card's words (FOA-8; d749d2a36 put back the five it had renamed). Kept with their old words, because a wording rule every Airbus profile shares finds them by those words: the masters' OFF lines (EPU_CHK_MASTERn, SD_ENGn_OFF: the FO-25 cut sweep's "engine n master: off"), the line-up cabin call (LU_CABIN: the one-cabin-call rule's "cabin"), the take-off and landing memo checks (TX_MEMO_CHECK, LD_MEMO_CHECK) and the radar and predictive windshear checks (TX_WXR_PWS_CHECK, AL_WXR_PWS_CHECK). Below, "For the owner (Task 5 Step 3): the panels' names".

## Against the simulator's procedures (Task 5)

Superseded on 2026-12-03: the owner's ruling dropped the rule that the flows follow the simulator's procedure order. The flows and checklists now run in the A32NX First Officer's order (below, "The owner's ruling of 2026-12-03: the A32NX's order and words"); `IniAirbusProcedureOrderTests` and its fixture are retired (1c1129fce), and `IniAirbusA320ParityTests` holds the order instead. The "Order" lines of this section record what Task 5 did then and are history. The "not added" lines are brought forward: each item the ruling added is moved to its "Added" line, with its commit. What stays "not added" stays so for the reasons given.

Each flow and checklist group laid against the simulator's own procedures for its phase, by control key and place only. The order was plan 04's order file, copied byte for byte to a fixture (`p06_procedure_order.json`, retired with its test, 1c1129fce). `IniAirbusProcedureOrderTests` pinned it then, one row per flow and group. The written sweep above keeps the order the steps had at 80071e81c.

How to read it:

- A place is the control's position, counted from 1, in that procedure's list of controls in the order file. It is not the simulator's item number.
- A step takes part when one of its controls is in its procedures' list: what it writes, else what its own read looks at, else the control a Captain reminder names. The reminders with a control: PF_FIRE_APU, PF_FIRE_ENG, AS_ANTIICE, ASC_RUDDER, TXC_MEMO_TOCFG and AP_ENGMODE.
- A control the joined list names twice: the step takes the first place at or after the step before it.
- Each flow's subsection covers its action group too, which keeps the flow's order. The read-back groups have their own.
- "Kept" means the Fenix A320, the FlyByWire A32NX and the Headwind A330 have the same step id, unless the line says otherwise, and the aircraft has the control.
- "Not added" means no other Airbus profile's same step acts on that control, so it is recorded only. No missing step was added.

### Electrical Power Up (ELECTRICAL_POWER_UP)

- Procedures: PRELIMPREP, then COCKPITPREP, shared with Preflight.
- Order changed (3e0e4cd39): EPU_NAVLOGO (A330_NAV_LOGO, COCKPITPREP 17) moved from before the annunciator lights to last, after EPU_DOME (A330_DOME, PRELIMPREP 20) and EPU_STBYCOMPASS (A330_STBY_COMPASS_LT, PRELIMPREP 21).
- In the procedure, done by another flow: A330_APU_FIRE_TEST and A330_XBLEED (PRELIMPREP 11, 15: Preflight); A330_APU_MASTER, A330_APU_START and A330_APU_BLEED (PRELIMPREP 12 to 14: Before Start).
- In the procedure, not in the flow, not added: A330_WX_GAIN and A330_WX_MODE (4, 5); A330_CKPT_TEMP, A330_CABIN_TEMP, A330_FWD_CARGO_TEMP and A330_BULK_TEMP (16 to 19); the console, overhead, map and reading lights (22, 23, 25 to 34, less the integral and flood lights, which are added below).
- Added by the owner's ruling of 2026-12-03: A330_EXT_B (9) as EPU_EXTPWR_B, right after external power A, each button on its own skip (ed28939c6); the integral and flood lights, as the power-up lighting scene EPU_LTSCENE (four continuous knobs at the A32NX's DayPrep levels, 4901df31c); A330_FADEC1 and A330_FADEC2 (35, 36), in Preflight as PF_FADEC_GND_PWR (below, d22b5650d).
- In the flow, not in the procedure, kept: A330_GEAR and A330_PARKBRK, read only (EPU_CHK_GEAR, EPU_CHK_PARK); A330_CPT_WIPER and A330_FO_WIPER (EPU_CHK_WIPERS, split here into EPU_CHK_WIPER_CPT and EPU_CHK_WIPERS); A330_WX_SYS (EPU_CHK_WXR); A330_ANN_LT (EPU_ANN, the others' EPU_COCKPITLT, which writes their annunciator light switch).

### Preflight (PREFLIGHT)

- Procedures: PRELIMPREP, then COCKPITPREP.
- Order changed (391ade5c2): PF_FIRE_APU (A330_APU_FIRE_TEST, PRELIMPREP 11) and PF_XBLEED (A330_XBLEED, PRELIMPREP 15) now open the flow, before PF_GNDCTL (A330_CVR_GND_CTL, COCKPITPREP 1). PF_PACKFLOW (A330_PACK_FLOW, 25) moved after PF_EMEREXIT (23), with PF_PACKS, PF_HOTAIR and PF_PRESSMODE beside it. PF_FIRE_ENG (A330_ENG_FIRE_TEST, 32) moved after the air conditioning, before PF_ALTRPTG (56). PF_ECAMDOOR (A330_ECAM_DOOR, 71) moved from before the packs to after the flight directors.
- IniAirbusParityLinesTests now pins recorder ground control as the cockpit preparation's first step, after the two preliminary ones, instead of the flow's first step.
- In the procedure, done by another flow: the masters, A330_ENG_MODE, the batteries, external power, the dome and the standby compass (Electrical Power Up); the fuel pumps (COCKPITPREP 6 to 13), A330_BEACON (15) and A330_SEAT_BELTS (21) (Before Start); A330_NAV_LOGO (17, Electrical Power Up); A330_XPDR_MODE (55, Taxi); A330_CPT_LS and A330_FO_LS (61, 62: Approach and Shutdown).
- In the procedure, not in any flow, not added: A330_EVAC_CAPT_PURS (2, never the First Officer's); A330_RWY_TURNOFF, A330_LANDING_LT and A330_NOSE_LT (18 to 20); A330_ECAM_ELDC (26); A330_ISIS_MINUS, A330_ISIS_PLUS and A330_ISIS_RST (33 to 35); A330_CLOCK_GPS (36); A330_GRAVITY_GEAR (37, never the First Officer's); the audio panels' receivers and volumes (39 to 46); A330_XPDR_SYSTEM (57; left out until the owner measures the selector in the sim, below); the loudspeakers (58, 59); A330_ISIS_BARO_STD (60, the altimeters are the Captain's); the ND modes, ranges and navaid selectors (63 to 70); A330_ECAM_PRESS and A330_ECAM_STS (72, 73).
- Added by the owner's ruling of 2026-12-03 (d22b5650d), each silent beyond "Already set" when right, with no checklist line (the A32NX has none): A330_LDG_ELEV (24) as PF_LDG_ELEV, landing elevation AUTO, a continuous knob written at 0; A330_FUEL_TRIM_MODE (30) as PF_TRIM_TANK_MODE, one press when it reads Forward; A330_TRIM_TANK_FEED (31) as PF_TRIM_TANK_FEED, guarded with an interlock, so a read-only check plus a Captain reminder naming the panel and the guard; A330_FADEC1 and A330_FADEC2 (Electrical Power Up's list, 35, 36) as PF_FADEC_GND_PWR, guarded likewise; A330_ANTISKID (38) as PF_ANTISKID; the switching panel, A330_ATT_HDG to A330_FO_EFIS_DMC (47 to 53), as one group step PF_SWITCHING_PANEL, each switch at the aircraft's own Norm position.
- In the flow, not in the procedure, kept: A330_CREW_OXY (PF_OXY; the securing procedure has it); A330_PACK1 and A330_PACK2 (PF_PACKS); A330_HOT_AIR1 and A330_HOT_AIR2 (PF_HOTAIR); A330_PRESS_MODE (PF_PRESSMODE); A330_TCAS_TRAFFIC (PF_TCASTRAFFIC); A330_CPT_FD and A330_FO_FD (PF_FDS, the others' PF_FD1 and PF_FD2).

### Cockpit Preparation Checklist (COCKPIT_PREP_CL)

- Not mapped: the simulator has no cockpit preparation checklist. Its lines stay the Airbus card's (FOA-8), as on the other Airbus profiles.

### Before Start (BEFORE_START)

- Procedures: BEFOREPUSHORSTART, BEFOREENGSTARTTOLINE, BEFOREENGINESTART, BEFOREENGSTARTBLWLINE.
- Order: already the simulator's. BS_EXTPWR_OFF (A330_EXT_A, A330_EXT_B), then BS_SEATBELTS (A330_SEAT_BELTS), then BS_BEACON (A330_BEACON).
- In the procedures, not in the flow, not added: A330_NO_SMOKING (BEFOREENGSTARTTOLINE 2; Preflight sets AUTO); A330_XPDR_MODE (BEFOREENGINESTART 1, BEFOREENGSTARTBLWLINE 2; Taxi sets AUTO).
- In the flow, not in the procedures, kept: A330_ECAM_APU (BS_ECAMAPU); A330_APU_MASTER and A330_APU_START (BS_APU_MASTER, BS_APU_START; PRELIMPREP 12, 13 start the APU); A330_APU_BLEED (BS_APUBLEED; PRELIMPREP 14); the eight fuel pumps (BS_FUELPUMPS, split here into the wing and the centre steps; COCKPITPREP 6 to 13); A330_SPD_PUSH, A330_HDG_PUSH and A330_ALT_PUSH (BS_FCUSPD, BS_FCUHDG, BS_FCUALT).

### Before Start Checklist (BEFORE_START_CL)

- Checklists: BEFOREENGSTARTTOLINE, BEFOREENGSTARTBLWLINE.
- Order: already the simulator's. BSC_BEACON reads A330_BEACON (BEFOREENGSTARTBLWLINE 1).
- In the checklists, not in the group, not added: A330_SEAT_BELTS and A330_NO_SMOKING (BEFOREENGSTARTTOLINE 1, 2); A330_XPDR_MODE (BEFOREENGSTARTBLWLINE 2).
- In the group, not in the checklists, kept: A330_PARKBRK (BSC_PARKBRK's live value); the take-off speeds (BSC_TOSPEEDS).

### Engine Start (ENGINE_START)

- Procedures: ENGINESTART, refined with AFTERENGSTART, whose first control is the selector back to NORM, the flow's last step (ES_MODE_NORM). The action group follows ENGINESTART only.
- Order, as Task 5 left it: ES_ENG2 (A330_ENG2_MASTER, ENGINESTART 3) stayed before ES_ENG1 (A330_ENG1_MASTER, 2), a constraint kept on the strength of a comment that attributed engine 2 first to an A330 checklist. Nothing supports it: the simulator's own engines start and every other Airbus First Officer start engine 1 first. Changed by 8e40e616b: the engines start 1 then 2 (`IniAirbusKeys.StartOrder`), and the start checklist's lines follow, master 1, engine 1 running, master 2, engine 2 running. The constraint and its test exemptions are gone.
- In the flow, not in the procedure, kept: A330_ECAM_ENG (ES_ECAMENG). The on-ground and engine-covers guards read no panel control.

### After Start (AFTER_START)

- Procedure: AFTERENGSTART.
- Order changed (e528bfa6e): AS_ANTIICE, the Captain's engine and wing anti-ice (A330_ENG1_ANTI_ICE, A330_ENG2_ANTI_ICE, A330_WING_ANTI_ICE, AFTERENGSTART 3 to 5), moved from after the nose light to between AS_APUBLEED_OFF (A330_APU_BLEED, 2) and AS_APUMASTER_OFF (A330_APU_MASTER, 6). AS_RUDDERTRIM (A330_RUD_TRIM_RESET, 7) and AS_ECAMSTS (A330_ECAM_STS, 8) were in place; the rudder trim reset still follows the spoilers' check.
- In the procedure, not in the flow: none.
- In the flow, not in the procedure, kept: A330_SPLR_ARM and A330_FLAPS, the Captain's, read only (the others' AS_SPOILERS_ARM, AS_FLAPS_CAPT and AS_FLAPS); A330_NOSE_LT (AS_NOSE_TAXI; TAXIOUT 1 has it); A330_ANN_LT (AS_ANN, the others' AS_COCKPITLT); A330_DOME (AS_DOME).

### After Start Checklist (AFTER_START_CL)

- Checklist: AFTERSTARTCHKLIST.
- Order: already the simulator's. ASC_ANTIICE's live anti-ice (1 to 3), then ASC_RUDDER (A330_RUD_TRIM_RESET, 4).
- In the group, with no control in the checklist, kept: ASC_ECAMSTS and ASC_PITCH.

### Taxi (TAXI)

- Procedures: TAXIOUT, BEFORETAKEOFFTOLINE.
- Order: already the simulator's. TX_CONFIG (A330_TO_CONFIG) takes BEFORETAKEOFFTOLINE 4, after TX_MEMO_CHECK's seat belts and no smoking (BEFORETAKEOFFTOLINE 2, 3), not TAXIOUT 9: the place that fits.
- In the procedures, not in the flow, not added: A330_NOSE_LT (TAXIOUT 1; After Start sets TAXI); A330_RWY_TURNOFF (TAXIOUT 2; Line-up switches it on); A330_CPT_TERR_ON_ND and A330_FO_TERR_ON_ND (6, 7); A330_CALL_FWD (8; the owner, 2026-12-03: the cabin call belongs at line-up, as on the A32NX, and LU_CABIN makes it there).
- In the flow, not in the procedures, kept: A330_AUTOBRAKE (TX_AUTOBRAKE); A330_SPLR_ARM and A330_FLAPS, read by TX_MEMO_CHECK.

### Taxi Checklist (TAXI_CL)

- Checklist: BEFORETAKEOFFTOLINE.
- Order: already the simulator's. TXC_MEMO_SIGNS (A330_SEAT_BELTS, A330_NO_SMOKING, 2, 3), then TXC_MEMO_TOCFG (A330_TO_CONFIG's result, 4).
- In the checklist, not in the group, not added: A330_XPDR_MODE (1).
- In the group, not in the checklist, kept: A330_WX_SYS and A330_WX_PWS (TXC_WXR); A330_ENG_MODE (TXC_ENGMODE's live value); A330_AUTOBRAKE (TXC_MEMO_AUTOBRK); A330_SPLR_ARM (TXC_MEMO_SPLRS); A330_FLAPS (TXC_FLAPS, TXC_MEMO_FLAPS).

### Line-up (LINEUP)

- Procedures: RUNWAYLINEUP, BEFORETAKEOFFBLWLINE, and TAKEOFF, whose nose, runway turn-off and landing lights are the ones this flow switches on.
- Order changed (fe6520625): LU_STROBE (A330_STROBE, RUNWAYLINEUP 1) moved before LU_TCAS (A330_TCAS_MODE, 2); LU_NOSE_TO (A330_NOSE_LT, TAKEOFF 1) moved before LU_TURNOFF (A330_RWY_TURNOFF, TAKEOFF 2); LU_LANDING_LT (TAKEOFF 3) stays after them. LU_CABIN stays first, LU_CLEARANCE last.
- A320FamilyTaxiAndRunwayEntryFlowTests pinned this order for all four Airbus profiles: only the iniBuilds A330's row changed, to the simulator's order.
- In the procedures, not in the flow, not added: A330_ENG_MODE (RUNWAYLINEUP 3, BEFORETAKEOFFBLWLINE 2); A330_PACK1 and A330_PACK2 (RUNWAYLINEUP 4, 5, BEFORETAKEOFFBLWLINE 3, 4, TAKEOFF 5, 6; After Takeoff switches them on); A330_CLOCK_CHR (TAKEOFF 4); A330_WING_LT and A330_NAV_LOGO (TAKEOFF 7, 8).
- In the flow, not in the procedures, kept: A330_CALL_ALL (LU_CABIN).

### Line-up Checklist (LINEUP_CL)

- Checklist: BEFORETAKEOFFBLWLINE.
- Order: already the simulator's. LUC_TCAS (1), then LUC_PACKS' live packs (3, 4).
- In the checklist, not in the group, not added: A330_ENG_MODE (2).

### After Takeoff (AFTER_TAKEOFF)

- Procedures: AFTERTAKEOFF, CLIMBTOLINE, CLIMB, CLIMBBLWLINE, FL100CLIMB. The flow acts on none of their controls, so nothing is ordered.
- Not TAKEOFF: the flow's packs and turn-off lights are TAKEOFF's (5, 6 and 2), and TAKEOFF names each control once. That one place cannot order the lights' OFF after take-off against their ON at line-up, so TAKEOFF stays with Line-up.
- In the procedures, not in the flow, not added: A330_APU_BLEED, A330_APU_MASTER, A330_ENG_MODE, A330_TCAS_MODE and the engine and wing anti-ice (AFTERTAKEOFF 1 to 7); A330_ISIS_BARO_STD and the engine anti-ice (CLIMB 1 to 3; the altimeters are the Captain's); A330_LANDING_LT and A330_SEAT_BELTS (FL100CLIMB 1, 2; the phase monitor's 10,000 ft lights and the seat belt automation do both); the ND filter keys (FL100CLIMB 3 to 12).
- In the flow, not in the procedures, kept: A330_SPLR_ARM, read only (AT_SPOILERS_DISARM); A330_PACK1 and A330_PACK2 (AT_PACKS); A330_RWY_TURNOFF (AT_TURNOFF_OFF); the gear, read last (AT_GEAR_UP_CHECK, FO-13).

### Descent (DESCENT)

- Procedures: DESCENTPREP, DESCENT. Nothing is ordered.
- In the procedures, not in the flow, not added: A330_CPT_TERR_ON_ND, A330_FO_TERR_ON_ND, A330_WX_TILT, A330_WX_GAIN and the engine and wing anti-ice (DESCENTPREP 1 to 7).
- In the flow, not in the procedures, kept: A330_SEAT_BELTS (DC_SEATBELTS; FL100DESCENT 2 and APPROACH 1 have it).

### Approach (APPROACH)

- Procedures: FL100DESCENT, refined in because the LS go on there as in this flow, then APPROACH, INITIALAPPROACH, FINALAPPROACH. ILSAPPROACH, RNAVAPPROACH and NONPRECSNAPPROACH act only on the autopilot disconnects and the flight directors: not mapped.
- Order: already the simulator's. AP_LS (A330_CPT_LS, A330_FO_LS, FL100DESCENT 5, 6), then AP_SEATBELTS (APPROACH 1, the place that fits), then the Captain's AP_ENGMODE (A330_ENG_MODE, APPROACH 2).
- In the procedures, not in the flow, not added: A330_LANDING_LT (FL100DESCENT 1; the phase monitor's 10,000 ft lights); A330_CPT_ND_CSTR and A330_FO_ND_CSTR (FL100DESCENT 3, 4); A330_WX_TILT and A330_WX_GAIN (INITIALAPPROACH 1, 2); A330_TCAS_MODE and A330_NOSE_LT (FINALAPPROACH 1, 2; Line-up and the phase monitor's 10,000 ft lights do them).
- Added by the owner's ruling of 2026-12-03 (6430fcd55): A330_RWY_TURNOFF and A330_WING_ANTI_ICE (FINALAPPROACH 3, 4) as AP_TURNOFF, runway turn-off lights ON, and AP_WING_ANTIICE_OFF, wing anti-ice OFF (a write, not a reminder), each after the Captain's AP_ENGMODE reminder and skipped when already set, with no checklist line. Each has its line since the owner's ruling of 2026-12-04 (below, "The owner's flight of 2026-12-04").
- In the flow, not in the procedures, kept: A330_CALL_ALL (AP_CABIN).

### Approach Checklist (APPROACH_CL)

- Procedure: APPROACH.
- Order: already the simulator's. APC_SEATBELTS (1), then APC_ENGMODE's live selector (2).
- In the group, not in the procedure, kept: the altimeter (APC_BARO's live value); A330_AUTOBRAKE (APC_AUTOBRAKE's live value).

### Landing (LANDING) and the Landing Checklist (LANDING_CL)

- Procedure: LANDING, which names no control. Nothing is ordered or missing.
- In the flow and the groups, kept: the spoiler arm, the landing memo and the gear, read only (LD_SPOILERS_ARM, LD_MEMO_CHECK, LD_GEAR_DOWN_CHECK last, FO-13; the LDC_ lines).

### After Landing (AFTER_LANDING)

- Procedure: AFTERLANDINGPROC.
- Order changed (5b23cdfb1): AL_LANDING_OFF (A330_LANDING_LT, 1), AL_STROBE_AUTO (A330_STROBE, 2) and AL_NOSE_TAXI (A330_NOSE_LT, 3) moved before AL_WXR_OFF (A330_WX_SYS, 6), AL_PWS_OFF (A330_WX_PWS, 7) and AL_WXR_PWS_CHECK. The APU (A330_APU_MASTER, A330_APU_START, 11, 12) and AL_ANTIICE_OFF (13 to 15) were already after them. The Fenix, the A32NX and the Headwind A330 keep the radar first; this aircraft follows its own procedure (the plan's Global Constraint).
- In the procedure, not in the flow, not added: A330_WING_LT and A330_NAV_LOGO (4, 5); A330_TCAS_MODE and A330_XPDR_MODE (9, 10; Shutdown sets both to STANDBY); A330_BRAKE_FAN (16).
- Added by the owner's ruling of 2026-12-03 (6430fcd55): A330_ENG_MODE (8) as AL_MODE_NORM, the start selector back to NORM, after AL_NOSE_TAXI and before the APU steps, skipped when it already reads Norm, with no checklist line; the Approach reminder AP_ENGMODE ("as required") stays.
- In the flow, not in the procedure, kept: A330_SPLR_ARM and A330_FLAPS, the Captain's, read only (the others' AL_SPOILERS and AL_FLAPS_UP).

### After Landing Checklist (AFTER_LANDING_CL)

- Checklist: AFTERLANDINGCHKLIST.
- Order: already the simulator's. ALC_WXR reads A330_WX_SYS and A330_WX_PWS (3, 4).
- In the checklist, not in the group, not added: A330_APU_MASTER and A330_APU_START (1, 2; the After Landing flow starts the APU).

### Shutdown (SHUTDOWN)

- Procedure: PARKINGPROC.
- Order changed (eab686206): after SD_ENGINES_OFF, SD_SEATBELTS_OFF (A330_SEAT_BELTS, 7), SD_BEACON_OFF (A330_BEACON, 8), SD_WING_LT_OFF (A330_WING_LT, 9) and the fuel pumps (11 to 18) moved before SD_XPDR_STBY (A330_XPDR_MODE, 19). SD_TCAS_STBY and SD_LS_OFF stay with the transponder. The on-ground guard, the parking brake check, SD_APUBLEED_ON (4), the power source wait and the masters (5, 6) kept their places.
- In the procedure, not in the flow, not added: the engine and wing anti-ice (1 to 3; After Landing switches them off); A330_NAV_LOGO (10).
- In the flow, not in the procedure, kept: A330_PARKBRK, read only (SD_PARKBRAKE); A330_TCAS_MODE (SD_TCAS_STBY); A330_CPT_LS and A330_FO_LS (SD_LS_OFF, the others' SD_LS1 and SD_LS2); A330_NOSE_LT (SD_NOSE_OFF) and A330_RWY_TURNOFF (SD_TURNOFF_OFF), both in PARKINGCHKLIST (11, 9); A330_ANN_LT (SD_ANN, the others' SD_COCKPITLT); A330_DOME (SD_DOME); A330_ECAM_DOOR (SD_ECAMDOOR).

### Parking Checklist (PARKING_CL)

- Checklist: PARKINGCHKLIST.
- Order: already the simulator's. PKC_WINGLT (7), then PKC_FUELPUMPS (12 to 17).
- In the checklist, not in the group, not added: A330_APU_BLEED (1); the masters (2, 3; PKC_ENGINES reads the engines stopped, not the masters); A330_SEAT_BELTS (4); A330_STROBE and A330_BEACON (5, 6); A330_NAV_LOGO, A330_RWY_TURNOFF, A330_LANDING_LT and A330_NOSE_LT (8 to 11); A330_XPDR_MODE (20).
- In the group, not in the checklist, kept: A330_PARKBRK (PKC_PARKBRK's live value).

### Securing (SECURE)

- Procedure: SECUREAIRCRAFTPROC.
- Order changed (81338f235): behind the guards, SC_OXY (A330_CREW_OXY, 1) moved before the ADIRS (SC_ADIRS_CAPT and SC_ADIRS_CHECK, A330_IRS1_MODE to A330_IRS3_MODE, 2 to 4). SC_APUBLEED (12) and SC_APUMASTER (15) moved before SC_EMEREXIT (A330_EMER_EXIT_LT, 16) and SC_NOSMOKE (A330_NO_SMOKING, 18), which now come after external power and before the batteries (19 to 21).
- Order kept (constraint): SC_EXTPWR_OFF (A330_EXT_A, A330_EXT_B, 13, 14) stays after SC_APUMASTER (15) and the APU flap wait (FOA-10: the flap needs APU or external power to close). Exempt in the test, flow and group; the test also checks the exemption is still needed.
- In the procedure, not in the flow, not added: A330_BEACON, A330_WING_LT, A330_RWY_TURNOFF, A330_LANDING_LT and A330_NOSE_LT (5 to 11, less the strobe and nav and logo lights, which are added below); A330_SEAT_BELTS (17). Shutdown switches the beacon, the wing, nose and turn-off lights and the seat belts off.
- Added by the owner's ruling of 2026-12-03 (6430fcd55): A330_STROBE and A330_NAV_LOGO (the exterior lights) as SC_STROBE_OFF and SC_NAVLOGO_OFF, in that order after SC_NOSMOKE and before SC_APUBLEED, each skipped when already Off, with no checklist line. Their Off positions (strobe 2, nav and logo 2) are on `AwaitingProof`. Shutdown leaves them on, as the parking procedure says "other exterior lights as required".
- In the flow, not in the procedure, kept: A330_DOME (SC_DOME); A330_STBY_COMPASS_LT (SC_STBYCOMPASS: the A32NX and the Headwind A330 have it, the Fenix does not).

### Securing Checklist (SECURING_CL)

- Checklist: SECUREAIRCRAFTCHKLIST.
- Order: already the simulator's. SCC_OXY (4), SCC_EMEREXIT (6), then SCC_BAT (9 to 11).
- In the checklist, not in the group, not added: A330_IRS1_MODE to A330_IRS3_MODE (1 to 3; the Securing group's SC_ADIRS reads them); A330_APU_BLEED (5); A330_SEAT_BELTS and A330_NO_SMOKING (7, 8).

### Procedures no flow follows

- CRUISE (the radar tilt only), GOAROUND, ILSAPPROACH, RNAVAPPROACH and NONPRECSNAPPROACH (the autopilot disconnects and the flight directors only): there is no flow for them.

### For the owner (Step 3)

- The steps kept because the other Airbus profiles have them are the "kept" lines above.
- Two orders stayed against the simulator's then: engine 2 starts first (wrong: 8e40e616b starts engine 1 first), and external power goes after the APU flap (still kept: FOA-10).
- Where the A330 then differed in order from the Fenix, the A32NX and the Headwind A330 (Electrical Power Up, Preflight, After Start, Line-up, After Landing, Shutdown, Securing), it followed its own procedure. The owner's ruling of 2026-12-03 ended that: every flow follows the A32NX's order.

### For the owner (Task 5 Step 3): the panels' names

Superseded on 2026-12-03: the owner ruled that the First Officer says the A32NX's words, not the panels' (62bed59ab); none of the lines below is said any more. Kept as the record of what was asked.

The First Officer then said the panels' names (Task 5 Step 2, above). Lines that sound odd as spoken now, each with the panel control it comes from; the map is plan 04's and stays as it is:

- "TCAS Mode: AUTO" and "TCAS Mode: STANDBY": the transponder mode selector, A330_XPDR_MODE, whose row is "TCAS Mode", beside the TCAS selector's "TCAS Mode Selector: TA/RA" (A330_TCAS_MODE).
- "Engine 2 Master Cutoff: ON", and "Engine 2 Master Cutoff stays ON" in the start wait: the engine masters, A330_ENG1_MASTER and A330_ENG2_MASTER, rows "Engine n Master Cutoff" with On and Off, so ON is the master open. The final review's warning: "Master Cutoff: ON" can be heard as "fuel cut off", the opposite of what it means, and this is a control where a misheard word matters. Ruled 2026-12-01 (the owner, after a flight: the engine start's words were confusing): every master line says the Fenix's "Engine n master", and the start's wait is the Fenix's "Engine n starting — waiting for the engine to stabilize" (below, "The owner's flight").
- "Mode Select: AUTO": the pressurization mode push-button, A330_PRESS_MODE.
- "CTL Toggle: OFF", and "CTL Toggle: ON, Dome Lights: BRIGHT": the dome light switch, A330_DOME, with the dome brightness, A330_STORM_LT (row "Dome Lights").
- "Nav Logo Lights: 1": A330_NAV_LOGO, whose positions are "2", "1" and "Off".
- "WX System: 1": the weather radar system, A330_WX_SYS, whose positions are "1", "Off" and "2".
- "TCAS Altitude: ON": altitude reporting, A330_XPDR_ALT_RPTG.
- "Trim Reset": the rudder trim's reset key, A330_RUD_TRIM_RESET, row "Trim Reset". Said alone in After Start, it does not say which trim.
- "Ground CTL: ON": recorder ground control, A330_CVR_GND_CTL, row "Ground CTL". It does not say it is the recorders'.
- "Ground spoilers: DISARMED" after take-off and landing (AT_SPOILERS_DISARM, AL_SPOILERS), where the Fenix says "Ground spoilers: DISARM": the panel's word for A330_SPLR_ARM's position, "Disarmed" (2026-11-30).

Mismatches kept, each with its reason:

- The masters (until 2026-12-01; every master line now says "Engine n master", above): the ON lines (ES_ENGn) and the start and shutdown skip, wait and leave-alone lines said "Engine n Master Cutoff", while the OFF lines (EPU_CHK_MASTERn, SD_ENGn_OFF) kept "Engine n master: OFF". `FoCutGuardSweepTests` finds every profile's engine cut by "engine n master: off" in its label; the panel's words would drop these cuts from the FO-25 sweep unseen. A wider pattern there would let them follow.
- The cabin calls: LU_CABIN keeps "Advise the cabin crew for takeoff (call all)", because every Airbus profile's one cabin call at line-up is found by the word "cabin" (`A320FamilyTaxiAndRunwayEntryFlowTests`); AP_CABIN says the panel's "Call All".
- The read-back groups keep the Airbus card's words (FOA-8), so a read-back line can differ from its flow step: "Beacon: ON" after "Beacon Lights: ON", "Seat belts: ON" after "Seatbelt Lights: ON", "TCAS: TA/RA" after "TCAS Mode Selector: TA/RA", "Oxygen: OFF" after "Oxygen Crew: OFF".

## Rulings and deviations (2026-11-30)

The decisions Claude took while building plan 06, and where the result differs from the plan's text. Each says why, and what it costs if it is wrong. The owner may reverse any of them.

### Writes and what proves them

- Unproven positions stay the First Officer's. Plan 04 closed with many positions the First Officer writes still unproven in the map: the batteries, external power, the APU, five wing pumps, most lights and more. They stay First Officer writes, each listed with its reason in `AwaitingProof` (77 pairs) for Task 4 to prove, and any new write to an unproven position fails `An_fo_write_to_an_unproven_position_fails`. Why: turning them all into Captain reminders would leave the First Officer almost nothing, and the First Officer already wrote them before this plan. If wrong: a position the map names wrongly could move a switch the wrong way and still read done, as before this plan, until Task 4 runs. The owner may reverse this one in particular.
- The ground spoilers and the flaps. Until Task 4 both stayed the Captain's, behind `SpoilerArmWriteMeasured` and `FlapWriteMeasured`, false (the plan's Global Constraints). Measured 2026-11-30 (Task 4, below: the arm, the disarm and every flap detent): the spoiler flag is gone, and the arms in After Start and Landing, the disarms after take-off and landing, After Start's take-off flaps from the plan and After Landing's flaps up are the First Officer's, read back, as the Fenix's; `FlapWriteMeasured` is true, with `IniAirbusFoTests`' `_FLAPS` and `DoesNotContain(Flaps)` changed together, and the proof gate lists the measured writes.
- A send ticks the line; an echo already right is the Captain's. The centre tank pumps, altitude reporting and the first officer's wiper read only the last value written to them, their echo (recorder ground control did too, until 58031595e read it on `INI_GND_CTL`). When the echo differs from the position wanted, the First Officer sends, says "sent, not confirmed", and the flow ticks the line. When the echo already shows it, the panel would send nothing, so nothing is sent and the Captain is asked to check it, for example "Captain action required: Check Center L and R ON"; the line stays open. Nothing is ever forced. Why: if these switches toggle, a forced send would flip one that is right. If wrong: a hand tick on those lines until Task 4 or the display windows of plans 08 and 09 give a real read.
- One centre pump's echo right and the other's not: the flow hands the whole centre step to the Captain and sends neither; a hand tick sends the one that differs and names the other for the Captain. Pinned as it is today. If wrong: the Captain checks one pump more than needed.
- Read-back windows. The First Officer reads each write back itself, never through the shared flow's 2.6 s check: 4 s for a switch, because the batteries from cold, the slowest switch plan 04 measured, settle in 2.1 to 2.3 s; 5 s for the engine masters and the start selector, provisional until Task 4 measures them; since 2026-12-04, 10 s for the cockpit door's own read, which moves after its switch (provisional until the owner's door check; "Decisions taken while building", below). Why: the shared check stopped starts that may only have settled late. If wrong: a failure is reported a second or two later than it could be.
- The STS page. Until Task 4 its press was said "sent", never read back, since the map names no page number for STS, and left alone while the page read 14, unproven. Measured 2026-11-30: STS shows page 14. Its press is now read back by that measured page (a constant, `IniAirbusKeys.EcamStatusPage`, used only where the map is silent; the map is plan 04's and stays as it is), still left alone while 14 shows, and its checklist line reads the page, as the ENG, APU and DOOR presses read the map's own number.
- Lines whose real check is a display say "sent". The FUEL page and the ND would confirm the echo-read switches, but those windows are plans 08 and 09. If wrong: a weaker check until then.
- A momentary key (APU START, T.O CONFIG, CALL ALL, the rudder trim reset) is the step itself, as on every Airbus profile; its result is read elsewhere (the APU's AVAIL wait, the memo).
- After Start and After Landing write only on the ground (8bc6f708f): their ground guard and the airborne leave-alones on the arm, take-off flaps, disarm and flaps up lines are an A330 difference from the Fenix, on purpose, since these writes now move real controls. Why: started in flight, After Landing would disarm the spoilers and raise the flaps. If wrong: a flow run late in the air stops at its guard. Also seen on the Fenix, the A32NX and the Headwind A330, for their own work.

### The automatic flaps (spec D6)

- The speeds are FCPC_F_SPEED, FCPC_S_SPEED and FMGEC_GD_SPD, not the plan's INI_F_SPEED, INI_S_SPEED and INI_GREENDOT_SPEED. Why: plan 04's evidence found the INI ones absent from the aircraft's list at load and reading 0, while these read 147, 173 and 209 knots on the ground, the MCDU's F, S and O. Whether they are live in flight is unmeasured: plan 11's flight. If wrong: the schedule would act on the wrong speeds, but it stays off until then. Since 2026-11-30 that is a gate of its own, `FlapSpeedsMeasured` (false), beside the lever's `FlapWriteMeasured` (true): the manager moves the lever only with the setting on and both true. Every detent the schedule writes is measured (the same day).
- No VFE next read. The schedule extends only once it reads VFE next, as the FlyByWire managers do, and nothing reads it on this aircraft yet (plan 10 finds it). So the approach never extends the flaps, even with both gates on. If wrong: no automatic extension.
- CONF 3 is unread, so a landing is taken as FULL, as on the FlyByWire A32NX. A CONF 3 approach leaves the landing memo's flaps line for the pilot's tick.
- "Auto-manage flaps" is stored and ignored on this aircraft, not hidden: there is no way to hide it for one aircraft without a shared change, handed to plan 12. The global settings label leaves the A330 out. If wrong: a setting that does nothing here.

### What is said

- Over an extended speed brake, the Landing flow says only the shared "Speed brake extended, ground spoilers not armed. Left as it is.", as the Fenix's does, since the arm became the First Officer's (2026-11-30). Before, with the Captain's reminder and its read-only check, a second line followed ("Ground spoilers not checked while the speed brake is extended."), and the silent skip it called for was handed to plan 12; the Landing flow no longer needs it.
- "Sent, not confirmed" is a write's result, so it is said whatever "Speak flow progress" is (FO-26), in a flow and on a hand tick alike. It and the group sentence, for example "Battery 2 not set; the others went through.", are the A330's own: the Fenix and the FlyByWire A32NX have neither.
- A Captain check (an echo already right) is spoken in a Captain reminder's words but is not shown in the window's Captain action box, because it goes through the flow's leave-alone path. A hand tick's check names the position too.
- The engine covers stop says "Engine Start flow stopped. Unable to complete: Engine covers: OFF", the wording every First Officer guard uses, not the plan's "Engine covers are on". Why: the plan's words need a shared stop text. The stop comes only on a definite "covers on" read; an unread cover lets the start go on, because covers only slow a start, so this is no cut guard under FO-25. If wrong: a slow start when the read is missing.
- The gear. The 20 s gear wait's timeout says the step's own label, not which gear is not down: naming it needs a shared timeout-text hook, handed to plan 12. The Landing Checklist's gear line names it as its live value, for example "Left main gear not down", and says "Three green" when all three are down. Both are the A330's own.
- As of 2026-11-30, the read-backs kept the Airbus card's words (FOA-8) over the plan's rule that an item says its control's panel name; that rule held for the flow steps and the action and state lines, and the lines that sounded odd were listed for the owner above. The owner's ruling of 2026-12-03 dropped the panel-name rule: the First Officer now says the A32NX's words everywhere, and only the read-backs still keep the Airbus card's words (FOA-8).
- The engine mode lines said the selector's positions in the panel's own words (Crank, Norm, Ign Start) then; since eef226cd3 they say "crank", "normal" and "ignition start", as every A320-family line does (the owner's ruling of 2026-12-03).

### Order

- One order is kept against the A32NX's, one other was kept against the simulator's: external power goes off after the APU flap, because the flap needs APU or external power to close (FOA-10), which the A32NX's Securing does too. The other, engine 2 starting first, rested on a wrong attribution and went (8e40e616b).
- The second master waits for the first engine to read running (its ENGINE_n_AVAIL), not the 3 s settled reading, which fills only while the flow polls it; the flow already waits for that before the second master.
- (Retired with the procedure-order test, 1c1129fce.) Six Captain reminders took their place from the control they name (`ReminderControls` in `IniAirbusProcedureOrderTests`): the APU and engine fire tests, the After Start anti-ice, the rudder trim, the T.O config result and the approach engine mode. It moved the two fire tests and the anti-ice. For the owner to veto. Four since b55250f2e: the fire tests became First Officer steps, each placed by the key it presses, in the same places.
- A step the simulator's procedure has and the flow lacks is recorded by control and place, never added with a guessed position, because the order file holds controls, not positions. If wrong: fewer steps until the owner rules with the simulator's words.
- The cockpit door stayed the Captain's then: no First Officer step was added. Its read was the switch, not the door, the switch's NORM is unproven, and the simulator's procedures never touch it. Reversed on 2026-12-04 (4901df31c): the door's own read is registered and the A32NX's two door steps are the First Officer's.

### Tests and scope

- The A330 joined the shared read-back behaviour tests through hooks added to their shared test base class, additive and with defaults, so the other aircraft's rows are unchanged.
- The shared First Officer files (the flow and checklist managers and the step model) are not plan 06's. A fix that needs them goes to plan 12: the gear timeout's words and hiding "Auto-manage flaps" for one aircraft (the silent skip is no longer needed: the Landing arm is the First Officer's since 2026-11-30).
- Plan 04 had already made the toggling buttons toggles; plan 06 only makes a group write the keys whose own read differs. A button still toggling unmarked goes to plan 12.

### Known and left open

- Stop during a read-back: the executor's read-back wait does not watch the flow's Stop, so a Stop can hold the next write up to 4 or 5 s (up to 10 s during the cockpit door's read-back, since 2026-12-04).
- The executor's refused-write flag is shared with the panels' own presses; both run on the user interface thread, so they cannot race.
- The read-registration test does not list the speed brake read (`IniAirbusKeys.SpeedBrake`). The definition routes the spoiler arm and the flap lever; until 2026-11-30 the flags alone kept the First Officer from writing them, and now only the flap schedule's two gates hold the schedule back.

### How the work ran

- Built on the A330 branch's tip, which holds plan 04's landed work. Pushed to the shared branch at the owner's word on 2026-11-30.
- Task 4 (the writes measured in the sim) and Task 6's run need the owner and the simulator; everything else was done in code first, each change test-first.

### For Task 6's in-sim checks

- Securing: the dome and standby compass steps now come after the batteries go off, and each is read back. Confirm their reads still move on a dark aircraft; if they do not, those two steps say "Skipping" there.
- After Start's spoiler arm over an extended speed brake: it has no leave-alone, as the Fenix's and the A32NX's After Start arms have none (only the Landing arm's, FOA-11). Confirm what the arm does to an extended speed brake lever on the ground.
- After Takeoff's disarm in flight: the disarm was measured on the ground only (2026-11-30). Confirm it lands and reads back in the air.

## Measured on 2026-11-30 (Task 4, on the ground)

MSFS 2024 1.9.24.0, A330-200 VIP (GE), parked, parking brake set, engines off, APU running, external power off, engine covers on, hydraulic pressure 0. MSFSBA was closed. The owner gave the go-ahead for four writes: the ground spoilers armed then disarmed, the flap lever to 1 then 0, the status key then the door key, the FCU speed knob pushed then pulled. Claude made each write and put each back.

### Method

- Each write was sent as BA's own route sends it: the calculator line the definition's `Write` builds, a sequence number times 0 and then the line itself (`n 0 * (>K:SPOILERS_ARM_ON)`), through the simulator-link MCP's calculator path. For these controls BA's route is that calculator line, so the measurement is of the First Officer's own write.
- Each L:var was read from a dump of every L:var (FSUIPC's WAPI, as on 2026-11-28), about 2 s after the write, and diffed against the dump before. The MCP's calculator reads of the aircraft's L:vars are not trusted (plan 04's read trap). The flap lever was read from the simulator's own `FLAPS HANDLE INDEX`.

### What each write did

- Ground spoilers, through BA's route: the arm set `INI_SPOILERS_ARMED` to 1 and `INI_SPDBRK_POS` to 0 within 2 s; the disarm set them back to 0 and 1 within 2 s. The speed brake lever (`INI_SPOILERS_HANDLE_POSITION`) stayed 0 throughout, and the simulator's own `SPOILERS ARMED` stayed 0.
- A trap, found on the way: a disarm sent with nothing before it on the calculator's stack (`(>K:SPOILERS_ARM_OFF)` alone) did not disarm, and neither did `0 (>K:SPOILERS_ARM_SET)`, `(>K:SPOILERS_ARM_TOGGLE)`, `0 (>K:SPOILERS_SET)` or `(>K:SPOILERS_OFF)`. The same disarm with a 0 before it (`0 (>K:SPOILERS_ARM_OFF)`) did, at once. BA's `Write` always puts a 0 there, so BA's disarm works; a calculator line written by hand for this aircraft's disarm needs the 0. The bare arm (`(>K:SPOILERS_ARM_ON)`) did arm.
- Flap lever, through BA's route (`n 0 * 4096 (>K:FLAPS_SET)`): `FLAPS HANDLE INDEX` read 1 (handle 25 percent) at once and after 2 s; `0` put it back to 0 within 2 s. The flap surfaces stayed at 0 percent, as they must with no hydraulic pressure: this measures the lever, which is what the First Officer writes and reads.
- Flap lever, the other detents (the same evening, about 22:28, with the owner's go-ahead, in the same conditions and through the same line, `n 0 * <axis> (>K:FLAPS_SET)`): 8192 set `FLAPS HANDLE INDEX` to 2 (handle 50 percent), 12287 to 3 (75 percent) and 16383 to 4 (100 percent), each read after 2 s; 0 put it back to 0. The surfaces stayed at 0 percent (no hydraulics). So every detent, 0 to 4, is measured.
- Status key (`AIRLINER_ECAM_STS` pushed and released): `INI_ECAM_ACTIVE_PAGE` went from 11 (door) to 14, so the status page is 14, now measured. `ECAM_CURRENT_STATUS` went 0 to 1. A door key press brought the page back to 11 with `ECAM_CURRENT_STATUS` still 1; a second door press returned the display to automatic (page 11, `ECAM_CURRENT_STATUS` 0). Only `INI_ECAM_PREVIOUS_PAGE` was left different (1 before, 14 after), a history value.
- FCU speed knob push (`n 0 * 1 (>L:INI_FCU_MANAGED_SPEED_BUTTON)`, BA's press): nothing moved. `INI_SPEED_MANAGED`, `INI_FCU_SPD_DOT`, `INI_FCU_SPD_DASHED`, `INI_managed_speed` and the press flag itself read 0 before and after; `INI_V2` read 0 (no take-off speeds entered). On the ground before the take-off data is in, a managed-speed push has nothing to manage, so the First Officer's push stays "sent". The pull was not sent: nothing had changed to put back.

### What changed in the code (Task 4 Step 2)

Each change test-first, one commit each:

- 975c31c85, the Landing flow re-arms the ground spoilers, as the Fenix's: `SpoilerArmWriteMeasured` and its Captain branch are gone; `LD_SPOILERS_ARM` writes the arm, read back, links `LDC_MEMO_SPLRS`, and leaves an extended speed brake alone; the proof gate lists the measured own-control writes (the arm and disarm, the lever at 1 and 0).
- cc548dd53, the First Officer disarms the ground spoilers after take-off and landing: `AT_SPOILERS_DISARM` and `AL_SPOILERS` (the Fenix's ids; After Landing's line was `AL_SPOILERS_DISARM`) replace the Captain reminder and read-only check pairs, and their lines disarm on a tick.
- a299a56ce, the automatic flaps wait on the in-flight speeds too: a second gate, `FlapSpeedsMeasured` (false, plan 11), beside the lever's; committed before the lever's flag turned on, so the schedule was never on in between.
- cc2c803e4, the flap lever is the First Officer's, After Landing flaps up: `FlapWriteMeasured` is true; `AL_FLAPS_UP` writes the lever up, read back; the lever is a write key (`IniAirbusFoTests`' `_FLAPS` changed with its `DoesNotContain(Flaps)`).
- 0e9d1fc45, the status page press reads page 14 back: STS is read back by its measured page, a constant used only where the map names none, and its After Start line reads the page.
- 0aeac305a, the comments: the FCU speed push keeps "sent", with this measurement; the schedule's detents then unmeasured were named.
- 60bdb88e5, After Start arms the ground spoilers, as the Fenix's: `AS_SPOILERS_ARM` writes the arm, read back, with no leave-alone (theirs has none), replacing the Captain reminder and read-only check; the A330 joins `A320FamilyLandingFlowTests`.
- e22f6c3a5, the take-off flaps from the plan, as the Fenix's: `AS_FLAPS` takes the SimBrief plan's take-off flaps (1, 2 or 3, the lever's index), read back on the lever, skips silently with no plan (FO-20), and "Flaps: set for takeoff" follows unless the lever reads a take-off position; the A330 joins `A320FamilyTakeoffFlapsNoPlanTests`; the proof gate lists the lever at 2, 3 and 4.
- 8bc6f708f, After Start and After Landing write only on the ground: each opens with the A330's ground guard (`AS_ON_GROUND`, `AL_ON_GROUND`: stock SIM ON GROUND, read only, Stop, unread fails), and the arm, take-off flaps, disarm and flaps up lines are left alone off the ground. An A330 difference from the Fenix, on purpose: these writes now move real controls (started in flight, After Landing would disarm the spoilers and raise the flaps). Also seen on the Fenix, the A32NX and the Headwind A330, for their own work.

Left as they were, with why:

- The parking brake, the IRS, the fire tests and the APU were not measured in this session: their steps and comments are as they were. The fire tests were measured later that evening (below).

### Measured during the owner's run (2026-11-30, evening)

About 23:50, on the ground with the aircraft powered, while the owner flew the First Officer with the current build. The owner asked why recorder ground control was said "sent, not confirmed", why altitude reporting was a Captain check, and whether the fire tests work, and gave the go-ahead for these writes. Each was sent through BA's own write form for the control and put back; the L:vars were read as in the method above (a dump of every L:var, diffed against the one before).

- Recorder ground control (`A330_CVR_GND_CTL`; input event `AIRLINER_GND_CTL`, set by value, 0 Auto, 1 On): its real state is the L:var `INI_GND_CTL`. It followed the switch both ways within 2 s (1 to 0 on Auto, 0 to 1 on On) with nothing else changing, and it also went 0 to 1 when the First Officer's own Preflight step sent On through BA's route.
- Altitude reporting (`A330_XPDR_ALT_RPTG`; input event `AIRLINER_TCAS_ALT`): `INI_TCAS_ALT_STATE` did not follow it. It stayed 1 with the switch's input at 0. The transponder was in standby, so `TRANSPONDER STATE` could not show it either. No proof yet.
- Engine fire test (`A330_ENG_FIRE_TEST`, a push key, `AIRLINER_ENGINE_FIRE_TEST`): `_Push` held set `INI_ENG_FIRE_TEST` and `INI_MASTER_WARNING_ACTIVE` to 1 and switched the ECAM to the ENG page; `_Release` cleared all of it. Only `INI_ECAM_PREVIOUS_PAGE` kept a history value. `INI_ENG1_FIRE_TEST` and `INI_ENG2_FIRE_TEST` stayed 0: this aircraft has one engine fire test key.
- APU fire test (`A330_APU_FIRE_TEST`, a push key, `AIRLINER_APU_AGENT_TEST`): `_Push` held set `INI_APU_FIRE_TEST`, `INI_APU_SQUIB` and the master warning to 1 and switched the ECAM to the APU page; `_Release` cleared all of it.

What changed in the code, test-first, one commit each:

- 58031595e, recorder ground control is read back on `INI_GND_CTL`. `INI_GND_CTL` is a First Officer read (OnRequest, silent, polled by the window) and the A330's read of the switch (`IniAirbusKeys.StateReads`), so the switch left `EchoReads`. `PF_GNDCTL` is a normal read-back step: already set when `INI_GND_CTL` reads 1, done once it reads 1 after the write, failed ("Skipping") if it never does; its line ticks from it. If the switch's own input event already reads On while `INI_GND_CTL` reads Auto, the panel sends nothing and the step fails, never done from that echo. The proof gate accepts the write as measured by plan 06 (`MeasuredMapWrites`, dated); the generated map is unchanged.
- b55250f2e, the First Officer does the APU and engine fire tests, as the Fenix's. `PF_FIRE_APU` and `PF_FIRE_ENG` keep their ids and places (one engine step: one key) and are First Officer steps, "APU Fire Test" and "Engine Fire Test", the map's names; their lines are action lines, as the Fenix's. Each presses its key through the panel's own press, held 5 s, and is done once its test reads 1 during the hold; a test that never lights fails the step and says "<name> did not light.", on a hand tick too, where nothing else would say it. The step lasts the whole hold, lit or not, so the key is released before the flow goes on, and a First Officer window closed mid-hold releases the key at once (the same release covers the T.O CONFIG test's 3 s hold). The test states are First Officer reads; the proof gate and the write-key lists accept the two keys as measured, dated. The two reminders left the procedure-order table: each step now presses its key, which places it.
- 2d23032a2, the ADIRS became the First Officer's, as the Fenix's (`PF_IRS` writes the three selectors to Nav, `SC_ADIRS` to Off behind the ground and engines-stopped guards, each read back on `INI_IRSn_STATE`). IRS NAV by value was measured 2026-11-19 through the calculator; on 2026-12-01 the selectors were found at 2 (ATT) on the owner's cold aircraft. BA's own route for NAV is still to be seen in the owner's live run, so the six writes stay on `AwaitingProof`. e55bb43ca: a fire test cut short by closing the window says nothing (never "did not light").
- Why 5 s, not the Fenix's 3 s, at the time: the map held both fire test keys 5 s, and the First Officer presses through the panel's own press, which sends the release at the end of the map's hold. A shorter First Officer hold would start the next step with the key still held. Superseded on 2026-12-01 by 92e0022a6: the owner found 5 s too long, so the map's own hold became 3 s (below, "The fire tests shortened").

Left as it was, with why:

- Altitude reporting stayed an echo read then: "sent, not confirmed" over an echo that differs, the Captain's check over one already On. A `TRANSPONDER STATE` read with the transponder on was the proof to measure; measured 2026-12-01, and since 43a4b8069 it is read back (below).

For Task 6's in-sim checks:

- Preflight's fire tests: each sounds for 3 s (5 s before 92e0022a6), then the master warning clears and the ECAM goes back to its page before the next step.
- A First Officer window closed during a fire test: the test stops at once. The press's own release then follows at the end of the hold, a second `_Release` onto a released key: unmeasured.

### The live run (2026-12-01, 00:44 to 00:47)

The owner closed BA, powered the aircraft off and asked Claude to run Electrical Power Up and Preflight and check that they, and the ADIRS after power-up, do what is needed. Build 249c32482, MSFS 2024 1.9.24.0, on the ground, ground power available (`INI_GPU_AVAIL` 1). Claude started the flows from the First Officer window through Windows UI Automation (nothing typed into the simulator), and checked every step against a dump of every L:var before and after.

- Electrical Power Up (34 s): masters off, start selector NORM, gear down, parking brake, the captain's wiper and the weather radar off, all read and left as they were; batteries 1, 2 and APU sent and confirmed (`INI_OVHD_ELEC_BAT_1/2/3_PB_IS_AUTO` 0 to 1, `INI_DC_BAT_BUS_IS_POWERED` 0 to 1); external A sent and confirmed (`INI_GEN_EXT_A_ONLINE` 0 to 1, AC buses 1, 2, ESS and ESS SHED 0 to 1); the annunciator lights, dome, standby compass and nav and logo lights already right; the first officer's wiper handed to the Captain (an echo read). `INI_EXT_PWR_ON` stayed 0 throughout: it is not what external power on the buses reads.
- Preflight (55 s): both fire tests pressed, held and confirmed lit, the master warning clear and the ECAM back on its page afterwards; recorder ground control already On by `INI_GND_CTL`; IRS 1, 2 and 3 sent from 2 (ATT) to 1 (NAV) through BA's own route and read back on `INI_IRSn_STATE`, all three then aligning (`INI_IRSn_IS_ALIGNING` 1, 6 to 6.5 minutes left), so BA's route for NAV is now seen; altitude reporting handed to the Captain (still an echo read); the rest already right; the Captain reminders (QNH, cleared altitude, squawk, EFB, MCDU) spoken.

### The wipers and altitude reporting (2026-12-01)

About 01:00, on the ground with the aircraft powered, with the owner's go-ahead. Each input event was set through the calculator and put back; every L:var was dumped before and after.

- The first officer's wiper (`A330_FO_WIPER`; input event `AIRLINER_FO_WIPER_SWITCH`, map read `FO_WIPER_SWITCH`, 0 Off, 1 Slow, 2 Fast): Slow took `FO_WIPER_SWITCH` from 0 to 1 and started `WIPER_ANIMATION_FO`; Off took it from 1 to 0 and stopped the animation. The map's read follows the switch, so it is no echo read; the sweep's "never written" was an assumption.
- Altitude reporting (`A330_XPDR_ALT_RPTG`; input event `AIRLINER_TCAS_ALT`, map read `B:AIRLINER_TCAS_ALT`, 0 Off, 1 On): with the transponder On, `TRANSPONDER STATE:1` read 4 (ALT). Switching altitude reporting Off changed no L:var at all and `TRANSPONDER STATE` stayed 4. The aircraft does not model the switch: its own input value is the only state it has.

What changed in the code, test-first, one commit each:

- fadde2d51, the first officer's wiper is read back on `FO_WIPER_SWITCH`. `A330_FO_WIPER` left `EchoReads`. Electrical Power Up's two wiper steps became one group step, "Captain and First Officer Wiper Selector: OFF" (the panel names' collective for both, the id `EPU_CHK_WIPERS` kept, `EPU_CHK_WIPER_CPT` dropped): skipped when both read 0, each read back, a wiper that never moves named ("<name> not set; the others went through."), and its checklist line ticks from both reads. `(A330_FO_WIPER, 0)` left `AwaitingProof` for `MeasuredMapWrites`, dated. Tests: `The_first_officers_wiper_is_read_back_on_its_switch`, `Electrical_power_up_checks_both_wipers_as_one_step`.
- 43a4b8069, altitude reporting is read on its own input value. `A330_XPDR_ALT_RPTG` left `EchoReads`, so `PF_ALTRPTG` is a normal step as the Fenix's: already set when it reads 1, done once it reads 1 after the write, failed ("Skipping") otherwise, and its line ticks from it. A write the aircraft ignored still reads as done: the aircraft keeps no other state to tell. `(A330_XPDR_ALT_RPTG, 1)` left `AwaitingProof` for `MeasuredMapWrites`, dated. Tests: `Altitude_reporting_is_a_normal_step_read_on_its_own_switch`; the echo tests lost their wiper and altitude cases, and `A_step_with_no_read_back_says_sent_not_set` lists the one control whose own input is its state.

Only the two centre tank pumps are echo reads now.

### The fire tests shortened (2026-12-01)

The owner found the engine and APU fire tests ran too long against the A320s and other aircraft. The Fenix holds its fire tests 3 s, as the A330's own T.O CONFIG key.

- 92e0022a6, the two fire test keys hold 3 s. The hold is the map's (`holdMs` in `tools/a330-gen/curation.json`, for `AIRLINER_ENGINE_FIRE_TEST` and `AIRLINER_APU_AGENT_TEST`), so the map was regenerated: only those two holds changed. The Captain's panel button and the First Officer's step hold the same 3 s. The cargo smoke test keeps its 5 s. The read-back still looks once a second and saw each test lit about a second in during the live run, so 3 s leaves it about three looks. Test: `The_fire_tests_are_held_three_seconds_as_the_fenixs`; `AFireTestIsHeldAndReadBack` now pins 3000.
- Not yet seen in the sim at 3 s: the next Preflight run shows it.

### The owner's flight (2026-12-01)

The owner flew with a build of dc990edcb and reported that the First Officer worked as intended and the flight went fine so far.

- By the owner's account, in flight: every flow from Electrical Power Up to After Takeoff went as expected; the APU master worked, and the fuel pumps did. Not a measurement: the writes on `AwaitingProof` stay there until a run with dumps (planned for After Landing, Shutdown and Securing at the gate).
- The engine start's words were confusing: "Engine n Master Cutoff: ON", then the wait "Engine n running. If the start fails, Engine n Master Cutoff stays ON; Captain, set it OFF if the start has failed", spoken as the start began. Changed test-first to the Fenix's words: "Engine n master: ON", "Engine n starting — waiting for the engine to stabilize", and "Engine n master" in every skip and leave-alone line. Test: `IniAirbusEngineMasterWordsTests`, pinned against the Fenix's own builders. The owner's ruling of 2026-12-03 later set every First Officer word to the A32NX's (62bed59ab), the start's included: "Engine n master: ON" and "Engine n starting — waiting for the engine to stabilize. If the start fails, engine n master stays ON; Captain, set it OFF." The warning is kept, in the A32NX's words. `IniAirbusEngineMasterWordsTests` is retired; `IniAirbusA320ParityTests` pins the words.

## The owner's ruling of 2026-12-03: the A32NX's order and words

### The ruling

The owner, 2026-12-03: the A330 First Officer is the A32NX First Officer: the same steps, in the same order, said in the same words. On top of that come the A330's own controls and the items below. The simulator's A330 checklist is no longer the authority for order or words; the owner's reason is that it says things no Airbus pilot says. Task 5's two rules are dropped:

- the flows follow the simulator's procedure order;
- the steps say each control by its panel name.

The owner's other answers of the same day:

- No chrono step at all.
- The First Officer switches wing anti-ice OFF on final, a write and not a reminder.
- The cockpit door is unlocked at shutdown.
- The guarded switches (FADEC ground power, trim tank feed) are read-only checks with a Captain reminder.
- The engines start 1 then 2. The comment that put engine 2 first cited an A330 checklist that is not Airbus SOP, and nothing else supports it.

The reference is the FlyByWire A32NX First Officer (`FirstOfficer/FBWA320/`); the Fenix is second. The Headwind A330 (`FirstOfficer/HWA330/`) is a different aircraft, only a reference. The simulator's checklist stays the source of an A330-only step, but not of its place or words. The panels keep the aircraft's own labels ("Engine 1 Master Cutoff" on the Engines panel); only what the First Officer says is the A32NX's.

### What changed, by commit

- 830bd6129 and 39f359707 (the owner's flight report and the masters' ruling): the engine masters in the Fenix's words. 62bed59ab then set them, and every other word, to the A32NX's, the start wait's warning kept.
- 8e40e616b: the engines start 1 then 2 (`IniAirbusKeys.StartOrder`); the start checklist lines follow. The wrong attribution is gone from the code.
- 62bed59ab: every flow step says the words of the A32NX flow's step with the same id, every state checklist line the A32NX checklist's, and so do the lines beside them that name a control (skip, leave-alone, dependency and wait lines, Captain reminders). `EPU_ANN`, `AS_ANN` and `SD_ANN` are `EPU_COCKPITLT`, `AS_COCKPITLT` and `SD_COCKPITLT`. `DomeBrightLabel` is split into the flow's words and the checklist's. `IniAirbusA320ParityTests` replaces `IniAirbusPanelNamesTests` and `IniAirbusEngineMasterWordsTests`; the read-back test of the first moved to `IniAirbusParityLinesTests`.
- db2fdfe74: the executor names each control it writes in the A32NX's words ("Engine fire test", "Center tank pump L", "External power B"), never by its panel row; the row's name is only a fallback no written control needs, and a test checks every written control has a name.
- eef226cd3: the engine mode read-back says "crank", "normal" and "ignition start" through `AirbusReadbackFormat.EngineMode`, as every A320-family line does.
- 266d14d42, c5ff0007b: the parity test's reasons cite the owner's ruling; the shutdown dependency line says "engine n master", as the start's.
- 1c1129fce: `IniAirbusProcedureOrderTests` and its fixture are retired. The generator keeps its own order file, which orders the panels.
- 98be9e948: every flow and every state checklist runs in the A32NX's order for the steps and lines both have. Engine Start ends with the engines running (`ES_MODE_NORM` is gone; After Start's `AS_MODE_NORM` sets NORM, read back in the same start window, which goes by the key). `IniAirbusA320ParityTests` holds the order. One place is kept against the A32NX: Shutdown switches the beacon off after its engines-stopped wait, since the beacon line's tick already refuses until the engines read stopped, so the flow and the tick agree (the wait still comes before both fuel pump steps, FO-25). The A32NX's gear lever line, after nav and logo in its power-up checklist, is the one other allow-listed order.
- 12261e4f0: each A330-only flow step is pinned by the id of the step it must follow.
- ed28939c6: External power B at power-up, each button on its own skip.
- 6430fcd55: runway turn-off lights and wing anti-ice off on approach, NORM after landing, the strobe and nav and logo off at securing.
- 9fb46b87c: the switch comments cite the owner's ruling; `EPU_EXTPWR_B` stands for the A32NX's external power step.
- 6d2fc3d6e: the dome light goes dim after start (`AS_DOME`: dome on, DOME LTS at Dim; "Dome light: dim" for the step, "Cockpit lights: dome dim" for the line). Securing's dome stays off.
- d22b5650d: Preflight's setup checks.
- 4901df31c: the cockpit door, the standby compass again at After Start and Shutdown, the annunciator at Securing, and the four lighting scenes.
- The final review's fixes (2026-12-04): b2934aa8c, the door write read back on the door for up to 10 s and Before Start's separate door wait dropped (below, "Decisions taken while building"); 57a59d46f, the lighting knobs read back within half their map step, the panel planner's own tolerance from the same map row (a knob at 46 when a scene wants 50 got no send and then failed the scene on every run); 98f0adb3f, the guarded reminders name their place as BA's panels do, section then panel ("Overhead section, Engine Start panel, FADEC Engine 1 and 2, under their guards"); bccfa9f4d, Preflight's description in the steps' order; 5494cb7ef, stale comments.

### Added, from the "not added" lines

Each was recorded as not added by Task 5 (above) and is now a First Officer step, with the commit:

- External power B (`A330_EXT_B`): `EPU_EXTPWR_B`, right after `EPU_EXTPWR`, ed28939c6. Each button skips on its own read (the old shared skip on A or B on left A unpressed once B was on) and both are left alone when external power reads unavailable. The power-up line "External power: ON (if available)" stands for both: its state needs both on, its tick writes both, and both steps link it. `A330_EXT_B` at 1 is on `AwaitingProof`.
- Runway turn-off lights for landing: `AP_TURNOFF`, after the Captain's engine mode reminder, 6430fcd55.
- Wing anti-ice off on final: `AP_WING_ANTIICE_OFF`, 6430fcd55.
- The start selector back to NORM after landing: `AL_MODE_NORM`, after the nose light and before the APU steps, 6430fcd55.
- Exterior lights off at securing: `SC_STROBE_OFF` then `SC_NAVLOGO_OFF`, 6430fcd55. Both Off positions are on `AwaitingProof`.
- FADEC ground power: `PF_FADEC_GND_PWR`, d22b5650d. Guarded: a read-only check, and a Captain reminder naming the panel and the guard when it reads on.
- Landing elevation AUTO: `PF_LDG_ELEV`, d22b5650d. A continuous knob; the First Officer's write path takes one, and it writes 0 when the knob reads anything else.
- Trim tank mode AUTO: `PF_TRIM_TANK_MODE`, d22b5650d. One press when it reads Forward.
- Trim tank feed AUTO: `PF_TRIM_TANK_FEED`, d22b5650d. Guarded with an interlock (it moves only while its guard reads open, and the app never opens a guard), so a read-only check and a Captain reminder.
- Anti-skid and nose wheel steering ON: `PF_ANTISKID`, d22b5650d.
- The switching panel all at Norm: `PF_SWITCHING_PANEL`, d22b5650d. One group step; the two EFIS DMC selectors put Norm at different values, each written at its own.
- The cockpit door: `BS_COCKPITDOOR` and `SD_COCKPITDOOR`, with the A32NX's lines, 4901df31c. The lines and the write's read-back read the door, never the switch; the read-back waits up to 10 s for the door (b2934aa8c).
- The standby compass light again after start and at shutdown, and the annunciator bright at securing: `AS_STBYCOMPASS`, `SD_STBYCOMPASS`, `SC_COCKPITLT`, 4901df31c. Each skips when already right.
- The cockpit lighting scenes: `EPU_LTSCENE`, `AS_LTSCENE`, `SD_LTSCENE`, `SC_LTSCENE`, 4901df31c (below).

Each added step names its source in a code comment: the A32NX step it copies, or for an A330-only item the simulator's checklist section and item.

### The lighting scene, reversed

Task 3's finding, "Step 7(c), the cockpit lighting scene: no control", meant the A330's interior lights are separate knobs, not a scene. The A32NX's scene is separate knobs too (`FbwA320ActionExecutor.SetCockpitLighting`), so the A330 builds one the same way (4901df31c). The annunciator, dome and compass keep their own steps, so a scene step sets only the integral knobs (`A330_INTEG_LT`, `A330_FCU_INTEG_LT`) and the flood knobs (`A330_MAIN_PNL_FLOOD_LT`, `A330_PED_FLOOD_LT`), in one group write, at the A32NX's levels:

- DayPrep, `EPU_LTSCENE`: integral 100, flood 50.
- DimFlight, `AS_LTSCENE`: integral 50, flood 30.
- ParkingBright, `SD_LTSCENE`: integral 100, flood 50.
- Off, `SC_LTSCENE`: integral 0, flood 0.

The words are the A32NX's, "Panel and integral brightness: SET", for the steps and the lines. The console lights are left out (the First Officer's console light reads only its own input event). The levels are the A32NX's, which its own code calls tunable in-sim.

### Still not added

- Captain and FMS items: FO-2 forbids MCDU programming, FO-14 keeps the landing autobrake the Captain's, the altimeters stay the Captain's.
- "As required" and personal-preference items: radar gain, mode and tilt, the temperatures, the audio volumes, terrain on the ND, the ND constraints at 10,000 ft, the ISIS, the console, overhead, map and reading lights.
- The chrono (the owner: no chrono step at all).
- The forward cabin call during taxi (`A330_CALL_FWD`): the cabin call is at line-up, as on the A32NX.
- `PF_CVR`: the A330 has no CVR test control.
- The APU start button releases (`BS_APU_START_OFF` and its two twins): the First Officer already runs the APU.
- `PF_XPDR_SYS` (the transponder system selector): not until it is measured (below).
- The nose light's off at acceleration altitude and on at final: the phase monitor does both at 10,000 ft with the landing lights, as the A32NX's, the Fenix's and the Headwind A330's monitors do.

### Kept against the A32NX, each with its reason

- Shutdown's beacon, above (the tick refuses until the engines read stopped).
- "Batteries: AUTO" and "Batteries: OFF": the A330's three battery buttons are AUTO buttons; the A32NX's "Battery 1: ON" names a different switch.
- "Engine covers: OFF" (`ES_COVERS`), "Parking brake: SET" (`SD_PARKBRAKE_CAPT`), "Wing lights: OFF" (`SD_WING_LT_OFF`): no A32NX words for them.
- `DC_AUTOBRAKE` keeps the A330's panel location, since FO-14 names where the control is.
- `AP_BARO`, the Captain's altimeter reminder, has no A32NX step: the A330 cannot set the altimeters itself yet (`IniAirbusFlightPhaseMonitor.AltimeterWritesVerified` is false).
- The A330-only steps (`ES_ON_GROUND`, `AS_ON_GROUND`, `AL_ON_GROUND` and the rest) each have their reason in `IniAirbusA320ParityTests`' allow-list; one that stops being a difference fails.
- The read-back checklists keep the Airbus card's words (FOA-8); only the engine mode live value changed (eef226cd3).

### Decisions taken while building (Claude's; each the owner's to reverse)

- `PF_EFB` says the A32NX's "import SimBrief", since the A330's EFB window imports SimBrief from its Dashboard as the flyPad does.
- The executor names each centre pump on its own ("Center tank pump L", "Center tank pump R"), where the steps say "Center tank pumps".
- The A330-only flow steps' places are pinned by the step each must follow.
- The door lines and the door write's read-back go by the door's state (Closed for locked, Open for unlocked), never the switch's, since the switch may spring back to NORM; no NORM write is added.
- The door write is read back on the door for up to 10 s (`IniAirbusActionExecutor.DoorReadBackMs`), at Lock and Unlock alike, where it had a switch's 4 s; Before Start's separate read-only wait for the door (`BS_COCKPITDOOR_WAIT`, "Waiting for the cockpit door to close", 10 s) is dropped (b2934aa8c). Why: the door moves after its switch, so a door slower than 4 s made the lock step say "Skipping" before the wait for it had passed, a slow unlock at Shutdown (which had no wait) was a false skip, a fast door still heard the wait line over a door already closed, and a door that never closed was reported twice. Now the lock step's own read-back waits for the door: one confirmation, as the A32NX's step, which goes on at once. The 10 s is provisional until the owner's door check. If wrong: a door slower than 10 s fails its step, and a Stop pressed during the door's read-back holds the flow up to 10 s.
- The index's "Shared conventions" rule (`docs/a330/plans/00-index.md`) is scoped so the First Officer may name the A32NX step it copies as the source of a name, as the owner's ruling requires; anywhere else, no add-on is named as a name's source.
- Taxi's and Landing's descriptions equal the A32NX's where they list exactly the A330's steps.
- `PF_XPDR_SYS` is not added until measured.

### The panel's echo of the First Officer's switch moves (2026-12-04)

Found in the sim on 2026-12-04, during Electrical Power Up: the First Officer said "Dome light: bright", then NVDA read the panel's own announcement of the same change, "CTL Toggle: On". The owner's ruling, the same day: "Yes, silence it."

What changed (5585b390e; scoped to flow steps in 4c73cbdf8; the ECAM status page in the commit after it):

- A flow step's write, once the panel takes it, marks its echo. A row MainForm announces is marked in MainForm's echo gate (`MainForm.SuppressUiEcho`, through `IniA330Definition.FoEchoSink`). A row the definition announces itself (a key's state row, such as an ECAM page; the first row of a variable two rows read) takes the same press-echo window a pilot's press arms, `FoEchoWindowMs` (3 s).
- An ECAM page step also marks the page row with the page it shows (`IniA330Definition.MarkFoReadEcho`): the status key names no state row in the map (its page, 14, is measured), so its own key finds nothing to mark.
- Only while "Speak flow progress" is on (FO-26). With it off, the step's line is not spoken, so the panel's announcement is the only word of the move, and nothing is marked.
- A hand tick's write marks nothing: no line of the First Officer says a write that landed, so the panel's announcement is its confirmation.
- The automations' writes mark nothing either. They do say a line ("Above ten thousand. Landing lights off.", "Below ten thousand. Seat belt signs on.", and "Flaps 1." once the flap schedule is switched on), but it is said when the write is asked for, not when it lands, so the panel's line after it is the only proof it landed. The cost: each is heard twice. The owner's to rule on in the sim.
- A refused write marks nothing.

Tests: `IniAirbusPanelEchoTests` (the definition's side) and the echo tests in `IniAirbusReadBackTests` (which writes mark, and that the flow's setting reaches the executor).

Not covered, each left as it is until the owner hears it in the sim:

- The MainForm gate is matched on the value the write leaves. A row whose read reaches that value in two steps (one that passes a middle position) speaks its first step.
- An echo slower than 3 s speaks. Every switch plan 04's sweep measured settled in about 100 ms; the batteries from cold took 2.1 to 2.3 s.
- The cockpit door step: the door's state rows move after the switch, possibly later than 3 s, and a door switch that springs back to NORM is a change the step never wrote. Either may still speak.
- A row the definition announces itself is quiet for the whole window, so a change of that same row made another way inside those 3 s is silent too.
- MainForm is not this plan's to change, so the live gate is found among the open forms. Plan 06's handoff asks plan 12 to inject it instead.
- With "Speak flow progress" off, every flow write brings back the panel's own line, about one every 2 seconds, as before 5585b390e. The setting was added to quiet the flows, so the owner may want the panel quiet too.

### The owner's flight of 2026-12-04: the autobrake and the approach's switches

Read from the app's debug.log after the flight. That build logs the First Officer's writes, not its flows' step results, so what each line said is not in it. Every write was sent, none was refused, and the IRS, engine start, After Start, Line-up, After Landing and Shutdown writes all went out. Two First Officer problems, both fixed at the owner's word the same evening ("make sure that you incorporate all of the FO fixes"):

- **The autobrake, at taxi.** 21:30:00, a First Officer press of MAX (`AIRLINER_AUTOBRK_HI`), read back. 21:30:12, the Brakes panel opened; 21:30:14, its Autobrake list pressed LO, MED and MAX about 150 ms apart (each pick of the list is a press). 21:30:19, a second First Officer press of MAX, then "A330_AUTOBRAKE did not read 3 within 4000 ms of its write". MAX is a toggle: a press of the level already armed turns it off, so that press most likely left the autobrake off for the take-off. The press is meant never to land over MAX (the step's skip and a hand tick's own-state check), so the reading it was planned from did not match the aircraft; the log does not say why. The fix (`IniAirbusActionExecutor.AutobrakeLeftAsIs`): the executor reads the autobrake fresh (`SimConnectManager.ReadFreshAsync`, up to 1.5 s) just before the press, and presses only over a level that read shows is not the one wanted; a read that already shows it sends nothing and passes, and a read that does not answer sends nothing and fails. Only the autobrake: the map's toggles are planned from the cache as before, so no flow step waits longer. Tests: `IniAirbusAutobrakePressTests`. Not this plan's: the panel's Autobrake list presses every level it passes (Panels.cs, plan 13's), named in the handoff.
- **The approach's two switches.** 22:23:39 the cabin call, 22:23:42 both LS: the Approach checklist's order, ticked by hand (the flow's is LS first). The runway turn-off lights and wing anti-ice off were flow steps with no checklist line (the ruling of 2026-12-03), so the turn-off lights stayed off for the landing. The owner's ruling of 2026-12-04: each now has its line in the Approach checklist, after the engine mode selector's reminder, in the flow's order, which its flow step ticks (`AP_TURNOFF`, `AP_WING_ANTIICE_OFF`). Tests: `IniAirbusSwitchesTests`, `IniAirbusA320ParityTests` (both on `A330Only`).

Not the First Officer's, and handed to plan 05: none of the six APPR presses through the FCU window armed the approach, where the simulator's own approach command did at once; and the altimeter window, asked for 1017.6 while Standard was selected, said "shows 1013 hectopascals, not 1018", so Standard staying selected was never said.

### Waiting on the owner

One sim session, one write at a time, each put back, with the owner's go-ahead for each:

- The cockpit door switch: after Lock and after Unlock, does it spring back to NORM by itself, and how long does the door take? If the door is slower than 10 s, the door's read-back window (`IniAirbusActionExecutor.DoorReadBackMs`) moves. If the switch stays at Lock or Unlock instead of springing back to NORM, a door moved another way leaves the switch already at the wanted position: the panel's planner then sends nothing, and the door step fails on every run. The fix would then be a NORM write first, or lines that read the switch.
- The transponder system selector (`A330_XPDR_SYSTEM`): switch system 1 to 2 and back and look for anything else that moves. If nothing does, read it as altitude reporting is read (its own input value, the only state the aircraft keeps) and add `PF_XPDR_SYS` after the anti-skid check; until then it stays out, since through `EchoReads` such a step could never be silent.

And:

- The landing elevation knob following a raw 0 (the First Officer writes 0 for AUTO).
- The four scene knobs' reads (0 to 100) and the panel lights at each scene.
- Whether the annunciator, dome, compass and scene reads still move after the batteries go off at securing (the Securing note above applies to them all). If they do not, those steps say "Skipping" there.
- The in-sim test plan, four scenarios in one pass:
  - Cold and dark at the gate with ground power: Electrical Power Up puts External A then B on, nav and logo to 1, and the panel lights up (DayPrep); Preflight runs the two fire tests together and stays quiet over the setup checks when everything is normal (then move anti-skid off by hand and hear it put back, or reminded); Before Start reads the cockpit door closed and locked; Engine Start says "Engine 1 master: ON" first and puts engine 2's master on only once engine 1 reads running; After Start sets the dome dim, not dark, and the panel lights dim; throughout, the A32NX's words, for example "Transponder: AUTO".
  - Line-up: the cabin call first, then TCAS TA/RA, strobes, turn-off lights, nose light and landing lights, in that order.
  - Taxi: with the autobrake at MAX, run Taxi or tick "Autobrake: MAX": nothing is pressed and it stays MAX. With it at LO, MAX is pressed once.
  - Approach and landing: Approach turns the runway turn-off lights on and wing anti-ice off, and ticking those two lines of the Approach checklist instead does the same; After Landing puts the start selector back to NORM (set it to IGN first).
  - Shutdown and securing: Shutdown puts the transponder and TCAS to standby right after the engines, the beacon off once the engines read stopped, the door unlocked, the panel lights bright; Securing turns the strobe and nav and logo off before the batteries and the panel lights off at the end.
  - Throughout, the panel's echo: each flow step is heard once, in the First Officer's words, with no panel line after it ("CTL Toggle: On" after "Dome light: bright" is gone; the ECAM status page after start too). Untick "Speak flow progress" and the panel's lines come back. Tick a checklist line by hand and the panel still says the switch moved. Listen for any echo that still speaks at the cockpit door, the batteries from cold and the lighting scene knobs (above). Then two questions for the owner: should the automations' lines silence the panel's line after them, and should unticking "Speak flow progress" quiet the panel's lines too?
- Nothing from these is a measurement yet; each proof goes under its own dated "Measured on" section when it is made.
