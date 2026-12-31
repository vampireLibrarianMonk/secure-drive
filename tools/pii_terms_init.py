#!/usr/bin/env python3
"""Build and update the git-ignored owner-terms file (.pii/terms.local.json).

Values are stored only as salted SHA-256 hashes. This tool never prints a value,
never deletes anything, and never touches git.

  add     --type T [--mode M] [--value V]   one term (prompts hidden if no --value)
  import  FILE.json                         [{"value":..,"type":..,"mode":..?}, ...]
                                            FILE is plain text: delete it yourself afterwards
  allow   ID [ID ...]                       approve false-positive finding ids
  list                                      counts per type/mode, hash prefixes only

Types: name, address, account-last4, plate, serial, token, ssn.
Default mode: name/plate/serial/token/ssn -> exact; address -> ngram;
account-last4 -> context.
"""
from __future__ import annotations

import argparse
import getpass
import json
import os
import secrets
import subprocess  # nosec B404 - runs git only
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from pii_scan import norm_runs, term_hash  # noqa: E402

TYPES = ("name", "address", "account-last4", "plate", "serial", "token", "ssn")
MODES = ("exact", "ngram", "context")
DEFAULT_MODE = {"address": "ngram", "account-last4": "context"}


def pii_dir() -> Path:
    if os.environ.get("PII_DIR"):
        return Path(os.environ["PII_DIR"])
    root = subprocess.run(  # noqa: S603  # nosec B603
        ["git", "rev-parse", "--show-toplevel"],  # noqa: S607  # nosec B607
        capture_output=True, text=True, check=True).stdout.strip()
    return Path(root) / ".pii"


def load(path: Path) -> dict:
    if path.exists():
        return json.loads(path.read_text(encoding="utf-8-sig"))
    return {"version": 1, "salt": secrets.token_hex(16), "terms": []}


def save(path: Path, data: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=1), encoding="utf-8")


def add_term(data: dict, value: str, ttype: str, mode: str | None = None) -> int:
    """Add hashed entries for one value; returns how many were new."""
    mode = mode or DEFAULT_MODE.get(ttype, "exact")
    runs = norm_runs(value)
    if not runs:
        raise ValueError("value has no letters or digits")
    if mode == "ngram":
        keys = [(" ".join(runs), len(runs))]
    elif mode == "context":
        keys = [("".join(runs), 1)]
    else:
        keys = [("".join(runs), len(runs))]
        if len(runs) > 1:
            keys.append(("".join(runs), 1))
    have = {(t["h"], t.get("n", 1)) for t in data["terms"]}
    added = 0
    for norm, n in keys:
        h = term_hash(data["salt"], norm)
        if (h, n) not in have:
            data["terms"].append({"h": h, "type": ttype, "mode": mode, "n": n})
            added += 1
    return added


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    p = sub.add_parser("add")
    p.add_argument("--type", required=True, choices=TYPES)
    p.add_argument("--mode", choices=MODES)
    p.add_argument("--value")
    p = sub.add_parser("import")
    p.add_argument("file")
    p = sub.add_parser("allow")
    p.add_argument("ids", nargs="+")
    sub.add_parser("list")
    args = ap.parse_args(argv)

    d = pii_dir()
    terms_file, allow_file = d / "terms.local.json", d / "allowlist.local.json"
    if args.cmd == "allow":
        data = json.loads(allow_file.read_text(encoding="utf-8-sig")) if allow_file.exists() else {"ids": []}
        data["ids"] = sorted(set(data["ids"]) | set(args.ids))
        save(allow_file, data)
        print(f"allowlist now has {len(data['ids'])} id(s)")
        return 0
    data = load(terms_file)
    if args.cmd == "list":
        counts: dict[str, int] = {}
        for t in data["terms"]:
            key = f"{t['type']}/{t['mode']}"
            counts[key] = counts.get(key, 0) + 1
        print(f"{len(data['terms'])} hashed entries in {terms_file}")
        for k, v in sorted(counts.items()):
            print(f"  {k}: {v}")
        return 0
    if args.cmd == "add":
        value = args.value if args.value is not None else getpass.getpass("value (hidden): ")
        items = [{"value": value, "type": args.type, "mode": args.mode}]
    else:
        items = json.loads(Path(args.file).read_text(encoding="utf-8-sig"))
    added = 0
    for it in items:
        if it["type"] not in TYPES:
            raise SystemExit(f"unknown type {it['type']!r}")
        added += add_term(data, it["value"], it["type"], it.get("mode"))
    save(terms_file, data)
    print(f"added {added} hashed entries; {len(data['terms'])} total. Plain-text input (if any) is NOT deleted.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
