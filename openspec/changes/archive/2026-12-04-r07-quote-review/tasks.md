# Tasks

## 1. Specification

- [x] 1.1 Write the R07 section in `prueba/especificacion/README.md` (rule, rationale, how to change it, ACs) and the review endpoints, statuses and codes in `api-contract.md`; verify every scenario has an AC

## 2. Domain

- [x] 2.1 Implement `ReviewRuleSettings` and `ReviewRule.Evaluate`; verify tests for each reason, both, boundaries, disabled, custom thresholds
- [x] 2.2 Add review fields, `Quote.Review(decision, notes, agent, today, now)` and status precedence; verify tests for approve, reject, four-eyes, not required, already reviewed, expired, rejected-after-expiry, pending-after-expiry

## 3. API

- [x] 3.1 Bind `QuoteReview` with `IOptionsMonitor`, evaluate on create, add `GET /api/rating/review-rules`; verify API tests for pending status/reasons and for a changed threshold applying to new quotes only
- [x] 3.2 Add `POST /api/quotes/{id}/review`, issue guards and list filters; verify API tests for approve→issue, reject→422, pending→409, creator→422, invalid decision 400, `status=PendingReview` filter

## 4. Frontend

- [x] 4.1 Show the rule on the quote form, review state/reasons on the quote card, and new statuses in the list filter; verify component tests
- [x] 4.2 Add the review panel (approve/reject with notes, creator explanation) on quote detail; verify component tests
- [x] 4.3 In the browser: create a quote needing review as one agent, approve as another, issue

## Workflow follow-up

- Archive and copy specs to `prueba/especificacion/specs/`.
