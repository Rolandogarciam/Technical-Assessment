# Proposal

## Why

Businesses change what they need covered during the year. R03 lets an agent change the insured value of an active policy and charges or returns premium only for the days left in the term, so agents stop prorating by hand in spreadsheets.

## What Changes

- New `POST /api/policies/{id}/endorsements` with new insured value, effective date and reason.
- New annual premium from the existing rating rules; additional or return premium prorated by days remaining (inclusive) over total term days, recorded as an `Endorsement` premium movement and a new policy version.
- Rules: policy must be `Active`; effective date today or later, within the term, and not before the latest recorded change; value must actually change.
- Frontend: "Change insured value" panel on the policy page with a live recalculated policy afterwards.

## Capabilities

### New Capabilities
- `endorsements`: changing a policy's insured value mid-term and its validation rules.

### Modified Capabilities
- `premium-movements`: adds the endorsement movement and its prorating formula.

## Impact

- Domain: `Policy.Endorse`, `ProRata` helper.
- API: endorsement endpoint and request DTO; new error codes `POLICY_CANCELLED`, `POLICY_EXPIRED`, `ENDORSEMENT_NO_CHANGE`.
- Frontend: endorsement form on the policy page.
