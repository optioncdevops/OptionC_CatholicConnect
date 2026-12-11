# Gates and self-review before a phase is closed (sections 6 and 11)

Moved out of `SKILL.md` of the `legacy-migration` skill on 2026-11-17 so that `SKILL.md` stays short. The text and the section numbers are unchanged, so every document that cites a section number still points to the right text. The `SKILL.md` stub of each section says when to read this file.

## 6. Gates (a phase is `Closed` only when all hold)

1. Every legacy page, route and endpoint of the phase has a `MAPPING.md` row with a final state (`Tested`, `Deferred`, `Dropped`, `Blocked` with a reason).
2. Scripts applied to `optionccom_parish` twice without error; list plans checked on 100,000 rows; no `SELECT *`, no cursor, no `NOLOCK`, no object outside its schema rule.
3. `dotnet build CatholicConnect.slnx --no-incremental` = 0 errors, 0 warnings; `dotnet test` all pass; new controller / action / service / validator each has tests (backend 0.23).
4. `npm run check` passes with zero warnings in every app touched (and the shared files byte-identical in every app of the F-15 set).
5. End-to-end cases of `TEST.md` run against the real API and the development database; Required cases all `Pass`.
6. The coverage check of section 11 is done and recorded.
7. For the Diocese and Parish portals: `Test-AIKnowledgeDrift.ps1` run, the catalog re-extracted and published, the snapshot updated (`Doc/Backend/AIKnowledgeExtractor.md`). `SUMMARY.md` written; `LOG.md` complete; `PHASES.md`, `MAPPING.md`, `Doc/`, the architecture notes of the service and of `Platform` updated in the same change; `grep` for the changed names finds no stale statement.
8. No secret in any new or changed file (search for `Password=`, `Pwd=`, `Bearer `, key-like strings before closing).


## 11. Phase self-review (the "did I miss anything" pass, MUST run before closing)

Do each check with a search or a command and write the result in `TEST.md` "Coverage check":

1. **Endpoints.** Extract every API literal of the legacy pages of the phase (`"/Controller/Action"` in the Redux and page files) and every action of the legacy controllers in scope; each one appears in `MAPPING.md` with a new endpoint or a Dropped / Deferred reason.
2. **Procedures.** Every legacy procedure behind those endpoints appears in the mapping with its new object or a reason. List any legacy procedure reachable from the phase that has no row.
3. **Pages and routes.** Every route of `AppRouting` / the menu data in scope exists in the new `routes.tsx` or is Dropped with a reason.
4. **Fields and validations.** For each form, compare the legacy field list, required flags, lengths, patterns and the server-side checks with the new zod schema and FluentValidator; list each difference.
5. **Grids and filters.** Columns, default sort, search fields, export / print buttons, row actions.
6. **Messages and statuses.** Every legacy user-visible message has a catalog constant or a reason it is gone.
7. **Permissions.** Each legacy feature right maps to the new check; the Read Only and Deny cases are tested.
8. **Side effects.** Mail, files, triggers, audit, imports: reproduced, deferred or dropped, each logged.
9. **Quality.** Section 6 gates, the standards checklist (`backend-api-standards` section 3 and 16, `frontend-standards` F-1 to F-27), no private methods, XML comments on every member, Title Case, no `inheritdoc`.
10. **Docs.** Notes in both places, `Doc/`, `MAPPING.md`, `PHASES.md`.

Anything found is fixed in the phase or recorded as an open item with an owner decision needed; it is never left silent.

