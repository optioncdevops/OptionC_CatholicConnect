# Legacy data migration (optionccom -> optionccom_parish)

One-time load of dioceses, vicariates / deaneries, parishes, diocese users and clergy from the legacy database `optionccom` (read only) into `optionccom_parish`. This reverses decision D3 ("start empty") of the Diocese migration for these data sets, by owner decision of 2026-11-18. The legacy school tables are not used.

| Script (`Source/Database/1.GoLiveScript`) | Does |
|---|---|
| `003_dbo_ClearChurchData.sql` | Empties the church data so the load starts clean (see "What the clear-down removes") |
| `004_dbo_LegacyDataMigration.sql` | Loads the legacy data (see "Column mapping") |

Both are run by hand in SQL Server Management Studio, after a backup. Each runs in one transaction and has a test switch: a test run does everything, shows the result, then undoes it.

## How to run (SQL Server Management Studio)

Both scripts switch to `optionccom_parish` by themselves and refuse to run in any other database. SQLCMD mode is not needed.

1. **Clear: `003_dbo_ClearChurchData.sql`.**
   1. Open the file and press Execute. `@DryRun = 1` is a test run, and the Results tab shows what would be deleted.
   2. Change the SETTING line to `DECLARE @DryRun bit = 0;` and press Execute again. The data is deleted.
2. **Migrate: `004_dbo_LegacyDataMigration.sql`.**
   1. Press Execute. `Migration.DryRun` is `1`, so this is a test run, and the Results tab shows the legacy-versus-migrated table.
   2. Change `Migration.DryRun` to `0` and press Execute again. The data is saved.

   The default password of decision 4 is already in the SETTINGS block at the top (`Migration.DefaultPassword`). The script clears it from the session at the end.

A failed check ends in an error message and rolls everything back. Running the migration again inserts nothing that is already there.

## Owner decisions

| # | Date | Decision |
|---|---|---|
| 1 | 2026-11-18 | Every diocese (189) and every live parish (18,375) is migrated; `IsCustomer` is ignored |
| 2 | 2026-11-19 | A legacy value is kept exactly as it is. Only a **parish code** gets a placeholder (`MIG-{id}`), and only when it is empty or an earlier parish of the diocese already holds it, because the column is required and unique |
| 9 | 2026-11-19 | **No generated e-mail anywhere** (users, vicariates, parishes; nothing `@migrated.catholicconnect.local`). An e-mail is the legacy value as it is, or empty when there is none (scripts `2.Script/121` and `122` make the columns optional). An e-mail shared by several live accounts or parishes stays on the first; the later ones are left empty and logged in `Migration.Log` with the legacy value |
| 3 | 2026-11-18 | Only `Diocese.Clergy` become parish-portal users, with the existing roles |
| 4 | 2026-11-18 | Every migrated user gets the same default password (given at run time); no e-mail reset |
| 5 | 2026-11-18 | Every diocese user gets the Staff role; `DiocesanTitle` / `TitleID` are not mapped |
| 6 | 2026-11-18 | Clergy are matched to parishes; `Parish.PastorId` is filled where a pastor can be identified |
| 7 | 2026-11-18 | Source `optionccom`, target `optionccom_parish`; `optionccom_chms` is not used |
| 8 | 2026-11-19 | The church data of `optionccom_parish` is cleared before the load |
| 10 | 2026-11-19 | Every migrated diocese and parish gets a default administrator ("Diocese Administrator" / "Parish Administrator", default password), so "Sign In As" works. Its e-mail is `{account Id}@{diocese or parish name}.com`, the only generated e-mail (an exception to decision 9 asked for by the owner) |

## What the clear-down removes

- **Every row:**
  - `dbo.Diocese`, `dbo.Parish` and `dbo.UserDetails`.
  - Every table of `dbo`, `Diocese` and `Parish` that references them, directly or through another cleared table. The list is built from the foreign keys at run time, so a table added later is included; 119 tables on 2026-11-19.
  - `Parish.MinistryKey`, `Parish.MinistryMemberKey` and the `Migration` schema.
- **Some rows:**
  - `dbo.Role`: the roles a diocese or parish created.
  - `Parish.ModuleRight`: the rights of a parish. The default rights (`ParishId` NULL) stay.
- **Kept:**
  - the lookup and seed tables (countries, states, global roles, menu features, report catalogues, mass days and types, relationship types and the like);
  - the whole `ParishAcutis` schema: the Acutis administrator, its roles and rights, and the diocese default rights;
  - files on disk.

The foreign keys of the cleared tables are switched off for the delete and switched on again `WITH CHECK`, which proves no row points at a deleted one. The identity of every cleared table is reset, so the load starts at Id 1.

## Column mapping

| New | Old | Rule |
|---|---|---|
| `dbo.Diocese` | `dbo.Diocese` | Copied: name, address, city, zip, phone, fax, website, category, closed, deleted. Country and state looked up by name or code. `Code` = `DioShortName` when it is 20 characters or fewer and not already used. Plus what the Acutis "add diocese" screen creates: a `Diocese.DioceseSetting` row and the default rights of `ParishAcutis.DioceseDefaultRight` in `Diocese.ModuleRight` |
| `dbo.Vicariate` | `Diocese.Vicariates` (`VIC-{id}`), `Diocese.Deaneries` (`DEA-{id}`) | Required dates 1900-01-01, phone `0000000000`, e-mail empty (the legacy tables have none). Legacy abbreviation, code and dean in Notes |
| `dbo.Parish` | `Diocese.ParishList` (not deleted) | `Code` = `ParishID` and `Email` = `ParishEMail`, as they are. `Email` stays empty when the legacy one is empty or already kept by an earlier parish (never generated); `Code` gets `MIG-{id}` only when empty or already kept in the diocese. Required values the legacy table lacks: `Patron` "To Be Updated", dates 1900-01-01, address and city "Not Available", zip `00000`, phone copied to Mobile and Landline (`0000000000` when empty). State through `States_Full` -> `State`. `VicariateId` from `DeaneryID`. Legacy pastor text, fax and combined parish go in Notes |
| `dbo.UserDetails` + `dbo.UserRole` | `Diocese.Users` | Staff role, diocese portal access. E-mail = work e-mail, else home e-mail, else the user name when it is an e-mail address, exactly as it is; empty when there is none (never generated). Gender M -> 0, F -> 1 |
| `dbo.UserDetails` + `dbo.UserRole` | `Diocese.Clergy` | Role by clergy type, see "Clergy roles". `ParishId` = the parish the clergy is pastor of, else the latest `ClergyParishes` link in its own diocese. Parish portal access when it has a parish. Active only for clergy status Active. E-mail = `Email` exactly as it is; empty when there is none (never generated) |
| `dbo.ParishClergy` | Assistant Pastor accounts | Each assistant pastor on its parish (the parish screens read the assistant pastors from here) |
| `Parish.PastorId` | `ParishList.PastorClergyID` | Set when the clergy is not deleted and belongs to the parish's diocese |
| `Diocese.BishopId` | Bishop-type clergy | Set when a new diocese has exactly one active bishop |
| `dbo.UserDetails` + `Diocese.AdminUserId` / `Parish.AdminUserId` | (none: generated, decision 10) | One administrator per live diocese and per main parish, the account the Acutis add screens create: role Admin, active, default password, no `UserRole` row. Diocese: "Diocese Administrator", Diocese portal access. Parish: "Parish Administrator", its `ParishId`. E-mail = the account Id + `@` + the name in lower case with accents removed, letters and digits only (at most 60) + `.com`, for example `20691@dioceseoflascruces.com`, `20748@stpetercatholicchurch.com`. The dioceses' accounts are inserted first |

**Clergy roles:**

| Clergy | Role |
|---|---|
| Bishop type | Bishop (diocese portal access) |
| Seminarian type | Seminarian |
| Pastor of a parish in its own diocese | Pastor |
| Priest linked to a parish in `ClergyParishes` | Assistant Pastor |
| Anyone else | Religious Men |

Bookkeeping stays in schema `Migration`:
- `DioceseMap`, `VicariateMap`, `ParishMap` and `UserMap` link each old id to its new id. They make the script re-runnable: a second run inserts nothing.
- `Log` holds the placeholders, skips and unresolved links, with one `RunId` per run.

A dry run puts the identity counters back afterwards, so it leaves no gap in the ids.

## Result on the shared development database (2026-11-19)

**Before decision 9.** The table below is the load made before decision 9, when users and vicariates still got generated e-mails. That load is still in the database until the owner clears and reloads it. Clear-down committed (119 tables, 219,855 rows; the 325 default parish rights kept). Migration: dry run, then committed run; a second run inserted nothing. Ids start at 1.

**After decision 9** (2026-11-19):
- Scripts `2.Script/121` and `122` were applied twice to `optionccom_parish`.
- The owner cleared the database. A test run of `004` on the empty database passed every check and rolled back; the database stayed empty, with the ids still at 0.
- Results of that test run:
  - **Users:** 6,186 keep their legacy e-mail. 14,497 are empty: 13,939 had none, and 558 duplicates (543 diocese users, 15 clergy) were left empty and logged.
  - **Parishes:** 771 keep their legacy e-mail. 17,604 are empty: 17,528 had none, and 76 duplicates were left empty and logged.
  - **Vicariates:** every e-mail is empty.
- Nothing is `@migrated.catholicconnect.local`.
- `004` refuses to start over an earlier load (check 50908: run `003` first) and refuses to commit a generated e-mail (check 50915).
- Every other figure is as in the table below.

| Item | Legacy | Migrated | Note |
|---|---|---|---|
| Dioceses | 189 | 189 | all with their settings row and 362 default rights each; 1 name made unique, 7 without a usable `Code` |
| Vicariates / Deaneries | 19 / 45 | 19 / 45 | |
| Parishes (not deleted) | 18,375 | 18,375 | 160 deleted skipped |
| Parishes with their legacy e-mail | 847 | 771 | 76 hold an e-mail an earlier parish already kept; 17,528 have none |
| Parishes with their legacy code | 412 | 394 | 18 hold a code an earlier parish of the diocese already kept; 17,963 have none |
| Diocese users | 6,926 | 6,921 | 5 skipped: `DioID` not in `dbo.Diocese`; 1,121 with no e-mail address, 571 with an e-mail an earlier account already uses |
| Clergy | 13,762 | 13,762 | 12,827 with no e-mail address, 114 with an e-mail already used |
| Parishes with a pastor | 17,101 | 16,609 | 490 pastors of another diocese, 2 deleted |
| Assistant pastors on a parish | 72 | 72 | |

Checks:
- every kept parish e-mail and code, and every kept user e-mail, equals its legacy value (case-sensitive);
- all 20,683 accounts match the default password;
- every account has its `UserRole` row;
- no foreign key is disabled or untrusted;
- the seed tables and the Acutis administrator are unchanged;
- the source row counts are unchanged.

## Unresolved (for the owner)

1. **Clergy without a parish.** 638 clergy have no parish in their own diocese, so they were migrated without portal access.
2. **Parishes without a pastor.** 492 parishes have none: the legacy pastor belongs to another diocese (490) or is deleted (2).
3. **Combined parishes.** 25 parishes have a combined parish. `CombinedParishID` is **not** mapped to `MainParishId`, because that would hide the parish from the parish list; the value is in Notes.
4. **Administrator accounts (settled, decision 10).** `004` now creates the administrator of every live diocese (188) and parish (18,375), so "Sign In As" works for all of them; test run of 2026-11-19 passed (check 50916 and the two report rows). `005` stays for replacing one administrator later. Diocese users sign in with the Staff role.
5. **Shared default password.** Every account has the same default password. Change it before any real use.
6. **Empty e-mails.**
   - 14,497 accounts: 13,939 had no e-mail in the legacy data, and 558 were duplicates left empty.
   - 17,604 parishes: 17,528 had none, and 76 were duplicates left empty.
   - Every vicariate.

   The duplicates are listed in `Migration.Log` with their legacy e-mail. An account without an e-mail cannot sign in or reset a password until one is entered, and the edit screens require an e-mail when an account, parish or vicariate is saved.
7. **Not migrated:**
   - deleted parishes;
   - photos and files;
   - the profile tables (`Diocese.Person`, `Diocese.Staff`, `dbo.ReligiousPerson`);
   - clergy addresses, phone numbers and dates of birth;
   - legacy password hashes (one-way, they cannot be converted).

   Deaneries are stored as vicariates.
8. **The clear-down also removed the development sign-ins.** The development diocese and its accounts (`admin@dev...`, `pastor@dev...`) are gone. `1.GoLiveScript/001` creates a first administrator again if one is needed.

## Administrators for "Sign In As" (2026-11-19)

The Acutis portal's "Sign In As" signs in with the administrator of the diocese or parish (`Diocese.AdminUserId`, `Parish.AdminUserId`). (The Sign In row action of the Diocese and Parish lists; since 2026-12-14 the Diocese Users and Parish Users pages also sign in as the user of the row, script `924_dbo_LoginTransfer_UserSignIn.sql`, which needs no administrator.) Since decision 10, `004` creates them for every migrated diocese and parish (see "Column mapping"). `Source/Database/1.GoLiveScript/005_dbo_CreateAdministrator.sql` creates one administrator per run, as the Acutis add screens do: use it to replace one with a real person's account.

- **Diocese administrator:** `@ParishId` left NULL. Role Admin, Diocese portal access, linked as `Diocese.AdminUserId`. The diocese's settings row and default rights are added if they are missing.
- **Parish administrator:** a main parish's id in `@ParishId`. Role Admin, linked as `Parish.AdminUserId`.

Rules the script checks:
- The e-mail is required and must not be used by another live account. The administrator can also sign in normally with it.
- The password follows the portal rule: 8 to 40 characters, with an upper-case letter, a lower-case letter, a digit and a special character.
- An existing administrator is replaced only when `@ReplaceExisting = 1`. The old account is kept.
- A mission parish is refused, because "Sign In As" opens main parishes only.

Test on 2026-11-19, all rolled back:
- six cases: no ids, diocese, parish, parish of another diocese, weak password, e-mail in use;
- the "Sign In As" procedures for a diocese and a parish administrator. The transfer was created (status 0) and consumed into the new account, and the Diocese and Parish portals loaded the account with the Admin menu.
