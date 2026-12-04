# Spec Delta

## Purpose

Keeps an append-only record of every increase or decrease of a policy's premium, with who did it, when and why, so the premium history can be trusted and audited (NFR1).

## ADDED Requirements

### Requirement: Issue movement
Issuing a policy SHALL record premium movement #1 of type `Issue` with amount equal to the annual premium, effective on the term start date, and days remaining equal to the total term days.

#### Scenario: Movement created on issue
- **WHEN** a policy with annual premium 2,244.00 and term 2026-12-10 to 2027-12-09 is issued
- **THEN** it has one movement: sequence 1, type `Issue`, effective 2026-12-10, amount +2,244.00, days remaining 365 of 365

### Requirement: Movement traceability
Every premium movement SHALL record `performedBy` (the acting agent), `performedAt` (UTC timestamp from the server clock), and `reason` (non-empty text). The issue movement's reason SHALL be `Policy issued from quote <quote number>` unless the agent gives one (3–300 characters).

#### Scenario: Who, when and why on issue
- **WHEN** `maria.lopez` issues quote Q-2026-000001 at 2026-12-04T10:00:00Z without a reason
- **THEN** the movement has performedBy `maria.lopez`, performedAt `2026-12-04T10:00:00Z` and reason `Policy issued from quote Q-2026-000001`

#### Scenario: Custom reason
- **WHEN** the agent issues with reason "Client signed on site"
- **THEN** the movement's reason is "Client signed on site"

#### Scenario: Reason too short
- **WHEN** the agent issues with reason "ok"
- **THEN** the response is 400 with field error `REASON_LENGTH` on `reason`

### Requirement: Movements are immutable
Recorded movements SHALL never be modified or deleted. The API SHALL expose no operation that updates or deletes a movement; attempts SHALL return 405 `METHOD_NOT_ALLOWED`. Each later change SHALL only append a movement with the next sequence number.

#### Scenario: Attempt to delete a movement
- **WHEN** a client sends `DELETE /api/policies/{id}/movements/1`
- **THEN** the response is 405 `METHOD_NOT_ALLOWED` and the movement is unchanged

### Requirement: Concurrent changes are refused
When two writes to the same policy race, the second SHALL fail with 409 `CONCURRENT_MODIFICATION` instead of overwriting the first, so no recorded movement can be lost.

#### Scenario: Stale write
- **WHEN** a policy is modified by another request after it was loaded for a change
- **THEN** saving the change fails with 409 `CONCURRENT_MODIFICATION`
