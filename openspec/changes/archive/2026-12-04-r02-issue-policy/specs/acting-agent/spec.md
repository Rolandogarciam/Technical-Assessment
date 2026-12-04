# Spec Delta

## Purpose

Identifies which agent performed each write, so quotes, policies and premium movements can be attributed to a person without a full authentication system.

## ADDED Requirements

### Requirement: Agent identity header
Every request that creates or changes data SHALL carry the acting agent's identifier in the `X-Agent-Id` header: 2 to 80 characters after trimming. Requests without a valid header SHALL be rejected with 400 `VALIDATION_FAILED` and a field error on `X-Agent-Id`. Read requests SHALL NOT require it.

#### Scenario: Missing header on a write
- **WHEN** a quote is created without `X-Agent-Id`
- **THEN** the response is 400 with field error `AGENT_REQUIRED` on `X-Agent-Id`

#### Scenario: Header recorded
- **WHEN** agent `maria.lopez` creates a quote
- **THEN** the quote's `createdBy` is `maria.lopez`

#### Scenario: Reads need no header
- **WHEN** a quote is read without `X-Agent-Id`
- **THEN** the response is 200

### Requirement: Agent selection in the frontend
The frontend SHALL let the agent enter the name they act as, remember it in the browser, and send it on every request. Write actions SHALL be disabled until a name is set.

#### Scenario: Agent sets their name
- **WHEN** the agent types `maria.lopez` in "Acting as"
- **THEN** subsequent requests carry `X-Agent-Id: maria.lopez` and the value survives a page reload
