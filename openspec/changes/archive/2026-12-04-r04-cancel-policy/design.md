# Design

## Context

R03 added `Policy.Endorse`, `ProRata`, and the shared effective-date and state guards. See proposal.md and `specs/`.

## Goals / Non-Goals

**Goals:** cancellation as one more append-only change on the aggregate, reusing R03's guards.
**Non-Goals:** reinstatement, cancellation fees, short-rate tables.

## Decisions

- **D1. `Policy.Cancel(effectiveDate, reason, today, agent, utcNow)`** reuses `EnsureActive` and `CheckEffectiveDate`; reason is required. Appends a `Cancellation` version (same insured value, annual premium 0) and a movement `−ProRata.Amount(premiumInForce, days, total)`; sets `CancelledAt` and `CancellationEffectiveDate`; bumps `Revision`.
- **D2. Status is `Cancelled` from the moment the cancellation is recorded**, even when its effective date is in the future (assumption A12). The coverage end is visible through `cancellation.effectiveDate`. Simpler and safe: no further changes can be priced against a policy that is ending.
- **D3. Endpoint** `POST /api/policies/{id}/cancellation` (singular: a policy has at most one cancellation) → 201 with the full policy, which gets a `cancellation` object `{ effectiveDate, refund, cancelledAt, cancelledBy, reason }` derived from the last movement.
- **D4. Frontend confirmation** is an inline two-step button ("Cancel policy" → "Confirm cancellation"), not a modal, to keep keyboard and screen-reader flow simple.

## Risks / Trade-offs

- [Future-dated cancellation shows `Cancelled` before its effective date] → documented; the cancellation date is shown next to the status.
