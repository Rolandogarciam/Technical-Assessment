# Answers

Write each answer under the block with the same id. Decision first, then reasoning. Do not copy the scenario back; use its figures and constraints.

---

## Q01
*About 200 words.*

I'd fix this at the database level and keep the application unchanged. Nothing was deployed, yet the query got slow suddenly and only for the largest customers. That pattern most often means SQL Server switched to a worse query plan, for example after a statistics update or a plan recompile picked up a heavy customer's parameters.

**First check:** compare this query's plans from before and after Monday in Query Store, along with wait stats. If a plan changed, I force the last good one. That takes minutes and can be undone. Even so, without a covering index a customer with 200,000+ orders means scanning and sorting that many rows on every search.

**Then the real fix:** one composite index on (`customer_id`, `status`, `created_at` DESC), including only the columns the screen shows, built online at a quiet time and tested on a production copy first. I also make sure the screen pages its results (TOP/OFFSET), so it never sorts 200,000 rows to show 50. Three developers: one on diagnosis, one on the index script and rollback, one on paging and testing with the largest customers.

**Postpone:** partitioning, archiving old orders, caching and read replicas. All are bigger than the problem and too risky before Thursday.

---

## Q02
*Write the message itself, 120-200 words.*

I wanted to provide a quick update on a service degradation affecting document uploads.

Since approximately 14:10 today, we have seen intermittent upload failures, with less than 35% of uploads resulting in a failed status. We are prioritising this issue as many employees use this service and Friday's 17:00 payroll processing deadline is coming up.

At the moment, the issue appears to be related to storage capacity, although we are still working to confirm this. If an employee receives an error while uploading a document, they can retry the upload. We would appreciate any incidents continuing to be reported, as this will help with monitoring, investigation, and resolution ahead of the payroll deadline.

We expect to confirm the root cause within the next hour. As we continue our investigation, we are prepared to implement a configuration change if required, which is expected to take approximately one hour to implement, test, and deploy. Once completed, we expect the service to be fully restored, subject to successful validation.

As a contingency, a request has also been raised with the Infrastructure team to provide additional capacity if this is confirmed to be the cause of the disruption. This recovery option would typically take up to one business day to complete.

Based on our current assessment, we remain confident that the issue can be resolved before Friday's payroll processing deadline, and at this stage we do not anticipate any impact to payroll.

I'll keep you posted and send another update within two hours.

Best regards,

---

## Q03
*About 250 words.*

One deployable backend, organised internally by business area (a modular monolith), on a single relational database. In front of it goes a managed API gateway. Behind it sits a background worker for document generation. That's two things to deploy and one database, which six people can run.

The constraint that matters most isn't the 15 APIs. It's four backend developers, one QA engineer and five months. Every service we split off costs a pipeline, monitoring, a contract to keep stable and a new way to fail in production. With 99.9% we can be down about 43 minutes a month. I'd get there with two or more instances behind a load balancer, zero-downtime slot deployments and a managed database with zone redundancy, not by spreading risk over many services.

The gateway does the partner-facing work: API keys or OAuth per partner, rate limits, versioned routes, usage reports. The SPA calls the same application through its own route group, so partner contracts and UI needs don't get in each other's way.

Pricing changes every week, so it lives in its own module with a narrow interface and a large set of example-based tests. The goal is to release a pricing change any day with confidence. Document generation is slow and heavy, so it runs in the worker off a queue and can be deployed separately.

What I give up is scaling or releasing one API on its own. I'm also betting the team can keep module boundaries clean, so I'd enforce them with architecture tests.

Microservices and a separate backend-for-frontend are out for this team size. If one partner's traffic dwarfs the rest, or pricing releases start colliding with everything else, pricing becomes the first separate service.

---

## Q04
*About 200-250 words.*

It hurts most in the discount calculation. The same rules exist in C# and TypeScript, they change twice a month, and three defects last quarter came from the two copies disagreeing. Long classes are annoying. Duplicated business rules are what's actually costing us.

So discounts get exactly one home: the API. I'd move the rules out of `OrderService` into a plain `DiscountPolicy` class with no EF Core, no `HttpClient`, nothing but inputs and a result. The product owner gives us real examples for each rule change, and those become xUnit theory cases before anyone writes code. The order and quote responses return the calculated discount lines, and Angular only displays them. Its copy of the logic gets deleted.

`OrderService` then becomes a coordinator. Validation moves to validators, the two external services sit behind typed clients registered with `IHttpClientFactory` (with timeouts), and email goes out from a background handler after the order is saved. In Angular, the HTTP calls move to a service and the discount display reads from the API response.

I'd deliberately leave the rest of the 1,400-line component alone for now. It's ugly, but it isn't where the defects come from, and splitting it would use time we need for the rules. I'd also keep `DbContext` directly in the coordinator instead of adding repositories; EF Core already gives us that abstraction.

If users need to see discounts update while typing and a round trip feels slow, I'd look at sending the rules to the client as versioned data. If the defects turn out to come from misread requirements, I'd fix refinement before touching code.

---

## Q05
*About 250 words.*

I won't commit 34 points with a velocity of 30 and eight days left. I'd split the story and commit one thin slice of about 13 points that works end to end, plus a small spike on malware scanning.

The first question for the product owner: which document does a supplier need before registration can move forward, and who looks at it? That defines the slice. The second, for the sponsor before planning closes: will "the upload feature" mean a supplier uploading a real document in a demo environment? I'd rather settle that now than at the review.

Slices:

1. A supplier uploads one required document, and an internal user can see it in a list. **Committed.**
2. All required document types, with a checklist showing what's still missing.
3. Malware scanning before internal users can download anything. **Spike this sprint** (3 points) to choose the service and estimate it.
4. Approval and rejection, once the product owner names the approver.
5. Large files, multiple files at once, resumable uploads.

Previews and drag-and-drop are out until someone asks for them.

Acceptance criteria for slice 1:

- Given a registered supplier, when they upload a PDF or JPG under 5 MB, the file is saved and appears in their list with name, upload date and status "Received".
- Given a file of another type or over 5 MB, the upload is refused with a message naming the allowed types and size, and nothing is saved.
- Given an upload that fails partway, the supplier sees a clear error, can retry, and no broken entry appears.
- An internal user can see each supplier's uploaded documents; one supplier can never see another's.
- Until scanning exists, the feature runs only in the demo environment.

If security says unscanned files can't be stored anywhere, scanning becomes part of slice 1 and the internal list moves to the next sprint.

---

## Q06
*About 200-250 words.*

I think the partner integration is starving the thread pool, and I'd confirm that before changing anything else. The symptoms fit: CPU under 40%, no exceptions, threads climbing, socket errors, and it fixes itself once the partner speeds up again. Rough numbers back it up. Each instance takes about 200 requests a second; if every one waits 250 ms on the partner, that's about 50 in flight. When the partner slows to 4 seconds, it's about 800. If any of that code blocks with `.Result` or creates its own `HttpClient`, the pool runs dry and everything queues behind it, including requests that never touch the partner.

During the next peak, one person runs `dotnet-counters` on one instance (thread-pool queue length, thread count, active HTTP connections) and takes a dump while latency is up. The stacks will tell us whether threads are waiting on the partner. Another person reads the new code looking for blocking calls, how the client is built, and the timeout.

For containment, I'd keep the release and turn the partner call into something that can't take the service down: a typed client from `IHttpClientFactory`, a timeout of about 1.5 seconds, a concurrency limit and a circuit breaker, with a "partner unavailable, try later" response when it trips. All of it behind a flag so we can switch the partner call off without touching the regulatory change.

Scaling out to more instances would only hide the problem. Optimising the mapping layer can wait, because CPU says it isn't the issue.

If the dump shows threads waiting on a lock or on the database instead, I'd go there. If socket errors continue after pooling, I'd look at outbound connection limits on the platform.

---

## Q07
*Write the message itself, 120-200 words.*

Hi team,

I've read the thread and I don't disagree. The state code slows us down every day, and being two majors behind is a risk of its own. But doing both next sprint, three weeks before the client release, isn't something I can sign off on. A new state library and two framework upgrades touch nearly every screen at once. If something breaks late, we won't have time to find it, and the client release is the one date we can't move.

Here's my counter-proposal:

- Two volunteers start the first major upgrade on a branch now, as a timeboxed experiment. It doesn't merge until after the release, but we'll know what breaks.
- Everyone else stays on release work. If you touch a painful piece of state code for a ticket, clean it up as part of that ticket.
- Each of you adds your top three pain points to a shared doc this week.
- The first sprint after the release goes to the upgrade, and we use the pain-point list to pick which screens move to the new state approach first.

Push back on Thursday if you think this misses something.

---

## Q08
*About 200-250 words.*

I'd stop treating orders as app state that we keep in sync by hand. They're server data, and the app should manage them as a cache. Concretely: TanStack Query for Angular for anything that comes from the API, the router for filters and the selected order, and a small signal-based service for the notification counter.

The stale data comes from each screen holding its own copy of an order in a `BehaviorSubject` and deciding on its own when to refresh. With a query cache, the list, detail and dashboard all read the same cached query. When a user acts on one screen, the mutation invalidates the affected queries and every screen showing them refetches. When a server push says an order changed, we invalidate that order's query in the same way. Filters and the selected id sit in the URL, so a refresh or a shared link restores the screen without extra code.

For two developers this means writing much less code. The junior developer learns one pattern: fetch with a query, change with a mutation, invalidate the right keys. That scales to 40 screens far better than hand-made services, and a lint rule can stop new `BehaviorSubject` stores from showing up.

What I give up is a single place to see all client state and NgRx's debugging tools, and the Angular adapter is younger than the React one. I'm also skipping NgRx Store, which is a lot of ceremony for two people.

If the app starts holding complex client-only state, like multi-step drafts or offline edits, I'd add NgRx SignalStore for that part. If the Angular adapter proves unstable, SignalStore with entity collections replaces it.

---

## Q09
*About 250-300 words.*

The strategy is: protect first, move as-is second, modernise last, in that order. No big rewrite. With eight developers, no tests and 400 stored procedures, a rewrite wouldn't finish in 12 months, and we'd be cutting over something nobody can verify.

**Months 1 to 3: make it safe to change.** Map every integration, scheduled job, file share and linked server. Write characterisation tests for the six integrations and the two incident-heavy modules: feed real inputs, record today's outputs, and fail if they change. Set up a pipeline that builds and deploys the current app, and record performance and error baselines.

**Months 3 to 7: move it.** The app goes to Windows-based App Service or VMs, still on .NET Framework. The database goes to Azure SQL Managed Instance, so the stored procedures barely change. Set up hybrid connectivity early, since some integrations will probably need it. Rehearse the cutover at least twice using replication, until the switch takes well under the two hours we're allowed per quarter.

**Months 7 to 12: improve it.** Put a routing layer in front of the app and rebuild the module that fails often and changes monthly on modern .NET, with its rules covered by tests. It reads the same database at first. The other unstable module comes next if there's time left.

The point of no return is the day we shut down replication back to on-premises and release the old servers and licences. Until then, rollback is a planned cutover in reverse. I'd keep that option for a month after go-live.

I'd drop upgrading to modern .NET before the move, rewriting stored procedures, and splitting the database. They add risk without getting us to the cloud any sooner. If the inventory shows CLR assemblies, cross-database queries Managed Instance can't support, or integrations tied to on-premises hardware, the database goes to VMs and the timeline gets revisited.

---

## Q10
*About 200-250 words.*

Azure SQL Database, with one events table. The columns every event shares get real columns, and the per-type attributes go in a JSON column.

20 million events a month sounds like a lot, but it's only about 8 writes a second on average. At around 1 KB each, that's roughly 20 GB a month, or about 240 GB a year. A General Purpose vCore database with a few cores handles that and stays well under 2,500 EUR a month, with room for backups and a test copy.

The clustered key is (`CustomerId`, `OccurredAt` DESC, `EventId`). "Last 50 events for this customer", which is 95% of the reads, becomes one index seek that reads 50 neighbouring rows. The nightly report joins straight to the customer table with ordinary SQL, which the team already writes well. Event type is a column, so each of the 30 types can be validated against its own JSON schema in the application. If an attribute ever needs filtering, it gets a computed column and an index. Monthly partitions let us compress or drop old months cheaply once someone agrees on a retention period, which they need to.

What I give up is effortless global scale-out and Cosmos DB's change feed.

I'd discard Cosmos DB for now. It handles the read pattern well, but the nightly join would need an export pipeline and the team would be learning a new database for a problem they can already solve. A separate table per type or an attribute-value table would make simple reads complicated.

If volume grows by an order of magnitude, or the timeline has to be served from several regions with very low latency, I'd move the hot path to Cosmos DB and keep SQL for the reporting copy.

---

## Q11
*About 250-300 words.*

Compliance leads. If a dispute comes up in year six and the record is missing, nothing else we got right will matter. But the other concerns shape how we meet it. Latency is protected by keeping capture off the request path, cost by keeping payloads out of the logging platform, and privacy by encrypting what we can't drop.

Before building anything, I'd spend one meeting with the auditor and the privacy officer to agree on exactly what "every request and response" covers. Do headers, auth tokens and health checks count? I'd want that agreement in writing.

In the service, a middleware enables request buffering, copies the request and response bodies, and writes a record (ids, timestamps, status, bodies) into a bounded in-memory channel. A background service sends batches to Event Hubs. The request returns without waiting for any of this. Event Hubs Capture writes compressed files to blob storage with a seven-year immutability policy, and lifecycle rules move them to the archive tier after 30 days. That's cheap per terabyte, unlike a log platform that bills by ingestion. A daily manifest of record hashes is stored separately, so we can show a record hasn't been altered.

For privacy, names and national IDs are encrypted with envelope encryption, using keys in Key Vault and one data key per customer. Access goes through a logged, approved dispute procedure. Everything the auditor didn't ask for is stripped before storage. Normal application logs carry only the correlation id and the hash.

If Event Hubs is unreachable, records go to a local disk buffer and someone gets paged. What happens when that buffer fills is a decision for compliance, and I'd make them take it explicitly.

I'd rule out sampling, synchronous writes to a database, and sending payloads to Application Insights. If the auditor accepts hashes plus business records, or privacy requires deleting one person's data on request, the design changes: per-customer keys already make deletion by destroying the key possible.

---

## Q12
*About 250 words.*

I'd start with data, not a decision. Neither stakeholder has said anything incompatible yet. Sales wants speed, and compliance only cares about orders above 50,000.

In the first two or three days I'd pull six months of purchase orders and answer three questions. What share of orders, and of lost deals, are above 50,000? Where do the three days actually go: waiting for someone to open the request, or real review? Who approves today, and how often are they unavailable? Then I'd put sales, compliance and the product owner in one room with those numbers.

The "skip approval" checkbox is out. It lets anyone bypass a control compliance has explicitly required, and it would be an audit finding the first time someone used it.

Requirements I'd expect to write:

- Orders at or below 50,000 that meet defined rules (existing customer, standard terms, discount within band) are approved automatically and recorded.
- Orders above 50,000 require approval by two distinct authorised approvers, in parallel, neither being the requester.
- Approvers get an immediate notification with a one-click approve or reject; unanswered requests escalate to a backup approver after four working hours.
- Non-functional: every approval decision is written to a tamper-evident audit log with user, time, amount and rule version.
- Non-functional: the threshold and auto-approval rules are configurable by compliance without a release.
- Non-functional: median cycle time for orders above 50,000 is under one business day, and the team can see it on a report.

Plan: week one, auto-approval and audit log; week two, parallel approval and notifications; week three, escalation, reporting and hardening.

If most lost deals turn out to be above 50,000, parallel approval and escalation move to week one. If compliance won't accept automatic approval at all, we stay with fast manual approval only.

---

## Q13
*Write the note itself, 120-200 words.*

My recommendation is to delay partner B's go-live by two weeks,

The reason is risk we can already measure. Our last three releases caused four integration defects and about 120 hours of support. Adding a second partner means every release can break two integrations instead of one, and partner B would see those failures in their first weeks with us.

With the two weeks, two developers (about 80 hours) would build automatic checks that block any release that breaks a partner's integration before it goes out. That costs less than the support time we lost over the last three releases, and it protects every partner we add after this one.

If we keep 18 January, the partner goes live on time but without that protection. My estimate is a few defects in the first months, each costing around 30 hours, plus the harm to a new relationship.

What I need from you by Wednesday 9 December: approve the delay, or confirm the original date and accept that risk. Either way, I'll keep partner B informed.

Thanks,

---

## Q14
*About 200 words.*

First I'd profile it, because there are three suspects and I don't want to guess. I'd record a Performance trace in Chrome with CPU throttling at 4x while updates arrive, and look at Angular DevTools' profiler. Then I'd check whether the relative-time pipe is marked `pure: false`. If it is, it runs 800 times on every change detection pass, and with the default strategy every socket message triggers a pass over the whole page.

For Friday, I'd make small changes I can measure one by one:

- `trackBy` by order id, so a new array from the socket doesn't destroy and rebuild 800 rows.
- Make the time pipe pure, taking the current time as an input from one shared 30-second timer instead of calculating it per row on every pass.
- Receive socket messages outside Angular's zone, batch them for about half a second, and apply them in one update.

I'd hold `OnPush` across the screen until I know whether the status updates mutate row objects in place. If they do, `OnPush` would hide updates instead of speeding things up, and that refactor is too risky for Friday.

Virtual scrolling, pagination and a move to signals go after the release.

If the profile shows most of the time in layout or painting rather than scripting, or nearly all 800 rows really change every two seconds, I'd bring virtual scrolling forward and ask the product owner whether a slower refresh is acceptable.

---

## Q15
*About 250 words.*

DRY is pulling against loose coupling and independent deployability, and so far DRY has won at a real cost. The package also breaks the Common Reuse Principle, because each service takes all 120 helpers to use a handful, so it gets rebuilt for changes it doesn't care about. And it breaks the Stable Dependencies Principle: four services depend on something that changes often and has no versioning discipline. That's why one change turned into four redeploys and a two-hour outage.

Now, inside the sprint and before the release, I'd do things that lower risk without moving much code. `Utils` gets semantic versioning and is published to the internal feed, and each service pins an exact version. A breaking change requires a major version bump. A CI job builds and tests all four services against each new `Utils` version before anyone upgrades. I'd also run a quick usage scan to see which helpers each service really calls.

Later, after the release, comes the restructuring. Helpers used by one service move into that service, dead helpers get deleted, and the remainder is split by reason to change: one package for cross-cutting technical concerns like logging and correlation ids, maybe one for test helpers.

I'd let DRY bend for small, stable utilities like string, date and collection helpers. Copying ten lines into each service is cheaper than coupling four deployments. I wouldn't bend it for anything security-related, like token validation, which stays in one small, well-tested package.

If the scan shows business rules (tax, rounding, pricing) in `Utils`, those need one owning service, not copies. If the four services keep changing together anyway, they might belong in one deployable.

---

## Q16
*Write the message itself, 120-200 words.*

Short answer: I wouldn't make it mandatory yet. The pilot shows real potential, but not the 40% the vendor promised.

Over six weeks, six developers using the assistant produced 30% more work items. That's a real gain. But someone has to check every item before it goes live, and checking took 25% longer, so much of the time saved writing was spent reviewing. In two cases a mistake got through because AI-written work wasn't checked properly. Our automated quality checks also stayed the same size while the amount of work grew.

A simple way to think about it: the tool helps people write drafts faster, but every draft still needs an editor, and the editors are now the bottleneck.

My suggestion is to make it available to anyone who wants it, with two firm rules: no AI-written change goes live without a human review, and teams strengthen their automated checks. We'd measure delivery time and defect rates for three months and bring you the numbers. If they show faster delivery without more errors, a broader rollout makes sense.

Happy to walk you through it.
