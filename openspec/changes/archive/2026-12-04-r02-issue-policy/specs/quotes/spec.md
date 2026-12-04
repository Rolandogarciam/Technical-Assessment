# Spec Delta

## ADDED Requirements

### Requirement: Quote creator
Each quote SHALL record the acting agent who created it as `createdBy`.

#### Scenario: Creator stored
- **WHEN** agent `maria.lopez` creates a quote
- **THEN** reading the quote returns `createdBy` `maria.lopez`

### Requirement: Issued quote status
A quote that produced a policy SHALL have status `Issued` (taking precedence over `Valid`/`Expired`) and SHALL expose `policyId` and `policyNumber`.

#### Scenario: Issued status
- **WHEN** a quote has been issued as policy P-2026-000001
- **THEN** its status is `Issued` and `policyNumber` is `P-2026-000001`

### Requirement: List quotes
`GET /api/quotes` SHALL return quotes newest first, optionally filtered by `status` (`Valid`, `Expired`, `Issued`) and by `search` (case-insensitive match on quote number or business name), paginated with `page` (default 1) and `pageSize` (default 10, max 50). The response SHALL include `items`, `page`, `pageSize`, `totalCount`, `totalPages`. An unknown status or non-positive page SHALL return 400.

#### Scenario: Newest first
- **WHEN** quotes A then B are created and the list is requested
- **THEN** B appears before A

#### Scenario: Filter by status
- **WHEN** the list is requested with `status=Issued`
- **THEN** only issued quotes are returned

#### Scenario: Invalid status filter
- **WHEN** the list is requested with `status=Foo`
- **THEN** the response is 400 with a field error on `status`

### Requirement: Quote screens
The frontend SHALL provide a quotes list (status filter, search, pagination) and a quote detail screen showing the quote, its status, and the issue action or the reason it is unavailable.

#### Scenario: Open a quote from the list
- **WHEN** the agent clicks a quote in the list
- **THEN** its detail screen opens
