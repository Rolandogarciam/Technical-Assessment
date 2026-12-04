# Proposal

## Why

Agents need to answer "what is this policy worth now and how did it get here" without reconstructing spreadsheets. R05 makes the full history explicit: every version, every premium movement with type, date and amount, and the premium currently in force.

## What Changes

- The policy read contract guarantees versions ordered by version number and movements by sequence, each movement with a running net premium.
- Policy screen shows a "Versions" table (what the policy looked like after each change) next to the existing "Premium movements" table, plus premium in force and net premium.
- No new endpoint: `GET /api/policies/{id}` already carries the data; only `runningNetPremium` is added.

## Capabilities

### New Capabilities
- `policy-history`: what an agent sees when opening a policy: versions, movements and premium in force.

### Modified Capabilities
- None (adds a field to the policy response; no existing requirement changes).

## Impact

- API: `PremiumMovementDto.runningNetPremium`.
- Frontend: versions table, running total column.
