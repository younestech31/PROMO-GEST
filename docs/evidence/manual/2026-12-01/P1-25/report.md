# P1-25 — Backup Scheduling, Offsite Copy & Freshness Monitoring Report

> **Scope & Authority Notice:** Inside the Google AI Studio Linux container (`2026-12-01`), only Linux shell backup-freshness validation (`scripts/test_check-backup-freshness.sh`) and repository scripts/CI alignment can run. `pwsh` (PowerShell), Windows Task Scheduler, Windows DPAPI, `systemd` timers (`promogest-backup.timer`, `promogest-backup-verify.timer`), and an independent offsite/NAS backup target do **not** exist inside the container.

## Summary

| Check Area | Status | Evidence / Reason |
|---|---|---|
| `bash scripts/test_check-backup-freshness.sh` | `PASS` (**9 / 9**) | Verified stale/missing/bad-hash/size-mismatch rejection & valid backup acceptance inside container |
| GitHub CI (`main @ acd837b9`) `Windows publish and PowerShell validation` | `PASS` (external CI) | CI run `#46604356392` (`success`), covers Pester/PowerShell validation on GitHub Windows runner |
| Disposable Windows host Task Scheduler registration (`register-backup-freshness-task.ps1`), Windows DPAPI, offsite target verification, and scheduled job execution | `BLOCKED` | No Windows host, `pwsh`, Task Scheduler, DPAPI, or offsite target available in Linux container |
| Linux `systemd` timers (`promogest-backup.timer`, `promogest-backup-verify.timer`) & live host backup/restore drill | `BLOCKED` | Container has no `systemd` / target Linux server / offsite destination (`collect-phase1-host-evidence.py` reports `NOT_RUN` for systemd units) |

**Capability State Assessment:** `IMPLEMENTED_NOT_VERIFIED` at operational host level (scripts and CI checks verified; Windows/Linux host scheduling, offsite target durability, and operator restore verification remain `BLOCKED` pending authorized Windows/Linux operator execution per `docs/BACKUP-AND-RESTORE.md` and Gate G9).
