# Spec Delta

## ADDED Requirements

### Requirement: Cancellation refund movement
A cancellation SHALL append a movement of type `Cancellation` with amount −(annual premium in force × days remaining ÷ total term days), rounded half away from zero to two decimals, days remaining counted from the effective date to the term end inclusive, annual premium after 0.00, and who, when and why.

#### Scenario: Refund after an endorsement
- **WHEN** a policy endorsed to an annual premium of 2,992.00 is cancelled effective 2027-09-01 (100 of 365 days remaining)
- **THEN** the cancellation movement amount is −819.73 and earlier movements are unchanged

#### Scenario: Refund on the last day
- **WHEN** a policy with premium 2,244.00 is cancelled effective 2027-12-09
- **THEN** the refund is −6.15 (1 of 365 days)
