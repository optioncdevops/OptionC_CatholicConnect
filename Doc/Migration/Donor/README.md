# Donor migration (legacy EcoSystem DonorManagement)

**Since 2026-11-14 Donor is a separate system** (owner): its own database `optionccom_ed` (legacy `optionccom_catholicsoft`, read only), its own users and organisations, its own events and surveys, Volunteer ignored, no link to Event or the parish system; see `.claude/phases/Donor/PHASES.md`, "Owner decision 2026-11-14". The Donor service comes from the same legacy solution as Event and was first planned together with it, under the same decisions where they still apply. Read `Doc/Migration/Event/README.md` (scope, analysis, decisions EV1 to EV14, owner questions); the Donor phases are 0 to 8 in `.claude/phases/Donor/PHASES.md` (the Event phases, numbered separately from 0, are in `.claude/phases/Event/PHASES.md`).

| File | Content |
|---|---|
| `Inventory/A_donor_donations_account.md` | sign-in, roles, donors, groups, import, donations, pledges, online giving, wishlist, subscription, rights (D-A.1 to D-A.48) |
| `Inventory/B_donor_events_feedback_reports_and_shared.md` | donor-side events, feedback, surveys, 13 reports, trees, shared infrastructure, area verdicts (D-B.1 to D-B.40) |
| `MAPPING.md` | the 88 Donor items mapped to a phase (or the reason there is none) |
