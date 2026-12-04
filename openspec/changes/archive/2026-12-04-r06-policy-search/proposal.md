# Proposal

## Why

Agents must find a policy quickly by its number or the business name and see which policies are active, cancelled or expired. R06 adds server-side search with status filter and pagination.

## What Changes

- New `GET /api/policies?search=&status=&page=&pageSize=` returning paginated policy summaries, newest issued first.
- Search is a case-insensitive "contains" on policy number or business name; status filter is `Active`, `Cancelled` or `Expired` (derived with the same rule as the policy screen).
- Frontend: "Policies" screen with search box, status filter, results table and paginator; added to the main navigation.

## Capabilities

### New Capabilities
- `policy-search`: finding policies by number or business name, filtering by status, paginating results.

### Modified Capabilities
- None.

## Impact

- API: list action on `PoliciesController`, `PolicySummary` DTO; reuses `PageRequest` / `EnumFilter`.
- MongoDB: indexes on `IssuedAt` (exists) and `PolicyNumber` (exists).
- Frontend: `/policies` route.
