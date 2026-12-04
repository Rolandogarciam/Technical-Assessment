# api-errors Specification

## Purpose

Gives every API failure one consistent, machine-readable shape, and defines how the agent frontend presents it, so clients can react to errors by code instead of parsing text.

## Requirements

### Requirement: Single error format
Every failed API response (validation, business rule, not found, conflict, unexpected) SHALL use content type `application/problem+json` (RFC 9457) with fields `type`, `title`, `status`, `detail`, `code` (stable UPPER_SNAKE_CASE identifier), `traceId`, and `errors` (array of `{ field, code, message }`, empty when not field-related).

#### Scenario: Validation failure shape
- **WHEN** a quote is submitted with insured value 5,000 and start date in the past
- **THEN** the response is 400 with `code` `VALIDATION_FAILED` and `errors` containing one entry for `insuredValue` and one for `startDate`, each with its own `code` and `message`

#### Scenario: Not found shape
- **WHEN** a missing quote is requested
- **THEN** the response is 404 with `code` `QUOTE_NOT_FOUND` and an empty `errors` array

#### Scenario: Malformed body
- **WHEN** the request body is not valid JSON or a field has the wrong type
- **THEN** the response is 400 with `code` `VALIDATION_FAILED` in the same format

#### Scenario: Unexpected failure
- **WHEN** an unhandled exception occurs
- **THEN** the response is 500 with `code` `INTERNAL_ERROR`, a generic `detail`, and no stack trace or internal details

### Requirement: Status code mapping
The API SHALL use 400 for input validation failures, 404 for unknown resources, 409 for state conflicts, 422 for business-rule violations on valid input, and 500 for unexpected errors.

#### Scenario: Validation uses 400
- **WHEN** an input fails a field rule
- **THEN** the status is 400

### Requirement: Error code catalogue
Every error and field-error code SHALL be documented in the specification's error catalogue, and codes SHALL NOT change meaning once published.

#### Scenario: Codes are documented
- **WHEN** a reviewer reads `prueba/especificacion/`
- **THEN** every code returned by the R01 endpoints appears in the error catalogue with its status and meaning

### Requirement: Frontend error presentation
The frontend SHALL show field errors next to the matching input, show non-field errors in a visible message area with the `title` and `detail`, show a generic message with the `traceId` for 500 or network failures, and never show raw JSON.

#### Scenario: Field error displayed inline
- **WHEN** the API returns a field error for `startDate`
- **THEN** the start date input is marked invalid and shows the error message

#### Scenario: API unreachable
- **WHEN** the backend cannot be reached
- **THEN** the agent sees a message saying the service is unavailable and can retry
