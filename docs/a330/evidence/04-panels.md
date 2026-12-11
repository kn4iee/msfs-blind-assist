# Plan 04 evidence: the A330's input-event catalogue and the panel gap

## Capture, 2026-11-27

Simulator: MSFS 2024 1.9.24.0. Aircraft: iniBuilds A330-200 VIP (GE). 649 input events, captured from the app's own catalogue log (`tools/a330-gen/data/input_events.tsv`).

The aircraft's own names for the controls (`control_names.json`) have not been exported yet, so the tables have no title column: every event would read "no name". Where "In today's map" says a key, the control is in the map; "left out" is followed by the reason, in short. Events with no control and no left-out entry are listed as "not offered" (plan 04 Task 5 works through these).

Event names are written as the simulator lists them, including its spellings (GAURD).

## Part 1: every event, by group

The group is the word after `AIRLINER_` (the first word of the name for the few events without that prefix). For each group, a short table of the events in the map or left out, then the events not offered. Groups with a single event are together, last.

### AFT (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_AFT_AGENT | A330_AFT_CARGO_AGENT |
| AIRLINER_AFT_AGENT_COVER | A330_AFT_CARGO_AGENT_COVER |
| AIRLINER_AFT_ISO_VALVE | A330_AFT_ISO |

### AIR (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_AIR_APU_BLEED | A330_APU_BLEED |
| AIRLINER_AIR_DATA_SELECT | A330_AIR_DATA |

### APU (7 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_APU_AGENT | A330_APU_AGENT |
| AIRLINER_APU_AGENT_TEST | A330_APU_FIRE_TEST |
| AIRLINER_APU_FIRE_HANDLE | A330_APU_FIRE |
| AIRLINER_APU_FIRE_HANDLE_COVER | A330_APU_FIRE_COVER |
| AIRLINER_APU_MASTER | A330_APU_MASTER |
| AIRLINER_APU_START | A330_APU_START |

Not offered (1):

- AIRLINER_APU_EXTING_RESET

### AUTOBRK (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_AUTOBRK_HI | left out: pressed by autobrake level (HI) |
| AIRLINER_AUTOBRK_LO | left out: pressed by autobrake level (LO) |
| AIRLINER_AUTOBRK_MED | left out: pressed by autobrake level (MED) |

### CALL (6 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_CALL_AFT | A330_CALL_AFT |
| AIRLINER_CALL_ALL | A330_CALL_ALL |
| AIRLINER_CALL_EXIT | A330_CALL_EXIT |
| AIRLINER_CALL_FWD | A330_CALL_FWD |
| AIRLINER_CALL_MID | A330_CALL_MID |
| AIRLINER_CALL_PURS | A330_CALL_PURS |

### CARGO (5 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_CARGO_AIR_TEMP | A330_BULK_TEMP |
| AIRLINER_CARGO_AIR_TEMP1 | A330_FWD_CARGO_TEMP |
| AIRLINER_CARGO_SMOKE_TEST | A330_CARGO_SMOKE_TEST |

Not offered (2):

- AIRLINER_CARGO_AIR_TEMP_MODE
- AIRLINER_CARGO_TEMP_PRESEL

### CLOCK (5 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_CLOCK_CHR | A330_CLOCK_CHR |
| AIRLINER_CLOCK_RST | A330_CLOCK_RST |
| AIRLINER_CLOCK_RUN | A330_CLOCK_ET |

Not offered (2):

- AIRLINER_CLOCK_GPS
- AIRLINER_CLOCK_SET

### CMC1 (2 events)

Not offered (2):

- AIRLINER_CMC1
- AIRLINER_CMC1_COVER

### COCKPIT (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_COCKPIT_TEMP | A330_CKPT_TEMP |

Not offered (1):

- AIRLINER_COCKPIT_DOOR_LOCK

### COM3 (59 events)

Not offered (59): AIRLINER_COM3_ADF1_VOL, AIRLINER_COM3_ADF1_VOL_BUTTON, AIRLINER_COM3_ADF2_VOL, AIRLINER_COM3_ADF2_VOL_BUTTON, AIRLINER_COM3_BTN_CAB, AIRLINER_COM3_BTN_HF1, AIRLINER_COM3_BTN_HF2, AIRLINER_COM3_BTN_INT, AIRLINER_COM3_BTN_PA, AIRLINER_COM3_BTN_SAT1, AIRLINER_COM3_BTN_SAT2, AIRLINER_COM3_BTN_TRANSFER, AIRLINER_COM3_BTN_VHF1, AIRLINER_COM3_BTN_VHF2, AIRLINER_COM3_BTN_VHF3, AIRLINER_COM3_CAB_VOL, AIRLINER_COM3_CAB_VOL_BUTTON, AIRLINER_COM3_COMM_KHZ, AIRLINER_COM3_COMM_MHZ, AIRLINER_COM3_COM_ADF, AIRLINER_COM3_COM_AM, AIRLINER_COM3_COM_BFO, AIRLINER_COM3_COM_HF1, AIRLINER_COM3_COM_HF2, AIRLINER_COM3_COM_LS, AIRLINER_COM3_COM_NAV, AIRLINER_COM3_COM_NAV_COVER, AIRLINER_COM3_COM_VHF1, AIRLINER_COM3_COM_VHF2, AIRLINER_COM3_COM_VHF3, AIRLINER_COM3_COM_VOR, AIRLINER_COM3_HF1_VOL, AIRLINER_COM3_HF1_VOL_BUTTON, AIRLINER_COM3_HF2_VOL, AIRLINER_COM3_HF2_VOL_BUTTON, AIRLINER_COM3_INTRAD, AIRLINER_COM3_INT_VOL, AIRLINER_COM3_INT_VOL_BUTTON, AIRLINER_COM3_LS_VOL, AIRLINER_COM3_LS_VOL_BUTTON, AIRLINER_COM3_MKR_VOL, AIRLINER_COM3_MKR_VOL_BUTTON, AIRLINER_COM3_PA_VOL, AIRLINER_COM3_PA_VOL_BUTTON, AIRLINER_COM3_SAT1_VOL, AIRLINER_COM3_SAT1_VOL_BUTTON, AIRLINER_COM3_SAT2_VOL, AIRLINER_COM3_SAT2_VOL_BUTTON, AIRLINER_COM3_VHF1_VOL, AIRLINER_COM3_VHF1_VOL_BUTTON, AIRLINER_COM3_VHF2_VOL, AIRLINER_COM3_VHF2_VOL_BUTTON, AIRLINER_COM3_VHF3_VOL, AIRLINER_COM3_VHF3_VOL_BUTTON, AIRLINER_COM3_VHF_ONOFF, AIRLINER_COM3_VOR1_VOL, AIRLINER_COM3_VOR1_VOL_BUTTON, AIRLINER_COM3_VOR2_VOL, AIRLINER_COM3_VOR2_VOL_BUTTON.

### CPT (103 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_CPT_ATC_MSG | A330_ATC_MSG |
| AIRLINER_CPT_BARO_SET_PULL | left out: pressed by baro knob (the captain's knob to STD) |
| AIRLINER_CPT_BARO_SET_PUSH | left out: pressed by baro knob (the captain's knob to QNH) |
| AIRLINER_CPT_BARO_TOGGLE | A330_CPT_BARO_UNIT |
| AIRLINER_CPT_BTN_CAB | A330_CPT_BTN_CAB |
| AIRLINER_CPT_BTN_HF1 | A330_CPT_BTN_HF1 |
| AIRLINER_CPT_BTN_HF2 | A330_CPT_BTN_HF2 |
| AIRLINER_CPT_BTN_INT | A330_CPT_BTN_INT |
| AIRLINER_CPT_BTN_PA | A330_CPT_BTN_PA |
| AIRLINER_CPT_BTN_TRANSFER | A330_CPT_BTN_TRANSFER |
| AIRLINER_CPT_BTN_VHF1 | A330_CPT_BTN_VHF1 |
| AIRLINER_CPT_BTN_VHF2 | A330_CPT_BTN_VHF2 |
| AIRLINER_CPT_BTN_VHF3 | A330_CPT_BTN_VHF3 |
| AIRLINER_CPT_CHRONO | A330_CHRONO |
| AIRLINER_CPT_COM_ADF | A330_CPT_COM_ADF |
| AIRLINER_CPT_COM_AM | A330_CPT_COM_AM |
| AIRLINER_CPT_COM_BFO | A330_CPT_COM_BFO |
| AIRLINER_CPT_COM_HF1 | A330_CPT_COM_HF1 |
| AIRLINER_CPT_COM_HF2 | A330_CPT_COM_HF2 |
| AIRLINER_CPT_COM_LS | A330_CPT_COM_LS |
| AIRLINER_CPT_COM_NAV | A330_RMP1_NAV |
| AIRLINER_CPT_COM_NAV_COVER | A330_RMP1_NAV_COVER |
| AIRLINER_CPT_COM_VHF1 | A330_CPT_COM_VHF1 |
| AIRLINER_CPT_COM_VHF2 | A330_CPT_COM_VHF2 |
| AIRLINER_CPT_COM_VHF3 | A330_CPT_COM_VHF3 |
| AIRLINER_CPT_COM_VOR | A330_CPT_COM_VOR |
| AIRLINER_CPT_CONSOLE_TOGGLE | A330_CPT_CONSOLE_LT |
| AIRLINER_CPT_EFIS_DMC_NORM | A330_EFIS_DMC |
| AIRLINER_CPT_FD | A330_CPT_FD |
| AIRLINER_CPT_LS | A330_CPT_LS |
| AIRLINER_CPT_MASTER_CAUT | A330_MASTER_CAUT |
| AIRLINER_CPT_MASTER_WARN | A330_MASTER_WARN |
| AIRLINER_CPT_MCDU_BRT | A330_CPT_MCDU_BRT |
| AIRLINER_CPT_ND_BRT | A330_CPT_ND_BRT |
| AIRLINER_CPT_PFD_BRT | A330_CPT_PFD_BRT |
| AIRLINER_CPT_PFD_ND | A330_CPT_PFD_ND_XFR |
| AIRLINER_CPT_RAIN_RPL | A330_CPT_RAIN_RPL |
| AIRLINER_CPT_TERR_ON_ND | A330_CPT_TERR_ON_ND |
| AIRLINER_CPT_VHF_ONOFF | A330_RMP1_POWER |
| AIRLINER_CPT_WIPER_SWITCH | A330_CPT_WIPER |

Not offered (63): AIRLINER_CPT_ADF1_VOL, AIRLINER_CPT_ADF1_VOL_BUTTON, AIRLINER_CPT_ADF2_VOL, AIRLINER_CPT_ADF2_VOL_BUTTON, AIRLINER_CPT_AIRVENT_SLIDER, AIRLINER_CPT_AUTOLAND, AIRLINER_CPT_BARO_SET, AIRLINER_CPT_BLIND_REAR_CLIP, AIRLINER_CPT_BTN_SAT1, AIRLINER_CPT_BTN_SAT2, AIRLINER_CPT_CAB_VOL, AIRLINER_CPT_CAB_VOL_BUTTON, AIRLINER_CPT_COMM_KHZ, AIRLINER_CPT_COMM_MHZ, AIRLINER_CPT_DCDU_BRT, AIRLINER_CPT_EFB_BRT, AIRLINER_CPT_EFB_HOME, AIRLINER_CPT_FOOTREST_CLICK, AIRLINER_CPT_FOOT_WARMER_TOGGLE, AIRLINER_CPT_FRONTBLIND_CLICK, AIRLINER_CPT_HF1_VOL, AIRLINER_CPT_HF1_VOL_BUTTON, AIRLINER_CPT_HF2_VOL, AIRLINER_CPT_HF2_VOL_BUTTON, AIRLINER_CPT_INTRAD, AIRLINER_CPT_INT_VOL, AIRLINER_CPT_INT_VOL_BUTTON, AIRLINER_CPT_JOY_DISCO, AIRLINER_CPT_LEFT_ARMREST, AIRLINER_CPT_LOUDSPEAKER, AIRLINER_CPT_LS_VOL, AIRLINER_CPT_LS_VOL_BUTTON, AIRLINER_CPT_LT_TOGGLE, AIRLINER_CPT_MAP_TOGGLE, AIRLINER_CPT_MKR_VOL, AIRLINER_CPT_MKR_VOL_BUTTON, AIRLINER_CPT_OXY_COVER, AIRLINER_CPT_OXY_TEST, AIRLINER_CPT_PA_VOL, AIRLINER_CPT_PA_VOL_BUTTON, AIRLINER_CPT_READING_LT_KNOB, AIRLINER_CPT_REARBLIND_CLICK, AIRLINER_CPT_RIGHT_ARMREST, AIRLINER_CPT_SAT1_VOL, AIRLINER_CPT_SAT1_VOL_BUTTON, AIRLINER_CPT_SAT2_VOL, AIRLINER_CPT_SAT2_VOL_BUTTON, AIRLINER_CPT_TER_BRT, AIRLINER_CPT_TILLER_DISCO, AIRLINER_CPT_TRAY_CLICK, AIRLINER_CPT_VHF1_VOL, AIRLINER_CPT_VHF1_VOL_BUTTON, AIRLINER_CPT_VHF2_VOL, AIRLINER_CPT_VHF2_VOL_BUTTON, AIRLINER_CPT_VHF3_VOL, AIRLINER_CPT_VHF3_VOL_BUTTON, AIRLINER_CPT_VISOR_CLICK, AIRLINER_CPT_VOR1_VOL, AIRLINER_CPT_VOR1_VOL_BUTTON, AIRLINER_CPT_VOR2_VOL, AIRLINER_CPT_VOR2_VOL_BUTTON, AIRLINER_CPT_WINDOW_HANDLE, AIRLINER_CPT_WINDOW_PIN.

### DITCHING (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_DITCHING | A330_DITCHING |
| AIRLINER_DITCHING_COVER | A330_DITCHING_COVER |

### ECAM (25 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_ECAM_ALL | A330_ECAM_ALL |
| AIRLINER_ECAM_APU | A330_ECAM_APU |
| AIRLINER_ECAM_BLEED | A330_ECAM_BLEED |
| AIRLINER_ECAM_CB | A330_ECAM_CB |
| AIRLINER_ECAM_CLR | A330_ECAM_CLR |
| AIRLINER_ECAM_CLR1 | A330_ECAM_CLR1 |
| AIRLINER_ECAM_COND | A330_ECAM_COND |
| AIRLINER_ECAM_DMC_AUTO | A330_ECAM_DMC |
| AIRLINER_ECAM_DOOR | A330_ECAM_DOOR |
| AIRLINER_ECAM_ELAC | A330_ECAM_ELAC |
| AIRLINER_ECAM_ELDC | A330_ECAM_ELDC |
| AIRLINER_ECAM_EMERCANC | A330_ECAM_EMER_CANC |
| AIRLINER_ECAM_EMERCANC_GAURD | A330_ECAM_EMER_CANC_COVER |
| AIRLINER_ECAM_ENG | A330_ECAM_ENG |
| AIRLINER_ECAM_FCTL | A330_ECAM_FCTL |
| AIRLINER_ECAM_FUEL | A330_ECAM_FUEL |
| AIRLINER_ECAM_HYD | A330_ECAM_HYD |
| AIRLINER_ECAM_LOWDISP | A330_ECAM_LOWER_BRT |
| AIRLINER_ECAM_PRESS | A330_ECAM_PRESS |
| AIRLINER_ECAM_RCL | A330_ECAM_RCL |
| AIRLINER_ECAM_STS | A330_ECAM_STS |
| AIRLINER_ECAM_SWITCH | A330_ECAM_ND_XFR |
| AIRLINER_ECAM_TOCONFIG | A330_TO_CONFIG |
| AIRLINER_ECAM_UPDISP | A330_ECAM_UPPER_BRT |
| AIRLINER_ECAM_WHEEL | A330_ECAM_WHEEL |

### EFIS (18 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_EFIS_CPT_ARPT | A330_CPT_ND_ARPT |
| AIRLINER_EFIS_CPT_CSTR | A330_CPT_ND_CSTR |
| AIRLINER_EFIS_CPT_MODE | A330_CPT_ND_MODE |
| AIRLINER_EFIS_CPT_NDB | A330_CPT_ND_NDB |
| AIRLINER_EFIS_CPT_RANGE | A330_CPT_ND_RANGE |
| AIRLINER_EFIS_CPT_VOR | A330_CPT_ND_VOR |
| AIRLINER_EFIS_CPT_VOR1 | A330_CPT_ND_NAV1 |
| AIRLINER_EFIS_CPT_VOR2 | A330_CPT_ND_NAV2 |
| AIRLINER_EFIS_CPT_WPT | A330_CPT_ND_WPT |
| AIRLINER_EFIS_FO_ARPT | A330_FO_ND_ARPT |
| AIRLINER_EFIS_FO_CSTR | A330_FO_ND_CSTR |
| AIRLINER_EFIS_FO_MODE | A330_FO_ND_MODE |
| AIRLINER_EFIS_FO_NDB | A330_FO_ND_NDB |
| AIRLINER_EFIS_FO_RANGE | A330_FO_ND_RANGE |
| AIRLINER_EFIS_FO_VOR | A330_FO_ND_VOR |
| AIRLINER_EFIS_FO_VOR1 | A330_FO_ND_NAV1 |
| AIRLINER_EFIS_FO_VOR2 | A330_FO_ND_NAV2 |
| AIRLINER_EFIS_FO_WPT | A330_FO_ND_WPT |

### ELEC (18 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_ELEC_AC_ESS | A330_AC_ESS |
| AIRLINER_ELEC_AC_ESS_COVER | A330_AC_ESS_COVER |
| AIRLINER_ELEC_APU_BAT | A330_APU_BAT |
| AIRLINER_ELEC_APU_GEN | A330_APU_GEN |
| AIRLINER_ELEC_BAT1 | A330_BAT1 |
| AIRLINER_ELEC_BAT2 | A330_BAT2 |
| AIRLINER_ELEC_BATT_TOGGLE | A330_BAT_DISPLAY |
| AIRLINER_ELEC_BUS_TIE | A330_BUS_TIE |
| AIRLINER_ELEC_COMMERCIAL | A330_COMMERCIAL |
| AIRLINER_ELEC_EXTA | A330_EXT_A |
| AIRLINER_ELEC_EXTB | A330_EXT_B |
| AIRLINER_ELEC_GALLEY | A330_GALLEY |
| AIRLINER_ELEC_GEN1 | A330_GEN1 |
| AIRLINER_ELEC_GEN2 | A330_GEN2 |
| AIRLINER_ELEC_IDG1 | A330_IDG1 |
| AIRLINER_ELEC_IDG1_COVER | A330_IDG1_COVER |
| AIRLINER_ELEC_IDG2 | A330_IDG2 |
| AIRLINER_ELEC_IDG2_COVER | A330_IDG2_COVER |

### EMER (5 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_EMER_EXIT_TOGGLE | A330_EMER_EXIT_LT |

Not offered (4):

- AIRLINER_EMER_CALL
- AIRLINER_EMER_CALL_COVER
- AIRLINER_EMER_GEN_TEST_BUTTON
- AIRLINER_EMER_GEN_TEST_GAURD

### ENG1 (8 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_ENG1_AGENT1 | A330_ENG1_AGENT1 |
| AIRLINER_ENG1_AGENT2 | A330_ENG1_AGENT2 |
| AIRLINER_ENG1_BLEED | A330_ENG1_BLEED |
| AIRLINER_ENG1_CUTOFF | A330_ENG1_MASTER |
| AIRLINER_ENG1_FIRE_HANDLE | A330_ENG1_FIRE |
| AIRLINER_ENG1_FIRE_HANDLE_COVER | A330_ENG1_FIRE_COVER |
| AIRLINER_ENG1_ICE | A330_ENG1_ANTI_ICE |

Not offered (1):

- AIRLINER_ENG1_ATDISCO

### ENG2 (8 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_ENG2_AGENT1 | A330_ENG2_AGENT1 |
| AIRLINER_ENG2_AGENT2 | A330_ENG2_AGENT2 |
| AIRLINER_ENG2_BLEED | A330_ENG2_BLEED |
| AIRLINER_ENG2_CUTOFF | A330_ENG2_MASTER |
| AIRLINER_ENG2_FIRE_HANDLE | A330_ENG2_FIRE |
| AIRLINER_ENG2_FIRE_HANDLE_COVER | A330_ENG2_FIRE_COVER |
| AIRLINER_ENG2_ICE | A330_ENG2_ANTI_ICE |

Not offered (1):

- AIRLINER_ENG2_ATDISCO

### ENGINE (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_ENGINE_FIRE_TEST | A330_ENG_FIRE_TEST |

Not offered (2):

- ENGINE_THROTTLE_1
- ENGINE_THROTTLE_2

### EVAC (4 events)

Not offered (4):

- AIRLINER_EVAC_COMMAND
- AIRLINER_EVAC_COMMAND_COVER
- AIRLINER_EVAC_CPT_TOGGLE
- AIRLINER_EVAC_HORN

### FADEC (4 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_FADEC_ENG1 | A330_FADEC1 |
| AIRLINER_FADEC_ENG1_COVER | A330_FADEC1_COVER |
| AIRLINER_FADEC_ENG2 | A330_FADEC2 |
| AIRLINER_FADEC_ENG2_COVER | A330_FADEC2_COVER |

### FLOOD (2 events)

Not offered (2):

- AIRLINER_FLOOD_LT_PED_KNOB
- AIRLINER_FLOOD_MAIN_PNL_KNOB

### FLTCTL (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_FLTCTL_PRIM1 | A330_PRIM1 |
| AIRLINER_FLTCTL_SEC1 | A330_SEC1 |

### FO (103 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_FO_BARO_SET_PULL | left out: pressed by baro knob (the first officer's knob to STD) |
| AIRLINER_FO_BARO_SET_PUSH | left out: pressed by baro knob (the first officer's knob to QNH) |
| AIRLINER_FO_BARO_TOGGLE | A330_FO_BARO_UNIT |
| AIRLINER_FO_CONSOLE_TOGGLE | A330_FO_CONSOLE_LT |
| AIRLINER_FO_FD | A330_FO_FD |
| AIRLINER_FO_LS | A330_FO_LS |
| AIRLINER_FO_MCDU_BRT | A330_FO_MCDU_BRT |
| AIRLINER_FO_ND_BRT | A330_FO_ND_BRT |
| AIRLINER_FO_PFD_BRT | A330_FO_PFD_BRT |
| AIRLINER_FO_PFD_ND | A330_FO_PFD_ND_XFR |
| AIRLINER_FO_TERR_ON_ND | A330_FO_TERR_ON_ND |
| AIRLINER_FO_WIPER_SWITCH | A330_FO_WIPER |

Not offered (91): AIRLINER_FO_ADF1_VOL, AIRLINER_FO_ADF1_VOL_BUTTON, AIRLINER_FO_ADF2_VOL, AIRLINER_FO_ADF2_VOL_BUTTON, AIRLINER_FO_AIRVENT_SLIDER, AIRLINER_FO_ATC_MSG, AIRLINER_FO_AUTOLAND, AIRLINER_FO_BARO_SET, AIRLINER_FO_BLIND_REAR_CLIP, AIRLINER_FO_BTN_CAB, AIRLINER_FO_BTN_HF1, AIRLINER_FO_BTN_HF2, AIRLINER_FO_BTN_INT, AIRLINER_FO_BTN_PA, AIRLINER_FO_BTN_SAT1, AIRLINER_FO_BTN_SAT2, AIRLINER_FO_BTN_TRANSFER, AIRLINER_FO_BTN_VHF1, AIRLINER_FO_BTN_VHF2, AIRLINER_FO_BTN_VHF3, AIRLINER_FO_CAB_VOL, AIRLINER_FO_CAB_VOL_BUTTON, AIRLINER_FO_CHRONO, AIRLINER_FO_COMM_KHZ, AIRLINER_FO_COMM_MHZ, AIRLINER_FO_COM_ADF, AIRLINER_FO_COM_AM, AIRLINER_FO_COM_BFO, AIRLINER_FO_COM_HF1, AIRLINER_FO_COM_HF2, AIRLINER_FO_COM_LS, AIRLINER_FO_COM_NAV, AIRLINER_FO_COM_NAV_COVER, AIRLINER_FO_COM_VHF1, AIRLINER_FO_COM_VHF2, AIRLINER_FO_COM_VHF3, AIRLINER_FO_COM_VOR, AIRLINER_FO_DCDU_BRT, AIRLINER_FO_EFB_BRT, AIRLINER_FO_EFB_HOME, AIRLINER_FO_EFIS_DMC_NORM, AIRLINER_FO_FOOTREST_CLICK, AIRLINER_FO_FOOT_WARMER_TOGGLE, AIRLINER_FO_FRONTBLIND_CLICK, AIRLINER_FO_HF1_VOL, AIRLINER_FO_HF1_VOL_BUTTON, AIRLINER_FO_HF2_VOL, AIRLINER_FO_HF2_VOL_BUTTON, AIRLINER_FO_INTRAD, AIRLINER_FO_INT_VOL, AIRLINER_FO_INT_VOL_BUTTON, AIRLINER_FO_JOY_DISCO, AIRLINER_FO_LEFT_ARMREST, AIRLINER_FO_LOUDSPEAKER, AIRLINER_FO_LS_VOL, AIRLINER_FO_LS_VOL_BUTTON, AIRLINER_FO_LT_CEILING_TOGGLE, AIRLINER_FO_MAP_TOGGLE, AIRLINER_FO_MASTER_CAUT, AIRLINER_FO_MASTER_WARN, AIRLINER_FO_MKR_VOL, AIRLINER_FO_MKR_VOL_BUTTON, AIRLINER_FO_OXY_COVER, AIRLINER_FO_OXY_TEST, AIRLINER_FO_PA_VOL, AIRLINER_FO_PA_VOL_BUTTON, AIRLINER_FO_RAIN_RPL, AIRLINER_FO_READING_LT_KNOB, AIRLINER_FO_REARBLIND_CLICK, AIRLINER_FO_RIGHT_ARMREST, AIRLINER_FO_SAT1_VOL, AIRLINER_FO_SAT1_VOL_BUTTON, AIRLINER_FO_SAT2_VOL, AIRLINER_FO_SAT2_VOL_BUTTON, AIRLINER_FO_TER_BRT, AIRLINER_FO_TILLER_DISCO, AIRLINER_FO_TRAY_CLICK, AIRLINER_FO_VHF1_VOL, AIRLINER_FO_VHF1_VOL_BUTTON, AIRLINER_FO_VHF2_VOL, AIRLINER_FO_VHF2_VOL_BUTTON, AIRLINER_FO_VHF3_VOL, AIRLINER_FO_VHF3_VOL_BUTTON, AIRLINER_FO_VHF_ONOFF, AIRLINER_FO_VISOR_CLICK, AIRLINER_FO_VOR1_VOL, AIRLINER_FO_VOR1_VOL_BUTTON, AIRLINER_FO_VOR2_VOL, AIRLINER_FO_VOR2_VOL_BUTTON, AIRLINER_FO_WINDOW_HANDLE, AIRLINER_FO_WINDOW_PIN.

### FTL (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_FTL_CTL_PRIM2 | A330_PRIM2 |
| AIRLINER_FTL_CTL_PRIM3 | A330_PRIM3 |
| AIRLINER_FTL_CTL_SEC2 | A330_SEC2 |

### FUEL (15 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_FUEL_CTR_L | A330_FUEL_CTR_L |
| AIRLINER_FUEL_CTR_R | A330_FUEL_CTR_R |
| AIRLINER_FUEL_CTR_XFR | A330_FUEL_CTR_XFR |
| AIRLINER_FUEL_ENG1_L1 | A330_FUEL1L1 |
| AIRLINER_FUEL_ENG1_L2 | A330_FUEL1L2 |
| AIRLINER_FUEL_ENG1_LSTBY | A330_FUEL1LSTBY |
| AIRLINER_FUEL_ENG2_R1 | A330_FUEL2R1 |
| AIRLINER_FUEL_ENG2_R2 | A330_FUEL2R2 |
| AIRLINER_FUEL_ENG2_RSTBY | A330_FUEL2RSTBY |
| AIRLINER_FUEL_MODE | A330_FUEL_TRIM_MODE |
| AIRLINER_FUEL_TK_XFR | A330_FUEL_TK_XFR |
| AIRLINER_FUEL_TK_XFR_COVER | A330_FUEL_TK_XFR_COVER |
| AIRLINER_FUEL_XFEED | A330_FUEL_XFEED |

Not offered (2):

- AIRLINER_FUEL_FEED_TOGGLE
- AIRLINER_FUEL_FEED_TOGGLE_GAURD

### FWD (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_FWD_AGENT | A330_FWD_CARGO_AGENT |
| AIRLINER_FWD_AGENT_COVER | A330_FWD_CARGO_AGENT_COVER |
| AIRLINER_FWD_ISO_VALVE | A330_FWD_ISO |

### GND (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_GND_COOL | A330_GND_COOL |
| AIRLINER_GND_CTL | A330_CVR_GND_CTL |

Not offered (1):

- AIRLINER_GND_HF_DATA

### GPWS (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_GPWS_SYS | A330_GPWS_SYS |
| AIRLINER_GPWS_TERR | A330_GPWS_TERR |

### GRAVITY (4 events)

Not offered (4):

- AIRLINER_GRAVITY_GEAR_LEFT_GAURD
- AIRLINER_GRAVITY_GEAR_OUTER_GAURD
- AIRLINER_GRAVITY_GEAR_RIGHT_GAURD
- AIRLINER_GRAVITY_GEAR_TOGGLE

### HOT (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_HOT_AIR | A330_CARGO_HOT_AIR |
| AIRLINER_HOT_AIR1 | A330_HOT_AIR1 |
| AIRLINER_HOT_AIR2 | A330_HOT_AIR2 |

### HYD (19 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_HYD_BLUE | A330_HYD_BLUE |
| AIRLINER_HYD_BLUE_COVER | A330_HYD_BLUE_COVER |
| AIRLINER_HYD_BLUE_ELEC | A330_HYD_BLUE_ELEC_ON |
| AIRLINER_HYD_BLUE_ELEC_COVER | A330_HYD_BLUE_ELEC_COVER |
| AIRLINER_HYD_BLUE_OFF | A330_HYD_BLUE_ELEC_OFF |
| AIRLINER_HYD_GREEN | A330_HYD_GREEN |
| AIRLINER_HYD_GREEN_COVER | A330_HYD_GREEN_COVER |
| AIRLINER_HYD_GREEN_ELEC | A330_HYD_GREEN_ELEC_ON |
| AIRLINER_HYD_GREEN_ELEC_COVER | A330_HYD_GREEN_ELEC_COVER |
| AIRLINER_HYD_GREEN_ENG2 | A330_HYD_GREEN_ENG2 |
| AIRLINER_HYD_GREEN_ENG2_COVER | A330_HYD_GREEN_ENG2_COVER |
| AIRLINER_HYD_GREEN_OFF | A330_HYD_GREEN_ELEC_OFF |
| AIRLINER_HYD_RAT_MAN | A330_RAT |
| AIRLINER_HYD_RAT_MAN_COVER | A330_RAT_COVER |
| AIRLINER_HYD_YELLOW | A330_HYD_YELLOW |
| AIRLINER_HYD_YELLOW_COVER | A330_HYD_YELLOW_COVER |
| AIRLINER_HYD_YELLOW_ELEC | A330_HYD_YELLOW_ELEC_ON |
| AIRLINER_HYD_YELLOW_ELEC_COVER | A330_HYD_YELLOW_ELEC_COVER |
| AIRLINER_HYD_YELLOW_OFF | A330_HYD_YELLOW_ELEC_OFF |

### INR (4 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_INR_TK_L | A330_INR_TK_L |
| AIRLINER_INR_TK_L_COVER | A330_INR_TK_L_COVER |
| AIRLINER_INR_TK_R | A330_INR_TK_R |
| AIRLINER_INR_TK_R_COVER | A330_INR_TK_R_COVER |

### ISIS (7 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_ISIS_BUGS | A330_ISIS_BUGS |
| AIRLINER_ISIS_LS | A330_ISIS_LS |
| AIRLINER_ISIS_RST | A330_ISIS_RST |

Not offered (4):

- AIRLINER_ISIS_BARO_INNER
- AIRLINER_ISIS_BARO_OUTER
- AIRLINER_ISIS_MINUS
- AIRLINER_ISIS_PLUS

### LDG (3 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_LDG_ELEV | A330_LDG_ELEV |

Not offered (2):

- AIRLINER_LDG_SYS_TOGGLE
- AIRLINER_LDG_SYS_TOGGLE_GAURD

### MAN (6 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_MAN_START_1 | A330_MAN_START1 |
| AIRLINER_MAN_START_1_COVER | A330_MAN_START1_COVER |
| AIRLINER_MAN_START_2 | A330_MAN_START2 |
| AIRLINER_MAN_START_2_COVER | A330_MAN_START2_COVER |

Not offered (2):

- AIRLINER_MAN_ON
- AIRLINER_MAN_ON_COVER

### MASK (2 events)

Not offered (2):

- AIRLINER_MASK_MAN_BUTTON
- AIRLINER_MASK_MAN_GAURD

### MCU (15 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_MCU_ALT | left out: the FCU window sets the altitude through the INI_ALTITUDE_DIAL variable |
| AIRLINER_MCU_ALTSELECT | left out: set by FCU window (altitude knob step, 100 or 1000 feet) |
| AIRLINER_MCU_ALT_PULL | left out: the FCU window's altitude knob pull is offered through the INI_FCU_ALTITUDE_PULL_COMMAND press flag |
| AIRLINER_MCU_ALT_PUSH | left out: the FCU window's altitude knob push is offered through the INI_FCU_ALTITUDE_PUSH_COMMAND press flag |
| AIRLINER_MCU_HDG | left out: the FCU window sets the heading through the INI_HEADING_DIAL variable |
| AIRLINER_MCU_HDG_PULL | left out: the FCU window's heading knob pull is offered through the INI_FCU_SELECTED_HEADING_BUTTON press flag |
| AIRLINER_MCU_HDG_PUSH | left out: the FCU window's heading knob push is offered through the INI_FCU_MANAGED_HEADING_BUTTON press flag |
| AIRLINER_MCU_SPEED | left out: the FCU window sets the speed or Mach through the INI_AIRSPEED_DIAL variable |
| AIRLINER_MCU_SPEED_PULL | left out: the FCU window's speed knob pull is offered through the INI_FCU_SELECTED_SPEED_BUTTON press flag |
| AIRLINER_MCU_SPEED_PUSH | left out: the FCU window's speed knob push is offered through the INI_FCU_MANAGED_SPEED_BUTTON press flag |
| AIRLINER_MCU_VS | left out: the FCU window sets the vertical speed through the INI_VVI_DIAL variable |
| AIRLINER_MCU_VS_PULL | left out: pressed by FCU window (V/S knob pull) |
| AIRLINER_MCU_VS_PUSH | left out: pressed by FCU window (V/S knob push, with its own push action) |

Not offered (2):

- AIRLINER_MCU_BRT_KNOB
- AIRLINER_MCU_INT_KNOB

### N1 (4 events)

Not offered (4):

- AIRLINER_N1_MODE_1
- AIRLINER_N1_MODE_1_COVER
- AIRLINER_N1_MODE_2
- AIRLINER_N1_MODE_2_COVER

### NWS (2 events)

Not offered (2):

- AIRLINER_NWS_BUTTON
- AIRLINER_NWS_BUTTON_COVER

### OXY (6 events)

Not offered (6):

- AIRLINER_OXY_TEST_BLACK
- AIRLINER_OXY_TEST_BLACK_CPT
- AIRLINER_OXY_TEST_BLACK_FO
- AIRLINER_OXY_TEST_RED
- AIRLINER_OXY_TEST_RED_CPT
- AIRLINER_OXY_TEST_RED_FO

### PRINTER (3 events)

Not offered (3):

- AIRLINER_PRINTER_OFF
- AIRLINER_PRINTER_SLEW
- AIRLINER_PRINTER_TEST

### RAM (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_RAM_AIR | A330_RAM_AIR |
| AIRLINER_RAM_AIR_COVER | A330_RAM_AIR_COVER |

### SEAT (4 events)

Not offered (4):

- AIRLINER_SEAT_ARMREST_HEIGHT_CAPT
- AIRLINER_SEAT_ARMREST_HEIGHT_FO
- AIRLINER_SEAT_ARMREST_PITCH_CAPT
- AIRLINER_SEAT_ARMREST_PITCH_FO

### TCAS (15 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_TCAS_ABV | A330_TCAS_TRAFFIC |
| AIRLINER_TCAS_ALT | A330_XPDR_ALT_RPTG |
| AIRLINER_TCAS_ATC | A330_XPDR_SYSTEM |
| AIRLINER_TCAS_IDENT | A330_XPDR_IDENT |
| AIRLINER_TCAS_MODE | A330_XPDR_MODE |
| AIRLINER_TCAS_STBY | A330_TCAS_MODE |

Not offered (9):

- AIRLINER_TCAS_1
- AIRLINER_TCAS_2
- AIRLINER_TCAS_3
- AIRLINER_TCAS_4
- AIRLINER_TCAS_5
- AIRLINER_TCAS_6
- AIRLINER_TCAS_7
- AIRLINER_TCAS_CLR
- AIRLINER_TCAS_ZERO

### VALVE (2 events)

Not offered (2):

- AIRLINER_VALVE_SEL
- AIRLINER_VALVE_SEL_GAURD

### VENT (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_VENT_CAB | A330_CAB_FANS |
| AIRLINER_VENT_EXTRACT | A330_EXTRACT |

### VOR (2 events)

Not offered (2):

- AIRLINER_VOR_TOGGLE1
- AIRLINER_VOR_TOGGLE2

### WING (2 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_WING_ICE | A330_WING_ANTI_ICE |
| AIRLINER_WING_TOGGLE | A330_WING_LT |

### WX (6 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_WX_GAIN | A330_WX_GAIN |
| AIRLINER_WX_MODE | A330_WX_MODE |
| AIRLINER_WX_PWS | A330_WX_PWS |
| AIRLINER_WX_SYS | A330_WX_SYS |
| AIRLINER_WX_TILT | A330_WX_TILT |

Not offered (1):

- AIRLINER_WX_CTRL

### DOOR (5 events)

Not offered (5):

- DOOR_LOCK_BACK
- DOOR_LOCK_BULK
- DOOR_LOCK_FRONT
- DOOR_LOCK_LEFT
- DOOR_LOCK_RIGHT

### UNKNOWN (30 events)

Not offered (30): UNKNOWN_A330_GEAR_FRONT_MAIN, UNKNOWN_A330_GEAR_MAIN_STRUT_LEFT_1, UNKNOWN_A330_GEAR_MAIN_STRUT_RIGHT_1, UNKNOWN_A330_GEAR_M_TIRE_LF, UNKNOWN_A330_GEAR_M_TIRE_LR, UNKNOWN_A330_GEAR_M_TIRE_RF, UNKNOWN_A330_GEAR_M_TIRE_RR, UNKNOWN_A330_GEAR_SHOCKABSORBER_FRONT, UNKNOWN_A330_GEAR_SHOCKABSORBER_ROD_LEFT_1, UNKNOWN_A330_GEAR_SHOCKABSORBER_ROD_RIGHT_1, UNKNOWN_A330_WING_INNER_FLAP_LEFT, UNKNOWN_A330_WING_INNER_FLAP_RIGHT, UNKNOWN_CHOCKS, UNKNOWN_COVER_LEFT, UNKNOWN_COVER_RIGHT, UNKNOWN_DOOR1L, UNKNOWN_DOOR1R, UNKNOWN_DOOR2L, UNKNOWN_DOOR2R, UNKNOWN_PITOT_COVERS, UNKNOWN_SKEL_ELEVATOR_LEFT, UNKNOWN_SKEL_ELEVATOR_RIGHT, UNKNOWN_SKEL_RUDDER, UNKNOWN_TIRE_NOSE_STILL, UNKNOWN_WING_LEFT_CHECKBOX_AILERON_INNER, UNKNOWN_WING_LEFT_CHECKBOX_AILERON_OUTER, UNKNOWN_WING_LEFT_CHECKBOX_INNER, UNKNOWN_WING_RIGHT_CHECKBOX_AILERON_INNER, UNKNOWN_WING_RIGHT_CHECKBOX_AILERON_OUTER, UNKNOWN_WING_RIGHT_CHECKBOX_INNER.

### Groups with one event (76 events)

| Event | In today's map |
| --- | --- |
| AIRLINER_ADIR1 | A330_ADR1 |
| AIRLINER_ADIR2 | A330_ADR2 |
| AIRLINER_ADIR3 | A330_ADR3 |
| AIRLINER_ADIRS1_MODE | A330_IRS1_MODE |
| AIRLINER_ADIRS2_MODE | A330_IRS2_MODE |
| AIRLINER_ADIRS3_MODE | A330_IRS3_MODE |
| AIRLINER_ALT_PUSH | left out: pressed by FCU window (ALT hold) |
| AIRLINER_ANNLT_TOGGLE | A330_ANN_LT |
| AIRLINER_ANTISKD | A330_ANTISKID |
| AIRLINER_AP1_PUSH | left out: the FCU window's AP1 button is offered through the INI_AP1_BUTTON press flag |
| AIRLINER_AP2_PUSH | left out: the FCU window's AP2 button is offered through the INI_AP2_BUTTON press flag |
| AIRLINER_APPR_PUSH | left out: the FCU window's APPR button is offered through the INI_APPROACH_BUTTON press flag |
| AIRLINER_ATHR_PUSH | left out: pressed by FCU window (A/THR) |
| AIRLINER_ATT_HDG_SELECT | A330_ATT_HDG |
| AIRLINER_AUDIO_SELECT | A330_AUDIO_SW |
| AIRLINER_BEACON_TOGGLE | A330_BEACON |
| AIRLINER_BRK_FAN | A330_BRAKE_FAN |
| AIRLINER_BULK_ISO_VALVE | A330_BULK_ISO |
| AIRLINER_CABIN_TEMP | A330_CABIN_TEMP |
| AIRLINER_CTL_TOGGLE | A330_DOME |
| AIRLINER_DFDR_EVENT | A330_DFDR_EVENT |
| AIRLINER_ENG_START | A330_ENG_MODE |
| AIRLINER_FLAPS | left out: the Flaps and Speedbrake panel's flap row drives the lever through K:FLAPS_SET |
| AIRLINER_FLAP_MODE | A330_GPWS_FLAP |
| AIRLINER_FM_SELECT | A330_FM_SW |
| AIRLINER_GEAR_LEVER | left out: the Landing Gear panel's gear row drives the lever through K:GEAR_DOWN / K:GEAR_UP |
| AIRLINER_GS_MODE | A330_GPWS_GS |
| AIRLINER_IR1 | A330_IR1 |
| AIRLINER_IR2 | A330_IR2 |
| AIRLINER_IR3 | A330_IR3 |
| AIRLINER_LAND_RECOVERY | A330_LAND_RECOVERY |
| AIRLINER_LDGLIGHT_TOGGLE | A330_LANDING_LT |
| AIRLINER_LOC_PUSH | left out: the FCU window's LOC button is offered through the INI_LOCALIZER_BUTTON press flag |
| AIRLINER_MECH_CALL | A330_MECH_CALL |
| AIRLINER_METRIC | left out: set by FCU window (metric altitude toggle) |
| AIRLINER_MODE_SEL | A330_PRESS_MODE |
| AIRLINER_NAVLOGO_TOGGLE | A330_NAV_LOGO |
| AIRLINER_NOSMOKING_TOGGLE | A330_NO_SMOKING |
| AIRLINER_OXYGEN_CREW | A330_CREW_OXY |
| AIRLINER_PACK1 | A330_PACK1 |
| AIRLINER_PACK2 | A330_PACK2 |
| AIRLINER_PACK_FLOW | A330_PACK_FLOW |
| AIRLINER_PARKINGBRAKE | left out: set by parking brake control |
| AIRLINER_PROBE_HEAT | A330_PROBE_HEAT |
| AIRLINER_RWYTURN_TOGGLE | A330_RWY_TURNOFF |
| AIRLINER_SEATBELTS_TOGGLE | A330_SEAT_BELTS |
| AIRLINER_SPDMACH | left out: set by FCU window (speed/Mach toggle) |
| AIRLINER_SPOILER_LEVER | left out: the Flaps and Speedbrake panel's speedbrake row drives the lever through K:SPOILERS_SET, and its ground spoilers row through K:SPOILERS_ARM_ON / K:SPOILERS_ARM_OFF |
| AIRLINER_STBYCOMPASS_LIGHT | A330_STBY_COMPASS_LT |
| AIRLINER_STROBE_TOGGLE | A330_STROBE |
| AIRLINER_TAXILIGHT_TOGGLE | A330_NOSE_LT |
| AIRLINER_XBLEED | A330_XBLEED |

Not offered (24): AIRLINER_ACMS_PRINT, AIRLINER_AIRCOND_RESET, AIRLINER_CAB_REST, AIRLINER_CKPT_DOOR_VIDEO, AIRLINER_COCKPITDOOR, AIRLINER_CTR_VISOR_BASE, AIRLINER_ELEVATORTRIM, AIRLINER_FLT_RESET, AIRLINER_HDVS, AIRLINER_IFEC, AIRLINER_INTEG_LT_KNOB, AIRLINER_NORTH_REF, AIRLINER_PAPER_ALARM, AIRLINER_PAX_SYS, AIRLINER_RUDDER_TRIM, AIRLINER_STBY_OXY_TEST, AIRLINER_STORM_TOGGLE, AIRLINER_SVCE_OVRD, AIRLINER_TMR_RESET, AIRLINER_TRIM_RESET, AIRLINER_TURB_DAMP, AIRLINER_VIDEO_BUTTON, AIRLINER_VS_CTL, AIRLINER_WASTE_FO.

## Part 2: counts by group

Groups with more than one event and something not offered. Every other group of that size is fully in the map or left out.

| Group | Events | Not offered |
| --- | --- | --- |
| FO | 103 | 91 |
| CPT | 103 | 63 |
| COM3 | 59 | 59 |
| UNKNOWN | 30 | 30 |
| TCAS | 15 | 9 |
| OXY | 6 | 6 |
| DOOR | 5 | 5 |
| EMER | 5 | 4 |
| EVAC | 4 | 4 |
| GRAVITY | 4 | 4 |
| ISIS | 7 | 4 |
| N1 | 4 | 4 |
| SEAT | 4 | 4 |
| PRINTER | 3 | 3 |
| CARGO | 5 | 2 |
| CLOCK | 5 | 2 |
| CMC1 | 2 | 2 |
| ENGINE | 3 | 2 |
| FLOOD | 2 | 2 |
| FUEL | 15 | 2 |
| LDG | 3 | 2 |
| MAN | 6 | 2 |
| MASK | 2 | 2 |
| MCU | 15 | 2 |
| NWS | 2 | 2 |
| VALVE | 2 | 2 |
| VOR | 2 | 2 |
| APU | 7 | 1 |
| COCKPIT | 2 | 1 |
| ENG1 | 8 | 1 |
| ENG2 | 8 | 1 |
| GND | 3 | 1 |
| WX | 6 | 1 |

Groups of one event that is not offered (24): ACMS, AIRCOND, CAB, CKPT, COCKPITDOOR, CTR, ELEVATORTRIM, FLT, HDVS, IFEC, INTEG, NORTH, PAPER, PAX, RUDDER, STBY, STORM, SVCE, TMR, TRIM, TURB, VIDEO, VS, WASTE.

Totals: 649 events, 271 in the map, 32 left out, 346 not offered.

## Part 3: the app's A32NX and Headwind A330 panel rows with no A330 match

This is the list plan 04 Task 5 works through; it is not a list of things to add now. It compares by function, not by label (the A32NX's "Strobe" matches the A330's `A330_STROBE`). "No event" means the catalogue above has no event for the function. "Stock event" marks a control those aircraft drive through a simulator event that is not an input event, so no input-event count can find it; the A330 may offer it the same way. A "candidate event" is a catalogued event in the not-offered list whose name suggests the same function. It is a guess from the name only, nothing is measured; Task 5 measures it or drops it.

The Headwind A330's panels are the A32NX's: the app's Headwind A330 definition inherits the A32NX panel list and changes only three rows (the second and third landing-light rows, and the two glareshield brightness knobs, which it drops). So the lists below hold for both aircraft. Those three rows all have an A330 match.

Panels the A330 reaches only through its own definition (the FCU, gear, autobrake, parking brake, flaps and speedbrake) are in the map's own panels, not compared here row by row, except where the A32NX has a row the A330 does not offer.

### Overhead

- ELEC: emergency generator 1 line (no event); emergency generator test (candidate event, a guess from its name: `AIRLINER_EMER_GEN_TEST_BUTTON`, with its guard); external power available (a read-out; the A330 map has none).
- APU: autoexiting test (no event); autoexiting reset (candidate event, a guess from its name: `AIRLINER_APU_EXTING_RESET`).
- Oxygen: masks deployed, passenger oxygen light (read-outs, no A330 row); oxygen timer reset (no event). Candidate event, a guess from its name: `AIRLINER_MASK_MAN_BUTTON` with its guard, the `AIRLINER_OXY_TEST_*` events.
- Hydraulics: PTU and its fault light (no event); leak measurement, green, blue and yellow (no event, counted as one row below); the pump FAULT lights (read-outs; the A330 map has the pump rows only).
- Fuel: fuel mode select, manual (no event). Candidate event, a guess from its name: `AIRLINER_FUEL_FEED_TOGGLE` with its guard.
- Pressurization: manual cabin vertical-speed control (candidate event, a guess from its name: `AIRLINER_VS_CTL`, and `AIRLINER_VALVE_SEL` with its guard may be related; not shown to be).
- Ventilation: blower toggle (no event).
- Interior lighting: the pedestal, main panel, glareshield and overhead integral brightness knobs. Candidate events, a guess from their names: `AIRLINER_FLOOD_LT_PED_KNOB`, `AIRLINER_FLOOD_MAIN_PNL_KNOB`, `AIRLINER_INTEG_LT_KNOB`, `AIRLINER_MCU_BRT_KNOB`, `AIRLINER_MCU_INT_KNOB`. Whether the A32NX rows for these knobs are driven the same way is a guess to measure in Task 5.
- Recorder and miscellaneous: crew head set, recorder test, ELT on, ELT test and reset, DLS on (no event); avionics complete (no match found; `AIRLINER_CMC1` is not offered and is not shown to be the same).
- Flight Control Computers: FAC 1 and FAC 2 (no event); rudder trim reset and rudder trim left and right (stock events on those aircraft; candidate events, a guess from their names: `AIRLINER_RUDDER_TRIM`, `AIRLINER_TRIM_RESET`).
- Wipers: first officer rain repellent (candidate event, a guess from its name: `AIRLINER_FO_RAIN_RPL`).
- GPWS: flaps 3 mode and the GPWS test (no event).
- Calls: emergency call (candidate event, a guess from its name: `AIRLINER_EMER_CALL`, with its cover).
- Cockpit: cockpit door locked, door video (candidate events, a guess from their names: `AIRLINER_COCKPIT_DOOR_LOCK`, `AIRLINER_COCKPITDOOR`, `AIRLINER_CKPT_DOOR_VIDEO`); armrests and seat back (candidate events, a guess from their names: the `AIRLINER_SEAT_ARMREST_*` and `AIRLINER_CPT_LEFT_ARMREST`, `_RIGHT_ARMREST` events and their first officer twins).
- Evacuation: evacuation command, captain toggle and horn shut-off (candidate events, a guess from their names: `AIRLINER_EVAC_COMMAND` with its cover, `AIRLINER_EVAC_CPT_TOGGLE`, `AIRLINER_EVAC_HORN`).

### Glareshield

- FCU: expedite (no event); autopilot disconnect (no event); autothrust disconnect (candidate events, a guess from their names: `AIRLINER_ENG1_ATDISCO`, `AIRLINER_ENG2_ATDISCO`). The FCU knobs and buttons themselves are the definition's own panel (plan 05); their events are in the left-out list, offered through the FCU window's own flags and dials. Still not offered: `AIRLINER_MCU_BRT_KNOB` and `AIRLINER_MCU_INT_KNOB` (guess from the names: display brightness and integral light).
- EFIS, both sides: none missing.
- Warnings: none missing.

### Main instrument panel

- Autobrake: none missing (brake fans have a row).
- ISIS: baro mode (candidate events, a guess from their names: `AIRLINER_ISIS_BARO_INNER`, `AIRLINER_ISIS_BARO_OUTER`, `AIRLINER_ISIS_PLUS`, `AIRLINER_ISIS_MINUS`).
- Source switching: true or magnetic north reference (candidate event, a guess from its name: `AIRLINER_NORTH_REF`).
- Clock, system display, gear: none missing.

### Pedestal

- Flight controls and speed brake: none missing for the lever, ground spoilers and flaps (the definition drives them through stock events, see the left-out reasons). Speed brake slider and the on and off events are the app's A32NX panels' own helpers; no A330 match is needed.
- Thrust levers: all-engine and per-engine detent rows (stock events on those aircraft; candidate events, a guess from their names: `ENGINE_THROTTLE_1`, `ENGINE_THROTTLE_2`).
- Engines: none missing.
- ECAM control panel: none missing.
- Weather radar: multiscan auto and GCS auto (no event); candidate event, a guess from its name: `AIRLINER_WX_CTRL`, `AIRLINER_TURB_DAMP`.
- Transponder: transponder code (stock event on those aircraft; candidate events, a guess from their names: `AIRLINER_TCAS_1` to `AIRLINER_TCAS_7`, `AIRLINER_TCAS_CLR`, `AIRLINER_TCAS_ZERO`, which may be the transponder's keypad); the A32NX's datalink acknowledge is the A330's ATC message row.
- RMP: standby frequency, active frequency and swap for COM 1, 2 and 3 (stock events on those aircraft; candidate events, a guess from their names: `AIRLINER_CPT_COMM_MHZ`, `AIRLINER_CPT_COMM_KHZ`, their first officer twins and the whole `AIRLINER_COM3_*` group, 59 events).

### Size by panel

Rows with no A330 match: ELEC 3, APU 2, Oxygen 3, Hydraulics 4, Fuel 1, Pressurization 1, Ventilation 1, Interior lighting 4, Recorder and miscellaneous 6, Flight Control Computers 5, Wipers 1, GPWS 2, Calls 1, Cockpit 6, Evacuation 3, FCU 3, ISIS 1, Source switching 1, Thrust levers 3, Weather radar 2, Transponder 1, RMP 9. Of these, the stock-event rows (the ones no input-event count shows) are: rudder trim reset, rudder trim left and right, the three thrust lever detent rows, the transponder code and the nine RMP frequency rows.

## Panel sweep, 2026-11-27

### Conditions

Simulator: MSFS 2024 1.9.24.0. Aircraft: iniBuilds A330-200 VIP (GE), on the ground, engines off, stopped, parking brake set, external power on. Before the sweep the two batteries and the APU battery were switched to AUTO and external power A on, by calculator writes (main bus 28 V): ONE write each, and each came on, which fits the model below (one write, one press). The tool is `tools/a330-gen/PanelSweep` (its README): it writes through the app's own routes (SimConnect `SetInputEvent` by hash), reads each control back until it settles, and journals every control's starting value before its first write. The full run started at 21:29 and took about 13 minutes: 151 units (149 controls and 2 key families), none not reached, no SimConnect exception. Its files (the sweep table, its journal and the two restores) are kept outside the repository.

### Counts by verdict

- Read-only: 172 rows.
- Toggle: 73 controls.
- Dead: 10 controls.
- Already there: 2 controls.
- Lagged: 0. No settle took longer than 1.5 s.
- SimConnect exceptions: 0.

### The push-buttons that toggle

Finding, in plain words: 73 push-buttons are toggles under `SetInputEvent`, the route the app uses. Writing the same value twice flipped the read back. Every one started with its input event's own value at 0, whatever the switch showed.

Two patterns were measured.

The 9 controls where `SetInputEvent(0)` with the event at 0 flipped the read, and again flipped it back: `A330_FUEL1L1`, `A330_FUEL1L2`, `A330_FUEL1LSTBY`, `A330_FUEL2R1`, `A330_FUEL2R2`, `A330_FUEL2RSTBY` (the six engine-feed fuel pumps), `A330_CREW_OXY`, `A330_CPT_FD`, `A330_FO_FD`. Nothing else was sent to them, so a set of 1 from 0, and of 0 from 1, is not measured on these 9.

The other 64 controls: `SetInputEvent(1)` with the event at 0 flipped the read (in about 100 ms), and `SetInputEvent(1)` again, with the event at 1, flipped it back. The put-back then sent `SetInputEvent(0)` twice, and after the second the read was at its start. The put-back sends a second write only when the first did not leave the control at its start (its event's own value and its read both back); which of the two was not back is not recorded. The 64 are: A330_AC_ESS, A330_APU_BLEED, A330_APU_GEN, A330_BRAKE_FAN, A330_BULK_ISO, A330_BUS_TIE, A330_CAB_FANS, A330_CARGO_HOT_AIR, A330_COMMERCIAL, A330_CPT_LS, A330_CPT_ND_ARPT, A330_CPT_ND_CSTR, A330_CPT_ND_NDB, A330_CPT_ND_VOR, A330_CPT_ND_WPT, A330_CPT_TERR_ON_ND, A330_ENG1_ANTI_ICE, A330_ENG1_BLEED, A330_ENG2_ANTI_ICE, A330_ENG2_BLEED, A330_EXTRACT, A330_FADEC1, A330_FADEC2, A330_FO_LS, A330_FO_ND_ARPT, A330_FO_ND_CSTR, A330_FO_ND_NDB, A330_FO_ND_VOR, A330_FO_ND_WPT, A330_FO_TERR_ON_ND, A330_FUEL_TK_XFR, A330_FUEL_TRIM_MODE, A330_FUEL_XFEED, A330_GALLEY, A330_GEN1, A330_GEN2, A330_GPWS_FLAP, A330_GPWS_GS, A330_GPWS_SYS, A330_GPWS_TERR, A330_HOT_AIR1, A330_HOT_AIR2, A330_HYD_BLUE, A330_HYD_BLUE_ELEC_OFF, A330_HYD_BLUE_ELEC_ON, A330_HYD_GREEN, A330_HYD_GREEN_ELEC_OFF, A330_HYD_GREEN_ELEC_ON, A330_HYD_GREEN_ENG2, A330_HYD_YELLOW, A330_HYD_YELLOW_ELEC_OFF, A330_HYD_YELLOW_ELEC_ON, A330_INR_TK_L, A330_INR_TK_R, A330_LAND_RECOVERY, A330_PACK1, A330_PACK2, A330_PRIM1, A330_PRIM2, A330_PRIM3, A330_RAM_AIR, A330_SEC1, A330_SEC2, A330_WING_ANTI_ICE.

The trial at 23:05 (`--only A330_CPT_FD,A330_PACK1`, the same flight): the press by value built after the full run (`SetInputEvent(1)`, a 150 ms hold, `SetInputEvent(0)`) left both reads where they were. Both rows read `dead`: pack 1, one of the 64, and the captain's flight director, one of the 9. An earlier attempt of the same trial crashed inside SimConnect's own message handling before it wrote a row; the retry a minute later ran clean. The cause that fits the crash is the tool's own (a snapshot block shorter than its struct, read past the message's end), fixed since; the tool's README has the stack.

The one model that fits every result: every `SetInputEvent` to these events is a press, one flip, whatever the value. It reads each pair of writes above as two flips: the two sets of 1 on the 64, the two sets of 0 on the 9, the 64's put-back of two sets of 0, and the 23:05 press of a set of 1 then a set of 0, which cancelled. An earlier reading of the 64's put-back, that its first set of 0 changed nothing, overlooked the put-back's rule; the 23:05 trial rules it out. Only the parts above were measured; the rest is the model.

The app and the tool now press these 73 with ONE `SetInputEvent` of 1 and nothing after it, only when the control's read is known and differs from the pick.

Measured at 23:54 the same evening, after that change (`--only A330_PACK1,A330_CPT_FD`, the tool's own route): pack 1 (one of the 64) and the captain's flight director (one of the 9) each flipped on one set of 1 (read settled in about 100 ms) and flipped back on a second set of 1; both ended at their start. So the single set works on one key of each group. The other 71 are not yet pressed this way.

### Dead controls

Ten controls whose read did not move when written. The reasons below were guesses; all ten were measured on 2026-11-28 and none was dead in the aircraft (a wrong read for the pressure mode and the ADRs, a press the keys ignore for the rest: "Measured on 2026-11-28" below).

- `A330_ADR1`, `A330_ADR2`, `A330_ADR3`: the ADIRS selectors were off (cold IRS), so the ADR buttons may have had nothing to act on.
- `A330_PRESS_MODE` (pressurization MODE SEL): its read, `INI_CABIN_PRESS_MODE`, never moves. Plan 06 saw the same. A wrong read is the likeliest reason.
- `A330_MASTER_WARN`, `A330_MASTER_CAUT`: no warning or caution was active, so there was nothing to cancel.
- `A330_CPT_COM_VHF2`, `A330_CPT_COM_VHF3`, `A330_CPT_COM_HF1`, `A330_CPT_COM_HF2` (the radio panel's selection keys): the selected-radio read, `INI_SELECTED_RADIO_CPT`, stayed at VHF 1. Either the radio panel's state blocked them or the read is wrong.

Already there (the control was at the position being tried): `A330_CPT_COM_VHF1` and `A330_LDG_ELEV`.

### Read-only positions stay unproven

Every read-only position remains unproven. The tool checks the control's own read and, where a lamp or a simulator variable exists, that one. It cannot yet check a position by a display (an E/WD memo, an ECAM page), which needs the display reader. No position got an independent proof, so predictive windshear is still the only proven one (`tools/a330-gen/unproven.txt`).

### Putting the cockpit back

- The first restore (21:46) called all 165 controls "at start" and sent nothing. That was the tool's defect: it judged a push-button by its input event's own value, which rests at 0.
- The second restore (22:40, judging push-buttons by their read) stopped at pack 2: its press was the two-set press, which by the model above is two presses, so pack 2 did not come back. 105 of 165 were at start; 59 were not tried.
- The third restore (23:54, the single-set press) put back all 165. It pressed two controls, once each: pack 2 (`A330_PACK2`) and engine 1 bleed (`A330_ENG1_BLEED`), both started on and were off; the tool read both on after the press. Flap mode (`A330_GPWS_FLAP`) was never a leftover (the tool read it at its start each time).
- Not settled: the simulator-link MCP still read pack 2 and engine 1 bleed as 0 right after the 23:54 restore, while the tool read 1. The MCP has been wrong before on this aircraft (flap mode read 0 twice, then 1), so the tool's read is the likelier, but the owner should confirm both in the cockpit or in the app's Air Conditioning and Bleed Air panels.

### Measurement traps

- The simulator-link MCP's read of an L:var name can return 0 when it is wrong, not only on the first read. Several apparent flips during this session were that, so a check by that route needs a second read.
- The calculator route (the `_Set` form) toggles on every write. By the 23:05 trial the app's input-event route does too on these 73: every set is a press. Only the app's route is what the app uses; a calculator result is a lead, not the app's behaviour.

### Waiting list

What still has to be done, by the owner's session or someone with access:

1. The names file (plan 04 Task 1 Step 1): `control_names.json`, from someone with access to the private reference. Until then the map's labels are the generator's own.
2. The naming rule to hear (Task 3): the Electrical, ADIRS and Captain EFIS panels three ways (capitals as written; sentence case with the aircraft's abbreviations; digits set apart from letters). The owner rules.
3. The sweep, run again (Task 4 Step 4):
   - the 73 push-buttons that toggle, each pressed and pressed back with the one-set press (it has not met the simulator yet);
   - the denied controls by hand, one at a time, each with the owner's go-ahead (item 9 has the push-buttons among them);
   - the proofs the display reader gives (E/WD memos, ECAM pages);
   - the APU-bleed pass (`--pass apu-bleed`, the APU started by hand first).

   Questions the code review raised, by key:
   - `A330_XPDR_MODE` and `A330_TCAS_MODE`: the transponder and TCAS selectors may be crossed.
   - `A330_EFIS_DMC`: Normal at 0.
   - `A330_CLOCK_RST`: the clock's elapsed-time reset, spring-loaded on Airbus clocks.
   - The fuel pumps: left pump 1 reads OUTER, right pump 1 reads INNER. (Left pump 1 measured 2026-11-28: its OUTER switch variable is the running pump's.)
   - `A330_PRESS_MODE`. (Measured and fixed 2026-11-28.)
   - The radio panel's selected radio. (Measured and fixed 2026-11-28.)
   - `A330_CPT_BARO_UNIT` and `A330_FO_BARO_UNIT`: the read is the control's own event.
   - The parking brake's direction.
   - The landing and nose light position words (`A330_NOSE_LT`).
   - `A330_DOME` and the wipers (`A330_CPT_WIPER`, `A330_FO_WIPER`).
   - Every guarded control with its guard closed: does the aircraft refuse it?
4. The ADIRS selectors (measured 2026-11-19: input 1 on each put all three in NAV): the sweep denied them. Move them by hand, then run the ADR buttons again. (The ADR buttons were measured 2026-11-28 without the IRS: their own `INI_ADRn_BUTTON` follows a press whatever the IRS.)
5. Put back by hand: pack 2 on, then `--restore` again for the rest (engine 1 bleed among them). (Moot on 2026-11-28: the simulator had been restarted, and both packs and both engine bleeds read on.)
6. The order capture (Task 6 Step 1): the simulator's own procedures in order, with the private reference, to make `procedure_order.json`.
7. Measurement items the code relies on:
   - Each control's settle time: a pick is read back after a fixed 1.5 s until then.
   - The weather radar tilt scale: its read `B:AIRLINER_WX_TILT` and its input share the 0 to 30 scale; whether the label at 0 says "0 degrees" or "Level".
   - The master warning and caution variable names: `INI_MASTER_WARNING_ACTIVE` measured 2026-11-28 (the engine fire test); `INI_MASTER_CAUTION_ACTIVE`, its twin, still unmeasured.
   - The speedbrake lever's travel time: the 3 s quiet is unmeasured.
   - That NVDA reads a focused combo's snap-back once when the aircraft ignored a pick.
   - That the transmit keys (PA, CAB, INT) select audio and ring no call. (INT measured 2026-11-28: transmit channel 6, nothing else moved. PA and CAB not tried.)
   - The temperature and landing elevation ranges: the sliders say 0 to 100 until measured.
8. Owner decision on the deny list: whether to deny FADEC ground power, the generators and crew oxygen (the sweep drove `A330_FADEC1`, `A330_FADEC2`, `A330_GEN1`, `A330_GEN2` and `A330_CREW_OXY`), and the autobrake.
9. The denied push-buttons of the same build. They keep `mode: set` (a pick sets the position's input by value), but every push-button of this shape the sweep reached turned out to be a toggle, and the First Officer switches the batteries and external power. The keys and the L:var each reads:
   - `A330_BAT1` (BAT 1): `INI_OVHD_ELEC_BAT_1_PB_IS_AUTO`.
   - `A330_BAT2` (BAT 2): `INI_OVHD_ELEC_BAT_2_PB_IS_AUTO`.
   - `A330_APU_BAT` (APU BAT): `INI_OVHD_ELEC_BAT_3_PB_IS_AUTO`.
   - `A330_EXT_A` (EXT A): `INI_GEN_EXT_A_ONLINE`.
   - `A330_EXT_B` (EXT B): `INI_GEN_EXT_B_ONLINE`.
   - `A330_IR1`, `A330_IR2`, `A330_IR3` (IR 1 to 3): `INI_IR1_STATE`, `INI_IR2_STATE`, `INI_IR3_STATE`. Switching an IR off loses its alignment.
   - `A330_APU_MASTER` (the APU master): `INI_APU_MASTER_SWITCH`.

   The check, for each one, with the owner's go-ahead:
   - Press it once through the app's route: one pick of its other position in its panel row.
   - Read its L:var, then again after a pause of about 2 s.
   - Press it back the same way, and read the L:var twice again, with the same pause.
   - Each press should leave the L:var at the picked position on both reads; one that does not is a finding.
   - A press each way cannot tell a toggle from a set by value: only writing the same value twice can, as the sweep did on the 73. That is a further step, with its own go-ahead. A key found toggling joins the 73 (`mode: toggle`, `press: 1`).

## Measured on 2026-11-28 (on the ground, powered)

MSFS 2024 1.9.24.0, A330-200 VIP (GE), parked, engines off, batteries 1, 2 and APU on and external power A on (switched on by Claude for the test). The owner tested the app's build of the day by ear; Claude measured, with the owner's go-ahead for every write.

### Method

- Every L:var with its value, dumped before and after one write and diffed. FSUIPC7's WAPI (`fsuipcw_getLvarValues`) lists all 5,843 L:vars the simulator holds, 2,718 of them `INI_*`. MobiFlight's list stops at 1,000, and GSX's own fill it, so none of the A330's showed there. One dump takes about 10 s. The dump tool is not in this repository.
- Writes went through the simulator-link MCP's calculator path. A write repeated with the same text is dropped by MobiFlight, so a repeat varied its text (`1.0` for `1`).
- A further case of the read trap above: the MCP read `INI_SPOILERS_HANDLE_POSITION` as 0 while the lever was at half; the dump read 0.5.
- Names are compared without case: the aircraft writes some in mixed case (`INI_Airspeed_Dial`), and the app's upper-case names reach them.

### What moved, by control

- Speedbrake lever: `K:SPOILERS_SET` 0, 8192 and 16383 moved `INI_SPOILERS_HANDLE_POSITION` to 0, 0.5 and 1.0 (also `INI_SPOILERS_SIM_HANDLE_POS`; `INI_SPDBRK_POS` read 1, 2 and 3, and 0 when armed). The stock SPOILERS HANDLE POSITION stayed 0 at every position. The owner heard the lever move on the app's pick and on a keybind, with nothing said. Fixed in fc2dac8e2; heard by the owner afterwards.
- Ground spoilers: `K:SPOILERS_ARM_ON` set `INI_SPOILERS_ARMED` to 1 (`K:SPOILERS_ARM_OFF`, 0). The stock SPOILERS ARMED stayed 0. Fixed in fc2dac8e2.
- Flaps: `K:FLAPS_SET` 4096 moved the stock FLAPS HANDLE INDEX to 1, and `INI_FLAPS_HANDLE_INDEX` with it. Today's read is right.
- Fuel pump left 1 (`A330_FUEL1L1`): one set of 1 moved `INI_OUTER_TANK_LEFT` to 1, `INI_OUTER_TANK_LEFT_PUMP_ON` to 1 and `INI_TR2_AMPS` from 58.5 to 66.5 (the pump's load); the next set put all three back. So 1 = On is the running pump. The other pumps have the same three variables (`..._PUMP_ON`, `..._LOW_PRESSURE`), candidates for their proof.
- Cabin pressure MODE SEL (`A330_PRESS_MODE`): the First Officer's preflight sent one set to `AIRLINER_MODE_SEL` and `INI_CABIN_MAN_PRESS` went from 0 to 1 (MANUAL), while the map's read, `INI_CABIN_PRESS_MODE`, stayed 0. One more set returned it to 0. So it toggles, and the map read a variable that never moves, called it Manual, and the First Officer pressed it into MANUAL on every flight. Fixed in 7ce90f8cd; the owner's rerun said "already set" and the read stayed 0.
- ADR 1 to 3: a set of 1 moved `INI_ADRn_BUTTON` from 1 to 0, a second set of 1 back to 1. `INI_ADRn_STATE`, the map's read, stayed 0: whether the ADR runs, 0 with the IRS off. Toggles. Fixed in 7ce90f8cd.
- Radio panel selection keys: `_Push` then `_Release` on VHF 2 moved nothing. A set of 1 moved `INI_SELECTED_RADIO_CPT` to 2, 3, 4, 5 and 1 for VHF 2, VHF 3, HF 1, HF 2 and VHF 1. Tuning the first officer's radio lit `INI_CPT_COM_SEL` and `INI_FO_COM_SEL` (VHF 3: `INI_COM3_COM_SEL`). Fixed in 7ce90f8cd.
- Audio panel transmit keys: `_Push` then `_Release` on VHF 2 moved nothing. A set of 1 moved `INI_CPT_TRANSMIT_CHANNEL` to 2, 3, 4, 5 and 6 for VHF 2, VHF 3, HF 1, HF 2 and interphone, and 1 for VHF 1; nothing else moved, so interphone rang no call. CAB and PA were not tried. Fixed in 7ce90f8cd. `INI_CPT_TRANSMIT_CHANNEL` could be these keys' state row.
- Master warning: holding the engine fire test (`_Push`) set `INI_ENG_FIRE_TEST`, `INI_MASTER_WARNING_ACTIVE` and its four lamps to 1. `_Push` then `_Release` of `AIRLINER_CPT_MASTER_WARN` changed nothing; a set of 1 returned `INI_MASTER_WARNING_ACTIVE` and the lamps to 0. Master caution: switching the APU battery off raised no caution this time, so its press is its twin's, unmeasured. Fixed in 7ce90f8cd.
- The clock's CHR key: `_Push` then `_Release` moved no L:var. `INI_CHRONO_*` look like the glareshield chrono's by name (unmeasured). Its "pressed" stays.
- Predictive windshear at OFF on the ground: the display reader's E/WD frame showed no PRED W/S OFF memo, only ELEC APU BAT OFF, PARK BRK and ELEC EXT PWR. The memo was seen in flight (2026-11-22), so its proof stays a flight's.
- The First Officer's preflight (the owner's run, before the fix): every write landed where its step meant (strobes AUTO, no smoking AUTO, emergency exit lights ARM, crew oxygen ON, both flight directors ON, TCAS traffic ALL), except cabin pressure.

### The app's names against the aircraft's

Every `INI_*` name the app uses exists in the aircraft, except three read-outs in plan 10's file: `INI_F_SPEED`, `INI_S_SPEED` and `INI_GREENDOT_SPEED` were not in the aircraft's list at load and read 0. The aircraft's own are `FCPC_F_SPEED`, `FCPC_S_SPEED` and `FMGEC_GD_SPD` (147, 173 and 209 kt on the ground at the time).

The DCDUs have only `INI_DCDUn_BRIGHTNESS`, `_BRIGHTNESS_SWITCH` (DCDU 2's is spelt `BRIGHTNESSS`) and `_FAILURE`: no text, and the display reader's nine displays do not include them.

### Put back

All of the above, checked by a dump: no switch differed from before each test. Left as found or as needed: the cockpit powered, and the clock's CHR pressed once by Claude (its state cannot be read).

### Task 5, group 1: the radios and the squawk

Measured the same afternoon with a probe that keeps one WAPI client open and lists every L:var that changed after each scripted write (about 2 s a write). Built in 58de66994.

- The first officer's radio panel: `_Push` then `_Release` on VHF 1 moved nothing. A set of 1 moved `INI_SELECTED_RADIO_FO` to 1, 3, 4, 5 and 2 for VHF 1, VHF 3, HF 1, HF 2 and VHF 2, lighting the SEL flags as the captain's does.
- The first officer's transmit keys: a set of 1 moved `INI_FO_TRANSMIT_CHANNEL` to 1 to 6 for VHF 1 to 3, HF 1, HF 2 and interphone. A second set on the selected key returned it to 0, where it started.
- Transfer, both panels: `_Push` then `_Release` moved nothing. A set of 1 swapped `INI_COMn_FREQUENCY` and `INI_COMn_STBY_FREQUENCY`; a second set swapped them back.
- The COM tuning knobs (`CPT_COMM_MHZ`, `CPT_COMM_KHZ`, the first officer's the same): `_Inc` and `_Dec` with no value both turned them down one step. With a value, any set or `_Inc` above 0 turned one step up, 0 or below one step down. The MHz knob stops at 118; the kHz knob steps through the 8.33 kHz channel names (850, 840, 835, 830, 825, 815, 810, 805, 800).
- The stock events: `K:COM_STBY_RADIO_SET_HZ` and `K:COM2_STBY_RADIO_SET_HZ` set `INI_COM1_STBY_FREQUENCY` and `INI_COM2_STBY_FREQUENCY`; `K:COM1_RADIO_SWAP` and `K:COM2_RADIO_SWAP` swapped each radio. `K:COM3_STBY_RADIO_SET_HZ` moved nothing (COM 3 reads 0 active, the data radio). The stock COM variables read the same as the aircraft's.
- The transponder: `K:XPNDR_SET` moved TRANSPONDER CODE:1 from 2000 to 1200 and back. The keypad keys (`TCAS_1` to `TCAS_7`, `TCAS_ZERO`, `TCAS_CLR`) moved no L:var and left the code at 2000, by set and by `_Push` then `_Release`, with the transponder in standby. The transponder's own code entry is not visible as a variable; whether the keypad works with the transponder on is not measured.

Put back: both COM radios at 124.850 active and standby, both selected radios and transmit channels as found, the squawk 2000.

### Through the app itself (2026-11-28, the owner's go-ahead to test without them)

Method: a local build of the day's code whose announcer also writes every announcement to an "announce" log (a one-line patch to the four announce entry points, built to a separate folder and reverted at once, never committed), driven through Windows UI Automation without moving focus: the section and panel lists selected, a button invoked, a typed field set and Enter posted to it, a combo moved by posted arrow keys as a pilot moves a closed combo. The aircraft's side read by the variable dump or a background watcher. NVDA's own log is off and was left so.

- COM 1 standby typed 121.5: "Standby frequency set to 121.500", the panel's standby row 121.500. Typed 124.850: back.
- COM 1 active typed 118.7, before the fix: "Active frequency set to 118.700", but active 121.500 (the previous standby) and standby 124.850. The A330 applies a standby set 150 to 350 ms after it (the watcher: `INI_COM1_STBY_FREQUENCY` moved about 0.3 s later), and MainForm's generic path swaps 100 ms after the set. After the fix (cb9ebd5ff): active 118.700, standby 124.850, said once the active read it; typed 124.85 swapped back.
- Squawk typed 1200: "Squawk set to 1200", the row 1200, TRANSPONDER CODE:1 1200; 2000 back.
- The radio selection keys, both panels: each press read back once ("VHF 1", "VHF 2"), `INI_SELECTED_RADIO_*` following.
- ADR 1 Off and On: silent (a pick that landed), `INI_ADR1_BUTTON` 0 then 1.
- The engine fire test (held 5 s by the app) then master warning (silence): "Engine fire test pressed", "Master warning: On", the press cleared `INI_MASTER_WARNING_ACTIVE` within 2 s and read back "Off".
- The speedbrake's Ctrl+M row: with `A330_SPDBRK` in the saved A330 mute list (the settings file, backed up and restored byte for byte), a lever move to half said nothing; unmuted, "Spoilers 50 percent" and "Spoilers retracted".
- Group 2 (9d1b1e9b4): both chronos "Running", "Stopped", "Reset"; AM "On", "Off"; the captain's transmit "VHF 2", "Cabin", "VHF 1"; the first officer's "Cabin", "None"; its radio panel power Off and On (`INI_RMP2_STATE` 0, 1).
- Group 3 (f26f4c348): north reference True (state 1, RMI 204.6) and Magnetic (0, 201.1), the standby baro STD and QNH, nose wheel Towing and Normal, storm lights Off and On; the first officer's master warning "pressed". A trap of the test tool, not the app: opening and closing a combo's list through UI Automation committed its highlighted item (north reference's first True came from that).

### Task 5, groups 2 and 3: what the probe and the survey measured

- The glareshield chronos: a set steps `INI_CPT_CHONO_STATE` / `INI_FO_CHONO_STATE` (the aircraft's spelling) 0, 1, 2, 0; `INI_CPT_CHRONO` counts the seconds. `_Push` then `_Release` did nothing.
- AM: a set turns `INI_COMM_AM_CPT` / `_FO` on, the next off. Cabin transmit: channel 7. PA: nothing either way.
- The rain repellent: the captain's `_Push` set `INI_CPT_RAIN_RPLNT` and `_Release` cleared it (the map's push is right); a set did nothing; the first officer's did nothing either way.
- The first officer's EFIS DMC: by value (`INI_EFIS_DMC_NORM_STATE_FO`), loaded at 2; not offered while the captain's position names are unproven.
- The volume knobs and reception buttons: `_Push` and `_Release` did nothing; a set stores the value written (`XMLVAR_VHF_1_VOLUME_CPT` took 0.5 and 50 alike; `XMLVAR_VHF_2_CPT_SWITCH_DOWN` 0 or 1). Not offered until the scale is known.
- The survey (84 events; MAN ON, the emergency generator test, the guarded valve selector and the CMC left out of it as possibly the RAT or worse; evacuation, masks, gravity gear, door locks and the emergency call never written): set by value with a variable of their own, and not yet offered: the cargo heat mode and preselect, the clock's GPS source and date button, the cockpit door switch (`INI_COCKPITDOOR`), the autoland light test, the DCDU, EFB and ND brightness (the ND and DCDU rockers 0 dim, 1 rest, 2 bright), the interphone/radio switches, the loudspeakers, the console, map, reading, flood, integral and MCU lighting (potentiometers 0 to 100), the crew oxygen mask tests and covers, the tiller disconnect, the ground HF data link, IFEC, the passenger system, service interphone override, the timer reset, the turbulence damper, the ECAM video, the cockpit door video, the waste system, the radar control side (`INI_WX_CTRL_SWITCH`), the two RMI VOR/ADF selectors, the rudder trim knob (a set of 0 turns it left, 1 is neutral: trim did not move with the hydraulics off), and the HDG-V/S / TRK-FPA toggle (`INI_TRACK_FPA_STATE`, the FCU's, plan 05's). Push-only: the APU extinguisher, cabin rest, flight reset and clock date buttons, the ISIS brightness keys. Nothing moved: the A/THR and sidestick disconnects (nothing engaged), N1 mode, the elevator trim wheel, the trim reset, the fuel feed and landing gear system switches behind their guards (the guards moved), the ISIS baro outer knob.
- Put back after the survey: every switch, by a dump against the one before it. Left different, visual only: the ECAM and E/WD brightness (full, were half), the EFB's brightness, the ISIS baro pressure value, the FCU track dial synced to the heading.

### Task 5, group 4: the radio panels' nav keys and the reception keys (b1e0afb58)

Measured 2026-11-28, same aircraft and state, with a full L:var dump before and after and every L:var diffed after each write; the simulator's own audio variables read through SimConnect.

- The radio panels' VOR, LS, ADF and BFO keys: `_Push` then `_Release` moved nothing, on the captain's and the first officer's alike. One set of 1 toggled `INI_COMM_<key>_CPT` / `_FO`, the next set back. So the captain's four and NAV, offered as push keys, did nothing from the app. The sweep could not see it: a push key with no read has nothing to judge (its four dead radio panel keys were the selection keys, above). Now toggles, pressed by one set.
- NAV: one set toggled `INI_CPT_RADIO_MODE` / `INI_FO_RADIO_MODE`; entering NAV set `INI_RMPn_ILS_STATE` and `INI_RMPn_VOR_STATE` to 1, and leaving it cleared the LS and ADF keys but left those two at 1 (put back by writing them, the only L:var writes of the day). The NAV guard's set moved no L:var; NAV worked with it set open. Both sides' NAV are in the sweep's deny list.
- The reception keys: a set stores the value written in `XMLVAR_<channel>_<side>_SWITCH_DOWN` (0, 1, even 2), the channel's own variable for all 32 (HF 2's is `HF2_2`). At rest only the captain's VHF 1 was on. COM RECEIVE 1 to 3 followed the captain's VHF 1 to 3 and MARKER SOUND the captain's marker; COM RECEIVE 2 followed the first officer's VHF 2. NAV SOUND 1 and ADF SOUND 1 did not follow VOR 1 and ADF 1.
- The volume knobs: a set stores 0 to 100 (`XMLVAR_VHF_1_VOLUME_CPT` took 0.5, 1 and 100; -1 read 0, 150 read 100); `_Inc` and `_Dec` did nothing; COM VOLUME stayed 100 at 50. The loudspeakers the same (`INI_LOUDSPEAKER_1`, 0 to 100). Not offered: what the value does is unknown.
- The interphone/radio switch: `INI_CPT_INT_RAD_SWITCH` takes 0, 1 and 2 (-1 reads 0); at rest 0. Not offered: which value is INT, neutral and RAD is unknown.
- The EFIS DMC selectors: the captain's set moves `INI_EFIS_DMC_NORM_STATE` (today's read, right), the first officer's `INI_EFIS_DMC_NORM_STATE_FO`; at rest 0 and 2. `INI_EFIS_DMC_NORM_STATE_CPT` (2) moved with neither. The first officer's stays out until the names are proven.
- The first officer's rain repellent: `_Push` set `INI_FO_RAIN_RPLNT`, `_Release` cleared it, as the captain's (group 2's "did nothing" was a set).
- Through the app (the logging build): each captain key On and Off and NAV with its guard opened and closed, the first officer's VOR and BFO, the captain's VHF 2 and VHF 1 reception and the first officer's marker, each read back from the aircraft after the pick; the first officer's rain repellent said "First officer rain repellent pressed". A pick in a combo says nothing (the screen reader reads the combo); a change made outside the app (the probe's sets) was spoken: "First officer radio panel LS: On", "Captain receive VHF 2: On", and "Off" for each when put back.
- Put back: everything, by a dump against the first (only the throttle axis noise and the app's bridge probe counter differ).

## Measured on 2026-11-29 (A330-300)

MSFS 2024, the A330-300 (GE) (the earlier sections were measured on the A330-200 VIP), at KATL on the ground, engines off, the batteries and external power A on (switched on by Claude for the test), the ADIRS in NAV. The aircraft lists 647 input events (the catalogue's 649 were captured on the -200 VIP); 328 of the map's 332 controls were reached. The method: the app's own write route (the panel sweep tool) and calculator writes, every L:var the aircraft has diffed before and after each write, the display reader's E/WD, lower ECAM and ND frames (the PFD gave no frame), and the simulator's own variables. Each result below is what was written, what moved, and the verdict.

### Push-buttons written by hand, through the app's route

- Batteries 1 and 2 and the APU battery (from Off, cold): one write flipped the read, a second identical write flipped it back. The read settled in 2.1 to 2.3 s. Verdict: toggles.
- IR 1 to 3 (the ADIRS off, each IR read 1 at the start), external power A and B (a ground power unit available), the APU master: the same, one write flipped the read and the second flipped it back; the read settled in 100 ms. Verdict: toggles.
- All twelve now take the 73's shape (`mode: toggle`, `press: 1`, one set a press, only from a known read that differs); their positions' `input` values stay for the record. They stay in the sweep's deny list. Put back by two writes of 0 each.

### The full sweep

- 197 controls of 198 (86 and 111, in two runs, the second from the first officer's chrono): every one put back. Of the second run's 111: none not reached, 217 read-only positions, three toggling, two already where the sweep would have put them (VHF 1's selected radio and transmit). The one-set press flipped and flipped back every push-button it reached, in about 100 ms each, and no settle took over 1 s except the batteries from cold.
- Selectors the map wrote by value that toggle: `A330_NORTH_REF`, `A330_ISIS_BARO_STD` and `A330_NWS_TOWING` (one write flipped the read, the same write again flipped it back). They are now `mode: toggle`, `press: 1`.
- The chronos: the captain's `A330_CHRONO` stepped 0 (Reset), 1 (Running), 2 (Stopped), 0; the first officer's chrono cycled 1, 2, 0 in three presses. The sweep's put-back pressed once and left the captain's at 2. Both carry `pressesToCycle: 3` now, and the chrono was put back by one more press.
- Master caution: the run started with `INI_MASTER_CAUTION_ACTIVE` at 1 (the FCMC 2 FAULT caution and the ATSU FAULT) and the sweep's press cleared the caution's light, which cannot be put back. Master warning: dead, no warning was active. Both join the sweep's deny list.

### Reads that were the control's own input event

- The captain's altimeter unit (`A330_CPT_BARO_UNIT`): `XMLVAR_BARO_SELECTOR_HPA_1` reads 0 at input 0 (IN/HG) and 1 at input 1 (HPA). The first officer's `XMLVAR_BARO_SELECTOR_HPA_2` exists and reads 1 at rest like the captain's (not written). The PFD gave no frame.
- The captain's wiper (`A330_CPT_WIPER`): `CPT_WIPER_SWITCH` follows 0, 1 and 2; the first officer's `FO_WIPER_SWITCH` exists and reads 0 at rest (not written).
- Four reads changed to these variables; values and position names are unchanged.

### What each selector showed (the proofs)

- Seat belts: 1 showed the E/WD memo SEAT BELTS and 0 took it away. Both positions proven.
- No smoking: 0 showed the memo NO SMOKING and `INI_NO_SMOKING_ON` 1; 2 took them away. Only position 0 (On) is proven: no memo shows at 2 (Off), and 1 (Auto) was not tried.
- Landing lights: 1 gave LIGHT LANDING 1 (LIGHT LANDING ON:1 and :2), 0 gave 0. Both proven.
- Strobe: 0 (On) gave LIGHT STROBE 1; 1 (Auto) on the ground gave 0; 2 (Off) gave 0. On proven; Auto and Off are not told apart on the ground. The STROBE LT OFF memo did not show on the ground.
- Nose light: 0 (T.O.) and 1 (Taxi) gave LIGHT TAXI 1; 2 (Off) gave 0. Off proven; T.O. and Taxi are not told apart by a simulator variable.
- Transponder mode (`A330_XPDR_MODE`, event TCAS_MODE): 0 (Standby), 1 (Auto) and 2 (On) gave TRANSPONDER STATE:1 of 1, 5 and 4. All three proven; not crossed with the TCAS selector.
- TCAS selector (`A330_TCAS_MODE`, event TCAS_STBY): 1 gave `INI_TCAS_TA` 1 and `INI_TCAS_ACTUAL_MODE` 2; 2 gave `INI_TCAS_TARA` 1; 0 gave both 0. All three proven, by `INI_TCAS_TARA` (the aircraft drives it). The ND's frames showed no TCAS words.
- Weather radar system: 0 and 2 showed WX and the gain line on the ND; 1 showed no WX. Off (1) proven; systems 1 and 2 are not told apart.
- Captain's wiper: `WIPER_ANIMATION_CPT` ran at 1 and 2 and stopped at 0. Off proven; slow and fast are not told apart.
- Left outer fuel pump (`A330_FUEL1L1`): `INI_OUTER_TANK_LEFT_PUMP_ON` follows it. Both proven. The SD FUEL page's text did not change.
- Pack 1: `INI_PACK1_BUTTON` and `INI_PACK1_FAULT` (lit with no bleed air) both follow it; the SD BLEED text did not change. Nothing newly proven.
- Crossbleed (`A330_XBLEED`), measured later with the APU running and only the APU's bleed on (APU available after 78 s): SHUT (0) raised `INI_PACK2_FAULT` (pack 2 lost its air with only the APU's on the left) and OPEN (2) cleared it. Shut proven; Auto not told apart. The engine bleeds, the crossbleed and the packs were each swept in that state: all read-only, every one put back, about 100 ms each. Then the APU bleed and master went off.
- Parking brake: input 1 gave `INI_PARKING_BRAKE_STATUS` 0 and the PARK BRK memo went; input 0 gave 1 and the memo came back. Proven (0 sets, 1 releases); the parking brake is the definition's own control.
- Storm lights (`A330_STORM_LT`): the switch takes 0, 1 and 2; at 2 `INI_POTENTIOMETER_7` went from 100 to 30, and 0 and 1 left it at 100. The aircraft's tooltip "DOME LTS: 0 STORM, 1 BRT, 2 DIM" is right; the map's three positions are named after it (see the names task below). Only 2 is proven.
- Not proven: the dome switch (`A330_DOME`, CTL TOGGLE) takes 0, 1 and 2 (start 1) and moves only `INI_DOME_LIGHT_SWITCH`, no simulator light (LIGHT CABIN stayed 1); the aircraft's strings name only 0 ON and 1 OFF, so it goes to the owner. The captain's EFIS DMC moved only `INI_EFIS_DMC_NORM_STATE` (0, 1, 2): no proof. FM SELECT moves only `INI_FM_STATE`. The clock's RESET (`_Push` and `_Release`) moved nothing.

### Covers

- A cover's input event takes 0 and 1 and moves no variable at all. AC ESS FEED, RAM AIR, FUEL TK XFR, INR TK L, the green electric pump and FADEC 1 each moved and came back with one press each with the cover at 0; AC ESS FEED and RAM AIR also with it at 1. The aircraft has no interlock on these, and nothing tells which cover value is closed (the aircraft's own strings say OFF = open and ON = closed; the map's position 0 is Closed).
- Ruling (Claude's, the owner's to reverse): no refusal ("<name>: guard closed") is built, because it would rest on an unproven pairing and could refuse an open guard. The plan's Task 4a guarded-switch step is left unbuilt; the README's measurement history records it.
- Three guarded selectors do interlock: with the guard's variable at 0 the selector moved nothing; at 1 it moved. Trim tank feed (`INI_TRIM_TANK_SELECTOR` 0 and 2, `INI_TRIM_TANK_ISOL_VALVE` 0 at isolated and 1 at open; guard `INI_TRIM_TANK_SELECTOR_GUARD`), the landing gear system switch (`INI_LDG_SYS_SWITCH` 1, 0 and back to 2, normal; guard `INI_LDG_SYS_SWITCH_GUARD`) and the pressurization manual valve selector (`INI_CAB_PRESS_VALVE_SEL_SWITCH` 0, 2 and back to 1; guard `INI_CAB_PRESS_VALVE_SEL_SWITCH_GUARD`). Each guard reads 0 closed (proven: the switch refuses) and 1 open. All put back.

### Lamps

- Every lamp and status variable the map reads was 0 or 1 in two full dumps (one after the full sweep). The annunciator light test moved no lamp variable; DIM moved only `INI_GENERAL_LIGHT_MULTIPLIER` (to 0.3). The multi-state status rows (`INI_BRAKE_SYSTEM`, `INI_ECAM_ACTIVE_PAGE`, `INI_SELECTED_RADIO_FO`) have their positions. Verdict: no lamp needs a rule for a dimmed or flashing value, so none was written (Task 4a Step 6).

### A survey of 190 events not yet offered

- Each written once, the aircraft's variables diffed after each, the start copied first and written back. Put back by the survey, except: the DCDU brightness rockers jump the brightness (DIM gave `INI_DCDUn_BRIGHTNESS` 0, BRT gave 100), so both DCDUs were dark after the survey and were put back to 100 by BRT then NEUTRAL; the EFB brightness rocker the same (`INI_EFB_ACTUAL_BRIGHTNESS` started 50 and was left at 100, visual only: a rocker cannot set 50).
- Also put back: the captain's transmit to VHF 1 (one set of its key) and the emergency generator test guard (it toggles: one more set returned `INI_EMER_GEN_TEST_BUTTON_GUARD` to 0).
- Not put back: the cockpit door reads open (`INI_COCKPIT_DOOR_OPEN` 1 since the door lock switch went to LOCK; the switch is back at NORM, and no write closed the door: `COCKPITDOOR` `_Push` and `_Release` moved nothing, its set moves only `INI_COCKPITDOOR`); `INI_SIDESTICK_DISCO_SOUND_LEFT` and `_RIGHT` at 1 (latched by the disconnect buttons, nothing engaged); the EFB brightness at 100.
- Also seen: STORM TOGGLE and CTL TOGGLE as above; FM SELECT moves only `INI_FM_STATE`.

### Put back

- Everything the sweep and the proofs moved was put back (by calculator writes: strobe 2, nose light 2, transponder 0, dome 1; the SD left on the BLEED page), except what the survey list above says was not.

## Names from the aircraft (2026-11-29)

The owner's ruling (2026-11-29), "aircraft's words, Fenix style": every name is the aircraft's own tooltip text, written the way the Fenix A320 writes its rows: Title Case, numbers set apart from letters, and the abbreviations the Fenix spells out spelled out. The generator writes each label from `tools/a330-gen/data/control_names.json` by that rule (plan 04 Task 3 Step 2); an override keeps a label only where the aircraft's string is missing, names an action, two rows would read alike, or the aircraft pairs a position otherwise (Task 2 Step 2).

### The tables

- `naming.expand`: 42 words, each with the Fenix A320 row that spells it out.
- `naming.keep`: 81 words, kept as the aircraft writes them.
- `naming.words`: 124 words, written in Title Case.
- Only the words of the strings the map uses are in the tables (and the event's own Bulk, which tells the three isolation valves apart).
- BRT, STP and HPA cite a Fenix position word ("Bright", "Stop", "hPa"); every other spelled-out word cites a Fenix row.
- The 27 covers and guards the aircraft writes under another key carry `names`, for example `ELEC_IDG1_GAURD`; the radio panels' NAV covers are `CPT_NAV_GLASS` and `FO_NAV_GLASS` (the aircraft's CPT COM NAV GUARD and FO COM NAV GUARD).

### Labels that changed (329 control labels, 73 position labels)

Each line is the key, today's label, then the new one; a position line also names the position by its value.

- A330_IRS1_MODE: IRS 1 mode -> ADIRS 1 IR Mode
- A330_IRS1_MODE 2: Attitude -> Att
- A330_IRS2_MODE: IRS 2 mode -> ADIRS 2 IR Mode
- A330_IRS2_MODE 2: Attitude -> Att
- A330_IRS3_MODE: IRS 3 mode -> ADIRS 3 IR Mode
- A330_IRS3_MODE 2: Attitude -> Att
- A330_ADR1: ADR 1 -> ADIR 1
- A330_ADR2: ADR 2 -> ADIR 2
- A330_ADR3: ADR 3 -> ADIR 3
- A330_IRS1_ALIGNED: IRS 1 aligned -> IRS 1 Aligned
- A330_IRS2_ALIGNED: IRS 2 aligned -> IRS 2 Aligned
- A330_IRS3_ALIGNED: IRS 3 aligned -> IRS 3 Aligned
- A330_PRIM1: PRIM 1 -> FLT CTL PRIM 1
- A330_PRIM2: PRIM 2 -> FLT CTL PRIM 2
- A330_PRIM3: PRIM 3 -> FLT CTL PRIM 3
- A330_SEC2: SEC 2 -> FLT CTL SEC 2
- A330_FUEL1L1: Left pump 1 -> Fuel Pump Engine 1 L 1
- A330_FUEL1L2: Left pump 2 -> Fuel Pump Engine 1 L 2
- A330_FUEL1LSTBY: Left standby pump -> Fuel Pump Engine 1 L Standby
- A330_FUEL2R1: Right pump 1 -> Fuel Pump Engine 2 R 1
- A330_FUEL2R2: Right pump 2 -> Fuel Pump Engine 2 R 2
- A330_FUEL2RSTBY: Right standby pump -> Fuel Pump Engine 2 R Standby
- A330_FUEL_CTR_L: Centre tank left pump -> Center L
- A330_FUEL_CTR_R: Centre tank right pump -> Center R
- A330_FUEL_CTR_XFR: Centre tank transfer -> Center XFR
- A330_FUEL_XFEED: Crossfeed -> Fuel Crossfeed
- A330_FUEL_TRIM_MODE: Trim tank mode -> Fuel Mode
- A330_FUEL_TK_XFR_COVER: Outer tank transfer guard -> Fuel Tank XFER Guard
- A330_FUEL_TK_XFR: Outer tank transfer -> Fuel Tank XFER
- A330_INR_TK_L_COVER: Inner tank left split guard -> Inner Tank L Guard
- A330_INR_TK_L: Inner tank left split -> Inner Tank L
- A330_INR_TK_R_COVER: Inner tank right split guard -> Inner Tank R Guard
- A330_INR_TK_R: Inner tank right split -> Inner Tank R
- A330_APU_BAT: APU battery -> APU Battery
- A330_BAT_DISPLAY: Battery voltage display -> Battery 1/Battery 2/APU Display
- A330_BAT_DISPLAY 0: Battery 1 -> 1
- A330_BAT_DISPLAY 1: Battery 2 -> 2
- A330_BAT_DISPLAY 2: APU battery -> APU
- A330_APU_GEN: APU generator -> APU Generator
- A330_EXT_A: External power A -> External A
- A330_EXT_B: External power B -> External B
- A330_BUS_TIE: Bus tie -> Bus Tie
- A330_AC_ESS_COVER: AC essential feed guard -> AC ESS Feed Guard
- A330_AC_ESS: AC essential feed -> AC ESS Feed
- A330_GALLEY: Galley -> Galley Electrical
- A330_COMMERCIAL: Commercial -> Commercial Electrical
- A330_IDG1_COVER: IDG 1 disconnect guard -> Electrical IDG 1 Guard
- A330_IDG1: IDG 1 disconnect -> Electrical IDG 1
- A330_IDG2_COVER: IDG 2 disconnect guard -> Electrical IDG 2 Guard
- A330_IDG2: IDG 2 disconnect -> Electrical IDG 2
- A330_HYD_GREEN_COVER: Green engine 1 pump guard -> HYD Green Guard
- A330_HYD_GREEN: Green engine 1 pump -> HYD Green
- A330_HYD_GREEN_ENG2_COVER: Green engine 2 pump guard -> HYD Green Engine 2 Guard
- A330_HYD_GREEN_ENG2: Green engine 2 pump -> HYD Green Engine 2
- A330_HYD_BLUE_COVER: Blue engine 1 pump guard -> HYD Blue Guard
- A330_HYD_BLUE: Blue engine 1 pump -> HYD Blue
- A330_HYD_YELLOW_COVER: Yellow engine 2 pump guard -> HYD Yellow Guard
- A330_HYD_YELLOW: Yellow engine 2 pump -> HYD Yellow
- A330_HYD_GREEN_ELEC_OFF: Green electric pump -> Green Off
- A330_HYD_GREEN_ELEC_COVER: Green electric pump on guard -> HYD Green Electrical Guard
- A330_HYD_GREEN_ELEC_ON: Green electric pump on -> HYD Green Electrical
- A330_HYD_BLUE_ELEC_OFF: Blue electric pump -> Blue Off
- A330_HYD_BLUE_ELEC_COVER: Blue electric pump on guard -> HYD Blue Electrical Guard
- A330_HYD_BLUE_ELEC_ON: Blue electric pump on -> HYD Blue Electrical
- A330_HYD_YELLOW_ELEC_OFF: Yellow electric pump -> Yellow Off
- A330_HYD_YELLOW_ELEC_COVER: Yellow electric pump on guard -> HYD Yellow Electrical Guard
- A330_HYD_YELLOW_ELEC_ON: Yellow electric pump on -> HYD Yellow Electrical
- A330_RAT: RAT manual on -> Set RAT Manual On
- A330_ENG1_FIRE_COVER: Engine 1 fire handle guard -> Engine 1 Fire Guard
- A330_ENG1_FIRE: Engine 1 fire handle -> Engine 1 Fire
- A330_ENG1_AGENT1: Engine 1 agent 1 -> Engine 1 Agent 1
- A330_ENG1_AGENT2: Engine 1 agent 2 -> Engine 1 Agent 2
- A330_APU_FIRE_COVER: APU fire handle guard -> APU Fire Guard
- A330_APU_FIRE: APU fire handle -> APU Fire
- A330_APU_AGENT: APU agent -> APU Agent
- A330_ENG2_FIRE_COVER: Engine 2 fire handle guard -> Engine 2 Fire Guard
- A330_ENG2_FIRE: Engine 2 fire handle -> Engine 2 Fire
- A330_ENG2_AGENT1: Engine 2 agent 1 -> Engine 2 Agent 1
- A330_ENG2_AGENT2: Engine 2 agent 2 -> Engine 2 Agent 2
- A330_ENG_FIRE_TEST: Engine fire test -> Engine Fire Test
- A330_APU_FIRE_TEST: APU fire test -> APU Fire Test
- A330_CARGO_SMOKE_TEST: Cargo smoke test -> Cargo Smoke Test
- A330_FWD_CARGO_AGENT_COVER: Forward cargo agent guard -> Forward Agent Guard
- A330_FWD_CARGO_AGENT: Forward cargo agent -> Forward Agent
- A330_AFT_CARGO_AGENT_COVER: Aft cargo agent guard -> Aft Agent Guard
- A330_AFT_CARGO_AGENT: Aft cargo agent -> Aft Agent
- A330_FWD_ISO: Forward cargo isolation valve -> Forward Isolation Valve
- A330_AFT_ISO: Aft cargo isolation valve -> Aft Isolation Valve
- A330_BULK_ISO: Bulk cargo isolation valve -> Bulk Isolation Valve
- A330_APU_MASTER: APU master -> APU Master
- A330_APU_START: APU start -> APU Start
- A330_ENG1_BLEED: Engine 1 bleed -> Engine 1 Bleed
- A330_ENG2_BLEED: Engine 2 bleed -> Engine 2 Bleed
- A330_APU_BLEED: APU bleed -> APU Bleed
- A330_XBLEED: Crossbleed -> X-Bleed Selector
- A330_XBLEED 0: Shut -> Close
- A330_PACK_FLOW: Pack flow -> Pack Flow Selector
- A330_PACK_FLOW 1: Normal -> Norm
- A330_HOT_AIR1: Hot air 1 -> Hot Air 1
- A330_HOT_AIR2: Hot air 2 -> Hot Air 2
- A330_CKPT_TEMP: Cockpit temperature (0 cold, 50 middle, 100 hot) -> Cockpit Zone Temperature Selector (0 cold, 50 mid, 100 hot)
- A330_CABIN_TEMP: Cabin temperature (0 cold, 50 middle, 100 hot) -> Cabin Zone Temperature Selector (0 cold, 50 mid, 100 hot)
- A330_BULK_TEMP: Bulk cargo temperature (0 cold, 50 middle, 100 hot) -> Bulk Cargo Air Temperature (0 cold, 50 mid, 100 hot)
- A330_FWD_CARGO_TEMP: Forward cargo temperature (0 cold, 50 middle, 100 hot) -> Forward Cargo Air Temperature (0 cold, 50 mid, 100 hot)
- A330_CARGO_HOT_AIR: Cargo hot air -> Hot Air
- A330_RAM_AIR_COVER: Ram air guard -> Ram Air Guard
- A330_RAM_AIR: Ram air -> Ram Air
- A330_PRESS_MODE: Pressurization mode -> Mode Select
- A330_LDG_ELEV: Landing elevation knob (0 auto, 100 = 14000 feet) -> Adjust Landing Elevation (0 auto, 100 = 14000 feet)
- A330_LDG_ELEV_FT: Landing elevation selected (feet) -> Landing Elevation Selected (feet)
- A330_DITCHING_COVER: Ditching guard -> Ditching Guard
- A330_CAB_FANS: Cabin fans -> Ventilation CAB
- A330_EXTRACT: Avionics extract -> Ventilation Extract
- A330_GND_COOL: Ground cooling -> Ground Cool
- A330_WING_ANTI_ICE: Wing anti-ice -> Wing Ice
- A330_ENG1_ANTI_ICE: Engine 1 anti-ice -> Engine 1 Ice
- A330_ENG2_ANTI_ICE: Engine 2 anti-ice -> Engine 2 Ice
- A330_PROBE_HEAT: Probe and window heat -> Probe Heat
- A330_STROBE: Strobe -> Strobe Lights
- A330_BEACON: Beacon -> Beacon Lights
- A330_WING_LT: Wing lights -> Wing Lights
- A330_NAV_LOGO: Navigation and logo lights -> Nav Logo Lights
- A330_RWY_TURNOFF: Runway turn-off lights -> Runway Turn Off Lights
- A330_LANDING_LT: Landing lights -> Landing Lights
- A330_NOSE_LT: Nose light -> Nose Lights
- A330_NOSE_LT 0: Take-off -> T.O.
- A330_SEAT_BELTS: Seat belts -> Seatbelt Lights
- A330_NO_SMOKING: No smoking -> No Smoking Lights
- A330_EMER_EXIT_LT: Emergency exit lights -> Emergency Exit Lights
- A330_EMER_EXIT_LT 1: Armed -> Arm
- A330_DOME: Dome light -> CTL Toggle
- A330_DOME 0: Bright -> On
- A330_DOME 1: Dim -> Off
- A330_DOME 2: Off -> Position 2
- A330_ANN_LT: Annunciator lights -> Annunciator Light
- A330_STBY_COMPASS_LT: Standby compass light -> Standby Compass Light
- A330_CPT_CONSOLE_LT: Captain console and floor light -> Captain Console Light
- A330_FO_CONSOLE_LT: First officer console and floor light -> First Officer Console Light
- A330_STORM_LT: Storm lights -> Dome Lights
- A330_STORM_LT 0: Off -> Storm
- A330_STORM_LT 1: On -> Bright
- A330_CPT_WIPER: Captain wiper -> Captain Wiper Selector
- A330_FO_WIPER: First officer wiper -> First Officer Wiper Selector
- A330_CPT_RAIN_RPL: Captain rain repellent -> Captain Rain Repellent
- A330_FO_RAIN_RPL: First officer rain repellent -> First Officer Rain Repellent
- A330_ENG_MODE: Engine mode selector -> Engine Start Selector
- A330_ENG_MODE 1: Normal -> Norm
- A330_ENG_MODE 2: Ignition start -> Ign Start
- A330_MAN_START1_COVER: Engine 1 manual start guard -> Manual Start 1 Guard
- A330_MAN_START1: Engine 1 manual start -> Manual Start 1
- A330_MAN_START2_COVER: Engine 2 manual start guard -> Manual Start 2 Guard
- A330_MAN_START2: Engine 2 manual start -> Manual Start 2
- A330_FADEC1_COVER: FADEC 1 ground power guard -> FADEC Engine 1 Guard
- A330_FADEC1: FADEC 1 ground power -> FADEC Engine 1
- A330_FADEC2_COVER: FADEC 2 ground power guard -> FADEC Engine 2 Guard
- A330_FADEC2: FADEC 2 ground power -> FADEC Engine 2
- A330_CREW_OXY: Crew oxygen supply -> Oxygen Crew
- A330_CALL_ALL: Call all -> Call All
- A330_CALL_FWD: Call forward -> Call Forward
- A330_CALL_MID: Call mid -> Call Mid
- A330_CALL_AFT: Call aft -> Call Aft
- A330_CALL_PURS: Call purser -> Call Purser
- A330_CALL_EXIT: Call exit -> Call Exit
- A330_MECH_CALL: Call mechanic -> Mechanic Call
- A330_CVR_GND_CTL: Recorder ground control -> Ground CTL
- A330_DFDR_EVENT: DFDR event -> DFDR Event
- A330_MASTER_WARN: Master warning (silence) -> Captain Master Warning Light (silence)
- A330_MASTER_CAUT: Master caution (silence) -> Captain Master Caution Light (silence)
- A330_MASTER_WARN_LT: Master warning -> Master Warning
- A330_MASTER_CAUT_LT: Master caution -> Master Caution
- A330_CHRONO: Captain chrono -> Captain Chronometer
- A330_FO_CHRONO: First officer chrono -> First Officer Chronometer
- A330_CPT_CHRONO_STATE: Captain chrono state -> Captain Chrono State
- A330_FO_CHRONO_STATE: First officer chrono state -> First Officer Chrono State
- A330_ATC_MSG: ATC message -> Captain ATC Message
- A330_AUTOLAND_LT: Autoland warning -> Autoland Warning
- A330_FO_MASTER_WARN: First officer master warning (silence) -> First Officer Master Warning Light (silence)
- A330_FO_MASTER_CAUT: First officer master caution (silence) -> First Officer Master Caution Light (silence)
- A330_CPT_FD: Captain flight director -> Captain FD
- A330_CPT_ND_MODE: Captain ND mode -> Captain EFIS Mode Select Switch
- A330_CPT_ND_MODE 0: LS -> Rose LS
- A330_CPT_ND_MODE 1: VOR -> Rose VOR
- A330_CPT_ND_MODE 2: NAV -> Rose Nav
- A330_CPT_ND_MODE 3: ARC -> Arc
- A330_CPT_ND_MODE 4: PLAN -> Plan
- A330_CPT_ND_RANGE: Captain ND range -> Captain EFIS Range Select Switch
- A330_CPT_ND_RANGE 0: 10 miles -> 10
- A330_CPT_ND_RANGE 1: 20 miles -> 20
- A330_CPT_ND_RANGE 2: 40 miles -> 40
- A330_CPT_ND_RANGE 3: 80 miles -> 80
- A330_CPT_ND_RANGE 4: 160 miles -> 160
- A330_CPT_ND_RANGE 5: 320 miles -> 320
- A330_CPT_ND_CSTR: Captain ND shows constraints -> Captain CSTR
- A330_CPT_ND_WPT: Captain ND shows waypoints -> Captain WPT
- A330_CPT_ND_VOR: Captain ND shows VOR and DME -> Captain VOR
- A330_CPT_ND_NDB: Captain ND shows NDBs -> Captain NDB
- A330_CPT_ND_ARPT: Captain ND shows airports -> Captain ARPT
- A330_CPT_ND_NAV1: Captain ND needle 1 -> EFIS Captain VOR 1
- A330_CPT_ND_NAV2: Captain ND needle 2 -> EFIS Captain VOR 2
- A330_CPT_TERR_ON_ND: Captain terrain on ND -> Captain Terrain On ND
- A330_CPT_BARO_UNIT: Captain altimeter unit -> Captain Baro
- A330_CPT_BARO_UNIT 0: inches -> IN/HG
- A330_CPT_BARO_UNIT 1: hectopascals -> hPa
- A330_CPT_PFD_ND_XFR: Captain PFD/ND transfer -> Captain PFD/ND
- A330_FO_FD: First officer flight director -> First Officer FD
- A330_FO_LS: First officer LS -> First Officer LS
- A330_FO_ND_MODE: First officer ND mode -> First Officer EFIS Mode Select Switch
- A330_FO_ND_MODE 0: LS -> Rose LS
- A330_FO_ND_MODE 1: VOR -> Rose VOR
- A330_FO_ND_MODE 2: NAV -> Rose Nav
- A330_FO_ND_MODE 3: ARC -> Arc
- A330_FO_ND_MODE 4: PLAN -> Plan
- A330_FO_ND_RANGE: First officer ND range -> First Officer EFIS Range Select Switch
- A330_FO_ND_RANGE 0: 10 miles -> 10
- A330_FO_ND_RANGE 1: 20 miles -> 20
- A330_FO_ND_RANGE 2: 40 miles -> 40
- A330_FO_ND_RANGE 3: 80 miles -> 80
- A330_FO_ND_RANGE 4: 160 miles -> 160
- A330_FO_ND_RANGE 5: 320 miles -> 320
- A330_FO_ND_CSTR: First officer ND shows constraints -> First Officer CSTR
- A330_FO_ND_WPT: First officer ND shows waypoints -> First Officer WPT
- A330_FO_ND_VOR: First officer ND shows VOR and DME -> First Officer VOR
- A330_FO_ND_NDB: First officer ND shows NDBs -> First Officer NDB
- A330_FO_ND_ARPT: First officer ND shows airports -> First Officer ARPT
- A330_FO_ND_NAV1: First officer ND needle 1 -> EFIS First Officer VOR 1
- A330_FO_ND_NAV2: First officer ND needle 2 -> EFIS First Officer VOR 2
- A330_FO_TERR_ON_ND: First officer terrain on ND -> First Officer Terrain On ND
- A330_FO_BARO_UNIT: First officer altimeter unit -> First Officer Baro
- A330_FO_BARO_UNIT 0: inches -> IN/HG
- A330_FO_BARO_UNIT 1: hectopascals -> hPa
- A330_FO_PFD_ND_XFR: First officer PFD/ND transfer -> First Officer PFD/ND
- A330_ANTISKID: Anti-skid and nosewheel steering -> Antiskid
- A330_BRAKE_FAN: Brake fans -> Brake Fan
- A330_BRAKE_SYSTEM: Brake system -> Brake System
- A330_BRAKE_SYSTEM 2: Alternate, no anti-skid -> Alternate, No Anti-Skid
- A330_GPWS_SYS: GPWS system -> GPWS System
- A330_GPWS_TERR: Terrain -> GPWS Terrain
- A330_GPWS_GS: Glide slope mode -> GS Mode
- A330_GPWS_FLAP: Flap mode -> Flap Mode
- A330_LAND_RECOVERY: Landing recovery -> Land Recovery
- A330_ATT_HDG: ATT HDG switching -> Att HDG Select
- A330_ATT_HDG 0: Captain on 3 -> Captain On 3
- A330_ATT_HDG 1: Normal -> Norm
- A330_ATT_HDG 2: First officer on 3 -> F/O On 3
- A330_AIR_DATA: Air data switching -> Air Data Select
- A330_AIR_DATA 0: Captain on 3 -> Captain On 3
- A330_AIR_DATA 1: Normal -> Norm
- A330_AIR_DATA 2: First officer on 3 -> F/O On 3
- A330_AUDIO_SW: Audio switching -> Audio Select
- A330_AUDIO_SW 0: Captain on 3 -> Captain On 3
- A330_AUDIO_SW 1: Normal -> Norm
- A330_AUDIO_SW 2: First officer on 3 -> F/O On 3
- A330_FM_SW: FMS switching -> FM Select
- A330_FM_SW 1: Normal -> Norm
- A330_ECAM_ND_XFR: ECAM/ND transfer -> ECAM/ND Transfer Selector
- A330_ECAM_ND_XFR 1: Normal -> Norm
- A330_ECAM_ND_XFR 2: First officer -> F/O
- A330_ECAM_DMC: ECAM DMC -> DMC Selector Switch
- A330_EFIS_DMC: EFIS DMC -> EFIS DMC Selector
- A330_EFIS_DMC 0: Normal -> Norm
- A330_NORTH_REF: North reference -> North REF
- A330_CLOCK_CHR: Clock chrono -> Chronometer
- A330_CLOCK_RST: Clock reset -> Reset
- A330_CLOCK_ET: Elapsed time -> Clock Run
- A330_ISIS_LS: Standby LS -> ISIS LS
- A330_ISIS_BUGS: Standby bugs -> ISIS Bugs
- A330_ISIS_RST: Standby attitude reset -> ISIS Reset
- A330_ISIS_BARO_STD: Standby baro -> ISIS Baro Inner
- A330_CPT_PFD_BRT: Captain PFD brightness -> Captain PFD Brightness
- A330_CPT_ND_BRT: Captain ND brightness -> Captain Terrain Brightness
- A330_FO_PFD_BRT: First officer PFD brightness -> First Officer PFD Brightness
- A330_FO_ND_BRT: First officer ND brightness -> First Officer Terrain Brightness
- A330_ECAM_UPPER_BRT: Upper ECAM brightness -> ECAM Upper Brightness
- A330_ECAM_LOWER_BRT: Lower ECAM brightness -> ECAM Lower Brightness
- A330_CPT_MCDU_BRT: Captain MCDU brightness (the MCDU reader needs it on) -> Captain MCDU Bright Key (the MCDU reader needs it on)
- A330_FO_MCDU_BRT: First officer MCDU brightness (the MCDU reader needs it on) -> First Officer MCDU Bright Key (the MCDU reader needs it on)
- A330_ENG1_MASTER: Engine 1 master -> Engine 1 Master Cutoff
- A330_ENG2_MASTER: Engine 2 master -> Engine 2 Master Cutoff
- A330_ECAM_ENG: ECAM ENG -> ECAM Engine
- A330_ECAM_BLEED: ECAM BLEED -> ECAM Bleed
- A330_ECAM_ELAC: ECAM EL/AC -> ECAM ELAC
- A330_ECAM_ELDC: ECAM EL/DC -> ECAM ELDC
- A330_ECAM_CB: ECAM C/B -> ECAM CB Page
- A330_ECAM_DOOR: ECAM DOOR -> ECAM Door
- A330_ECAM_WHEEL: ECAM WHEEL -> ECAM Wheel
- A330_ECAM_FCTL: ECAM F/CTL -> ECAM FCTL
- A330_ECAM_FUEL: ECAM FUEL -> ECAM Fuel
- A330_ECAM_ALL: ECAM ALL -> ECAM All
- A330_ECAM_CLR: ECAM CLR (left) -> ECAM CLR
- A330_ECAM_CLR1: ECAM CLR (right) -> FLT ECAM CLR 1
- A330_ECAM_EMER_CANC_COVER: Emergency cancel guard -> Emergency CANC Guard
- A330_ECAM_EMER_CANC: Emergency cancel -> Emergency Cancel
- A330_TO_CONFIG: Take-off config test -> T.O. CONFIG
- A330_ECAM_PAGE: System display page -> System Display Page
- A330_ECAM_PAGE 1: ENG -> Engine
- A330_ECAM_PAGE 3: EL/AC -> ELAC
- A330_ECAM_PAGE 4: EL/DC -> ELDC
- A330_ECAM_PAGE 5: BLEED -> Bleed
- A330_ECAM_PAGE 8: FUEL -> Fuel
- A330_ECAM_PAGE 10: F/CTL -> FCTL
- A330_ECAM_PAGE 11: DOOR -> Door
- A330_ECAM_PAGE 12: WHEEL -> Wheel
- A330_ECAM_PAGE 13: CRUISE -> Cruise
- A330_ECAM_PAGE 14: STATUS -> Status
- A330_RMP1_POWER: Captain radio panel power -> Captain VHF
- A330_CPT_COM_VHF1: Radio panel VHF 1 -> Captain COM VHF 1
- A330_CPT_COM_VHF2: Radio panel VHF 2 -> Captain COM VHF 2
- A330_CPT_COM_VHF3: Radio panel VHF 3 -> Captain COM VHF 3
- A330_CPT_COM_HF1: Radio panel HF 1 -> Captain COM HF 1
- A330_CPT_COM_HF2: Radio panel HF 2 -> Captain COM HF 2
- A330_CPT_COM_AM: Radio panel AM -> Captain COM AM
- A330_CPT_BTN_TRANSFER: Radio panel Transfer (swap active and standby) -> Captain Transfer FREQ
- A330_RMP1_SELECTED: Captain radio panel selected radio -> Captain Radio Panel Selected Radio
- A330_RMP1_NAV_COVER: Radio panel NAV guard -> Captain COM Nav Guard
- A330_RMP1_NAV: Captain radio panel NAV (backup navigation) -> Captain COM Nav
- A330_CPT_COM_VOR: Captain radio panel VOR -> Captain COM VOR
- A330_CPT_COM_LS: Captain radio panel LS -> Captain COM LS
- A330_CPT_COM_ADF: Captain radio panel ADF -> Captain COM ADF
- A330_CPT_COM_BFO: Captain radio panel BFO -> Captain COM BFO
- A330_CPT_BTN_VHF1: Transmit VHF 1 -> Captain Button VHF 1
- A330_CPT_BTN_VHF2: Transmit VHF 2 -> Captain Button VHF 2
- A330_CPT_BTN_VHF3: Transmit VHF 3 -> Captain Button VHF 3
- A330_CPT_BTN_HF1: Transmit HF 1 -> Captain Button HF 1
- A330_CPT_BTN_HF2: Transmit HF 2 -> Captain Button HF 2
- A330_CPT_BTN_INT: Transmit Interphone -> Captain Button INT
- A330_CPT_BTN_CAB: Transmit Cabin -> Captain Button CAB
- A330_CPT_TRANSMIT: Captain transmit -> Captain Transmit
- A330_CPT_BTN_PA: Transmit PA -> Captain Button PA
- A330_CPT_RX_VHF1: Captain receive VHF 1 -> Captain VHF 1 Volume Button
- A330_CPT_RX_VHF2: Captain receive VHF 2 -> Captain VHF 2 Volume Button
- A330_CPT_RX_VHF3: Captain receive VHF 3 -> Captain VHF 3 Volume Button
- A330_CPT_RX_HF1: Captain receive HF 1 -> Captain HF 1 Volume Button
- A330_CPT_RX_HF2: Captain receive HF 2 -> Captain HF 2 Volume Button
- A330_CPT_RX_INT: Captain receive Interphone -> Captain INT Volume Button
- A330_CPT_RX_CAB: Captain receive Cabin -> Captain CAB Volume Button
- A330_CPT_RX_PA: Captain receive PA -> Captain PA Volume Button
- A330_CPT_RX_SAT1: Captain receive SAT 1 -> Captain SAT 1 Volume Button
- A330_CPT_RX_SAT2: Captain receive SAT 2 -> Captain SAT 2 Volume Button
- A330_CPT_RX_VOR1: Captain receive VOR 1 -> Pull Captain VOR 1 Volume Knob
- A330_CPT_RX_VOR2: Captain receive VOR 2 -> Pull Captain VOR 2 Volume Knob
- A330_CPT_RX_ADF1: Captain receive ADF 1 -> Pull Captain ADF 1 Volume Knob
- A330_CPT_RX_ADF2: Captain receive ADF 2 -> Pull Captain ADF 2 Volume Knob
- A330_CPT_RX_LS: Captain receive LS -> Pull Captain LS Volume Knob
- A330_CPT_RX_MKR: Captain receive Marker -> Pull Captain MKR Volume Knob
- A330_FO_COM_VHF1: Radio panel VHF 1 -> First Officer COM VHF 1
- A330_FO_COM_VHF2: Radio panel VHF 2 -> First Officer COM VHF 2
- A330_FO_COM_VHF3: Radio panel VHF 3 -> First Officer COM VHF 3
- A330_FO_COM_HF1: Radio panel HF 1 -> First Officer COM HF 1
- A330_FO_COM_HF2: Radio panel HF 2 -> First Officer COM HF 2
- A330_FO_BTN_TRANSFER: Radio panel Transfer (swap active and standby) -> First Officer Transfer FREQ
- A330_RMP2_SELECTED: First officer radio panel selected radio -> First Officer Radio Panel Selected Radio
- A330_FO_COM_AM: Radio panel AM -> First Officer COM AM
- A330_FO_AM_STATE: First officer AM -> First Officer AM
- A330_RMP2_POWER: First officer radio panel power -> First Officer VHF
- A330_RMP2_NAV_COVER: Radio panel NAV guard -> First Officer COM Nav Guard
- A330_RMP2_NAV: First officer radio panel NAV (backup navigation) -> First Officer COM Nav
- A330_FO_COM_VOR: First officer radio panel VOR -> First Officer COM VOR
- A330_FO_COM_LS: First officer radio panel LS -> First Officer COM LS
- A330_FO_COM_ADF: First officer radio panel ADF -> First Officer COM ADF
- A330_FO_COM_BFO: First officer radio panel BFO -> First Officer COM BFO
- A330_FO_BTN_VHF1: Transmit VHF 1 -> First Officer Button VHF 1
- A330_FO_BTN_VHF2: Transmit VHF 2 -> First Officer Button VHF 2
- A330_FO_BTN_VHF3: Transmit VHF 3 -> First Officer Button VHF 3
- A330_FO_BTN_HF1: Transmit HF 1 -> First Officer Button HF 1
- A330_FO_BTN_HF2: Transmit HF 2 -> First Officer Button HF 2
- A330_FO_BTN_INT: Transmit Interphone -> First Officer Button INT
- A330_FO_BTN_CAB: Transmit Cabin -> First Officer Button CAB
- A330_FO_TRANSMIT: First officer transmit -> First Officer Transmit
- A330_FO_RX_VHF1: First officer receive VHF 1 -> First Officer VHF 1 Volume Button
- A330_FO_RX_VHF2: First officer receive VHF 2 -> First Officer VHF 2 Volume Button
- A330_FO_RX_VHF3: First officer receive VHF 3 -> First Officer VHF 3 Volume Button
- A330_FO_RX_HF1: First officer receive HF 1 -> First Officer HF 1 Volume Button
- A330_FO_RX_HF2: First officer receive HF 2 -> First Officer HF 2 Volume Button
- A330_FO_RX_INT: First officer receive Interphone -> First Officer INT Volume Button
- A330_FO_RX_CAB: First officer receive Cabin -> First Officer CAB Volume Button
- A330_FO_RX_PA: First officer receive PA -> First Officer PA Volume Button
- A330_FO_RX_SAT1: First officer receive SAT 1 -> First Officer SAT 1 Volume Button
- A330_FO_RX_SAT2: First officer receive SAT 2 -> First Officer SAT 2 Volume Button
- A330_FO_RX_VOR1: First officer receive VOR 1 -> Pull First Officer VOR 1 Volume Knob
- A330_FO_RX_VOR2: First officer receive VOR 2 -> Pull First Officer VOR 2 Volume Knob
- A330_FO_RX_ADF1: First officer receive ADF 1 -> Pull First Officer ADF 1 Volume Knob
- A330_FO_RX_ADF2: First officer receive ADF 2 -> Pull First Officer ADF 2 Volume Knob
- A330_FO_RX_LS: First officer receive LS -> Pull First Officer LS Volume Knob
- A330_FO_RX_MKR: First officer receive Marker -> Pull First Officer MKR Volume Knob
- A330_XPDR_MODE: Transponder mode -> TCAS Mode
- A330_TCAS_MODE: TCAS mode -> TCAS Mode Selector
- A330_TCAS_MODE 1: TA only -> TA
- A330_TCAS_TRAFFIC: TCAS traffic display -> Traffic Selector
- A330_TCAS_TRAFFIC 0: Threat -> THRT
- A330_TCAS_TRAFFIC 2: Above -> ABV
- A330_TCAS_TRAFFIC 3: Below -> BLW
- A330_XPDR_ALT_RPTG: Altitude reporting -> TCAS Altitude
- A330_XPDR_SYSTEM: Transponder system -> TCAS ATC
- A330_XPDR_IDENT: Ident -> TCAS IDENT
- A330_WX_SYS: Weather radar system -> WX System
- A330_WX_MODE: Weather radar mode -> Display Mode Selector
- A330_WX_MODE 1: WX plus turbulence -> WX+T
- A330_WX_MODE 2: Turbulence -> TURB
- A330_WX_PWS: Predictive windshear -> WX PWS
- A330_WX_GAIN: Weather radar gain -> Gain Knob
- A330_WX_TILT: Weather radar tilt -> Tilt Knob
- A330_NWS_TOWING: Nose wheel steering -> NWS Towing
- A330_STORM_LT 2: none (a position added, Claude's measurement of 2026-11-29) -> Dim

### Overrides kept (33 control labels, 366 position labels)

Control labels, "the aircraft has no string for it: a read-out, not one of the aircraft's controls; today's label, in Title Case" (17):

- A330_IRS1_ALIGNED: IRS 1 Aligned (the aircraft's string: none)
- A330_IRS2_ALIGNED: IRS 2 Aligned (the aircraft's string: none)
- A330_IRS3_ALIGNED: IRS 3 Aligned (the aircraft's string: none)
- A330_LDG_ELEV_FT: Landing Elevation Selected (the aircraft's string: none)
- A330_MASTER_WARN_LT: Master Warning (the aircraft's string: none)
- A330_MASTER_CAUT_LT: Master Caution (the aircraft's string: none)
- A330_CPT_CHRONO_STATE: Captain Chrono State (the aircraft's string: none)
- A330_FO_CHRONO_STATE: First Officer Chrono State (the aircraft's string: none)
- A330_AUTOLAND_LT: Autoland Warning (the aircraft's string: none)
- A330_BRAKE_SYSTEM: Brake System (the aircraft's string: none)
- A330_ECAM_PAGE: System Display Page (the aircraft's string: none)
- A330_CPT_AM_STATE: Captain AM (the aircraft's string: none)
- A330_RMP1_SELECTED: Captain Radio Panel Selected Radio (the aircraft's string: none)
- A330_CPT_TRANSMIT: Captain Transmit (the aircraft's string: none)
- A330_RMP2_SELECTED: First Officer Radio Panel Selected Radio (the aircraft's string: none)
- A330_FO_AM_STATE: First Officer AM (the aircraft's string: none)
- A330_FO_TRANSMIT: First Officer Transmit (the aircraft's string: none)

Control labels, "two rows would read alike ([VAR-1])" (13):

- A330_FWD_ISO: Forward Isolation Valve (the aircraft's string: ISO VALVE)
- A330_AFT_ISO: Aft Isolation Valve (the aircraft's string: ISO VALVE)
- A330_BULK_ISO: Bulk Isolation Valve (the aircraft's string: ISO VALVE)
- A330_MASTER_WARN: Captain Master Warning Light (the aircraft's string: MASTER WARNING LIGHT)
- A330_MASTER_CAUT: Captain Master Caution Light (the aircraft's string: MASTER CAUTION LIGHT)
- A330_FO_MASTER_WARN: First Officer Master Warning Light (the aircraft's string: MASTER WARNING LIGHT)
- A330_FO_MASTER_CAUT: First Officer Master Caution Light (the aircraft's string: MASTER CAUTION LIGHT)
- A330_CPT_ND_MODE: Captain EFIS Mode Select Switch (the aircraft's string: EFIS MODE SELECT SWITCH)
- A330_CPT_ND_RANGE: Captain EFIS Range Select Switch (the aircraft's string: EFIS RANGE SELECT SWITCH)
- A330_FO_ND_MODE: First Officer EFIS Mode Select Switch (the aircraft's string: EFIS MODE SELECT SWITCH)
- A330_FO_ND_RANGE: First Officer EFIS Range Select Switch (the aircraft's string: EFIS RANGE SELECT SWITCH)
- A330_CPT_MCDU_BRT: Captain MCDU Bright Key (the aircraft's string: MCDU BRT KEY)
- A330_FO_MCDU_BRT: First Officer MCDU Bright Key (the aircraft's string: MCDU BRT KEY)

Control labels, "the aircraft's titles do not say which compartment ([VAR-1])" (2):

- A330_BULK_TEMP: Bulk Cargo Air Temperature (the aircraft's string: CARGO AIR TEMP)
- A330_FWD_CARGO_TEMP: Forward Cargo Air Temperature (the aircraft's string: SET CARGO AIR TEMP)

Control labels, "the aircraft's string names the action, not the control; today's label kept" (1):

- A330_RAT_COVER: RAT manual on guard (the aircraft's string: OPEN/CLOSE GUARD)

Position labels, "the aircraft's string names the action; today's state word kept" (230):

- A330_IR1: 1 On (PRESS), 0 Off (PRESS)
- A330_IR2: 1 On (PRESS), 0 Off (PRESS)
- A330_IR3: 1 On (PRESS), 0 Off (PRESS)
- A330_ADR1: 1 On (PRESS), 0 Off (PRESS)
- A330_ADR2: 1 On (PRESS), 0 Off (PRESS)
- A330_ADR3: 1 On (PRESS), 0 Off (PRESS)
- A330_PRIM1: 1 On (PRESS), 0 Off (PRESS)
- A330_PRIM2: 1 On (PRESS), 0 Off (PRESS)
- A330_PRIM3: 1 On (PRESS), 0 Off (PRESS)
- A330_SEC1: 1 On (PRESS), 0 Off (PRESS)
- A330_SEC2: 1 On (PRESS), 0 Off (PRESS)
- A330_FUEL1L1: 1 On (PRESS), 0 Off (PRESS)
- A330_FUEL1L2: 1 On (PRESS), 0 Off (PRESS)
- A330_FUEL1LSTBY: 1 On (PRESS), 0 Off (PRESS)
- A330_FUEL2R1: 1 On (PRESS), 0 Off (PRESS)
- A330_FUEL2R2: 1 On (PRESS), 0 Off (PRESS)
- A330_FUEL2RSTBY: 1 On (PRESS), 0 Off (PRESS)
- A330_FUEL_CTR_L: 0 On (PRESS), 1 Off (PRESS)
- A330_FUEL_CTR_R: 0 On (PRESS), 1 Off (PRESS)
- A330_FUEL_CTR_XFR: 0 On (PRESS), 1 Off (PRESS)
- A330_FUEL_XFEED: 0 Shut (PRESS), 1 Open (PRESS)
- A330_FUEL_TRIM_MODE: 0 Auto (PRESS), 1 Forward (PRESS)
- A330_FUEL_TK_XFR: 0 Auto (PRESS), 1 On (PRESS)
- A330_INR_TK_L: 0 Off (PRESS), 1 On (PRESS)
- A330_INR_TK_R: 0 Off (PRESS), 1 On (PRESS)
- A330_BAT1: 1 Auto (PRESS), 0 Off (PRESS)
- A330_BAT2: 1 Auto (PRESS), 0 Off (PRESS)
- A330_APU_BAT: 1 Auto (PRESS), 0 Off (PRESS)
- A330_GEN1: 1 On (PRESS), 0 Off (PRESS)
- A330_GEN2: 1 On (PRESS), 0 Off (PRESS)
- A330_APU_GEN: 1 On (PRESS), 0 Off (PRESS)
- A330_EXT_A: 0 Off (PRESS), 1 On (PRESS)
- A330_EXT_B: 0 Off (PRESS), 1 On (PRESS)
- A330_BUS_TIE: 1 Auto (PRESS), 0 Off (PRESS)
- A330_AC_ESS: 0 Normal (PRESS), 1 Alternate (PRESS)
- A330_GALLEY: 1 Auto (PRESS), 0 Off (PRESS)
- A330_COMMERCIAL: 1 On (PRESS), 0 Off (PRESS)
- A330_HYD_GREEN: 1 On (PRESS), 0 Off (PRESS)
- A330_HYD_GREEN_ENG2: 1 On (PRESS), 0 Off (PRESS)
- A330_HYD_BLUE: 1 On (PRESS), 0 Off (PRESS)
- A330_HYD_YELLOW: 1 On (PRESS), 0 Off (PRESS)
- A330_HYD_GREEN_ELEC_OFF: 1 Auto (PRESS), 0 Off (PRESS)
- A330_HYD_GREEN_ELEC_ON: 0 Off (PRESS), 1 On (PRESS)
- A330_HYD_BLUE_ELEC_OFF: 1 Auto (PRESS), 0 Off (PRESS)
- A330_HYD_BLUE_ELEC_ON: 0 Off (PRESS), 1 On (PRESS)
- A330_HYD_YELLOW_ELEC_OFF: 1 Auto (PRESS), 0 Off (PRESS)
- A330_HYD_YELLOW_ELEC_ON: 0 Off (PRESS), 1 On (PRESS)
- A330_RAT_COVER: 0 Closed (SET RAT MAN ON GUARD), 1 Open (SET RAT MAN ON GUARD)
- A330_ENG1_FIRE: 0 Normal (PUSH), 1 Pulled (PUSH)
- A330_APU_FIRE: 0 Normal (PUSH), 1 Pulled (PUSH)
- A330_ENG2_FIRE: 0 Normal (PUSH), 1 Pulled (PUSH)
- A330_FWD_ISO: 0 Auto (PRESS), 1 Shut (PRESS)
- A330_AFT_ISO: 0 Auto (PRESS), 1 Shut (PRESS)
- A330_BULK_ISO: 1 Auto (PRESS), 0 Shut (PRESS)
- A330_APU_MASTER: 0 Off (PRESS), 1 On (PRESS)
- A330_ENG1_BLEED: 1 On (PRESS), 0 Off (PRESS)
- A330_ENG2_BLEED: 1 On (PRESS), 0 Off (PRESS)
- A330_APU_BLEED: 0 Off (PRESS), 1 On (PRESS)
- A330_PACK1: 1 On (PRESS), 0 Off (PRESS)
- A330_PACK2: 1 On (PRESS), 0 Off (PRESS)
- A330_HOT_AIR1: 1 On (PRESS), 0 Off (PRESS)
- A330_HOT_AIR2: 1 On (PRESS), 0 Off (PRESS)
- A330_CARGO_HOT_AIR: 1 On (PRESS), 0 Off (PRESS)
- A330_RAM_AIR: 0 Off (PRESS), 1 On (PRESS)
- A330_PRESS_MODE: 0 Auto (PRESS), 1 Manual (PRESS)
- A330_DITCHING: 0 Off (PRESS), 1 On (PRESS)
- A330_CAB_FANS: 1 On (PRESS), 0 Off (PRESS)
- A330_EXTRACT: 0 Auto (PRESS), 1 Override (PRESS)
- A330_GND_COOL: 0 Auto (PRESS), 1 Off (PRESS)
- A330_WING_ANTI_ICE: 0 Off (PRESS), 1 On (PRESS)
- A330_ENG1_ANTI_ICE: 0 Off (PRESS), 1 On (PRESS)
- A330_ENG2_ANTI_ICE: 0 Off (PRESS), 1 On (PRESS)
- A330_PROBE_HEAT: 0 Auto (PRESS), 1 On (PRESS)
- A330_MAN_START1: 0 Off (PRESS), 1 On (PRESS)
- A330_MAN_START2: 0 Off (PRESS), 1 On (PRESS)
- A330_FADEC1: 0 Off (PRESS), 1 On (PRESS)
- A330_FADEC2: 0 Off (PRESS), 1 On (PRESS)
- A330_CREW_OXY: 1 On (PRESS), 0 Off (PRESS)
- A330_CVR_GND_CTL: 0 Auto (PRESS), 1 On (PRESS)
- A330_CPT_FD: 1 On (PRESS), 0 Off (PRESS)
- A330_CPT_LS: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_ND_CSTR: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_ND_WPT: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_ND_VOR: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_ND_NDB: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_ND_ARPT: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_TERR_ON_ND: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_FD: 1 On (PRESS), 0 Off (PRESS)
- A330_FO_LS: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_ND_CSTR: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_ND_WPT: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_ND_VOR: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_ND_NDB: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_ND_ARPT: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_TERR_ON_ND: 0 Off (PRESS), 1 On (PRESS)
- A330_BRAKE_FAN: 0 Off (PRESS), 1 On (PRESS)
- A330_GPWS_SYS: 1 On (PRESS), 0 Off (PRESS)
- A330_GPWS_TERR: 1 On (PRESS), 0 Off (PRESS)
- A330_GPWS_GS: 1 On (PRESS), 0 Off (PRESS)
- A330_GPWS_FLAP: 1 On (PRESS), 0 Off (PRESS)
- A330_LAND_RECOVERY: 0 Off (PRESS), 1 On (PRESS)
- A330_ISIS_BARO_STD: 0 QNH (PRESS), 1 STD (PRESS)
- A330_RMP1_NAV_COVER: 0 Closed (PRESS), 1 Open (PRESS)
- A330_RMP1_NAV: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_COM_VOR: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_COM_LS: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_COM_ADF: 0 Off (PRESS), 1 On (PRESS)
- A330_CPT_COM_BFO: 0 Off (PRESS), 1 On (PRESS)
- A330_RMP2_NAV_COVER: 0 Closed (PRESS), 1 Open (PRESS)
- A330_RMP2_NAV: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_COM_VOR: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_COM_LS: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_COM_ADF: 0 Off (PRESS), 1 On (PRESS)
- A330_FO_COM_BFO: 0 Off (PRESS), 1 On (PRESS)
- A330_NWS_TOWING: 0 Normal (PRESS), 1 Towing (PRESS)

Position labels, "the aircraft lists no string for this control's positions; today's label kept" (64):

- A330_CPT_RX_VHF1: 0 Off, 1 On
- A330_CPT_RX_VHF2: 0 Off, 1 On
- A330_CPT_RX_VHF3: 0 Off, 1 On
- A330_CPT_RX_HF1: 0 Off, 1 On
- A330_CPT_RX_HF2: 0 Off, 1 On
- A330_CPT_RX_INT: 0 Off, 1 On
- A330_CPT_RX_CAB: 0 Off, 1 On
- A330_CPT_RX_PA: 0 Off, 1 On
- A330_CPT_RX_SAT1: 0 Off, 1 On
- A330_CPT_RX_SAT2: 0 Off, 1 On
- A330_CPT_RX_VOR1: 0 Off, 1 On
- A330_CPT_RX_VOR2: 0 Off, 1 On
- A330_CPT_RX_ADF1: 0 Off, 1 On
- A330_CPT_RX_ADF2: 0 Off, 1 On
- A330_CPT_RX_LS: 0 Off, 1 On
- A330_CPT_RX_MKR: 0 Off, 1 On
- A330_FO_RX_VHF1: 0 Off, 1 On
- A330_FO_RX_VHF2: 0 Off, 1 On
- A330_FO_RX_VHF3: 0 Off, 1 On
- A330_FO_RX_HF1: 0 Off, 1 On
- A330_FO_RX_HF2: 0 Off, 1 On
- A330_FO_RX_INT: 0 Off, 1 On
- A330_FO_RX_CAB: 0 Off, 1 On
- A330_FO_RX_PA: 0 Off, 1 On
- A330_FO_RX_SAT1: 0 Off, 1 On
- A330_FO_RX_SAT2: 0 Off, 1 On
- A330_FO_RX_VOR1: 0 Off, 1 On
- A330_FO_RX_VOR2: 0 Off, 1 On
- A330_FO_RX_ADF1: 0 Off, 1 On
- A330_FO_RX_ADF2: 0 Off, 1 On
- A330_FO_RX_LS: 0 Off, 1 On
- A330_FO_RX_MKR: 0 Off, 1 On

Position labels, "the aircraft has no string for it: a read-out's position; today's label, in Title Case" (53):

- A330_IRS1_ALIGNED: 0 No, 1 Yes
- A330_IRS2_ALIGNED: 0 No, 1 Yes
- A330_IRS3_ALIGNED: 0 No, 1 Yes
- A330_MASTER_WARN_LT: 0 Off, 1 On
- A330_MASTER_CAUT_LT: 0 Off, 1 On
- A330_CPT_CHRONO_STATE: 0 Reset, 1 Running, 2 Stopped
- A330_FO_CHRONO_STATE: 0 Reset, 1 Running, 2 Stopped
- A330_AUTOLAND_LT: 0 Off, 1 On
- A330_BRAKE_SYSTEM: 0 Normal, 1 Alternate, 2 Alternate, No Anti-Skid
- A330_ECAM_PAGE: 13 Cruise, 14 Status
- A330_CPT_AM_STATE: 0 Off, 1 On
- A330_RMP1_SELECTED: 1 VHF 1, 2 VHF 2, 3 VHF 3, 4 HF 1, 5 HF 2
- A330_CPT_TRANSMIT: 0 None, 1 VHF 1, 2 VHF 2, 3 VHF 3, 4 HF 1, 5 HF 2, 6 Interphone, 7 Cabin
- A330_RMP2_SELECTED: 1 VHF 1, 2 VHF 2, 3 VHF 3, 4 HF 1, 5 HF 2
- A330_FO_AM_STATE: 0 Off, 1 On
- A330_FO_TRANSMIT: 0 None, 1 VHF 1, 2 VHF 2, 3 VHF 3, 4 HF 1, 5 HF 2, 6 Interphone, 7 Cabin

Position labels, "the aircraft has no string for it: a read-out's position; written as the ECAM key that selects it" (12):

- A330_ECAM_PAGE: 1 Engine, 2 HYD, 3 ELAC, 4 ELDC, 5 Bleed, 6 COND, 7 PRESS, 8 Fuel, 9 APU, 10 FCTL, 11 Door, 12 Wheel

Position labels, "listed for the sweep (see Pairings to check in the sim)" (6):

- A330_FM_SW: 0 Both on 1 (BOTH ON 2), 2 Both on 2 (BOTH ON 1)
- A330_EFIS_DMC: 1 Captain on 3 (3), 2 First officer on 3 (2)
- A330_NORTH_REF: 0 Magnetic (TRUE), 1 True (MAG)

Position labels, "the aircraft lists no string for this position; the dome lights read 0 there, as at 1 (Off)" (1; until the evening's measurement, "it moves nothing measurable"):

- A330_DOME: 2 Position 2

### Pairings to check in the sim

Where the aircraft's string for a position does not say what today's label says, the label stays and the pairing waits for a live check. Each line is the key, the app's value and label, then the aircraft's key and string. The generator writes the same list to `tools/a330-gen/pairings.txt`, which a test checks against the curation.

- `A330_FM_SW` value 0: the app's Both on 1 (unproven); the aircraft's key 0 says BOTH ON 2.
- `A330_FM_SW` value 2: the app's Both on 2 (unproven); the aircraft's key 2 says BOTH ON 1.
- `A330_EFIS_DMC` value 1: the app's Captain on 3 (unproven); the aircraft's key 1 says 3.
- `A330_EFIS_DMC` value 2: the app's First officer on 3 (unproven); the aircraft's key 2 says 2.
- `A330_NORTH_REF` value 0: the app's Magnetic (proven); the aircraft's key 0 says TRUE.
- `A330_NORTH_REF` value 1: the app's True (proven); the aircraft's key 1 says MAG.

Positions the aircraft lists that the map does not offer:

- `A330_CPT_ND_MODE`: the aircraft's key 5 says ENG.
- `A330_FO_ND_MODE`: the aircraft's key 5 says ENG.
- `A330_ECAM_DMC`: the aircraft's key 3 says 3.
- `A330_EFIS_DMC`: the aircraft's key 3 says 3.

Listed for the owner:

- `A330_DOME`: CTL TOGGLE is the dome lights' switch (measured 2026-11-29, evening, "Measured on 2026-11-29, evening" below): the simulator's dome lights (`LIGHT POTENTIOMETER:7` and `:8`) read 100 at 0 and 0 at 1 and at 2, so the aircraft's 0 ON and 1 OFF are proven; value 2 has no string and leaves them off too ("Position 2"). The morning's diff saw only `INI_DOME_LIGHT_SWITCH` move because it read the aircraft's variables, not the simulator's lights. For the owner, a naming point: "CTL Toggle" (the aircraft's title) could read "Dome Light", beside "Dome Lights" (the DOME LTS selector, which sets their brightness).
- `A330_DOME` and the First Officer (plan 06): its flows set the dome to 0 for "Dome light: BRIGHT" and 2 for "Dome light: OFF", while the aircraft's own OFF is its key 1. Measured that evening: 2 leaves the dome lights off, as 1 does, so the flow's OFF turns them off; its BRIGHT at 0 turns them on, and their brightness is the DOME LTS selector's (`A330_STORM_LT`: BRT 100, DIM 30).
- `A330_CPT_INT_RAD`, `A330_FO_INT_RAD`, `A330_COM3_INT_RAD` (Task 5): positions from the measured event's own strings (0 RAD, 1 OFF, 2 INT); the aircraft's other string sets for these switches (`CPT_INT_SWITCH`, `FO_INT_SWITCH`, `COM3_INT_SWITCH`, no input event) name the ends the other way round (0 INT, 2 RAD). Unproven: measured that evening, powered, the captain's 0, 1 and 2 moved only `INI_CPT_INT_RAD_SWITCH`, and the simulator's intercom and transmit variables stayed as they were. All three rest at 0 when the aircraft loads.
- `A330_CPT_EFB_POWER`, `A330_FO_EFB_POWER` (Task 5): the aircraft's strings are crossed (its key OFF says ON); value 1 (`INI_EFB_STATE` 1 at the start, the EFB on) is paired with the string ON. Unproven.
- `A330_CKPT_DOOR_LOCK` (Task 5): at 0 (the aircraft's LOCK) the door opened (`INI_COCKPIT_DOOR_OPEN` 1) and stayed open after the switch went back to 1 (NORM). Settled that evening ("Measured on 2026-11-29, evening", its second session): 0 opens the door and 2 closes it, so 0 is Unlock and 2 is Lock, the reverse of the aircraft's strings; both proven. Denied in the sweep (a put-back to NORM leaves the door as it is).

### Rulings

Claude's rulings of 2026-11-29 on this section, each the owner's to reverse:

- Ruling (Claude's, the owner's to reverse): the First Officer's position test (plan 06's `IniAirbusFoTests`, an exception named for this change) reads the new labels: Norm (pack flow, engine mode), T.O. (nose light), Arm (emergency exit lights), Ign Start (engine mode), and, after the dome light correction below, On, Off and Position 2 for the dome light. The annunciator light keeps Bright (BRT is spelled out, below).
- Ruling (Claude's, the owner's to reverse): a key of a family knows what it selects by its `selects` field, a cover its open position by `open`, the ECAM page keys their page by `selects` (a proof names a page by its number), the APU bleed's on value by key: never a label's text (commit 2aeb60a21).
- Ruling (Claude's, the owner's to reverse): a cover is a control another names as its `guard`, silent and out of Ctrl+M, never found by its label (commit 2aeb60a21, tested).
- Ruling (Claude's, the owner's to reverse): the expand evidence may be a Fenix position word: BRT -> Bright (its lights' "Off, Dim, Bright"), STP -> Stop (its Elapsed Time's "Run, Stop, Reset"), HPA -> hPa (its baro unit's "inHg, hPa"). IN/HG stays (the Fenix writes "inHg", one word, no spelling of IN or HG), and THRT, ABV, BLW and TURB stay (the Fenix writes them so).
- Ruling (Claude's, the owner's to reverse): the ECAM page keys keep the rule's words ("ECAM Engine", "ECAM Bleed"); the system display page's positions are written in the same words, so a key and its page read alike (Cruise and Status, which no key selects, in Title Case).
- Ruling (Claude's, the owner's to reverse): a fourth override reason, "the aircraft's title names another control or is not a cockpit word", only with a measured basis in the why (no control uses it after the correction below). The forward and bulk cargo temperatures put the compartment first ("the aircraft's titles do not say which compartment ([VAR-1])").
- Ruling (Claude's, the owner's to reverse): corrected by a live measurement of 2026-11-29 (A330-300): the storm lights switch takes 0, 1 and 2 (`INI_STORM_LIGHT_SWITCH` follows), and at 2 `INI_POTENTIOMETER_7` went from 100 to 30, back to 100 at 1, so the aircraft's DOME LTS is right: "Dome Lights", positions Storm, Bright and Dim, value 2 added and proven (proof `measured`), 0 and 1 unproven. The dome light takes the aircraft's "CTL Toggle", On and Off; its value 2 keeps a label of its own, "Position 2" (the aircraft lists no string, it moves nothing measurable, and "Off" is now key 1's: two positions of one combo never read alike).
- Ruling (Claude's, the owner's to reverse): the hints the titles lost come back as `hint`: the four temperature selectors' "0 cold, 50 mid, 100 hot" ("middle" shortened: the cockpit selector's label would be 62 characters, over the app's 60), the landing elevation knob's "0 auto, 100 = 14000 feet", the MCDU brightness keys' "the MCDU reader needs it on", the four master keys' "silence"; and the landing elevation read-out's unit, "(feet)".
- Ruling (Claude's, the owner's to reverse): a read-out's labels are in Title Case too ("IRS 1 Aligned", "Captain Chrono State", "Alternate, No Anti-Skid").
- Ruling (Claude's, after the whole-plan review, the owner's to reverse): the aircraft's F/O is the same abbreviation as its FO, so it takes FO's `expand` entry ("First Officer", citing the same Fenix row, "ATC Message First Officer"), read as one word. Changed: "F/O ATC Message", "F/O AP Disconnect" and "F/O INTRAD" read "First Officer ATC Message", "First Officer AP Disconnect" and "First Officer INTRAD", beside their "Captain ..." rows; the switching selectors' "F/O On 3" (attitude and heading, air data, audio) reads "First Officer On 3" beside "Captain On 3", and the ECAM/ND transfer's "F/O" reads "First Officer". The keep table's F, and the words table's POWER (the EFB power rows', above), are no longer used and leave the tables. The cost if wrong: labels the owner may word differently.
- Ruling (Claude's, the owner's to reverse): everything else is accepted as done: the abbreviations the Fenix keeps or does not spell out stay as written (IN/HG, T.O., THRT, ABV, BLW, TURB, HYD, CTL, FLT), NORM, ARM and IGN are words (Norm, Arm, Ign), ELEC and ENG spell out, ATT is a word ("Att HDG Select"); titles taken as written though odd ("Captain Terrain Brightness" for the ND brightness, "TCAS Mode" for the transponder mode, "Green Off" for the electric pump AUTO buttons, "Fuel Pump Engine 1 L 1", "Set RAT Manual On"); the EFIS mode and range selectors with the side first (two Ctrl+M rows); north reference's proven positions kept against the aircraft's numbering; the push-buttons' ON/OFF naming convention; the RAT cover's "RAT manual on guard" kept (its title is OPEN/CLOSE GUARD).
- After the close, the owner's ruling of 2026-12-11 ("engines only"): `A330_ENG1_MASTER` and `A330_ENG2_MASTER` are "Engine 1 Master" and "Engine 2 Master", the Fenix's and the A32NX's row names, not the rule's "Engine 1 Master Cutoff" from the aircraft's ENG1 MASTER CUTOFF. "Master Cutoff: On" means the master is on and fuel flows, but can be heard as fuel cut off, the opposite (the First Officer already said "Engine 1 master" since 2026-12-01). A fifth override reason, "the owner's ruling of <date>: ...", carries it. The rest of the labels stay as the rule writes them.

## Task 5, the rest (2026-11-29)

The events the map did not offer yet, from the survey of 2026-11-29 (above: "A survey of 190 events not yet offered"; A330-300, powered on the ground). Each written once or twice through the aircraft's own input event, every L:var diffed after each write. A survey line's `v` is the event's own START value, the same for every write of that control: the volume knobs show it (`v 0 == if{50} els{0}` wrote 50 and the variable took 50; `v` then wrote 0 and it took 0). So a push-button's two writes of `v 0 == if{1} els{0}` were two writes of 1 where the event's own value started at 0, and of 0 where it started at 1 (EFB power, the cockpit door video, IFEC, the passenger system and the turbulence damper; the sweep of 14:16, below, pressed those with one set of 1): where the variable flipped and flipped back, the control toggles (`mode: toggle`, `press: 1`); where it followed the value written, the control takes its position by value. Labels are the aircraft's titles and position strings by the naming rule; every position is unproven unless a line says otherwise. Each panel below: what was added and how it reads.

### Third Radio Panel and Third Audio (new panels, after the first officer's)

- Radio keys VHF 1 to 3, HF 1 and 2 (`COM3_COM_*`): a set of 1 moved `INI_SELECTED_RADIO_COM3` to 1 to 5 (their `_Push` and `_Release` moved nothing). Keys pressed by one set, a family on that variable (`selects` 1 to 5), read back through the new read-out "Third Radio Panel Selected Radio" (VHF 1 to HF 2).
- The transfer key (`COM3_BTN_TRANSFER`): one set moved `INI_COM3_VHF_ACTIVE`, not reliably: a stateless key pressed by one set ("pressed").
- AM, VOR, LS, ADF, BFO: one set of 1 flipped `INI_COMM_<key>_COM3`, the same set flipped it back: toggles (AM too here: the captain's and first officer's AM are keys with a read-out). NAV: the same on `INI_COMM_NAV_COM3_COMMAND`, behind its cover (`COM3_COM_NAV_COVER`, the aircraft's `COM3_NAV_GLASS` strings; its set moved nothing: it reads its own event, open at 1 as the other covers). NAV is in the sweep's deny list, as radio panels 1 and 2.
- Panel power (`COM3_VHF_ONOFF`): `INI_RMP3_STATE` took 0 and 1 by value (0 Off, 1 On).
- Transmit keys VHF 1 to 3, HF 1 and 2, INT, CAB, SAT 1 and 2 (`COM3_BTN_*`): a set of 1 moved `INI_STBY_TRANSMIT_CHANNEL` to 1 to 9, a second set back to 0. Keys pressed by one set, a family on that variable (`selects` 1 to 9), read back through the new read-out "Third Audio Transmit" (None, VHF 1 to HF 2, Interphone, Cabin, SAT 1, SAT 2).
- PA (`COM3_BTN_PA`): `_Push` set `INI_PA_COM3` and `_Release` cleared it: a momentary key. No `state`: the flag reads 0 again before any read-back, so the key says "pressed".
- INT/RAD (`COM3_INTRAD`): `INI_COM3_INT_RAD_SWITCH` took 0, 1 and 2 by value; positions from the event's own strings (0 RAD, 1 OFF, 2 INT). For the owner: the aircraft's other string set for this switch (`COM3_INT_SWITCH`, "RADIO 3 INT SWITCH", no input event in the catalogue) names the ends the other way round (0 INT, 2 RAD).
- The reception keys (`COM3_<channel>_VOL_BUTTON`, 16): a set stores the value written in `XMLVAR_<channel>_COM3_SWITCH_DOWN` (HF 2's `HF2_2`), as the first officer's: set by value, 0 Off, 1 On.
- The volumes (`COM3_<channel>_VOL`, 16): a set stores 0 to 100 in `XMLVAR_<channel>_VOLUME_COM3`: a continuous control 0 to 100 in steps of 10, said in percent (its input is its own percentage).

### Captain Audio, First Officer Audio and Warnings

- The 16 volumes a side (`CPT_<channel>_VOL`, `FO_<channel>_VOL`): a set stores 0 to 100 in `XMLVAR_<channel>_VOLUME_CPT` / `_FO` (HF 2's `HF2_2`): continuous 0 to 100 in steps of 10, said in percent. The loudspeakers (`CPT_LOUDSPEAKER`, `FO_LOUDSPEAKER`) the same on `INI_LOUDSPEAKER_1` / `_2`. What a volume does in the simulator's own audio is not known (COM VOLUME did not follow, 2026-11-28).
- INT/RAD (`CPT_INTRAD`, `FO_INTRAD`): `INI_CPT_INT_RAD_SWITCH` / `INI_FO_INT_RAD_SWITCH` took 0, 1 and 2 by value; positions from the event's own strings (0 RAD, 1 OFF, 2 INT). For the owner, as the third panel's: the aircraft's other string sets (`CPT_INT_SWITCH`, `FO_INT_SWITCH`, "INT SWITCH", no input event) name the ends the other way round.
- SAT 1 and SAT 2 transmit keys (`CPT_BTN_SAT1` and so on): a set of 1 moved `INI_CPT_TRANSMIT_CHANNEL` / `INI_FO_TRANSMIT_CHANNEL` to 8 and 9, a second set back to 0: they join each side's family (`selects` 8, 9), and the transmit read-outs gain SAT 1 and SAT 2.
- The first officer's PA (`FO_BTN_PA`): `_Push` set `INI_PA_FO`, `_Release` cleared it: a momentary key with no `state` (the flag reads 0 again before any read-back), as the captain's.
- The first officer's ATC MSG (`FO_ATC_MSG`, in Warnings beside the captain's): nothing moved either way: a stateless momentary key.

### Interior Lights and Display Brightness: the lighting

- The overhead and map lights (`CPT_LT_TOGGLE`, `CPT_MAP_TOGGLE`, `FO_LT_CEILING_TOGGLE`, `FO_MAP_TOGGLE`): `INI_POTENTIOMETER_55`, `_56`, `_60` and `_57` took 0 and 1 by value: selectors, 0 Off, 1 On (the aircraft's strings), in Interior Lights.
- The reading lights (`_19`, `_20`), the pedestal and main panel flood lights (`_22`, `_25`), the integral light (`_15`) and the FCU's integral lighting (`MCU_INT_KNOB`, `_16`): a set stores 0 to 100: continuous 0 to 100 in steps of 10, said in percent, in Interior Lights. Those whose first write went from 100 to 0 (integral, the FCU's two, the ND terrain brightness) started at 100: the survey's `v` was 100, so the first write was 0 and the second 100, by value (Claude's ruling).
- The FCU brightness (`MCU_BRT_KNOB`, `_17`) and each side's ND terrain brightness (`CPT_TER_BRT`, `FO_TER_BRT`: `_81`, `_83`; `CAPT_ND_BRIGHTNESS_ACT` / `FO_ND_BRIGHTNESS_ACT` moved with them) the same, in Display Brightness beside the displays' other brightness knobs. The aircraft titles these "ND brightness"; its own `CPT_ND_BRT` is titled "terrain brightness" (kept as written, 2026-11-29).

### Display Brightness: the DCDU and EFB

- The DCDU BRT/DIM rockers (`CPT_DCDU_BRT`, `FO_DCDU_BRT`): `INI_DCDU1_BRIGHTNESS_SWITCH` and `INI_DCDU2_BRIGHTNESSS_SWITCH` (the aircraft's spelling) took 0, 1 and 2 by value (0 Dim, 1 Neutral, 2 Bright). DIM dropped `INI_DCDUn_BRIGHTNESS` to 0 and BRT raised it to 100; NEUTRAL leaves it. Both sides read alike in one panel: the side first. In the sweep's deny list (Claude's ruling): a pick jumps the brightness and NEUTRAL does not restore it.
- The EFB brightness rockers (`CPT_EFB_BRT`, `FO_EFB_BRT`): both set `INI_EFB_BRIGHTNESS_SWITCH` by value (0 Bright, 1 Off, 2 Dim, the aircraft's strings) and jump `INI_EFB_ACTUAL_BRIGHTNESS`; one variable for both: the captain's is its row, the first officer's a silent copy (Step 4's kind). Side first; denied as the DCDU's.
- EFB power (`CPT_EFB_HOME`, `FO_EFB_HOME`): either set flipped `INI_EFB_STATE` (1 at the start), the same set flipped it back (the survey's two writes there were of 0 (the event's own value started at 1); the 14:16 sweep's one-set press of 1 flipped it and a second flipped it back, which is now its measurement): toggles, one variable, the captain's its row. The aircraft's strings are crossed (its key OFF says ON); paired by meaning, value 1 (on) with the string ON (Claude's ruling). Side first ("Captain Power On/Off"); after the whole-plan review the rows say which device too, "Captain EFB Power On/Off" and "First Officer EFB Power On/Off" (the aircraft's titles do not say which device ([VAR-1]), as the cargo temperatures' do not say which compartment).

### Clocks

- The GPS source (`CLOCK_GPS`): `INI_CLOCK_GPS_STATE` took 0, 1 and 2 by value (start 2): positions from the aircraft's strings, 0 Set, 1 INT, 2 GPS.
- The date/set key (`CLOCK_SET`): `_Push` set `INI_CLOCK_DATE_BUTTON` and `_Release` cleared it: a momentary key with no `state` (the flag reads 0 again before any read-back: "Date/Set Button pressed").

### Cockpit Door (new overhead panel, after Flight Control Computers, where the A32NX keeps its cockpit panel)

- The door lock switch (`COCKPIT_DOOR_LOCK`): `INI_COCKPIT_DOOR_LOCK_SWITCH` took 0, 1 and 2 by value (0 Lock, 1 Norm, 2 Unlock, the aircraft's strings; unproven). At 0 the door opened (`INI_COCKPIT_DOOR_OPEN` 1) and no write closed it: in the sweep's deny list, and listed for the owner ("Pairings to check in the sim"). That evening a set of 2 closed it, and the positions were renamed by what they do: 0 Unlock, 2 Lock ("Measured on 2026-11-29, evening").
- The cockpit door video (`CKPT_DOOR_VIDEO`): one set flipped `INI_CKPT_DOOR_VIDEO` (1 at the start), the same set flipped it back (the survey's two writes there were of 0 (the event's own value started at 1); the 14:16 sweep's one-set press of 1 flipped it and a second flipped it back, which is now its measurement): a toggle, 0 Off, 1 On (the aircraft's strings).
- The video key (`VIDEO_BUTTON`, the pedestal's door video on the ECAM, as the Fenix's Cockpit Door panel has it): a toggle on `INI_ECAM_VIDEO_STATE`, Off and On.

### Oxygen

- Passenger masks manual on (`MASK_MAN_BUTTON`): never written (it would drop the cabin's masks): a momentary key with no state, as the RAT's, in the sweep's deny list. Its guard (`MASK_MAN_GAURD`): one set of 1 flipped `INI_OXYGEN_MASK_MAN_GUARD`, the same set flipped it back: a toggle (Claude's ruling on the survey's `v`), 0 Closed, 1 Open (the aircraft's strings OFF CLOSED, ON OPEN), open at 1; the row just before the key, which carries `guard`.
- The timer reset (`TMR_RESET`, beside the masks as the Fenix's Oxygen panel has it): a toggle on `INI_TMR_RESET_STATE`, Off and On.
- The 100 % tests (`CPT_OXY_TEST`, `FO_OXY_TEST`, `STBY_OXY_TEST`): `INI_CPT_OXY_TEST`, `INI_FO_OXY_TEST`, `INI_STBY_OXY_TEST` took 0 and 1 by value; the aircraft's strings are PRESS, so 0 Off, 1 On; the three titles read alike: "Captain", "First Officer" and the event's own "Standby" first.
- The pressure and overpressure tests (`OXY_TEST_BLACK_CPT`, `OXY_TEST_RED_CPT`, the first officer's, and `OXY_TEST_BLACK`, `OXY_TEST_RED`): `_Push` set the event's own flag (`OXY_TEST_BLACK_CPT`, `INI_OXY_TEST_RED_FO`, ...) and `_Release` cleared it: momentary keys with no `state`. The last two share the title "OXY MASK OVERPRESSURE TEST": the event's own word first ("Black", "Red").

### Electrical, Calls and Evacuation: the emergency controls

- The emergency generator test (`EMER_GEN_TEST_BUTTON`, Electrical): never written: a momentary key, in the sweep's deny list. Its guard (`EMER_GEN_TEST_GAURD`): every set flipped `INI_EMER_GEN_TEST_BUTTON_GUARD` (a set of 0 too): a toggle, 0 Closed, 1 Open (the aircraft's strings OFF CLOSED, ON OPEN), open at 1.
- MAN ON (`MAN_ON`, Electrical): never written (it deploys the RAT): a momentary key, denied. Its guard (`MAN_ON_COVER`): one set of 1 flipped `INI_MAN_ON_GUARD` and the same set flipped it back: a toggle (Claude's ruling on the survey's `v`), 0 Closed, 1 Open.
- The emergency call (`EMER_CALL`, Calls): never written (it calls the cabin): a momentary key, denied. Its cover (`EMER_CALL_COVER`): its set moved nothing, so it reads its own event, as the other covers; the aircraft has no string for it ("Emergency Call Guard", Closed at 0, Open at 1).
- Evacuation (a new overhead panel after Cockpit Door, as the A32NX orders them): the CAPT/PURS selector (`EVAC_CPT_TOGGLE`: `INI_EVAC_SELECTOR_SWITCH` 0 and 1 by value, 0 Captain/Purser, 1 Captain); the command (`EVAC_COMMAND`, never written, denied) behind its cover (`EVAC_COMMAND_COVER`, the aircraft's `EVAC_COMMAND_GAURD` strings; it moved nothing, so it reads its own event); the horn shutoff (`EVAC_HORN`, never written, denied).

### Landing Gear: the gravity extension

- The handle (`GRAVITY_GEAR_TOGGLE`, "LDG GEAR GRAVITY EXTN HANDLE"): never written (it would lower the gear by gravity): a selector reading its own event, 0 Reset, 1 Off, 2 Down (the aircraft's strings), in the sweep's deny list.
- Its outer guard (`GRAVITY_GEAR_OUTER_GAURD`): `INI_GRAVITY_GEAR_OUTER_GAURD` took 1 and 0 by value: the handle's cover (its row just before the handle), 0 Closed, 1 Open (the aircraft's string is OPEN/CLOSE GUARD, an action: the covers' state words), open at 1. Both positions proven (proof `measured`, 2026-11-29 14:40): the left and right gear extension guards move only while it reads 1.
- The left and right gear extension guards (`GRAVITY_GEAR_LEFT_GAURD`, `_RIGHT_GAURD`) sit behind the outer guard (measured on 2026-11-29, in the afternoon): with the outer guard's event at 1 (`INI_GRAVITY_GEAR_OUTER_GAURD` 0 to 1) their events moved `INI_GRAVITY_GEAR_LEFT_GAURD` and `INI_GRAVITY_GEAR_RIGHT_GAURD` 0, 1 and back to 0; with it at 0 they moved nothing (the survey's "moved nothing" and the 14:16 sweep's "dead" were both with it closed). They read those two variables now, by value, Closed at 0 and Open at 1 (unproven), after the outer guard and the handle (moved there after the whole-plan review: a pilot meets the outer guard, then the handle it covers, then the guards behind it; the outer guard stays just before the handle). They carry no `guard`: one guard row covers the one switch just after it (the README's layout and the generator's test, which the panel follows), and the outer guard's row already covers the handle, so a guard over three rows has no place in the map. A pilot opens the outer guard first; the sweep, which opens a guard only for the switch it covers, finds them dead while it is closed.

### Fuel, Landing Gear and Pressurization: the guarded selectors the aircraft interlocks

Measured with each guard open (its variable at 1) and closed (0): at 0 the selector moved nothing, at 1 it moved. So each guard's 0 is Closed and 1 Open, both proven (proof `measured`, the switch's refusal), and the guard is the selector's cover (`guard`, its row just before it, open at 1).

- Trim tank feed (`FUEL_FEED_TOGGLE`, Fuel): `INI_TRIM_TANK_SELECTOR` by value, 0 Isolation, 1 Auto, 2 Open (the aircraft's ISOL, AUTO, OPEN; ISOL spells out as the Fenix's "Cargo Aft Isolation Valve" writes it). `INI_TRIM_TANK_ISOL_VALVE` read 0 at ISOL and 1 at OPEN: those two proven (proof `measured`), Auto not told apart. Its guard (`FUEL_FEED_TOGGLE_GAURD`): `INI_TRIM_TANK_SELECTOR_GUARD`.
- Landing gear system (`LDG_SYS_TOGGLE`, Landing Gear): `INI_LDG_SYS_SWITCH` by value, 0 Off, 1 BK Up, 2 Norm (rests at 2); unproven. Its guard (`LDG_SYS_TOGGLE_GAURD`): `INI_LDG_SYS_SWITCH_GUARD` (the aircraft's strings ON CLOSED, OFF OPEN).
- Pressurization manual valve selector (`VALVE_SEL`, Pressurization): `INI_CAB_PRESS_VALVE_SEL_SWITCH` by value, 0 Aft, 1 Both, 2 Forward (rests at 1); unproven. Its guard (`VALVE_SEL_GAURD`): `INI_CAB_PRESS_VALVE_SEL_SWITCH_GUARD`.
- The pressurization manual V/S switch (`VS_CTL`, Pressurization, not guarded): `INI_MAN_VS_CONTROL_SWITCH` took 0, 1 and 2 by value (0 Up, 1 Neutral, 2 Down, rests at 1); unproven.
- The sweep plans the three with their guards opened and closed (18 guarded switches opened, from 14).

### Maintenance (new overhead panel, after Engine Start, as the Fenix's), Engine Start, Air Conditioning, Printer (new pedestal panel) and Flight Controls (new pedestal panel, after Parking Brake)

- Keys with a state, in Maintenance: ground HF datalink (`GND_HF_DATA`, `INI_GND_HF_DATA_LINK_STATE`), IFEC (`INI_IFEC_STATE`, 1 at the start), the passenger system (`PAX_SYS`, `INI_PAX_SYS_STATE`, 1 at the start), the service interphone override (`SVCE_OVRD`, `INI_SVCE_OVRD_STATE`) and the turbulence damper (`TURB_DAMP`, `INI_TURB_DAMPER_STATE`, 1 at the start): one set flipped the variable and the same set flipped it back: toggles, 0 Off, 1 On. For the three that read 1 at the start (IFEC, the passenger system, the turbulence damper) the survey's two writes were of 0 (the event's own value started at 1); the 14:16 sweep's one-set press of 1 flipped each and a second flipped it back, which is now their measurement; the other two took one set of 1 in the survey. Not denied (Claude's ruling: reversible, they call no one). The waste key (`WASTE_FO`): `INI_WASTE_FO` took 1 and 0 by value: a selector, 0 Off, 1 On.
- Momentary keys, in Maintenance: the APU auto-extinguishing reset (`INI_APU_EXTING_RESET_BUTTON`), cabin rest (`INI_CAB_REST_BUTTON`) and flight reset (`INI_FLT_RESET_BUTTON`): `_Push` set the flag and `_Release` cleared it, so no `state`; the air conditioning reset: nothing moved. Each says "pressed".
- N1 mode 1 and 2 (`N1_MODE_1`, `N1_MODE_2`, Engine Start, beside the manual starts as the Fenix's Engine panel has them): nothing moved: stateless keys, each behind its cover (the aircraft's `N1_MODE_n_GAURD` strings; the cover moved nothing and reads its own event). The sweep presses no key without a state, so these two are not swept.
- The cargo temperature preselect (`CARGO_TEMP_PRESEL`, Air Conditioning): nothing moved: a stateless key.
- The printer keys (`PRINTER_OFF`, `PRINTER_SLEW`, `PRINTER_TEST`), the paper alarm and ACMS print (Printer): nothing moved, or ACMS print's flag (`ACMS_PRINT_BUTTON`) only while pushed: stateless keys.
- The rudder trim reset (`TRIM_RESET`, Flight Controls, as the Fenix's Flight Controls panel has it): nothing moved: a stateless key. (That evening, with the hydraulics on and the trim off zero, one set of its input event reset the trim and its `_Push` and `_Release` did nothing: it is pressed by one set, `press` 1.)

### Warnings: the autoland light test

- The captain's and first officer's autoland keys (`CPT_AUTOLAND`, `FO_AUTOLAND`): either set of 1 flipped `INI_AUTOLAND_LIGHT_TEST`, the same set flipped it back: toggles, 0 Off, 1 On, one variable for both sides: the captain's is its row, the first officer's a silent copy (Step 4's kind). Beside today's "Autoland Warning" read-out (`INI_AUTOLAND_LIGHT`).

### Flight Controls: the disconnects

- The sidesticks' AP disconnects (`CPT_JOY_DISCO`, `FO_JOY_DISCO`): `_Push` and `_Release` moved nothing; one set of 1 set `INI_SIDESTICK_DISCO_SOUND_LEFT` / `_RIGHT` to 1, a latched sound flag that no write cleared (nothing was engaged): not a state. Keys pressed by one set (the route that reached the aircraft), stateless ("pressed"). In the sweep's deny list (Claude's ruling: the latched flag).
- The thrust levers' A/THR disconnects (`ENG1_ATDISCO`, `ENG2_ATDISCO`): nothing moved either way (nothing engaged): stateless momentary keys. Both titled "AUTOTHROTTLE DISCONNECT": the event's own word first ("Engine 1", "Engine 2"). Not denied (Claude's ruling).
- The tiller disconnects (`CPT_TILLER_DISCO`, `FO_TILLER_DISCO`): nothing moved: stateless momentary keys.

### Standby Instrument: the ISIS brightness

- ISIS minus and plus (`ISIS_MINUS`, `ISIS_PLUS`): `_Push` moved `INI_ISIS_BRIGHTNESS` (1 to 0 on minus, 0 to 1 on plus) and the key's own command flag (`INI_ISIS_MINUS_COMMAND`, `_PLUS_COMMAND`), `_Release` cleared the flag; a set moved nothing. Momentary keys with no `state` (Claude's ruling: no family), each says "pressed".
- A read-out of `INI_ISIS_BRIGHTNESS` ("ISIS Brightness", no positions: a silent display row, its value as a number); its scale beyond 0 and 1 is not known.

### Instrument Switching, Weather Radar and Air Conditioning: the remaining selectors

- The DDRMI VOR/ADF selectors (`VOR_TOGGLE1`, `VOR_TOGGLE2`): `INI_VOR_ADF1_RMI_STATE` / `INI_VOR_ADF2_RMI_STATE` took 1 and 0 by value: 0 VOR 1 (VOR 2), 1 ADF 1 (ADF 2), the aircraft's strings.
- The first officer's EFIS DMC selector (`FO_EFIS_DMC_NORM`): `INI_EFIS_DMC_NORM_STATE_FO` took 0, 1 and 2 by value (rests at 2): positions from its own strings, 0 "1", 1 "3", 2 Norm; unproven. It reads alike with the captain's in one panel: both take the side first, so today's `A330_EFIS_DMC` reads "Captain EFIS DMC Selector" (its positions unchanged).
- The weather radar control side (`WX_CTRL`): `INI_WX_CTRL_SWITCH` took 1 and 0 by value: 0 Off, 1 On (the aircraft's strings; what each side means is not known).
- The cargo air temperature mode (`CARGO_AIR_TEMP_MODE`): its sets moved nothing: a selector reading its own event, 0 Off, 1 Norm, 2 Max (the aircraft's strings).

### Flight Controls: the rudder trim

- The rudder trim knob (`RUDDER_TRIM`): never written (it would trim the rudder): a selector reading its own event, 0 Nose Left, 1 Center, 2 Nose Right (the aircraft's strings), first in Flight Controls, beside its reset. It is spring-loaded in the aircraft, so a pick away from CENTER keeps trimming until CENTER is picked (the README says so); in the sweep's deny list.
- Left out after the whole-plan review (2026-11-29, Claude's ruling, the owner's to reverse): a selector stays where a pick puts it, so a pilot who picked Nose Left to trim a little would get trim that keeps running, and the aircraft gives no trim read-out to hear it by. `AIRLINER_RUDDER_TRIM` is in `left_out` until a momentary press and a read-out are measured; the key `A330_RUD_TRIM` is retired (`retired_keys`), and its deny-list line is gone with it. The reset key (`TRIM_RESET`) stays. The cost: for now a pilot cannot trim the rudder from BA's panels.
- Measured that evening ("Measured on 2026-11-29, evening", below): the aircraft has trim variables (`RUDDER_TRIM_ACTUAL_ANGLE`, `RUDDER_TRIM_TARGET_ANGLE`), but the trim did not run on the ground with the batteries, external power and the ADIRS, so neither is proven a read-out yet; "gives no trim read-out" now reads "no trim read-out is proven". Then, in that evening's second session with the hydraulics on, the trim ran: the simulator's `RUDDER_TRIM_LEFT` and `_RIGHT` step it about 0.55 degrees a press and `RUDDER_TRIM_ACTUAL_ANGLE` reads it, so Flight Controls offers the two nudges, the read-out "Rudder Trim" and the reset key pressed by one set (Claude's ruling, the owner's to reverse: the A32NX's and the A380's way; the cost if wrong: three rows the owner may want otherwise). The knob's own event stays left out and `A330_RUD_TRIM` stays retired.

### Landing Gear: the nose wheel towing cover

- `NWS_BUTTON_COVER` (the brief named none for it; Claude's ruling): its set moved nothing, as every cover's: it reads its own event, Closed at 0 and Open at 1 (the aircraft's `NWS_BUTTON_GAURD` strings, ON CLOSED, OFF OPEN), open at 1, its row just before the towing switch. `A330_NWS_TOWING` (key unchanged) now carries its `guard`, so the sweep opens the cover for it.

### The sweep of these controls (2026-11-29 14:16) and the nested gravity guards (the afternoon)

- The 197 new rows swept live through the app's own route (the panel sweep, a build of this map; MSFS 2024, the A330-300 (GE), powered on the ground): 118 controls swept, none not reached, no SimConnect exception, every control put back. 220 rows read-only (the read moved as written), 55 already there (knobs and volumes resting at 0, the selected VHF 1 transmit). The toggles (IFEC, the passenger system, the turbulence damper, the cockpit door video, EFB power and the rest) each flipped on one set of 1 and flipped back on a second.
- Two dead: the left and right gravity gear extension guards (a write of 1 moved nothing, not even their own event's value). Measured in the afternoon: they are nested behind the outer guard (Landing Gear, above): with the outer guard open their events move `INI_GRAVITY_GEAR_LEFT_GAURD` and `INI_GRAVITY_GEAR_RIGHT_GAURD`, with it closed nothing. Their reads are those variables now, and the outer guard's Closed and Open are proven by it.

### Left out (`left_out`), with the reason

- `AIRLINER_HDVS`: the FCU's HDG-V/S TRK-FPA key (`INI_TRACK_FPA_STATE`): pressed by the definition's FCU window (through the `INI_FCU_HDG_VS_COMMAND` press flag).
- `AIRLINER_COM3_COMM_MHZ`, `AIRLINER_COM3_COMM_KHZ`: the third VHF's tuning knobs: VHF 3 is the data radio, and the simulator's COM 3 events move nothing (measured 2026-11-28).
- `AIRLINER_CPT_BARO_SET`, `AIRLINER_FO_BARO_SET`: the altimeter knob's turn: the altimeter window sets the pressure by value (the definition writes only the knobs' push and pull, `_PUSH` and `_PULL`).
- `AIRLINER_ISIS_BARO_OUTER`: the standby baro's turn: moved nothing measurable (2026-11-28).
- `AIRLINER_ELEVATORTRIM`: the pitch trim wheel: moved nothing measurable (2026-11-28).
- `AIRLINER_COCKPITDOOR`: moves only `INI_COCKPITDOOR`, whose effect is not known; the door's open state did not follow it.
- `AIRLINER_CPT_OXY_COVER`, `AIRLINER_FO_OXY_COVER`: an oxygen mask's stowage door: moves only its own variable.
- `AIRLINER_CMC1`, `AIRLINER_CMC1_COVER`: the maintenance computer's key: not written (it may start a maintenance test); its cover moves nothing.
- `DOOR_LOCK_BACK`, `DOOR_LOCK_BULK`, `DOOR_LOCK_FRONT`, `DOOR_LOCK_LEFT`, `DOOR_LOCK_RIGHT`: not the cockpit's controls: no aircraft string, not written (door locks).
- `AIRLINER_RUDDER_TRIM` (after the whole-plan review, 2026-11-29): the rudder trim knob is spring-loaded: a set away from CENTER keeps trimming, and no trim read-out is proven (that evening's words; it read "the aircraft gives no trim read-out"); left out until a momentary press and a read-out are measured ("Flight Controls: the rudder trim", above).

With these, every catalogued event is a control or in `left_out`: the `not_yet_offered` list and the generator's allowance for it (`PLAN_04_OPEN`) are gone, and a curation that holds the list again is refused.

### Rulings

Claude's rulings of 2026-11-29 on this section, each the owner's to reverse:

- Ruling (Claude's, the owner's to reverse): `AIRLINER_NWS_BUTTON_COVER`, which the first rulings did not name, is offered as the nose wheel towing switch's cover (the aircraft's `NWS_BUTTON_GAURD` strings), and `A330_NWS_TOWING` carries its `guard`; its key stays.
- Ruling (Claude's, the owner's to reverse): a survey line's `v` is the event's start value, the same for every write. So the MAN ON guard and the passenger masks' guard toggle, as the emergency generator test's guard does, and the potentiometers whose first write went from 100 to 0 started at 100 and take their value as written.
- Ruling (Claude's, the owner's to reverse): added to the sweep's deny list, each with its reason: the cockpit door lock switch (its LOCK left the door open and no write closed it; that evening's measurement: 0 opens the door and only 2 closes it, so a put-back to NORM leaves it open, the reason the deny list now gives), both DCDU rockers and both EFB brightness rockers (a pick jumps the brightness and NEUTRAL does not restore it), the third radio panel's NAV (as radio panels 1 and 2), both sidestick AP disconnects (a latched sound flag). Not denied: the A/THR disconnects, the passenger system, IFEC and cabin rest (reversible; they call no one). The controls never written (the masks' manual on, the emergency generator test, MAN ON, the emergency call, the evacuation command and horn shutoff, the gravity gear handle, the rudder trim) are denied as the first rulings said.
- Ruling (Claude's, the owner's to reverse): INT/RAD offers the event the survey measured (`*_INTRAD`, moving `INI_*_INT_RAD_SWITCH`), positions from its own strings, unproven; the other event's opposite strings are listed for the owner. That other key (`*_INT_SWITCH`) has no input event in the catalogue, so nothing else is offered or left out for it.
- Ruling (Claude's, the owner's to reverse): EFB power is paired by meaning: value 1 (on) with the aircraft's string ON (its key OFF).
- Ruling (Claude's, the owner's to reverse): the ISIS brightness keys are no family: two push keys with no state (each says "pressed"), and a read-out of `INI_ISIS_BRIGHTNESS` with no positions.
- Ruling (Claude's, the owner's to reverse): accepted as proposed: the momentary keys whose flag clears on release carry no `state`; the sidestick disconnects are pressed by one set; the third radio panel's AM is a toggle; the unit-label test checks the hint, not the label's own numbers ("VHF 1 Volume"); both EFIS DMC selectors take the side first; a PRESS string's position override gives the established reason; the pinned counts follow the map.
- Ruling (Claude's, the owner's to reverse): a copy's pick arms the first row's echo only when the announcer is not suppressed (a First Officer write said nothing, so it mutes nothing).
- Ruling (Claude's, after the whole-plan review, the owner's to reverse): the rudder trim knob, denied in the sweep above, is left out and its key retired until a momentary press and a read-out are measured ("Flight Controls: the rudder trim"); the cost if wrong: for now a pilot cannot trim the rudder from BA's panels.

### Labels the rule gives that read oddly (kept as the rule writes them, for the owner)

- "N 1 Mode 1", "N 1 Mode 2" and their guards: clause 1 puts a space between a letter and a digit after it (the aircraft's N1).
- "Temperature PRESEL" (the cargo temperature preselect: PRESEL is kept, the Fenix has no spelled-out word), "AIRCOND Reset", "BK Up" (the landing gear system's backup position), "Waste First Officer", "Landing System" (the aircraft's LDG SYS), "First Officer Light" (the aircraft's FO LIGHT, the ceiling light), "Video Button" (the ECAM's door video).
- The third radio panel's radio keys and the third audio panel's transmit keys share the aircraft's titles ("COM 3 Button VHF 1"); they sit in different panels.

## Order (plan 04 Task 6, 2026-11-29)

Inside each panel, the controls a pilot uses on every flight come first, in the order the simulator's own procedures
first use them (spec R11). The procedures are the simulator's own (its tablet's Checklists page, MSFS 2024, captured
2026-11-20: 38 procedures, 629 items, in the tablet's order), quoted here by number and item. Each item was matched by
what it acts on (its subject and action) to BA's controls: an item whose clue is a check, a call, a reading, a clearance or
a briefing has no control; an item on a control BA offers outside the map (the FCU, MCDU and EFB windows, the altimeter
window, the flap, speedbrake, ground spoilers, gear, parking brake and autobrake rows, the typed COM frequencies and
squawk) is matched there and not listed in the file, which holds only the map's keys.

- Items: 629. On the map's controls: 164 sure and 22 unsure (listed below by key and place). Asked of the
  owner, nothing placed: 16. Elsewhere in BA: 132. No control: 267. Missing control: 28.
- `tools/a330-gen/data/procedure_order.json`: the 37 procedures with an id, in the capture's order, each with the
  map keys its items act on, in the items' order, each once a procedure; 136 keys in all.
- Tiers (the curation's `tier`): 1, what a procedure moves (140, with the guards of the guarded ones); 2, set once or as
  needed, tests, display options and read-outs (249); 3, non-normal (a control that rests where a normal flight leaves
  it, moved only by a non-normal procedure), emergency and maintenance (157 at this task; 156 since the rudder trim
  knob was left out after the whole-plan review). Each non-own panel's `control_order` lists
  tier 1 by first use, then tier 2, then tier 3, each of the last two in the panel's order before this task; a guard
  just before its switch. One exception, the BlueBird 757's: the Fire and Warnings panels list tier 3 first (below).
  Nothing but the order changed in the map: every key, label, value, input, read and proven flag is as it was (checked
  by script before each commit).

### The procedures, in the capture's order

| # | Procedure | id | Items | On the map's controls | Asked, not placed | Elsewhere in BA | No control | Missing |
|---|---|---|---|---|---|---|---|---|
| 1 | PREFLIGHT WALK-AROUND | none | 76 | 0 | 0 | 1 | 75 | 0 |
| 2 | PRELIMINARY COCKPIT PREP | `PRELIMPREP` | 50 | 17 | 4 | 6 | 21 | 2 |
| 3 | COCKPIT PREPARATION | `COCKPITPREP` | 112 | 44 | 1 | 30 | 36 | 1 |
| 4 | BEFORE PUSHBACK OR START | `BEFOREPUSHORSTART` | 11 | 1 | 0 | 5 | 4 | 1 |
| 5 | BEFORE ENGINES START (TO LINE) | `BEFOREENGSTARTTOLINE` | 8 | 1 | 0 | 2 | 5 | 0 |
| 6 | BEFORE ENGINES START | `BEFOREENGINESTART` | 12 | 2 | 0 | 0 | 8 | 2 |
| 7 | BEFORE ENGINES START (BELOW LINE) | `BEFOREENGSTARTBLWLINE` | 6 | 2 | 0 | 1 | 0 | 3 |
| 8 | ENGINES START | `ENGINESTART` | 7 | 3 | 0 | 0 | 4 | 0 |
| 9 | AFTER ENGINES START | `AFTERENGSTART` | 14 | 7 | 0 | 2 | 5 | 0 |
| 10 | AFTER START CHECKLIST | `AFTERSTARTCHKLIST` | 6 | 2 | 1 | 1 | 2 | 0 |
| 11 | TAXI OUT | `TAXIOUT` | 28 | 8 | 0 | 6 | 11 | 3 |
| 12 | BEFORE TAKEOFF (TO LINE) | `BEFORETAKEOFFTOLINE` | 11 | 3 | 0 | 3 | 5 | 0 |
| 13 | RUNWAY LINEUP | `RUNWAYLINEUP` | 10 | 4 | 0 | 0 | 5 | 1 |
| 14 | BEFORE TAKEOFF (BELOW LINE) | `BEFORETAKEOFFBLWLINE` | 5 | 3 | 0 | 0 | 2 | 0 |
| 15 | TAKEOFF | `TAKEOFF` | 35 | 8 | 0 | 5 | 14 | 8 |
| 16 | AFTER TAKEOFF | `AFTERTAKEOFF` | 6 | 6 | 0 | 0 | 0 | 0 |
| 17 | CLIMB (TO LINE) | `CLIMBTOLINE` | 3 | 0 | 0 | 0 | 3 | 0 |
| 18 | CLIMB | `CLIMB` | 5 | 2 | 0 | 3 | 0 | 0 |
| 19 | CLIMB (BELOW LINE) | `CLIMBBLWLINE` | 1 | 0 | 0 | 1 | 0 | 0 |
| 20 | FL100/10,000 FT CLIMB | `FL100CLIMB` | 7 | 3 | 0 | 2 | 2 | 0 |
| 21 | TOP-OF-CLIMB/CRUISE | `CRUISE` | 13 | 1 | 8 | 1 | 3 | 0 |
| 22 | DESCENT PREPARATION | `DESCENTPREP` | 27 | 4 | 0 | 13 | 10 | 0 |
| 23 | DESCENT | `DESCENT` | 7 | 0 | 1 | 5 | 1 | 0 |
| 24 | FL100/10,000 FT DESCENT | `FL100DESCENT` | 7 | 5 | 0 | 1 | 1 | 0 |
| 25 | APPROACH | `APPROACH` | 6 | 2 | 0 | 2 | 2 | 0 |
| 26 | INITIAL APPROACH | `INITIALAPPROACH` | 7 | 1 | 0 | 2 | 4 | 0 |
| 27 | INTERMEDIATE/FINAL APPROACH | `FINALAPPROACH` | 22 | 4 | 1 | 6 | 10 | 1 |
| 28 | ILS APPROACH (LOC G/S) | `ILSAPPROACH` | 12 | 1 | 0 | 3 | 7 | 1 |
| 29 | RNAV APPROACH | `RNAVAPPROACH` | 16 | 2 | 0 | 5 | 8 | 1 |
| 30 | NON-PRECISION APPROACH (TRK/FPA) | `NONPRECSNAPPROACH` | 18 | 2 | 0 | 10 | 5 | 1 |
| 31 | LANDING | `LANDING` | 5 | 0 | 0 | 3 | 2 | 0 |
| 32 | GO-AROUND | `GOAROUND` | 19 | 2 | 0 | 7 | 7 | 3 |
| 33 | AFTER LANDING PROCEDURE | `AFTERLANDINGPROC` | 16 | 13 | 0 | 2 | 1 | 0 |
| 34 | AFTER LANDING CHECKLIST | `AFTERLANDINGCHKLIST` | 6 | 4 | 0 | 2 | 0 | 0 |
| 35 | PARKING PROCEDURE | `PARKINGPROC` | 12 | 8 | 0 | 1 | 3 | 0 |
| 36 | PARKING CHECKLIST | `PARKINGCHKLIST` | 7 | 6 | 0 | 1 | 0 | 0 |
| 37 | SECURING AIRCRAFT | `SECUREAIRCRAFTPROC` | 10 | 9 | 0 | 0 | 1 | 0 |
| 38 | SECURING AIRCRAFT CHECKLIST | `SECUREAIRCRAFTCHKLIST` | 6 | 6 | 0 | 0 | 0 | 0 |

- 1, the walk-around, has no procedure id and no control: 75 exterior checks, and "CHOCKS: REMOVED. Remove chocks",
  the EFB's ground services. It is not in the file.
- The untitled procedure id `BEFOREENGSTART` holds 6's DOORS item and its WINDOWS AND DOORS heading: it belongs to 6.
- A procedure whose items act on no map control is in the file with an empty list, so the file keeps the flight's
  sequence: 17 (CLIMB (TO LINE)), 19 (CLIMB (BELOW LINE)) and 31 (LANDING).
- The reading: the clue decides. CHECK, CHECKED, VERIFY, CONFIRM, MONITOR, ANNOUNCE, OBTAIN, REVIEW of a memo, COMPLETED,
  RECEIVED, ADVISE and PERFORM a briefing have no control. Anything else (SET, SELECT, PRESS, ON, OFF, ARM, ADJUST, TUNE, a
  checklist's bare response such as ON/AUTO, and AS REQUIRED) acts on the item's subject. Two readings go further, both
  on the capture's own text and listed for the owner: the batteries' CHECK in 2.9 (its clue asks that they be ON (AUTO)
  and no earlier item switches them on), and a block heading that says to press a key (3.109, 3.110). An SD page's CHECK
  or REVIEW is a check: that the page shows only when its key calls it was recalled, so it places no key (the ruling of 2026-11-29).

### Missing controls (for Task 5 and the owner)

Items that act on something BA offers no control for. None is dropped as "no control".

- The brake pedals (no input event: the pilot's own hardware): items 2.45, 2.47, 11.7, 15.9.
- The thrust levers (ENGINE_THROTTLE_1/2 left out: the pilot's own throttle hardware): items 3.57, 6.9, 7.4, 11.6, 15.6, 15.10, 15.26, 32.1, 32.11.
- The seat (no input event for its position; the armrests are left out as cockpit furniture): item 4.7.
- The flight deck door itself (AIRLINER_COCKPITDOOR left out: it moves only INI_COCKPITDOOR, the door's open state did not follow it): items 6.6, 7.1.
- The cockpit windows (AIRLINER_CPT_WINDOW_HANDLE / FO left out: cockpit furniture); the doors are the EFB's: item 7.2.
- The tiller and the rudder pedals (no input event: the pilot's own hardware): item 11.10.
- The sliding tables (AIRLINER_CPT_TRAY_CLICK / FO left out: cockpit furniture): items 13.8, 27.19.
- The sidestick (no input event: the pilot's own hardware): items 15.7, 15.8, 15.21, 32.2.
- The rudder pedals (no input event: the pilot's own hardware): item 15.11.
- The thrust levers and the sidestick (a go-around: TOGA and rotation): items 28.12, 29.16, 30.18.

### For the owner: unsure matches and questions, by key and place

An item is a place by procedure and item number (2.9: the ninth item of 2, PRELIMINARY COCKPIT PREP). Each match names its basis: the capture's own text, the aircraft's strings (`data/control_names.json`), or, for the questions at the end, a reading that was recalled and never seen in the sim. A recalled reading places nothing (the ruling of 2026-11-29).

Unsure matches that are the controls' first use, so the match decides where the controls sit (in `procedure_order.json` as written here):

- `A330_BAT1`, `A330_BAT2`, `A330_APU_BAT` at 2.9 (BATTERY 1, 2 & APU BATTERY PUSH BUTTON SWITCH: CHECK): basis, the capture: its clue asks that they be ON (AUTO), and no earlier item switches them on, so the item is read as switching them on.
- `A330_FWD_CARGO_TEMP`, `A330_BULK_TEMP` at 2.23 (TEMPERATURE: AS REQUIRED): basis, the capture's block heading CARGO AIR COND PANEL (SET); its clue's 'Cockpit Temp' repeats the item before.
- `A330_DOME`, `A330_STBY_COMPASS_LT`, `A330_CPT_CONSOLE_LT`, `A330_FO_CONSOLE_LT`, `A330_STORM_LT`, `A330_CPT_OVHD_LT`, `A330_CPT_MAP_LT`, `A330_FO_OVHD_LT`, `A330_FO_MAP_LT`, `A330_CPT_READING_LT`, `A330_FO_READING_LT`, `A330_PED_FLOOD_LT`, `A330_MAIN_PNL_FLOOD_LT`, `A330_INTEG_LT`, `A330_FCU_INTEG_LT` at 2.25 (COCKPIT LIGHTS: AS REQUIRED): basis, the capture's words 'SET Cockpit Lights (As Required)', read as every interior light but the annunciator light switch (TEST, BRT, DIM: a test and the lights' brightness).
- `A330_CLOCK_GPS` at 3.37 (CLOCK: SET): basis, the aircraft's strings: CLOCK GPS, whose positions are SET, INT and GPS; its DATE/SET BUTTON is the other candidate.
- `A330_ATT_HDG`, `A330_AIR_DATA`, `A330_AUDIO_SW`, `A330_FM_SW`, `A330_ECAM_ND_XFR`, `A330_EFIS_DMC`, `A330_FO_EFIS_DMC` at 3.56 (SWITCHING PANEL: NORM): basis, the capture's SWITCHING PANEL as BA's Instrument Switching panel, and the aircraft's strings, which give each of these selectors a NORM position; whether the aircraft's own switching panel holds the audio and FM selectors is not known.
- `A330_ISIS_BARO_STD` at 3.96 (BAROMETRIC REFERENCE: SET ALL): basis, the capture's SET ALL, read as every baro reference, the standby's QNH/STD key (ISIS BARO INNER) too.
- `A330_ECAM_PRESS` at 3.109 (PRESS SD PAGE: CHECK): basis, the capture's block heading SD PAGE PUSH BUTTON (PRESS).
- `A330_ECAM_STS` at 3.110 (INOP SYS DISPLAY: CHECK): basis, the capture's block heading STS PAGE PUSH BUTTON (PRESS).
- `A330_CLOCK_CHR` at 15.12 (CHRONO: START): basis, the aircraft's strings: its clock's key is titled CHRONO, the glareshield keys CPT CHRONO and FO CHRONO, and the capture names no side; the glareshield keys are the other candidates.
- `A330_CPT_AP_DISC`, `A330_FO_AP_DISC` at 28.11 (AUTO PILOT: AS REQUIRED): basis, the aircraft's strings: the capture's DISCONNECT is these keys' title (CPT AP DISCONNECT, F/O AP DISCONNECT); the FCU window's AP key is the other way.

Unsure matches that name controls an earlier item already placed, so the match changes no place:

- `A330_EXT_A`, `A330_EXT_B` at 4.10 (EXT PWR: CHECK): basis, the capture's '(De-select)', read as switching external power off.
- `A330_RUD_TRIM_RESET` at 10.5 (RUDDER TRIM: ZERO): basis, the capture: its 9.8 presses the RESET PUSH BUTTON under RUDDER TRIM POSITION.
- `A330_TO_CONFIG` at 12.11 (T.O CONFIG: NORM): basis, the capture's words: T.O CONFIG set to NORM, read as the T.O CONFIG test.
- `A330_WING_LT`, `A330_NAV_LOGO` at 15.35 (OTHER EXTERIOR LIGHTS: AS REQUIRED): basis, the capture's words: 'other exterior lights' read as the wing and nav/logo lights.
- `A330_ISIS_BARO_STD` at 18.3 (BAROMETRIC REFERENCE: SET): basis, the capture's SET STD, read as every baro reference, the standby's too.
- `A330_WX_TILT`, `A330_WX_GAIN` at 22.23 (RADAR: ADJUST): basis, the capture's words: the radar adjusted with its tilt and gain knobs.
- `A330_WX_TILT`, `A330_WX_GAIN` at 26.6 (RADAR: ADJUST): basis, the capture's words: the radar adjusted with its tilt and gain knobs.
- `A330_CPT_AP_DISC`, `A330_FO_AP_DISC` at 29.12 (AUTO PILOT: OFF): basis, the aircraft's strings: the capture's DISCONNECT is these keys' title (CPT AP DISCONNECT, F/O AP DISCONNECT); the FCU window's AP key is the other way.
- `A330_CPT_AP_DISC`, `A330_FO_AP_DISC` at 30.14 (AUTO PILOT: OFF): basis, the aircraft's strings: the capture's DISCONNECT is these keys' title (CPT AP DISCONNECT, F/O AP DISCONNECT); the FCU window's AP key is the other way.
- `A330_WING_LT`, `A330_NAV_LOGO` at 33.5 (OTHER EXTERIOR LIGHTS: AS REQUIRED): basis, the capture's words: 'other exterior lights' read as the wing and nav/logo lights.
- `A330_WING_LT`, `A330_NAV_LOGO` at 35.9 (OTHER EXTERIOR LIGHTS: AS REQUIRED): basis, the capture's words: 'other exterior lights' read as the wing and nav/logo lights.
- `A330_STROBE`, `A330_BEACON`, `A330_WING_LT`, `A330_NAV_LOGO`, `A330_RWY_TURNOFF`, `A330_LANDING_LT`, `A330_NOSE_LT` at 36.4 (EXTERIOR LIGHTS: AS REQUIRED): basis, the capture's words: 'exterior lights: as required' read as all of them.

Questions: the item acts on something BA offers, but which control rests on recall alone or is not said, so nothing is placed and the candidates keep their tier 2 or 3 places (not in `procedure_order.json`):

- 2.20 (ALL WHITE LIGHTS: OFF), candidates `A330_PACK1`, `A330_PACK2`, `A330_HOT_AIR1`, `A330_HOT_AIR2`, `A330_ENG1_BLEED`, `A330_ENG2_BLEED`: which of the air conditioning panel's push-buttons show a white light is in neither the capture nor the aircraft's strings (their only lamps are the packs' FAULT lights); the reading 'the white OFF lights of the packs, hot air and engine bleeds' was recalled, not seen in the sim, so nothing is placed.
- 2.34 (DOOR SD PAGE: CHECK), candidates `A330_ECAM_DOOR`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 2.35 (HYD SD PAGE: CHECK), candidates `A330_ECAM_HYD`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 2.36 (ENG SD PAGE: CHECK), candidates `A330_ECAM_ENG`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 3.30 (COM 3: RECEPT), candidates `A330_COM3_RX_*`, `A330_COM3_VOL_*`: the simulator's own item key, THIRDOCCPTACP_RECEPT (the third occupant's audio control panel), and the aircraft's strings for that panel (RADIO 3 ... RECEPTION KNOB) place it on the Third Audio panel; nothing says which of its reception knobs to pull and turn up (PA was a recalled guess), so none is placed; the question is which knob.
- 10.2 (ECAM STATUS: CHECK), candidates `A330_ECAM_STS`: the status page's CHECK, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 21.2 (ENG: REVIEW), candidates `A330_ECAM_ENG`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 21.3 (BLEED: REVIEW), candidates `A330_ECAM_BLEED`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 21.4 (ELEC: REVIEW), candidates `A330_ECAM_ELAC`, `A330_ECAM_ELDC`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed; its ELEC names no single page (the capture's 3.22 calls the EL/DC page ELEC SD PAGE; that GEN loads show on the AC page was recalled).
- 21.5 (HYD: REVIEW), candidates `A330_ECAM_HYD`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 21.6 (COND: REVIEW), candidates `A330_ECAM_COND`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 21.7 (DOOR: REVIEW), candidates `A330_ECAM_DOOR`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 21.8 (FLT CTL: REVIEW), candidates `A330_ECAM_FCTL`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 21.9 (FUEL: REVIEW), candidates `A330_ECAM_FUEL`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 23.7 (ECAM STATUS: CHECK), candidates `A330_ECAM_STS`: the status page's CHECK, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.
- 27.14 (ECAM WHEEL SD PAGE: CHECK), candidates `A330_ECAM_WHEEL`: an SD page CHECK or REVIEW, read as a check: that the page shows only when its key calls it was recalled, not seen in the sim, so its key is not placed.

### Judgment calls the order shows (for the owner)

- The one exception to the tier order, the BlueBird 757's (the ruling of 2026-11-29, the owner's to reverse): its
  docs/b757.md lists its fire handles before its tests "so a key pressed on the panel's first control during a fire is no
  test bell". The A330's Fire panel lists the fire handles (each just after its guard) and the agents first (tier 3),
  then the two tests the procedures press (2.14, 3.27; tier 1); Warnings lists the master warning and master caution keys
  first (tier 3), then tier 2. The generator names it (`TIER_THREE_FIRST`) and a test pins it.
- The flight directors are last of tier 1 on each EFIS panel: every cockpit-preparation and taxi item on them is CHECK ON,
  and the first item that moves them is RNAV APPROACH's FLIGHT DIRECTOR: OFF (29.13). If CHECK ON counted, FD would come first.
- The weather radar's gain and mode come before its system switch (2.5 and 2.6 set them; RADAR (SYS): OFF, 2.3, is a
  check; TAXI OUT's RADAR: ON, 11.20, is the switch's first use).
- External power B comes before A (2.10 and 2.11, in that order).
- The ECAM keys the procedures press come first: ELDC (3.19), Door (3.104), PRESS (3.109), STS (3.110), T.O. CONFIG
  (11.26). The page keys the procedures only check or review (Engine, HYD, Door at 2.34 to 2.36, the cruise review at 21,
  Wheel at 27.14) keep their earlier order in tier 2 (the questions above).
- The Clocks panel opens with the GPS selector (3.37) and the chrono key (15.12, by the aircraft's title CHRONO); the
  glareshield chrono keys (CPT CHRONO, FO CHRONO) stay tier 2 in Warnings.
- The EFB power keys and the radio panels' power switches stay tier 2: PRELIMINARY COCKPIT PREP's EFB: ON and COCKPIT
  PREPARATION's CPT RMP / FO RMP: ON are CHECK items. If they counted, the EFB power keys would lead Display Brightness and
  the panel power switch each radio panel.
- Probe heat (CHECK AUTO), the north reference, the DMC selector, the man valve selector and the wipers are checks in the
  procedures, so they keep tier 2 or 3 by what they are.
- Interior Lights: by 2.25's reading every light is tier 1, in the panel's order; the annunciator light switch (TEST, BRT,
  DIM) moves to the end, tier 2.
- Air Conditioning and Bleed Air: 2.20's ALL WHITE LIGHTS places nothing (a question above), so the packs' first use is
  13.10 (PACK 1 AND PACK 2: AS REQUIRED), after the temperatures and the pack flow. The hot air and engine bleed
  push-buttons, which no other item moves, go to tier 3 with the cargo hot air and the panel's other push-buttons no
  procedure moves (a judgment: tier 2 would put them before the cargo temperature preselect and mode).
- The third audio panel keeps its earlier order: 3.30 (COM 3: RECEPT) is a question, which knob.
- The radio panels have no tier 1 map control: 3.43 and 3.47 tune the COM frequencies, which are the definition's own
  typed rows and already come first. The audio panels open with what 3.48 to 3.51 and 3.95 set (each side's INT and VHF
  reception and volume, the loudspeaker).
- The gravity gear handle and its outer guard are tier 1 (3.38 sets the handle OFF), but Landing Gear is the definition's
  own panel: its order is unchanged.

### Each panel: tier, and the procedure and place that put it there

Each panel's controls in their new order, by tier. Tier 1 names the item that first moves each control (procedure and item number, as above, with its words); tiers 2 and 3 say why, and keep the panel's order before this task. A guard is listed just before its switch, with its switch's tier and reason. The Fire and Warnings panels list tier 3 first (the 757's exception, above). The definition's own panels (FCU, Flight Modes, Landing Gear, Flaps and Speedbrake, Parking Brake) are not ordered here: Landing Gear's map controls keep their order, with their tiers marked. The definition's own rows (the typed COM frequencies and squawk, the autobrake) still come first in their panels.

#### Overhead / Electrical

- Tier 1: `A330_BAT1`, `A330_BAT2`, `A330_APU_BAT` at 2.9 (BATTERY 1, 2 & APU BATTERY PUSH BUTTON SWITCH: CHECK; unsure); `A330_EXT_B` at 2.10 (EXT B: AUTO); `A330_EXT_A` at 2.11 (EXT A: ON).
- Tier 2: `A330_BAT_DISPLAY` (a display option).
- Tier 3: `A330_GEN1`, `A330_GEN2`, `A330_APU_GEN`, `A330_BUS_TIE`, `A330_AC_ESS_COVER`, `A330_AC_ESS`, `A330_GALLEY`, `A330_COMMERCIAL` (non-normal); `A330_IDG1_COVER`, `A330_IDG1`, `A330_IDG2_COVER`, `A330_IDG2` (emergency); `A330_EMER_GEN_TEST_COVER`, `A330_EMER_GEN_TEST` (maintenance); `A330_EMER_MAN_ON_COVER`, `A330_EMER_MAN_ON` (emergency).

#### Overhead / ADIRS

- Tier 1: `A330_IRS1_MODE`, `A330_IRS2_MODE`, `A330_IRS3_MODE` at 3.3 (ADIRS ALL IR MODE: NAV).
- Tier 2: `A330_IRS1_ALIGNED`, `A330_IRS2_ALIGNED`, `A330_IRS3_ALIGNED` (a read-out).
- Tier 3: `A330_IR1`, `A330_IR2`, `A330_IR3`, `A330_ADR1`, `A330_ADR2`, `A330_ADR3` (non-normal).

#### Overhead / APU (order unchanged)

- Tier 1: `A330_APU_MASTER` at 2.15 (APU MASTER SWITCH: ON); `A330_APU_START` at 2.16 (APU START: PRESS).

#### Overhead / Oxygen

- Tier 1: `A330_CREW_OXY` at 37.2 (OXYGEN CREW SUPPLY PUSH BUTTON: OFF).
- Tier 2: `A330_CPT_OXY_TEST`, `A330_FO_OXY_TEST`, `A330_STBY_OXY_TEST`, `A330_CPT_OXY_TEST_BLACK`, `A330_CPT_OXY_TEST_RED`, `A330_FO_OXY_TEST_BLACK`, `A330_FO_OXY_TEST_RED`, `A330_OXY_TEST_BLACK`, `A330_OXY_TEST_RED` (a test no procedure runs).
- Tier 3: `A330_MASK_MAN_COVER`, `A330_MASK_MAN` (emergency); `A330_OXY_TMR_RESET` (maintenance).

#### Overhead / Fire

- Tier 3: `A330_ENG1_FIRE_COVER`, `A330_ENG1_FIRE`, `A330_ENG1_AGENT1`, `A330_ENG1_AGENT2`, `A330_APU_FIRE_COVER`, `A330_APU_FIRE`, `A330_APU_AGENT`, `A330_ENG2_FIRE_COVER`, `A330_ENG2_FIRE`, `A330_ENG2_AGENT1`, `A330_ENG2_AGENT2` (emergency).
- Tier 1: `A330_APU_FIRE_TEST` at 2.14 (APU FIRE TEST: PRESS AND HOLD); `A330_ENG_FIRE_TEST` at 3.27 (ENG TEST: PRESS AND HOLD).

#### Overhead / Hydraulics (order unchanged)

- Tier 3: `A330_HYD_GREEN_COVER`, `A330_HYD_GREEN`, `A330_HYD_GREEN_ENG2_COVER`, `A330_HYD_GREEN_ENG2`, `A330_HYD_BLUE_COVER`, `A330_HYD_BLUE`, `A330_HYD_YELLOW_COVER`, `A330_HYD_YELLOW`, `A330_HYD_GREEN_ELEC_OFF`, `A330_HYD_GREEN_ELEC_COVER`, `A330_HYD_GREEN_ELEC_ON`, `A330_HYD_BLUE_ELEC_OFF`, `A330_HYD_BLUE_ELEC_COVER`, `A330_HYD_BLUE_ELEC_ON`, `A330_HYD_YELLOW_ELEC_OFF`, `A330_HYD_YELLOW_ELEC_COVER`, `A330_HYD_YELLOW_ELEC_ON` (non-normal); `A330_RAT_COVER`, `A330_RAT` (emergency).

#### Overhead / Fuel

- Tier 1: `A330_FUEL1L1`, `A330_FUEL1L2`, `A330_FUEL1LSTBY`, `A330_FUEL2R1`, `A330_FUEL2R2`, `A330_FUEL2RSTBY`, `A330_FUEL_CTR_L`, `A330_FUEL_CTR_R` at 3.4 (FUEL PUMPS: ON); `A330_FUEL_TRIM_MODE` at 3.23 (TRIM TANK MODE: AUTO); `A330_TRIM_TANK_FEED_COVER`, `A330_TRIM_TANK_FEED` at 3.24 (TRIM TANK FEED: AUTO).
- Tier 3: `A330_FUEL_CTR_XFR`, `A330_FUEL_XFEED`, `A330_FUEL_TK_XFR_COVER`, `A330_FUEL_TK_XFR`, `A330_INR_TK_L_COVER`, `A330_INR_TK_L`, `A330_INR_TK_R_COVER`, `A330_INR_TK_R` (non-normal).

#### Overhead / Air Conditioning

- Tier 1: `A330_CKPT_TEMP`, `A330_CABIN_TEMP` at 2.22 (COCKPIT & CABIN TEMP: AS REQUIRED); `A330_FWD_CARGO_TEMP`, `A330_BULK_TEMP` at 2.23 (TEMPERATURE: AS REQUIRED; unsure); `A330_PACK_FLOW` at 3.18 (PACK FLOW: AS REQUIRED); `A330_PACK1`, `A330_PACK2` at 13.10 (PACK 1 AND PACK 2: AS REQUIRED).
- Tier 2: `A330_CARGO_TEMP_PRESEL`, `A330_CARGO_AIR_MODE` (set once or as needed).
- Tier 3: `A330_HOT_AIR1`, `A330_HOT_AIR2`, `A330_CARGO_HOT_AIR` (non-normal); `A330_RAM_AIR_COVER`, `A330_RAM_AIR` (emergency).

#### Overhead / Bleed Air

- Tier 1: `A330_APU_BLEED` at 2.19 (APU BLEED: ON); `A330_XBLEED` at 2.21 (X-BLEED: AUTO).
- Tier 3: `A330_ENG1_BLEED`, `A330_ENG2_BLEED` (non-normal).

#### Overhead / Pressurization

- Tier 1: `A330_LDG_ELEV` at 3.16 (LDG ELEV: AUTO).
- Tier 2: `A330_LDG_ELEV_FT` (a read-out).
- Tier 3: `A330_PRESS_MODE` (non-normal); `A330_DITCHING_COVER`, `A330_DITCHING` (emergency); `A330_PRESS_VALVE_SEL_COVER`, `A330_PRESS_VALVE_SEL`, `A330_PRESS_MAN_VS` (non-normal).

#### Overhead / Ventilation (order unchanged)

- Tier 3: `A330_CAB_FANS`, `A330_EXTRACT` (non-normal); `A330_GND_COOL` (maintenance).

#### Overhead / Anti-Ice

- Tier 1: `A330_ENG1_ANTI_ICE`, `A330_ENG2_ANTI_ICE` at 9.3 (ENG ANTI-ICE: AS REQUIRED); `A330_WING_ANTI_ICE` at 9.4 (WING ANTI-ICE: AS REQUIRED).
- Tier 2: `A330_PROBE_HEAT` (set once or as needed).

#### Overhead / Wipers (order unchanged)

- Tier 2: `A330_CPT_WIPER`, `A330_FO_WIPER`, `A330_CPT_RAIN_RPL`, `A330_FO_RAIN_RPL` (set once or as needed).

#### Overhead / Signs (order unchanged)

- Tier 1: `A330_SEAT_BELTS` at 3.12 (SEAT BELTS: ON); `A330_NO_SMOKING` at 3.13 (NO SMOKING: AUTO); `A330_EMER_EXIT_LT` at 3.14 (EMER EXIT LT: ARM).

#### Overhead / Interior Lights

- Tier 1: `A330_DOME`, `A330_STBY_COMPASS_LT`, `A330_CPT_CONSOLE_LT`, `A330_FO_CONSOLE_LT`, `A330_STORM_LT`, `A330_CPT_OVHD_LT`, `A330_CPT_MAP_LT`, `A330_FO_OVHD_LT`, `A330_FO_MAP_LT`, `A330_CPT_READING_LT`, `A330_FO_READING_LT`, `A330_PED_FLOOD_LT`, `A330_MAIN_PNL_FLOOD_LT`, `A330_INTEG_LT`, `A330_FCU_INTEG_LT` at 2.25 (COCKPIT LIGHTS: AS REQUIRED; unsure).
- Tier 2: `A330_ANN_LT` (set once or as needed).

#### Overhead / Exterior Lights (order unchanged)

- Tier 1: `A330_STROBE` at 3.5 (STROBE: AUTO); `A330_BEACON` at 3.6 (BEACON: OFF); `A330_WING_LT` at 3.7 (WING: OFF); `A330_NAV_LOGO` at 3.8 (NAV & LOGO: LT 1); `A330_RWY_TURNOFF` at 3.9 (RWY TURN OFF: OFF); `A330_LANDING_LT` at 3.10 (LAND: OFF); `A330_NOSE_LT` at 3.11 (NOSE: OFF).

#### Overhead / Calls

- Tier 1: `A330_CALL_FWD` at 11.25 (CALLS FWD: PRESS).
- Tier 2: `A330_CALL_ALL`, `A330_CALL_MID`, `A330_CALL_AFT`, `A330_CALL_PURS`, `A330_CALL_EXIT`, `A330_MECH_CALL` (set once or as needed).
- Tier 3: `A330_EMER_CALL_COVER`, `A330_EMER_CALL` (emergency).

#### Overhead / GPWS (order unchanged)

- Tier 3: `A330_GPWS_SYS`, `A330_GPWS_TERR`, `A330_GPWS_GS`, `A330_GPWS_FLAP`, `A330_LAND_RECOVERY` (non-normal).

#### Overhead / Flight Control Computers (order unchanged)

- Tier 3: `A330_PRIM1`, `A330_PRIM2`, `A330_PRIM3`, `A330_SEC1`, `A330_SEC2` (non-normal).

#### Overhead / Cockpit Door (order unchanged)

- Tier 2: `A330_CKPT_DOOR_LOCK`, `A330_CKPT_DOOR_VIDEO`, `A330_ECAM_VIDEO` (set once or as needed).

#### Overhead / Evacuation (order unchanged)

- Tier 1: `A330_EVAC_CAPT_PURS` at 3.2 (EVAC CAPT & PURS/CAPT SWITCH: AS REQUIRED).
- Tier 3: `A330_EVAC_COMMAND_COVER`, `A330_EVAC_COMMAND`, `A330_EVAC_HORN` (emergency).

#### Overhead / Cargo Smoke (order unchanged)

- Tier 2: `A330_CARGO_SMOKE_TEST` (a test no procedure runs).
- Tier 3: `A330_FWD_CARGO_AGENT_COVER`, `A330_FWD_CARGO_AGENT`, `A330_AFT_CARGO_AGENT_COVER`, `A330_AFT_CARGO_AGENT` (emergency); `A330_FWD_ISO`, `A330_AFT_ISO`, `A330_BULK_ISO` (non-normal).

#### Overhead / Recorders (order unchanged)

- Tier 1: `A330_CVR_GND_CTL` at 3.1 (RCDR GND CTL: ON).
- Tier 2: `A330_DFDR_EVENT` (set once or as needed).

#### Overhead / Engine Start

- Tier 1: `A330_ENG_MODE` at 2.2 (ENGINE START SELECTOR: NORM); `A330_FADEC1_COVER`, `A330_FADEC1`, `A330_FADEC2_COVER`, `A330_FADEC2` at 2.37 (ENGINE 1, 2 FADEC GROUND POWER: OFF).
- Tier 3: `A330_MAN_START1_COVER`, `A330_MAN_START1`, `A330_MAN_START2_COVER`, `A330_MAN_START2`, `A330_N1_MODE1_COVER`, `A330_N1_MODE1`, `A330_N1_MODE2_COVER`, `A330_N1_MODE2` (non-normal).

#### Overhead / Maintenance (order unchanged)

- Tier 3: `A330_GND_HF_DATALINK`, `A330_IFEC`, `A330_PAX_SYS`, `A330_SVCE_INT_OVRD`, `A330_TURB_DAMP`, `A330_WASTE`, `A330_APU_EXTING_RESET`, `A330_CAB_REST`, `A330_FLT_RESET`, `A330_AIRCOND_RESET` (maintenance).

#### Glareshield / Captain EFIS

- Tier 1: `A330_CPT_LS` at 3.98 (LS 1/2: AS REQUIRED); `A330_CPT_ND_MODE`, `A330_CPT_ND_RANGE` at 3.99 (ND MODE/RANGE: AS REQUIRED); `A330_CPT_ND_NAV1`, `A330_CPT_ND_NAV2` at 3.100 (ADF/VOR SELECTOR: AS REQUIRED); `A330_CPT_TERR_ON_ND` at 11.23 (TERR ON ND: AS REQUIRED); `A330_CPT_ND_CSTR`, `A330_CPT_ND_WPT`, `A330_CPT_ND_VOR`, `A330_CPT_ND_NDB`, `A330_CPT_ND_ARPT` at 20.3 (EFIS OPTION: AS REQUIRED); `A330_CPT_FD` at 29.13 (FLIGHT DIRECTOR: OFF).
- Tier 2: `A330_CPT_BARO_UNIT` (a display option).
- Tier 3: `A330_CPT_PFD_ND_XFR` (non-normal).

#### Glareshield / First Officer EFIS

- Tier 1: `A330_FO_LS` at 3.98 (LS 1/2: AS REQUIRED); `A330_FO_ND_MODE`, `A330_FO_ND_RANGE` at 3.99 (ND MODE/RANGE: AS REQUIRED); `A330_FO_ND_NAV1`, `A330_FO_ND_NAV2` at 3.100 (ADF/VOR SELECTOR: AS REQUIRED); `A330_FO_TERR_ON_ND` at 11.23 (TERR ON ND: AS REQUIRED); `A330_FO_ND_CSTR`, `A330_FO_ND_WPT`, `A330_FO_ND_VOR`, `A330_FO_ND_NDB`, `A330_FO_ND_ARPT` at 20.3 (EFIS OPTION: AS REQUIRED); `A330_FO_FD` at 29.13 (FLIGHT DIRECTOR: OFF).
- Tier 2: `A330_FO_BARO_UNIT` (a display option).
- Tier 3: `A330_FO_PFD_ND_XFR` (non-normal).

#### Glareshield / Warnings

- Tier 3: `A330_MASTER_WARN`, `A330_MASTER_CAUT`, `A330_FO_MASTER_WARN`, `A330_FO_MASTER_CAUT` (emergency).
- Tier 2: `A330_MASTER_WARN_LT`, `A330_MASTER_CAUT_LT` (a read-out); `A330_CHRONO`, `A330_FO_CHRONO` (set once or as needed); `A330_CPT_CHRONO_STATE`, `A330_FO_CHRONO_STATE` (a read-out); `A330_ATC_MSG`, `A330_FO_ATC_MSG` (set once or as needed); `A330_AUTOLAND_LT` (a read-out); `A330_CPT_AUTOLAND`, `A330_FO_AUTOLAND` (set once or as needed).

#### Main Instrument Panel / Landing Gear (the definition's own panel: not ordered here)

- Tier 1: `A330_GRAVITY_COVER`, `A330_GRAVITY_GEAR` at 3.38 (LDG GEAR GRVTY EXTN SELECTOR: OFF).
- Tier 3: `A330_NWS_TOWING_COVER`, `A330_NWS_TOWING` (maintenance); `A330_GRAVITY_LEFT_GUARD`, `A330_GRAVITY_RIGHT_GUARD` (emergency); `A330_LDG_SYS_COVER`, `A330_LDG_SYS` (non-normal).

#### Main Instrument Panel / Brakes (order unchanged)

- Tier 1: `A330_ANTISKID` at 3.39 (A/SKID & N/W STEERING SWITCH: ON); `A330_BRAKE_FAN` at 33.16 (BRAKE FANS: AS REQUIRED).
- Tier 2: `A330_BRAKE_SYSTEM` (a read-out).

#### Main Instrument Panel / Standby Instrument

- Tier 1: `A330_ISIS_MINUS`, `A330_ISIS_PLUS` at 3.31 (BRIGHTNESS: ADJUST); `A330_ISIS_RST` at 3.33 (ATTITUDE: RESET); `A330_ISIS_BARO_STD` at 3.96 (BAROMETRIC REFERENCE: SET ALL; unsure).
- Tier 2: `A330_ISIS_LS`, `A330_ISIS_BUGS` (a display option); `A330_ISIS_BRIGHTNESS` (a read-out).

#### Main Instrument Panel / Instrument Switching

- Tier 1: `A330_ATT_HDG`, `A330_AIR_DATA`, `A330_AUDIO_SW`, `A330_FM_SW`, `A330_ECAM_ND_XFR`, `A330_EFIS_DMC`, `A330_FO_EFIS_DMC` at 3.56 (SWITCHING PANEL: NORM; unsure).
- Tier 2: `A330_NORTH_REF`, `A330_DDRMI1`, `A330_DDRMI2` (a display option).
- Tier 3: `A330_ECAM_DMC` (non-normal).

#### Main Instrument Panel / Clocks

- Tier 1: `A330_CLOCK_GPS` at 3.37 (CLOCK: SET; unsure); `A330_CLOCK_CHR` at 15.12 (CHRONO: START; unsure).
- Tier 2: `A330_CLOCK_RST`, `A330_CLOCK_ET`, `A330_CLOCK_DATE` (set once or as needed).

#### Main Instrument Panel / Display Brightness (order unchanged)

- Tier 2: `A330_CPT_PFD_BRT`, `A330_CPT_ND_BRT`, `A330_CPT_TERR_BRT`, `A330_FO_PFD_BRT`, `A330_FO_ND_BRT`, `A330_FO_TERR_BRT`, `A330_ECAM_UPPER_BRT`, `A330_ECAM_LOWER_BRT`, `A330_FCU_BRT`, `A330_CPT_MCDU_BRT`, `A330_FO_MCDU_BRT`, `A330_CPT_DCDU_BRT`, `A330_FO_DCDU_BRT`, `A330_CPT_EFB_BRT`, `A330_FO_EFB_BRT` (a display option); `A330_CPT_EFB_POWER`, `A330_FO_EFB_POWER` (set once or as needed).

#### Pedestal / Flight Controls

- Tier 1: `A330_RUD_TRIM_RESET` at 9.8 (RESET PUSH BUTTON: PRESS); `A330_CPT_AP_DISC`, `A330_FO_AP_DISC` at 28.11 (AUTO PILOT: AS REQUIRED; unsure).
- Tier 2: `A330_ATHR_DISC1`, `A330_ATHR_DISC2` (set once or as needed).
- Tier 3: `A330_CPT_TILLER_DISC`, `A330_FO_TILLER_DISC` (maintenance). The rudder trim knob, `A330_RUD_TRIM`, was tier 3 (non-normal) until it was left out after the whole-plan review ("Flight Controls: the rudder trim", above).

#### Pedestal / Engine Masters (order unchanged)

- Tier 1: `A330_ENG1_MASTER`, `A330_ENG2_MASTER` at 2.1 (ENGINE MASTER 1 & 2: OFF).

#### Pedestal / ECAM

- Tier 1: `A330_ECAM_ELDC` at 3.19 (EL/DC SD PAGE: PRESS); `A330_ECAM_DOOR` at 3.104 (DOOR/OXY SD PAGE: PRESS); `A330_ECAM_PRESS` at 3.109 (PRESS SD PAGE: CHECK; unsure); `A330_ECAM_STS` at 3.110 (INOP SYS DISPLAY: CHECK; unsure); `A330_TO_CONFIG` at 11.26 (T.O CONFIG: TEST).
- Tier 2: `A330_ECAM_ENG`, `A330_ECAM_BLEED`, `A330_ECAM_ELAC`, `A330_ECAM_HYD`, `A330_ECAM_CB`, `A330_ECAM_APU`, `A330_ECAM_COND`, `A330_ECAM_WHEEL`, `A330_ECAM_FCTL`, `A330_ECAM_FUEL`, `A330_ECAM_ALL`, `A330_ECAM_RCL` (a display option); `A330_ECAM_PAGE` (a read-out).
- Tier 3: `A330_ECAM_CLR`, `A330_ECAM_CLR1` (non-normal); `A330_ECAM_EMER_CANC_COVER`, `A330_ECAM_EMER_CANC` (emergency).

#### Pedestal / Weather Radar

- Tier 1: `A330_WX_GAIN` at 2.5 (GAIN KNOB: AS REQUIRED); `A330_WX_MODE` at 2.6 (MODE SELECTOR: AS REQUIRED); `A330_WX_SYS` at 11.20 (RADAR: ON); `A330_WX_PWS` at 11.21 (PREDICTIVE WINDSHEAR SYSTEM: AUTO); `A330_WX_TILT` at 21.13 (RADAR TILT: ADJUST).
- Tier 2: `A330_WX_CTRL` (set once or as needed).

#### Pedestal / Transponder and TCAS

- Tier 1: `A330_XPDR_MODE` at 3.61 (ATC MODE SELECTOR: STBY); `A330_XPDR_ALT_RPTG` at 3.62 (ALT RPTG: ON); `A330_XPDR_SYSTEM` at 3.63 (XPDR SELECTOR: SYS 1); `A330_TCAS_MODE` at 13.4 (TCAS: TA/RA).
- Tier 2: `A330_TCAS_TRAFFIC` (a display option); `A330_XPDR_IDENT` (set once or as needed).

#### Pedestal / Captain Radio Panel (order unchanged)

- Tier 2: `A330_RMP1_POWER`, `A330_CPT_COM_VHF1`, `A330_CPT_COM_VHF2`, `A330_CPT_COM_VHF3`, `A330_CPT_COM_HF1`, `A330_CPT_COM_HF2`, `A330_CPT_COM_AM` (set once or as needed); `A330_CPT_AM_STATE` (a read-out); `A330_CPT_BTN_TRANSFER` (set once or as needed); `A330_RMP1_SELECTED` (a read-out).
- Tier 3: `A330_RMP1_NAV_COVER`, `A330_RMP1_NAV`, `A330_CPT_COM_VOR`, `A330_CPT_COM_LS`, `A330_CPT_COM_ADF`, `A330_CPT_COM_BFO` (non-normal).

#### Pedestal / Captain Audio

- Tier 1: `A330_CPT_RX_INT`, `A330_CPT_VOL_INT` at 3.48 (CPT INT KNOB: CHECK); `A330_CPT_RX_VHF1`, `A330_CPT_VOL_VHF1` at 3.49 (CPT VHF KNOB: CHECK); `A330_CPT_LOUDSPEAKER` at 3.95 (LOUDSPEAKER: SET).
- Tier 2: `A330_CPT_BTN_VHF1`, `A330_CPT_BTN_VHF2`, `A330_CPT_BTN_VHF3`, `A330_CPT_BTN_HF1`, `A330_CPT_BTN_HF2`, `A330_CPT_BTN_INT`, `A330_CPT_BTN_CAB`, `A330_CPT_BTN_SAT1`, `A330_CPT_BTN_SAT2` (set once or as needed); `A330_CPT_TRANSMIT` (a read-out); `A330_CPT_BTN_PA`, `A330_CPT_INT_RAD`, `A330_CPT_RX_VHF2`, `A330_CPT_RX_VHF3`, `A330_CPT_RX_HF1`, `A330_CPT_RX_HF2`, `A330_CPT_RX_CAB`, `A330_CPT_RX_PA`, `A330_CPT_RX_SAT1`, `A330_CPT_RX_SAT2`, `A330_CPT_RX_VOR1`, `A330_CPT_RX_VOR2`, `A330_CPT_RX_ADF1`, `A330_CPT_RX_ADF2`, `A330_CPT_RX_LS`, `A330_CPT_RX_MKR`, `A330_CPT_VOL_VHF2`, `A330_CPT_VOL_VHF3`, `A330_CPT_VOL_HF1`, `A330_CPT_VOL_HF2`, `A330_CPT_VOL_CAB`, `A330_CPT_VOL_PA`, `A330_CPT_VOL_SAT1`, `A330_CPT_VOL_SAT2`, `A330_CPT_VOL_VOR1`, `A330_CPT_VOL_VOR2`, `A330_CPT_VOL_ADF1`, `A330_CPT_VOL_ADF2`, `A330_CPT_VOL_LS`, `A330_CPT_VOL_MKR` (set once or as needed).

#### Pedestal / First Officer Radio Panel (order unchanged)

- Tier 2: `A330_FO_COM_VHF1`, `A330_FO_COM_VHF2`, `A330_FO_COM_VHF3`, `A330_FO_COM_HF1`, `A330_FO_COM_HF2`, `A330_FO_BTN_TRANSFER` (set once or as needed); `A330_RMP2_SELECTED` (a read-out); `A330_FO_COM_AM` (set once or as needed); `A330_FO_AM_STATE` (a read-out); `A330_RMP2_POWER` (set once or as needed).
- Tier 3: `A330_RMP2_NAV_COVER`, `A330_RMP2_NAV`, `A330_FO_COM_VOR`, `A330_FO_COM_LS`, `A330_FO_COM_ADF`, `A330_FO_COM_BFO` (non-normal).

#### Pedestal / First Officer Audio

- Tier 1: `A330_FO_RX_INT`, `A330_FO_VOL_INT` at 3.50 (FO INT KNOB: CHECK); `A330_FO_RX_VHF2`, `A330_FO_VOL_VHF2` at 3.51 (FO VHF KNOB: CHECK); `A330_FO_LOUDSPEAKER` at 3.95 (LOUDSPEAKER: SET).
- Tier 2: `A330_FO_BTN_VHF1`, `A330_FO_BTN_VHF2`, `A330_FO_BTN_VHF3`, `A330_FO_BTN_HF1`, `A330_FO_BTN_HF2`, `A330_FO_BTN_INT`, `A330_FO_BTN_CAB`, `A330_FO_BTN_SAT1`, `A330_FO_BTN_SAT2` (set once or as needed); `A330_FO_TRANSMIT` (a read-out); `A330_FO_BTN_PA`, `A330_FO_INT_RAD`, `A330_FO_RX_VHF1`, `A330_FO_RX_VHF3`, `A330_FO_RX_HF1`, `A330_FO_RX_HF2`, `A330_FO_RX_CAB`, `A330_FO_RX_PA`, `A330_FO_RX_SAT1`, `A330_FO_RX_SAT2`, `A330_FO_RX_VOR1`, `A330_FO_RX_VOR2`, `A330_FO_RX_ADF1`, `A330_FO_RX_ADF2`, `A330_FO_RX_LS`, `A330_FO_RX_MKR`, `A330_FO_VOL_VHF1`, `A330_FO_VOL_VHF3`, `A330_FO_VOL_HF1`, `A330_FO_VOL_HF2`, `A330_FO_VOL_CAB`, `A330_FO_VOL_PA`, `A330_FO_VOL_SAT1`, `A330_FO_VOL_SAT2`, `A330_FO_VOL_VOR1`, `A330_FO_VOL_VOR2`, `A330_FO_VOL_ADF1`, `A330_FO_VOL_ADF2`, `A330_FO_VOL_LS`, `A330_FO_VOL_MKR` (set once or as needed).

#### Pedestal / Third Radio Panel (order unchanged)

- Tier 2: `A330_COM3_COM_VHF1`, `A330_COM3_COM_VHF2`, `A330_COM3_COM_VHF3`, `A330_COM3_COM_HF1`, `A330_COM3_COM_HF2`, `A330_COM3_BTN_TRANSFER` (set once or as needed); `A330_RMP3_SELECTED` (a read-out); `A330_COM3_COM_AM`, `A330_RMP3_POWER` (set once or as needed).
- Tier 3: `A330_RMP3_NAV_COVER`, `A330_RMP3_NAV`, `A330_COM3_COM_VOR`, `A330_COM3_COM_LS`, `A330_COM3_COM_ADF`, `A330_COM3_COM_BFO` (non-normal).

#### Pedestal / Third Audio (order unchanged)

- Tier 2: `A330_COM3_BTN_VHF1`, `A330_COM3_BTN_VHF2`, `A330_COM3_BTN_VHF3`, `A330_COM3_BTN_HF1`, `A330_COM3_BTN_HF2`, `A330_COM3_BTN_INT`, `A330_COM3_BTN_CAB`, `A330_COM3_BTN_SAT1`, `A330_COM3_BTN_SAT2` (set once or as needed); `A330_COM3_TRANSMIT` (a read-out); `A330_COM3_BTN_PA`, `A330_COM3_INT_RAD`, `A330_COM3_RX_VHF1`, `A330_COM3_RX_VHF2`, `A330_COM3_RX_VHF3`, `A330_COM3_RX_HF1`, `A330_COM3_RX_HF2`, `A330_COM3_RX_INT`, `A330_COM3_RX_CAB`, `A330_COM3_RX_PA`, `A330_COM3_RX_SAT1`, `A330_COM3_RX_SAT2`, `A330_COM3_RX_VOR1`, `A330_COM3_RX_VOR2`, `A330_COM3_RX_ADF1`, `A330_COM3_RX_ADF2`, `A330_COM3_RX_LS`, `A330_COM3_RX_MKR`, `A330_COM3_VOL_VHF1`, `A330_COM3_VOL_VHF2`, `A330_COM3_VOL_VHF3`, `A330_COM3_VOL_HF1`, `A330_COM3_VOL_HF2`, `A330_COM3_VOL_INT`, `A330_COM3_VOL_CAB`, `A330_COM3_VOL_PA`, `A330_COM3_VOL_SAT1`, `A330_COM3_VOL_SAT2`, `A330_COM3_VOL_VOR1`, `A330_COM3_VOL_VOR2`, `A330_COM3_VOL_ADF1`, `A330_COM3_VOL_ADF2`, `A330_COM3_VOL_LS`, `A330_COM3_VOL_MKR` (set once or as needed).

#### Pedestal / Printer (order unchanged)

- Tier 2: `A330_PRINTER_OFF`, `A330_PRINTER_SLEW` (set once or as needed); `A330_PRINTER_TEST` (a test no procedure runs); `A330_PAPER_ALARM`, `A330_ACMS_PRINT` (set once or as needed).

### Panels inside a section by the procedures' first use (recorded, not applied)

Task 6 Step 2's rule for panels, recorded as the order it would give; `panel_order` keeps the A32NX/Fenix order ([INI-2], the owner's Fenix parity; the ruling of 2026-11-29, the owner's to reverse). A panel's place is the first item that acts on one of its map controls (the definition's own rows, such as the FCU, the flap lever, the parking brake and the typed COM frequencies, are not counted); panels no item reaches that way follow in today's order.

- Overhead: Engine Start, Electrical, Fire, APU, Bleed Air, Air Conditioning, Interior Lights, Recorders, Evacuation, ADIRS, Fuel, Exterior Lights, Signs, Pressurization, Anti-Ice, Calls, Oxygen; then Hydraulics, Ventilation, Wipers, GPWS, Flight Control Computers, Cockpit Door, Cargo Smoke, Maintenance.
  Today: Electrical, ADIRS, APU, Oxygen, Fire, Hydraulics, Fuel, Air Conditioning, Bleed Air, Pressurization, Ventilation, Anti-Ice, Wipers, Signs, Interior Lights, Exterior Lights, Calls, GPWS, Flight Control Computers, Cockpit Door, Evacuation, Cargo Smoke, Recorders, Engine Start, Maintenance.
- Glareshield: Captain EFIS, First Officer EFIS; then FCU, Flight Modes, Warnings.
  Today: FCU, Flight Modes, Captain EFIS, First Officer EFIS, Warnings.
- Main Instrument Panel: Standby Instrument, Clocks, Landing Gear, Brakes, Instrument Switching; then Display Brightness.
  Today: Landing Gear, Brakes, Standby Instrument, Instrument Switching, Clocks, Display Brightness.
- Pedestal: Engine Masters, Weather Radar, ECAM, Captain Audio, First Officer Audio, Transponder and TCAS, Flight Controls; then Flaps and Speedbrake, Parking Brake, Captain Radio Panel, First Officer Radio Panel, Third Radio Panel, Third Audio, Printer.
  Today: Flaps and Speedbrake, Parking Brake, Flight Controls, Engine Masters, ECAM, Weather Radar, Transponder and TCAS, Captain Radio Panel, Captain Audio, First Officer Radio Panel, First Officer Audio, Third Radio Panel, Third Audio, Printer.

## Measured on 2026-11-29, evening (the pairings in doubt, a volume knob, the rudder trim, the cockpit door lock)

MSFS 2024, the A330-300 (GE) at a gate, loaded cold and dark again by the owner; powered by Claude on both batteries and external power A, later the ADIRS in NAV; MSFSBA closed. Writes by calculator code (each a set of the input event by value), read by a diff of every L:var, the simulator's own variables (light circuits, potentiometers, intercom and radio) and the display reader's frames (E/WD, SD, the captain's ND and MCDU). Everything was put back (below).

- The dome light switch (`A330_DOME`, CTL TOGGLE): at 0 the simulator's dome lights (`LIGHT POTENTIOMETER:7` and `:8`) went from 0 to 100; at 1 and at 2 they read 0. So 0 is On and 1 is Off (the aircraft's strings), both proven; 2 leaves them off too and keeps its own label. Of the 120 circuits (switched, on and power setting) and 60 potentiometers read, only those two moved.
- The dome brightness selector (`A330_STORM_LT`, DOME LTS), with the dome light on: 1 (BRT) 100, 2 (DIM) 30 on both dome lights and `INI_POTENTIOMETER_7`; 0 (STORM) 100, as BRT. BRT is now proven beside DIM; STORM is not told apart (it may light more than the dome, which was not read).
- The FM selector (`A330_FM_SW`): the E/WD's memo FM SWTG showed at 0 and at 2 and went at 1, which proves NORM at 1. The captain's MCDU menu read "FM1" at both ends, also after its MENU key, and the ND showed nothing new, so which end is BOTH ON 1 stays open (`pairings.txt`).
- The EFIS DMC selectors (`A330_EFIS_DMC`, `A330_FO_EFIS_DMC`): each value moved only the selector's own variable; the E/WD, the SD, the captain's ND and the captain's MCDU showed nothing new. No proof.
- INT/RAD (`A330_CPT_INT_RAD`): 0, 1 and 2 moved only `INI_CPT_INT_RAD_SWITCH`; the simulator's `INTERCOM SYSTEM ACTIVE`, `INTERCOM MODE`, `PILOT TRANSMITTING`, `PILOT TRANSMITTER TYPE` and `COM TRANSMIT:1` stayed as they were. No proof; the three INT/RAD switches rest at 0 when the aircraft loads.
- A volume knob (`A330_CPT_VOL_VHF1`): sets of 50, 100, 30 and 0 put `XMLVAR_VHF_1_VOLUME_CPT` at exactly that value, so the map's 0 to 100 in steps of 10 is the knob's own scale; the simulator's `COM VOLUME:1` stayed 100 throughout (the knob is the aircraft's own audio, not the simulator's COM volume).
- The rudder trim knob (`AIRLINER_RUDDER_TRIM`, left out): a set of 0 put the aircraft's trim input `HUMAN_RUDDER_TRIM` at -1 and `XMLVAR_RUDDERTRIM_SWITCH_1` at 0, a set of 2 at 1 and 2, a set of 1 back to 0 and 1; the input stayed where it was set until the next set (2 s at Nose Left, 1 s at Nose Right). The trim itself did not run: `RUDDER_TRIM_ACTUAL_ANGLE`, `RUDDER_TRIM_TARGET_ANGLE`, the simulator's `RUDDER TRIM` and `RUDDER TRIM PCT` stayed 0, with external power alone and again with the ADIRS aligned (`INI_RUDDER_TRIM_ACTUATOR1_FAILURE` read 1 throughout, `INI_RUD_TRIM_CONTROLED` 0). The reset key (`_Push`, `_Release`) and the simulator's `RUDDER_TRIM_LEFT` and `RUDDER_TRIM_RESET` moved no trim either (the stock event moved only the knob's `XMLVAR_RudderTrim`). So a momentary press and a read-out were not measured in this session: they need hydraulic pressure (measured in the second session, below). The knob is left at Center, the trim at 0.

Put back: the dome light (1, off) and DOME LTS (1, BRT), the FM selector (1), both EFIS DMC selectors (0 and 2), INT/RAD (0), the volume (0), the rudder trim knob (1); then the ADIRS, external power A and the batteries off, ending cold and dark (the main bus at 0 V, the parking brake set). A dump of every L:var against the start's: no switch differs; what does is what the aircraft set itself while powered (the SD's page, DOOR before and ELEC DC after; an ECAM status flag; the MCDU's last page; both VOR frequencies, which the FMS tuned from 115.15 to 116.90) and continuous values (temperatures and the like).

### A second session the same evening: the hydraulics on, the door lock, both sides' displays

At the owner's word to test all that is needed: powered again the same way, the ADIRS in NAV and aligned, then the three electric hydraulic pumps on (one press each of their ON push-buttons: `INI_ELEC_BLUE_PUMP_PRESSURE`, `_GREEN_`, `_YELLOW_` 0 to 3000). Read by the same diffs and the display reader's frames of both MCDUs and both NDs.

- The rudder trim, with the hydraulics on: the knob at Nose Left (a set of 0) ran the trim at about 2 degrees a second (`RUDDER_TRIM_ACTUAL_ANGLE` -0.47, -1.47, -2.48, -3.58, -4.60, -5.57 at half-second reads) until a set of 1 (Center) stopped it at -6.1; Nose Right ran it back the same way. The simulator's `RUDDER TRIM` stayed 0 throughout: the aircraft keeps its own. One `RUDDER_TRIM_LEFT` of the simulator's stepped the trim -0.53, -0.57, -0.64 and -0.63 degrees, one press at a time; one `RUDDER_TRIM_RIGHT` +0.53, +0.47 and +0.61. The reset key's `_Push` and `_Release` left the trim at -5.2; one set of its input event (`AIRLINER_TRIM_RESET`) of 1 put it back to 0 within 3 s, and so did a second set of 1 and a set of 0: any set is a press. The simulator's `RUDDER_TRIM_RESET` reset it too. The event's own `_Dec` and `_Inc` moved nothing. So the trim comes back as the A32NX's and the A380's: the two nudges, the read-out of `RUDDER_TRIM_ACTUAL_ANGLE` and the reset key pressed by one set (the curation's `AIRLINER_RUDDER_TRIM` reason and the README say how).
- The cockpit door lock (`A330_CKPT_DOOR_LOCK`), each position from NORM, reads at 1, 3 and 6 s: a set of 0 opened the door (`INI_COCKPIT_DOOR_OPEN` 0 to 1) at once and nothing more moved; back to NORM left it open; a set of 2 closed it (1 to 0); back to NORM left it closed. The morning's survey wrote 2 and then 0, two seconds apart, and saw the door open after the 0. So 0 is UNLOCK and 2 is LOCK by what they do, the reverse of the aircraft's strings (0 LOCK, 2 UNLOCK), and as [INI-1]'s 3-position 0 = top has it (UNLOCK is the switch's top position): both proven, named by the measurement, and listed in `pairings.txt`. The door is closed again.
- The FM selector with the first officer's MCDU read too: its menu read "FM2" at NORM and still "FM2" at 0 and at 2, and the captain's "FM1" at all three; the E/WD's FM SWTG memo as before. Which end is BOTH ON 1 shows on neither MCDU.
- The EFIS DMC selectors with both NDs read, the ADIRS aligned: each value of either selector moved only its own variable, and both NDs showed the same frame at every value. The PFDs gave no frame in this session, so they were not compared.
- Predictive windshear: with the weather radar's system on (1) and the switch at Off, then Auto, and again with the system off, the E/WD showed no PRED W/S OFF memo, as on 2026-11-28; the ND showed WX with the system on. Its proof stays the in-flight one of 2026-11-22.

Put back: the three pumps off (one press each), the trim at 0 (the reset key), the door closed, the FM selector at 1, the DMC selectors at 0 and 2, the radar's system and windshear switch to their start values (both 1); then the ADIRS, external power A and the batteries off. The dump against the evening's start shows the same as the first session's: no switch differs.
