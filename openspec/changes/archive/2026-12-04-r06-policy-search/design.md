# Design

## Context

R02 added `PageRequest`, `EnumFilter` and the quote list (EF Core LINQ on MongoDB with date strings and escaped regex). See proposal.md.

## Goals / Non-Goals

**Goals:** same query approach and paging contract as the quote list.
**Non-Goals:** full-text search, sorting options, filtering by business type or dates.

## Decisions

- **D1. Status as query conditions**, mirroring `Policy.StatusOn`: `Cancelled` = `CancelledAt != null`; `Active` = not cancelled and `EndDate >= today`; `Expired` = not cancelled and `EndDate < today`. `EndDate` is stored as `yyyy-MM-dd`, so string comparison equals date comparison. One unit test asserts the query and `StatusOn` agree for the boundary days.
- **D2. Escaped, case-insensitive regex** for `search` (same as quotes) so user input cannot inject regex.
- **D3. Summary DTO** computed from loaded policies (current version for insured value and premium in force). Pages are at most 50 policies with a few embedded entries each; a projection would duplicate the "current version" logic in MQL.
- **D4. Shared helper** `ListQuery` is not introduced: the two list endpoints differ in filters, and the shared parts (`PageRequest`, `EnumFilter`) already exist.
