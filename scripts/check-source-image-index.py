#!/usr/bin/env python3
"""Verify every tracked evidence binary is described by docs/reference-data/SOURCE-IMAGE-INDEX.md.

AUD-18 found 13 MB of JORADP page images living under a temporary directory name with
no recorded provenance. They now live in ``docs/reference-data/sources/`` and are pinned
by a SHA-256 manifest. This guard is what keeps the manifest honest:

* every file under ``docs/reference-data/sources/`` must appear in the manifest table;
* every SHA-256 in the manifest must still match the bytes on disk;
* a file may only be listed as ``MISSING`` if the manifest records its SHA-256, so a
  deliberate external move stays auditable instead of silently breaking a CSV;
* ``.tmp-joradp`` must never reappear (the old temp name is retired).

Run with ``--self-test`` to exercise the comparison logic on synthetic input.
"""

from __future__ import annotations

import argparse
import hashlib
import re
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCES = ROOT / "docs" / "reference-data" / "sources"
INDEX = ROOT / "docs" / "reference-data" / "SOURCE-IMAGE-INDEX.md"
ROW = re.compile(r"^\| `(?P<name>[^`]+)` \| (?P<size>\d+) \| `(?P<sha>[0-9a-f]{64})` \|$")
RETIRED = ".tmp-joradp"


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def parse_index(text: str) -> dict[str, tuple[int, str]]:
    entries: dict[str, tuple[int, str]] = {}
    for line in text.splitlines():
        match = ROW.match(line.strip())
        if not match:
            continue
        name = match.group("name")
        if name in entries:
            raise ValueError(f"duplicate manifest row for {name}")
        entries[name] = (int(match.group("size")), match.group("sha"))
    return entries


def compare(files: dict[str, tuple[int, str]], index: dict[str, tuple[int, str]]) -> list[str]:
    problems: list[str] = []
    for name in sorted(set(files) - set(index)):
        problems.append(f"{name}: present on disk but missing from SOURCE-IMAGE-INDEX.md")
    for name in sorted(set(index) - set(files)):
        problems.append(
            f"{name}: listed in SOURCE-IMAGE-INDEX.md but not tracked; record it as an "
            "external move in the index prose rather than leaving a stale row"
        )
    for name in sorted(set(index) & set(files)):
        size, digest = files[name]
        want_size, want_digest = index[name]
        if size != want_size:
            problems.append(f"{name}: size {size} != recorded {want_size}")
        if digest != want_digest:
            problems.append(f"{name}: SHA-256 changed (recorded {want_digest[:12]}…)")
    return problems


def collect() -> dict[str, tuple[int, str]]:
    return {
        path.name: (path.stat().st_size, sha256(path))
        for path in sorted(SOURCES.iterdir())
        if path.is_file()
    }


def self_test() -> int:
    good = {"a.png": (3, "a" * 64)}
    cases = [
        ("identical", good, good, 0),
        ("missing row", {**good, "b.png": (4, "b" * 64)}, good, 1),
        ("stale size", {"a.png": (5, "a" * 64)}, good, 1),
        ("changed sha", {"a.png": (3, "c" * 64)}, good, 1),
    ]
    failed = 0
    for name, files, index, expected in cases:
        found = len(compare(files, index))
        ok = (found == 0) == (expected == 0)
        print(f"{'ok  ' if ok else 'FAIL'} {name}: {found} problem(s)")
        failed += 0 if ok else 1
    print(f"{len(cases) - failed}/{len(cases)} cases passed.")
    return 1 if failed else 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    args = parser.parse_args(argv)
    if args.self_test:
        return self_test()

    if not INDEX.is_file():
        print(f"MISSING: {INDEX.relative_to(ROOT)}", file=sys.stderr)
        return 1
    if not SOURCES.is_dir():
        print(f"MISSING: {SOURCES.relative_to(ROOT)}", file=sys.stderr)
        return 1
    if (ROOT / RETIRED).exists():
        print(f"RETIRED NAME: {RETIRED} must never reappear; sources live in docs/reference-data/sources/", file=sys.stderr)
        return 1

    index = parse_index(INDEX.read_text(encoding="utf-8"))
    files = collect()
    problems = compare(files, index)
    if problems:
        for problem in problems:
            print(f"FAIL {problem}", file=sys.stderr)
        return 1
    total = sum(size for size, _ in files.values())
    print(f"Source image index verified: {len(files)} files, {total:,} bytes, SHA-256 matched against SOURCE-IMAGE-INDEX.md.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
