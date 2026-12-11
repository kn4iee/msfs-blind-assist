"""Tests for the A330 control-map generator (run: python -I -m unittest discover -s tools/a330-gen -p "test_*.py")."""
import copy
import importlib.util
import json
import os
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
COMMITTED_MAP = os.path.join(HERE, "..", "..", "MSFSBlindAssist", "Resources", "a330_control_map.json")


def load_generator():
    spec = importlib.util.spec_from_file_location("generate_a330_map", os.path.join(HERE, "generate_a330_map.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


# The reason the in-memory curations' overrides give: the aircraft's strings have no DEMO control.
NO_STRING = "the aircraft has no string for it (a test control)"


def small_curation():
    """An in-memory curation: two controls (one with an event, one read-out), one left-out event."""
    return {
        "version": 1,
        "panel_order": {"Overhead": ["Demo"]},
        "own_panels": [],
        "control_order": {"Overhead": {"Demo": ["A330_DEMO", "A330_DEMO_LT"]}},
        "controls": {
            "AIRLINER_DEMO": {"key": "A330_DEMO", "section": "Overhead", "panel": "Demo", "tier": 1, "kind": "select",
                              "mode": "set", "read": "INI_DEMO",
                              "positions": [{"value": 0, "input": 0, "name": "0", "proven": False},
                                            {"value": 1, "input": 1, "name": "1", "proven": False}]},
            "A330_DEMO_LT": {"key": "A330_DEMO_LT", "section": "Overhead", "panel": "Demo", "tier": 2, "kind": "status",
                             "mode": "set", "read": "INI_DEMO_LT"},
        },
        "name_overrides": {"A330_DEMO": {"label": "Demo", "aircraft_says": None, "why": NO_STRING},
                           "A330_DEMO_LT": {"label": "Demo light", "aircraft_says": None, "why": NO_STRING}},
        "position_overrides": {"A330_DEMO": {"0": {"label": "Off", "aircraft_says": None, "why": NO_STRING},
                                             "1": {"label": "On", "aircraft_says": None, "why": NO_STRING}}},
        "left_out": {"AIRLINER_PRESSED_BY_DEFINITION": "pressed by the definition"},
        "retired_keys": {},
    }


class MapFromCurationTests(unittest.TestCase):
    def test_the_map_regenerates_identically_from_curation(self):
        gen = load_generator()
        doc = gen.build_doc(gen.load_curation())
        text = json.dumps(doc, indent=1, ensure_ascii=False) + "\n"
        with open(COMMITTED_MAP, "rb") as f:
            committed = f.read()
        # the checkout may hold CRLF line endings; the committed text is LF
        self.assertEqual(committed.decode("utf-8").replace("\r\n", "\n"), text)

    def test_the_curation_itself_is_valid(self):
        gen = load_generator()
        curation = gen.load_curation()
        gen.check_curation(curation)
        gen.check_keys(curation, gen.load_keys())

    def test_a_control_without_a_label_is_refused(self):
        gen = load_generator()
        c = small_curation()
        del c["name_overrides"]["A330_DEMO"]
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO"):
            gen.check_curation(c)

    def test_an_empty_panel_is_refused_unless_it_is_the_definitions_own(self):
        gen = load_generator()
        c = small_curation()
        c["panel_order"]["Overhead"].append("Empty")
        with self.assertRaisesRegex(gen.CurationError, "Empty"):
            gen.check_curation(c)
        c["own_panels"].append("Empty")
        gen.check_curation(c)


class CatalogueTests(unittest.TestCase):
    CATALOGUE = os.path.join(HERE, "data", "input_events.tsv")

    def test_every_catalogued_event_is_a_control_or_left_out_with_a_reason(self):
        gen = load_generator()
        _, names = gen.load_catalogue(self.CATALOGUE)
        gen.check_catalogue(gen.load_curation(), names)

    def test_a_missing_catalogue_is_an_error(self):
        import tempfile
        gen = load_generator()
        with tempfile.TemporaryDirectory() as d:
            with self.assertRaisesRegex(gen.CurationError, "input_events.tsv"):
                gen.load_catalogue(os.path.join(d, "input_events.tsv"))

    def test_the_map_is_never_generated_without_the_catalogue_check(self):
        # the catalogue is committed: a missing one stops the generator before it writes anything
        import tempfile
        gen = load_generator()
        with tempfile.TemporaryDirectory() as d:
            gen.CATALOGUE = os.path.join(d, "input_events.tsv")
            gen.OUT = os.path.join(d, "a330_control_map.json")
            gen.UNPROVEN = os.path.join(d, "unproven.txt")
            gen.PAIRINGS = os.path.join(d, "pairings.txt")
            with self.assertRaises(gen.CurationError):
                gen.main()
            self.assertFalse(os.path.exists(gen.OUT))
            self.assertFalse(os.path.exists(gen.UNPROVEN))
            self.assertFalse(os.path.exists(gen.PAIRINGS))

    def test_an_unaccounted_event_is_refused_naming_it(self):
        gen = load_generator()
        names = ["AIRLINER_DEMO", "AIRLINER_PRESSED_BY_DEFINITION", "AIRLINER_FORGOTTEN"]
        with self.assertRaisesRegex(gen.CurationError, "AIRLINER_FORGOTTEN"):
            gen.check_catalogue(small_curation(), names)
        gen.check_catalogue(small_curation(), names[:2])

    def test_a_left_out_event_that_is_also_a_control_is_refused(self):
        gen = load_generator()
        c = small_curation()
        c["left_out"]["AIRLINER_DEMO"] = "also pressed by the definition"
        with self.assertRaisesRegex(gen.CurationError, "AIRLINER_DEMO"):
            gen.check_catalogue(c, ["AIRLINER_DEMO", "AIRLINER_PRESSED_BY_DEFINITION"])

    def test_a_left_out_event_needs_a_reason(self):
        gen = load_generator()
        c = small_curation()
        c["left_out"]["AIRLINER_PRESSED_BY_DEFINITION"] = " "
        with self.assertRaisesRegex(gen.CurationError, "AIRLINER_PRESSED_BY_DEFINITION"):
            gen.check_catalogue(c, ["AIRLINER_DEMO", "AIRLINER_PRESSED_BY_DEFINITION"])

    def test_a_control_naming_an_event_the_catalogue_lacks_is_refused(self):
        gen = load_generator()
        with self.assertRaisesRegex(gen.CurationError, "AIRLINER_DEMO"):
            gen.check_catalogue(small_curation(), ["AIRLINER_PRESSED_BY_DEFINITION"])

    def test_not_yet_offered_is_gone(self):
        # plan 04's Task 5 offered or left out every event the list held, and removed it with its allowance: the list
        # accounts for nothing now, even empty, and the generator keeps no switch for it
        gen = load_generator()
        self.assertFalse(hasattr(gen, "PLAN_04_OPEN"))
        self.assertNotIn("not_yet_offered", gen.load_curation())
        for listed in ([], ["AIRLINER_LATER"]):
            c = small_curation()
            c["not_yet_offered"] = listed
            with self.assertRaisesRegex(gen.CurationError, "not_yet_offered"):
                gen.check_catalogue(c, ["AIRLINER_DEMO", "AIRLINER_PRESSED_BY_DEFINITION", "AIRLINER_LATER"])

    def test_the_last_events_are_left_out_with_their_reasons(self):
        # Task 5 (2026-11-29): each with the reason the measurement gives
        left = load_generator().load_curation()["left_out"]
        for ev, says in (("AIRLINER_HDVS", "pressed by the definition's FCU window"),
                         ("AIRLINER_COM3_COMM_MHZ", "VHF 3 is the data radio"), ("AIRLINER_COM3_COMM_KHZ", "VHF 3 is the data radio"),
                         ("AIRLINER_CPT_BARO_SET", "the altimeter window sets the pressure by value"),
                         ("AIRLINER_FO_BARO_SET", "the altimeter window sets the pressure by value"),
                         ("AIRLINER_COCKPITDOOR", "INI_COCKPITDOOR"), ("AIRLINER_CPT_OXY_COVER", "stowage door"),
                         ("AIRLINER_FO_OXY_COVER", "stowage door"), ("AIRLINER_CMC1", "not written"), ("AIRLINER_CMC1_COVER", "not written"),
                         ("DOOR_LOCK_BACK", "door locks"), ("DOOR_LOCK_BULK", "door locks"), ("DOOR_LOCK_FRONT", "door locks"),
                         ("DOOR_LOCK_LEFT", "door locks"), ("DOOR_LOCK_RIGHT", "door locks")):
            self.assertIn(says, left[ev], ev)

    def test_the_pitch_trim_input_is_set_by_the_definitions_typed_field(self):
        # plan 13 (2026-12-01, both engines running): a set of the input through the calculator moves the stabiliser,
        # so the event is no longer "moved nothing": the definition's typed Pitch Trim field in Flight Controls drives it
        # (IniA330Definition.Panels.cs), and it stays out of the map as the other events the definition drives do
        curation = load_generator().load_curation()
        why = curation["left_out"]["AIRLINER_ELEVATORTRIM"]
        self.assertIn("Pitch Trim field", why)
        self.assertIn("2026-12-01", why)
        self.assertNotIn("moved nothing", why)
        self.assertNotIn("AIRLINER_ELEVATORTRIM", {c.get("event", ev) for ev, c in curation["controls"].items()})

    def test_the_standby_baro_is_stepped_by_the_aircrafts_own_commands(self):
        # plan 13, measured 2026-12-01 in flight: the knob's own _Inc and _Dec BOTH lowered the standby altimeter's
        # setting one step (twice each), while the aircraft's INI_ISIS_BARO_PLUS_COMMAND raised it one step and
        # INI_ISIS_BARO_MINUS_COMMAND lowered it one (0.3125 hPa a step, KOHLSMAN SETTING MB:3; the captain's and the
        # first officer's never moved). So the knob's event stays out of the map, and Standby Instrument offers the
        # Fenix's two steps on the commands, with the setting as a read-out
        gen = load_generator()
        curation = gen.load_curation()
        why = curation["left_out"]["AIRLINER_ISIS_BARO_OUTER"]
        self.assertIn("both lower", why)
        self.assertIn("2026-12-01", why)
        self.assertNotIn("moved nothing", why)
        by = {c["key"]: c for c in gen.build_controls(curation)}
        for key, flag, label in (("A330_ISIS_BARO_INC", "INI_ISIS_BARO_PLUS_COMMAND", "ISIS Baro Inc"),
                                 ("A330_ISIS_BARO_DEC", "INI_ISIS_BARO_MINUS_COMMAND", "ISIS Baro Dec")):
            c = by[key]
            self.assertEqual(("button", "rpn", f"1 (>L:{flag})", label, "Standby Instrument"),
                             (c["kind"], c["mode"], c["rpn"], c["label"], c["panel"]), key)
            self.assertIsNone(c.get("event"), key)   # the aircraft's command flag, never the knob's event
            self.assertNotIn("state", c, key)        # a step says "pressed"; the read-out shows the setting
        ro = by["A330_ISIS_BARO"]
        self.assertEqual(("status", "A:KOHLSMAN SETTING MB:3, millibars", "ISIS Baro"), (ro["kind"], ro["read"], ro["label"]))
        self.assertNotIn("positions", ro)   # a read-out the definition words ("1021 hPa, 30.15 inHg")
        order = curation["control_order"]["Main Instrument Panel"]["Standby Instrument"]
        std = order.index("A330_ISIS_BARO_STD")
        self.assertEqual(["A330_ISIS_BARO_INC", "A330_ISIS_BARO_DEC", "A330_ISIS_BARO"], order[std + 1:std + 4])
        for key in ("A330_ISIS_BARO_INC", "A330_ISIS_BARO_DEC", "A330_ISIS_BARO"):
            self.assertIn(key, gen.load_keys())

    def test_the_clock_run_selector_is_proven_by_the_elapsed_time(self):
        # plan 13, 2026-12-01 in flight: the owner's pick of Run in BA's Clocks panel took INI_CLOCK_RUN_STATE from 1
        # to 0 and the aircraft's own INI_ET_RUNNING from 0 to 1 (it had read 0 at 1, Stop). Reset (2) was not picked.
        gen = load_generator()
        curation = gen.load_curation()
        by = {c["key"]: c for c in gen.build_controls(curation)}
        run = by["A330_CLOCK_ET"]
        self.assertEqual([(0, "Run", True), (1, "Stop", True), (2, "Reset", False)],
                         [(p["value"], p["label"], p["proven"]) for p in run["positions"]])
        self.assertEqual(("measured", "2026-12-01"), (run["proof"]["kind"], run["proof"]["measured"]))
        self.assertIn("INI_ET_RUNNING", run["proof"]["text"])

    def test_the_clocks_chronometer_keys_take_one_set(self):
        # plan 13, measured 2026-12-01 in flight: the clock's Chronometer and Reset keys ignore _Push and _Release (the
        # owner's press from the panel started no chronometer); one set of 1 starts it (INI_CHRONO_RUNNING and
        # INI_CHRONO_STARTED 0 to 1), a second stops it (running 0, started 1), and one set of Reset resets it (started
        # 0). The Chronometer key reads its state back from a read-out of the running flag
        gen = load_generator()
        curation = gen.load_curation()
        by = {c["key"]: c for c in gen.build_controls(curation)}
        chr_key, rst = by["A330_CLOCK_CHR"], by["A330_CLOCK_RST"]
        self.assertEqual(("button", "push", 1, "INI_CHRONO_RUNNING"),
                         (chr_key["kind"], chr_key["mode"], chr_key["press"], chr_key["state"]))
        self.assertEqual(("button", "push", 1), (rst["kind"], rst["mode"], rst["press"]))
        self.assertNotIn("state", rst)   # no variable says "reset" by itself: it says "pressed"
        state = by["A330_CLOCK_CHR_STATE"]
        self.assertEqual(("status", "INI_CHRONO_RUNNING", "Chronometer State", "Clocks"),
                         (state["kind"], state["read"], state["label"], state["panel"]))
        self.assertEqual([(0, "Stopped"), (1, "Running")], [(p["value"], p["label"]) for p in state["positions"]])
        order = curation["control_order"]["Main Instrument Panel"]["Clocks"]
        self.assertEqual(order.index("A330_CLOCK_CHR") + 1, order.index("A330_CLOCK_CHR_STATE"))
        self.assertIn("A330_CLOCK_CHR_STATE", gen.load_keys())

    def test_the_isis_and_transfer_keys_are_toggles_with_their_state(self):
        # plan 13, measured 2026-12-01 in flight: ISIS LS, ISIS Bugs and both PFD/ND transfer keys ignored _Push and
        # _Release (held, and quick); one set of 1 switched each on and a second set off, each with its own variable.
        # So they are toggles with their state, as the radio panels' VOR, LS, ADF and BFO keys are: an Off / On row,
        # pressed by one set only when the read is known and differs
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        for key, read in (("A330_ISIS_LS", "INI_ISIS_LS_ACTIVE"), ("A330_ISIS_BUGS", "INI_ISIS_PAGE"),
                          ("A330_CPT_PFD_ND_XFR", "INI_CPT_PFD_ND_TFR"), ("A330_FO_PFD_ND_XFR", "INI_FO_PFD_ND_TFR")):
            c = by[key]
            self.assertEqual(("select", "toggle", read, 1), (c["kind"], c["mode"], c["read"], c["press"]), key)
            self.assertEqual([(0, "Off"), (1, "On")], [(p["value"], p["label"]) for p in c["positions"]], key)
            self.assertNotIn("rpn", c, key)

    def test_the_cockpit_door_read_out_is_in_the_map(self):
        # plan 13 (2026-12-01): the Fenix's Cockpit Door panel says the door Closed or Open; the A330's lock switch opens
        # and closes it, and INI_COCKPIT_DOOR_OPEN follows the door (plan 04, measured 2026-11-29: 0 to 1 at the lock's
        # Unlock, 1 to 0 at its Lock). A read-out with the Fenix's words, last in the panel, its key added to keys.txt
        gen = load_generator()
        curation = gen.load_curation()
        by = {c["key"]: c for c in gen.build_controls(curation)}
        door = by["A330_CKPT_DOOR_OPEN"]
        self.assertEqual(("status", "Overhead", "Cockpit Door", "INI_COCKPIT_DOOR_OPEN", "Cockpit Door"),
                         (door["kind"], door["section"], door["panel"], door["read"], door["label"]))
        self.assertEqual([(0, "Closed", True), (1, "Open", True)],
                         [(p["value"], p["label"], p["proven"]) for p in door["positions"]])
        self.assertIsNone(door.get("event"))   # a read-out: nothing is written
        self.assertEqual("A330_CKPT_DOOR_OPEN", curation["control_order"]["Overhead"]["Cockpit Door"][-1])
        self.assertIn("A330_CKPT_DOOR_OPEN", gen.load_keys())

    def test_the_rudder_trim_is_nudged_and_read_as_the_a32nx_does(self):
        # the whole-plan review (2026-11-29): the knob is spring-loaded, so a selector that stays where it is put would
        # keep trimming the rudder with nothing to hear; its key is retired with its reason, never silently dropped. That
        # evening, with the hydraulics on: the simulator's RUDDER_TRIM_LEFT and _RIGHT step the aircraft's trim about 0.55
        # degrees a press, and RUDDER_TRIM_ACTUAL_ANGLE reads it, so the trim comes back as the A32NX's and the A380's
        gen = load_generator()
        curation = gen.load_curation()
        self.assertIn("spring-loaded", curation["left_out"]["AIRLINER_RUDDER_TRIM"])
        keys = {e["key"] for e in curation["controls"].values()}
        self.assertNotIn("A330_RUD_TRIM", keys)
        self.assertIn("A330_RUD_TRIM", gen.load_keys())
        self.assertIn("left out until measured", curation["retired_keys"]["A330_RUD_TRIM"])
        by = {c["key"]: c for c in gen.build_controls(curation)}
        self.assertEqual(("button", "push", 1), (by["A330_RUD_TRIM_RESET"]["kind"], by["A330_RUD_TRIM_RESET"]["mode"],
                                                 by["A330_RUD_TRIM_RESET"]["press"]))   # one set: its _Push does nothing
        for key, event, label in (("A330_RUD_TRIM_LEFT", "RUDDER_TRIM_LEFT", "Rudder Trim Left"),
                                  ("A330_RUD_TRIM_RIGHT", "RUDDER_TRIM_RIGHT", "Rudder Trim Right")):
            c = by[key]
            self.assertEqual(("button", "rpn", f"(>K:{event})", label), (c["kind"], c["mode"], c["rpn"], c["label"]), key)
            self.assertIsNone(c.get("event"), key)   # the simulator's own event, no input event of the aircraft's
            self.assertNotIn("state", c, key)        # a nudge says "pressed", as the A32NX's
        pos = by["A330_RUD_TRIM_POS"]
        self.assertEqual(("status", "RUDDER_TRIM_ACTUAL_ANGLE", "Rudder Trim"), (pos["kind"], pos["read"], pos["label"]))
        self.assertNotIn("positions", pos)   # a read-out the definition words ("Left 0.6 degrees")
        order = curation["control_order"]["Pedestal"]["Flight Controls"]
        self.assertLess(order.index("A330_RUD_TRIM_POS"), order.index("A330_RUD_TRIM_LEFT"))
        self.assertEqual(order.index("A330_RUD_TRIM_LEFT") + 1, order.index("A330_RUD_TRIM_RIGHT"))

    def test_the_catalogue_parser_reads_the_header_and_the_names(self):
        import tempfile
        gen = load_generator()
        with tempfile.TemporaryDirectory() as d:
            p = os.path.join(d, "input_events.tsv")
            with open(p, "w", encoding="utf-8") as f:
                f.write("2026-11-27 MSFS 2024 1.0\nAIRLINER_A\t123\nAIRLINER_B\t456\n")
            header, names = gen.load_catalogue(p)
        self.assertIn("2026-11-27", header)
        self.assertEqual(["AIRLINER_A", "AIRLINER_B"], names)


class KeyTests(unittest.TestCase):
    def test_no_key_ever_disappears(self):
        gen = load_generator()
        curation = gen.load_curation()
        now = {e["key"] for e in curation["controls"].values()}
        for k in gen.load_keys():
            self.assertTrue(k in now or k in curation.get("retired_keys", {}), f"key {k} disappeared")

    def test_a_dropped_key_is_refused_naming_it(self):
        gen = load_generator()
        c = small_curation()
        with self.assertRaisesRegex(gen.CurationError, "A330_GONE"):
            gen.check_keys(c, ["A330_DEMO", "A330_DEMO_LT", "A330_GONE"])
        c["retired_keys"]["A330_GONE"] = "abc1234: removed because ..."
        gen.check_keys(c, ["A330_DEMO", "A330_DEMO_LT", "A330_GONE"])

    def test_keys_txt_holds_every_key_of_the_map(self):
        gen = load_generator()
        known = set(gen.load_keys())
        for e in gen.load_curation()["controls"].values():
            self.assertIn(e["key"], known)

    def test_a_duplicate_key_is_refused(self):
        gen = load_generator()
        c = small_curation()
        c["controls"]["AIRLINER_OTHER"] = copy.deepcopy(c["controls"]["AIRLINER_DEMO"])
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO"):
            gen.check_curation(c)


class PredictiveWindshearTests(unittest.TestCase):
    def test_predictive_windshear_reads_0_as_auto(self):
        gen = load_generator()
        control = next(c for c in gen.build_controls(gen.load_curation()) if c["key"] == "A330_WX_PWS")
        by_value = {p["value"]: p for p in control["positions"]}
        self.assertEqual("Auto", by_value[0]["label"])
        self.assertEqual("Off", by_value[1]["label"])
        # this switch reads back what was written (INI_WX_PWS_SWITCH and B:AIRLINER_WX_PWS agree)
        self.assertEqual([(0, 0), (1, 1)], [(p["value"], p["input"]) for p in control["positions"]])

    def test_predictive_windshear_carries_its_proof_and_both_positions_are_proven(self):
        gen = load_generator()
        entry = gen.load_curation()["controls"]["AIRLINER_WX_PWS"]
        # the E/WD memo the aircraft drives, which the control does not write itself (measured 2026-11-22)
        self.assertEqual({"kind": "ewd_memo", "text": "PRED W/S OFF", "when": "1", "measured": "2026-11-22"}, entry["proof"])
        self.assertEqual([True, True], [p["proven"] for p in entry["positions"]])

    def test_the_proof_and_proven_are_in_the_map(self):
        gen = load_generator()
        control = next(c for c in gen.build_controls(gen.load_curation()) if c["key"] == "A330_WX_PWS")
        self.assertEqual("ewd_memo", control["proof"]["kind"])
        self.assertEqual("PRED W/S OFF", control["proof"]["text"])
        self.assertEqual([True, True], [p["proven"] for p in control["positions"]])


class PressurizationModeTests(unittest.TestCase):
    def test_pressurization_mode_reads_the_mode_sel_button_and_toggles(self):
        gen = load_generator()
        control = next(c for c in gen.build_controls(gen.load_curation()) if c["key"] == "A330_PRESS_MODE")
        # measured 2026-11-28 (MSFS 2024, on the ground): one SetInputEvent of AIRLINER_MODE_SEL moved
        # INI_CABIN_MAN_PRESS from 0 to 1 and the next one back to 0, while INI_CABIN_PRESS_MODE stayed 0 throughout
        self.assertEqual("INI_CABIN_MAN_PRESS", control["read"])
        self.assertEqual("toggle", control["mode"])
        self.assertEqual(1, control["press"])
        self.assertEqual({0: "Auto", 1: "Manual"}, {p["value"]: p["label"] for p in control["positions"]})


UNPROVEN = os.path.join(HERE, "unproven.txt")


class MapFieldTests(unittest.TestCase):
    def test_every_offered_position_is_proven_or_listed(self):
        gen = load_generator()
        curation = gen.load_curation()
        with open(UNPROVEN, "rb") as f:
            committed = f.read().decode("utf-8").replace("\r\n", "\n")
        self.assertEqual(gen.build_unproven(curation), committed)
        listed = {tuple(line.split("\t")[:2]) for line in committed.splitlines() if line and not line.startswith("#")}
        expected = set()
        for e in curation["controls"].values():
            for p in e.get("positions", []):
                if not p["proven"]:
                    expected.add((e["key"], gen.invariant_number(p["value"])))
        self.assertEqual(expected, listed)
        self.assertNotIn(("A330_WX_PWS", "0"), listed)
        self.assertNotIn(("A330_STROBE", "0"), listed)   # proven 2026-11-29: LIGHT STROBE reads 1 at On
        self.assertIn(("A330_STROBE", "1"), listed)      # Auto on the ground and Off both read 0: not told apart

    def test_a_guard_names_a_guard_control_of_its_panel(self):
        gen = load_generator()
        curation = gen.load_curation()
        labels = {c["key"]: c["label"] for c in gen.build_controls(curation)}   # in memory, never the map's file
        entries = list(curation["controls"].values())
        guarded = [(i, e) for i, e in enumerate(entries) if "guard" in e]
        # 27, (2026-11-28) the first officer's radio panel NAV key, and (Task 5, 2026-11-29) the third radio panel's NAV key
        self.assertEqual(41, len(guarded))
        for i, e in guarded:
            g = entries[i - 1]
            self.assertEqual(g["key"], e["guard"], e["key"])
            self.assertEqual(g["panel"], e["panel"], e["key"])
            self.assertEqual("select", g["kind"], e["key"])
            # the aircraft's own titles end in GUARD (Title Case by the naming rule, 2026-11-29)
            self.assertTrue(labels[g["key"]].casefold().endswith(" guard"), e["key"])

    def test_state_is_only_on_buttons(self):
        gen = load_generator()
        curation = gen.load_curation()
        withstate = [e for e in curation["controls"].values() if "state" in e]
        # 21, the first officer's five radio selection keys (INI_SELECTED_RADIO_FO), and (2026-11-28) the two chronos, the
        # two AM keys and both sides' seven transmit keys (INI_CPT_ / INI_FO_TRANSMIT_CHANNEL); Task 5 (2026-11-29): the third
        # radio panel's five radio keys (INI_SELECTED_RADIO_COM3), the third audio panel's nine transmit keys
        # (INI_STBY_TRANSMIT_CHANNEL) and both sides' SAT 1 and SAT 2 transmit keys; plan 13 (2026-12-01): the clock's
        # Chronometer key (INI_CHRONO_RUNNING)
        self.assertEqual(63, len(withstate))
        for e in withstate:
            self.assertEqual("button", e["kind"], e["key"])
            self.assertTrue(e["state"].startswith("INI_"), e["key"])

    def test_a_unit_is_only_on_a_continuous_control(self):
        gen = load_generator()
        curation = gen.load_curation()
        withunit = [e for e in curation["controls"].values() if "unit" in e]
        for e in withunit:
            self.assertEqual("continuous", e["kind"], e["key"])
            self.assertLess(e["unit"]["min"], e["unit"]["max"], e["key"])
        # the radar tilt in degrees; every other (Task 5, 2026-11-29: the volumes and the potentiometers, whose set
        # stores 0 to 100) in percent, its input its own percentage
        self.assertEqual({"name": "degrees", "min": -15, "max": 15},
                         next(e["unit"] for e in withunit if e["key"] == "A330_WX_TILT"))
        percent = [e for e in withunit if e["key"] != "A330_WX_TILT"]
        # three audio panels' 16 volumes, two loudspeakers, nine lighting and brightness potentiometers
        self.assertEqual(59, len(percent))
        for e in percent:
            self.assertEqual(({"name": "percent", "min": 0, "max": 100}, 0, 100, 10),
                             (e["unit"], e["min"], e["max"], e["step"]), e["key"])

    def test_a_label_with_a_unit_carries_no_input_numbers(self):
        # the control is offered in its unit, so its hint's own numbers (once "15 = level") would disagree with it; a
        # number that names the control ("VHF 1 Volume") is no input number
        gen = load_generator()
        curation = gen.load_curation()
        labels = {c["key"]: c["label"] for c in gen.build_controls(curation)}   # in memory, never the map's file
        for e in curation["controls"].values():
            if "unit" in e:
                self.assertFalse(any(ch.isdigit() for ch in e.get("hint", "")), e["key"])
                self.assertNotIn("(", labels[e["key"]], e["key"])
        self.assertFalse(any(ch.isdigit() for ch in labels["A330_WX_TILT"]))

    def test_the_map_carries_guard_state_unit_and_proven(self):
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        self.assertEqual("A330_FUEL_TK_XFR_COVER", by["A330_FUEL_TK_XFR"]["guard"])
        self.assertEqual("INI_ECAM_ACTIVE_PAGE", by["A330_ECAM_ENG"]["state"])
        self.assertEqual({"name": "degrees", "min": -15, "max": 15}, by["A330_WX_TILT"]["unit"])
        self.assertFalse(by["A330_STROBE"]["positions"][1]["proven"])
        self.assertNotIn("guard", by["A330_STROBE"])
        self.assertEqual("simvar", by["A330_STROBE"]["proof"]["kind"])
        keys = list(by["A330_FUEL_TK_XFR"])
        self.assertEqual("guard", keys[-1] if "proof" not in by["A330_FUEL_TK_XFR"] else keys[-2])

    def test_every_key_of_a_family_selects_one_of_its_state_rows_values(self):
        # the app knows what a key of a family selects by this field, never by its label's text (2026-11-29)
        gen = load_generator()
        curation = gen.load_curation()
        fams = gen.families(curation)
        self.assertEqual(["INI_CPT_TRANSMIT_CHANNEL", "INI_ECAM_ACTIVE_PAGE", "INI_FO_TRANSMIT_CHANNEL",
                          "INI_SELECTED_RADIO_COM3", "INI_SELECTED_RADIO_CPT", "INI_SELECTED_RADIO_FO",
                          "INI_STBY_TRANSMIT_CHANNEL"], sorted(fams))
        nulls = []
        for state, (keys, row) in fams.items():
            self.assertIsNotNone(row, state)
            values = {p["value"] for p in row["positions"]}
            picked = [e["selects"] for e in keys if e["selects"] is not None]
            self.assertEqual(len(picked), len(set(picked)), state)   # no two keys select one value
            for e in keys:
                self.assertIn("selects", e, e["key"])
                if e["selects"] is None:
                    nulls.append(e["key"])
                else:
                    self.assertIn(e["selects"], values, e["key"])
        self.assertEqual(["A330_ECAM_ALL"], nulls)   # it shows no single page
        built = {c["key"]: c for c in gen.build_controls(curation)}
        self.assertEqual(1, built["A330_ECAM_ENG"]["selects"])
        self.assertIsNone(built["A330_ECAM_ALL"]["selects"])
        # refused: a family key without it, a value the read-out does not name, and the field off a family key
        c = copy.deepcopy(curation)
        del c["controls"]["AIRLINER_ECAM_FUEL"]["selects"]
        with self.assertRaisesRegex(gen.CurationError, "A330_ECAM_FUEL.*selects"):
            gen.check_fields(c)
        c = copy.deepcopy(curation)
        c["controls"]["AIRLINER_ECAM_FUEL"]["selects"] = 99
        with self.assertRaisesRegex(gen.CurationError, "A330_ECAM_FUEL selects 99.*A330_ECAM_PAGE"):
            gen.check_fields(c)
        c = copy.deepcopy(curation)
        c["controls"]["AIRLINER_CPT_CHRONO"]["selects"] = 1
        with self.assertRaisesRegex(gen.CurationError, "A330_CHRONO has `selects`"):
            gen.check_fields(c)

    def test_every_cover_says_which_position_is_open(self):
        # the app finds a cover by the `guard` field and its open position by `open`, never by a label's text
        gen = load_generator()
        curation = gen.load_curation()
        covers = gen.guard_keys(curation)
        self.assertEqual(41, len(covers))
        built = {c["key"]: c for c in gen.build_controls(curation)}
        for k in covers:
            self.assertIn(built[k]["open"], [p["value"] for p in built[k]["positions"]], k)
        self.assertEqual(covers, {k for k, c in built.items() if "open" in c})
        c = copy.deepcopy(curation)
        del c["controls"]["AIRLINER_RAM_AIR_COVER"]["open"]
        with self.assertRaisesRegex(gen.CurationError, "cover A330_RAM_AIR_COVER needs `open`"):
            gen.check_fields(c)
        c = copy.deepcopy(curation)
        c["controls"]["AIRLINER_RAM_AIR"]["open"] = 1
        with self.assertRaisesRegex(gen.CurationError, "A330_RAM_AIR has `open`"):
            gen.check_fields(c)


# The push-buttons the live panel sweep of 2026-11-27 found toggling through the app's own route
# (SetInputEvent by hash): writing the same input value twice flipped the read back. Its 23:05 trial found a
# press of set 1, a hold and set 0 left the read where it was, so a press is ONE set of `press` (README.md).
MEASURED_TOGGLES = [
    "A330_PRIM1", "A330_PRIM2", "A330_PRIM3", "A330_SEC1", "A330_SEC2",
    "A330_FUEL1L1", "A330_FUEL1L2", "A330_FUEL1LSTBY", "A330_FUEL2R1", "A330_FUEL2R2", "A330_FUEL2RSTBY",
    "A330_FUEL_XFEED", "A330_FUEL_TRIM_MODE", "A330_FUEL_TK_XFR", "A330_INR_TK_L", "A330_INR_TK_R",
    "A330_GEN1", "A330_GEN2", "A330_APU_GEN", "A330_BUS_TIE", "A330_AC_ESS", "A330_GALLEY", "A330_COMMERCIAL",
    "A330_HYD_GREEN", "A330_HYD_GREEN_ENG2", "A330_HYD_BLUE", "A330_HYD_YELLOW",
    "A330_HYD_GREEN_ELEC_OFF", "A330_HYD_GREEN_ELEC_ON", "A330_HYD_BLUE_ELEC_OFF", "A330_HYD_BLUE_ELEC_ON",
    "A330_HYD_YELLOW_ELEC_OFF", "A330_HYD_YELLOW_ELEC_ON",
    "A330_BULK_ISO", "A330_ENG1_BLEED", "A330_ENG2_BLEED", "A330_APU_BLEED", "A330_PACK1", "A330_PACK2",
    "A330_HOT_AIR1", "A330_HOT_AIR2", "A330_CARGO_HOT_AIR", "A330_RAM_AIR", "A330_CAB_FANS", "A330_EXTRACT",
    "A330_WING_ANTI_ICE", "A330_ENG1_ANTI_ICE", "A330_ENG2_ANTI_ICE", "A330_FADEC1", "A330_FADEC2", "A330_CREW_OXY",
    "A330_CPT_FD", "A330_CPT_LS", "A330_CPT_ND_CSTR", "A330_CPT_ND_WPT", "A330_CPT_ND_VOR", "A330_CPT_ND_NDB",
    "A330_CPT_ND_ARPT", "A330_CPT_TERR_ON_ND",
    "A330_FO_FD", "A330_FO_LS", "A330_FO_ND_CSTR", "A330_FO_ND_WPT", "A330_FO_ND_VOR", "A330_FO_ND_NDB",
    "A330_FO_ND_ARPT", "A330_FO_TERR_ON_ND",
    "A330_BRAKE_FAN", "A330_GPWS_SYS", "A330_GPWS_TERR", "A330_GPWS_GS", "A330_GPWS_FLAP", "A330_LAND_RECOVERY",
    # measured 2026-11-28: one set of AIRLINER_MODE_SEL flipped INI_CABIN_MAN_PRESS, and the next flipped it back
    "A330_PRESS_MODE",
    # measured 2026-11-28: a set of 1 to AIRLINER_ADIRn flipped INI_ADRn_BUTTON, a second set of 1 flipped it back
    "A330_ADR1", "A330_ADR2", "A330_ADR3",
    # measured 2026-11-28: the radio panels' VOR, LS, ADF, BFO and NAV keys ignored _Push / _Release (so the captain's,
    # offered as push keys, did nothing); a set of 1 flipped INI_COMM_<key>_CPT / _FO (NAV: INI_CPT_ / INI_FO_RADIO_MODE)
    # and the next flipped it back
    "A330_CPT_COM_VOR", "A330_CPT_COM_LS", "A330_CPT_COM_ADF", "A330_CPT_COM_BFO", "A330_RMP1_NAV",
    "A330_FO_COM_VOR", "A330_FO_COM_LS", "A330_FO_COM_ADF", "A330_FO_COM_BFO", "A330_RMP2_NAV",
    # measured 2026-11-29 (A330-300), by hand through the app's own route: one write flipped the read, a second
    # identical write flipped it back (the batteries from cold, the read settled in 2.1 to 2.3 s)
    "A330_BAT1", "A330_BAT2", "A330_APU_BAT", "A330_EXT_A", "A330_EXT_B", "A330_IR1", "A330_IR2", "A330_IR3",
    "A330_APU_MASTER",
    # measured 2026-11-29 (A330-300), the full sweep: one write flipped the read, the same write again flipped it back
    "A330_NORTH_REF", "A330_ISIS_BARO_STD", "A330_NWS_TOWING",
    # measured 2026-11-29 (A330-300), the survey: one set of 1 flipped the read, the same set again flipped it back
    # (the third radio panel's AM, NAV, VOR, LS, ADF and BFO keys: INI_COMM_<key>_COM3, INI_COMM_NAV_COM3_COMMAND)
    "A330_COM3_COM_AM", "A330_RMP3_NAV", "A330_COM3_COM_VOR", "A330_COM3_COM_LS", "A330_COM3_COM_ADF", "A330_COM3_COM_BFO",
    # the same survey: either EFB power key flipped INI_EFB_STATE, and the same set again flipped it back
    "A330_CPT_EFB_POWER", "A330_FO_EFB_POWER",
    # measured 2026-12-01 in flight (plan 13): ISIS LS, ISIS Bugs and both PFD/ND transfer keys ignored _Push / _Release;
    # one set of 1 flipped INI_ISIS_LS_ACTIVE, INI_ISIS_PAGE, INI_CPT_ / INI_FO_PFD_ND_TFR, and the same set again back
    "A330_ISIS_LS", "A330_ISIS_BUGS", "A330_CPT_PFD_ND_XFR", "A330_FO_PFD_ND_XFR",
    # the same survey: the cockpit door video (INI_CKPT_DOOR_VIDEO) and the ECAM video key (INI_ECAM_VIDEO_STATE)
    "A330_CKPT_DOOR_VIDEO", "A330_ECAM_VIDEO",
    # the same survey: the passenger masks' guard (INI_OXYGEN_MASK_MAN_GUARD) and the oxygen timer reset (INI_TMR_RESET_STATE)
    "A330_MASK_MAN_COVER", "A330_OXY_TMR_RESET",
    # the same survey: the emergency generator test's guard (INI_EMER_GEN_TEST_BUTTON_GUARD) and the MAN ON guard (INI_MAN_ON_GUARD)
    "A330_EMER_GEN_TEST_COVER", "A330_EMER_MAN_ON_COVER",
    # the same survey: the maintenance keys with a state (ground HF datalink, IFEC, passenger system, service interphone override, turbulence damper)
    "A330_GND_HF_DATALINK", "A330_IFEC", "A330_PAX_SYS", "A330_SVCE_INT_OVRD", "A330_TURB_DAMP",
    # the same survey: either autoland key flipped INI_AUTOLAND_LIGHT_TEST, the same set flipped it back
    "A330_CPT_AUTOLAND", "A330_FO_AUTOLAND",
]


# The radio and audio panel keys measured 2026-11-28: their _Push / _Release changed nothing, and ONE set of 1 to
# the input event pressed each (INI_SELECTED_RADIO_CPT 1 to 5, INI_CPT_TRANSMIT_CHANNEL 1 to 6).
MEASURED_SET_KEYS = [
    "A330_CPT_COM_VHF1", "A330_CPT_COM_VHF2", "A330_CPT_COM_VHF3", "A330_CPT_COM_HF1", "A330_CPT_COM_HF2",
    "A330_CPT_BTN_VHF1", "A330_CPT_BTN_VHF2", "A330_CPT_BTN_VHF3", "A330_CPT_BTN_HF1", "A330_CPT_BTN_HF2",
    "A330_CPT_BTN_INT",
    # the same day, with the engine fire test holding master warning lit: _Push / _Release left it lit, a set of 1
    # silenced it (INI_MASTER_WARNING_ACTIVE 1 to 0). Master caution is its twin; no caution could be lit on the ground.
    "A330_MASTER_WARN", "A330_MASTER_CAUT",
    # the same day, through the probe: the transfer keys swapped active and standby on a set (their _Push / _Release
    # did nothing), and the first officer's keys moved INI_SELECTED_RADIO_FO and INI_FO_TRANSMIT_CHANNEL
    "A330_CPT_BTN_TRANSFER", "A330_FO_BTN_TRANSFER",
    "A330_FO_COM_VHF1", "A330_FO_COM_VHF2", "A330_FO_COM_VHF3", "A330_FO_COM_HF1", "A330_FO_COM_HF2",
    "A330_FO_BTN_VHF1", "A330_FO_BTN_VHF2", "A330_FO_BTN_VHF3", "A330_FO_BTN_HF1", "A330_FO_BTN_HF2", "A330_FO_BTN_INT",
    # the same day: the chronos (INI_CPT_CHONO_STATE / INI_FO_CHONO_STATE 0, 1, 2, 0 on three sets), AM (INI_COMM_AM_CPT /
    # _FO on, then off) and the cabin transmit keys (channel 7) ignored _Push / _Release and took one set
    "A330_CHRONO", "A330_FO_CHRONO", "A330_CPT_COM_AM", "A330_FO_COM_AM", "A330_CPT_BTN_CAB", "A330_FO_BTN_CAB",
    # the first officer's master warning, measured with the engine fire test the same way; master caution its twin
    "A330_FO_MASTER_WARN", "A330_FO_MASTER_CAUT",
    # measured 2026-11-29 (A330-300), the survey: _Push / _Release moved nothing, a set of 1 moved INI_SELECTED_RADIO_COM3
    # (the third radio panel's radio keys), INI_STBY_TRANSMIT_CHANNEL 1 to 9 (the third audio panel's transmit keys,
    # a second set back to 0) and INI_COM3_VHF_ACTIVE (its transfer key)
    "A330_COM3_COM_VHF1", "A330_COM3_COM_VHF2", "A330_COM3_COM_VHF3", "A330_COM3_COM_HF1", "A330_COM3_COM_HF2",
    "A330_COM3_BTN_TRANSFER",
    "A330_COM3_BTN_VHF1", "A330_COM3_BTN_VHF2", "A330_COM3_BTN_VHF3", "A330_COM3_BTN_HF1", "A330_COM3_BTN_HF2",
    "A330_COM3_BTN_INT", "A330_COM3_BTN_CAB", "A330_COM3_BTN_SAT1", "A330_COM3_BTN_SAT2",
    # the same survey: the captain's and first officer's SAT 1 and SAT 2 transmit keys moved their channel to 8 and 9
    "A330_CPT_BTN_SAT1", "A330_CPT_BTN_SAT2", "A330_FO_BTN_SAT1", "A330_FO_BTN_SAT2",
    # the same survey: the sidesticks' AP disconnects: a set moved INI_SIDESTICK_DISCO_SOUND_LEFT / _RIGHT (a latched sound
    # flag, not a state), their _Push / _Release nothing: the set is the route that reaches the aircraft
    "A330_CPT_AP_DISC", "A330_FO_AP_DISC",
    # measured 2026-12-01 in flight (plan 13): the clock's Chronometer and Reset keys ignored _Push / _Release; one set of 1
    # started the chronometer (INI_CHRONO_RUNNING 0 to 1), a second stopped it, and one set of Reset reset it
    # (INI_CHRONO_STARTED 1 to 0)
    "A330_CLOCK_CHR", "A330_CLOCK_RST",
    # measured 2026-11-29 (evening) with the hydraulics on: the rudder trim reset's _Push / _Release left the trim where it
    # was; one set of 1, again of 1, or of 0 each put RUDDER_TRIM_ACTUAL_ANGLE back to 0 within 3 s
    "A330_RUD_TRIM_RESET",
]


class SurveyControlTests(unittest.TestCase):
    """Task 5's third group, from the 2026-11-28 survey: each control set by value, its read the aircraft's own."""

    def setUp(self):
        gen = load_generator()
        self.by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}

    def test_north_reference_is_proven_by_the_rmi_heading(self):
        c = self.by["A330_NORTH_REF"]
        # measured 2026-11-29: one write flipped the read and the same write again flipped it back, so it toggles
        self.assertEqual(("select", "toggle", "INI_NORTH_REF_STATE"), (c["kind"], c["mode"], c["read"]))
        # INI_RMI_HEADING went from the magnetic heading (201.1) to the true heading (204.6) at 1
        self.assertEqual({0: "Magnetic", 1: "True"}, {p["value"]: p["label"] for p in c["positions"]})
        self.assertEqual([True, True], [p["proven"] for p in c["positions"]])
        self.assertEqual("simvar", c["proof"]["kind"])

    def test_the_standby_baro_is_proven_by_standard_pressure(self):
        c = self.by["A330_ISIS_BARO_STD"]
        # measured 2026-11-29: one write flipped the read and the same write again flipped it back, so it toggles
        self.assertEqual(("select", "toggle", "XMLVAR_Baro3_Mode"), (c["kind"], c["mode"], c["read"]))
        # INI_BARO3_PRESSURE took 16212 at 1: 1013.25 hPa at 16 a hPa
        self.assertEqual({0: "QNH", 1: "STD"}, {p["value"]: p["label"] for p in c["positions"]})
        self.assertEqual([True, True], [p["proven"] for p in c["positions"]])

    def test_the_storm_lights_and_the_towing_switch_are_set_by_value(self):
        # measured 2026-11-29 (A330-300): the switch takes 0, 1 and 2, its read following; at 2 INI_POTENTIOMETER_7 went
        # from 100 to 30 and back at 1, so the aircraft's own DOME LTS (0 STORM, 1 BRT, 2 DIM) names it; that evening,
        # with the dome light on, the simulator's dome lights read 100 at 1 (BRT) and 30 at 2, and 100 at 0 (STORM too)
        gen = load_generator()
        storm = self.by["A330_STORM_LT"]
        self.assertEqual("INI_STORM_LIGHT_SWITCH", storm["read"])
        self.assertEqual([(0, 0, False), (1, 1, True), (2, 2, True)],
                         [(p["value"], p["input"], p["proven"]) for p in storm["positions"]])
        self.assertEqual(("measured", "2", "2026-11-29"), (storm["proof"]["kind"], storm["proof"]["when"], storm["proof"]["measured"]))
        curation, names = gen.load_curation(), gen.load_control_names()
        tables = gen.naming_tables(curation)
        own = names["STORM_TOGGLE"]
        self.assertEqual(gen.apply_naming(tables, own["title"]), storm["label"])   # the title is the aircraft's, by the rule
        self.assertEqual([gen.apply_naming(tables, own["positions"][str(v)]) for v in (0, 1, 2)],
                         [p["label"] for p in storm["positions"]])
        # the towing switch toggles (below): one write flipped its read, the same write again flipped it back
        self.assertEqual(("INI_NWS_TOWING_STATE", "toggle", {0: "Normal", 1: "Towing"}),
                         (self.by["A330_NWS_TOWING"]["read"], self.by["A330_NWS_TOWING"]["mode"],
                          {p["value"]: p["label"] for p in self.by["A330_NWS_TOWING"]["positions"]}))

    def test_the_dome_light_takes_the_aircrafts_strings_and_its_third_value_is_kept(self):
        # measured 2026-11-29: its three values move only INI_DOME_LIGHT_SWITCH among the aircraft's variables; that
        # evening the simulator's dome lights (LIGHT POTENTIOMETER:7 and :8) read 100 at 0 and 0 at 1 and at 2, which
        # proves the aircraft's ON and OFF; value 2 has no aircraft string and keeps a label of its own (never "Off")
        gen = load_generator()
        curation, names = gen.load_curation(), gen.load_control_names()
        tables = gen.naming_tables(curation)
        dome = self.by["A330_DOME"]
        own = names["CTL_TOGGLE"]
        self.assertNotIn("A330_DOME", curation["name_overrides"])
        self.assertEqual(gen.apply_naming(tables, own["title"]), dome["label"])
        self.assertEqual([gen.apply_naming(tables, own["positions"][k]) for k in ("0", "1")], [p["label"] for p in dome["positions"][:2]])
        self.assertEqual([True, True, False], [p["proven"] for p in dome["positions"]])
        self.assertEqual(("simvar", "0", "2026-11-29"), (dome["proof"]["kind"], dome["proof"]["when"], dome["proof"]["measured"]))
        over = curation["position_overrides"]["A330_DOME"]
        self.assertEqual(["2"], list(over))
        self.assertIsNone(over["2"]["aircraft_says"])
        self.assertEqual("the aircraft lists no string for this position; the dome lights read 0 there, as at 1 (Off)", over["2"]["why"])

    def test_the_cockpit_door_lock_takes_its_names_by_what_it_does(self):
        # measured 2026-11-29 (evening), each from NORM: a set of 0 opened the door (INI_COCKPIT_DOOR_OPEN 0 to 1), a set
        # of 2 closed it, NORM left it; the aircraft's strings say LOCK at 0 and UNLOCK at 2, so the two ends are named by
        # the measurement (as [INI-1]'s 3-position 0 = top: UNLOCK is the switch's top position) and listed in pairings.txt
        door = self.by["A330_CKPT_DOOR_LOCK"]
        self.assertEqual([(0, "Unlock", True), (1, "Norm", False), (2, "Lock", True)],
                         [(p["value"], p["label"], p["proven"]) for p in door["positions"]])
        self.assertEqual(("measured", "2026-11-29"), (door["proof"]["kind"], door["proof"]["measured"]))
        over = load_generator().load_curation()["position_overrides"]["A330_CKPT_DOOR_LOCK"]
        self.assertEqual({"0": "LOCK", "2": "UNLOCK"}, {k: v["aircraft_says"] for k, v in over.items()})

    def test_the_fm_selector_is_proven_at_norm_only(self):
        # measured 2026-11-29 (evening): the E/WD's FM SWTG memo shows at 0 and at 2 and goes at 1, and the captain's
        # MCDU menu shows FM1 at both ends, so only NORM is proven and the two ends stay in pairings.txt
        fm = self.by["A330_FM_SW"]
        self.assertEqual([False, True, False], [p["proven"] for p in fm["positions"]])
        self.assertEqual(("measured", "2026-11-29"), (fm["proof"]["kind"], fm["proof"]["measured"]))
        self.assertNotIn("when", fm["proof"])

    def test_cockpit_furniture_and_model_parts_are_left_out_with_reasons(self):
        left = load_generator().load_curation()["left_out"]
        for ev in ["AIRLINER_CPT_LEFT_ARMREST", "AIRLINER_SEAT_ARMREST_HEIGHT_CAPT", "AIRLINER_FO_WINDOW_HANDLE",
                   "AIRLINER_CPT_VISOR_CLICK", "UNKNOWN_CHOCKS", "ENGINE_THROTTLE_1"]:   # the catalogue's own names
            self.assertIn(ev, left)
            self.assertTrue(left[ev].strip(), ev)


TRANSMIT = {"VHF1": 1, "VHF2": 2, "VHF3": 3, "HF1": 4, "HF2": 5, "INT": 6, "CAB": 7}


class TransmitAndChronoTests(unittest.TestCase):
    def test_each_sides_transmit_keys_read_back_its_channel(self):
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        for side, lvar in (("CPT", "INI_CPT_TRANSMIT_CHANNEL"), ("FO", "INI_FO_TRANSMIT_CHANNEL")):
            for key in TRANSMIT:
                self.assertEqual(lvar, by[f"A330_{side}_BTN_{key}"]["state"], key)
            row = next(c for c in by.values() if c["kind"] == "status" and c.get("read") == lvar)
            # measured 2026-11-28: VHF 1 to 3, HF 1 and 2, interphone and cabin select 1 to 7; a second set clears to 0;
            # 2026-11-29: SAT 1 and 2 select 8 and 9
            self.assertEqual({0: "None", 1: "VHF 1", 2: "VHF 2", 3: "VHF 3", 4: "HF 1", 5: "HF 2", 6: "Interphone", 7: "Cabin",
                              8: "SAT 1", 9: "SAT 2"}, {p["value"]: p["label"] for p in row["positions"]})
            self.assertEqual((8, 9), (by[f"A330_{side}_BTN_SAT1"]["selects"], by[f"A330_{side}_BTN_SAT2"]["selects"]))
        # the third audio panel (measured 2026-11-29): the same seven, and SAT 1 and 2 select 8 and 9
        for key, value in list(TRANSMIT.items()) + [("SAT1", 8), ("SAT2", 9)]:
            self.assertEqual(("INI_STBY_TRANSMIT_CHANNEL", value), (by[f"A330_COM3_BTN_{key}"]["state"],
                                                                    by[f"A330_COM3_BTN_{key}"]["selects"]), key)
        self.assertEqual({0: "None", 1: "VHF 1", 2: "VHF 2", 3: "VHF 3", 4: "HF 1", 5: "HF 2", 6: "Interphone", 7: "Cabin",
                          8: "SAT 1", 9: "SAT 2"}, {p["value"]: p["label"] for p in by["A330_COM3_TRANSMIT"]["positions"]})

    def test_the_chronos_and_am_keys_read_back_their_state(self):
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        for key, lvar, words in (("A330_CHRONO", "INI_CPT_CHONO_STATE", {0: "Reset", 1: "Running", 2: "Stopped"}),
                                 ("A330_FO_CHRONO", "INI_FO_CHONO_STATE", {0: "Reset", 1: "Running", 2: "Stopped"}),
                                 ("A330_CPT_COM_AM", "INI_COMM_AM_CPT", {0: "Off", 1: "On"}),
                                 ("A330_FO_COM_AM", "INI_COMM_AM_FO", {0: "Off", 1: "On"})):
            self.assertEqual(lvar, by[key]["state"], key)
            row = next(c for c in by.values() if c["kind"] == "status" and c.get("read") == lvar)
            self.assertEqual(words, {p["value"]: p["label"] for p in row["positions"]}, key)


class FirstOfficerRadioTests(unittest.TestCase):
    def test_the_first_officers_panels_follow_the_captains(self):
        gen = load_generator()
        order = gen.load_curation()["panel_order"]["Pedestal"]
        i = order.index("Captain Audio")
        self.assertEqual(["First Officer Radio Panel", "First Officer Audio"], order[i + 1:i + 3])
        # the third radio and audio panels follow the first officer's (Task 5, 2026-11-29)
        self.assertEqual(["Third Radio Panel", "Third Audio"], order[i + 3:i + 5])

    def test_the_tuning_knobs_and_the_keypad_are_left_out_with_reasons(self):
        # the typed COM fields and the squawk field replace them (stock events, measured 2026-11-28)
        left = load_generator().load_curation()["left_out"]
        for ev in ["AIRLINER_CPT_COMM_MHZ", "AIRLINER_CPT_COMM_KHZ", "AIRLINER_FO_COMM_MHZ", "AIRLINER_FO_COMM_KHZ",
                   "AIRLINER_TCAS_1", "AIRLINER_TCAS_7", "AIRLINER_TCAS_ZERO", "AIRLINER_TCAS_CLR"]:
            self.assertIn(ev, left)
            self.assertTrue(left[ev].strip(), ev)


RECEPTION = {"VHF1": "VHF_1", "VHF2": "VHF_2", "VHF3": "VHF_3", "HF1": "HF_1", "HF2": "HF2_2", "INT": "INT_1",
             "CAB": "CAB_1", "PA": "PA_1", "SAT1": "SAT_1", "SAT2": "SAT_2", "VOR1": "VOR_1", "VOR2": "VOR_2",
             "ADF1": "ADF_1", "ADF2": "ADF_2", "LS": "LS_1", "MKR": "MKR_1"}


class ReceptionAndNavKeyTests(unittest.TestCase):
    """Task 5's fourth group, measured 2026-11-28 with every L:var diffed."""

    def setUp(self):
        gen = load_generator()
        self.by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}

    def test_each_reception_key_is_set_by_value_and_reads_its_own_switch(self):
        # a set of 1, then 0, moved only XMLVAR_<channel>_<side>_SWITCH_DOWN (HF 2's is named HF2_2)
        # the third audio panel's the same (measured 2026-11-29: a set stores the value written)
        for side, panel in (("CPT", "Captain Audio"), ("FO", "First Officer Audio"), ("COM3", "Third Audio")):
            for ev, var in RECEPTION.items():
                c = self.by[f"A330_{side}_RX_{ev}"]
                self.assertEqual(("select", "set", f"XMLVAR_{var}_{side}_SWITCH_DOWN", panel),
                                 (c["kind"], c["mode"], c["read"], c["panel"]), ev)
                self.assertEqual({0: "Off", 1: "On"}, {p["value"]: p["label"] for p in c["positions"]}, ev)

    def test_only_the_receptions_the_simulator_follows_are_proven(self):
        # COM RECEIVE 1 to 3 followed the captain's VHF 1 to 3, MARKER SOUND the marker, COM RECEIVE 2 the first
        # officer's VHF 2; NAV SOUND and ADF SOUND did not follow VOR 1 and ADF 1
        proven = sorted(k for k, c in self.by.items() if "_RX_" in k and all(p["proven"] for p in c["positions"]))
        self.assertEqual(["A330_CPT_RX_MKR", "A330_CPT_RX_VHF1", "A330_CPT_RX_VHF2", "A330_CPT_RX_VHF3", "A330_FO_RX_VHF2"],
                         proven)

    def test_the_radio_panels_nav_keys_read_their_own_state(self):
        for side in ("CPT", "FO", "COM3"):
            for key in ("VOR", "LS", "ADF", "BFO"):
                self.assertEqual(f"INI_COMM_{key}_{side}", self.by[f"A330_{side}_COM_{key}"]["read"], key)
        # the third radio panel's NAV key (measured 2026-11-29) and AM, a toggle there
        self.assertEqual(("INI_COMM_NAV_COM3_COMMAND", "A330_RMP3_NAV_COVER"), (self.by["A330_RMP3_NAV"]["read"], self.by["A330_RMP3_NAV"]["guard"]))
        self.assertEqual(("INI_COMM_AM_COM3", "toggle"), (self.by["A330_COM3_COM_AM"]["read"], self.by["A330_COM3_COM_AM"]["mode"]))
        self.assertEqual(("INI_CPT_RADIO_MODE", "A330_RMP1_NAV_COVER"), (self.by["A330_RMP1_NAV"]["read"], self.by["A330_RMP1_NAV"]["guard"]))
        self.assertEqual(("INI_FO_RADIO_MODE", "A330_RMP2_NAV_COVER"), (self.by["A330_RMP2_NAV"]["read"], self.by["A330_RMP2_NAV"]["guard"]))

    def test_each_volume_knob_is_offered_in_percent(self):
        # a set stores 0 to 100 (-1 read 0, 150 read 100, measured 2026-11-28; the survey of 2026-11-29 on every channel):
        # offered 0 to 100 in steps of 10, said in percent (Claude's ruling, Task 5); what the value does in the
        # simulator's audio is not known (COM VOLUME did not follow)
        for side, panel in (("CPT", "Captain Audio"), ("FO", "First Officer Audio"), ("COM3", "Third Audio")):
            for ev, var in RECEPTION.items():
                c = self.by[f"A330_{side}_VOL_{ev}"]
                self.assertEqual(("continuous", "set", f"XMLVAR_{var}_VOLUME_{side}", panel, "percent"),
                                 (c["kind"], c["mode"], c["read"], c["panel"], c["unit"]["name"]), ev)
        self.assertEqual("INI_LOUDSPEAKER_1", self.by["A330_CPT_LOUDSPEAKER"]["read"])
        self.assertEqual("INI_LOUDSPEAKER_2", self.by["A330_FO_LOUDSPEAKER"]["read"])


class MeasuredSetKeyTests(unittest.TestCase):
    def test_the_measured_radio_and_audio_keys_are_pressed_by_one_set(self):
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        for k in MEASURED_SET_KEYS:
            c = by[k]
            self.assertEqual(("button", "push", 1), (c["kind"], c["mode"], c.get("press")), k)
            self.assertNotIn("release", c, k)
        # no other key carries a press value until it is measured the same way
        keys = sorted(c["key"] for c in by.values() if "press" in c and c["mode"] == "push")
        self.assertEqual(sorted(MEASURED_SET_KEYS), keys)


class ProofKindTests(unittest.TestCase):
    def _with(self, proof):
        c = small_curation()
        c["controls"]["AIRLINER_DEMO"]["proof"] = proof
        return c

    def test_the_measured_kind_is_a_by_hand_result_with_its_text_and_date(self):
        gen = load_generator()
        proof = {"kind": "measured", "text": "the ND shows WX at 0 and 2", "measured": "2026-11-29"}
        gen.check_proofs(self._with(proof))
        built = {c["key"]: c for c in gen.build_controls(self._with(proof))}
        self.assertEqual(proof, built["A330_DEMO"]["proof"])
        self.assertEqual(("measured",), gen.PROOF_KINDS[-1:])

    def test_a_proof_of_another_kind_or_without_its_basis_is_refused(self):
        gen = load_generator()
        for proof, why in (
                ({"kind": "guess", "text": "x", "measured": "2026-11-29"}, "is of kind 'guess'"),
                ({"kind": "measured", "measured": "2026-11-29"}, "gives no text"),
                ({"kind": "measured", "text": "x"}, "gives no date"),
                ({"kind": "lamp", "text": "x", "when": "1", "measured": "2026-11-29"}, "names no variable to read"),
                ({"kind": "ewd_memo", "text": "X", "when": "7", "measured": "2026-11-29"}, "none of its positions")):
            with self.assertRaisesRegex(gen.CurationError, "A330_DEMO.*" + why):
                gen.check_proofs(self._with(proof))

    def test_an_sd_page_proof_names_a_page_an_ecam_page_key_selects(self):
        gen = load_generator()
        curation = gen.load_curation()
        pages = gen.ecam_page_values(curation)
        self.assertEqual({str(n) for n in range(1, 13)}, pages)   # the twelve keys' values: 1 to 12
        c = copy.deepcopy(curation)
        c["controls"]["AIRLINER_WX_PWS"]["proof"] = {"kind": "sd_page", "page": "8", "text": "PUMP", "when": "1",
                                                     "measured": "2026-11-29"}
        gen.check_proofs(c)   # the FUEL page, key A330_ECAM_FUEL
        c["controls"]["AIRLINER_WX_PWS"]["proof"]["page"] = "99"
        with self.assertRaisesRegex(gen.CurationError, "A330_WX_PWS's sd_page proof names the page '99', which no ECAM page key selects"):
            gen.check_proofs(c)

    def test_every_proof_in_the_curation_is_checked_and_its_proven_positions_have_one(self):
        gen = load_generator()
        curation = gen.load_curation()
        gen.check_proofs(curation)
        for e in curation["controls"].values():
            if any(p["proven"] for p in e.get("positions", [])):
                self.assertIn("proof", e, f"{e['key']} has a proven position and no proof")


# The proofs of the 2026-11-29 session (A330-300): control key to (kind, `when` or None, the values proven). A position is
# proven only where the measurement told it apart from the control's other positions.
PROOFS_2026_11_29 = {
    "A330_SEAT_BELTS": ("ewd_memo", "1", {0, 1}),
    "A330_NO_SMOKING": ("ewd_memo", "0", {0}),             # 2 had no memo; 1 (Auto) was not tried
    "A330_LANDING_LT": ("simvar", "1", {0, 1}),
    "A330_STROBE": ("simvar", "0", {0}),                   # Auto on the ground and Off both read 0
    "A330_NOSE_LT": ("measured", None, {2}),               # T.O. and Taxi both read 1
    "A330_XPDR_MODE": ("measured", None, {0, 1, 2}),
    "A330_TCAS_MODE": ("lamp", "2", {0, 1, 2}),
    "A330_WX_SYS": ("measured", None, {1}),                # systems 1 and 2 not told apart
    "A330_CPT_WIPER": ("measured", None, {0}),             # slow and fast not told apart
    "A330_FUEL1L1": ("lamp", "1", {0, 1}),
    "A330_XBLEED": ("measured", None, {0}),                # with the APU bleed alone
    # Task 5: the guards the aircraft interlocks (the switch refuses at 0) and the trim tank feed's valve
    "A330_TRIM_TANK_FEED_COVER": ("measured", None, {0, 1}),
    "A330_LDG_SYS_COVER": ("measured", None, {0, 1}),
    "A330_PRESS_VALVE_SEL_COVER": ("measured", None, {0, 1}),
    "A330_TRIM_TANK_FEED": ("measured", None, {0, 2}),     # INI_TRIM_TANK_ISOL_VALVE 0 at ISOL, 1 at OPEN; Auto not told apart
    "A330_GRAVITY_COVER": ("measured", None, {0, 1}),      # the left and right gear extension guards move only while it reads 1
}


class SessionProofTests(unittest.TestCase):
    def test_each_position_is_proven_only_where_the_measurement_told_it_apart(self):
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        for k, (kind, when, proven) in PROOFS_2026_11_29.items():
            self.assertEqual(kind, by[k]["proof"]["kind"], k)
            self.assertEqual(when, by[k]["proof"].get("when"), k)
            self.assertEqual("2026-11-29", by[k]["proof"]["measured"], k)
            self.assertEqual(proven, {p["value"] for p in by[k]["positions"] if p["proven"]}, k)
        # a lamp names the variable the runner reads; a measured proof names none
        self.assertEqual("INI_TCAS_TARA", by["A330_TCAS_MODE"]["proof"]["read"])
        self.assertEqual("INI_OUTER_TANK_LEFT_PUMP_ON", by["A330_FUEL1L1"]["proof"]["read"])
        self.assertEqual([], [k for k, c in by.items() if c.get("proof", {}).get("kind") == "measured" and "read" in c["proof"]])
        # predictive windshear keeps its own proof
        self.assertEqual(("ewd_memo", "2026-11-22"), (by["A330_WX_PWS"]["proof"]["kind"], by["A330_WX_PWS"]["proof"]["measured"]))
        self.assertTrue(all(p["proven"] for p in by["A330_WX_PWS"]["positions"]))


class GravityGearGuardTests(unittest.TestCase):
    def test_the_left_and_right_guards_read_their_own_variables_behind_the_outer_guard(self):
        # measured 2026-11-29 14:40: with the outer guard's event at 1 (INI_GRAVITY_GEAR_OUTER_GAURD 0 -> 1) the left and
        # right guards' events moved INI_GRAVITY_GEAR_LEFT_GAURD / _RIGHT_GAURD 0 -> 1 -> 0; with it at 0 nothing (the
        # 14:16 sweep found them dead). One guard row covers the one switch after it (the handle), so these two stay
        # plain rows: the map's guard field names no second or third switch
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        self.assertEqual("INI_GRAVITY_GEAR_LEFT_GAURD", by["A330_GRAVITY_LEFT_GUARD"]["read"])
        self.assertEqual("INI_GRAVITY_GEAR_RIGHT_GAURD", by["A330_GRAVITY_RIGHT_GUARD"]["read"])
        self.assertNotIn("guard", by["A330_GRAVITY_LEFT_GUARD"])
        self.assertNotIn("guard", by["A330_GRAVITY_RIGHT_GUARD"])
        self.assertEqual("A330_GRAVITY_COVER", by["A330_GRAVITY_GEAR"]["guard"])
        cover = by["A330_GRAVITY_COVER"]
        self.assertEqual(("measured", "2026-11-29"), (cover["proof"]["kind"], cover["proof"]["measured"]))
        self.assertEqual([True, True], [p["proven"] for p in cover["positions"]])

    def test_the_outer_guard_and_the_handle_come_before_the_guards_behind_them(self):
        # Landing Gear is the definition's own panel, its map controls in the curation's order (the whole-plan review,
        # 2026-11-29): the outer guard just before the handle it covers, then the left and right guards, which a pilot
        # reaches only once it is open
        gen = load_generator()
        built = [c["key"] for c in gen.build_controls(gen.load_curation()) if c["panel"] == "Landing Gear"]
        i = built.index("A330_GRAVITY_COVER")
        self.assertEqual(["A330_GRAVITY_COVER", "A330_GRAVITY_GEAR", "A330_GRAVITY_LEFT_GUARD", "A330_GRAVITY_RIGHT_GUARD"],
                         built[i:i + 4])


class OwnVariableReadTests(unittest.TestCase):
    def test_the_altimeter_units_and_the_wipers_read_the_aircrafts_own_variables(self):
        # measured 2026-11-29 (A330-300): XMLVAR_BARO_SELECTOR_HPA_1 reads 0 at IN/HG and 1 at HPA, CPT_WIPER_SWITCH follows
        # 0, 1 and 2; the first officer's twins exist (not written). The read was the control's own input event until then.
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        self.assertEqual("XMLVAR_BARO_SELECTOR_HPA_1", by["A330_CPT_BARO_UNIT"]["read"])
        self.assertEqual("XMLVAR_BARO_SELECTOR_HPA_2", by["A330_FO_BARO_UNIT"]["read"])
        self.assertEqual("CPT_WIPER_SWITCH", by["A330_CPT_WIPER"]["read"])
        self.assertEqual("FO_WIPER_SWITCH", by["A330_FO_WIPER"]["read"])
        # values, inputs and labels unchanged
        for k, n in (("A330_CPT_BARO_UNIT", 2), ("A330_FO_BARO_UNIT", 2), ("A330_CPT_WIPER", 3), ("A330_FO_WIPER", 3)):
            self.assertEqual([(i, i) for i in range(n)], [(p["value"], p["input"]) for p in by[k]["positions"]], k)
        # no control reads its own input event any more where the aircraft has a variable for it
        self.assertEqual([], [k for k in ("A330_CPT_BARO_UNIT", "A330_FO_BARO_UNIT", "A330_CPT_WIPER", "A330_FO_WIPER")
                              if by[k]["read"].startswith("B:")])


class ChronoCycleTests(unittest.TestCase):
    def test_the_chronos_come_back_in_three_presses(self):
        # measured 2026-11-29 (A330-300): each chrono steps 0 Reset, 1 Running, 2 Stopped, 0 again; the sweep's put-back
        # pressed once and stopped at 2 without the field
        gen = load_generator()
        by = {c["key"]: c for c in gen.build_controls(gen.load_curation())}
        for k in ("A330_CHRONO", "A330_FO_CHRONO"):
            self.assertEqual(3, by[k]["pressesToCycle"], k)
        self.assertEqual(["A330_CHRONO", "A330_FO_CHRONO"], sorted(k for k, c in by.items() if "pressesToCycle" in c))


class MeasuredToggleTests(unittest.TestCase):
    def test_the_measured_toggles_are_pressed(self):
        self.assertEqual(124, len(set(MEASURED_TOGGLES)))
        gen = load_generator()
        curation = gen.load_curation()
        by = {c["key"]: c for c in gen.build_controls(curation)}
        for k in MEASURED_TOGGLES:
            c = by[k]
            self.assertEqual("toggle", c["mode"], k)
            self.assertEqual(1, c.get("press"), k)
            # a press is one set: no release value is sent after it (a second set is a second press)
            self.assertNotIn("release", c, k)
            self.assertNotIn("rpn", c, k)
            # still a two-position selector read by its own variable: the combo and its names are unchanged
            self.assertEqual("select", c["kind"], k)
            self.assertTrue(c["read"].startswith(("INI_", "XMLVAR_")), k)
            self.assertEqual(2, len(c["positions"]), k)
        # no other toggle is pressed by one set: the engine masters stay toggles by their Set's value
        pressed = sorted(c["key"] for c in by.values() if "press" in c and c["mode"] == "toggle")
        self.assertEqual(sorted(MEASURED_TOGGLES), pressed)
        self.assertEqual([], [c["key"] for c in by.values() if "release" in c])

    def test_a_release_value_is_refused(self):
        # set 1, a hold, set 0 was two presses on these buttons (the 23:05 trial): a release in the curation would
        # bring that dead press back
        gen = load_generator()
        c = small_curation()
        c["controls"]["AIRLINER_DEMO"].update({"mode": "toggle", "press": 1, "release": 0})
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO.*release"):
            gen.check_curation(c)
        del c["controls"]["AIRLINER_DEMO"]["release"]
        gen.check_curation(c)


def small_tables():
    """Naming tables for the in-memory tests, in the curation's shape."""
    return {"expand": {"BAT": {"word": "Battery", "fenix": "Battery 1 Switch"},
                       "CPT": {"word": "Captain", "fenix": "ATC Message Captain"},
                       "FO": {"word": "First Officer", "fenix": "ATC Message First Officer"},
                       "F/O": {"word": "First Officer", "fenix": "ATC Message First Officer"}},
            "keep": ["ADIRS", "APU", "IR", "LS", "EFIS"],
            "words": ["DISPLAY", "MODE", "NAV", "OFF", "ON", "ROSE", "SELECT", "SWITCH"]}


def two_side_curation():
    """An in-memory curation of two EFIS panels whose mode switches the aircraft titles alike, and a push-button
    whose two strings are PRESS. Its strings are small_names()'s."""
    c = small_curation()
    c["panel_order"] = {"Glareshield": ["Captain EFIS", "First Officer EFIS"]}
    c["control_order"] = {"Glareshield": {"Captain EFIS": ["A330_CPT_ND_MODE", "A330_CPT_LS"],
                                          "First Officer EFIS": ["A330_FO_ND_MODE"]}}
    c["naming"] = small_tables()
    sel = {"tier": 1, "kind": "select", "mode": "set",
           "positions": [{"value": 0, "input": 0, "name": "0", "proven": False},
                         {"value": 1, "input": 1, "name": "1", "proven": False}]}
    c["controls"] = {
        "AIRLINER_EFIS_CPT_MODE": dict(sel, key="A330_CPT_ND_MODE", section="Glareshield", panel="Captain EFIS", read="INI_A"),
        "AIRLINER_CPT_LS": {"key": "A330_CPT_LS", "section": "Glareshield", "panel": "Captain EFIS", "tier": 1,
                            "kind": "select", "mode": "toggle", "read": "INI_B",
                            "positions": [{"value": 0, "input": 0, "name": "OFF", "proven": False},
                                          {"value": 1, "input": 1, "name": "ON", "proven": False}]},
        "AIRLINER_EFIS_FO_MODE": dict(sel, key="A330_FO_ND_MODE", section="Glareshield", panel="First Officer EFIS", read="INI_C"),
    }
    c["name_overrides"] = {}
    c["position_overrides"] = {"A330_CPT_LS": {
        "OFF": {"label": "Off", "aircraft_says": "PRESS", "why": "the aircraft's string names the action; today's state word kept"},
        "ON": {"label": "On", "aircraft_says": "PRESS", "why": "the aircraft's string names the action; today's state word kept"}}}
    c["left_out"] = {}
    return c


def small_names():
    return {"EFIS_CPT_MODE": {"title": "EFIS MODE SELECT SWITCH", "positions": {"0": "ROSE LS", "1": "ROSE NAV"}},
            "EFIS_FO_MODE": {"title": "EFIS MODE SELECT SWITCH", "positions": {"0": "ROSE LS", "1": "ROSE NAV"}},
            "CPT_LS": {"title": "CPT LS", "positions": {"OFF": "PRESS", "ON": "PRESS"}}}


def side_first(c):
    for key, side in (("A330_CPT_ND_MODE", "Captain"), ("A330_FO_ND_MODE", "First Officer")):
        c["name_overrides"][key] = {"label": f"{side} EFIS Mode Select Switch", "aircraft_says": "EFIS MODE SELECT SWITCH",
                                    "why": "two rows would read alike ([VAR-1])"}
    return c


FENIX_SOURCES = os.path.join(HERE, "..", "..", "MSFSBlindAssist", "Aircraft")


def fenix_row_names():
    """Every DisplayName the Fenix A320's definition writes (FenixA320Definition*.cs)."""
    return fenix_strings(r'DisplayName = "([^"]*)"')


def fenix_position_words():
    """Every position name the Fenix A320's definition writes (its ValueDescriptions: `[n] = "..."`)."""
    return fenix_strings(r'\[-?[0-9.]+\] = "([^"]*)"')


def fenix_strings(pattern):
    import glob
    import re
    found = set()
    for path in glob.glob(os.path.join(FENIX_SOURCES, "FenixA320Definition*.cs")):
        with open(path, encoding="utf-8") as f:
            found.update(re.findall(pattern, f.read()))
    return found


# The words Claude ruled on (2026-11-29) may cite a Fenix position word, not only a row: and only where the Fenix
# writes the word (IN/HG, THRT, ABV, BLW and TURB it does not spell out, so they stay as the aircraft writes them).
POSITION_WORD_EVIDENCE = {"BRT", "STP", "IN", "HG", "HPA", "THRT", "ABV", "BLW", "TURB"}


class NamingRuleTests(unittest.TestCase):
    """Task 3: the owner's naming rule (2026-11-29, "aircraft's words, Fenix style"), one test a clause."""

    def test_naming_rule_numbers_apart(self):
        gen = load_generator()
        self.assertEqual("ADIRS 1 IR MODE", gen.numbers_apart("ADIRS1 IR MODE"))
        self.assertEqual("BAT 1/BAT 2/APU DISPLAY", gen.numbers_apart("BAT1/BAT2/APU DISPLAY"))
        # nothing else is split or joined: "/" keeps no spaces, a number already apart and signs stay as they are
        self.assertEqual("CPT VHF 2 VOL BUTTON", gen.numbers_apart("CPT VHF 2 VOL BUTTON"))
        self.assertEqual("TA/RA", gen.numbers_apart("TA/RA"))
        self.assertEqual("T.O.", gen.numbers_apart("T.O."))
        self.assertEqual("WX+T", gen.numbers_apart("WX+T"))
        self.assertEqual("320", gen.numbers_apart("320"))
        # a digit before a letter stays joined; the aircraft's stray spaces are dropped
        self.assertEqual("ENG 1 FIRE", gen.numbers_apart("ENG1 FIRE "))
        self.assertEqual("1A", gen.numbers_apart("1A"))

    def test_naming_rule_expand(self):
        gen = load_generator()
        tables = gen.naming_tables({"naming": small_tables()})
        self.assertEqual("Battery 1/Battery 2/APU Display", gen.apply_naming(tables, "BAT1/BAT2/APU DISPLAY"))
        self.assertEqual("Captain LS", gen.apply_naming(tables, "CPT LS"))
        self.assertEqual("First Officer LS", gen.apply_naming(tables, "fo LS"))   # looked up whatever the case
        # each spelled-out word carries the Fenix row that writes it, and that row must write it
        bad = small_tables()
        bad["expand"]["BAT"] = {"word": "Battery"}
        with self.assertRaisesRegex(gen.CurationError, "BAT"):
            gen.naming_tables({"naming": bad})
        bad["expand"]["BAT"] = {"word": "Battery", "fenix": "Generator 1"}
        with self.assertRaisesRegex(gen.CurationError, "BAT.*Generator 1"):
            gen.naming_tables({"naming": bad})

    def test_naming_rule_expand_cites_the_fenixs_own_words(self):
        # only an abbreviation the Fenix A320's own row names spell out is spelled out, and the row is named; the
        # Claude's ruling (2026-11-29) lets a few words cite a Fenix position word instead ("Bright", "Stop", "hPa")
        gen = load_generator()
        rows, values = fenix_row_names(), fenix_position_words()
        self.assertGreater(len(rows), 300)
        self.assertGreater(len(values), 200)
        expand = gen.load_curation()["naming"]["expand"]
        self.assertTrue(expand)
        for word, e in expand.items():
            if e["fenix"] not in rows:
                self.assertIn(word, POSITION_WORD_EVIDENCE, word)
                self.assertIn(e["fenix"], values, word)
        for word, spelled in (("BRT", "Bright"), ("STP", "Stop"), ("HPA", "hPa")):
            self.assertEqual(spelled, expand[word]["word"], word)
        keep = gen.load_curation()["naming"]["keep"]
        for word in ("IN", "HG", "THRT", "ABV", "BLW", "TURB"):   # the Fenix writes them as the aircraft does, or not at all
            self.assertIn(word, keep, word)
        for word in ("BAT", "GEN", "EXT", "CPT", "CAPT", "FO", "ELEC", "ENG"):
            self.assertIn(word, expand)
        self.assertEqual(("Battery", "Generator", "External", "Captain", "Captain", "First Officer", "Electrical", "Engine"),
                         tuple(expand[w]["word"] for w in ("BAT", "GEN", "EXT", "CPT", "CAPT", "FO", "ELEC", "ENG")))

    def test_naming_rule_keep(self):
        gen = load_generator()
        tables = gen.naming_tables({"naming": small_tables()})
        # kept exactly as the aircraft writes it
        self.assertEqual("ADIRS 1 IR Mode", gen.apply_naming(tables, "ADIRS1 IR MODE"))
        self.assertEqual("EFIS Mode Select Switch", gen.apply_naming(tables, "EFIS MODE SELECT SWITCH"))
        self.assertEqual("Rose LS", gen.apply_naming(tables, "ROSE LS"))

    def test_naming_rule_words(self):
        gen = load_generator()
        tables = gen.naming_tables({"naming": small_tables()})
        self.assertEqual("Rose Nav", gen.apply_naming(tables, "ROSE NAV"))
        self.assertEqual("Off", gen.apply_naming(tables, "OFF"))
        self.assertEqual("Mode Select", gen.apply_naming(tables, "mode select"))

    def test_naming_rule_every_word_is_classified(self):
        gen = load_generator()
        tables = gen.naming_tables({"naming": small_tables()})
        with self.assertRaisesRegex(gen.CurationError, "GALLEY"):
            gen.apply_naming(tables, "GALLEY ELEC")
        # one table a word: a word in two is refused, naming it and both tables
        two = small_tables()
        two["words"].append("IR")
        with self.assertRaisesRegex(gen.CurationError, "IR.*keep.*words"):
            gen.naming_tables({"naming": two})
        # a word of a string the map uses, in no table, stops the curation check
        c = two_side_curation()
        c["naming"]["words"].remove("ROSE")
        with self.assertRaisesRegex(gen.CurationError, "ROSE"):
            gen.check_curation(side_first(c), small_names())

    def test_naming_rule_writes_the_owners_preview(self):
        # the preview the owner chose from (2026-11-29), through the curation's own tables
        gen = load_generator()
        tables = gen.naming_tables(gen.load_curation())
        preview = [("ADIRS1 IR MODE", "ADIRS 1 IR Mode"), ("OFF", "Off"), ("NAV", "Nav"), ("ATT", "Att"),
                   ("IR1", "IR 1"), ("ON", "On"), ("ADIR1", "ADIR 1"), ("BAT 1", "Battery 1"), ("AUTO", "Auto"),
                   ("BAT1/BAT2/APU DISPLAY", "Battery 1/Battery 2/APU Display"), ("1", "1"), ("2", "2"), ("APU", "APU"),
                   ("GEN 1", "Generator 1"), ("AC ESS FEED", "AC ESS Feed"), ("GALLEY ELEC", "Galley Electrical"),
                   ("CPT FD", "Captain FD"), ("CPT LS", "Captain LS"),
                   ("EFIS MODE SELECT SWITCH", "EFIS Mode Select Switch"), ("ROSE LS", "Rose LS"),
                   ("ROSE VOR", "Rose VOR"), ("ROSE NAV", "Rose Nav"), ("ARC", "Arc"), ("PLAN", "Plan"),
                   ("EFIS RANGE SELECT SWITCH", "EFIS Range Select Switch"), ("10", "10"), ("320", "320")]
        for aircraft, ours in preview:
            self.assertEqual(ours, gen.apply_naming(tables, aircraft), aircraft)
        # the preview's "Normal, Alternate" (AC ESS FEED), "On, Off" (the push-buttons) and "Auto, Off" are today's
        # state words, kept by override: those buttons' strings are both PRESS (clause 4)

    def test_naming_rule_side_first(self):
        gen = load_generator()
        c = two_side_curation()
        # one panel each, but the Ctrl+M list is flat: two rows reading alike are refused, naming both
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_ND_MODE, A330_FO_ND_MODE.*Ctrl\\+M"):
            gen.check_curation(c, small_names())
        gen.check_curation(side_first(two_side_curation()), small_names())
        labels = {k: v[0] for k, v in gen.resolve_labels(side_first(two_side_curation()), small_names()).items()}
        self.assertEqual(("Captain EFIS Mode Select Switch", "First Officer EFIS Mode Select Switch"),
                         (labels["A330_CPT_ND_MODE"], labels["A330_FO_ND_MODE"]))
        # the side put first is the control's own (its event's CPT_ / FO_)
        wrong = side_first(two_side_curation())
        wrong["name_overrides"]["A330_FO_ND_MODE"]["label"] = "Captain EFIS Mode Select Switch"
        wrong["name_overrides"]["A330_CPT_ND_MODE"]["label"] = "Left EFIS Mode Select Switch"
        with self.assertRaisesRegex(gen.CurationError, "A330_FO_ND_MODE puts Captain first"):
            gen.check_curation(wrong, small_names())
        # what follows the side is the aircraft's own title, by the naming rule
        renamed = side_first(two_side_curation())
        renamed["name_overrides"]["A330_FO_ND_MODE"]["label"] = "First Officer ND Mode"
        with self.assertRaisesRegex(gen.CurationError, "A330_FO_ND_MODE.*'EFIS Mode Select Switch'"):
            gen.check_curation(renamed, small_names())
        # two controls of one panel reading alike are refused too
        same = side_first(two_side_curation())
        same["controls"]["AIRLINER_EFIS_FO_MODE"]["panel"] = "Captain EFIS"
        same["controls"]["AIRLINER_EFIS_FO_MODE"]["kind"] = "button"
        del same["name_overrides"]["A330_CPT_ND_MODE"], same["name_overrides"]["A330_FO_ND_MODE"]
        with self.assertRaisesRegex(gen.CurationError, "read alike in Glareshield/Captain EFIS"):
            gen.check_curation(same, small_names())

    def test_naming_rule_action_words_are_refused(self):
        gen = load_generator()
        for s in ("PRESS", "PUSH", "PULL", "TURN", "SET CMC 1 GUARD", "OPEN/CLOSE GUARD"):
            self.assertTrue(gen.names_an_action(s), s)
        for s in ("ON", "OFF", "OPEN", "CLOSED", "ROSE LS", "SETTING"):
            self.assertFalse(gen.names_an_action(s), s)
        c = side_first(two_side_curation())
        del c["position_overrides"]["A330_CPT_LS"]["ON"]
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS position 'ON'.*'PRESS' names an action"):
            gen.check_curation(c, small_names())
        positions = gen.resolve_labels(side_first(two_side_curation()), small_names())["A330_CPT_LS"][1]
        self.assertEqual({"OFF": "Off", "ON": "On"}, positions)


# The doubtful pairings, generated beside unproven.txt (no test reads docs/a330/: the evidence file keeps its list for
# people).
PAIRINGS = os.path.join(HERE, "pairings.txt")
# The reasons an override may give (the plan's global constraint and Claude's fourth, 2026-11-29): the aircraft's
# string is missing, names an action, two rows would read alike (or the titles do not say which compartment or which
# device), the aircraft pairs the position otherwise (listed for the sweep), its title names another control, or (the
# fifth, 2026-12-11) the owner ruled another name.
OVERRIDE_REASONS = ("the aircraft has no string", "the aircraft lists no string", "the aircraft's string names the action",
                    "two rows would read alike ([VAR-1])", "the aircraft's titles do not say which compartment ([VAR-1])",
                    "the aircraft's titles do not say which device ([VAR-1])", "the aircraft's key ",
                    "the aircraft's title names another control or is not a cockpit word", "the owner's ruling of ")
DEVICE = "the aircraft's titles do not say which device ([VAR-1])"


class AircraftNamesTests(unittest.TestCase):
    """Task 2 Step 2: every label is the aircraft's own string (data/control_names.json), by the naming rule."""

    def test_a_label_is_the_aircrafts_title(self):
        gen = load_generator()
        # in memory: a control and the positions with no override take the aircraft's strings by the naming rule
        labels = gen.resolve_labels(side_first(two_side_curation()), small_names())
        self.assertEqual("Captain LS", labels["A330_CPT_LS"][0])
        self.assertEqual({"0": "Rose LS", "1": "Rose Nav"}, labels["A330_CPT_ND_MODE"][1])
        # the curation: a control the aircraft titles takes the title, unless its override gives an allowed reason
        curation, names = gen.load_curation(), gen.load_control_names()
        tables = gen.naming_tables(curation)
        built = {c["key"]: c for c in gen.build_controls(curation, names)}   # in memory, never the map's file
        taken = 0
        for entry_id, e in curation["controls"].items():
            title, _ = gen.aircraft_strings(names, entry_id, e)
            over = curation["name_overrides"].get(e["key"])
            hint = f" ({e['hint']})" if e.get("hint") else ""
            if over is None:
                self.assertIsNotNone(title, e["key"])
                self.assertEqual(gen.apply_naming(tables, title) + hint, built[e["key"]]["label"], e["key"])
                taken += 1
            elif title is not None:
                # the fourth reason (the title names another control or is no cockpit word) carries its measured basis after it
                self.assertTrue(over["why"] in (gen.READ_ALIKE, "the aircraft's string names the action, not the control; "
                                                                "today's label kept",
                                                "the aircraft's titles do not say which compartment ([VAR-1])", DEVICE)
                                or over["why"].startswith((gen.OTHER_CONTROL, gen.OWNER_RULING)), e["key"])
        self.assertGreater(taken, 280)
        # every override gives one of the reasons the plan allows; none waits for control_names.json any more
        self.assertEqual(OVERRIDE_REASONS, gen.OVERRIDE_REASONS)
        for over in list(curation["name_overrides"].values()) + [o for p in curation["position_overrides"].values()
                                                                   for o in p.values()]:
            self.assertTrue(over["why"].startswith(OVERRIDE_REASONS), over)
        # a cover the aircraft writes under another key names it; the map never carries `names`
        self.assertEqual("ELEC_IDG1_GAURD", curation["controls"]["AIRLINER_ELEC_IDG1_COVER"]["names"])
        self.assertTrue(all("names" not in c for c in built.values()))
        c = small_curation()
        c["controls"]["AIRLINER_DEMO"]["names"] = "NOT_THE_AIRCRAFTS"
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO names 'NOT_THE_AIRCRAFTS'"):
            gen.check_curation(c)

    def test_an_override_without_the_aircrafts_string_and_a_reason_is_refused(self):
        gen = load_generator()
        names = small_names()
        gen.check_curation(side_first(two_side_curation()), names)
        # null where the aircraft writes a title
        c = side_first(two_side_curation())
        c["name_overrides"]["A330_CPT_LS"] = {"label": "Captain LS", "aircraft_says": None, "why": "kept"}
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS.*'CPT LS'"):
            gen.check_curation(c, names)
        # another string than the aircraft's
        c["name_overrides"]["A330_CPT_LS"]["aircraft_says"] = "CPT FD"
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS.*'CPT FD'.*'CPT LS'"):
            gen.check_curation(c, names)
        # no reason
        c = side_first(two_side_curation())
        c["name_overrides"]["A330_CPT_ND_MODE"]["why"] = " "
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_ND_MODE.*reason"):
            gen.check_curation(c, names)
        # the same for a position: null where the aircraft writes PRESS, and no reason
        c = side_first(two_side_curation())
        c["position_overrides"]["A330_CPT_LS"]["ON"]["aircraft_says"] = None
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS position 'ON'.*'PRESS'"):
            gen.check_curation(c, names)
        c = side_first(two_side_curation())
        del c["position_overrides"]["A330_CPT_LS"]["OFF"]["why"]
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS position 'OFF'.*reason"):
            gen.check_curation(c, names)
        # null is right where the aircraft has none (small_curation's controls are not the aircraft's)
        gen.check_curation(small_curation())

    def test_an_action_word_is_never_a_position_name(self):
        gen = load_generator()
        # "PRESS", "PUSH", "PULL", "TURN" need an override
        for action in ("PRESS", "PUSH", "PULL", "TURN"):
            names = small_names()
            names["CPT_LS"]["positions"] = {"OFF": action, "ON": action}
            c = side_first(two_side_curation())
            for n in ("OFF", "ON"):
                c["position_overrides"]["A330_CPT_LS"][n]["aircraft_says"] = action
            gen.check_curation(c, names)
            del c["position_overrides"]["A330_CPT_LS"]["ON"]
            with self.assertRaisesRegex(gen.CurationError, f"A330_CPT_LS position 'ON'.*'{action}' names an action"):
                gen.check_curation(c, names)
        # the curation: no position label names an action, and every action string has its override beside it
        curation, names = gen.load_curation(), gen.load_control_names()
        labels = gen.resolve_labels(curation, names)
        overridden = 0
        for entry_id, e in curation["controls"].items():
            _, strings = gen.aircraft_strings(names, entry_id, e)
            for p in e.get("positions", []):
                s = strings.get(p["name"])
                over = curation["position_overrides"].get(e["key"], {}).get(p["name"])
                if over is None:   # the label is the aircraft's string
                    self.assertFalse(gen.names_an_action(s), (e["key"], p["name"]))
                elif s is not None and gen.names_an_action(s):
                    self.assertEqual(s, over["aircraft_says"], (e["key"], p["name"]))
                    self.assertEqual("the aircraft's string names the action; today's state word kept", over["why"])
                    self.assertNotEqual(s, labels[e["key"]][1][p["name"]], (e["key"], p["name"]))
                    overridden += 1
        self.assertGreater(overridden, 200)

    def test_an_unproven_pairing_is_listed(self):
        gen = load_generator()
        # an unproven position named by the aircraft's string is listed with that name, never shipped as fact
        unproven = gen.build_unproven(side_first(two_side_curation()), small_names())
        self.assertIn("A330_CPT_ND_MODE\t0\tRose LS\n", unproven)
        self.assertIn("A330_CPT_LS\t1\tOn\n", unproven)
        # where the aircraft pairs a position otherwise, today's label stays by override and the pairing is listed
        # for the sweep in pairings.txt (generated beside unproven.txt), by key and value, with its label, whether it
        # is proven and the aircraft's own string
        curation = gen.load_curation()
        labels = gen.resolve_labels(curation)
        with open(PAIRINGS, "rb") as f:
            committed = f.read().decode("utf-8").replace("\r\n", "\n")
        self.assertEqual(gen.build_pairings(curation), committed)
        rows = {tuple(line.split("\t")[:2]): line.split("\t")[2:]
                for line in committed.splitlines() if line and not line.startswith("#")}
        listed = 0
        for e in curation["controls"].values():
            for p in e.get("positions", []):
                over = curation["position_overrides"].get(e["key"], {}).get(p["name"])
                if over and over["why"].endswith(gen.LISTED_FOR_THE_SWEEP):
                    row = rows[(e["key"], gen.invariant_number(p["value"]))]
                    self.assertEqual([labels[e["key"]][1][p["name"]], "proven" if p["proven"] else "unproven",
                                      over["aircraft_says"]], row, e["key"])
                    if not p["proven"]:
                        self.assertIn("unproven", over["why"], e["key"])
                    listed += 1
        self.assertGreater(listed, 5)
        self.assertEqual(listed, len(rows))   # nothing else is listed
        # in memory: a pairing the aircraft's string puts in doubt is listed; one whose label is the aircraft's is not
        c = side_first(two_side_curation())
        c["position_overrides"]["A330_CPT_ND_MODE"] = {"1": {"label": "Rose VOR", "aircraft_says": "ROSE NAV",
                                                             "why": "the aircraft's key 1 says ROSE NAV; unproven, "
                                                                    "listed for the sweep"}}
        self.assertTrue(gen.build_pairings(c, small_names()).endswith("A330_CPT_ND_MODE\t1\tRose VOR\tunproven\tROSE NAV\n"))
        self.assertNotIn("A330_CPT_LS", gen.build_pairings(c, small_names()))


class OwnerRulingTests(unittest.TestCase):
    """The owner's rulings on a name, each an override dated in its why."""

    def test_the_engine_masters_say_the_fenixs_name(self):
        # the owner, 2026-12-11 ("engines only"): the Fenix's "Engine 1 Master", never the aircraft's "Master Cutoff",
        # whose "On" can be heard as fuel cut off; the positions stay Off and On
        gen = load_generator()
        built = {c["key"]: c for c in gen.build_controls(gen.load_curation(), gen.load_control_names())}
        for n in (1, 2):
            master = built[f"A330_ENG{n}_MASTER"]
            self.assertEqual(f"Engine {n} Master", master["label"])
            self.assertEqual(["Off", "On"], [p["label"] for p in master["positions"]])

    def test_an_owners_ruling_names_its_date(self):
        gen = load_generator()
        names = small_names()
        c = side_first(two_side_curation())
        c["name_overrides"]["A330_CPT_LS"] = {"label": "Captain Localizer", "aircraft_says": "CPT LS",
                                              "why": gen.OWNER_RULING + "this morning"}
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS.*owner's ruling, but not its date"):
            gen.check_curation(c, names)
        c["name_overrides"]["A330_CPT_LS"]["why"] = gen.OWNER_RULING + "2026-12-11: the Fenix's row name"
        gen.check_curation(c, names)


class ClaudeRulingTests(unittest.TestCase):
    """Claude's rulings of 2026-11-29 on the names (the owner's to reverse)."""

    def test_an_override_gives_a_reason_the_rules_allow(self):
        gen = load_generator()
        names = small_names()
        c = side_first(two_side_curation())
        c["name_overrides"]["A330_CPT_LS"] = {"label": "Captain Localizer", "aircraft_says": "CPT LS", "why": "reads better"}
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS.*reason the rules do not allow"):
            gen.check_curation(c, names)
        # the fourth reason: the aircraft's title names another control, only with its measured basis named
        c["name_overrides"]["A330_CPT_LS"]["why"] = gen.OTHER_CONTROL
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS.*measured basis"):
            gen.check_curation(c, names)
        c["name_overrides"]["A330_CPT_LS"]["why"] = gen.OTHER_CONTROL + "; measured 2026-11-29: its set moves INI_B"
        gen.check_curation(c, names)

    def test_a_hint_is_appended_to_the_label(self):
        gen = load_generator()
        c = side_first(two_side_curation())
        c["controls"]["AIRLINER_CPT_LS"]["hint"] = "the localizer"
        labels = gen.resolve_labels(c, small_names())
        self.assertEqual("Captain LS (the localizer)", labels["A330_CPT_LS"][0])
        self.assertNotIn("hint", next(x for x in gen.build_controls(c, small_names()) if x["key"] == "A330_CPT_LS"))
        c["controls"]["AIRLINER_CPT_LS"]["hint"] = "(nested)"
        with self.assertRaisesRegex(gen.CurationError, "hint"):
            gen.resolve_labels(c, small_names())
        # the hints the aircraft's titles lost, restored (the temperature and elevation scales, the MCDU note, silence)
        curation = gen.load_curation()
        hinted = {e["key"]: e["hint"] for e in curation["controls"].values() if e.get("hint")}
        self.assertEqual({"A330_CKPT_TEMP", "A330_CABIN_TEMP", "A330_BULK_TEMP", "A330_FWD_CARGO_TEMP", "A330_LDG_ELEV",
                          "A330_LDG_ELEV_FT", "A330_CPT_MCDU_BRT", "A330_FO_MCDU_BRT", "A330_MASTER_WARN", "A330_MASTER_CAUT",
                          "A330_FO_MASTER_WARN", "A330_FO_MASTER_CAUT"}, set(hinted))
        built = {x["key"]: x["label"] for x in gen.build_controls(curation)}
        for k, hint in hinted.items():
            self.assertTrue(built[k].endswith(f" ({hint})"), k)

    def test_an_ecam_key_and_the_page_it_selects_read_alike(self):
        gen = load_generator()
        curation = gen.load_curation()
        built = {x["key"]: x for x in gen.build_controls(curation)}
        keys, row = gen.families(curation)["INI_ECAM_ACTIVE_PAGE"]
        pages = {p["value"]: p["label"] for p in built[row["key"]]["positions"]}
        checked = 0
        for e in keys:
            if e["selects"] is None:
                continue
            self.assertEqual(built[e["key"]]["label"], "ECAM " + pages[e["selects"]], e["key"])
            checked += 1
        self.assertEqual(12, checked)

    def test_a_read_outs_labels_are_in_title_case(self):
        gen = load_generator()
        curation, names = gen.load_curation(), gen.load_control_names()
        labels = gen.resolve_labels(curation, names)
        checked = 0
        for entry_id, e in curation["controls"].items():
            if gen.aircraft_strings(names, entry_id, e)[0] is not None:
                continue
            label, plabels = labels[e["key"]]
            base = label[:label.index(" (")] if e.get("hint") else label
            for text in [base] + list(plabels.values()):
                for w in text.replace("-", " ").split():
                    self.assertFalse(w[:1].islower(), (e["key"], text))
            checked += 1
        # 17, and (Task 5) the third radio panel's selected radio and transmit read-outs, the emergency call cover and the
        # ISIS brightness read-out; and (2026-11-29, evening) the rudder trim read-out and its two nudges; and (plan 13)
        # the cockpit door read-out, the standby baro's two steps and its read-out, the clock's chronometer state
        self.assertEqual(29, checked)

    def test_a_label_stays_within_the_apps_width(self):
        gen = load_generator()
        c = side_first(two_side_curation())
        c["controls"]["AIRLINER_CPT_LS"]["hint"] = "a note long enough to push the label past sixty characters"
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS's label is .* over the app's 60"):
            gen.check_curation(c, small_names())
        self.assertTrue(all(len(x["label"]) <= 60 for x in gen.build_controls(gen.load_curation())))

    def test_f_slash_o_is_spelled_out_as_fo_is(self):
        # the whole-plan review (2026-11-29): the aircraft's F/O is the same abbreviation as its FO, so it takes FO's
        # expand entry, citing the same Fenix row, and "F/O ATC Message" no longer sits beside "Captain ..." rows
        gen = load_generator()
        tables = gen.naming_tables({"naming": small_tables()})
        self.assertEqual("First Officer On 3", gen.apply_naming(tables, "F/O ON 3"))
        self.assertEqual("First Officer LS", gen.apply_naming(tables, "f/o LS"))
        self.assertEqual(["F/O", "ON"], gen.words_of("F/O ON 3", tables))
        self.assertEqual(["F", "O", "ON"], gen.words_of("F/O ON 3"))   # without the table, its letters are words
        # a slashed word only in expand, and only letters joined by single slashes
        for table, word in (("keep", "F/O"), ("words", "F/O"), ("expand", "F/"), ("expand", "F//O")):
            bad = small_tables()
            if table == "expand":
                bad["expand"][word] = {"word": "First Officer", "fenix": "ATC Message First Officer"}
            else:
                bad[table].append(word)
            with self.assertRaisesRegex(gen.CurationError, "run of capital letters"):
                gen.naming_tables({"naming": bad})
        curation = gen.load_curation()
        self.assertEqual(curation["naming"]["expand"]["FO"], curation["naming"]["expand"]["F/O"])
        built = {c["key"]: c for c in gen.build_controls(curation)}
        self.assertEqual(("First Officer ATC Message", "First Officer AP Disconnect", "First Officer INTRAD"),
                         tuple(built[k]["label"] for k in ("A330_FO_ATC_MSG", "A330_FO_AP_DISC", "A330_FO_INT_RAD")))
        self.assertEqual(["Captain On 3", "Norm", "First Officer On 3"], [p["label"] for p in built["A330_ATT_HDG"]["positions"]])
        self.assertEqual(["Captain", "Norm", "First Officer"], [p["label"] for p in built["A330_ECAM_ND_XFR"]["positions"]])
        self.assertEqual([], [k for k, c in built.items()
                              if "F/O" in c["label"] or any("F/O" in p["label"] for p in c.get("positions", []))])

    def test_the_efb_power_rows_say_efb(self):
        # the aircraft titles both POWER ON/OFF, which does not say which device, the reason the cargo temperatures'
        # compartment comes first ([VAR-1])
        gen = load_generator()
        curation = gen.load_curation()
        built = {c["key"]: c for c in gen.build_controls(curation)}
        for key, label in (("A330_CPT_EFB_POWER", "Captain EFB Power On/Off"),
                           ("A330_FO_EFB_POWER", "First Officer EFB Power On/Off")):
            self.assertEqual(label, built[key]["label"], key)
            over = curation["name_overrides"][key]
            self.assertEqual(("POWER ON/OFF", DEVICE), (over["aircraft_says"], over["why"]), key)
        self.assertIn(DEVICE, gen.OVERRIDE_REASONS)

    def test_two_positions_of_a_control_never_read_alike(self):
        gen = load_generator()
        c = side_first(two_side_curation())
        c["position_overrides"]["A330_CPT_LS"]["ON"]["label"] = "Off"
        with self.assertRaisesRegex(gen.CurationError, "A330_CPT_LS's positions 'OFF' and 'ON' read alike"):
            gen.check_curation(c, small_names())


PROCEDURE_ORDER = os.path.join(HERE, "data", "procedure_order.json")


def procedure_first_use():
    """Each key's first use in the simulator's own procedures (data/procedure_order.json): (procedure, place in it), in
    the order a flight meets them."""
    with open(PROCEDURE_ORDER, encoding="utf-8") as f:
        procedures = json.load(f)["procedures"]
    first = {}
    for i, procedure in enumerate(procedures):
        for j, key in enumerate(procedure["controls"]):
            first.setdefault(key, (i, j))
    return first


def guarded_curation():
    """small_curation with a cover over its selector: the cover, the selector and the read-out, in that order."""
    c = small_curation()
    cover = {"key": "A330_DEMO_COVER", "section": "Overhead", "panel": "Demo", "tier": 1, "kind": "select", "mode": "set",
             "read": "B:AIRLINER_DEMO_COVER", "open": 1,
             "positions": [{"value": 0, "input": 0, "name": "0", "proven": False},
                           {"value": 1, "input": 1, "name": "1", "proven": False}]}
    c["controls"] = {"AIRLINER_DEMO_COVER": cover, **c["controls"]}
    c["controls"]["AIRLINER_DEMO"]["guard"] = "A330_DEMO_COVER"
    c["name_overrides"]["A330_DEMO_COVER"] = {"label": "Demo guard", "aircraft_says": None, "why": NO_STRING}
    c["position_overrides"]["A330_DEMO_COVER"] = {"0": {"label": "Closed", "aircraft_says": None, "why": NO_STRING},
                                                  "1": {"label": "Open", "aircraft_says": None, "why": NO_STRING}}
    c["control_order"]["Overhead"]["Demo"] = ["A330_DEMO_COVER", "A330_DEMO", "A330_DEMO_LT"]
    return c


class ControlOrderTests(unittest.TestCase):
    """Plan 04 Task 6: inside a panel, what a procedure moves comes first, in the order the simulator's own procedures
    first use it (tier 1); then what is set once or as needed, tests, display options and read-outs (tier 2); then the
    non-normal, emergency and maintenance controls (tier 3). Each panel's order is the curation's `control_order`."""

    def test_every_control_of_a_panel_is_in_its_control_order_once(self):
        gen = load_generator()
        curation = gen.load_curation()
        own = set(curation["own_panels"])
        order = curation["control_order"]
        listed = 0
        for section, panels in curation["panel_order"].items():
            for panel in panels:
                keys = [e["key"] for e in curation["controls"].values() if (e["section"], e["panel"]) == (section, panel)]
                if panel in own:
                    # the definition's own panels are not ordered here (the Landing Gear's map controls keep their order)
                    self.assertNotIn(panel, order.get(section, {}), panel)
                    continue
                got = order[section][panel]
                self.assertEqual(len(got), len(set(got)), panel)
                self.assertEqual(sorted(keys), sorted(got), panel)
                listed += len(got)
        # every control but the Landing Gear's 8, an own panel's; none of a panel panel_order lacks
        self.assertEqual(len(curation["controls"]) - 8, listed)
        self.assertEqual(sum(len(p) for p in order.values()),
                         sum(1 for ps in curation["panel_order"].values() for p in ps if p not in own))
        for e in curation["controls"].values():
            self.assertIn(e.get("tier"), (1, 2, 3), e["key"])
        gen.check_curation(small_curation())
        # refused, naming the control or the panel at fault
        for change, why in (
                (lambda c: c["control_order"]["Overhead"]["Demo"].remove("A330_DEMO_LT"), "A330_DEMO_LT.*control_order"),
                (lambda c: c["control_order"]["Overhead"]["Demo"].append("A330_DEMO"), "A330_DEMO.*more than once"),
                (lambda c: c["control_order"]["Overhead"]["Demo"].append("A330_NOBODY"), "A330_NOBODY.*Overhead/Demo"),
                (lambda c: c["control_order"]["Overhead"].pop("Demo"), "Overhead/Demo has no control_order"),
                (lambda c: c["control_order"]["Overhead"].update({"Ghost": []}), "Overhead/Ghost.*panel_order"),
                (lambda c: c["own_panels"].append("Demo"), "Demo.*own panel"),
                (lambda c: c["controls"]["AIRLINER_DEMO"].pop("tier"), "A330_DEMO has no tier"),
                (lambda c: c["controls"]["AIRLINER_DEMO"].update({"tier": 4}), "A330_DEMO has no tier"),
                (lambda c: c["controls"]["AIRLINER_DEMO"].update({"tier": 3}), "A330_DEMO_LT.*tier 2.*after.*tier 3")):
            c = small_curation()
            change(c)
            with self.assertRaisesRegex(gen.CurationError, why):
                gen.check_curation(c)

    def test_a_guard_sits_just_before_its_switch(self):
        gen = load_generator()
        curation = gen.load_curation()
        built = gen.build_controls(curation)   # in the map's order, in memory
        tiers = {e["key"]: e["tier"] for e in curation["controls"].values()}
        guarded = [(i, c) for i, c in enumerate(built) if "guard" in c]
        self.assertEqual(41, len(guarded))
        for i, c in guarded:
            self.assertEqual(c["guard"], built[i - 1]["key"], c["key"])
            self.assertEqual(c["panel"], built[i - 1]["panel"], c["key"])
            self.assertEqual(tiers[c["key"]], tiers[c["guard"]], c["key"])   # a guard takes its switch's tier
        gen.check_curation(guarded_curation())
        self.assertEqual(["A330_DEMO_COVER", "A330_DEMO", "A330_DEMO_LT"],
                         [c["key"] for c in gen.build_controls(guarded_curation())])
        c = guarded_curation()
        c["control_order"]["Overhead"]["Demo"] = ["A330_DEMO", "A330_DEMO_COVER", "A330_DEMO_LT"]
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO's guard A330_DEMO_COVER is not just before it"):
            gen.check_curation(c)
        c = guarded_curation()
        c["controls"]["AIRLINER_DEMO_COVER"]["tier"] = 2
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO_COVER.*tier 2.*A330_DEMO.*tier 1"):
            gen.check_curation(c)

    def test_tier_one_follows_the_procedures_order(self):
        gen = load_generator()
        curation = gen.load_curation()
        first = procedure_first_use()
        by_key = {e["key"]: e for e in curation["controls"].values()}
        guarded = {e["guard"]: k for k, e in by_key.items() if e.get("guard")}
        # tier 1 is what a procedure moves, with the guard over a guarded one; nothing else
        moved = set(first) | {by_key[k]["guard"] for k in first if by_key[k].get("guard")}
        self.assertEqual(moved, {k for k, e in by_key.items() if e["tier"] == 1})

        def place(k):   # a guard just before its switch
            return first[k] + (1,) if k in first else first[guarded[k]] + (0,)
        listed = list(by_key)   # the curation's own order, the panels' order before Task 6
        for section, panels in curation["control_order"].items():
            for panel, keys in panels.items():
                ranks = [gen.tier_rank(section, panel, by_key[k]["tier"]) for k in keys]
                self.assertEqual(sorted(ranks), ranks, panel)   # tier 1, then 2, then 3 (the Fire and Warnings: 3, 1, 2)
                one = [k for k in keys if by_key[k]["tier"] == 1]
                self.assertEqual(sorted(one, key=place), one, panel)
                for t in (2, 3):   # in the order the panel had, unless a reason is written
                    rest = [k for k in keys if by_key[k]["tier"] == t]
                    self.assertEqual(sorted(rest, key=listed.index), rest, (panel, t))
        order = curation["control_order"]
        # the first rows of a cold and dark cockpit: the batteries, then external power B and A (PRELIMINARY COCKPIT PREP)
        self.assertEqual(["A330_BAT1", "A330_BAT2", "A330_APU_BAT", "A330_EXT_B", "A330_EXT_A"],
                         order["Overhead"]["Electrical"][:5])
        # one item's left and right, or 1, 2 and 3, side by side
        self.assertEqual(["A330_IRS1_MODE", "A330_IRS2_MODE", "A330_IRS3_MODE"], order["Overhead"]["ADIRS"][:3])
        self.assertEqual(["A330_ENG1_ANTI_ICE", "A330_ENG2_ANTI_ICE", "A330_WING_ANTI_ICE", "A330_PROBE_HEAT"],
                         order["Overhead"]["Anti-Ice"])
        # a guarded switch a procedure moves: its guard just before it, in tier 1
        self.assertEqual(["A330_FUEL_TRIM_MODE", "A330_TRIM_TANK_FEED_COVER", "A330_TRIM_TANK_FEED"],
                         order["Overhead"]["Fuel"][8:11])
        # a reading that rests on recall places nothing (the ruling of 2026-11-29): the third audio panel's knobs, the
        # hot air and engine bleed push-buttons, and the SD page keys a procedure only checks keep their tier 2 or 3 places
        for k in ("A330_COM3_RX_PA", "A330_COM3_VOL_PA", "A330_HOT_AIR1", "A330_ENG1_BLEED", "A330_ECAM_HYD", "A330_ECAM_ENG"):
            self.assertNotIn(k, first, k)
            self.assertNotEqual(1, by_key[k]["tier"], k)
        self.assertEqual(order["Pedestal"]["Third Audio"],
                         [k for k in listed if by_key[k]["panel"] == "Third Audio"])   # its order before Task 6

    def test_the_fire_and_warnings_panels_open_with_their_emergency_controls(self):
        # the BlueBird 757's exception (docs/b757.md: "so a key pressed on the panel's first control during a fire is no
        # test bell"), named in the generator: these two panels list tier 3, then 1, then 2
        gen = load_generator()
        self.assertEqual({("Overhead", "Fire"), ("Glareshield", "Warnings")}, set(gen.TIER_THREE_FIRST))
        order = gen.load_curation()["control_order"]
        self.assertEqual(["A330_ENG1_FIRE_COVER", "A330_ENG1_FIRE", "A330_ENG1_AGENT1", "A330_ENG1_AGENT2",
                          "A330_APU_FIRE_COVER", "A330_APU_FIRE", "A330_APU_AGENT",
                          "A330_ENG2_FIRE_COVER", "A330_ENG2_FIRE", "A330_ENG2_AGENT1", "A330_ENG2_AGENT2",
                          "A330_APU_FIRE_TEST", "A330_ENG_FIRE_TEST"], order["Overhead"]["Fire"])
        self.assertEqual(["A330_MASTER_WARN", "A330_MASTER_CAUT", "A330_FO_MASTER_WARN", "A330_FO_MASTER_CAUT"],
                         order["Glareshield"]["Warnings"][:4])
        # in memory: a panel of the exception takes tier 3 first and refuses it after tier 1, naming the exception; any
        # other panel refuses tier 3 first
        c = small_curation()
        c["controls"]["A330_DEMO_LT"]["tier"] = 3
        c["control_order"]["Overhead"]["Demo"] = ["A330_DEMO_LT", "A330_DEMO"]
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO .tier 1. comes after A330_DEMO_LT .tier 3.*tier 1, then 2"):
            gen.check_curation(c)
        gen.TIER_THREE_FIRST = {("Overhead", "Demo"): "a test exception"}
        gen.check_curation(c)
        c["control_order"]["Overhead"]["Demo"] = ["A330_DEMO", "A330_DEMO_LT"]
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO_LT .tier 3. comes after A330_DEMO .tier 1.*a test exception"):
            gen.check_curation(c)

    def test_the_map_follows_the_control_order(self):
        gen = load_generator()
        curation = gen.load_curation()
        built = [c["key"] for c in gen.build_controls(curation)]
        expected = []
        for section, panels in curation["panel_order"].items():
            for panel in panels:
                if panel in curation["own_panels"]:   # the definition fills it; its map controls in the curation's order
                    expected += [e["key"] for e in curation["controls"].values() if (e["section"], e["panel"]) == (section, panel)]
                else:
                    expected += curation["control_order"][section][panel]
        self.assertEqual(expected, built)
        # the tier is the curation's alone, never a field of the map
        self.assertTrue(all("tier" not in c for c in gen.build_controls(curation)))
        # a control the order loses is refused, never dropped from the map
        c = small_curation()
        c["control_order"]["Overhead"]["Demo"].remove("A330_DEMO_LT")
        with self.assertRaisesRegex(gen.CurationError, "A330_DEMO_LT"):
            gen.build_controls(c)


class HardeningTests(unittest.TestCase):
    def test_a_repeated_key_in_the_curation_is_refused(self):
        import tempfile
        gen = load_generator()
        with tempfile.TemporaryDirectory() as d:
            p = os.path.join(d, "curation.json")
            with open(p, "w", encoding="utf-8") as f:
                f.write('{"controls": {"AIRLINER_A": {"key": "A330_A"}, "AIRLINER_A": {"key": "A330_B"}}}')
            with self.assertRaisesRegex(gen.CurationError, "AIRLINER_A"):
                gen.load_curation(p)

    def test_an_orphan_override_is_refused(self):
        gen = load_generator()
        c = small_curation()
        c["name_overrides"]["A330_NOBODY"] = {"label": "Nobody", "aircraft_says": None, "why": "test"}
        with self.assertRaisesRegex(gen.CurationError, "A330_NOBODY"):
            gen.check_curation(c)
        c = small_curation()
        c["position_overrides"]["A330_NOBODY"] = {"0": {"label": "x", "aircraft_says": None, "why": "test"}}
        with self.assertRaisesRegex(gen.CurationError, "A330_NOBODY"):
            gen.check_curation(c)
        c = small_curation()
        c["position_overrides"]["A330_DEMO"]["7"] = {"label": "x", "aircraft_says": None, "why": "test"}
        with self.assertRaisesRegex(gen.CurationError, "'7'.*A330_DEMO"):
            gen.check_curation(c)
        gen.check_curation(small_curation())


if __name__ == "__main__":
    unittest.main()
