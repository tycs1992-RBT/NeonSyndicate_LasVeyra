#!/usr/bin/env python3
"""Look Revamp: what this branch may change, and proof that everything else kept its original bytes.

The older checks freeze whole folders byte by byte, so any new drawing code fails them. On feature/look-revamp the owner
opened the drawing files, the renderer settings and the packages (order of 2026-12-22, decisions B, C and D). This check
takes over from them: every older file that differs must be listed in look_revamp_owners.json with its reason, nothing may
be deleted, new files may only appear in the listed places, and saves, quests, story, input, city layout, licenses, Game.cs
and GameRoot.cs must be byte for byte what they were.

usage: python tools/check_look_revamp.py [--report file.json]
"""
import argparse
import fnmatch
import json
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
DATA = json.loads((ROOT / "tools/look_revamp_owners.json").read_text(encoding="utf-8"))
BASE = DATA["base"]


def git(*words):
    run = subprocess.run(["git", *words], cwd=ROOT, capture_output=True, check=True)
    return run.stdout.decode("utf-8", "replace")


def match(path, patterns):
    return any(fnmatch.fnmatchcase(path, p) for p in patterns)


# What the player reads in a quest or event file. Ids, places, numbers, order and keys of an older file stay as they were
# (owner order 2026-12-23, Run 3, part 6: change what the player sees and hears only).
SHOWN = {"Message", "Text", "Objective", "Done", "Floor"}


def only_words(path, head):
    """True when an older quest or event file differs from the base in shown words alone."""
    if not path.endswith(".json") or ("/Resources/Quests/" not in path and "/Resources/Events/" not in path):
        return False

    def same(a, b, key):
        if type(a) is not type(b):
            return False
        if isinstance(a, dict):
            return list(a) == list(b) and all(same(a[k], b[k], k) for k in a)
        if isinstance(a, list):
            return len(a) == len(b) and all(same(x, y, key) for x, y in zip(a, b))
        return a == b or (isinstance(a, str) and key in SHOWN)

    old, new = (json.loads(git("show", at + ":" + path).lstrip("\ufeff")) for at in (BASE, head))
    return same(old, new, "")


def main():
    ask = argparse.ArgumentParser()
    ask.add_argument("--report")
    ask.add_argument("--head", default="HEAD")
    args = ask.parse_args()
    checks = []

    def check(name, bad):
        checks.append({"name": name, "passed": not bad, "detail": sorted(bad)[:20]})

    changed, added, deleted = [], [], []
    for line in git("diff", "--name-status", "--no-renames", BASE, args.head).splitlines():
        kind, path = line.split("\t", 1)
        (added if kind == "A" else deleted if kind == "D" else changed).append(path)
    allowed = {path: reason for group in DATA["may_change"] for path in group["files"] for reason in [group["reason"]]}

    check("No file of the original game was deleted", deleted)
    check("Every changed older file is on the owner's list", [p for p in changed if p not in allowed])
    check("The list names no file that is unchanged", [p for p in allowed if p not in changed])
    check("New files only in the places of the new look", [p for p in added if not match(p, DATA["new_in"])])
    check("Saves, quests, story, input, layout, licenses, Game.cs and GameRoot.cs kept their bytes (older quests: only shown words)",
          [p for p in changed + deleted if match(p, DATA["must_stay"]) and not (p in changed and only_words(p, args.head))])

    text = [p for p in changed + added if p.endswith((".cs", ".py", ".md", ".txt", ".shader", ".hlsl", ".json"))]
    dashes, writes = [], []
    for path in text:
        body = git("show", args.head + ":" + path)
        if path in added and any(ord(c) > 127 for c in body):
            dashes.append(path)
        if path in added and path.endswith(".cs") and "/Core/Look/" in path and re.search(r"SaveSystem\.|PlayerPrefs\.", body):
            writes.append(path)
    check("New text is plain ASCII (no long dashes)", dashes)
    check("The new look never touches saves or settings", writes)

    passed = sum(c["passed"] for c in checks)
    result = {"passed": passed, "total": len(checks), "changed_older_files": len(changed), "new_files": len(added),
              "failed": [c for c in checks if not c["passed"]]}
    print(json.dumps(result, indent=1))
    if args.report:
        out = pathlib.Path(args.report)
        out.parent.mkdir(parents=True, exist_ok=True)
        out.write_text(json.dumps({"checks": checks, **result}, indent=1), encoding="utf-8")
    return 0 if passed == len(checks) else 1


if __name__ == "__main__":
    sys.exit(main())
