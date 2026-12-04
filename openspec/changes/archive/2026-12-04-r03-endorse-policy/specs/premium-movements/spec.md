# Spec Delta

## ADDED Requirements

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
