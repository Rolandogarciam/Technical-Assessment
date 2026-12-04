# premium-rating Specification

## Purpose

Defines how Northgate Cover turns a business type and an insured value into an annual premium, and how a 12-month policy term is calculated, so every agent gets the same numbers.

## Requirements

### Requirement: Business type rates
The system SHALL rate exactly four business types with these rates per 1,000 of insured value: Office 1.20, Retail shop 2.10, Restaurant 3.40, Workshop 4.50. Any other business type SHALL be rejected.

#### Scenario: Known business types are listed
- **WHEN** a client requests the list of business types
- **THEN** the system returns Office, RetailShop, Restaurant and Workshop with rates 1.20, 2.10, 3.40 and 4.50

#### Scenario: Unknown business type
- **WHEN** a rating is requested for business type "Hotel"
- **THEN** the request fails with a validation error on field `businessType`

### Requirement: Base annual premium
The system SHALL calculate the base annual premium as insured value ÷ 1,000 × the rate of the business type.

#### Scenario: Office below loading threshold
- **WHEN** an Office is rated with insured value 200,000.00
- **THEN** the annual premium is 240.00

#### Scenario: Retail shop exactly at threshold
- **WHEN** a Retail shop is rated with insured value 500,000.00
- **THEN** the annual premium is 1,050.00 with no large-value loading

### Requirement: Large-value loading
The system SHALL add a 10% loading to the base annual premium only when the insured value is strictly above 500,000.00.

#### Scenario: Restaurant above threshold
- **WHEN** a Restaurant is rated with insured value 600,000.00
- **THEN** the base premium is 2,040.00, the loading is 204.00, and the annual premium is 2,244.00

#### Scenario: Just above threshold
- **WHEN** an Office is rated with insured value 500,000.01
- **THEN** the large-value loading is applied

### Requirement: Minimum annual premium
The system SHALL never return an annual premium lower than 150.00. When the calculated premium (after loading) is below 150.00, the annual premium SHALL be 150.00 and the response SHALL indicate the minimum was applied.

#### Scenario: Small office hits the minimum
- **WHEN** an Office is rated with insured value 10,000.00
- **THEN** the calculated premium is 12.00 and the annual premium is 150.00 with `minimumApplied` true

#### Scenario: Workshop maximum value
- **WHEN** a Workshop is rated with insured value 2,000,000.00
- **THEN** the annual premium is 9,900.00

### Requirement: Currency precision
All amounts SHALL be in euros with exactly two decimals, rounded half away from zero, and calculated with decimal (not binary floating point) arithmetic.

#### Scenario: Rounding of a fractional premium
- **WHEN** a Retail shop is rated with insured value 12,345.67
- **THEN** the calculated premium 25.925907 is reported with two decimals and the annual premium is 150.00

#### Scenario: Rounding half away from zero
- **WHEN** an Office is rated with insured value 123,456.25
- **THEN** the base premium 148.1475 rounds to 148.15 and the annual premium is 150.00

### Requirement: Policy term
The system SHALL calculate a 12-month term that starts on the start date and ends on the day before the same calendar date one year later.

#### Scenario: Ordinary start date
- **WHEN** the start date is 2026-12-15
- **THEN** the term end date is 2027-12-14

#### Scenario: Leap day start date
- **WHEN** the start date is 2028-02-29
- **THEN** the term end date is 2029-02-28
