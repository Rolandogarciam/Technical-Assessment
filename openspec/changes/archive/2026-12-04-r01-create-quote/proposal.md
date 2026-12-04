# Proposal

## Why

Northgate Cover agents price policies in spreadsheets and their numbers disagree. R01 gives them one authoritative place to create a priced quote, using a single rating engine on the server. It is the first change because every later requirement (issue, endorse, cancel, review) depends on the rating rules, the quote entity, and a consistent error format.

## What Changes

- Bootstrap the solution skeleton: .NET Web API in `prueba/src/backend/`, Angular SPA in `prueba/src/frontend/`, test projects in `prueba/tests/`, MongoDB persistence through the MongoDB EF Core provider.
- Add a server-side rating engine: insured value ÷ 1,000 × business-type rate, +10% loading above 500,000, minimum 150.00, EUR rounded to two decimals.
- Add `POST /api/quotes` to create and price a quote, `GET /api/quotes/{id}` to read it, and `GET /api/rating/business-types` so the UI never hardcodes rates.
- Validate inputs: business name, business type, insured value (10,000–2,000,000, ≤2 decimals), start date (today to today + 60 days).
- Store each quote with its rating breakdown, term end date, and `validUntil` = creation date + 30 days.
- Introduce the single API error envelope (NFR2) used by every endpoint, and an Angular error-display pattern (field errors next to inputs, business errors as a banner).
- Add an Angular "New quote" screen that submits to the API and shows the premium breakdown and validity.
- Write the delivery specification in `prueba/especificacion/` covering R01 and NFR2.

## Capabilities

### New Capabilities
- `premium-rating`: The rating rules that turn a business type and insured value into an annual premium, plus the 12-month term calculation. Reused by issue and endorsement later.
- `quotes`: Creating and reading priced quotes, their input validation, and their 30-day validity. Later extended by issue (R02) and review (R07).
- `api-errors`: The one machine-readable error format every API failure uses, and how the frontend presents it.

### Modified Capabilities
- None (no specs exist yet).

## Impact

- New code: `prueba/src/backend/` (Web API, domain, Mongo persistence), `prueba/src/frontend/` (Angular app), `prueba/tests/` (backend unit and API tests, frontend tests).
- New dependencies: ASP.NET Core Web API, `MongoDB.EntityFrameworkCore`, xUnit, `Microsoft.AspNetCore.Mvc.Testing`, Angular CLI.
- Runtime dependency: a reachable MongoDB instance (local or Docker), configured through a connection string.
- New docs: `prueba/especificacion/` gets the R01 and NFR2 sections and the first part of the API contract.
