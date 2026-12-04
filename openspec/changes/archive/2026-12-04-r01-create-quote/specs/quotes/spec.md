# Spec Delta

## Purpose

Lets an agent create a priced, time-limited offer for a business and read it back, so that a policy can later be issued from a single authoritative price.

## ADDED Requirements

### Requirement: Create a quote
The system SHALL let an agent create a quote from a business name, a business type, an insured value and a start date. On success it SHALL respond 201 with the quote id, a human-readable quote number, the inputs, the rating breakdown (rate, base premium, loading, minimum applied, annual premium), the term end date, the creation timestamp and the expiry date.

#### Scenario: Valid quote
- **WHEN** today is 2026-12-04 and the agent submits business name "Café Lumière", type Restaurant, insured value 600,000.00 and start date 2026-12-10
- **THEN** the system responds 201 with annual premium 2,244.00, term end date 2027-12-09, and a quote number such as `Q-2026-000001`

#### Scenario: Quote is persisted
- **WHEN** a quote has been created
- **THEN** `GET /api/quotes/{id}` returns the same quote with the same premium

#### Scenario: Unknown quote
- **WHEN** an agent requests a quote id that does not exist
- **THEN** the system responds 404 with error code `QUOTE_NOT_FOUND`

### Requirement: Business name validation
The business name SHALL be required, trimmed, and between 2 and 120 characters.

#### Scenario: Empty business name
- **WHEN** the business name is blank or only spaces
- **THEN** the system responds 400 with a field error on `businessName`

### Requirement: Insured value validation
The insured value SHALL be between 10,000.00 and 2,000,000.00 inclusive, with at most two decimals.

#### Scenario: Boundaries accepted
- **WHEN** the insured value is 10,000.00 or 2,000,000.00
- **THEN** the quote is created

#### Scenario: Below minimum
- **WHEN** the insured value is 9,999.99
- **THEN** the system responds 400 with a field error on `insuredValue`

#### Scenario: Above maximum
- **WHEN** the insured value is 2,000,000.01
- **THEN** the system responds 400 with a field error on `insuredValue`

#### Scenario: Too many decimals
- **WHEN** the insured value is 50,000.123
- **THEN** the system responds 400 with a field error on `insuredValue`

### Requirement: Start date window
The start date SHALL be a calendar date between today and today + 60 days inclusive, where "today" is the server's business date (Europe/Madrid time zone).

#### Scenario: Start today
- **WHEN** today is 2026-12-04 and the start date is 2026-12-04
- **THEN** the quote is created

#### Scenario: Start 60 days ahead
- **WHEN** today is 2026-12-04 and the start date is 2027-02-02
- **THEN** the quote is created

#### Scenario: Start in the past
- **WHEN** today is 2026-12-04 and the start date is 2026-12-03
- **THEN** the system responds 400 with a field error on `startDate`

#### Scenario: Start 61 days ahead
- **WHEN** today is 2026-12-04 and the start date is 2027-02-03
- **THEN** the system responds 400 with a field error on `startDate`

### Requirement: Quote validity
A quote SHALL be valid for 30 days from its creation: its expiry date is the creation business date + 30 days, and it is valid through the end of that day. The quote response SHALL show the expiry date and whether the quote is currently valid or expired.

#### Scenario: Expiry date set on creation
- **WHEN** a quote is created on 2026-12-04
- **THEN** its `validUntil` is 2027-01-03 and its status is `Valid`

#### Scenario: Quote expires
- **WHEN** a quote created on 2026-12-04 is read on 2027-01-04
- **THEN** its status is `Expired`

### Requirement: Agent quote screen
The frontend SHALL provide a quote form with the four inputs, load business types and rates from the API, submit to the API, and show the resulting premium breakdown, term dates, quote number and expiry date.

#### Scenario: Agent creates a quote in the UI
- **WHEN** the agent fills in valid values and submits
- **THEN** the screen shows the annual premium in euros with two decimals and the expiry date

#### Scenario: Agent submits invalid values
- **WHEN** the API rejects the request with field errors
- **THEN** each message is shown next to its input and the entered values are kept
