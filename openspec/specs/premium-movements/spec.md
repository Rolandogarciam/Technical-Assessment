# premium-movements Specification

## Purpose

Keeps an append-only record of every increase or decrease of a policy's premium, with who did it, when and why, so the premium history can be trusted and audited (NFR1).

## Requirements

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

### Requirement: Endorsement movement
An endorsement SHALL append a movement of type `Endorsement` whose amount is (new annual premium − previous annual premium) × days remaining ÷ total term days, rounded half away from zero to two decimals, where days remaining counts from the effective date to the term end date inclusive. A positive amount is an additional premium, a negative amount a return premium. The movement SHALL record annual premium before and after, days remaining, total term days, and who, when and why.

#### Scenario: Additional premium
- **WHEN** a policy with annual premium 2,244.00 and term 2026-12-10 to 2027-12-09 (365 days) is endorsed to a premium of 2,992.00 effective 2027-06-10 (183 days remaining)
- **THEN** movement #2 is `Endorsement` with amount +375.02 (748.00 × 183 ÷ 365)

#### Scenario: Return premium
- **WHEN** the same policy is endorsed to 400,000.00 (premium 1,360.00) effective 2027-06-10
- **THEN** movement #2 has amount −443.21 (−884.00 × 183 ÷ 365)

#### Scenario: No premium change
- **WHEN** an Office policy at 10,000.00 (minimum premium 150.00) is endorsed to 20,000.00 (still 150.00)
- **THEN** a movement with amount 0.00 is recorded and the version is added

#### Scenario: Earlier movements untouched
- **WHEN** an endorsement is recorded
- **THEN** movement #1 is unchanged and net premium equals the sum of all movement amounts

### Requirement: Cancellation refund movement
A cancellation SHALL append a movement of type `Cancellation` with amount −(annual premium in force × days remaining ÷ total term days), rounded half away from zero to two decimals, days remaining counted from the effective date to the term end inclusive, annual premium after 0.00, and who, when and why.

#### Scenario: Refund after an endorsement
- **WHEN** a policy endorsed to an annual premium of 2,992.00 is cancelled effective 2027-09-01 (100 of 365 days remaining)
- **THEN** the cancellation movement amount is −819.73 and earlier movements are unchanged

#### Scenario: Refund on the last day
- **WHEN** a policy with premium 2,244.00 is cancelled effective 2027-12-09
- **THEN** the refund is −6.15 (1 of 365 days)
