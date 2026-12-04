# Tasks

## 1. Specification

- [x] 1.1 Add the R04 section and the endpoint/`cancellation` object to `prueba/especificacion/`; verify every scenario has an AC

## 2. Domain

- [x] 2.1 Implement `Policy.Cancel` and verify domain tests: −1,125.07 mid-term, −2,244.00 on start (net 0), −819.73 after endorsement, −6.15 last day, date errors, reason required, cancel twice and endorse after cancel → `POLICY_CANCELLED`, expired → `POLICY_EXPIRED`, earlier movements unchanged

## 3. API

- [x] 3.1 Add `POST /api/policies/{id}/cancellation` and the `cancellation` object on policy responses; verify API tests for 201, 400, 404, 409 twice, 409 endorse-after-cancel

## 4. Frontend

- [x] 4.1 Add the cancel panel with confirmation and show cancellation details; verify component tests for confirm-then-send and inline date error
- [x] 4.2 Cancel a policy in the browser and verify status, refund row and hidden change forms

## Workflow follow-up

- Archive and copy specs to `prueba/especificacion/specs/`.
