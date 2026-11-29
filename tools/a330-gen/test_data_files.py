"""Tests for the generator's data files (run: python -I -m unittest discover -s tools/a330-gen -p "test_*.py")."""
import json
import os
import re
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
CONTROL_NAMES = os.path.join(HERE, "data", "control_names.json")
PROCEDURE_ORDER = os.path.join(HERE, "data", "procedure_order.json")
KEYS = os.path.join(HERE, "keys.txt")
MAX_NAME_LENGTH = 60


def load_control_names():
    with open(CONTROL_NAMES, encoding="utf-8") as handle:
        return json.load(handle)


def control_names_problems(document):
    """The ways a control-names document breaks its shape; each message names the control at fault."""
    problems = []
    if not isinstance(document, dict) or set(document) != {"source", "controls"}:
        return ["the top level must hold exactly 'source' and 'controls'"]
    source = document["source"]
    if not isinstance(source, dict) or set(source) != {"date", "simulator"}:
        problems.append("'source' must hold exactly 'date' and 'simulator'")
    controls = document["controls"]
    if not isinstance(controls, dict):
        return problems + ["'controls' must be an object"]
    for key, control in controls.items():
        if not isinstance(control, dict) or set(control) != {"title", "positions"}:
            problems.append(f"{key}: a control must hold exactly 'title' and 'positions'")
            continue
        names = {"title": control["title"]}
        if not isinstance(control["positions"], dict):
            problems.append(f"{key}: 'positions' must be an object")
        else:
            for position, name in control["positions"].items():
                names[f"position {position}"] = name
        for what, value in names.items():
            if not isinstance(value, str):
                problems.append(f"{key}: {what} is not a string")
            elif len(value) > MAX_NAME_LENGTH:
                problems.append(f"{key}: {what} is longer than {MAX_NAME_LENGTH} characters")
    return problems


def empty_title_problems(document):
    """Controls whose title is not a non-empty string once stripped."""
    return [f"{key}: the title is empty" for key, control in document["controls"].items()
            if not isinstance(control.get("title"), str) or not control["title"].strip()]


def good_document():
    return {"source": {"date": "2026-11-29", "simulator": "MSFS 2024"},
            "controls": {"ADIRS1_MODE": {"title": "ADIRS1 IR MODE", "positions": {"0": "OFF", "1": "NAV"}}}}


class ControlNamesFileTests(unittest.TestCase):
    def test_control_names_holds_only_titles_and_position_names(self):
        self.assertEqual([], control_names_problems(load_control_names()))

    def test_every_control_has_a_title(self):
        self.assertEqual([], empty_title_problems(load_control_names()))

    def test_a_good_document_is_accepted(self):
        self.assertEqual([], control_names_problems(good_document()))
        self.assertEqual([], empty_title_problems(good_document()))

    def test_another_top_level_key_is_refused(self):
        document = good_document()
        document["extra"] = {}
        self.assertTrue(control_names_problems(document))

    def test_another_source_key_is_refused(self):
        document = good_document()
        document["source"]["path"] = "x"
        self.assertTrue(control_names_problems(document))

    def test_a_control_with_another_key_is_refused(self):
        document = good_document()
        document["controls"]["ADIRS1_MODE"]["hash"] = "1"
        problems = control_names_problems(document)
        self.assertTrue(problems)
        self.assertIn("ADIRS1_MODE", problems[0])

    def test_positions_that_are_not_an_object_are_refused(self):
        document = good_document()
        document["controls"]["ADIRS1_MODE"]["positions"] = ["OFF"]
        self.assertTrue(control_names_problems(document))

    def test_a_name_longer_than_60_characters_is_refused(self):
        document = good_document()
        document["controls"]["ADIRS1_MODE"]["positions"]["1"] = "x" * 61
        problems = control_names_problems(document)
        self.assertTrue(problems)
        self.assertIn("ADIRS1_MODE", problems[0])

    def test_a_title_longer_than_60_characters_is_refused(self):
        document = good_document()
        document["controls"]["ADIRS1_MODE"]["title"] = "x" * 61
        self.assertTrue(control_names_problems(document))

    def test_a_name_that_is_not_a_string_is_refused(self):
        document = good_document()
        document["controls"]["ADIRS1_MODE"]["positions"]["1"] = 1
        self.assertTrue(control_names_problems(document))

    def test_an_empty_title_is_refused(self):
        document = good_document()
        document["controls"]["ADIRS1_MODE"]["title"] = "   "
        problems = empty_title_problems(document)
        self.assertTrue(problems)
        self.assertIn("ADIRS1_MODE", problems[0])


def load_procedure_order():
    with open(PROCEDURE_ORDER, encoding="utf-8") as handle:
        return json.load(handle)


def load_keys():
    with open(KEYS, encoding="utf-8") as handle:
        return {line.strip() for line in handle if line.strip()}


def procedure_order_problems(document):
    """The ways a procedure-order document breaks its shape (the procedures' ids and the map's keys their items act on,
    no item text); each message names the procedure at fault."""
    if not isinstance(document, dict) or set(document) != {"procedures"}:
        return ["the top level must hold exactly 'procedures'"]
    procedures = document["procedures"]
    if not isinstance(procedures, list) or not procedures:
        return ["'procedures' must be a list of procedures"]
    problems, seen = [], set()
    for i, procedure in enumerate(procedures):
        if not isinstance(procedure, dict) or set(procedure) != {"id", "controls"}:
            problems.append(f"procedure {i}: a procedure must hold exactly 'id' and 'controls'")
            continue
        pid = procedure["id"]
        if not isinstance(pid, str) or not re.fullmatch(r"[A-Z0-9]+", pid):
            problems.append(f"procedure {i}: {pid!r} is not a procedure id (capitals and digits)")
            continue
        if pid in seen:
            problems.append(f"{pid}: listed twice")
        seen.add(pid)
        keys = procedure["controls"]
        if not isinstance(keys, list) or not all(isinstance(k, str) for k in keys):
            problems.append(f"{pid}: 'controls' must be a list of keys")
            continue
        repeated = sorted({k for k in keys if keys.count(k) > 1})
        if repeated:
            problems.append(f"{pid}: {', '.join(repeated)} listed more than once (each key once a procedure)")
    return problems


def unknown_keys(document, known):
    """Each entry of a procedure that is not a key of the map (keys.txt), named with its procedure."""
    return [f"{p['id']}: {k}" for p in document["procedures"] for k in p["controls"] if k not in known]


def good_order():
    return {"procedures": [{"id": "PRELIMPREP", "controls": ["A330_ENG1_MASTER", "A330_ENG2_MASTER"]},
                           {"id": "CLIMBBLWLINE", "controls": []}]}


# The simulator's own procedures (its tablet's Checklists page, captured 2026-11-20), in the order a flight meets them;
# the first, the walk-around, has no id and no control, so it is not in the file.
FLIGHT = ["PRELIMPREP", "COCKPITPREP", "BEFOREPUSHORSTART", "BEFOREENGSTARTTOLINE", "BEFOREENGINESTART",
          "BEFOREENGSTARTBLWLINE", "ENGINESTART", "AFTERENGSTART", "AFTERSTARTCHKLIST", "TAXIOUT", "BEFORETAKEOFFTOLINE",
          "RUNWAYLINEUP", "BEFORETAKEOFFBLWLINE", "TAKEOFF", "AFTERTAKEOFF", "CLIMBTOLINE", "CLIMB", "CLIMBBLWLINE",
          "FL100CLIMB", "CRUISE", "DESCENTPREP", "DESCENT", "FL100DESCENT", "APPROACH", "INITIALAPPROACH",
          "FINALAPPROACH", "ILSAPPROACH", "RNAVAPPROACH", "NONPRECSNAPPROACH", "LANDING", "GOAROUND", "AFTERLANDINGPROC",
          "AFTERLANDINGCHKLIST", "PARKINGPROC", "PARKINGCHKLIST", "SECUREAIRCRAFTPROC", "SECUREAIRCRAFTCHKLIST"]


class ProcedureOrderFileTests(unittest.TestCase):
    def test_procedure_order_holds_only_ids_and_keys(self):
        self.assertEqual([], procedure_order_problems(load_procedure_order()))

    def test_procedure_order_holds_only_control_keys(self):
        # every entry is a key of the map (keys.txt): an item acting on the definition's own rows (the FCU, the MCDU, the
        # flap lever) or on a control BA does not offer is in the evidence file, never here
        self.assertEqual([], unknown_keys(load_procedure_order(), load_keys()))

    def test_the_procedures_are_the_flights_in_order(self):
        document = load_procedure_order()
        self.assertEqual(FLIGHT, [p["id"] for p in document["procedures"]])
        by_id = {p["id"]: p["controls"] for p in document["procedures"]}
        # PRELIMINARY COCKPIT PREP opens with ENGINE MASTER 1 & 2: OFF and ENGINE START SELECTOR: NORM
        self.assertEqual(["A330_ENG1_MASTER", "A330_ENG2_MASTER", "A330_ENG_MODE"], by_id["PRELIMPREP"][:3])
        # COCKPIT PREPARATION opens with RCDR GND CTL, EVAC CAPT & PURS/CAPT, the three IR mode selectors, the fuel pumps
        self.assertEqual(["A330_CVR_GND_CTL", "A330_EVAC_CAPT_PURS", "A330_IRS1_MODE", "A330_IRS2_MODE", "A330_IRS3_MODE",
                          "A330_FUEL1L1"], by_id["COCKPITPREP"][:6])
        # a procedure whose items act on no map control keeps its place with none (LANDING: the FCU, the autobrake)
        self.assertEqual([], by_id["LANDING"])

    def test_a_good_document_is_accepted(self):
        self.assertEqual([], procedure_order_problems(good_order()))
        self.assertEqual([], unknown_keys(good_order(), {"A330_ENG1_MASTER", "A330_ENG2_MASTER"}))

    def test_another_shape_is_refused(self):
        document = good_order()
        document["source"] = {}
        self.assertTrue(procedure_order_problems(document))
        document = good_order()
        document["procedures"][0]["text"] = "ENGINE MASTER 1 & 2: OFF"   # no item text
        self.assertIn("procedure 0", procedure_order_problems(document)[0])
        document = good_order()
        document["procedures"][0]["controls"] = [{"key": "A330_ENG1_MASTER"}]
        self.assertIn("PRELIMPREP", procedure_order_problems(document)[0])

    def test_a_repeated_id_or_key_is_refused(self):
        document = good_order()
        document["procedures"].append({"id": "PRELIMPREP", "controls": []})
        self.assertIn("PRELIMPREP: listed twice", procedure_order_problems(document))
        document = good_order()
        document["procedures"][0]["controls"].append("A330_ENG1_MASTER")
        self.assertIn("A330_ENG1_MASTER listed more than once", procedure_order_problems(document)[0])

    def test_a_key_the_map_lacks_is_named(self):
        self.assertEqual(["PRELIMPREP: A330_ENG2_MASTER"], unknown_keys(good_order(), {"A330_ENG1_MASTER"}))


if __name__ == "__main__":
    unittest.main()
