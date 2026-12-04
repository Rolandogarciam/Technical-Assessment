# API Contract

Base path `/api`. JSON in and out, UTF-8. Conventions:

- Dates are calendar dates `YYYY-MM-DD`; timestamps are ISO-8601 UTC (`2026-12-04T10:15:30Z`).
- Amounts are JSON numbers in euros with at most two decimals.
- Enums are strings.
- Writes (`POST`) require header `X-Agent-Id: <agent>` (2–80 characters); reads do not.
- Lists are paginated with `page` (≥ 1, default 1) and `pageSize` (1–50, default 10) and return `{ items, page, pageSize, totalCount, totalPages }`.
- Every error uses the format in [§ Errors](#errors).

## Rating

### `GET /api/rating/business-types`

`200 OK`
```json
[
  { "code": "Office",     "label": "Office",      "ratePerThousand": 1.20 },
  { "code": "RetailShop", "label": "Retail shop", "ratePerThousand": 2.10 },
  { "code": "Restaurant", "label": "Restaurant",  "ratePerThousand": 3.40 },
  { "code": "Workshop",   "label": "Workshop",    "ratePerThousand": 4.50 }
]
```

### `GET /api/rating/review-rules` (R07)

`200 OK`
```json
{
  "enabled": true,
  "version": "2026-12",
  "largeSumInsuredThreshold": 1000000.00,
  "hazardousTrades": ["Restaurant", "Workshop"],
  "hazardousTradeThreshold": 750000.00,
  "conditions": [
    { "code": "LARGE_SUM_INSURED", "description": "Insured value above 1,000,000.00." },
    { "code": "HAZARDOUS_TRADE", "description": "Restaurant or Workshop with insured value above 750,000.00." }
  ]
}
```

### `GET /api/rating/start-date-window` (R01)

The start dates a new quote accepts, from the server's business date (Europe/Madrid). The quote screen limits its calendar to this window; `POST /api/quotes` still validates.

`200 OK`
```json
{ "today": "2026-12-04", "earliest": "2026-12-04", "latest": "2027-02-02" }
```

## Quotes

### `POST /api/quotes` — create a quote (R01)

Request
```json
{
  "businessName": "Café Lumière",
  "businessType": "Restaurant",
  "insuredValue": 600000.00,
  "startDate": "2026-12-10"
}
```

`201 Created`, `Location: /api/quotes/{id}`
```json
{
  "id": "6750a1c2e4b0a1b2c3d4e5f6",
  "quoteNumber": "Q-2026-000001",
  "businessName": "Café Lumière",
  "businessType": "Restaurant",
  "insuredValue": 600000.00,
  "startDate": "2026-12-10",
  "endDate": "2027-12-09",
  "rating": {
    "ratePerThousand": 3.40,
    "basePremium": 2040.00,
    "largeValueLoadingApplied": true,
    "largeValueLoading": 204.00,
    "calculatedPremium": 2244.00,
    "minimumApplied": false,
    "annualPremium": 2244.00
  },
  "annualPremium": 2244.00,
  "createdAt": "2026-12-04T10:15:30Z",
  "validUntil": "2027-01-03",
  "status": "Valid"
}
```

| Status | When |
|---|---|
| 201 | Quote created |
| 400 `VALIDATION_FAILED` | Any field invalid, body malformed |

### `GET /api/quotes/{id}`

`200 OK` with the same body as above; `status` is `Valid` or `Expired`, worked out from `validUntil` and today.

| Status | When |
|---|---|
| 200 | Found |
| 404 `QUOTE_NOT_FOUND` | No quote with that id (including ids that are not well-formed) |

### `GET /api/quotes` — list quotes

Query: `status` (`Valid` | `Expired` | `Issued`, optional), `search` (quote number or business name, case-insensitive, optional), `page`, `pageSize`. Newest first.

`200 OK` → `{ "items": [Quote…], "page": 1, "pageSize": 10, "totalCount": 1, "totalPages": 1 }` · `400 VALIDATION_FAILED` for an unknown status or bad paging.

### `POST /api/quotes/{id}/issue` — issue a policy (R02)

Headers: `X-Agent-Id`. Body (optional): `{ "reason": "Client signed on site" }` (3–300 characters).

`201 Created`, `Location: /api/policies/{policyId}`, body = Policy (below).

| Status | When |
|---|---|
| 201 | Policy issued |
| 400 `VALIDATION_FAILED` | Missing agent, bad reason |
| 404 `QUOTE_NOT_FOUND` | Unknown quote |
| 409 `QUOTE_ALREADY_ISSUED` | The quote already became a policy |
| 422 `QUOTE_EXPIRED` | Today is after `validUntil` |

Quote bodies now also carry `createdBy`, `policyId` and `policyNumber` (null until issued); `status` may be `Issued`.

| Status | When (issue) |
|---|---|
| 409 `QUOTE_REVIEW_PENDING` | The quote needs review and has not been approved (R07) |
| 422 `QUOTE_REJECTED` | The quote's review was rejected (R07) |

### Review fields on quotes (R07)

```json
"review": {
  "required": true,
  "ruleVersion": "2026-12",
  "reasons": [ { "code": "HAZARDOUS_TRADE", "message": "Workshop with insured value above 750,000.00: high-hazard trades need a second check." } ],
  "decision": "Approved",
  "reviewedBy": "ana.garcia",
  "reviewedAt": "2026-12-04T11:00:00Z",
  "notes": "Sprinklers verified"
}
```
`decision`, `reviewedBy`, `reviewedAt`, `notes` are null until reviewed. Quote `status` is one of `Valid`, `PendingReview`, `Approved`, `Rejected`, `Expired`, `Issued` (precedence: Issued > Rejected > Expired > PendingReview > Approved > Valid). The list filter accepts all of them.

### `POST /api/quotes/{id}/review` — approve or reject (R07)

Headers: `X-Agent-Id` (must differ from the quote's `createdBy`). Body:
```json
{ "decision": "Approve", "notes": "Sprinklers verified" }
```
`200 OK` with the updated quote.

| Status | When |
|---|---|
| 200 | Decision recorded |
| 400 `VALIDATION_FAILED` | `DECISION_REQUIRED` / `DECISION_UNKNOWN` on `decision`, `NOTES_LENGTH` on `notes`, missing agent |
| 404 `QUOTE_NOT_FOUND` | Unknown quote |
| 409 `QUOTE_REVIEW_NOT_REQUIRED` | The quote does not need review |
| 409 `QUOTE_ALREADY_REVIEWED` | A decision was already recorded |
| 409 `QUOTE_ALREADY_ISSUED` | The quote is already a policy |
| 422 `QUOTE_EXPIRED` | The quote's validity ended |
| 422 `REVIEW_BY_CREATOR` | The reviewer created the quote |

## Policies

### `GET /api/policies` — search policies (R06)

Query: `search` (policy number or business name, case-insensitive, optional), `status` (`Active` | `Cancelled` | `Expired`, optional), `page`, `pageSize`. Newest issued first.

`200 OK`
```json
{
  "items": [
    { "id": "6750b2…", "policyNumber": "P-2026-000001", "businessName": "Café Lumière", "businessType": "Restaurant",
      "startDate": "2026-12-10", "endDate": "2027-12-09", "status": "Active", "insuredValue": 600000.00,
      "annualPremiumInForce": 2244.00, "issuedAt": "2026-12-04T10:00:00Z" }
  ],
  "page": 1, "pageSize": 10, "totalCount": 1, "totalPages": 1
}
```
`400 VALIDATION_FAILED` with `STATUS_UNKNOWN` or `PAGE_OUT_OF_RANGE`.

### `GET /api/policies/{id}` (R02, R05)

```json
{
  "id": "6750b2…",
  "policyNumber": "P-2026-000001",
  "quoteId": "6750a1…",
  "quoteNumber": "Q-2026-000001",
  "businessName": "Café Lumière",
  "businessType": "Restaurant",
  "startDate": "2026-12-10",
  "endDate": "2027-12-09",
  "totalTermDays": 365,
  "status": "Active",
  "insuredValue": 600000.00,
  "annualPremiumInForce": 2244.00,
  "netPremium": 2244.00,
  "issuedAt": "2026-12-04T10:00:00Z",
  "issuedBy": "maria.lopez",
  "cancellation": null,
  "versions": [
    { "versionNumber": 1, "type": "Issue", "effectiveDate": "2026-12-10", "insuredValue": 600000.00,
      "annualPremium": 2244.00, "recordedAt": "2026-12-04T10:00:00Z", "recordedBy": "maria.lopez", "reason": "Policy issued from quote Q-2026-000001" }
  ],
  "movements": [
    { "sequence": 1, "type": "Issue", "effectiveDate": "2026-12-10", "daysRemaining": 365, "totalTermDays": 365,
      "annualPremiumBefore": 0.00, "annualPremiumAfter": 2244.00, "amount": 2244.00, "runningNetPremium": 2244.00,
      "performedBy": "maria.lopez", "performedAt": "2026-12-04T10:00:00Z", "reason": "Policy issued from quote Q-2026-000001" }
  ]
}
```

`status`: `Active` | `Cancelled` | `Expired`. `annualPremiumInForce` is the latest version's annual premium (0 once cancelled). `netPremium` is the sum of all movement amounts. `versions` are ordered by `versionNumber`, `movements` by `sequence`; `runningNetPremium` is the cumulative sum up to that movement, so the last one equals `netPremium` (R05).

| Status | When |
|---|---|
| 200 | Found |
| 404 `POLICY_NOT_FOUND` | Unknown policy |

### `POST /api/policies/{id}/endorsements` — change insured value (R03)

Headers: `X-Agent-Id`. Body:
```json
{ "newInsuredValue": 800000.00, "effectiveDate": "2027-06-10", "reason": "New kitchen equipment" }
```
`201 Created`, `Location: /api/policies/{id}`, body = updated Policy with a new `Endorsement` version and movement:
```json
{ "sequence": 2, "type": "Endorsement", "effectiveDate": "2027-06-10", "daysRemaining": 183, "totalTermDays": 365,
  "annualPremiumBefore": 2244.00, "annualPremiumAfter": 2992.00, "amount": 375.02,
  "performedBy": "maria.lopez", "performedAt": "2026-12-04T10:00:00Z", "reason": "New kitchen equipment" }
```

| Status | When |
|---|---|
| 201 | Endorsed |
| 400 `VALIDATION_FAILED` | Field errors on `newInsuredValue`, `effectiveDate`, `reason`, or missing agent |
| 404 `POLICY_NOT_FOUND` | Unknown policy |
| 409 `POLICY_CANCELLED` / `POLICY_EXPIRED` | Policy is not active |
| 409 `CONCURRENT_MODIFICATION` | Another change was saved first |
| 422 `ENDORSEMENT_NO_CHANGE` | New value equals the current insured value |

### `POST /api/policies/{id}/cancellation` — cancel a policy (R04)

Headers: `X-Agent-Id`. Body:
```json
{ "effectiveDate": "2027-06-10", "reason": "Business closed" }
```
`201 Created`, `Location: /api/policies/{id}`, body = Policy with `status: "Cancelled"`, `annualPremiumInForce: 0`, a `Cancellation` version and movement, and:
```json
"cancellation": { "effectiveDate": "2027-06-10", "refund": -1125.07, "cancelledAt": "2026-12-04T10:00:00Z", "cancelledBy": "maria.lopez", "reason": "Business closed" }
```
(`cancellation` is `null` for policies that are not cancelled.)

| Status | When |
|---|---|
| 201 | Cancelled |
| 400 `VALIDATION_FAILED` | Field errors on `effectiveDate`, `reason`, or missing agent |
| 404 `POLICY_NOT_FOUND` | Unknown policy |
| 409 `POLICY_CANCELLED` / `POLICY_EXPIRED` | Policy is not active |
| 409 `CONCURRENT_MODIFICATION` | Another change was saved first |

Movements have no update or delete endpoint: any `PUT`/`PATCH`/`DELETE` under `/api/policies/{id}/movements` returns 405 `METHOD_NOT_ALLOWED`.

## Errors

Content type `application/problem+json`.

| Field | Type | Meaning |
|---|---|---|
| `type` | string (URI) | Identifies the error kind; stable per `code` |
| `title` | string | Short human summary |
| `status` | int | HTTP status, repeated |
| `detail` | string | Human explanation of this occurrence |
| `code` | string | Stable machine code, UPPER_SNAKE_CASE — clients switch on this |
| `traceId` | string | Correlates with server logs |
| `errors` | array | `{ field, code, message }` per invalid field; empty otherwise |

`field` uses the request's JSON property name (camelCase).

### Error catalogue

| `code` | Status | Meaning |
|---|---|---|
| `VALIDATION_FAILED` | 400 | One or more fields are invalid, or the body could not be read. See `errors`. |
| `QUOTE_NOT_FOUND` | 404 | No quote has this id. |
| `POLICY_NOT_FOUND` | 404 | No policy has this id. |
| `QUOTE_ALREADY_ISSUED` | 409 | The quote already produced a policy (a quote becomes at most one policy). |
| `QUOTE_EXPIRED` | 422 | The quote's validity ended; create a new quote. |
| `POLICY_CANCELLED` | 409 | The policy is cancelled; it cannot be endorsed or cancelled again. |
| `POLICY_EXPIRED` | 409 | The policy's term has ended. |
| `ENDORSEMENT_NO_CHANGE` | 422 | The new insured value equals the current one. |
| `QUOTE_REVIEW_PENDING` | 409 | The quote must be approved before it can be issued. |
| `QUOTE_REJECTED` | 422 | The quote was rejected in review and cannot be issued. |
| `QUOTE_REVIEW_NOT_REQUIRED` | 409 | The quote does not need review. |
| `QUOTE_ALREADY_REVIEWED` | 409 | The quote already has a review decision. |
| `REVIEW_BY_CREATOR` | 422 | The agent who created a quote cannot review it. |
| `CONCURRENT_MODIFICATION` | 409 | Another change to the same record was saved first; reload and retry. |
| `NOT_FOUND` | 404 | No endpoint matches the route. |
| `METHOD_NOT_ALLOWED` | 405 | The route exists but not for this HTTP method. |
| `UNSUPPORTED_MEDIA_TYPE` | 415 | The body is not sent as `application/json`. |
| `INTERNAL_ERROR` | 500 | Unexpected server failure. No internals are exposed. |

### Field error codes

| Field | `code` | Rule |
|---|---|---|
| `businessName` | `BUSINESS_NAME_REQUIRED` | Missing or blank |
| `businessName` | `BUSINESS_NAME_LENGTH` | Trimmed length not within 2–120 |
| `businessType` | `BUSINESS_TYPE_REQUIRED` | Missing |
| `businessType` | `BUSINESS_TYPE_UNKNOWN` | Not one of the listed codes |
| `insuredValue` | `INSURED_VALUE_REQUIRED` | Missing |
| `insuredValue` | `INSURED_VALUE_OUT_OF_RANGE` | Not within 10,000.00–2,000,000.00 |
| `insuredValue` | `INSURED_VALUE_PRECISION` | More than two decimals |
| `startDate` | `START_DATE_REQUIRED` | Missing |
| `startDate` | `START_DATE_OUT_OF_WINDOW` | Not within today–today + 60 days |
| `newInsuredValue` | `INSURED_VALUE_REQUIRED` / `INSURED_VALUE_OUT_OF_RANGE` / `INSURED_VALUE_PRECISION` | Same rules as `insuredValue` |
| `effectiveDate` | `EFFECTIVE_DATE_REQUIRED` | Missing |
| `effectiveDate` | `EFFECTIVE_DATE_IN_PAST` | Before today |
| `effectiveDate` | `EFFECTIVE_DATE_OUTSIDE_TERM` | Not within the policy term |
| `effectiveDate` | `EFFECTIVE_DATE_BEFORE_LAST_CHANGE` | Before the effective date of the latest version |
| `decision` | `DECISION_REQUIRED` / `DECISION_UNKNOWN` | Missing, or not `Approve`/`Reject` |
| `notes` | `NOTES_LENGTH` | Missing or not within 3–300 characters |
| `reason` | `REASON_REQUIRED` | Missing where required |
| `X-Agent-Id` | `AGENT_REQUIRED` | Header missing or blank on a write |
| `X-Agent-Id` | `AGENT_LENGTH` | Not within 2–80 characters |
| `reason` | `REASON_LENGTH` | Given but not within 3–300 characters (required for endorsements and cancellations) |
| `status` | `STATUS_UNKNOWN` | List filter is not an allowed value |
| `page` / `pageSize` | `PAGE_OUT_OF_RANGE` | `page` < 1 or `pageSize` not within 1–50 |
| *(any)* | `INVALID_FORMAT` | Value has the wrong JSON type or format (e.g. text for a number, a date that is not `YYYY-MM-DD`) |
