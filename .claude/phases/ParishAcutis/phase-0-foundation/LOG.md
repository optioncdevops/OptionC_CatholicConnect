# Phase 0 - work log (append only)

Format: `[area]  what  ->  result / evidence`, in the order the work was done (all on 2026-11-09; clock times were not recorded, so none are written).

- [setup]  Read `CLAUDE.md`, the three skills, the Platform and ParishAcutis notes, `Doc/Migration/DiocesePortal` (the worked example) and the legacy repo `CLAUDE.md`  ->  the Diocese migration already created the shared tables (scripts 001 to 018) in `optionccom_parish`
- [setup]  Created `.claude/skills/legacy-migration/SKILL.md` and `.claude/phases/README.md`  ->  rules, templates, gates
- [analysis]  Started three read-only analysis agents on the legacy app and backend (A auth/users/rights, B diocese/parish/data acquisition, C liturgy/shell)  ->  `Doc/Migration/ParishAcutis/Inventory/A_*.md`, `C_*.md` and `B_*.md` written by the agents
- [db]  Connected to `optionccom_parish` with sqlcmd (password from `SQLCMDPASSWORD`)  ->  13 tables, 9 procedures, as the Diocese notes say
- [design]  Read inventory A and C in full; decided D-A1 to D-A5 defaults (reuse `dbo.UserAccount` with a flag, roles 36 to 40, own menu tables, own token issuer)  ->  `Doc/Migration/ParishAcutis/README.md` section 3
- [db]  Wrote scripts 019, 020, 021 and the go-live script 002; first apply  ->  **FAILED**: `MERGE failed ... QUOTED_IDENTIFIER` (script 019) and, as a consequence, FK error in 020 and "invalid column" in 021
- [db]  Cause: `sqlcmd` without `-I`. Re-applied with `sqlcmd -C -I -b`, twice  ->  both runs exit 0; roles 36 to 40, 9 features, 7 rights, 3 procedures; recorded the `-I` flag in the scripts README
- [backend]  Copied the Diocese authentication files with a text substitution, found the result messy (`ParishAcutisId` properties, role switch, diocese text), and rewrote the files by hand: results, DTOs, limits, repository, service, controller, token generator, access filter, validators, catalog, feature enum, swagger text, DI, usings  ->  see TEST.md
- [backend]  First `dotnet build` of the API  ->  **FAILED**: IDE0055 / IDE0005 (LF line endings written by the editor; `.editorconfig` demands CRLF; unused global usings)
- [backend]  Converted the new files to CRLF, removed 3 unused usings, rebuilt  ->  0 errors, 0 warnings
- [config]  `dotnet user-secrets set ConnectionStrings:ConnString` for the ParishAcutis API project (UserSecretsId added to the csproj)  ->  secret store only; no file of the repository holds the value
- [db]  Created a development administrator with the go-live script (hash made with the PowerShell equivalent of `New-PasswordHash.ps1`; values passed as environment variables because `sqlcmd -v` cannot take a value containing `=`)  ->  account id 9 (`acutis.admin@dev.catholicconnect.local`, role 36, no diocese)
- [test]  Started the API (5081) and ran `e2e-phase0.ps1`  ->  27 / 27 PASS
- [test]  Delegated the unit tests to a helper agent (adapting the Diocese authentication tests)  ->  returned 29 Application tests and 47 API tests, 0 warnings
- [frontend]  `parish-acutis`: `authApi = 'parishAcutis'`, `NAV_ITEMS`, placeholder routes with the menu title; `npm run check`  ->  pass (41 tests, 12 files, build ok)
- [test]  Full `dotnet build CatholicConnect.slnx --no-incremental`  ->  0 errors, 0 warnings; `dotnet test CatholicConnect.slnx --no-build`  ->  every project passes (ParishAcutis 29 + 47; Diocese 125 + 132 unchanged)
- [test]  Gateway check: sign-in through `http://localhost:5080/parish-acutis/...` answered **502**  ->  cause: the gateway's development upstream is `https://localhost:5081` and the API had been started with the `http` profile (the commands in `CLAUDE.md` use `http`); started the API with `--launch-profile https` and the gateway answered 401 with the sign-in message
- [test]  Re-ran `e2e-phase0.ps1` through the gateway with `ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1`  ->  27 / 27 PASS; CORS preflight from `http://localhost:5181` answered 204 with `Access-Control-Allow-Origin: *`
- [docs]  Wrote `Doc/Migration/ParishAcutis/{README,MAPPING}.md`, `PHASES.md`, the phase files, and updated the architecture notes, `Doc/` and the script READMEs  ->  see SUMMARY.md

Notes for the next session: the development administrator `acutis.admin@dev.catholicconnect.local` exists in the development database; its password was chosen for the test and is not recorded in any file (give it a password of your own with `New-PasswordHash.ps1` and an `UPDATE` of `dbo.UserAccount.PasswordHash`, or run the go-live script for another e-mail).

2026-11-12 - re-run of the end-to-end script on the current model (scripts 050 and 051)
- [test]  `e2e-phase0.ps1` was stale (temporary accounts in `dbo.UserDetails` with `PasswordHash`, `HasAcutisPortalAccess`, roles 36 and 37, a PBKDF2 `NewHash`, and the real administrator taken from `ACUTIS_ADMIN_EMAIL` / `ACUTIS_ADMIN_PASSWORD`). Fixed: temporary accounts now go to `ParishAcutis.UserDetails` (roles 1 and 2, `PasswordEncrypted` made with `dbo.usp_Password_Encrypt`), the sign-in, session and password-change cases use a temporary Acutis Admin (role 1) instead of the real administrator (no secret is needed any more), API-12 is now "an account that exists only in `dbo.UserDetails` cannot sign in" (the portal flag is gone), the token check expects `RoleId` 1, the leak checks look for `passwordEncrypted` instead of the PBKDF2 prefix, `NewHash` removed, the file is ASCII-only without a byte order mark
- [test]  Ran it against the ParishAcutis API on 5081 and the development database  ->  27 / 27 PASS; the finally block left no account (`ParishAcutis.UserDetails` and `dbo.UserDetails` rows ending `@e2e.catholicconnect.local`: 0)
