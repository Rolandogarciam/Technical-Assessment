# Northgate Cover — Specification

This folder is the delivery specification for the technical exercise in `prueba/ENUNCIADO.md`. It was written before the implementation of each requirement. Its sections are:

- this file: scope, assumptions, acceptance criteria, error format;
- [`api-contract.md`](api-contract.md): endpoints, payloads and the error catalogue;
- `specs/`: the living behaviour specs, one folder per capability, copied from `openspec/specs/` each time a change is archived.

The work was delivered one requirement at a time with OpenSpec: each requirement was specified as a change (proposal, spec delta, design, tasks) before it was implemented, then archived into `openspec/specs/`. The archived plans are in `openspec/changes/archive/` (R01–R07, NFR1 with R02, NFR2 with R01).

## 1. Scope

**In scope:** quote creation and rating (R01), policy issue (R02), endorsement (R03), cancellation (R04), policy history (R05), search (R06), quote review rule (R07), movement traceability (NFR1), consistent errors (NFR2).

**Out of scope:** authentication and roles (one agent role is assumed), claims, billing and payment collection, changes to anything other than insured value, multiple currencies, document generation, deployment.

## 2. Assumptions

| # | Assumption | Why |
|---|---|---|
| A1 | "Today" is the server's business date in the **Europe/Madrid** time zone. Clients never send "today". | One authoritative clock avoids agents in different time zones disagreeing on date windows. |
| A2 | Amounts are `decimal` euros, rounded **half away from zero** to 2 decimals. The annual premium is rounded once at the end. Breakdown lines are shown rounded and can differ from the total by at most 0.01. | Avoids binary floating point errors; the statement asks for two decimals but not a rounding mode. |
| A3 | The 500,000 loading threshold is **strict**: 500,000.00 gets no loading, 500,000.01 does. | Statement says "above". |
| A4 | The minimum premium (150.00) applies **after** the loading. | Statement lists it as the last rating step. |
| A5 | Insured value bounds 10,000 and 2,000,000 are **inclusive** and accept at most 2 decimals. | "Between" read inclusively; euros with two decimals. |
| A6 | Start date window is **inclusive**: today through today + 60 days. | "Today or up to 60 days ahead". |
| A7 | A quote created on day D has `validUntil` = D + 30 and can be issued through the end of that day; from D + 31 it is `Expired`. | "Valid for 30 days from its creation". |
| A8 | Term end = the day before the same calendar date one year later. For a 29 February start, the term ends on 28 February of the next year. | 29 February next year does not exist; the day before 1 March is used. |
| A9 | Input validation failures return **400**; business-rule violations on well-formed input return **422**; state conflicts **409**; unknown resources **404**. A rule about one field that the agent can fix on the form (e.g. an effective date outside the term) is reported as a 400 field error even when it depends on the policy. | Lets the client tell "fix this field" from "this action is not allowed now". |
| A10 | Quote status (`Valid` / `Expired`) is **derived** when the quote is read, not stored. | Stored statuses go stale when nothing writes them. |
| A11 | Persistence is **MongoDB** through the MongoDB EF Core provider. A policy with its versions and movements is a natural single document, and append-only movements map to an array push. There are no cross-document transactions; each operation touches one document plus a counter. | User choice, see also the README. |
| A12 | A policy is `Active` from issue until its end date, even before its start date; it becomes `Cancelled` as soon as a cancellation is recorded (even with a future effective date) and `Expired` the day after its end date. Status is derived on read. | One rule for search, endorsement and cancellation checks. |
| A13 | The acting agent is identified by the `X-Agent-Id` header. It is not authenticated. | Authentication is out of scope; the header is where a real identity would come from later. |
| A14 | One agent role reviews quotes (no separate underwriter role, authentication is out of scope); the four-eyes check compares agent ids. | Keeps the review meaningful without inventing a permission system. |

## 3. Requirements and acceptance criteria

### R01 — Quote

An agent creates a quote from business name, business type, insured value and start date. The system returns the annual premium and stores the quote.

**Rating**

| AC | Given / When | Then |
|---|---|---|
| R01-AC01 | Business types are requested | Office 1.20, RetailShop 2.10, Restaurant 3.40, Workshop 4.50 |
| R01-AC02 | Office, insured value 200,000.00 | Annual premium 240.00 |
| R01-AC03 | RetailShop, 500,000.00 | 1,050.00, no loading |
| R01-AC04 | Restaurant, 600,000.00 | Base 2,040.00 + loading 204.00 = 2,244.00 |
| R01-AC05 | Office, 500,000.01 | Loading applied |
| R01-AC06 | Office, 10,000.00 | Calculated 12.00 → annual 150.00, `minimumApplied = true` |
| R01-AC07 | Workshop, 2,000,000.00 | 9,900.00 |
| R01-AC08 | Office, 123,456.25 | Base 148.15 (from 148.1475), annual 150.00 |
| R01-AC09 | Start 2026-12-15 | Term end 2027-12-14 |
| R01-AC10 | Start 2028-02-29 | Term end 2029-02-28 |

**Creation and validation** (today = 2026-12-04)

| AC | Given / When | Then |
|---|---|---|
| R01-AC11 | Restaurant "Café Lumière", 600,000.00, start 2026-12-10 | 201, premium 2,244.00, end 2027-12-09, number `Q-2026-NNNNNN`, `Location` header |
| R01-AC12 | GET the created quote | Same data returned |
| R01-AC13 | GET an unknown id | 404 `QUOTE_NOT_FOUND` |
| R01-AC14 | Business name blank, 1 char, or > 120 chars (after trim) | 400, field error on `businessName` |
| R01-AC15 | Business type missing or unknown ("Hotel") | 400, field error on `businessType` |
| R01-AC16 | Insured value 10,000.00 or 2,000,000.00 | 201 |
| R01-AC17 | Insured value 9,999.99 or 2,000,000.01 | 400, `INSURED_VALUE_OUT_OF_RANGE` on `insuredValue` |
| R01-AC18 | Insured value 50,000.123 | 400, `INSURED_VALUE_PRECISION` on `insuredValue` |
| R01-AC19 | Start 2026-12-04 or 2027-02-02 | 201 |
| R01-AC20 | Start 2026-12-03 or 2027-02-03 | 400, `START_DATE_OUT_OF_WINDOW` on `startDate` |
| R01-AC21 | Several invalid fields | 400 with one entry per invalid field |
| R01-AC22 | Quote created 2026-12-04 | `validUntil` 2027-01-03, status `Valid` |
| R01-AC23 | Same quote read on 2027-01-04 | Status `Expired` |

**Frontend**

| AC | Given / When | Then |
|---|---|---|
| R01-AC24 | Agent opens "New quote" | Business types and rates are loaded from the API |
| R01-AC25 | Agent submits valid values | Result shows quote number, premium breakdown in € with 2 decimals, term dates, expiry date |
| R01-AC26 | API returns field errors | Each message appears under its input; the values entered are kept |

### R02 — Issue

An agent issues a policy from a valid quote. The policy takes the quote's premium. (today = 2026-12-04 unless stated)

| AC | Given / When | Then |
|---|---|---|
| R02-AC01 | Valid quote (Restaurant, 600,000.00, 2,244.00, term 2026-12-10→2027-12-09) issued by `maria.lopez` | 201; policy `P-2026-NNNNNN`, status `Active`, premium in force 2,244.00, same term, `issuedBy` `maria.lopez` |
| R02-AC02 | Quote read after issue | Status `Issued`, `policyId` and `policyNumber` set |
| R02-AC03 | Quote created 2026-12-04 issued on 2027-01-04 | 422 `QUOTE_EXPIRED`, no policy created |
| R02-AC04 | Issued quote issued again | 409 `QUOTE_ALREADY_ISSUED`, existing policy unchanged |
| R02-AC05 | Two parallel issue requests for one quote | Exactly one 201, the other 409 `QUOTE_ALREADY_ISSUED` |
| R02-AC06 | Unknown quote id issued | 404 `QUOTE_NOT_FOUND` |
| R02-AC07 | Policy ending 2027-12-09 read on 2027-12-09 / 2027-12-10 | `Active` / `Expired` |
| R02-AC08 | Unknown policy id read | 404 `POLICY_NOT_FOUND` |
| R02-AC09 | `GET /api/quotes` after creating A then B | B before A; `status`, `search`, `page`, `pageSize` filter and paginate; `status=Foo` → 400 |
| R02-AC10 | Agent clicks "Issue policy" on a valid quote in the UI | Policy screen opens with number and premium in force; button absent for expired/issued quotes, with the reason shown |

### R03 — Endorsement

An agent changes the insured value of an active policy. Worked examples use a Restaurant policy at 600,000.00, premium 2,244.00, term 2026-12-10 → 2027-12-09 (365 days), today 2026-12-04. Days remaining = term end − effective date + 1. Movement amount = (new premium − old premium) × days remaining ÷ term days, rounded half away from zero.

| AC | Given / When | Then |
|---|---|---|
| R03-AC01 | Endorse to 800,000.00 effective 2027-06-10 (183 days left) | 201; premium in force 2,992.00; version 2 `Endorsement`; movement #2 +375.02 |
| R03-AC02 | Endorse to 400,000.00 effective 2027-06-10 | Premium in force 1,360.00; movement #2 −443.21 (return premium) |
| R03-AC03 | Endorse to 800,000.00 effective 2026-12-10 (start date) | Movement +748.00 (365/365) |
| R03-AC04 | Effective 2027-12-09 (last day) | Accepted, 1/365 days |
| R03-AC05 | Office 10,000.00 → 20,000.00 (both at the 150.00 minimum) | Movement 0.00 recorded, version added |
| R03-AC06 | Effective 2026-12-03 (before today) | 400 `EFFECTIVE_DATE_IN_PAST` on `effectiveDate` |
| R03-AC07 | Effective 2026-12-05 or 2027-12-10 (outside the term) | 400 `EFFECTIVE_DATE_OUTSIDE_TERM` |
| R03-AC08 | Effective before the latest change's effective date | 400 `EFFECTIVE_DATE_BEFORE_LAST_CHANGE` |
| R03-AC09 | `newInsuredValue` 2,500,000.00 / 50,000.123 | 400 `INSURED_VALUE_OUT_OF_RANGE` / `INSURED_VALUE_PRECISION` on `newInsuredValue` |
| R03-AC10 | `newInsuredValue` equal to current | 422 `ENDORSEMENT_NO_CHANGE` |
| R03-AC11 | Reason missing or < 3 characters | 400 `REASON_REQUIRED` / `REASON_LENGTH` on `reason` |
| R03-AC12 | Policy cancelled / expired | 409 `POLICY_CANCELLED` / `POLICY_EXPIRED` |
| R03-AC13 | Several endorsements sent at once | Each is 201 or 409 `CONCURRENT_MODIFICATION`; the policy has exactly one movement per 201 |
| R03-AC14 | Agent endorses from the policy page | New premium in force and an `Endorsement` row appear; field errors show under the inputs |

### R04 — Cancellation

An agent cancels an active policy. Refund = −(premium in force × days remaining ÷ term days). Same example policy as R03.

| AC | Given / When | Then |
|---|---|---|
| R04-AC01 | Cancel effective 2027-06-10 (183/365 days) | 201; status `Cancelled`; premium in force 0.00; version `Cancellation` with premium 0.00; movement −1,125.07 |
| R04-AC02 | Cancel effective 2026-12-10 (start date) | Refund −2,244.00; net premium 0.00 |
| R04-AC03 | Cancel effective 2027-12-09 (last day) | Refund −6.15 |
| R04-AC04 | Endorsed to premium 2,992.00, then cancelled effective 2027-09-01 (100/365) | Refund −819.73; earlier movements unchanged |
| R04-AC05 | Effective date in the past / outside the term / before the latest change | 400 with the same `effectiveDate` codes as R03 |
| R04-AC06 | Reason missing | 400 `REASON_REQUIRED` on `reason` |
| R04-AC07 | Cancel a cancelled policy | 409 `POLICY_CANCELLED`, no movement added |
| R04-AC08 | Endorse a cancelled policy | 409 `POLICY_CANCELLED` |
| R04-AC09 | Cancel an expired policy | 409 `POLICY_EXPIRED` |
| R04-AC10 | Agent cancels from the policy page | Asked to confirm first; afterwards status `Cancelled`, refund row shown, change forms gone |

### R05 — History

An agent opens a policy (`GET /api/policies/{id}`) and sees its versions, its premium movements and the premium in force.

| AC | Given / When | Then |
|---|---|---|
| R05-AC01 | Policy issued, endorsed (+375.02) and cancelled effective 2027-09-01 (−819.73) | Versions 1 `Issue`, 2 `Endorsement`, 3 `Cancellation` (premium 0.00) in order |
| R05-AC02 | Same policy | Movements 1–3 in order; `runningNetPremium` 2,244.00 / 2,619.02 / 1,799.29; `netPremium` 1,799.29 |
| R05-AC03 | After endorsement to 2,992.00 | `annualPremiumInForce` 2,992.00; after cancellation 0.00 |
| R05-AC04 | Each movement | Has type, effective date, amount, days remaining / term days, premium before/after, who, when, why |
| R05-AC05 | Agent opens a changed policy | Premium in force shown prominently; versions table and movements table (negative amounts highlighted, running total) |

### R06 — Search

`GET /api/policies` searches by policy number or business name (case-insensitive, any part, literal characters), filters by status, and paginates. Newest issued first.

| AC | Given / When | Then |
|---|---|---|
| R06-AC01 | Policies for "Café Lumière" and "Taller Ruiz"; search `lumi` | Only Café Lumière |
| R06-AC02 | Search `P-2026-000002` | That policy |
| R06-AC03 | Search `.*` | No regex interpretation; no results unless a name/number contains `.*` |
| R06-AC04 | One of two policies cancelled; `status=Cancelled` | Only the cancelled one |
| R06-AC05 | Today after a policy's end date; `status=Expired` / `status=Active` | Returned / not returned |
| R06-AC06 | `status=Lapsed` | 400 `STATUS_UNKNOWN` on `status` |
| R06-AC07 | 3 matches, `page=2&pageSize=2` | 1 item; `totalCount` 3; `totalPages` 2 |
| R06-AC08 | `page=0` or `pageSize=0`/`51` | 400 `PAGE_OUT_OF_RANGE` |
| R06-AC09 | Page past the end | Empty `items`, correct totals |
| R06-AC10 | Agent uses the Policies screen | Search box, status filter, paginated table linking to each policy, "no results" message |

### R07 — Review of quotes

**The rule (default, version `2026-12`).** A quote must be reviewed by a second agent before it can be issued when:

| Code | Condition | Why |
|---|---|---|
| `LARGE_SUM_INSURED` | Insured value **> 1,000,000.00** | The top half of the insurable range (10,000–2,000,000). A wrong rate or a bad risk there costs the most, and the large-value loading alone does not check the risk itself. |
| `HAZARDOUS_TRADE` | Business type **Restaurant or Workshop** and insured value **> 750,000.00** | The two highest-rated trades (kitchen fire, machinery) reach severe losses at lower sums insured, so they get a lower threshold. |

Both can apply together; the quote shows every reason that applied. The reviewer must be a **different agent** from the one who created the quote (four-eyes). A review does not extend the 30-day validity.

**Visible to the agent:** the "New quote" screen shows the active rule; a quote that needs review shows "Pending review" with each reason in plain language; the quote screen offers Approve/Reject with notes (and explains when the agent is the creator); the quote list filters by `PendingReview`, `Approved`, `Rejected`.

**How to change the rule.** The rule is configuration, not code: section `QuoteReview` in `prueba/src/backend/Northgate.Api/appsettings.json`:

```json
"QuoteReview": {
  "Enabled": true,
  "Version": "2026-12",
  "LargeSumInsuredThreshold": 1000000.00,
  "HazardousTrades": [ "Restaurant", "Workshop" ],
  "HazardousTradeThreshold": 750000.00
}
```

1. Edit the values (thresholds, trades, or `Enabled: false` to switch review off) and set a new `Version`.
2. The running API reloads `appsettings.json` automatically; the next quote uses the new rule. In a deployment, override with environment variables, e.g. `QuoteReview__LargeSumInsuredThreshold=1500000`, `QuoteReview__HazardousTrades__0=Workshop`.
3. Quotes created earlier keep the reasons and `reviewRuleVersion` recorded at creation, so every decision can be traced to the rule that produced it.

`GET /api/rating/review-rules` returns the active rule, so the UI never hard-codes it.

| AC | Given / When | Then |
|---|---|---|
| R07-AC01 | Office quote 1,200,000.00 | Status `PendingReview`, reason `LARGE_SUM_INSURED`, `reviewRuleVersion` `2026-12` |
| R07-AC02 | Workshop quote 800,000.00 | `PendingReview`, reason `HAZARDOUS_TRADE` |
| R07-AC03 | Restaurant quote 1,500,000.00 | Both reasons |
| R07-AC04 | Office 1,000,000.00 / Restaurant 750,000.00 / Restaurant 600,000.00 | No review; status `Valid` |
| R07-AC05 | Threshold changed to 500,000.00, version `2027-01` | New Office 600,000.00 quote needs review with version `2027-01`; earlier quotes unchanged |
| R07-AC06 | `Enabled: false` | No new quote needs review |
| R07-AC07 | `ana.garcia` approves a pending quote created by `maria.lopez` with notes | Status `Approved`; `reviewedBy`, `reviewedAt`, `reviewNotes` recorded; issue returns 201 |
| R07-AC08 | Pending quote rejected | Status `Rejected` (also after expiry); issue → 422 `QUOTE_REJECTED` |
| R07-AC09 | Pending quote issued | 409 `QUOTE_REVIEW_PENDING`; no policy |
| R07-AC10 | Creator reviews own quote | 422 `REVIEW_BY_CREATOR`; still `PendingReview` |
| R07-AC11 | Review a quote that needs no review / already reviewed / expired | 409 `QUOTE_REVIEW_NOT_REQUIRED` / 409 `QUOTE_ALREADY_REVIEWED` / 422 `QUOTE_EXPIRED` |
| R07-AC12 | `decision` `Maybe` / notes "ok" | 400 `DECISION_UNKNOWN` on `decision` / `NOTES_LENGTH` on `notes` |
| R07-AC13 | Pending quote read after `validUntil` | Status `Expired` |
| R07-AC14 | `status=PendingReview` list filter | Only quotes awaiting review |
| R07-AC15 | Agent creates a Workshop 800,000.00 quote in the UI | "Pending review" with the hazardous-trade explanation; no issue button; review panel for another agent |

### NFR1 — Traceability

The acting agent is sent in the `X-Agent-Id` header (2–80 characters) on every write; reads do not need it. The frontend asks for it once ("Acting as") and remembers it.

| AC | Given / When | Then |
|---|---|---|
| NFR1-AC01 | Write without `X-Agent-Id` | 400 `VALIDATION_FAILED`, field `X-Agent-Id` code `AGENT_REQUIRED` |
| NFR1-AC02 | Quote created by `maria.lopez` | `createdBy` = `maria.lopez` |
| NFR1-AC03 | Policy issued at 2026-12-04T10:00:00Z without reason | Movement #1 `Issue`, +2,244.00, effective 2026-12-10, 365/365 days, `performedBy` `maria.lopez`, `performedAt` `2026-12-04T10:00:00Z`, reason `Policy issued from quote Q-…` |
| NFR1-AC04 | Issue with reason "ok" | 400, `REASON_LENGTH` on `reason` (3–300 characters) |
| NFR1-AC05 | `PUT`/`PATCH`/`DELETE` on `/api/policies/{id}/movements/...` | 405 `METHOD_NOT_ALLOWED`; movements unchanged |
| NFR1-AC06 | Each later change (endorsement, cancellation) | Appends a movement with the next sequence number; earlier movements are byte-for-byte unchanged |
| NFR1-AC07 | Two writes race on one policy | The later save fails with 409 `CONCURRENT_MODIFICATION`; nothing is lost |


### NFR2 — Errors

Every failed response uses one format, `application/problem+json` (RFC 9457), extended with `code`, `traceId` and `errors`:

```json
{
  "type": "https://northgate.example/errors/validation-failed",
  "title": "The request has invalid fields.",
  "status": 400,
  "detail": "2 fields are invalid.",
  "code": "VALIDATION_FAILED",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00",
  "errors": [
    { "field": "insuredValue", "code": "INSURED_VALUE_OUT_OF_RANGE", "message": "Insured value must be between 10,000.00 and 2,000,000.00." },
    { "field": "startDate", "code": "START_DATE_OUT_OF_WINDOW", "message": "Start date must be between 2026-12-04 and 2027-02-02." }
  ]
}
```

| AC | Given / When | Then |
|---|---|---|
| NFR2-AC01 | Any validation failure | 400, `code` `VALIDATION_FAILED`, one `errors` entry per field |
| NFR2-AC02 | Body is not JSON, or a field has the wrong type | 400 `VALIDATION_FAILED` in the same format |
| NFR2-AC03 | Unknown resource or route | 404 in the same format, `errors` empty |
| NFR2-AC04 | Unhandled exception | 500 `INTERNAL_ERROR`, generic detail, no stack trace |
| NFR2-AC05 | Every code returned by the API | Listed in the error catalogue in `api-contract.md` |
| NFR2-AC06 | Frontend gets field errors | Shown under the matching input |
| NFR2-AC07 | Frontend gets a non-field error | Banner with `title` and `detail` |
| NFR2-AC08 | Backend unreachable or 500 | "Service unavailable" message (with `traceId` when present) and the action can be retried |
