# Design

## Context

`GET /api/policies/{id}` (R02–R04) already returns versions and movements from the policy document. See proposal.md.

## Goals / Non-Goals

**Goals:** make history ordering and totals part of the contract; show versions in the UI.
**Non-Goals:** a separate history endpoint, history paging (a policy has a handful of entries per year), point-in-time queries.

## Decisions

- **D1. Running total computed on read** in `PolicyResponse.From`, not stored: it is derived data, and storing it would duplicate state inside the immutable ledger.
- **D2. Ordering enforced in the DTO** (`OrderBy(VersionNumber)` / `OrderBy(Sequence)`) rather than relying on array order in storage.
- **D3. Versions and movements as two tables** on the policy page: versions answer "what was covered and at what annual price", movements answer "what was charged or refunded".
