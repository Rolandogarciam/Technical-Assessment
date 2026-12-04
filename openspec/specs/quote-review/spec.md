# quote-review Specification

## Purpose

Decides which quotes must be checked by a second person before a policy can be issued, records that person's decision, and keeps the rule configurable and traceable.

## Requirements

### Requirement: Review rule
When a quote is created the system SHALL evaluate the review rule and record `reviewRequired`, the triggered reasons (code and explanation) and the rule version. With the default configuration a quote requires review when its insured value is above 1,000,000.00 (`LARGE_SUM_INSURED`), or when its business type is Restaurant or Workshop and its insured value is above 750,000.00 (`HAZARDOUS_TRADE`). Both conditions can trigger together.

#### Scenario: Large sum insured
- **WHEN** an Office quote for 1,200,000.00 is created
- **THEN** it has status `PendingReview` and reason `LARGE_SUM_INSURED`

#### Scenario: Hazardous trade
- **WHEN** a Workshop quote for 800,000.00 is created
- **THEN** it has status `PendingReview` and reason `HAZARDOUS_TRADE`

#### Scenario: Both reasons
- **WHEN** a Restaurant quote for 1,500,000.00 is created
- **THEN** it has both reasons

#### Scenario: Boundaries do not trigger
- **WHEN** an Office quote for 1,000,000.00 or a Restaurant quote for 750,000.00 is created
- **THEN** review is not required and the status is `Valid`

### Requirement: Configurable rule
The rule SHALL be read from configuration section `QuoteReview` (`Enabled`, `Version`, `LargeSumInsuredThreshold`, `HazardousTrades`, `HazardousTradeThreshold`), overridable by environment variables, and changes to `appsettings.json` SHALL apply to new quotes without restarting. Existing quotes SHALL keep the decision and rule version recorded when they were created. `GET /api/rating/review-rules` SHALL return the active rule.

#### Scenario: Threshold changed
- **WHEN** `LargeSumInsuredThreshold` is set to 500,000.00 and version `2027-01`
- **THEN** a new Office quote for 600,000.00 requires review with rule version `2027-01`, and quotes created before keep their original evaluation

#### Scenario: Rule disabled
- **WHEN** `Enabled` is false
- **THEN** new quotes never require review

#### Scenario: Rule is visible
- **WHEN** the client requests `GET /api/rating/review-rules`
- **THEN** it receives the version, thresholds, hazardous trades and a plain-language description of each condition

### Requirement: Review decision
An agent SHALL approve or reject a quote in `PendingReview` via `POST /api/quotes/{id}/review` with `decision` (`Approve` or `Reject`) and `notes` (3–300 characters). The quote SHALL record decision, reviewer, time and notes, and become `Approved` or `Rejected`. The review does not extend the quote's validity.

#### Scenario: Approve
- **WHEN** `ana.garcia` approves a pending quote created by `maria.lopez` with notes "Sprinklers verified"
- **THEN** the quote is `Approved`, `reviewedBy` is `ana.garcia`, and it can be issued

#### Scenario: Reject
- **WHEN** a pending quote is rejected
- **THEN** its status is `Rejected`, also after its validity ends

### Requirement: Four-eyes review
The reviewer SHALL NOT be the agent who created the quote; otherwise the response SHALL be 422 `REVIEW_BY_CREATOR`.

#### Scenario: Creator reviews own quote
- **WHEN** `maria.lopez` reviews a quote she created
- **THEN** the response is 422 `REVIEW_BY_CREATOR` and the quote stays `PendingReview`

### Requirement: Review preconditions
Reviewing a quote that does not require review SHALL return 409 `QUOTE_REVIEW_NOT_REQUIRED`; one already decided SHALL return 409 `QUOTE_ALREADY_REVIEWED`; one that has expired SHALL return 422 `QUOTE_EXPIRED`. Invalid `decision` or `notes` SHALL return 400 with field errors.

#### Scenario: Review twice
- **WHEN** an approved quote is reviewed again
- **THEN** the response is 409 `QUOTE_ALREADY_REVIEWED`

#### Scenario: Invalid decision
- **WHEN** `decision` is `Maybe`
- **THEN** the response is 400 with `DECISION_UNKNOWN` on `decision`

### Requirement: Review visible to the agent
The frontend SHALL show the active review rule on the quote form, show on each quote whether review is required and why, offer approve/reject with notes on pending quotes (explaining when the current agent is the creator), and show the decision afterwards.

#### Scenario: Agent sees why
- **WHEN** an agent creates a Workshop quote for 800,000.00
- **THEN** the result shows "Needs review" with the hazardous-trade explanation and no issue action
