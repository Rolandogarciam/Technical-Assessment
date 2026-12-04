# Spec Delta

## ADDED Requirements

### Requirement: Review statuses
A quote's status SHALL be derived in this order: `Issued` if it became a policy; `Rejected` if its review was rejected; `Expired` if today is after `validUntil`; `PendingReview` if review is required and undecided; `Approved` if approved; otherwise `Valid`. The quote list `status` filter SHALL accept every status.

#### Scenario: Pending quote expires
- **WHEN** a quote pending review is read after `validUntil`
- **THEN** its status is `Expired`

#### Scenario: Filter pending review
- **WHEN** the list is requested with `status=PendingReview`
- **THEN** only quotes awaiting review are returned
