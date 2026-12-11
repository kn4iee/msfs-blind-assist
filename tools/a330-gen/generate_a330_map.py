"""Generates MSFSBlindAssist/Resources/a330_control_map.json (the iniBuilds A330, MSFS 2024) from
tools/a330-gen/curation.json. The generator holds no control data: it loads the curation file, checks it
(see README.md) and writes the map.

The aircraft is a streamed, ENCRYPTED package, so nothing here is read from its files. Every control
is one of the aircraft's own FS2024 input events (SimConnect EnumerateInputEvents, 649 of them), and
every read-back and position in the curation file was MEASURED live on 2026-10-16 by a differential
probe: set the input event, snapshot all 1,936 INI_* L:vars the panel-state file names, record what
moved, put it back. The results live in the curation file; the probe's raw output is not kept.

Conventions the probe found (do not "correct" them by intuition):
  * a push-button's INPUT is the opposite of its L:var: input 0 = pushed in (on/auto, light off) and
    the L:var reads 1 (PACK 1, the batteries, generators, bleeds, hydraulic pumps, PRIMs/SECs);
    superseded 2026-11-27 for the 73 push-buttons that toggle ("mode": "toggle" with "press"): each
    is pressed by ONE set of its press value, and its input event's own value says nothing about its
    state (README.md);
  * a THREE-position switch numbers from the TOP: 0 = the top position (strobe ON, no-smoking ON,
    nose light T.O., annunciator light TEST); a TWO-position switch has 1 = the top (beacon ON);
  * a momentary key (ECAM page keys, master warning/caution, calls, agents) ignores a raw value: it
    is pressed with the event's own _Push / _Release actions ("mode": "push"); except the radio and
    audio panel keys, which ignore _Push / _Release and are pressed by ONE set of 1 ("press": 1,
    measured 2026-11-28 on eleven of them);
  * where a switch moves no L:var at all (probe heat, the centre tank pumps, the wipers...), its read
    is the input event's own value ("B:EVENT"): the app subscribes to it.

The measurement history (what was and was not probed, the later ground and flight measurements) is in
README.md.

Names (the owner's ruling of 2026-11-29, "aircraft's words, Fenix style"): a control's label is its title in
data/control_names.json (the aircraft's own strings), and a position's label is the aircraft's string for that
position, each written by the naming rule (apply_naming): numbers set apart from the letters before them, and
each word spelled out, kept or Title-cased by the `naming` tables in the curation file. An override in the
curation replaces a label only where the aircraft's string is missing, names an action, two rows would read
alike, the aircraft pairs a position otherwise (listed in pairings.txt), (with a measured basis) its title names
another control, or (dated) the owner ruled another name, with the aircraft's own string beside it and the reason
(OVERRIDE_REASONS). A control's `hint` is
appended to its label in parentheses.

Order (plan 04 Task 6): the map holds the sections and panels in panel_order's order and each panel's controls in its
control_order (check_order, ordered_entries): what the simulator's own procedures move first, in the order they first
use it (data/procedure_order.json), then what is set once, then the non-normal controls, by each control's `tier`;
the Fire and Warnings panels open with their non-normal controls (TIER_THREE_FIRST, the BlueBird 757's exception).

Run:  python tools/a330-gen/generate_a330_map.py
"""
import json
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
CURATION = os.path.join(HERE, "curation.json")
KEYS = os.path.join(HERE, "keys.txt")
CATALOGUE = os.path.join(HERE, "data", "input_events.tsv")
CONTROL_NAMES = os.path.join(HERE, "data", "control_names.json")
OUT = os.path.join(HERE, "..", "..", "MSFSBlindAssist", "Resources", "a330_control_map.json")

UNPROVEN = os.path.join(HERE, "unproven.txt")
PAIRINGS = os.path.join(HERE, "pairings.txt")
# The end of a position override's `why` where the aircraft pairs the position otherwise: today's label is kept and the
# pairing is listed in pairings.txt for a look in the sim.
LISTED_FOR_THE_SWEEP = "listed for the sweep"

# Fields of a curation control the map carries after every other field, in this order, when present.
EMITTED_LAST = ("guard", "state", "selects", "open", "unit", "pressesToCycle", "proof")
# Fields the generator places itself, in the map's order; every other field of a control follows them. `names`
# (the control's key in control_names.json, where it is not its input event's) and `tier` (its place in the panel's
# order, below) are the curation's alone, and `hint` goes into the label ("Label (hint)").
STRUCTURAL = {"key", "section", "panel", "tier", "kind", "mode", "read", "positions", "names", "hint"} | set(EMITTED_LAST)
# A control's tier (plan 04 Task 6): 1, what the simulator's own procedures move (data/procedure_order.json), in the
# order they first use it; 2, what is set once or as needed, tests, display options and read-outs; 3, the non-normal,
# emergency and maintenance controls. A panel's control_order lists tier 1, then 2, then 3.
TIERS = (1, 2, 3)
# The one exception, the BlueBird 757's (docs/b757.md, control_order; the ruling of 2026-11-29, the owner's to reverse):
# these panels open with their tier 3 controls, then tier 1 and tier 2, "so a key pressed on the panel's first control
# during a fire is no test bell". The Fire panel's handles (each behind its guard) and agents come before the two tests a
# procedure presses; Warnings' master warning and master caution keys come first.
TIER_THREE_FIRST = {("Overhead", "Fire"): "the fire handles and agents before the fire tests",
                    ("Glareshield", "Warnings"): "the master warning and master caution keys first"}


def tier_rank(section, panel, tier):
    """Where a tier sits in a panel's control_order: 1, 2, 3, except a TIER_THREE_FIRST panel's 3, 1, 2."""
    order = (3, 1, 2) if (section, panel) in TIER_THREE_FIRST else TIERS
    return order.index(tier)

# An aircraft string that names what the pilot does, never a state: it is never a position's label.
ACTION_STRINGS = ("PRESS", "PUSH", "PULL", "TURN", "OPEN/CLOSE GUARD")
ACTION_PREFIX = "SET "
# The naming rule's three tables, in the curation's `naming` object.
NAMING_TABLES = ("expand", "keep", "words")
# The reason an override carries where two rows would read alike: the side (or other part) comes first.
READ_ALIKE = "two rows would read alike ([VAR-1])"
# The fourth reason (Claude's ruling, 2026-11-29): allowed only with a measured basis named in the why.
OTHER_CONTROL = "the aircraft's title names another control or is not a cockpit word"
# The fifth reason: the owner ruled another name for this control (the engine masters, 2026-12-11: the Fenix's
# "Engine 1 Master", since "Master Cutoff: On" can be heard as fuel cut off). Allowed only with the ruling's date.
OWNER_RULING = "the owner's ruling of "
OWNER_RULING_DATED = re.compile(re.escape(OWNER_RULING) + r"\d{4}-\d{2}-\d{2}: \S")
# The reasons an override may give, as its `why` begins: the aircraft's string is missing, names an action, two
# rows would read alike (or the titles do not say which compartment or which device), the aircraft pairs the position
# otherwise (listed for the sweep), its title names another control, or the owner ruled another name.
OVERRIDE_REASONS = ("the aircraft has no string", "the aircraft lists no string", "the aircraft's string names the action",
                    READ_ALIKE, "the aircraft's titles do not say which compartment ([VAR-1])",
                    "the aircraft's titles do not say which device ([VAR-1])", "the aircraft's key ", OTHER_CONTROL,
                    OWNER_RULING)
SIDES = {"CPT": "Captain", "FO": "First Officer"}
# The kinds of proof a control may carry. The sweep's runner reads `lamp` and `simvar` (a variable it can read),
# needs the display reader for `ewd_memo` and `sd_page`, and does not repeat `measured`: a by-hand result its text
# describes, for a proof that takes more than one value or a display.
PROOF_KINDS = ("ewd_memo", "sd_page", "lamp", "simvar", "measured")
# The longest panel label the app's label column takes (VarNameCollisionTests.Panel_labels_stay_within_a_sane_width).
MAX_LABEL = 60


class CurationError(ValueError):
    """The curation file (or the catalogue it is checked against) is wrong; the message names why."""


def _no_repeated_key(pairs):
    seen = {}
    for k, v in pairs:
        if k in seen:
            raise CurationError(f"the curation repeats the key {k!r} in one object")
        seen[k] = v
    return seen


def load_curation(path=CURATION):
    with open(path, encoding="utf-8") as f:
        return json.load(f, object_pairs_hook=_no_repeated_key)


def load_keys(path=KEYS):
    with open(path, encoding="utf-8") as f:
        return [line.strip() for line in f if line.strip()]


def load_catalogue(path=CATALOGUE):
    """The simulator's input-event catalogue: a first line with the date and the simulator's version,
    then `name<TAB>hash` lines. Returns (header, [names]). The catalogue is committed, so a missing one
    is an error: the map is never generated without its check."""
    if not os.path.exists(path):
        raise CurationError(f"{path} is missing: the input-event catalogue is committed, and the map is never "
                            f"generated without checking it")
    with open(path, encoding="utf-8") as f:
        lines = [line.rstrip("\r\n") for line in f]
    if not lines or not lines[0].strip():
        raise CurationError(f"{path}: the first line must give the capture's date and the simulator's version")
    names = []
    for n, line in enumerate(lines[1:], start=2):
        if not line.strip():
            continue
        parts = line.split("\t")
        if len(parts) != 2 or not parts[0] or not parts[1]:
            raise CurationError(f"{path} line {n}: expected name<TAB>hash, got {line!r}")
        names.append(parts[0])
    return lines[0], names


def load_control_names(path=CONTROL_NAMES):
    """The aircraft's own strings: control key to { "title", "positions": { position key: string } }."""
    with open(path, encoding="utf-8") as f:
        return json.load(f, object_pairs_hook=_no_repeated_key)["controls"]


def control_event(entry_id, entry):
    """A control's input event is its id in the curation's `controls`; a control with no event
    (a read-out) is identified by its own key."""
    return None if entry_id == entry["key"] else entry_id


# ---------------- The naming rule (the owner's ruling, 2026-11-29: "aircraft's words, Fenix style") ----------------

_LETTER_THEN_DIGIT = re.compile(r"(?<=[A-Za-z])(?=[0-9])")
_WORD = re.compile(r"[A-Za-z]+")
# An abbreviation the aircraft writes with a slash between its letters ("F/O", as FO): the `expand` table may spell it
# out as one word, where the plain rule would read its letters as words of their own ("F", "O").
_SLASHED = re.compile(r"[A-Z]+(?:/[A-Z]+)+")


def _word_pattern(tables=None):
    """Clause 2's words: each slashed abbreviation the `expand` table holds (not inside a longer run of letters), else
    each run of letters."""
    slashed = sorted((w for w in (tables or {}).get("expand", {}) if "/" in w), key=len, reverse=True)
    if not slashed:
        return _WORD
    either = "|".join(re.escape(w) for w in slashed)
    return re.compile(rf"(?<![A-Za-z])(?:{either})(?![A-Za-z])|[A-Za-z]+", re.IGNORECASE)


def numbers_apart(text):
    """Clause 1: a space between a letter and a digit that follows it ("ADIRS1" -> "ADIRS 1", "BAT1/BAT2" ->
    "BAT 1/BAT 2"). Nothing else is split or joined; the aircraft's stray spaces (a trailing one, a double one)
    are dropped."""
    return _LETTER_THEN_DIGIT.sub(" ", " ".join(text.split()))


def words_of(text, tables=None):
    """Clause 2's words: each run of letters (between spaces, "/", digits or other signs), or a slashed abbreviation
    the `expand` table of `tables` holds ("F/O"), as the tables hold them, in capitals."""
    return [w.upper() for w in _word_pattern(tables).findall(text)]


def names_an_action(text):
    """Clause 4: an aircraft string that names what the pilot does ("PRESS", "SET RAT MAN ON GUARD")."""
    t = " ".join(text.split())
    return t in ACTION_STRINGS or t.startswith(ACTION_PREFIX)


def naming_tables(curation):
    """The `naming` object's three tables, checked: each word in one table only, each spelled-out word with the
    Fenix A320 row that writes it. Returns {table: {WORD: entry}}."""
    naming = curation.get("naming", {})
    for t in naming:
        if t not in NAMING_TABLES:
            raise CurationError(f"naming has a table {t!r}: the tables are {', '.join(NAMING_TABLES)}")
    tables = {"expand": dict(naming.get("expand", {})),
              "keep": {w: w for w in naming.get("keep", [])},
              "words": {w: w for w in naming.get("words", [])}}
    seen = {}
    for t, entries in tables.items():
        for w in entries:
            if not (re.fullmatch(r"[A-Z]+", w) or (t == "expand" and _SLASHED.fullmatch(w))):
                raise CurationError(f"naming {t} holds {w!r}: a word is a run of capital letters (an expand word may "
                                    f"join runs with a slash, as the aircraft's \"F/O\")")
            if w in seen:
                raise CurationError(f"the word {w} is in naming {seen[w]} and naming {t}: a word is in one table only")
            seen[w] = t
    for w, e in tables["expand"].items():
        if not isinstance(e, dict) or set(e) != {"word", "fenix"} or not e["word"] or not e["fenix"]:
            raise CurationError(f"naming expand {w} needs its spelled-out word and the Fenix A320 row that writes it "
                                f"({{\"word\": ..., \"fenix\": ...}})")
        if not re.search(r"\b" + re.escape(e["word"]) + r"\b", e["fenix"]):
            raise CurationError(f"naming expand {w}: the Fenix row {e['fenix']!r} does not write {e['word']!r}")
    return tables


def apply_naming(tables, text):
    """The naming rule on one aircraft string: numbers apart (clause 1), then each word spelled out as the Fenix
    writes it (`expand`, a slashed abbreviation such as "F/O" as one word), kept as the aircraft writes it (`keep`) or
    written in Title Case (`words`). A word in no table is refused, naming it (clause 2's every word classified)."""
    def one(m):
        w = m.group(0)
        u = w.upper()
        if u in tables["expand"]:
            return tables["expand"][u]["word"]
        if u in tables["keep"]:
            return w
        if u in tables["words"]:
            return w[0].upper() + w[1:].lower()
        raise CurationError(f"the word {u} (in the aircraft's string {text!r}) is in no naming table: add it to expand, "
                            f"keep or words")
    return _word_pattern(tables).sub(one, numbers_apart(text))


def aircraft_key(entry_id, entry):
    """A control's key in control_names.json: its `names` where the aircraft writes it under another key (the
    covers, e.g. ELEC_IDG1_GAURD), else its input event without AIRLINER_; a read-out has none."""
    if "names" in entry:
        return entry["names"]
    ev = control_event(entry_id, entry)
    return ev[len("AIRLINER_"):] if ev and ev.startswith("AIRLINER_") else None


def aircraft_strings(names, entry_id, entry):
    """The aircraft's title and position strings for a control, or (None, {}) when it has none."""
    ak = aircraft_key(entry_id, entry)
    own = names.get(ak) if ak else None
    if not own:
        return None, {}
    title = own.get("title")
    return (title if isinstance(title, str) and title.strip() else None), dict(own.get("positions", {}))


def side_of(entry_id, entry):
    """The side a control belongs to, from its input event's own CPT_ / FO_ or else its panel's name; None for
    a control of neither side."""
    ev = control_event(entry_id, entry) or ""
    for code, side in SIDES.items():
        if ev.startswith(f"AIRLINER_{code}_") or f"_{code}_" in ev:
            return side
    for side in SIDES.values():
        if entry["panel"].startswith(side + " "):
            return side
    return None


def control_label(curation, names, tables, entry_id, entry):
    over = curation.get("name_overrides", {}).get(entry["key"])
    if over:
        return over["label"]
    title, _ = aircraft_strings(names, entry_id, entry)
    if title is None:
        raise CurationError(f"control {entry['key']} has no label: the aircraft has no title for it, and it has no "
                            f"name override")
    return apply_naming(tables, title)


def position_label(curation, names, tables, entry_id, entry, position):
    k, n = entry["key"], position["name"]
    over = curation.get("position_overrides", {}).get(k, {}).get(n)
    if over:
        return over["label"]
    _, strings = aircraft_strings(names, entry_id, entry)
    s = strings.get(n)
    if not isinstance(s, str) or not s.strip():
        raise CurationError(f"control {k} position {n!r} has no label: the aircraft has no string for it, and it has "
                            f"no position override")
    if names_an_action(s):
        raise CurationError(f"control {k} position {n!r}: the aircraft's string {s!r} names an action, never a "
                            f"position: give it a position override with that string and today's state word")
    return apply_naming(tables, s)


def resolve_labels(curation, names=None):
    """Every control's label and position labels: {key: (label, {position name: label})}, in the curation's
    order."""
    names = load_control_names() if names is None else names
    tables = naming_tables(curation)
    out = {}
    for entry_id, e in curation["controls"].items():
        label = control_label(curation, names, tables, entry_id, e)
        if e.get("hint"):
            label = with_hint(label, e["hint"])
        out[e["key"]] = (label, {p["name"]: position_label(curation, names, tables, entry_id, e, p)
                                 for p in e.get("positions", [])})
    return out


def with_hint(label, hint):
    """A control's `hint` (a scale, a note), appended to its label in parentheses: "Label (hint)"."""
    if not isinstance(hint, str) or not hint.strip() or "(" in hint or ")" in hint:
        raise CurationError(f"a hint is a short text without parentheses, not {hint!r}")
    return f"{label} ({hint.strip()})"


def guard_keys(curation):
    """The covers: every key a control names as its `guard`."""
    return {e["guard"] for e in curation["controls"].values() if "guard" in e}


def check_labels_apart(curation, labels):
    """Clause 3: no two controls of one panel read alike, and no two rows of the A330's Ctrl+M list (its
    selectors and its read-outs with named positions, the covers aside) read alike. Where they would, the side
    (or the part that tells them apart) comes first, by an override with the reason READ_ALIKE; a side put first
    is the control's own (its event's CPT_ / FO_, or its panel's)."""
    by_panel, monitored = {}, {}
    covers = guard_keys(curation)
    tables = naming_tables(curation)
    for entry_id, e in curation["controls"].items():
        k = e["key"]
        label = labels[k][0]
        by_panel.setdefault((e["section"], e["panel"], label.casefold()), []).append(k)
        if k not in covers and (e["kind"] == "select" or (e["kind"] == "status" and e.get("positions"))):
            monitored.setdefault(label.casefold(), []).append(k)
        over = curation.get("name_overrides", {}).get(k)
        if over and over.get("why") == READ_ALIKE:
            says = over.get("aircraft_says")
            ours = apply_naming(tables, says) if says else None
            if not ours or not over["label"].endswith(" " + ours):
                raise CurationError(f"control {k}'s override puts a part first, so its label must end with the "
                                    f"aircraft's title by the naming rule ({ours!r}), not {over['label']!r}")
            side = side_of(entry_id, e)
            for other in SIDES.values():
                if label.startswith(other + " ") and other != side:
                    raise CurationError(f"control {k} puts {other} first, but it is the {side or 'neither side'}'s "
                                        f"(its input event and its panel say so)")
    for k, (label, plabels) in labels.items():
        if len(label) > MAX_LABEL:
            raise CurationError(f"control {k}'s label is {len(label)} characters, over the app's {MAX_LABEL} "
                                f"(VarNameCollisionTests): {label!r}")
        seen = {}
        for n, pl in plabels.items():
            if pl.casefold() in seen:
                raise CurationError(f"control {k}'s positions {seen[pl.casefold()]!r} and {n!r} read alike ({pl!r}): a "
                                    f"pick of one would land on the other")
            seen[pl.casefold()] = n
    for (section, panel, _), keys in by_panel.items():
        if len(keys) > 1:
            raise CurationError(f"{', '.join(keys)} read alike in {section}/{panel} ({labels[keys[0]][0]!r}): put the "
                                f"side or the part that tells them apart first, by an override ({READ_ALIKE})")
    for _, keys in monitored.items():
        if len(keys) > 1:
            raise CurationError(f"{', '.join(keys)} read alike in the Ctrl+M list ({labels[keys[0]][0]!r}): put the "
                                f"side or the part that tells them apart first, by an override ({READ_ALIKE})")


def check_catalogue(curation, catalogue_names):
    """Every input event in the catalogue is a control or left out with a reason; nothing else is. Plan 04's Task 5
    offered or left out every event its `not_yet_offered` list held, and removed the list: one in the curation again is
    refused."""
    controls = curation["controls"]
    events = {control_event(i, e) for i, e in controls.items()} - {None}
    left_out = curation.get("left_out", {})
    if "not_yet_offered" in curation:
        raise CurationError("the curation holds not_yet_offered, which plan 04 removed: offer each event as a control or "
                            "put it in left_out with its reason")
    for ev, why in left_out.items():
        if ev in events:
            raise CurationError(f"{ev} is both a control ({controls[ev]['key']}) and left out: pick one")
        if not isinstance(why, str) or not why.strip():
            raise CurationError(f"left_out {ev} has no reason")
    known = set(catalogue_names)
    for ev in sorted(events):
        if ev not in known:
            raise CurationError(f"control {controls[ev]['key']} names the input event {ev}, which the catalogue lacks")
    for ev in sorted(left_out):
        if ev not in known:
            raise CurationError(f"{ev} (left_out) is not in the catalogue")
    accounted = events | set(left_out)
    for ev in catalogue_names:
        if ev not in accounted:
            raise CurationError(f"input event {ev} is neither a control nor left out")


def check_keys(curation, known_keys):
    """No key the map has ever had disappears, unless it is retired with a reason."""
    now = {e["key"] for e in curation["controls"].values()}
    retired = curation.get("retired_keys", {})
    for k in known_keys:
        if k not in now and k not in retired:
            raise CurationError(f"key {k} is in keys.txt but no control carries it (retire it in retired_keys, with the commit and reason, or restore it)")
    for k, why in retired.items():
        if k in now:
            raise CurationError(f"key {k} is retired but a control still carries it")
        if not why:
            raise CurationError(f"retired key {k} has no reason")


def state_name(read):
    """A read or state as the aircraft names it: "INI_X", "L:INI_X" and "B:EVENT" to the bare name, without case."""
    r = read.strip()
    if r[:2].upper() in ("L:", "B:"):
        r = r[2:]
    elif r[:2].upper() == "A:":
        r = r[2:].split(",")[0]
    return r.strip().upper()


def families(curation):
    """The keys that share one state variable (buttons with a `state`, two or more): state name to their keys, in
    the map's order, and the read-out that reads that state (or None)."""
    controls = list(curation["controls"].values())
    by_state = {}
    for e in controls:
        if e["kind"] == "button" and e.get("state"):
            by_state.setdefault(state_name(e["state"]), []).append(e)
    out = {}
    for state, keys in by_state.items():
        if len(keys) < 2:
            continue
        row = next((e for e in controls if e["kind"] == "status" and e.get("positions") and e.get("read")
                    and state_name(e["read"]) == state), None)
        out[state] = (keys, row)
    return out


def check_fields(curation):
    """`selects` and `open`, the fields the app reads instead of a label's text. Every key of a family carries
    `selects`: the value its press gives the family's shared state, one of the values of the read-out that reads
    that state (null: a key that selects no single value, ECAM ALL). Every cover (a control some control names as
    its `guard`) carries `open`: the value its read shows when it is open, one of its two positions."""
    in_family = set()
    for state, (keys, row) in families(curation).items():
        values = {p["value"] for p in row["positions"]} if row else None
        for e in keys:
            in_family.add(e["key"])
            if "selects" not in e:
                raise CurationError(f"key {e['key']} shares {state} with other keys but has no `selects` (the value its "
                                    f"press gives {state}; null where it gives no single one)")
            if e["selects"] is not None and values is not None and e["selects"] not in values:
                raise CurationError(f"key {e['key']} selects {e['selects']}, which {row['key']} (the read-out of {state}) "
                                    f"does not name")
    covers = guard_keys(curation)
    for e in curation["controls"].values():
        k = e["key"]
        if "selects" in e and k not in in_family:
            raise CurationError(f"control {k} has `selects` but is no key of a family (keys sharing one state)")
        if k in covers:
            values = [p["value"] for p in e.get("positions", [])]
            if len(values) != 2 or e.get("open") not in values:
                raise CurationError(f"cover {k} needs `open`, the value of the one of its two positions at which it is open")
        elif "open" in e:
            raise CurationError(f"control {k} has `open` but is no cover (no control names it as its guard)")


def ecam_page_values(curation):
    """The pages the ECAM page keys select: the `selects` values (as text) of the keys sharing INI_ECAM_ACTIVE_PAGE."""
    return {str(e["selects"]) for e in curation["controls"].values()
            if e["kind"] == "button" and e.get("state") and state_name(e["state"]) == "INI_ECAM_ACTIVE_PAGE"
            and e.get("selects") is not None}


def check_proofs(curation):
    """A control's `proof` (README.md): a known kind, the text a by-hand reader needs, the date it was measured, a
    lamp's variable, an `sd_page` naming a page one of the ECAM page keys selects (the runner presses that key first),
    and a `when` that is one of the control's own positions."""
    pages = ecam_page_values(curation)
    for e in curation["controls"].values():
        proof = e.get("proof")
        if proof is None:
            continue
        k = e["key"]
        kind = proof.get("kind")
        if kind not in PROOF_KINDS:
            raise CurationError(f"control {k}'s proof is of kind {kind!r}: the kinds are {', '.join(PROOF_KINDS)}")
        if kind in ("ewd_memo", "measured") and not str(proof.get("text", "")).strip():
            raise CurationError(f"control {k}'s {kind} proof gives no text (what showed)")
        if not re.fullmatch(r"\d{4}-\d{2}-\d{2}", str(proof.get("measured", ""))):
            raise CurationError(f"control {k}'s proof gives no date it was measured (\"measured\": \"YYYY-MM-DD\")")
        if kind == "sd_page" and str(proof.get("page")) not in pages:
            raise CurationError(f"control {k}'s sd_page proof names the page {proof.get('page')!r}, which no ECAM page key "
                                f"selects ({sorted(pages, key=int)})")
        if kind == "lamp" and not proof.get("read"):
            raise CurationError(f"control {k}'s lamp proof names no variable to read (`read`)")
        if "when" in proof and proof["when"] not in {invariant_number(p["value"]) for p in e.get("positions", [])}:
            raise CurationError(f"control {k}'s proof shows `when` {proof['when']!r}, which is none of its positions' values")


def check_override(what, over, says):
    """An override carries the aircraft's own string beside its label (`aircraft_says`; null only where the
    aircraft has none) and the reason it replaces it (`why`), one of OVERRIDE_REASONS; the reason that the
    aircraft's title names another control names its measured basis."""
    if not isinstance(over.get("why"), str) or not over["why"].strip():
        raise CurationError(f"{what}'s override gives no reason (why)")
    if "aircraft_says" not in over:
        raise CurationError(f"{what}'s override does not say what the aircraft writes (aircraft_says)")
    said = over["aircraft_says"]
    if said is None and says is not None:
        raise CurationError(f"{what}'s override says the aircraft has no string, but it writes {says!r}: put that "
                            f"beside the label (aircraft_says), or take the aircraft's")
    if said is not None and (says is None or " ".join(said.split()) != " ".join(says.split())):
        raise CurationError(f"{what}'s override says the aircraft writes {said!r}, but it writes {says!r}")
    why = over["why"]
    if not why.startswith(OVERRIDE_REASONS):
        raise CurationError(f"{what}'s override gives a reason the rules do not allow ({why!r}): it starts with one "
                            f"of {list(OVERRIDE_REASONS)}")
    if why.startswith(OTHER_CONTROL) and "measured " not in why:
        raise CurationError(f"{what}'s override says the aircraft's title names another control, but names no measured "
                            f"basis (\"...; measured <date>: ...\")")
    if why.startswith(OWNER_RULING) and not OWNER_RULING_DATED.match(why):
        raise CurationError(f"{what}'s override gives the owner's ruling, but not its date and what was ruled "
                            f"(\"{OWNER_RULING}<yyyy-mm-dd>: ...\")")


def check_curation(curation, names=None):
    """The checks that need no catalogue: unique keys, labels, panels. `names` is the aircraft's own strings
    (control_names.json unless given)."""
    names = load_control_names() if names is None else names
    controls = curation["controls"]
    keys = [e["key"] for e in controls.values()]
    dup = sorted({k for k in keys if keys.count(k) > 1})
    if dup:
        raise CurationError(f"duplicate keys: {dup}")
    name_over = curation.get("name_overrides", {})
    pos_over = curation.get("position_overrides", {})
    by_key = {e["key"]: e for e in controls.values()}
    for k in name_over:
        if k not in by_key:
            raise CurationError(f"name_overrides names {k}, which no control carries")
    for k, overridden in pos_over.items():
        if k not in by_key:
            raise CurationError(f"position_overrides names {k}, which no control carries")
        have = {p["name"] for p in by_key[k].get("positions", [])}
        for n in overridden:
            if n not in have:
                raise CurationError(f"position_overrides names position {n!r} of {k}, which the control does not have")
    for entry_id, e in controls.items():
        k = e["key"]
        if "release" in e:
            raise CurationError(f"control {k} has a release value: a push-button that toggles is pressed by ONE set of "
                                f"its press value, and a second set is a second press (README.md, 2026-11-27)")
        if "names" in e and e["names"] not in names:
            raise CurationError(f"control {k} names {e['names']!r}, which control_names.json lacks")
        if k in name_over and not name_over[k].get("label"):
            raise CurationError(f"control {k} has a name override without a label")
        pnames = [p["name"] for p in e.get("positions", [])]
        if len(set(pnames)) != len(pnames):
            raise CurationError(f"control {k} names two positions alike ({pnames}): a position's name is its key in "
                                f"the aircraft's strings")
        for n, over in pos_over.get(k, {}).items():
            if not over.get("label"):
                raise CurationError(f"control {k} position {n!r} has a position override without a label")
        title, strings = aircraft_strings(names, entry_id, e)
        if k in name_over:
            check_override(f"control {k}", name_over[k], title)
        for n, over in pos_over.get(k, {}).items():
            check_override(f"control {k} position {n!r}", over, strings.get(n))
    check_labels_apart(curation, resolve_labels(curation, names))
    check_fields(curation)
    check_proofs(curation)
    sections = curation["panel_order"]
    own = set(curation.get("own_panels", []))
    used = {(e["section"], e["panel"]) for e in controls.values()}
    for section, panels in sections.items():
        for p in panels:
            if (section, p) not in used and p not in own:
                raise CurationError(f"empty panel {section}/{p}")
    for section, panel in sorted(used):
        if panel not in sections.get(section, []):
            raise CurationError(f"a control sits in {section}/{panel}, which panel_order does not list")
    check_order(curation)


def check_order(curation):
    """Every control has a tier, and every panel but the definition's own lists each of its controls once in its
    `control_order` (section to panel to keys): tier 1, then 2, then 3 (a TIER_THREE_FIRST panel: 3, then 1, then 2),
    each guard just before its switch and in its switch's tier. An own panel is not ordered here; its controls keep the
    curation's order."""
    controls = curation["controls"]
    sections = curation["panel_order"]
    own = set(curation.get("own_panels", []))
    order = curation.get("control_order", {})
    by_key = {e["key"]: e for e in controls.values()}
    for e in controls.values():
        if isinstance(e.get("tier"), bool) or e.get("tier") not in TIERS:
            raise CurationError(f"control {e['key']} has no tier (1, 2 or 3): {e.get('tier')!r}")
    for section, panels in order.items():
        for panel in panels:
            if panel not in sections.get(section, []):
                raise CurationError(f"control_order orders {section}/{panel}, which panel_order does not list")
            if panel in own:
                raise CurationError(f"control_order orders {section}/{panel}, an own panel: the definition fills it, and "
                                    f"its controls keep the curation's order")
    for section, panels in sections.items():
        for panel in panels:
            if panel in own:
                continue
            have = [e["key"] for e in controls.values() if (e["section"], e["panel"]) == (section, panel)]
            if panel not in order.get(section, {}):
                raise CurationError(f"{section}/{panel} has no control_order")
            keys = order[section][panel]
            repeated = sorted({k for k in keys if keys.count(k) > 1})
            if repeated:
                raise CurationError(f"{', '.join(repeated)} listed more than once in {section}/{panel}'s control_order")
            for k in keys:
                if k not in have:
                    raise CurationError(f"{k} is in {section}/{panel}'s control_order but is no control of that panel")
            for k in have:
                if k not in keys:
                    raise CurationError(f"{k} sits in {section}/{panel} but is not in its control_order")
            for i, k in enumerate(keys):
                guard = by_key[k].get("guard")
                if guard is None:
                    continue
                if i == 0 or keys[i - 1] != guard:
                    raise CurationError(f"{k}'s guard {guard} is not just before it in {section}/{panel}'s control_order")
                if by_key[guard]["tier"] != by_key[k]["tier"]:
                    raise CurationError(f"{guard} is tier {by_key[guard]['tier']} but the switch it guards, {k}, is tier "
                                        f"{by_key[k]['tier']}: a guard takes its switch's tier")
            exception = TIER_THREE_FIRST.get((section, panel))
            for before, k in zip(keys, keys[1:]):
                if tier_rank(section, panel, by_key[k]["tier"]) < tier_rank(section, panel, by_key[before]["tier"]):
                    rule = (f"tier 3, then 1, then 2 (the exception: {exception})" if exception
                            else "tier 1, then 2, then 3")
                    raise CurationError(f"{k} (tier {by_key[k]['tier']}) comes after {before} (tier "
                                        f"{by_key[before]['tier']}) in {section}/{panel}'s control_order: {rule}")


def ordered_entries(curation):
    """The controls in the map's order: the sections and panels of panel_order, each panel's controls in its
    control_order (an own panel's, which the definition fills, in the curation's order). A control the order would leave
    out is refused, never dropped from the map."""
    controls = curation["controls"]
    by_key = {e["key"]: (entry_id, e) for entry_id, e in controls.items()}
    own = set(curation.get("own_panels", []))
    order = curation.get("control_order", {})
    out = []
    for section, panels in curation["panel_order"].items():
        for panel in panels:
            if panel in own:
                out += [(i, e) for i, e in controls.items() if (e["section"], e["panel"]) == (section, panel)]
            else:
                out += [by_key[k] for k in order.get(section, {}).get(panel, []) if k in by_key]
    placed = [e["key"] for _, e in out]
    lost = [e["key"] for e in controls.values() if e["key"] not in placed]
    if lost or len(placed) != len(set(placed)):
        raise CurationError(f"the panels' order leaves out or repeats controls ({', '.join(lost) or 'a repeat'}): every "
                            f"control is in its panel's control_order once")
    return out


def build_controls(curation, names=None):
    labels = resolve_labels(curation, names)
    out = []
    for entry_id, e in ordered_entries(curation):
        k = e["key"]
        label, plabels = labels[k]
        c = {"key": k, "section": e["section"], "panel": e["panel"], "label": label,
             "kind": e["kind"], "event": control_event(entry_id, e), "mode": e["mode"]}
        if "read" in e:
            c["read"] = e["read"]
        if e.get("positions"):
            c["positions"] = [{"value": p["value"], "input": p["input"], "label": plabels[p["name"]],
                               "proven": p["proven"]}
                              for p in e["positions"]]
        for x, v in e.items():
            if x not in STRUCTURAL:
                c[x] = v
        for x in EMITTED_LAST:
            if x in e:
                c[x] = e[x]
        out.append(c)
    return out


def invariant_number(v):
    """A number as text, the same on every PC: no culture, no trailing .0 on a whole number."""
    return str(int(v)) if float(v).is_integer() else repr(float(v))


def build_unproven(curation, names=None):
    """The offered positions whose names no indication has proven, one line each: key, value, label."""
    labels = resolve_labels(curation, names)
    rows = []
    for e in curation["controls"].values():
        for p in e.get("positions", []):
            if not p["proven"]:
                rows.append((e["key"], p["value"], labels[e["key"]][1][p["name"]]))
    rows.sort(key=lambda r: (r[0], r[1]))
    head = ("# Positions the map offers whose names no indication has proven yet (generated from curation.json by "
            "generate_a330_map.py; do not edit): key<TAB>value<TAB>label\n")
    return head + "".join(f"{k}\t{invariant_number(v)}\t{lab}\n" for k, v, lab in rows)


def build_pairings(curation, names=None):
    """The positions whose label the aircraft's own string for that position does not say (a position override whose
    `why` ends LISTED_FOR_THE_SWEEP), one line each: key, value, label, proven or unproven, the aircraft's string."""
    labels = resolve_labels(curation, names)
    rows = []
    for e in curation["controls"].values():
        for p in e.get("positions", []):
            over = curation.get("position_overrides", {}).get(e["key"], {}).get(p["name"])
            if over and over["why"].endswith(LISTED_FOR_THE_SWEEP):
                rows.append((e["key"], p["value"], labels[e["key"]][1][p["name"]],
                             "proven" if p["proven"] else "unproven", over["aircraft_says"]))
    rows.sort(key=lambda r: (r[0], r[1]))
    head = ("# Positions whose label the aircraft's own string for that position does not say, kept and listed for a look "
            "in the sim (generated from curation.json by generate_a330_map.py; do not edit): "
            "key<TAB>value<TAB>label<TAB>proven or unproven<TAB>the aircraft's string\n")
    return head + "".join(f"{k}\t{invariant_number(v)}\t{lab}\t{proven}\t{says}\n" for k, v, lab, proven, says in rows)


def build_doc(curation, names=None):
    sections = [{"name": n, "panels": p} for n, p in curation["panel_order"].items()]
    return {"version": 1, "sections": sections, "controls": build_controls(curation, names)}


def main():
    curation = load_curation()
    names = load_control_names()
    check_curation(curation, names)
    check_keys(curation, load_keys())
    check_catalogue(curation, load_catalogue(CATALOGUE)[1])
    doc = build_doc(curation, names)
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    with open(UNPROVEN, "w", encoding="utf-8", newline="\n") as f:
        f.write(build_unproven(curation, names))
    with open(PAIRINGS, "w", encoding="utf-8", newline="\n") as f:
        f.write(build_pairings(curation, names))
    print(f"wrote {len(doc['controls'])} controls to {os.path.normpath(OUT)}")


if __name__ == "__main__":
    try:
        main()
    except CurationError as ex:
        raise SystemExit(f"curation error: {ex}")
