# Proposal

## Why

A quote is only an offer. R02 lets an agent turn a valid quote into a policy, which is the contract every later requirement (endorse, cancel, history, search) acts on. NFR1 is delivered here because issuing creates the first premium movement, so movements must record who, when and why from the start.

## What Changes

- New `POST /api/quotes/{id}/issue` creates a policy from a valid quote with the quote's premium; expired or already-issued quotes are refused.
- New policy record: policy number, business data, term, first version, and an append-only list of premium movements starting with an `Issue` movement for the full annual premium.
- New `GET /api/policies/{id}` returning the policy with its current status (Active / Expired) and premium in force.
- Quotes gain `createdBy`, an `Issued` status and a link to their policy; new `GET /api/quotes` lists quotes (newest first, status filter, paginated) so agents can find quotes to issue.
- Every write is attributed to the acting agent sent in the `X-Agent-Id` header; the frontend lets the agent set their name.
- Movements cannot be changed or deleted: there is no API to do so, and concurrent writes to the same policy are detected and refused.
- Frontend: "Acting as" field, quotes list, quote detail with "Issue policy", and a basic policy page.

## Capabilities

### New Capabilities
- `policies`: Issuing a policy from a quote, policy identity, term, status and premium in force.
- `premium-movements`: The append-only ledger of premium changes and the traceability each entry carries (NFR1).
- `acting-agent`: How the API knows which agent performed an action.

### Modified Capabilities
- `quotes`: quotes record their creator, can become `Issued`, and can be listed.

## Impact

- Backend: new `Policy` aggregate in Domain, `policies` collection with unique index on `QuoteId`, agent header handling, new controllers.
- Frontend: new routes `/quotes`, `/quotes/:id`, `/policies/:id`; HTTP interceptor adds `X-Agent-Id`.
- Existing R01 tests change to send the agent header.
- Spec docs: R02 and NFR1 sections, contract updates.
