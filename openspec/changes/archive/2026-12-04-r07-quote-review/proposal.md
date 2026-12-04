# Proposal

## Why

Some quotes carry enough risk that a second person should check them before Northgate is bound by a policy. R07 defines which quotes need review and why, shows it to the agent, records the decision, and blocks issue until the quote is approved — with a rule that operations can change without a code change.

## What Changes

- **Review rule** (configurable, versioned): a quote needs review when
  1. `LARGE_SUM_INSURED`: insured value > 1,000,000.00 (the top half of the insurable range: a rating or risk error there costs the most), or
  2. `HAZARDOUS_TRADE`: business type is Restaurant or Workshop and insured value > 750,000.00 (the two highest-rated trades — kitchen fire and machinery — reach severe losses at lower values).
- Quotes record whether review is required, which rule conditions triggered and why, and the rule version applied.
- New statuses `PendingReview`, `Approved`, `Rejected`; issue is blocked until approval.
- New `POST /api/quotes/{id}/review` (approve or reject with notes); the reviewer must not be the agent who created the quote (four-eyes).
- New `GET /api/rating/review-rules` so the UI shows the current rule.
- Frontend: rule shown on the quote form, review reasons on the quote, a review panel, and the new statuses in the list filter.

## Capabilities

### New Capabilities
- `quote-review`: the review rule, its configuration, and the review decision.

### Modified Capabilities
- `quotes`: new statuses and list filters.
- `policies`: issue is refused for quotes pending review or rejected.

## Impact

- Domain: `ReviewRule`, review fields on `Quote`, status precedence.
- API: options binding with reload, review endpoint, rules endpoint, issue guard, list filters.
- Config: `QuoteReview` section in `appsettings.json`.
- Frontend: quote form, quote card, quote detail, quote list.
