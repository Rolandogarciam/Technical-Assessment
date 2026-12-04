# policy-search Specification

## Purpose

Lets an agent find policies by policy number or business name, narrow them by status, and page through the results.

## Requirements

### Requirement: Search policies
`GET /api/policies` SHALL return policy summaries (id, policy number, business name, business type, term, status, insured value, annual premium in force) ordered by issue time, newest first. The optional `search` parameter SHALL match, case-insensitively, any part of the policy number or business name; special characters SHALL be treated literally.

#### Scenario: Search by business name
- **WHEN** policies exist for "Café Lumière" and "Taller Ruiz" and the agent searches `lumi`
- **THEN** only the "Café Lumière" policy is returned

#### Scenario: Search by policy number
- **WHEN** the agent searches the exact number `P-2026-000002`
- **THEN** that policy is returned

#### Scenario: Literal characters
- **WHEN** the agent searches `.*`
- **THEN** no policy is returned unless its number or name contains `.*`

### Requirement: Filter by status
The optional `status` parameter SHALL accept `Active`, `Cancelled` or `Expired` (case-insensitive) and return only policies whose derived status matches on today's business date. Any other value SHALL return 400 with `STATUS_UNKNOWN` on `status`.

#### Scenario: Cancelled only
- **WHEN** one of two policies is cancelled and the agent filters `status=Cancelled`
- **THEN** only the cancelled policy is returned

#### Scenario: Expired after term
- **WHEN** today is after a non-cancelled policy's end date and the agent filters `status=Expired`
- **THEN** that policy is returned, and it is not returned for `status=Active`

#### Scenario: Unknown status
- **WHEN** the agent filters `status=Lapsed`
- **THEN** the response is 400 with `STATUS_UNKNOWN` on `status`

### Requirement: Paginated results
Results SHALL be paginated with `page` (default 1) and `pageSize` (default 10, 1–50) and return `items`, `page`, `pageSize`, `totalCount`, `totalPages`. Invalid paging SHALL return 400 with `PAGE_OUT_OF_RANGE`. A page beyond the last SHALL return an empty `items` list with the correct totals.

#### Scenario: Second page
- **WHEN** 3 policies match and the agent requests `page=2&pageSize=2`
- **THEN** 1 item is returned with `totalCount` 3 and `totalPages` 2

#### Scenario: Invalid page size
- **WHEN** the agent requests `pageSize=0`
- **THEN** the response is 400 with `PAGE_OUT_OF_RANGE` on `pageSize`

### Requirement: Policies screen
The frontend SHALL provide a "Policies" screen with a search box, a status filter, a results table linking to each policy, and pagination controls, and SHALL show a clear message when nothing matches.

#### Scenario: Agent filters and opens a policy
- **WHEN** the agent searches, selects a status and clicks a policy number
- **THEN** the matching policies are listed and the clicked policy's screen opens
