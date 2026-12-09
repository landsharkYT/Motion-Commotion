#!/usr/bin/env python3
"""Run the browser suite and each focused interaction suite against one Web build."""
import json
import os
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parent.parent
RESULTS = ROOT / "docs/verification/results"
SUITES = [
    ("full", None, "web-results.json"),
    ("direction", "MOTION_DIRECTION_ONLY", "direction-web-results.json"),
    ("goals", "MOTION_GOAL_ONLY", "goal-web-results.json"),
    ("rearrangement", "MOTION_REARRANGEMENT_ONLY", "rearrangement-web-results.json"),
    ("controls", "MOTION_MENU_REFERENCE_ONLY", "menu-reference-results.json"),
]


if __name__ == "__main__":
    logs = ROOT / "Logs"
    logs.mkdir(exist_ok=True)
    summary = []
    for name, flag, filename in SUITES:
        env = os.environ.copy()
        for _, key, _ in SUITES:
            if key:
                env.pop(key, None)
        if flag:
            env[flag] = "1"
        with (logs / f"web-{name}.log").open("w") as log:
            subprocess.run(["npm", "--prefix", "Tools", "run", "verify:web"], cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT, check=True, timeout=600)
        result = json.loads((RESULTS / filename).read_text())
        assert result["passed"] and not result["errors"], result
        summary.append({"suite": name, "checks": len(result["checks"]), "passed": True})
        print(f"{name}: {len(result['checks'])} checks passed", flush=True)
    (RESULTS / "all-web-results.json").write_text(json.dumps({"passed": True, "suites": summary, "checks": sum(row["checks"] for row in summary), "buildJobId": os.environ.get("MOTION_WEB_BUILD_JOB_ID")}, indent=2) + "\n")
