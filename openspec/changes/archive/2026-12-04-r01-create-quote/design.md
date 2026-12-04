# Design

## Context

Greenfield: `prueba/src/backend/`, `prueba/src/frontend/` and `prueba/tests/` are empty. `northgate-cover-prototype/` (TypeScript) already worked out the rating, term and error rules; this design ports those decisions to .NET/Angular rather than reinventing them. The machine has .NET SDK 8 and 11, Node 24, and no Docker. Persistence is MongoDB through the MongoDB EF Core provider (user decision). Requirements are in `specs/`; motivation in proposal.md.

## Goals / Non-Goals

**Goals:**
- A solution layout that R02–R07 can extend without restructuring.
- Rating logic that is pure, deterministic and unit-testable without a database or clock.
- One error pipeline that every later endpoint inherits for free.

**Non-Goals:**
- Quote listing/search, issuing, review rules (later changes).
- Authentication; the acting agent is a fixed configured name until NFR1 needs it.
- Deployment, containerisation, CI.

## Decisions

### D1. Solution layout
```
prueba/src/backend/
  Northgate.sln
  Northgate.Domain/      pure C#: BusinessType, RatingEngine, PolicyTerm, Money, Quote, errors
  Northgate.Api/         ASP.NET Core: controllers, DTOs, validation, ProblemDetails, EF/Mongo DbContext
prueba/src/frontend/     Angular app (standalone components)
prueba/tests/
  Northgate.Domain.Tests/   xUnit, rating + term + validation tables
  Northgate.Api.Tests/      xUnit + WebApplicationFactory against a throwaway Mongo
```
Two backend projects, not a four-layer clean architecture: the domain is small, and the extra Application/Infrastructure projects would be ceremony in a 4-hour exercise. Domain has no package references, so the rules are tested in isolation. Frontend unit tests live next to components (Angular convention); the README will say so.

### D2. .NET 8 LTS
Target `net8.0`. It is installed, long-term supported, and `MongoDB.EntityFrameworkCore` 8.x is stable on it. .NET 11 was rejected because the Mongo provider's support for the newest EF line lags.

### D3. MongoDB via EF Core provider
`NorthgateDbContext` maps `Quote` to a `quotes` collection. Decimal amounts are stored as BSON `Decimal128` (configured per property) so no binary floating point touches money. Dates are stored as `DateOnly`-equivalent strings or UTC `DateTime` at midnight; timestamps as UTC. Quote numbers (`Q-YYYY-NNNNNN`) come from a `counters` collection incremented atomically with the MongoDB driver (`FindOneAndUpdate` + `$inc`), because the EF provider has no sequences.
Why Mongo fits: a policy with its versions and movements is a natural aggregate document in later changes, and append-only movements map to `$push`. Trade-off: no foreign keys or transactions across documents without a replica set — acceptable because each operation touches one aggregate plus the counter.
Alternative considered: SQLite + EF Core (simpler local setup); rejected by user choice.

### D4. Rating engine as pure function
`RatingEngine.Rate(BusinessType, decimal insuredValue) -> RatingResult { RatePerThousand, BasePremium, LargeValueLoading, CalculatedPremium, MinimumApplied, AnnualPremium }`. All `decimal`; round each reported figure with `Math.Round(x, 2, MidpointRounding.AwayFromZero)`. Loading is computed on the unrounded base and the total rounded once, so the breakdown components may differ from the total by at most 0.01 — the annual premium is the authoritative figure. Rates live in one `BusinessTypes` table in the domain; `GET /api/rating/business-types` exposes it so the UI never duplicates rates.

### D5. Business date and clock
Inject `TimeProvider` (built into .NET 8). A `BusinessCalendar` service converts `UtcNow` to a `DateOnly` in `Europe/Madrid`. Tests use `FakeTimeProvider`. This makes every "today", "60 days ahead" and "30 days valid" rule testable at fixed dates. Quote status (`Valid`/`Expired`) is derived on read from `validUntil` versus today, not stored, so it can never go stale.

### D6. Validation and errors
- Request DTOs validated in a small hand-written validator per request (no FluentValidation dependency) that returns a list of `{field, code, message}`; any entries → `ValidationException` → 400.
- Domain/business failures throw `DomainException(code, status, title, detail)`.
- One `IExceptionHandler` maps both, plus `BadHttpRequestException`/JSON errors (via `InvalidModelStateResponseFactory`) and unhandled exceptions, to `ProblemDetails` with extensions `code`, `traceId`, `errors`. `AddProblemDetails()` ensures 404 from routing also uses the format.
- ProblemDetails (RFC 9457) chosen over a custom `{ error: {...} }` envelope (used in the prototype) because ASP.NET Core emits it natively and clients/tools already understand it.
- Enums serialised as strings (`JsonStringEnumConverter`).

### D7. API surface for R01
| Method | Path | Result |
|---|---|---|
| GET | `/api/rating/business-types` | 200 `[{ code, label, ratePerThousand }]` |
| POST | `/api/quotes` | 201 + `Location`, quote body |
| GET | `/api/quotes/{id}` | 200 quote body / 404 `QUOTE_NOT_FOUND` |

Quote body: `{ id, quoteNumber, businessName, businessType, insuredValue, startDate, endDate, rating{...}, annualPremium, createdAt, validUntil, status }`. Dates as `YYYY-MM-DD`, timestamps ISO-8601 UTC, amounts as JSON numbers with two decimals. The full contract and error catalogue are written to `prueba/especificacion/`.

### D8. Angular frontend
Angular latest CLI, standalone components, signals, reactive forms, `HttpClient`. Structure: `core/api` (typed API client, `ApiError` model, HTTP interceptor that normalises problem+json and network failures), `features/quotes/quote-form`, `shared/money.pipe` (`€` with two decimals). Dev proxy (`proxy.conf.json`) forwards `/api` to the backend, so no CORS config is needed in dev. Plain CSS, no component library — keeps install and review light.

### D9. Tests
- Domain: table-driven xUnit `[Theory]` covering every scenario in `premium-rating` and the date windows.
- API: `WebApplicationFactory` + `EphemeralMongo` (downloads a real `mongod` binary, no Docker needed) to assert status codes and problem+json shapes.
- Frontend: Angular unit tests for the form's error mapping and the money pipe.

## Risks / Trade-offs

- [No Docker; agents must have MongoDB running] → README gives a local `mongod` install path and the connection string; API tests use EphemeralMongo so tests need no manual setup.
- [EF Core Mongo provider has limited LINQ and no migrations] → keep queries simple (by id, later by indexed fields); create indexes at startup with the driver.
- [Time zone ambiguity around midnight] → single business time zone (Europe/Madrid) documented as an assumption.
- [Rounding breakdown vs total off by 0.01] → spec and UI treat `annualPremium` as authoritative.

## Migration Plan

Not applicable (greenfield). Rollback = revert the commits.

## Open Questions

- Exact Angular major version: whatever `@angular/cli@latest` installs on Node 24; does not affect specs.
