# Spec Delta

## ADDED Requirements

### Requirement: Review blocks issue
Issuing a quote in `PendingReview` SHALL return 409 `QUOTE_REVIEW_PENDING`; issuing a `Rejected` quote SHALL return 422 `QUOTE_REJECTED`. An `Approved` quote SHALL be issued like a `Valid` one.

#### Scenario: Issue before review
- **WHEN** a quote pending review is issued
- **THEN** the response is 409 `QUOTE_REVIEW_PENDING` and no policy is created

#### Scenario: Issue after approval
- **WHEN** an approved quote is issued
- **THEN** the response is 201 with the policy
