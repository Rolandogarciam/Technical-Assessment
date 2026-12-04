# policy-history Specification

## Purpose

Shows an agent the complete history of a policy — its versions and its premium movements — together with the premium currently in force, so any figure can be traced back to the change that produced it.

## Requirements

### Requirement: Versions in order
Opening a policy SHALL return all its versions ordered by version number, each with type (`Issue`, `Endorsement`, `Cancellation`), effective date, insured value, annual premium, recorded at, recorded by and reason.

#### Scenario: Three versions
- **WHEN** a policy was issued, endorsed and then cancelled
- **THEN** it returns versions 1 `Issue`, 2 `Endorsement`, 3 `Cancellation` in that order, version 3 with annual premium 0.00

### Requirement: Movements in order with running total
Opening a policy SHALL return all premium movements ordered by sequence, each with type, effective date, amount, days remaining, total term days, premium before and after, who, when, why, and `runningNetPremium` (sum of amounts up to and including that movement).

#### Scenario: Running total
- **WHEN** a policy (2,244.00) is endorsed (+375.02) and then cancelled effective 2027-09-01 (−819.73)
- **THEN** the running net premiums are 2,244.00, 2,619.02 and 1,799.29

### Requirement: Premium currently in force
Opening a policy SHALL return `annualPremiumInForce` (the latest version's annual premium, 0.00 when cancelled) and `netPremium` (the sum of all movement amounts), and the last movement's running net premium SHALL equal `netPremium`.

#### Scenario: After endorsement
- **WHEN** a policy is endorsed to an annual premium of 2,992.00
- **THEN** `annualPremiumInForce` is 2,992.00

### Requirement: History on the policy screen
The policy screen SHALL show the premium in force prominently, a versions table and a movements table with type, effective date, amount (negative amounts visibly distinguished), running total, who, when and why.

#### Scenario: Agent opens a changed policy
- **WHEN** the agent opens a policy that was endorsed
- **THEN** both tables show two rows and the premium in force matches the latest version
