# Subscription reconciliation reliability — 2026-12-05

Webhooks remain the primary subscription update path. The two-minute fallback worker previously selected the same oldest100 unverified accounts every cycle. If those100 permanently failed provider verification, other accounts could indefinitely miss fallback renewal checks.

The worker now advances through deterministic100-account pages, including failed accounts, and wraps when it reaches the end. Successful checks can shrink the eligible set, so a saved position past that end wraps within the next batch. Each account still has its own dependency scope, failures remain isolated, and failed accounts are eligible for future retries. The cursor is process-local and may restart from the beginning after a process restart; it grants no entitlement and changes no schema.

Eligibility, expiry boundaries, provider verification and the disabled-commerce gate remain unchanged. Rotation is scheduling fairness, not a way to extend subscriptions or activate paid checkout. The100-per-cycle limit remains; production throughput and provider quotas need monitoring as the user base grows.

Regression evidence:101 eligible accounts with the first100 failing; the remaining account is verified in the next batch, failed accounts retain their previous expiry/proof and are retried after wrapping, and disabling commerce stops provider calls.

Validation:353 Release tests passed, zero failed/skipped and no compiler warnings. No migration, production deployment, paid activation or external provider calls were performed; tests use an in-memory provider and isolated SQLite database.
