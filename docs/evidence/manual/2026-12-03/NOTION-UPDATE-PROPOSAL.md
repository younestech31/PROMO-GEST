# PROMO-GEST — Reconciled Notion Update Record (supersedes 2026-12-03 proposal)

**Status:** SYNCED — reconciliation notes appended to the corresponding Execution Backlog tasks and Session Handoff Log on 2026-12-04. No Task Status or Verification State was promoted.
**Source commit:** d5f068288b68acbb23d27a465a47b939ec26bdc7
**Current main at reconciliation:** c4174b8c0432ed41434dabf2d0702e0bf5135268.

> The original proposal is superseded. Do not apply its proposed Completed & Verified status changes. It conflated isolated QA with organization-host acceptance and incorrectly tied P1-05 to G3 AC #10.

## Reconciled outcome

| Task | Evidence retained | Status remains |
| :--- | :--- | :--- |
| P1-11 | Synthetic PostgreSQL 18.6 preflight/migration rehearsal and QA phone-normalization scenarios | In Review / Pending |
| P1-14 | Vite boundary and Host/Origin probes; real post-login ingress/IAM evidence absent | In Review / Blocked |
| P1-25 | Script edge cases and disposable Windows SYSTEM Task Scheduler CI 9/9; real NAS/offsite/restore absent | In Review / Pending |
| P1-36 | Middleware 400/413 mapping test and localized errors; real Kestrel 413 plus Caddy/LAN acceptance absent | In Review / Pending |
| P1-38 | Isolated QA cookie/CSRF/restart/logout scenarios; real Caddy/LAN acceptance absent | In Review / Pending |
| P1-49 | API pagination and automated UI/RTL/LTR evidence; AC #10 visual acceptance deferred by owner | In Review / Pending |
| P1-34 | PR #351 positive PR path; owner explained d5f0682 was merged during temporary PR-enforcement disable | In Review / Pending |
| P1-16 | Container/QA evidence only; on-prem Linux acceptance absent | Blocked / Blocked |
| P1-05 | AC #7 release boundary decision recorded; remaining Phase 1 gates still open | Blocked / Not Started |

## Corrections to the original proposal

1. Backup freshness is task P1-25, not P1-15. P1-15 is a separate completed task.
2. live-production-https-qa.txt uses promogest_qa_20261203 and a loopback TLS proxy. The ASP.NET Core Production environment label describes configuration within isolated QA, not the organization's production server.
3. The BadHttpRequestException test simulates 413/400 mapping in middleware. It does not prove that an oversized request through real Kestrel returned 413; that is tracked separately by PR #355.
4. PR #351 is documentation-only. It is not the substantive d5f0682 commit.
5. d5f0682 changed the lockfile inconsistently; PR #352 later restored the manifest-compatible lockfile and passed PR-head/post-merge CI and CodeQL.
6. P1-49 Gate G3 owner acceptance is recorded. P1-49 AC #10 visual acceptance is deferred until the owner requests it. P1-05 is blocked by the remaining Phase 1 gates and institutional/operational evidence, not by a missing G3 AC #10 signature.
7. CI #2179 and CodeQL #723 are SUCCESS on exact main SHA c4174b8c0432ed41434dabf2d0702e0bf5135268. Push CI runs 47231507038 and 47230325376 on d5f0682 failed; CodeQL 47230325246 succeeded. The root cause of those CI failures is not attributed to middleware without job-level evidence.

## Notion synchronization

The 2026-12-04 reconciliation was appended to P1-11, P1-14, P1-25, P1-16, P1-34, P1-36, P1-38, P1-49, P1-05, P1-28 and the Session Handoff Log. The Manual Verification Register remains at 20 entries. No task was marked Done/Verified and no later phase was started.