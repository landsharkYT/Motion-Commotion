#!/usr/bin/env python3
"""Verify the approved script ownership and preserved asset identities."""
import json
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parent.parent
SCRIPTS = ROOT / "Assets/Scripts"
UI = SCRIPTS / "Runtime/UI"
RESULTS = ROOT / "docs/verification/results"


def verify():
    inventory = json.loads((RESULTS / "script-cleanup-identities.json").read_text())
    preserved = 0
    removed_guids = set()
    for entry in inventory["scripts"]:
        if entry["new"] is None:
            assert not (ROOT / entry["old"]).exists(), entry["old"]
            removed_guids.add(entry["guid"])
            continue
        target = ROOT / entry["new"]
        assert target.exists(), target
        assert re.search(r"^guid: " + entry["guid"] + r"$",
                         Path(str(target) + ".meta").read_text(), re.M), target
        preserved += 1

    component_bases = {"MonoBehaviour", "Image", "MaskableGraphic", "LayoutGroup", "InputField"}
    for path in SCRIPTS.rglob("*.cs"):
        code = path.read_text()
        for name, base in re.findall(r"\bclass\s+(\w+)\s*:\s*(\w+)", code):
            if base in component_bases:
                assert path.stem == name, f"Component {name} hidden in {path}"

    for path in (ROOT / "Assets").rglob("*"):
        if not path.is_file() or path.suffix == ".meta":
            continue
        try:
            code = path.read_text()
        except UnicodeDecodeError:
            continue
        for guid in re.findall(r"guid: ([0-9a-f]{32})", code):
            assert guid not in removed_guids, f"Reference to retired script in {path}"

    coordinator = (UI / "Workspace/BlockWorkspace.cs").read_text()
    gesture = (UI / "Workspace/WorkspaceDragDrop.cs").read_text()
    presentation = "\n".join(path.read_text() for path in (UI / "Workspace").glob("BlockPresentation*.cs"))
    assert "partial class BlockWorkspace" not in coordinator
    assert "dragCandidate" not in coordinator and "widthBindings" not in coordinator
    assert "widthBindings" not in gesture and "new GameObject" not in gesture
    assert "ProgramEditing.InitializeAttachments" not in presentation
    assert not re.search(r"ProgramEditing\.(?:Move|Remove|Unlink|AttachDirection|AttachEquation)\(", presentation + gesture)
    assert not re.search(r"session\.Program\.Commands\.(?:Add|Insert|Remove|Clear)", presentation + gesture)
    assert not re.search(r"AddComponent<(?:ProgramDrop|PaletteDrop)>", coordinator + presentation)
    assert "new GameObject" not in (UI / "Shared/UiFactory.cs").read_text()
    assert "Application.isPlaying" not in (UI / "Shared/UiFactory.cs").read_text()
    for name in ["SceneHierarchyMigration", "UIAuthoringMigration", "ScenePrefabExtraction", "StaticUIAuthoring", "ScriptCleanupAuthoring"]:
        assert not (SCRIPTS / "Editor" / (name + ".cs")).exists(), name
    for name in ["Workspace", "EquationEditor", "Screens", "Shared"]:
        assert (UI / name).is_dir(), name
    assert not list(UI.glob("*.cs")), "UI scripts must live in their feature folders"

    # Core was reformatted only. Preserve strings and all non-comment code tokens.
    pattern = r'//[^\n]*|/\*[\s\S]*?\*/|"(?:\\.|[^"\\])*"|\S'
    def tokens(code):
        return [token for token in re.findall(pattern, code) if not token.startswith(("//", "/*"))]
    core_files = list((SCRIPTS / "Core").glob("*.cs"))
    for path in core_files:
        before = subprocess.check_output(["git", "show", inventory["baseline"] + ":" + str(path.relative_to(ROOT))],
                                         cwd=ROOT, text=True)
        assert tokens(before) == tokens(path.read_text()), f"Core behavior changed: {path}"
    return {"passed": True, "baseline": inventory["baseline"],
            "preservedScriptGuids": preserved, "retiredScriptGuids": len(removed_guids),
            "unchangedCoreTokenSequences": len(core_files),
            "assemblyCount": len(list(SCRIPTS.rglob("*.asmdef")))}


if __name__ == "__main__":
    result = verify()
    (RESULTS / "script-structure-results.json").write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps(result, indent=2))
