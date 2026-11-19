# Performance tests

Empty on purpose. Load tests (Apache JMeter) are planned, not written. The plan below comes from the architecture assessment of 2026-11-17 (since removed from the repository). The workload figures are assumptions; replace them with the owner's real numbers.

**Workload model:** 5 dioceses / 500 parishes, about 5,000 named users, 300 peak concurrent users, think time 5 to 15 s, mix 70% reads, 15% searches, 10% writes, 3% sign-in, 2% reports and exports; about 40 req/s sustained, 100 req/s burst.

**Proposed response-time targets (p95 / p99, measured at the gateway):** lookups 200 ms / 400 ms; paged lists, detail, search 500 ms / 1 s; create, update, delete 800 ms / 1.5 s; sign-in 1 s / 2 s; dashboards and reports 2 s / 4 s; export or import up to 5,000 rows 10 s / 20 s. Error rate below 0.5% (below 1% for reports and exports). API and SQL Server CPU under 70%, no deadlocks, the connection pool never exhausted.

**Test types:** baseline (1 to 5 users, 10 min, before and after each release); load (ramp to 300 users in 10 min, hold 30 to 60 min); stress (+100 users every 5 min, break point at least 600 users, graceful 503 or 429, recovery within 2 min); spike (50 to 600 users in 30 s); endurance (about 200 users, 4 to 8 h, p95 drift under 10%); concurrency (50 users doing the same write for 10 min: no duplicates, 409 where the rules say so, no deadlocks). Run against a production-sized database (about 100,000 members, 500 parishes).

**Likely bottlenecks to measure first:** the 300 s command timeout without cancellation, the default 100-connection pool per service, the synchronous Serilog SQL sinks, the database-side password decryption on every sign-in, dynamic SQL of the custom reports, and the Excel imports and exports done inside the request.

When a plan is added: one `{Service}.jmx` per service here, shared fragments for sign-in and data sets, runs in non-GUI mode, and the results kept out of Git (only the plan and the thresholds are committed).
