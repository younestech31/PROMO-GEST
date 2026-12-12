#!/usr/bin/env python3
"""Fail when a frontend test file can never run.

The root ``npm test`` script runs ``tsx --test apps/local-web/src/utils/*.test.ts``.
That glob covers today's suite, but silently ignores a ``*.test.ts`` file added
anywhere else under ``apps/local-web/src`` (``app/``, ``core/``, ``modules/``,
``shared/``). A test that never executes is worse than no test: CI stays green
while the regression it was written for goes unguarded.

This check makes the gap impossible to miss: every ``*.test.ts`` under the SPA
source tree must match the glob the npm script actually runs.

Usage::

    python3 scripts/check-frontend-test-coverage.py             # verify
    python3 scripts/check-frontend-test-coverage.py --self-test # test this checker

Exit codes: 0 = every test file is executed, 1 = unexecuted tests or a widened
glob were found, 2 = the check could not run.
"""

from __future__ import annotations

import argparse
import json
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TEST_SUFFIX = ".test.ts"
SPA_SOURCE = Path("apps") / "local-web" / "src"


class CheckError(Exception):
    """The repository violates the rule, or the check cannot run."""


def test_script(repo_root: Path) -> str:
    manifest = repo_root / "package.json"
    try:
        data = json.loads(manifest.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise CheckError(f"cannot read {manifest}: {exc}") from exc
    script = data.get("scripts", {}).get("test")
    if not isinstance(script, str) or not script:
        raise CheckError("package.json has no test script")
    return script


def executed_directory(repo_root: Path, script: str) -> Path:
    """Return the one directory whose test files the npm script executes."""
    for token in script.split():
        candidate = token.strip("'\"")
        if candidate.endswith("*" + TEST_SUFFIX) and candidate.count("*") == 1:
            return (repo_root / Path(candidate).parent).resolve()
    raise CheckError(
        "the test script no longer uses a single '*" + TEST_SUFFIX + "' glob; update this checker too"
    )


def verify(repo_root: Path = ROOT) -> str:
    script = test_script(repo_root)
    source = repo_root / SPA_SOURCE
    if not source.is_dir():
        raise CheckError(f"missing SPA source tree: {source}")
    executed = executed_directory(repo_root, script)
    tests = sorted(source.rglob("*" + TEST_SUFFIX))
    missing = [str(path.relative_to(repo_root)) for path in tests if path.parent.resolve() != executed]
    if missing:
        listing = "\n".join("  - " + item for item in missing)
        raise CheckError(
            "these test files exist but the npm test glob never runs them:\n" + listing
        )
    return (
        f"Frontend test scope verified: {len(tests)} test file(s), all under "
        f"{executed.relative_to(repo_root)}, executed by 'npm test'."
    )


def self_test() -> None:
    with tempfile.TemporaryDirectory() as raw:
        repo = Path(raw)
        utils = repo / SPA_SOURCE / "utils"
        modules = repo / SPA_SOURCE / "modules"
        utils.mkdir(parents=True)
        modules.mkdir(parents=True)
        (repo / "package.json").write_text(
            json.dumps({"scripts": {"test": "tsx --test apps/local-web/src/utils/*.test.ts"}}),
            encoding="utf-8",
        )
        (utils / "a.test.ts").write_text("", encoding="utf-8")
        assert "1 test file(s)" in verify(repo)

        (modules / "b.test.ts").write_text("", encoding="utf-8")
        try:
            verify(repo)
        except CheckError as exc:
            assert "modules/b.test.ts" in str(exc), str(exc)
        else:
            raise AssertionError("a module-level test file was not reported")

        (repo / "package.json").write_text(
            json.dumps({"scripts": {"test": "tsx --test 'apps/local-web/src/**/*.test.ts'"}}),
            encoding="utf-8",
        )
        try:
            verify(repo)
        except CheckError as exc:
            assert "single" in str(exc), str(exc)
        else:
            raise AssertionError("a recursive glob must be rejected until the checker is widened")
    print("Frontend test-scope checker self-test: 3/3 cases passed.")


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description="Verify every frontend test file is executed.")
    parser.add_argument("--self-test", action="store_true", help="test the checker itself")
    args = parser.parse_args(argv)
    try:
        if args.self_test:
            self_test()
        else:
            print(verify())
    except CheckError as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
