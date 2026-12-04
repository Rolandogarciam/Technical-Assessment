# cancellations Specification

## Purpose

Lets an agent end an active policy before its term ends, refunding the premium in force for the remaining days and closing the policy to further changes.

## Requirements

### Requirement: Cancel an active policy
An agent SHALL be able to cancel an `Active` policy by sending `effectiveDate` and `reason` (required, 3–300 characters). On success the response SHALL be 201 with the policy, whose status is `Cancelled`, annual premium in force 0.00, a final version of type `Cancellation` with annual premium 0.00, and `cancellation` details (effective date, refund, who, when, why).

#### Scenario: Cancel mid-term
- **WHEN** a policy with premium 2,244.00 and term 2026-12-10 to 2027-12-09 is cancelled effective 2027-06-10
- **THEN** the response is 201, status `Cancelled`, premium in force 0.00, and the refund is −1,125.07

#### Scenario: Cancel on the start date
- **WHEN** the policy is cancelled effective 2026-12-10
- **THEN** the refund is −2,244.00 and the net premium is 0.00

### Requirement: Cancellation effective date
The effective date SHALL follow the same rules as endorsements: today or later, within the term, not before the latest version's effective date; violations return 400 with `EFFECTIVE_DATE_IN_PAST`, `EFFECTIVE_DATE_OUTSIDE_TERM` or `EFFECTIVE_DATE_BEFORE_LAST_CHANGE` on `effectiveDate`. A missing reason returns 400 `REASON_REQUIRED`.

#### Scenario: Effective date outside term
- **WHEN** a cancellation is effective 2027-12-10 for a term ending 2027-12-09
- **THEN** the response is 400 with `EFFECTIVE_DATE_OUTSIDE_TERM`

#### Scenario: Missing reason
- **WHEN** a cancellation has no reason
- **THEN** the response is 400 with `REASON_REQUIRED` on `reason`

### Requirement: Cancelled policies are closed
A cancelled policy SHALL NOT be endorsed (409 `POLICY_CANCELLED`) or cancelled again (409 `POLICY_CANCELLED`). An expired policy SHALL NOT be cancelled (409 `POLICY_EXPIRED`). An unknown policy SHALL return 404 `POLICY_NOT_FOUND`.

#### Scenario: Endorse after cancellation
- **WHEN** a cancelled policy is endorsed
- **THEN** the response is 409 `POLICY_CANCELLED`

#### Scenario: Cancel twice
- **WHEN** a cancelled policy is cancelled again
- **THEN** the response is 409 `POLICY_CANCELLED` and no movement is added

### Requirement: Cancellation in the frontend
The policy screen SHALL offer a "Cancel policy" form (effective date, reason) for `Active` policies that asks for confirmation before sending, shows errors meaningfully, and after success shows the `Cancelled` status, the refund movement, and no further change actions.

#### Scenario: Agent cancels from the policy screen
- **WHEN** the agent fills the form, confirms, and the API accepts it
- **THEN** the policy shows `Cancelled`, a negative `Cancellation` movement, and the change forms disappear
