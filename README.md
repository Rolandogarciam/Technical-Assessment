# Technical Assessment — Submission

This repository is your submission. Fill in this README, the questionnaire answers, and the technical exercise, then send us the repository URL.

## Before you start

- **The repository will be public.** Do not include any confidential information, in particular nothing that belongs to your current or previous employers.
- **Do not include your CV** or personal data (phone, address, national ID). Your CV is sent to us separately.
- **AI use.** The questionnaire is solved individually and without AI tools. The technical exercise requires AI tools, working from a specification. Declare what you used in the sections below.
- You are responsible for everything you deliver. In the interview you will be asked to explain it.

## What to deliver and where

| Part | Where | Indicative time |
|------|-------|-----------------|
| Questionnaire (16 scenarios) | Answers go in `cuestionario/respuestas.md`; the scenarios are in `cuestionario/PREGUNTAS.md` | 2-3 hours |
| Technical exercise | Statement in `prueba/ENUNCIADO.md`; your specification in `prueba/especificacion/`, backend code in `prueba/src/backend/`, frontend code in `prueba/src/frontend/`, tests in `prueba/tests/` | about 4 hours |
| This README | Complete every section below | included above |
| **Total** | | **about 6-7 hours** |

Use your own pace: commit as you work. Your commit history is part of what we read.

---

## AI tools used

List every AI tool you used (name, model or version if known) and for what: specification, code, tests, questionnaire, review.

I used **Claude Code** with the **Claude Opus 5.5** model, together with **OpenSpec** and **Skills**, for the specification, code, tests and review. No multi-agent or agentic setup was needed: that combination was enough.

- **OpenSpec:** each requirement (R01–R07) was written as a spec with acceptance criteria before any code.
- **Skills:** guidance for .NET Web API, Angular, MongoDB, clean code and testing (`.agents/skills/`, `.claude/skills/`).
- **Questionnaire:** answered on my own, without AI.

## Specification summary

Summarize your specification for the technical exercise: scope, the main requirements, and the assumptions you made.

The full spec is in [`prueba/especificacion/`](prueba/especificacion/README.md), and the API contract is in [`api-contract.md`](prueba/especificacion/api-contract.md).

- **Scope:** all of R01–R07, NFR1 and NFR2. Authentication, billing and claims are out of scope.
- **Main requirements:** quote with the rating rules, issue a policy (one per quote), endorse and cancel with pro-rata movements, policy history, search with filters and paging, and a review rule for large or risky quotes.
- **Key assumptions:**
  - Amounts are rounded half away from zero to 2 decimals.
  - Range bounds are inclusive.
  - The acting agent comes from the `X-Agent-Id` header.

## Decisions taken

The significant decisions you made, and why.

- **MongoDB:** a policy with its versions and movements fits naturally in one document, so every write is atomic.
- **Pure domain layer:** rating, pro-rata and review rules have no dependencies, so they are easy to test.
- **Append-only movements:** they can't be edited or deleted, and concurrent changes return 409 (traceability).
- **Status derived on read:** quote and policy status never goes stale.
- **One error format:** every error is `problem+json` with a `code` and per-field `errors`, shown under the matching field in the UI.
- **Review rule in configuration:** the rule is in `appsettings.json` and versioned, so it can change without a release.

## Options discarded

What you considered and rejected, and the reason.

- **Separate collection for movements:** it would need multi-document transactions.
- **Storing status:** it goes stale when nothing updates it.
- **Hard-coded review rule:** changing it would need a release.
- **Review rule in the DB with an admin screen:** it needs authorization, which is out of scope.
- **Separate underwriter role:** a check that the reviewer is a different agent is enough without authentication.

## Corrections made to AI output

Concrete cases where AI-generated output was wrong, incomplete, or contradicted your specification, what you did about it, and how you detected it.

- **Filters not working:** some list filters returned wrong results. I found it while testing the screens and fixed the filter queries.
- **Date field without limits:** the date picker had no maximum limits, so agents could pick dates the rules don't allow. I added the min/max limits from the spec.
- **Extra view:** the AI generated a view that wasn't in the spec. I removed it.

## How to run the tests

How to run the backend tests, the frontend tests, and any integration tests.

How to run the backend and the frontend **together**, step by step, from a clean checkout.

**Prerequisites:** .NET SDK 11, Node.js 24, and MongoDB running on `localhost:27017` (only needed to run the app).

**Tests** (unit tests in `prueba/tests/Northgate.Domain.Tests`, API integration tests in `prueba/tests/Northgate.Api.Tests`, frontend `*.spec.ts` next to each component):
```bash
cd prueba/src/backend && dotnet test Northgate.sln   # no MongoDB needed: it uses an embedded one
cd prueba/src/frontend && npm ci && npm test
```

**Run the app:**
1. Start MongoDB.
2. Start the API (on `http://localhost:5095`):
   ```bash
   cd prueba/src/backend && dotnet run --project Northgate.Api
   ```
3. Start the frontend:
   ```bash
   cd prueba/src/frontend && npm ci && npm start
   ```
4. Open `http://localhost:4200` and enter your agent name in **"Acting as"**.

## Observations

Known limits of your solution, what you would do with more time, and anything else the reader should know.

- **Agent identity is not authenticated:** it is a header, so the four-eyes review is a process check only.
- **No end-to-end browser tests yet.**
- **With more time:**
  - Real authentication, docker-compose, CI, and Playwright end-to-end tests.
  - A dynamic, flexible rules engine: business and review rules stored as documents in MongoDB, so they can be added or changed without touching code.
