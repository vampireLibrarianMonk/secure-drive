#!/usr/bin/env python3
"""PII scanner for git commits (stdlib only; see docs/PII-SCANNING.md).

Modes (exactly one):
  --staged            added lines + file names of the staged diff   (pre-commit)
  --commit-msg FILE   a commit message file                         (commit-msg)
  --pre-push          the range being pushed, incl. messages        (pre-push)
  --range A..B        an explicit rev range (use with --report)
  --history           every commit reachable from any ref           (report only)

Detection:
  * generic detectors (SSN, card+Luhn, personal email, US phone, Amazon order,
    VIN, Tekmetric URL token, AWS key, routing+account pair);
  * owner terms from the git-ignored .pii/terms.local.json, stored only as salted
    SHA-256 hashes (see tools/pii_terms_init.py).

Output is masked: type, file, line and an excerpt with every finding replaced.
Plain-text owner values never appear in output. Exit 1 when anything is found.
"""
from __future__ import annotations

import argparse
import fnmatch
import hashlib
import json
import os
import re
import subprocess  # nosec B404 - runs git only
import sys
from dataclasses import dataclass, field
from pathlib import Path

ZERO_SHA = "0" * 40
SENSITIVE_BINARY_EXT = {".pdf", ".jpg", ".jpeg", ".png", ".enc", ".db", ".sqlite"}
MAX_NGRAM = 6


# --------------------------------------------------------------------------- helpers
def git(args: list[str], cwd: str | None = None, check: bool = True) -> str:
    proc = subprocess.run(  # noqa: S603  # nosec B603 - fixed git argv, no shell
        ["git", "-c", "core.quotepath=off", *args],  # noqa: S607  # nosec B607
        cwd=cwd, capture_output=True, check=False,
    )
    if check and proc.returncode != 0:
        raise RuntimeError(f"git {' '.join(args[:2])} failed: {proc.stderr.decode('utf-8', 'replace').strip()}")
    return proc.stdout.decode("utf-8", "replace")


def repo_root() -> str:
    return git(["rev-parse", "--show-toplevel"]).strip()


def term_hash(salt: str, normalized: str) -> str:
    return hashlib.sha256(f"{salt}:{normalized}".encode()).hexdigest()


def finding_id(salt: str, ftype: str, path: str, line_text: str) -> str:
    return hashlib.sha256(f"{salt}|{ftype}|{path}|{line_text.strip()}".encode()).hexdigest()[:16]


def luhn_ok(digits: str) -> bool:
    total = 0
    for i, ch in enumerate(reversed(digits)):
        d = int(ch)
        if i % 2:
            d *= 2
            if d > 9:
                d -= 9
        total += d
    return total % 10 == 0


def aba_ok(digits: str) -> bool:
    if len(digits) != 9:
        return False
    w = (3, 7, 1, 3, 7, 1, 3, 7, 1)
    return sum(int(c) * k for c, k in zip(digits, w, strict=True)) % 10 == 0


def vin_ok(vin: str) -> bool:
    values = {**{str(i): i for i in range(10)}}
    for letters, nums in (("ABCDEFGH", range(1, 9)), ("JKLMN", range(1, 6)), ("P", [7]),
                          ("R", [9]), ("STUVWXYZ", range(2, 10))):
        for ch, n in zip(letters, nums, strict=False):
            values[ch] = n
    weights = (8, 7, 6, 5, 4, 3, 2, 10, 0, 9, 8, 7, 6, 5, 4, 3, 2)
    try:
        total = sum(values[c] * w for c, w in zip(vin, weights, strict=True))
    except KeyError:
        return False
    check = "X" if total % 11 == 10 else str(total % 11)
    return vin[8] == check


@dataclass
class Finding:
    ftype: str
    detector: str
    path: str
    line: int
    span: tuple[int, int]
    line_text: str
    commit: str = ""
    excerpt: str = ""
    fid: str = ""
    extra: dict = field(default_factory=dict)


# --------------------------------------------------------------------------- config
@dataclass
class Config:
    salt: str = ""
    terms: dict = field(default_factory=dict)       # hash -> {"type","mode"}
    ngram_sizes: dict = field(default_factory=lambda: {"exact": set(), "ngram": set()})
    local_allow: set = field(default_factory=set)   # finding ids
    allow_values: dict = field(default_factory=dict)  # type -> set of normalized values
    allow_paths: list = field(default_factory=list)   # globs: skip scanning content
    fixture_paths: list = field(default_factory=list)  # globs: binaries allowed
    context_words: re.Pattern = re.compile(
        r"(card|account|acct|ending|last[\s_-]?4|last[\s_-]?four|\bx\b|\*|\u2022)", re.I)


def _load_json(path: Path) -> dict:
    try:
        return json.loads(path.read_text(encoding="utf-8-sig"))
    except FileNotFoundError:
        return {}


def load_config(root: str, terms_path: str | None = None, allow_path: str | None = None) -> Config:
    cfg = Config()
    pii_dir = Path(os.environ.get("PII_DIR") or Path(root) / ".pii")
    data = _load_json(Path(terms_path) if terms_path else pii_dir / "terms.local.json")
    cfg.salt = data.get("salt", "")
    for t in data.get("terms", []):
        cfg.terms[t["h"]] = {"type": t["type"], "mode": t["mode"]}
        kind = "ngram" if t["mode"] == "ngram" else "exact"
        if t["mode"] != "context":
            cfg.ngram_sizes[kind].add(int(t.get("n", 1)))
    local = _load_json(Path(allow_path) if allow_path else pii_dir / "allowlist.local.json")
    cfg.local_allow = set(local.get("ids", []))
    shared = _load_json(Path(root) / ".pii-allowlist.json")
    for item in shared.get("values", []):
        cfg.allow_values.setdefault(item["type"], set()).add(item["value"].lower())
    cfg.allow_paths = shared.get("skip_content_paths", [])
    cfg.fixture_paths = shared.get("binary_fixture_paths", [])
    return cfg


# --------------------------------------------------------------------------- detectors
SSN_DASH = re.compile(r"(?<![\d-])(\d{3})-(\d{2})-(\d{4})(?![\d-])")
SSN_PLAIN = re.compile(r"(?<!\d)\d{9}(?!\d)")
SSN_WORDS = re.compile(r"\b(ssn|social|soc[\s_-]?sec)", re.I)
CARD = re.compile(r"(?<![\d-])(?:\d[ -]?){12,18}\d(?![\d-])")
CARD_GROUPED = re.compile(r"\d{4}([ -])\d{4}\1\d{4}\1\d{1,7}|\d{4}([ -])\d{6}\2\d{5}")
CARD_PREFIX = re.compile(r"^(4|5[1-5]|2[2-7]|3[047]|35|6011|65|62|36|38)")
PERSONAL_DOMAINS = (r"gmail\.com|googlemail\.com|yahoo\.[a-z.]+|hotmail\.[a-z.]+|outlook\.[a-z.]+|"
                    r"live\.com|msn\.com|icloud\.com|me\.com|mac\.com|aol\.com|proton\.me|"
                    r"protonmail\.com|comcast\.net|verizon\.net|att\.net")
EMAIL = re.compile(rf"(?<![\w.+-])[A-Za-z0-9._%+-]+@(?:{PERSONAL_DOMAINS})(?![\w-])", re.I)
PHONE = re.compile(r"(?<![\w.-])(?:\+?1[\s.-]?)?(?:\(\d{3}\)\s?|\d{3}[\s.-])\d{3}[\s.-]\d{4}(?![\w-])")
AMAZON = re.compile(r"(?<![\d-])\d{3}-\d{7}-\d{7}(?![\d-])")
VIN = re.compile(r"(?<![A-Za-z0-9])[A-HJ-NPR-Z0-9]{17}(?![A-Za-z0-9])")
TEKMETRIC = re.compile(r"https?://[\w.-]*tekmetric[\w.-]*/\S*?[A-Za-z0-9_-]{16,}", re.I)
AWS_KEY = re.compile(r"(?<![A-Z0-9])(?:AKIA|ASIA)[0-9A-Z]{16}(?![A-Z0-9])")
ROUTING_WORDS = re.compile(r"\b(routing|aba)\b", re.I)
ACCOUNT_WORDS = re.compile(r"\b(account|acct)\b", re.I)
DIGITS = re.compile(r"(?<![\d-])\d{6,17}(?![\d-])")


def detect_generic(line: str, cfg: Config) -> list[tuple[str, str, tuple[int, int]]]:
    out: list[tuple[str, str, tuple[int, int]]] = []

    def add(ftype: str, det: str, m: re.Match) -> None:
        if m.group(0).lower() in cfg.allow_values.get(ftype, ()):
            return
        out.append((ftype, det, m.span()))

    for m in SSN_DASH.finditer(line):
        a, g, s = m.groups()
        if a not in ("000", "666") and not a.startswith("9") and g != "00" and s != "0000":
            add("ssn", "ssn-format", m)
    if SSN_WORDS.search(line):
        for m in SSN_PLAIN.finditer(line):
            if not m.group(0).startswith(("000", "666", "9")):
                add("ssn", "ssn-nodash-near-keyword", m)
    for m in CARD.finditer(line):
        digits = re.sub(r"[ -]", "", m.group(0))
        if re.search(r"[ -]", m.group(0)) and not CARD_GROUPED.fullmatch(m.group(0)):
            continue  # e.g. SVG path data: separators must follow card grouping
        if 13 <= len(digits) <= 19 and CARD_PREFIX.match(digits) and luhn_ok(digits):
            if digits not in cfg.allow_values.get("card", ()) and m.group(0).lower() not in cfg.allow_values.get("card", ()):
                out.append(("card", "card-luhn", m.span()))
    for m in EMAIL.finditer(line):
        add("email", "personal-email", m)
    for m in PHONE.finditer(line):
        digits = re.sub(r"\D", "", m.group(0))[-10:]
        if digits[3:6] == "555" and digits[6:8] == "01":
            continue  # reserved fictional range
        if digits[0] in "01" or len(set(digits)) <= 2:
            continue
        add("phone", "us-phone", m)
    for m in AMAZON.finditer(line):
        add("amazon-order", "amazon-order", m)
    for m in VIN.finditer(line):
        v = m.group(0)
        if v.isalpha() or v.isdigit():
            continue
        if vin_ok(v) or re.search(r"\bvin\b", line, re.I) and sum(c.isdigit() for c in v) >= 4:
            add("vin", "vin", m)
    for m in TEKMETRIC.finditer(line):
        add("token", "tekmetric-url", m)
    for m in AWS_KEY.finditer(line):
        if not m.group(0).endswith("EXAMPLE"):
            add("aws-key", "aws-access-key", m)
    if ROUTING_WORDS.search(line) and ACCOUNT_WORDS.search(line):
        nums = list(DIGITS.finditer(line))
        routing = [m for m in nums if aba_ok(m.group(0))]
        if routing and len(nums) >= 2:
            for m in nums:
                out.append(("bank-account", "routing-account-pair", m.span()))
    return out


_WORD = re.compile(r"[A-Za-z0-9]+(?:['\u2019]s(?![A-Za-z0-9]))?")
_GAP = re.compile(r"[\W_]{0,3}")


def norm_runs(value: str) -> list[str]:
    """Normalized word runs: lower-case, punctuation dropped, possessive 's folded away.

    Terms (pii_terms_init) and scanned text both go through this, so "Mr. X's Y, LLC" and
    "mr x y llc" normalize alike.
    """
    return [t[0] for t in tokenize(value)]


def tokenize(line: str, possessive: bool = True) -> list[tuple[str, int, int]]:
    out = []
    for m in _WORD.finditer(line) if possessive else re.finditer(r"[A-Za-z0-9]+", line):
        w = re.sub(r"['\u2019]s$", "", m.group(0), flags=re.I) if possessive else m.group(0)
        out.append((w.lower(), m.start(), m.end()))
    return out


def detect_terms(line: str, cfg: Config) -> list[tuple[str, str, tuple[int, int]]]:
    if not cfg.terms:
        return []
    out: list[tuple[str, str, tuple[int, int]]] = []
    # Two token streams: possessives folded (current normalization) and raw (legacy hashes).
    for toks in (tokenize(line), tokenize(line, possessive=False)):
        for kind, joiner in (("exact", ""), ("ngram", " ")):
            for n in sorted(cfg.ngram_sizes[kind]):
                for i in range(len(toks) - n + 1):
                    win = toks[i:i + n]
                    # adjacent tokens only: at most 3 punctuation/space chars between them
                    if any(not _GAP.fullmatch(line[win[k][2]:win[k + 1][1]]) for k in range(n - 1)):
                        continue
                    term = cfg.terms.get(term_hash(cfg.salt, joiner.join(t[0] for t in win)))
                    if term and term["mode"] != "context" and (term["mode"] == "ngram") == (kind == "ngram"):
                        hit = (term["type"], f"term-{term['mode']}", (win[0][1], win[-1][2]))
                        if hit not in out:
                            out.append(hit)
    if any(t["mode"] == "context" for t in cfg.terms.values()):
        for m in re.finditer(r"(?<!\d)\d{4,6}(?!\d)", line):
            term = cfg.terms.get(term_hash(cfg.salt, m.group(0)))
            if not term or term["mode"] != "context":
                continue
            before = line[max(0, m.start() - 30):m.start()]
            attached = m.start() > 0 and line[m.start() - 1] in "-xX*\u2022"
            if attached or cfg.context_words.search(before):
                out.append((term["type"], "term-context", m.span()))
    return out


def mask_excerpt(line: str, spans: list[tuple[int, int]], around: tuple[int, int]) -> str:
    chars = line
    for s, e in sorted(spans, reverse=True):
        chars = chars[:s] + "[#]" + chars[e:]
    shift = sum(3 - (e - s) for s, e in spans if e <= around[0])
    start = max(0, around[0] + shift - 25)
    text = chars[start:start + 70].strip()
    return text.replace("\t", " ")


def scan_line(line: str, cfg: Config, path: str, lineno: int, commit: str = "", shown: str = "") -> list[Finding]:
    hits = detect_generic(line, cfg) + detect_terms(line, cfg)
    if not hits:
        return []
    spans = [h[2] for h in hits]
    findings = []
    seen = set()
    for ftype, det, span in hits:
        if (ftype, span) in seen or (ftype, 'line') in seen:
            continue
        seen.add((ftype, span))
        seen.add((ftype, 'line'))
        fid = finding_id(cfg.salt, ftype, path, line)
        if fid in cfg.local_allow:
            continue
        findings.append(Finding(ftype, det, shown or path, lineno, span, line, commit,
                                mask_excerpt(line, spans, span), fid))
    return findings


def scan_text(text: str, cfg: Config, path: str, commit: str = "", first_line: int = 1) -> list[Finding]:
    out: list[Finding] = []
    for i, line in enumerate(text.splitlines(), first_line):
        out.extend(scan_line(line, cfg, path, i, commit))
    return out


def scan_filename(path: str, cfg: Config, commit: str = "") -> list[Finding]:
    found = scan_line(path, cfg, path, 0, commit)
    for f in found:
        f.detector += "(filename)"
        f.path = f.excerpt  # masked: the real name is itself the sensitive value
    return found


def shown_path(path: str, cfg: Config) -> str:
    """The path as it may be printed: masked when the name itself holds a finding."""
    found = scan_line(path, cfg, path, 0)
    return found[0].excerpt if found else path


# --------------------------------------------------------------------------- git input
def parse_diff(diff: str) -> dict[str, list[tuple[int, str]]]:
    """Added lines per path from a -U0 unified diff."""
    files: dict[str, list[tuple[int, str]]] = {}
    path, lineno = None, 0
    for raw in diff.splitlines():
        if raw.startswith("+++ "):
            p = raw[4:]
            path = None if p == "/dev/null" else p[2:] if p.startswith("b/") else p
        elif raw.startswith("@@"):
            m = re.search(r"\+(\d+)", raw)
            lineno = int(m.group(1)) if m else 0
        elif path and raw.startswith("+") and not raw.startswith("+++"):
            files.setdefault(path, []).append((lineno, raw[1:]))
            lineno += 1
    return files


def glob_match(path: str, patterns: list[str]) -> bool:
    return any(fnmatch.fnmatch(path, p) for p in patterns)


def scan_changes(diff: str, name_status: str, binary_paths: set[str], cfg: Config, commit: str = "") -> list[Finding]:
    findings: list[Finding] = []
    added_files: list[str] = []
    all_files: list[str] = []
    parts = name_status.split("\0")
    for i in range(0, len(parts) - 1, 2):
        status, p = parts[i], parts[i + 1]
        all_files.append(p)
        if status.startswith("A"):
            added_files.append(p)
    for p in all_files:
        findings.extend(scan_filename(p, cfg, commit))
    for p in added_files:
        ext = os.path.splitext(p)[1].lower()
        if ext in SENSITIVE_BINARY_EXT and not glob_match(p, cfg.fixture_paths):
            fid = finding_id(cfg.salt, "binary", p, "")
            if fid not in cfg.local_allow:
                findings.append(Finding("binary", "sensitive-binary-added", shown_path(p, cfg), 0, (0, 0), "", commit,
                                        f"new {ext} file outside approved fixture paths", fid))
    for p, lines in parse_diff(diff).items():
        if p in binary_paths or glob_match(p, cfg.allow_paths):
            continue
        shown = shown_path(p, cfg)
        for lineno, text in lines:
            findings.extend(scan_line(text, cfg, p, lineno, commit, shown))
    return findings


def binary_paths_of(numstat: str) -> set[str]:
    out = set()
    for row in numstat.splitlines():
        parts = row.split("\t")
        if len(parts) == 3 and parts[0] == "-" and parts[1] == "-":
            out.add(parts[2])
    return out


def scan_staged(cfg: Config) -> list[Finding]:
    diff = git(["diff", "--cached", "-U0", "--no-color", "--no-ext-diff", "--no-renames"])
    ns = git(["diff", "--cached", "--name-status", "-z", "--no-renames"])
    nstat = git(["diff", "--cached", "--numstat", "--no-renames"])
    return scan_changes(diff, ns, binary_paths_of(nstat), cfg, "staged")


def scan_message(text: str, cfg: Config, commit: str) -> list[Finding]:
    body = "\n".join(ln for ln in text.splitlines() if not ln.startswith("#"))
    return scan_text(body, cfg, "<commit-message>", commit)


def scan_commit(sha: str, cfg: Config) -> list[Finding]:
    short = sha[:10]
    findings = scan_message(git(["log", "-1", "--format=%B", sha]), cfg, short)
    diff = git(["show", "-m", "-U0", "--no-color", "--no-ext-diff", "--no-renames", "--format=", sha])
    ns = git(["show", "-m", "--name-status", "-z", "--no-renames", "--format=", sha]).lstrip("\0\n")
    nstat = git(["show", "-m", "--numstat", "--no-renames", "--format=", sha])
    findings.extend(scan_changes(diff, ns, binary_paths_of(nstat), cfg, short))
    return findings


def scan_revs(revs: list[str], cfg: Config) -> list[Finding]:
    findings: list[Finding] = []
    for sha in git(["rev-list", "--reverse", *revs]).split():
        findings.extend(scan_commit(sha, cfg))
    return findings


def push_revs() -> list[list[str]]:
    """Rev-list argument sets for the push in progress (pre-commit env, else git stdin)."""
    to_ref = os.environ.get("PRE_COMMIT_TO_REF")
    if to_ref:
        frm = os.environ.get("PRE_COMMIT_FROM_REF", "")
        if frm and frm != ZERO_SHA:
            return [[f"{frm}..{to_ref}"]]
        return [[to_ref, "--not", "--remotes"]]
    sets = []
    for row in sys.stdin.read().splitlines():
        parts = row.split()
        if len(parts) != 4 or parts[1] == ZERO_SHA:
            continue
        _, local_sha, _, remote_sha = parts
        sets.append([local_sha, "--not", "--remotes"] if remote_sha == ZERO_SHA else [f"{remote_sha}..{local_sha}"])
    return sets


# --------------------------------------------------------------------------- output
def render(findings: list[Finding]) -> str:
    lines = [f"PII scan: {len(findings)} finding(s). Values are masked; nothing was printed in clear."]
    for f in findings:
        where = f.path if not f.line else f"{f.path}:{f.line}"
        loc = f"[{f.commit}] " if f.commit and f.commit != "staged" else ""
        lines.append(f"  {loc}{where}  type={f.ftype} ({f.detector})  id={f.fid}")
        if f.excerpt:
            lines.append(f"      {f.excerpt}")
    lines.append("Fix the content, or if it is a false positive add its id with: "
                 "python tools/pii_terms_init.py allow <id>")
    return "\n".join(lines)


def to_report(findings: list[Finding]) -> dict:
    by_type: dict[str, int] = {}
    for f in findings:
        by_type[f.ftype] = by_type.get(f.ftype, 0) + 1
    return {"total": len(findings), "by_type": by_type, "findings": [
        {"type": f.ftype, "detector": f.detector, "commit": f.commit, "file": f.path,
         "line": f.line, "excerpt": f.excerpt, "id": f.fid} for f in findings]}


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    mode = ap.add_mutually_exclusive_group(required=True)
    mode.add_argument("--staged", action="store_true")
    mode.add_argument("--commit-msg", metavar="FILE")
    mode.add_argument("--pre-push", action="store_true")
    mode.add_argument("--range", metavar="REVRANGE")
    mode.add_argument("--history", action="store_true")
    ap.add_argument("--report", metavar="FILE", help="also write a masked JSON report")
    ap.add_argument("--report-only", action="store_true", help="always exit 0")
    ap.add_argument("--terms", help="override terms file path")
    ap.add_argument("--allowlist", help="override local allowlist path")
    args = ap.parse_args(argv)

    cfg = load_config(repo_root(), args.terms, args.allowlist)
    if args.staged:
        findings = scan_staged(cfg)
    elif args.commit_msg:
        text = Path(args.commit_msg).read_text(encoding="utf-8", errors="replace")
        findings = scan_message(text, cfg, "commit-msg")
    elif args.pre_push:
        findings = []
        for revs in push_revs():
            findings.extend(scan_revs(revs, cfg))
    elif args.range:
        findings = scan_revs([args.range], cfg)
    else:
        findings = scan_revs(["--all"], cfg)

    if args.report:
        Path(args.report).write_text(json.dumps(to_report(findings), indent=2), encoding="utf-8")
    if findings:
        sys.stderr.write(render(findings) + "\n")
    return 0 if (not findings or args.report_only) else 1


if __name__ == "__main__":
    sys.exit(main())
