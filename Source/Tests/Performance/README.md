# Performance tests

Empty on purpose. Load tests (Apache JMeter) are planned, not written. The workload model, the proposed response-time targets and the test types (baseline, load, stress, spike, endurance, concurrency) are in section D.1 of `Claude outputs/CatholicConnect_Architecture_Assessment.md`.

When a plan is added: one `{Service}.jmx` per service here, shared fragments for sign-in and data sets, runs in non-GUI mode, and the results kept out of Git (only the plan and the thresholds are committed).
