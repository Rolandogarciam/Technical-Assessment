# Tasks

## 1. Specification

- [x] 1.1 Add the R03 section (acceptance criteria with the worked examples) and the 400-vs-422 clarification to `prueba/especificacion/README.md`; add the endpoint and codes to `api-contract.md`; verify every scenario has an AC

## 2. Domain

- [x] 2.1 Extract `InsuredValueRule` from `QuoteInput` and verify existing quote tests still pass
- [x] 2.2 Implement `ProRata` and `Policy.Endorse` and verify domain tests for +375.02, −443.21, +748.00 on start date, 0.00 at minimum premium, last-day 1/365, each date error code, cancelled/expired guards, no-change, and movement #1 unchanged

## 3. API

- [x] 3.1 Add `POST /api/policies/{id}/endorsements` and verify API tests for 201 body, 400 field errors, 404, 409 expired, 422 no change, missing agent, and concurrent endorsements (one 201, one 409 `CONCURRENT_MODIFICATION`)

## 4. Frontend

- [x] 4.1 Add the "Change insured value" form to the policy page; verify component tests for success refresh and inline `effectiveDate` error
- [x] 4.2 Endorse a policy in the browser and verify the movement row and premium in force

## Workflow follow-up

- Archive and copy specs to `prueba/especificacion/specs/`.
