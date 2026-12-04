# Tasks

## 1. Delivery specification (before code)

- [x] 1.1 Create `prueba/especificacion/README.md` with scope, out-of-scope, assumptions (business time zone Europe/Madrid, single agent, leap-day term rule, 400 vs 422 split, MongoDB choice and why) and verify every assumption from design.md appears
- [x] 1.2 Add the R01 section (requirements + measurable acceptance criteria copied from `specs/quotes` and `specs/premium-rating`) and verify each scenario has a numbered acceptance criterion
- [x] 1.3 Add the API contract for `GET /api/rating/business-types`, `POST /api/quotes`, `GET /api/quotes/{id}` with request/response JSON examples, plus the NFR2 error format and an error catalogue (`VALIDATION_FAILED`, `QUOTE_NOT_FOUND`, `INTERNAL_ERROR`, field codes), and verify the examples match the spec scenarios

## 2. Backend scaffolding

- [x] 2.1 Create `prueba/src/backend/Northgate.sln` with `Northgate.Domain` (classlib, net8.0, no packages) and `Northgate.Api` (webapi, controllers) and verify `dotnet build` succeeds
- [x] 2.2 Create `prueba/tests/Northgate.Domain.Tests` and `prueba/tests/Northgate.Api.Tests` (xUnit), add them to the solution, add `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, `EphemeralMongo` packages, and verify `dotnet test` runs (zero tests OK)
- [x] 2.3 Add `MongoDB.EntityFrameworkCore` 8.x to the API, bind `Mongo:ConnectionString`/`Mongo:Database` from `appsettings.json`, and verify the app starts against a local `mongod`

## 3. Domain: rating and term

- [x] 3.1 Implement `BusinessType` table (code, label, rate) and `RatingEngine.Rate` with decimal arithmetic, 10% loading above 500,000, minimum 150.00, AwayFromZero rounding; verify with `[Theory]` tests covering every `premium-rating` scenario
- [x] 3.2 Implement `PolicyTerm.EndDate(start)` (day before same date next year, leap-day → Feb 28) and verify with tests for 2026-12-15 and 2028-02-29
- [x] 3.3 Implement `BusinessCalendar` over `TimeProvider` returning today in Europe/Madrid and verify with `FakeTimeProvider` tests around midnight UTC

## 4. Errors pipeline (NFR2)

- [x] 4.1 Add `ValidationException` (field errors) and `DomainException(code, status, title, detail)` in Domain, and an `IExceptionHandler` + `AddProblemDetails` + `InvalidModelStateResponseFactory` in the API producing problem+json with `code`, `traceId`, `errors`; verify with API tests for 400 (bad field), 400 (malformed JSON), 404 (unknown route) and 500 (no stack trace leaked)
- [x] 4.2 Configure `JsonStringEnumConverter` and verify an invalid `businessType` string returns 400 with a field error on `businessType`

## 5. Quotes API (R01)

- [x] 5.1 Implement `Quote` entity, `NorthgateDbContext` mapping to `quotes` with Decimal128 amounts, and the atomic `counters` sequence for `Q-YYYY-NNNNNN`; verify an API test creates two quotes with consecutive numbers
- [x] 5.2 Implement the `CreateQuote` validator (name 2–120 trimmed, value 10,000–2,000,000 ≤2 decimals, start date today..today+60) and verify with API tests for every boundary scenario in `specs/quotes`
- [x] 5.3 Implement `POST /api/quotes` (201 + Location), `GET /api/quotes/{id}` (404 `QUOTE_NOT_FOUND`), and derived `status` Valid/Expired from `validUntil`; verify with API tests using a fake clock for the 2026-12-04 → 2027-01-03/2027-01-04 scenarios
- [x] 5.4 Implement `GET /api/rating/business-types` and verify the four types and rates are returned
- [x] 5.5 Add `Northgate.Api.http` with sample requests and verify they run against the local API

## 6. Frontend (R01 + NFR2 presentation)

- [x] 6.1 Scaffold Angular app in `prueba/src/frontend` (standalone, routing, no SSR) with `proxy.conf.json` → backend, and verify `npm start` serves the app and `/api/rating/business-types` proxies
- [x] 6.2 Implement `core/api` typed client, `ApiError` model and HTTP interceptor normalising problem+json and network failures; verify with unit tests for 400 field errors, 404, and status 0
- [x] 6.3 Implement `money` pipe (€, two decimals) and verify with unit tests
- [x] 6.4 Implement the quote form page (business types from API, inline field errors, banner for non-field errors, result card with breakdown, quote number, term and expiry); verify with a component test that maps a `startDate` field error to the input
- [x] 6.5 Run backend and frontend together, create a valid quote and an invalid one in the browser, and verify the premium and error messages match the spec

## 7. Repository and docs

- [x] 7.1 Initialise git at the repo root if absent, add a `.gitignore` for .NET/Node, and verify `bin/`, `obj/`, `node_modules/` are ignored
- [x] 7.2 Update root `README.md` "How to run the tests" with backend, frontend and run-together steps for R01, and note where tests live; verify the steps work from a clean checkout

## Workflow follow-up

- Review the plan, then apply it with `openspec-apply-change`.
- Commit per task group.
- Archive `r01-create-quote` after verification, then copy the resulting `openspec/specs/<capability>/spec.md` files into `prueba/especificacion/specs/<capability>/spec.md` so the delivery folder holds the living specs.
- Then propose `r02-issue-policy`.
