# Relation transaction cancellation and cleanup — 2026-12-05

## Reproduced defect

`RelationTransaction.Begin` opened a database transaction before acquiring account-lifecycle and pair advisory locks. It accepted no cancellation token and did not dispose the transaction when lock acquisition failed. A real PostgreSQL regression held a conflicting lifecycle lock, let the command time out, and demonstrated that `Database.CurrentTransaction` remained active in the reusable context. Any locks acquired before the failure could remain until the surrounding context was disposed.

The match-notification dispatcher already accepted a shutdown token for queries and provider delivery, but its transaction/lock acquisition did not observe that token. A worker waiting on a database lock could therefore delay shutdown until the command timeout.

## Correction

- `RelationTransaction.Begin` accepts an optional cancellation token and passes it through transaction creation, account shared-lock acquisition and the pair lock.
- If acquisition fails or is canceled before ownership is returned, the helper disposes the transaction before rethrowing. Successful callers keep their existing `await using` ownership.
- The match-notification dispatcher forwards its existing token.
- Existing lock keys/order and default call compatibility remain unchanged. No token, account, notification or entitlement data is altered by this change.

Photo lifecycle/finalization code is intentionally unchanged. Persisting cleanup state after a provider operation has separate safety requirements and was not broadly made cancellable.

## Verification

The existing loopback-only PostgreSQL checker uses its own random disposable database. New cases verify cleanup after a failed lock command, cancellation while waiting on both account-lifecycle and pair locks, no remaining current transaction, and subsequent successful transactions on the same context. The new pre-canceled SQLite test verifies compatibility and recovery on the non-PostgreSQL provider. Existing push concurrency/ownership tests remain intact.

No production database was touched, no schema migration was added and no provider notification was sent. The existing local development PostgreSQL container was restarted only to run disposable integration checks. Final suite counts are recorded in project memory/review report.
