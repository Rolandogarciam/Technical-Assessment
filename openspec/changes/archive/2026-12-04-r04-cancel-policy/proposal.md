# Proposal

## Why

Businesses close or move insurer mid-term. R04 lets an agent cancel an active policy and refunds the premium in force for the days left, recorded on the policy's ledger, so refunds are consistent and auditable.

## What Changes

- New `POST /api/policies/{id}/cancellation` with effective date and reason.
- Refund = premium in force × days remaining ÷ term days, recorded as a negative `Cancellation` movement and a final version with annual premium 0.
- The policy becomes `Cancelled` immediately; cancelled policies cannot be endorsed or cancelled again.
- Frontend: "Cancel policy" panel with a confirmation step.

## Capabilities

### New Capabilities
- `cancellations`: cancelling an active policy and its rules.

### Modified Capabilities
- `premium-movements`: adds the cancellation refund movement.

## Impact

- Domain: `Policy.Cancel`; policy stores `CancellationEffectiveDate`.
- API: cancellation endpoint; reuses error codes from R03.
- Frontend: cancel panel on the policy page.
