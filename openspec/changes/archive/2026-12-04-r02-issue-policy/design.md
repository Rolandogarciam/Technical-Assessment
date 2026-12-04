# Design

## Context

R01 delivered `Northgate.Domain` (rating, term, quote), `Northgate.Api` (controllers, problem+json pipeline, EF Core + MongoDB) and the Angular app. See proposal.md for motivation and `specs/` for behaviour.

## Goals / Non-Goals

**Goals:** a `Policy` aggregate that R03–R06 extend by appending versions and movements; attribution on every write; guarantees against double issue and lost updates.

**Non-Goals:** endorsement, cancellation, search UI (later changes); real authentication.

## Decisions

### D1. Policy is one MongoDB document
`Policy { Id, PolicyNumber, QuoteId, QuoteNumber, BusinessName, BusinessType, StartDate, EndDate, IssuedAt, IssuedBy, Versions[], Movements[], Cancellation?, Revision }`. Versions and movements are owned collections (embedded arrays). One aggregate = one document = atomic writes without multi-document transactions (the local MongoDB is a standalone server, not a replica set). Alternative: separate `movements` collection — rejected: needs transactions to keep policy and ledger consistent.

### D2. Append-only by construction
`Policy` exposes `IReadOnlyList<PolicyVersion>` and `IReadOnlyList<PremiumMovement>`; `PremiumMovement` has no setters callable outside the domain, and only `Policy` methods append. No endpoint updates/deletes movements (405 from routing). Domain tests assert earlier movements are unchanged after later operations.

### D3. Optimistic concurrency
`Policy.Revision` is an EF concurrency token (`IsConcurrencyToken`) incremented on every change; the MongoDB EF provider adds it to the update filter and throws `DbUpdateConcurrencyException`, mapped to 409 `CONCURRENT_MODIFICATION`. Verified by an API-level test that saves a stale copy.

### D4. At most one policy per quote
Unique index on `policies.QuoteId`, created at startup with the driver. Issue inserts the policy first, then marks the quote. A duplicate-key `MongoWriteException` (or the EF wrapper) maps to 409 `QUOTE_ALREADY_ISSUED`. The quote's `IssuedPolicyId` drives its `Issued` status; even if the process died between the two writes, the unique index still blocks a second policy and the retry path detects the existing policy and repairs the quote link.

### D5. Acting agent
`AgentContext` (scoped) reads `X-Agent-Id`; `RequireAgent()` throws `ValidationException` (`AGENT_REQUIRED` / `AGENT_LENGTH`) and is called by every write service method. A header, not a body field, because it is cross-cutting and is what a future authentication layer would replace.

### D6. Policy numbers
Same counter collection as quotes: `P-YYYY-NNNNNN` from sequence `policy-YYYY`.

### D7. Quote list query
EF Core LINQ on the `quotes` collection: status becomes conditions on `PolicyId` and `ValidUntil` (the `DateOnly`→`yyyy-MM-dd` converter keeps string order equal to date order, and the provider applies the converter to the constant); search is a case-insensitive escaped regex on quote number and business name. Verified by API tests, so no separate driver query path is needed.

### D8. Frontend
`AgentStore` (signal + localStorage) and an interceptor adding `X-Agent-Id`. Routes: `/quotes`, `/quotes/new`, `/quotes/:id`, `/policies/:id`. Shared `Paginator` component.

## Risks / Trade-offs

- [Embedded arrays grow per policy] → a policy gets a handful of changes per year; far below the 16 MB document limit.
- [Header identity can be spoofed] → acceptable: authentication is out of scope; documented.
- [Two writes for issue (policy + quote)] → unique index makes the outcome correct; quote link repaired on retry.
