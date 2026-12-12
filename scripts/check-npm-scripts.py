#!/usr/bin/env python3
"""Fail when an npm script points at a file that does not exist.

``npm run build:aspnetcore`` kept working only because a second, stale
``apps/local-web/vite.config.ts`` existed. When that duplicate was removed the script
silently became ``Cannot resolve entry module apps/local-web/vite.config.ts``, and the
next CI run would have failed at the ASP.NET Core static-hosting step with a message that
names a file nobody expected to matter.

This check reads every script in ``package.json`` and verifies that each path-shaped
argument resolves to a real file or directory. It is intentionally conservative: it only
inspects tokens that look like repository paths, so flags, package names and shell
operators are ignored.

Two kinds of path are exempt because they are *expected* to be absent on a clean
checkout: anything under a generated directory (``dist``, ``coverage``, …), and every
argument to ``rm``/``rmdir``. The first version of this checker missed the second case
and failed in CI on ``clean: rm -rf dist apps/local-web/dist`` while passing locally,
where a stale ``dist/`` made the target exist.

Usage::

    python3 scripts/check-npm-scripts.py             # verify
    python3 scripts/check-npm-scripts.py --self-test # test this checker

Exit codes: 0 = every referenced path exists, 1 = a dangling path was found,
2 = the check could not run.
"""

from __future__ import annotations

import argparse
import json
import re
import shlex
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
#: Tokens that look like repository paths but are produced at runtime.
GENERATED = {
    "dist",
    "build",
    "coverage",
    "artifacts",
    "storage",
    "backups",
    "node_modules",
    "TestResults",
}
PATH_TOKEN = re.compile(r"^[\w./-]*/[\w./-]+$|^\.?[\w-]+\.(?:ts|tsx|js|mjs|cjs|json|py|sh|ps1|cs)$")


class CheckError(Exception):
    """A script points at something that is not in the repository."""


#: Commands whose path arguments are *deletion* targets and need not exist.
REMOVERS = {"rm", "rmdir"}


def split_commands(script: str) -> list[str]:
    """Split a shell script on its control operators, keeping quoting intact."""
    return [part for part in re.split(r"&&|\|\||;|\n", script) if part.strip()]


def iter_path_tokens(script: str):
    for command in split_commands(script):
        try:
            words = shlex.split(command, posix=True)
        except ValueError:
            continue
        if words and Path(words[0]).name in REMOVERS:
            # `rm -rf dist` is satisfied when the target is already gone.
            continue
        for token in words:
            token = token.strip("\"'")
            if token.startswith("-") or "://" in token:
                continue
            if not PATH_TOKEN.match(token):
                continue
            parts = [part for part in token.split("/") if part not in ("", ".")]
            # `..` segments are resolved against the npm working directory, not the repo root.
            if any(part == ".." for part in parts):
                continue
            # Anything under a generated directory is produced at runtime, not committed.
            if any(part in GENERATED for part in parts):
                continue
            yield token.rstrip(";")


def verify(repo_root: Path) -> str:
    manifest = repo_root / "package.json"
    try:
        scripts = json.loads(manifest.read_text(encoding="utf-8")).get("scripts", {})
    except (OSError, json.JSONDecodeError) as exc:
        raise CheckError(f"cannot read {manifest}: {exc}") from exc
    if not isinstance(scripts, dict):
        raise CheckError("package.json scripts is not an object")

    dangling: list[str] = []
    checked = 0
    for name, script in sorted(scripts.items()):
        if not isinstance(script, str):
            continue
        for token in iter_path_tokens(script):
            target = repo_root / token
            # A glob is satisfied when its directory exists.
            probe = token.split("*")[0].rsplit("/", 1)[0] if "*" in token else None
            checked += 1
            if probe is not None:
                if not (repo_root / probe).exists():
                    dangling.append(f"{name}: {token}")
            elif not target.exists():
                dangling.append(f"{name}: {token}")

    if dangling:
        raise CheckError(
            "these npm scripts reference paths that do not exist:\n"
            + "\n".join("  - " + item for item in dangling)
        )
    return f"npm scripts verified: {checked} path reference(s) across {len(scripts)} script(s) all resolve."


def self_test() -> None:
    with tempfile.TemporaryDirectory() as raw:
        repo = Path(raw)
        (repo / "scripts").mkdir()
        (repo / "scripts" / "real.py").write_text("", encoding="utf-8")
        (repo / "package.json").write_text(
            json.dumps(
                {
                    "scripts": {
                        "ok": "python3 scripts/real.py --flag value",
                        "build": "vite build --outDir ../../src/Api/wwwroot",
                        "skip": "npm ci --no-audit --no-fund",
                    }
                }
            ),
            encoding="utf-8",
        )
        # Relative build outputs are produced at runtime, not committed, so they are ignored,
        # and a removal target must not be required to exist (the CI runner has no dist/).
        assert "1 path reference(s)" in verify(repo), verify(repo)

        data = json.loads((repo / "package.json").read_text(encoding="utf-8"))
        data["scripts"]["clean"] = "rm -rf dist apps/local-web/dist"
        (repo / "package.json").write_text(json.dumps(data), encoding="utf-8")
        assert "1 path reference(s)" in verify(repo), verify(repo)

        data["scripts"]["broken"] = "vite build --config apps/local-web/vite.config.ts"
        (repo / "package.json").write_text(json.dumps(data), encoding="utf-8")
        try:
            verify(repo)
        except CheckError as exc:
            assert "apps/local-web/vite.config.ts" in str(exc), str(exc)
        else:
            raise AssertionError("a dangling config path was not reported")
    print("npm-script path checker self-test: 3/3 cases passed.")


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description="Verify npm scripts reference real paths.")
    parser.add_argument("--self-test", action="store_true")
    args = parser.parse_args(argv)
    try:
        if args.self_test:
            self_test()
        else:
            print(verify(ROOT))
    except CheckError as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
