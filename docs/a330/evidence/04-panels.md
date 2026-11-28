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
