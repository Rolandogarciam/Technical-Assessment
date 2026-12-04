# Tasks

## 1. Specification

- [x] 1.1 Add R02 and NFR1 sections (acceptance criteria) and the `X-Agent-Id` convention to `prueba/especificacion/README.md`, and the new endpoints and error codes to `api-contract.md`; verify every new scenario has an AC

## 2. Acting agent

- [x] 2.1 Add `AgentContext` reading `X-Agent-Id` with `RequireAgent()` validation; require it on `POST /api/quotes`; store `createdBy` on quotes; update R01 API tests to send the header and add tests for missing/short header (400) and reads without header (200)

## 3. Policy domain

- [x] 3.1 Implement `Policy`, `PolicyVersion`, `PremiumMovement`, `PolicyStatus` with `Policy.Issue(quote, ...)` creating version 1 and movement #1; verify with domain tests (amount, days 365/365, reason default and custom, status Active/Expired at boundary)
- [x] 3.2 Add `Quote.MarkIssued` and `Issued` status; verify `Issued` overrides `Expired` in domain tests

## 4. Policy API

- [x] 4.1 Map `Policy` in `NorthgateDbContext` (Decimal128 amounts, ISO dates, owned collections, `Revision` concurrency token), create unique index on `QuoteId` at startup; verify a stale save raises 409 `CONCURRENT_MODIFICATION` in an API test
- [x] 4.2 Implement `POST /api/quotes/{id}/issue` (reason optional 3–300) and `GET /api/policies/{id}`; verify API tests for 201, expired 422, re-issue 409, parallel issue (one 201/one 409), unknown quote 404, unknown policy 404, movement traceability fields, DELETE movement 405
- [x] 4.3 Implement `GET /api/quotes` (status, search, page, pageSize) via the driver; verify ordering, status filter, search and 400 on invalid filter

## 5. Frontend

- [x] 5.1 Add `AgentStore` + "Acting as" header field + interceptor; verify unit test that the header is sent and persisted
- [x] 5.2 Add quotes list (filter, search, paginator) and quote detail with "Issue policy"; quote creation result links to the detail; verify component tests for issue success navigation and `QUOTE_EXPIRED` banner
- [x] 5.3 Add policy screen (number, status, term, insured value, premium in force, movements table); verify component test renders the issue movement
- [x] 5.4 Run backend + frontend in a browser: create, open, issue, view policy; verify no console errors besides expected 4xx

## Workflow follow-up

- Archive and copy specs to `prueba/especificacion/specs/`.
