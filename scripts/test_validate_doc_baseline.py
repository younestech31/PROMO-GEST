#!/usr/bin/env python3
"""Self-tests for ``scripts/validate-doc-baseline.py``.

Fixtures are built in temporary directories so the tests prove the rule, not the
current repository content. One test additionally asserts that the repository's
own canonical documents are consistent today.
"""

from __future__ import annotations

import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parent / "validate-doc-baseline.py"
REPO_ROOT = SCRIPT.parent.parent
sys.path.insert(0, str(SCRIPT.parent))

import importlib.util

spec = importlib.util.spec_from_file_location("validate_doc_baseline", SCRIPT)
assert spec and spec.loader
validator = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = validator
spec.loader.exec_module(validator)

CANONICAL = validator.CANONICAL_DOCS
GOOD_SHA = "a" * 40
OTHER_SHA = "b" * 40
HISTORICAL_SHA = "c" * 40
DATE = "23 November 2026"


def document(sha: str = GOOD_SHA, pr: int = 999, date: str = DATE) -> str:
    return (
        f"## Current operating checkpoint — PR #{pr} merged — {date}\n"
        "\n"
        f"- **Verified live source:** GitHub `main` = `{sha}`, the squash-merge SHA for "
        f"[PR #{pr}](https://example.invalid/pull/{pr}).\n"
        "- **State:** foundation only.\n"
        "\n"
        "---\n"
        "\n"
        "## Historical checkpoint — earlier merge (superseded) — 22 November 2026\n"
        "\n"
        f"- **Verified live source:** GitHub `main` = `{HISTORICAL_SHA}`, an older merge.\n"
    )


def write_docs(
    root: Path,
    overrides: dict[str, str] | None = None,
    sha: str = GOOD_SHA,
    pr: int = 999,
) -> None:
    overrides = overrides or {}
    for relative in CANONICAL:
        path = root / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(overrides.get(relative, document(sha=sha, pr=pr)), encoding="utf-8")


def run(args: list[str], cwd: Path) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        [sys.executable, str(SCRIPT), *args],
        cwd=str(cwd),
        capture_output=True,
        text=True,
        check=False,
    )


class ConsistencyTests(unittest.TestCase):
    def test_repository_documents_are_consistent(self) -> None:
        completed = run([], REPO_ROOT)
        self.assertEqual(completed.returncode, 0, completed.stderr)
        self.assertIn("Documented baseline consistent", completed.stdout)

    def test_accepts_consistent_synthetic_set(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            write_docs(root)
            completed = run(["--root", str(root)], root)
            self.assertEqual(completed.returncode, 0, completed.stderr)

    def test_detects_single_document_drift(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            stale = CANONICAL[-1]
            write_docs(root, overrides={stale: document(sha=OTHER_SHA)})
            completed = run(["--root", str(root)], root)
            self.assertEqual(completed.returncode, 1)
            self.assertIn("disagree on the live main SHA", completed.stderr)
            self.assertIn(stale, completed.stderr)

    def test_detects_conflicting_claims_inside_one_document(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            conflicting = document().replace(
                "- **State:** foundation only.\n",
                "- **State:** foundation only.\n"
                f"- **Verified live source:** GitHub `main` = `{OTHER_SHA}`, a second claim.\n",
                1,
            )
            write_docs(root, overrides={CANONICAL[0]: conflicting})
            completed = run(["--root", str(root)], root)
            self.assertEqual(completed.returncode, 1)
            self.assertIn("conflicting current baselines", completed.stderr)

    def test_detects_missing_current_heading(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            write_docs(
                root,
                overrides={
                    CANONICAL[0]: "## Historical checkpoint — only history — 22 November 2026\n"
                    f"\n- **Verified live source:** GitHub `main` = `{GOOD_SHA}`.\n"
                },
            )
            completed = run(["--root", str(root)], root)
            self.assertEqual(completed.returncode, 1)
            self.assertIn("## Current ... checkpoint", completed.stderr)

    def test_detects_missing_baseline_claim(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            write_docs(
                root,
                overrides={CANONICAL[0]: f"## Current operating checkpoint — nothing cited — {DATE}\n"},
            )
            completed = run(["--root", str(root)], root)
            self.assertEqual(completed.returncode, 1)
            self.assertIn("states no baseline", completed.stderr)

    def test_detects_date_disagreement(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            write_docs(root, overrides={CANONICAL[1]: document(date="20 November 2026")})
            completed = run(["--root", str(root)], root)
            self.assertEqual(completed.returncode, 1)
            self.assertIn("disagree on the checkpoint date", completed.stderr)

    def test_detects_merge_pr_disagreement(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            write_docs(root, overrides={CANONICAL[2]: document(pr=998)})
            completed = run(["--root", str(root)], root)
            self.assertEqual(completed.returncode, 1)
            self.assertIn("disagree on the merge PR", completed.stderr)


@unittest.skipUnless(shutil.which("git"), "git is required for branch-base tests")
class BranchBaseTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.root = Path(self._tmp.name)
        self.env = {
            **os.environ,
            "GIT_AUTHOR_NAME": "Baseline Test",
            "GIT_AUTHOR_EMAIL": "baseline@example.invalid",
            "GIT_COMMITTER_NAME": "Baseline Test",
            "GIT_COMMITTER_EMAIL": "baseline@example.invalid",
            "GIT_CONFIG_NOSYSTEM": "1",
        }
        self.git("init", "-q", "-b", "main")
        self.git("config", "commit.gpgsign", "false")

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def git(self, *args: str) -> str:
        completed = subprocess.run(
            ["git", "-C", str(self.root), *args],
            capture_output=True,
            text=True,
            check=False,
            env=self.env,
        )
        if completed.returncode != 0:
            self.fail(f"git {' '.join(args)} failed: {completed.stderr}")
        return completed.stdout.strip()

    def commit(self, message: str) -> str:
        self.git("add", "-A")
        self.git("commit", "-q", "-m", message)
        return self.git("rev-parse", "HEAD")

    def merge(self, pr: int, branch: str) -> str:
        self.git(
            "-c", "user.name=Baseline Test", "-c", "user.email=baseline@example.invalid",
            "-c", "commit.gpgsign=false",
            "merge", "--no-ff", "-q", "-m", f"Merge pull request #{pr} from {branch}", branch,
        )
        return self.git("rev-parse", "HEAD")

    def test_requires_documented_baseline_to_match_merge_base(self) -> None:
        write_docs(self.root)
        base = self.commit("docs baseline")
        self.git("checkout", "-q", "-b", "feature")
        write_docs(self.root, sha=base)
        (self.root / CANONICAL[0]).write_text(
            document(sha=base) + "\n- Additional documentation change.\n", encoding="utf-8"
        )
        self.commit("docs: correct baseline")

        accepted = run(["--root", str(self.root), "--main-ref", "main"], self.root)
        self.assertEqual(accepted.returncode, 0, accepted.stderr)
        self.assertIn("branch base matches the documented baseline", accepted.stdout)

        write_docs(self.root, sha=OTHER_SHA)
        (self.root / CANONICAL[0]).write_text(
            document(sha=OTHER_SHA) + "\n- Drifted documentation change.\n", encoding="utf-8"
        )
        self.commit("docs: stale baseline")
        rejected = run(["--root", str(self.root), "--main-ref", "main"], self.root)
        self.assertEqual(rejected.returncode, 1)
        self.assertIn("does not match the main commit this branch was built on", rejected.stderr)

    def test_skips_when_no_canonical_document_changed(self) -> None:
        write_docs(self.root, sha=OTHER_SHA)
        self.commit("docs baseline (deliberately stale)")
        self.git("checkout", "-q", "-b", "feature")
        (self.root / "README.md").write_text("code change only\n", encoding="utf-8")
        self.commit("feat: unrelated change")

        completed = run(["--root", str(self.root), "--main-ref", "main"], self.root)
        self.assertEqual(completed.returncode, 0, completed.stderr)
        self.assertIn("no canonical document changed", completed.stdout)

    def test_skips_on_the_tip_of_main(self) -> None:
        write_docs(self.root, sha=OTHER_SHA)
        self.commit("docs baseline (deliberately stale)")

        completed = run(["--root", str(self.root), "--main-ref", "main"], self.root)
        self.assertEqual(completed.returncode, 0, completed.stderr)
        self.assertIn("HEAD is the tip", completed.stdout)

    def test_reports_unresolvable_main_ref(self) -> None:
        write_docs(self.root)
        self.commit("docs baseline")

        completed = run(["--root", str(self.root), "--main-ref", "does-not-exist"], self.root)
        self.assertEqual(completed.returncode, 2)
        self.assertIn("cannot resolve 'does-not-exist'", completed.stderr)

    def test_documented_baseline_must_be_a_real_main_commit_and_only_behind(self) -> None:
        # PR #100 merges and re-synchronizes the canonical documents inside the merge commit.
        write_docs(self.root, sha="0" * 40)
        self.commit("docs baseline before any merge")
        self.git("checkout", "-q", "-b", "feature-100")
        (self.root / "feature-100.txt").write_text("first feature\n", encoding="utf-8")
        self.commit("fix: first feature")
        self.git("checkout", "-q", "main")
        (self.root / "main-100.txt").write_text("main before 100\n", encoding="utf-8")
        self.commit("chore: main before PR #100")
        pr100_tip = self.merge(100, "feature-100")
        write_docs(self.root, sha=pr100_tip, pr=100)
        self.commit("docs: describe the live merge of PR #100")

        # PR #101 merges without touching the canonical documents. The claim is now one merge
        # behind: that is a visible backlog note, not a failure, because no commit could have
        # advanced it without editing documentation.
        self.git("checkout", "-q", "-b", "feature-101")
        (self.root / "feature-101.txt").write_text("second feature\n", encoding="utf-8")
        self.commit("fix: second feature")
        self.git("checkout", "-q", "main")
        (self.root / "main-101.txt").write_text("main before 101\n", encoding="utf-8")
        self.commit("chore: main before PR #101")
        pr101_tip = self.merge(101, "feature-101")

        stale = run(
            ["--root", str(self.root), "--main-ref", "main", "--require-current-main"], self.root
        )
        self.assertEqual(stale.returncode, 0, stale.stderr)
        self.assertIn("behind main", stale.stdout)

        # A claim that names a commit main does not contain is drift even when the branch-base
        # arm is satisfied.
        write_docs(self.root, sha="2" * 40, pr=101)
        self.commit("docs: cite a commit outside main")
        outside = run(
            ["--root", str(self.root), "--main-ref", "main", "--require-current-main"], self.root
        )
        self.assertEqual(outside.returncode, 1)
        self.assertIn("not part of the history", outside.stderr)
        write_docs(self.root, sha=pr100_tip, pr=100)
        self.commit("docs: restore the truthful baseline")

        # A pull-request branch re-synchronizes against the merge base it was cut from and the
        # PR number that will merge it. After the merge, main's tip is that merge commit, its
        # first parent is the cited baseline, and its embedded PR number matches.
        self.git("checkout", "-q", "-b", "remediation-102")
        write_docs(self.root, sha=pr101_tip, pr=102)
        (self.root / CANONICAL[0]).write_text(
            document(sha=pr101_tip, pr=102) + "\n- Remediation change.\n", encoding="utf-8"
        )
        self.commit("fix: remediation with a re-synchronized baseline")
        self.git("checkout", "-q", "main")
        self.merge(102, "remediation-102")

        satisfied = run(
            ["--root", str(self.root), "--main-ref", "main", "--require-current-main"], self.root
        )
        self.assertEqual(satisfied.returncode, 0, satisfied.stderr)
        self.assertRegex(satisfied.stdout, r"documented baseline is \d+ commit\(s\) behind main")

        # A tip that is not a pull-request merge cannot match a merge citation, so the stale
        # A direct commit can be cited by its own SHA, because the freshness arm only needs the
        # cited commit to be part of main's history.
        (self.root / "direct.txt").write_text("direct change\n", encoding="utf-8")
        direct_tip = self.commit("fix: direct commit on main (no merge)")
        accepted = run(
            ["--root", str(self.root), "--main-ref", "main", "--require-current-main"], self.root
        )
        self.assertEqual(accepted.returncode, 0, accepted.stderr)
        self.assertIn("behind main", accepted.stdout)

        write_docs(self.root, sha=direct_tip, pr=102)
        self.commit("docs: cite the direct tip by SHA")
        # One commit further on, the cited direct commit is a real main ancestor and the claim
        # is simply one commit behind: a note, not a failure.
        current = run(
            ["--root", str(self.root), "--main-ref", "main", "--require-current-main"], self.root
        )
        self.assertEqual(current.returncode, 0, current.stderr)
        self.assertIn("behind main", current.stdout)

    def test_require_current_main_needs_a_main_ref(self) -> None:
        write_docs(self.root)
        self.commit("docs baseline")

        completed = run(["--root", str(self.root), "--require-current-main"], self.root)
        self.assertEqual(completed.returncode, 2)
        self.assertIn("--require-current-main needs --main-ref", completed.stderr)

    def test_current_main_check_accepts_the_review_branch_merge_base(self) -> None:
        # A documentation branch in review may cite the main commit it was cut from, even
        # after main has moved on. Without this arm every merged documentation pull request
        # is red on arrival and the repository needs an endless chain of "advance the
        # baseline" pull requests (PR #375 -> #376 was exactly that).
        write_docs(self.root, sha="0" * 40)
        base = self.commit("docs baseline at the first main commit")
        write_docs(self.root, sha=base)
        cut_point = self.commit("docs: baseline matches main")

        self.git("checkout", "-q", "-b", "feature")
        write_docs(self.root, sha=cut_point)
        (self.root / CANONICAL[0]).write_text(
            document(sha=cut_point) + "\n- Branch documentation change.\n", encoding="utf-8"
        )
        self.commit("docs: branch change")

        self.git("checkout", "-q", "main")
        (self.root / "main-moved.txt").write_text("main moved on\n", encoding="utf-8")
        self.commit("feat: main moves on")
        self.git("checkout", "-q", "feature")

        branch_rule = run(["--root", str(self.root), "--main-ref", "main"], self.root)
        self.assertEqual(branch_rule.returncode, 0, branch_rule.stderr)
        self.assertIn("branch base matches the documented baseline", branch_rule.stdout)

        freshness = run(
            ["--root", str(self.root), "--main-ref", "main", "--require-current-main"], self.root
        )
        self.assertEqual(freshness.returncode, 0, freshness.stderr)
        self.assertRegex(freshness.stdout, r"documented baseline is \d+ commit\(s\) behind main")

        # ...but a claim that is neither the tip, nor the merge that made it, nor this
        # branch's merge base is still drift. (The branch-base arm speaks first here, so the
        # citation itself is what must be reported.)
        write_docs(self.root, sha="1" * 40)
        self.commit("docs: cite an unrelated commit")
        drift = run(
            ["--root", str(self.root), "--main-ref", "main", "--require-current-main"], self.root
        )
        self.assertEqual(drift.returncode, 1)
        self.assertIn("1111111111111111111111111111111111111111", drift.stderr)
        self.assertIn("does not match the main commit this branch was built on", drift.stderr)


if __name__ == "__main__":
    unittest.main(verbosity=2)
