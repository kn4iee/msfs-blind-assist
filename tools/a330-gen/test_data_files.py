"""Tests for the generator's data files (run: python -I -m unittest discover -s tools/a330-gen -p "test_*.py")."""
import json
import os
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
CONTROL_NAMES = os.path.join(HERE, "data", "control_names.json")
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


if __name__ == "__main__":
    unittest.main()
