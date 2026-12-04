# endorsements Specification

## Purpose

Lets an agent change the insured value of an active policy during its term, repricing it with the rating rules and charging or returning premium only for the remaining days.

## Requirements

### Requirement: Endorse insured value
An agent SHALL be able to change the insured value of an `Active` policy by sending `newInsuredValue`, `effectiveDate` and `reason` (required, 3–300 characters). The new annual premium SHALL be calculated with the rating rules for the policy's business type. On success the response SHALL be 201 with the updated policy, which has a new version of type `Endorsement` and the new insured value and annual premium in force.

#### Scenario: Increase mid-term
- **WHEN** a Restaurant policy (600,000.00, premium 2,244.00, term 2026-12-10 to 2027-12-09) is endorsed to 800,000.00 effective 2027-06-10
- **THEN** the new annual premium in force is 2,992.00, insured value 800,000.00, and version 2 has type `Endorsement` effective 2027-06-10

#### Scenario: Endorsement on the start date
- **WHEN** the same policy is endorsed to 800,000.00 effective 2026-12-10
- **THEN** the premium movement is +748.00 (365 of 365 days)

### Requirement: New insured value validation
`newInsuredValue` SHALL follow the quote insured value rules (10,000.00–2,000,000.00, at most two decimals), returning 400 with field errors on `newInsuredValue`. A value equal to the current insured value SHALL return 422 `ENDORSEMENT_NO_CHANGE`.

#### Scenario: Out of range
- **WHEN** `newInsuredValue` is 2,500,000.00
- **THEN** the response is 400 with `INSURED_VALUE_OUT_OF_RANGE` on `newInsuredValue`

#### Scenario: Same value
- **WHEN** `newInsuredValue` equals the current insured value
- **THEN** the response is 422 `ENDORSEMENT_NO_CHANGE`

### Requirement: Endorsement effective date
The effective date SHALL be today or later, within the policy term (start to end date inclusive), and not before the effective date of the policy's latest version. Violations SHALL return 400 with a field error on `effectiveDate` (`EFFECTIVE_DATE_IN_PAST`, `EFFECTIVE_DATE_OUTSIDE_TERM`, `EFFECTIVE_DATE_BEFORE_LAST_CHANGE`).

#### Scenario: In the past
- **WHEN** today is 2026-12-04 and the effective date is 2026-12-03
- **THEN** the response is 400 with `EFFECTIVE_DATE_IN_PAST`

#### Scenario: After term end
- **WHEN** the effective date is 2027-12-10 for a term ending 2027-12-09
- **THEN** the response is 400 with `EFFECTIVE_DATE_OUTSIDE_TERM`

#### Scenario: Before term start
- **WHEN** the effective date is 2026-12-05 for a term starting 2026-12-10
- **THEN** the response is 400 with `EFFECTIVE_DATE_OUTSIDE_TERM`

#### Scenario: Before the last change
- **WHEN** a policy was endorsed effective 2027-06-10 and a new endorsement is effective 2027-03-01
- **THEN** the response is 400 with `EFFECTIVE_DATE_BEFORE_LAST_CHANGE`

#### Scenario: Last day of term
- **WHEN** the effective date is 2027-12-09
- **THEN** the endorsement is accepted with 1 day remaining

### Requirement: Only active policies can be endorsed
Endorsing a `Cancelled` policy SHALL return 409 `POLICY_CANCELLED`; endorsing an `Expired` policy SHALL return 409 `POLICY_EXPIRED`. An unknown policy SHALL return 404 `POLICY_NOT_FOUND`.

#### Scenario: Expired policy
- **WHEN** a policy whose term ended is endorsed
- **THEN** the response is 409 `POLICY_EXPIRED`

#### Scenario: Unknown policy
- **WHEN** an unknown policy id is endorsed
- **THEN** the response is 404 `POLICY_NOT_FOUND`

### Requirement: Endorsement in the frontend
The policy screen SHALL offer a "Change insured value" form (new value, effective date, reason) for `Active` policies, show field errors inline, and refresh the policy, its premium in force and its movements after success.

#### Scenario: Agent endorses from the policy screen
- **WHEN** the agent submits a valid endorsement
- **THEN** the policy screen shows the new premium in force and an `Endorsement` row in the movements table
