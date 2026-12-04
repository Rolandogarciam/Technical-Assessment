# Design

## Context

Quotes (R01/R02) store rating and issue link; status is derived on read. See proposal.md and `specs/`.

## Goals / Non-Goals

**Goals:** a rule that is explicit, explainable to the agent, changeable without code, and reproducible later.
**Non-Goals:** a reviewer role or permissions (authentication is out of scope), a rule editor UI, re-evaluating existing quotes when the rule changes.

## Decisions

- **D1. Rule in configuration, evaluated in the domain.** `ReviewRule` (Domain) is a pure function of `(businessType, insuredValue, ReviewRuleSettings)` returning reasons. The API binds `ReviewRuleSettings` from `QuoteReview` via `IOptionsMonitor`, so editing `appsettings.json` applies to the next quote (ASP.NET reloads JSON config on change) and environment variables (`QuoteReview__LargeSumInsuredThreshold=…`) override it in deployments. Alternatives: hard-coded rule (needs a release to change); a database-stored rule with an admin endpoint (more moving parts and needs authorization we do not have).
- **D2. Snapshot on the quote.** The quote stores `ReviewRequired`, `ReviewReasons[]` and `ReviewRuleVersion` at creation. Changing the rule never silently changes existing quotes, and an auditor can see which rule version applied.
- **D3. Flattened review fields** on `Quote` (`ReviewDecision?`, `ReviewedBy?`, `ReviewedAt?`, `ReviewNotes?`) instead of a nested owned object, so list filters are simple field conditions in the MongoDB EF provider.
- **D4. Status precedence** `Issued > Rejected > Expired > PendingReview > Approved > Valid`, mirrored as query conditions in the quote list (same pattern as policies).
- **D5. Four-eyes** compares the `X-Agent-Id` of the reviewer with `createdBy`. With header-based identity this is a process safeguard, not a security control; documented.
- **D6. Error codes:** `QUOTE_REVIEW_PENDING` (409, state), `QUOTE_REJECTED` (422), `REVIEW_BY_CREATOR` (422), `QUOTE_REVIEW_NOT_REQUIRED` / `QUOTE_ALREADY_REVIEWED` (409), field codes `DECISION_REQUIRED`, `DECISION_UNKNOWN`, `NOTES_LENGTH`.

## Risks / Trade-offs

- [Config reload races a request] → each quote reads one `CurrentValue` snapshot.
- [Old quotes created before R07 lack review fields; the MongoDB EF provider rejects documents missing a non-nullable field] → an idempotent startup backfill (`MongoSchema.EnsureAsync`) sets `ReviewRequired: false` and an empty reasons list on them. The provider has no migrations, so additive schema changes are handled the same way.
