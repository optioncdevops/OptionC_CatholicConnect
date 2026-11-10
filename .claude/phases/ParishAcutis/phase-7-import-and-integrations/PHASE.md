# Phase 7 - Liturgy import, password reset, deferred integrations

State: Not Started | Depends on: phases 3, 4, 6 and owner input | MAPPING items: 6.6, 6.7, 3.5, 4.5, 4.6, 7.4 | Pages: Import Readings stepper, forgot / reset password pages, and each integration the owner asks for

This file is the plan. Details of the legacy behaviour are in `Doc/Migration/ParishAcutis/Inventory/`; the decisions are in `Doc/Migration/ParishAcutis/README.md` section 3 (defaults taken, not confirmed by the owner). Before starting: re-read the skill (`.claude/skills/legacy-migration/SKILL.md`), confirm with the owner any decision this phase says is open, and take the next free script number (**022** at the time of writing).

## 1. Scope (items)

| Item | Old page / feature | New API / outcome |
|---|---|---|
| 6.6 | Import readings (download template, upload, validate, save) | `LiturgyReading/GetTemplate`, `ImportValidate`, `ImportCommit` on BSoft.XlsxForge |
| 7.4 | Forgot / reset password | `Authentication/ForgotPassword`, `ResetPassword` (needs SMTP values) |
| 6.7 | Saint of the day | Deferred until the owner decides (other database) |
| 3.5 / 4.5 | Sign-in-as diocese / parish administrator | Deferred (audited, single-use, short-lived token) |
| 4.6 | EDV access import | Deferred (integration, set-based redesign) |

## 2. Design

- **Import.** Template generated in memory (nine columns, `*` convention, data validation, instruction sheet); validate returns a typed per-row error list (row, column, message) for header, required cells, date parsing, lengths, duplicates inside the file and against the table, row and size limits; commit is one transaction through a table-valued parameter; no staging table, no OLE DB, no GemBox, no file kept.
- **Password reset.** `ParishAcutis.PasswordReset` (TokenHash, UserId, ExpiresAt, UsedAt), one-time token, never returned in a response, one neutral message for an unknown e-mail, rate limit; mail through the shared mail service with the owner's SMTP values and an Acutis template (the legacy borrowed the Parish portal's template row).
- **Integrations.** Each is built only when the owner asks; the design notes are in `Doc/Migration/ParishAcutis/Inventory` (A D-A7, B DEC-8 and DEC-11, C D-C3).

## 3. Optimisations

The legacy import never completes and always answers "Failed"; the legacy reset returns the link in the HTTP response and lets anyone reset any password. Both are replaced, not ported.

## 4. Work breakdown

- [ ] Re-check the legacy inventory and `MAPPING.md` rows for the items; log any difference
- [ ] Owner answers to the open decisions recorded in `LOG.md`
- [ ] Database: numbered script(s), applied twice, plans checked on 100,000 rows
- [ ] Backend: constants, DTOs / results, repository, service, validators, controller with `[Authorize]` and `[FeatureAccess]`, DI, Swagger text, tests in the mirrored folders
- [ ] Frontend: types, service with mock branch, hooks, schema, pages, routes, sidebar; `PENDING_PATHS` updated; `npm run check`
- [ ] End-to-end script `e2e-phase7.ps1` in this folder and its run recorded in `TEST.md`
- [ ] Self-review (skill section 11) recorded in `TEST.md` "Coverage check"
- [ ] Architecture notes in both places, `Doc/`, script READMEs, `MAPPING.md`, `PHASES.md`
- [ ] `SUMMARY.md` written

## 5. Definition of done

Skill section 6, gates 1 to 8, for items 6.6, 6.7, 3.5, 4.5, 4.6, 7.4.
