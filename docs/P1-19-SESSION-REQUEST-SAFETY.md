# P1-19 — Session dialog request safety

This follow-up fixes client request handling in the existing self-service session
UI. It is not a new session policy, a replacement for the historical P1-19
acceptance, or closure of Phase 1.

## Defects addressed

- A failed list refresh previously left the last successful rows actionable, and
  an initial read failure also displayed the successful-empty message.
- The footer Close button bypassed the pending-revocation close lock.
- List responses were not invalidated on unmount or overlapping reads; changing
  display language also initiated an unnecessary read.
- State alone did not prevent two revocation clicks in the same render interval.

## Behavior

`SessionsSecurityModal` now clears rows and current-session confirmation before
reading. It aborts the previous GET, ignores superseded/unmounted completions,
and differentiates a failed read from an empty successful result. The shared
`apiClient.listOwnSessions` accepts an optional AbortSignal and retains `no-store`.
Language changes do not refetch; a pending error uses the language current when
it is received.

A synchronous request guard prevents duplicate revocations and protects the
header Close, footer Close, and Escape paths while the mutation and its list
reconciliation are pending. A successful remote-session revocation has its own
status, even if the following list read fails. Read retries never repeat a POST.

An unknown mutation outcome clears confirmation and performs only a list read,
not a blind mutation retry. If reconciliation fails, no stale session action
remains available. A 401/403 mutation response clears private rows without an
automatic follow-up request. Current-session revocation still requires explicit
confirmation (including the unsaved-work warning); cancellation makes no request.
A completion after unmount cannot call the old logout callback. These lifecycle
checks do not cancel or undo a POST already received by the server.

There is no server authorization, CSRF, cookie, database, grant, or retention-policy
change. Explicit list refresh remains available after a failure; server checks
remain authoritative on every request.

## Verification

- `apps/local-web/src/utils/sessionsSecurityWorkflow.test.ts`: rendered AR/FR
  failure/empty/retry, duplicate clicks, close locks, confirmation/cancellation,
  successful mutation plus failed reload, unknown outcomes, 401/403 clearing,
  language changes, overlapping reads and unmount/late-completion isolation.
- `apps/local-web/src/utils/sessionsApi.test.ts`: existing authenticated endpoint
  and CSRF contract, plus AbortSignal forwarding and GET `no-store` assertions.
- Local validation: 231/231 frontend tests pass (13 new rendered session cases),
  TypeScript, production build, Biome ratchet, nine-document baseline consistency,
  repository hygiene, secret scan and `git diff --check` pass. The build retains
  the existing Vite future-native-config-loader warnings; none are newly fixed here.
- These are component/API-client tests, not visual, keyboard-browser, institutional
  deployment, or complete Phase-1 acceptance. New-head remote CI is independent
  of the successful checks on preceding commit `3b34dd7`.
