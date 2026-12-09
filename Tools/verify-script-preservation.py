#!/usr/bin/env python3
"""Check baseline authored YAML values after the script field-name migration.

Unity tests separately validate live object references and scene overrides. This
check compares exact serialized values and ordering within each baseline object,
allowing added components/fields and the explicitly retired unused fields.
"""
import json
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parent.parent
BASELINE = "3d37337"
RESULTS = ROOT / "docs/verification/results"


def normalize(line, aliases):
    match = re.match(r"(\s*(?:- )?)(\w+): (.*)$", line)
    if match:
        indent, key, value = match.groups()
        if key in {"CommandColor", "BaseColor"}:
            return None
        if key == "propertyPath":
            first, *rest = value.split(".")
            value = ".".join([aliases.get(first, first), *rest])
        return indent + aliases.get(key, key) + ": " + value
    # Mapping keys with nested values have no trailing space.
    match = re.match(r"(\s*(?:- )?)(\w+):$", line)
    if match:
        indent, key = match.groups()
        return indent + aliases.get(key, key) + ":"
    return line


def documents(text, aliases):
    result = {}
    for part in re.split(r"(?m)^--- !u!", text)[1:]:
        header, _, body = part.partition("\n")
        identity = header.split("&", 1)[1].split()[0]
        lines = [value for line in body.splitlines()
                 if (value := normalize(line, aliases)) is not None]
        if "MotionCommotion.PaletteDefinition" in body:
            lines = [line for line in lines if not re.match(r"  label:", line)]
        result[identity] = lines
    return result


def verify():
    aliases = {"UI": "ui", "uI": "ui"}
    for source in (ROOT / "Assets/Scripts/Runtime").rglob("*.cs"):
        for old, new in re.findall(r'FormerlySerializedAs\("(\w+)"\)\](?:\s*\[[^\]]*\])*\s*private\s+[\w<>\[\]]+\s+(\w+)', source.read_text()):
            aliases[old] = aliases.get(new, new)
    tracked = subprocess.check_output(["git", "ls-tree", "-r", "--name-only", BASELINE, "Assets"],
                                      cwd=ROOT, text=True).splitlines()
    checked, objects, unchanged = 0, 0, 0
    for name in tracked:
        if Path(name).suffix not in {".asset", ".prefab", ".unity"}:
            continue
        before = subprocess.check_output(["git", "show", BASELINE + ":" + name], cwd=ROOT)
        current = ROOT / name
        assert current.exists(), "Missing authored asset: " + name
        after = current.read_bytes()
        if before == after:
            checked += 1
            unchanged += 1
            continue
        old = documents(before.decode(), aliases)
        new = documents(after.decode(), aliases)
        assert old, "Changed non-YAML asset requires manual review: " + name
        for identity, lines in old.items():
            assert identity in new, f"Lost object {identity} in {name}"
            remaining = iter(new[identity])
            for line in lines:
                assert any(candidate == line for candidate in remaining), f"Changed value/order in {name}, object {identity}: {line}"
            objects += 1
        checked += 1
    return {"passed": True, "baseline": BASELINE, "authoredAssetsChecked": checked,
            "byteIdenticalAssets": unchanged, "migratedObjectsChecked": objects,
            "allowedRetiredFields": ["CommandColor", "BaseColor", "PaletteDefinition.Label"]}


if __name__ == "__main__":
    result = verify()
    (RESULTS / "script-preservation-results.json").write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps(result, indent=2))
