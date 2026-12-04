# Design

## Context

R02 delivered the `Policy` aggregate with versions, movements and an optimistic-concurrency `Revision`. See proposal.md and `specs/`.

## Goals / Non-Goals

**Goals:** endorsement logic fully inside the domain aggregate; one prorating function shared with cancellation (R04).
**Non-Goals:** changes to anything except insured value; backdated endorsements.

## Decisions

- **D1. `ProRata.Amount(annualDelta, effectiveDate, start, end)`** in Domain: `Money.Round(delta * daysRemaining / totalDays)` with `daysRemaining = end − effective + 1` (inclusive, so an endorsement on the start date covers the whole term and on the last day covers 1 day). Multiplying before dividing in `decimal` keeps precision.
- **D2. `Policy.Endorse(newValue, effective, today, agent, reason, utcNow)`** validates state and dates, rates via `RatingEngine`, appends version + movement, bumps `Revision`. Guard order: status (409) → field validation (400) → no change (422), so the most fundamental problem is reported first.
- **D3. Effective date failures are 400 field errors**, not 422, because they belong to one input the agent can correct on the form; whole-request rule violations (`POLICY_CANCELLED`, `POLICY_EXPIRED`, `ENDORSEMENT_NO_CHANGE`) are 409/422. Documented as an extension of assumption A9.
- **D4. Not before latest version's effective date**: prevents an endorsement from rewriting a period another change already priced, which would make the pro-rata maths of the ledger inconsistent.
- **D5. Insured value validation reuse**: extract the range/precision check from `QuoteInput` into `InsuredValueRule.Check(field, value, errors)`.
- **D6. Endpoint** `POST /api/policies/{id}/endorsements` → 201, `Location: /api/policies/{id}`, body = full policy (the client needs the new in-force premium and movement list).

## Risks / Trade-offs

- [Rounding each movement separately] → net premium may differ by cents from an exact daily accrual; each movement is reproducible from its own stored inputs, which is what audit needs.
