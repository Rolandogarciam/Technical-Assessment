# policies Specification

## Purpose

Turns an accepted, priced quote into a policy — the contract that covers a business for a 12-month term — and exposes its current state.

## Requirements

### Requirement: Issue a policy from a valid quote
An agent SHALL be able to issue a policy from a quote whose status is `Valid`. The policy SHALL take the quote's business data, term and annual premium unchanged, get a policy number `P-YYYY-NNNNNN`, and the response SHALL be 201 with the policy.

#### Scenario: Issue a valid quote
- **WHEN** quote Q (Restaurant, 600,000.00, premium 2,244.00, term 2026-12-10 to 2027-12-09) is issued by `maria.lopez`
- **THEN** the response is 201 with a policy whose annual premium in force is 2,244.00, term 2026-12-10 to 2027-12-09, status `Active`, and `issuedBy` `maria.lopez`

#### Scenario: Quote shows its policy
- **WHEN** the quote is read after issue
- **THEN** its status is `Issued` and it carries the policy id and number

### Requirement: Expired quote cannot be issued
Issuing a quote whose status is `Expired` SHALL fail with 422 `QUOTE_EXPIRED` and create nothing.

#### Scenario: Issue after validity
- **WHEN** a quote created on 2026-12-04 is issued on 2027-01-04
- **THEN** the response is 422 `QUOTE_EXPIRED` and no policy exists for it

### Requirement: A quote becomes at most one policy
Issuing a quote that already produced a policy SHALL fail with 409 `QUOTE_ALREADY_ISSUED`, including when two issue requests for the same quote arrive at the same time.

#### Scenario: Second issue
- **WHEN** an issued quote is issued again
- **THEN** the response is 409 `QUOTE_ALREADY_ISSUED` and the existing policy is unchanged

#### Scenario: Concurrent issue
- **WHEN** two issue requests for the same valid quote are sent in parallel
- **THEN** exactly one returns 201 and the other returns 409 `QUOTE_ALREADY_ISSUED`

### Requirement: Unknown quote on issue
Issuing a quote id that does not exist SHALL fail with 404 `QUOTE_NOT_FOUND`.

#### Scenario: Missing quote
- **WHEN** an unknown quote id is issued
- **THEN** the response is 404 `QUOTE_NOT_FOUND`

### Requirement: Policy status
A policy's status SHALL be derived when read: `Cancelled` once a cancellation is recorded, otherwise `Expired` when today is after the term end date, otherwise `Active`. A policy whose term has not started yet is `Active`.

#### Scenario: Active during term
- **WHEN** a policy ending 2027-12-09 is read on 2027-12-09
- **THEN** its status is `Active`

#### Scenario: Expired after term
- **WHEN** the same policy is read on 2027-12-10
- **THEN** its status is `Expired`

### Requirement: Read a policy
`GET /api/policies/{id}` SHALL return the policy number, quote reference, business data, term, status, current insured value, annual premium in force, issue data and its premium movements; an unknown id SHALL return 404 `POLICY_NOT_FOUND`.

#### Scenario: Read issued policy
- **WHEN** an issued policy is read
- **THEN** the response includes its single `Issue` movement

#### Scenario: Unknown policy
- **WHEN** an unknown policy id is read
- **THEN** the response is 404 `POLICY_NOT_FOUND`

### Requirement: Issue from the frontend
The quote detail screen SHALL offer "Issue policy" only for `Valid` quotes, and after issuing SHALL navigate to the policy screen. Expired and issued quotes SHALL show why they cannot be issued.

#### Scenario: Issue from UI
- **WHEN** the agent clicks "Issue policy" on a valid quote
- **THEN** the policy screen opens showing the policy number and premium in force

### Requirement: Review blocks issue
Issuing a quote in `PendingReview` SHALL return 409 `QUOTE_REVIEW_PENDING`; issuing a `Rejected` quote SHALL return 422 `QUOTE_REJECTED`. An `Approved` quote SHALL be issued like a `Valid` one.

#### Scenario: Issue before review
- **WHEN** a quote pending review is issued
- **THEN** the response is 409 `QUOTE_REVIEW_PENDING` and no policy is created

#### Scenario: Issue after approval
- **WHEN** an approved quote is issued
- **THEN** the response is 201 with the policy
