# Phase 11 - Event Parity Review and Close-out

State: Analysing (started 2026-11-17, owner instruction "next start it"; phases 0 to 10 are not closed, rule "one phase at a time" waived) | Depends on: all Event phases | Scope: coverage check of every Event row, security list, re-run of every end-to-end script, owner click-through collection | Items: 0 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

No legacy items: this phase checks the coverage of the whole service.

## 2. Design

A review phase: no tables, endpoints or pages. Steps: (1) coverage check of the 274 rows of MAPPING.md against the real state of each phase (first result below); (2) security list; (3) re-run of every e2e-phase*-ed.ps1 on optionccom_ed direct and through the gateway; (4) owner click-through collection from the TEST.md files; (5) final notes and SUMMARY.md. Steps 2 to 5 need the database login and the owner.

### Coverage check, 2026-11-17 (counted from MAPPING.md)

274 rows: Build 239 (Migrated 100, Tested 71, In Progress 17, Analyzed 51), Deferred 1, Dropped 34 (29 Dropped, **5 still Analyzed: each needs its final state**). The 68 Build rows below are not yet Migrated: phase 0: 7 Analyzed (E-A.5, E-B.146, E-B.151 to E-B.155 although phase 0 is built and tested: states lag); phase 6: 28 Analyzed (the phase is built with e2e 109 / 117: states lag); phase 7: 10 (In Progress or Analyzed, includes E-B.43 the dashboard checklist widget); phase 8: 12 Analyzed (built, e2e 77 / 80: states lag); phase 9: 7 In Progress (built, e2e 73 / 78); phase 10: 4 (E-A.1 In Progress, E-B.140, E-B.144, E-B.157 Analyzed). Conclusion: most gaps are stale states, not missing work. Each state change needs the evidence of its phase LOG.md / TEST.md, so the rows are corrected phase by phase, not in bulk (next step).

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase11.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

