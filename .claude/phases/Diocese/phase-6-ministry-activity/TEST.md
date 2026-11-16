# Phase 6 - test plan and results (items 4.6 Activities, 4.7 Minutes of Meeting, 4.9 Programs, 4.10 Groups; database and API tested through the API, and the frontend build check)

## Scope and environment

Database and API of Programs, Activities (ministry and program owners), Minutes of Meeting with action items and attachments, the Groups pages and the delete guard of phase 5 ministries. Environments, all 2026-11-14: a SQL Server Express copy (`optionccom_parish_local`, Windows authentication, all scripts through 093) and the shared development database (scripts through 093; the connection string is in user secrets, the password is only in the process environment of the run). Item 4.11 is Blocked (Google Calendar, D4). No secret is in any file.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` | every project passes; Diocese API 1,175 (819 before: +356 for the Program, Activity, Meeting and MinistryGroup controllers, validators and the access filter of the 11 new controllers), Diocese Application 853 (717 before: +136: Program, Activity, Meeting with file handling, MinistryGroup, the ministry delete guard); Parish 598 + 327, ParishAcutis 826 + 439, Core 231, Unified 649, Gateway 85, DPCommon 2, EDCommon 2 |
| `sqlcmd ... -i 090 ... 093`, twice each | exit 0 each time, on the local copy and on the shared development database |
| `dotnet format whitespace --verify-no-changes` on the files of this task | 0 errors (about 275 other files of the repository fail it; they are not part of this phase) |

## Database tests

`db-test-090-activity.sql` (rolled-back transactions, fictional data): **347 cases and 8 throw cases, all pass**, nothing left behind. Covered: `usp_Program_Manage` (insert, duplicate name -99, update 1 / 0 / -99, delete 1 / 0 / -4 with an activity, get, paged list and search); `usp_Activity_Manage` for owner kinds 1, 2, 3, 4 and 6 (insert, update with organizers replaced, delete, get with organizers and empty shapes, list order and sort columns, options; codes 0, -7, -4, -10 (none and duplicate), -2 (organizer not an active member / not an active diocese person), -99 (title and day), unknown owner kind 50002, bad organizer JSON 50003, unknown action 50001; another diocese reads nothing); `usp_Meeting_Manage` for kinds 1 to 4 (insert with action items, update with items kept / replaced / cleared, delete, get with three sets, list with counts, options, add attachment, the 5-file limit -12 that commits instead of rolling back, remove attachment scoped by meeting and diocese, attachment file, file names; codes 0, -7, -4, -3, -2, -5, -99, 50001, 50002, 50003); `usp_MinistryGroup_Manage` (my groups and `CanEdit` for roles 1 to 3 only when active, header, members, activities, minutes; a non-member sees nothing); the ministry delete guard of script 093 (-11) and the 089 behaviour left unchanged.

`db-plan-090-activity.sql` (100,000 rows, rolled back): activity list page 1 741 reads / 67 ms, page 5,000 1,073 reads / 21 ms (156,421 reads before the redundant diocese predicate was removed), title sort 1,399 reads, meetings page 1 650 reads, programs list 1,497 reads, groups of a person who is in 51 of 20,000 ministries 566 reads / 53 ms, delete guards 6 reads. Every list is a seek on its index; no scan of the activity table.

## End to end through the API

`e2e-phase6-activity.ps1`: **164 of 164** on the local copy and **165 of 165** on the shared development database (the extra check is that a record of another diocese cannot be read, changed, deleted or listed; it needs a second diocese). The shared run uses a temporary fictional diocese made with `1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql`, a scratch `ApplicationFilePath__Doc_BasePath`, the API in Development, and a guarded cleanup in one transaction.

| Id | Required | Case | Status |
|---|---|---|---|
| AC-1 | Yes | sign in as the diocese administrator | Pass |
| {AS,CN,CM,CO}-00, A01 to A13 | Yes | per ministry kind (association, council, commission, community): body made with two members; anonymous refused; options (the owner and only the ACTIVE members, row limit); add with two organizers 201; the row (values, creator, owner, two organizers, expense 1234.56); same title and day 409 and another day 201; validation 400 (empty title, no organizer, status 9, negative participants, huge expenses, organizer twice); a non-member organizer, before the establishment date and an unknown owner refused; get with organizers and owner and 404 through another kind's controller; list paging with the total, search, sort (an unknown sort column is ignored); update with organizers replaced and `UpdatedBy`; update and delete of an unknown id or through another kind 404 | Pass |
| {AS,CN,CM,CO}-M01 to M19 | Yes | per ministry kind: anonymous refused; options (body and active members as Responsible Person); add with two action items; the row and the items in order (a dot and a bar in the text kept); same name 409; validation 400 (start in the future, end not after start, empty name, empty item, 10,000 attendees); a non-member responsible, a deadline before the meeting day and before the establishment date refused; get with item names and the body; update (items left out are kept, an empty list clears them); unknown id or another kind 404; attachment upload of a PDF; stored name is a generated 32-hex `.pdf`; text named `.pdf`, a `.txt`, over 3 MB and no file refused, a path in the name cut to the file name; download returns the same bytes as `application/pdf`; an attachment of another meeting cannot be downloaded or removed through this meeting, nor downloaded through another kind; five attachments held and the sixth refused; removal then removal again and download after; meeting list search, sort and attachment count; delete through another kind 404 | Pass |
| {AS,CN,CM,CO}-G01 to G03 | Yes | delete guard: the body is refused while it has minutes (409 "This Body Has Activities Or Minutes Of Meeting And Cannot Be Deleted."), still refused while an activity is live, and deleted once nothing live is under it | Pass |
| PR-01 to PR-11 | Yes | Programs (feature 41): anonymous refused; add; same name 409; validation 400 (empty name, future date, status 9, 501-character vision); get, list, search, sort; update and unknown id; program activity options (the active people of the diocese, the non-member pastor too); program activity add (organizers need not be members); before the program was established refused, a program activity read through the council activity controller is not found, list; delete refused while it has an activity (409 "This Program Has Activities And Cannot Be Deleted.") and accepted once the activity is gone, then 404 | Pass |
| GR-01 to GR-04 | Yes | Groups (feature 39): my groups (the three bodies the user belongs to, not another's community); `CanEdit` for the Director of an active body, not for a plain Member, not for an inactive body, with counts; group header, members, activities and minutes pages; a body the user does not belong to answers as if it did not exist and its pages are empty; a missing id | Pass |
| XD-01 | Yes | a record of another diocese cannot be read, changed, deleted or listed (shared database only, where a second diocese exists) | Pass (shared only) |
| RT-01 to RT-04 | Yes | rights: council Read Only (activities and minutes read yes, change no, an upload counts as a change; the commission still works); council Deny (refused even to read; the commission still works); programs Read Only and Deny; groups Deny and Read Only | Pass |
| Cleanup | Yes | after the shared run: dioceses 1, users 2, programs / activities / meetings / attachments / ministries 0, no E2E user, scratch folders removed, API stopped, temporary password variables removed | Pass |
The script is the full list (the ids group its numbered checks; it prints every case with expected and actual).

## Not run

- The Gateway was not started for this phase (the routes are the existing `/diocese` prefix); no check through `:5080`.
- No browser click-through and no run of the new pages against the live API (the frontend was built on 2026-11-16 and only `npm run check` ran).
- The attachment scan for malware, a server PDF of the meeting (Q9: browser print view), the religious people as members (needs the merge) and Diocese Calendar (4.11, Blocked) are out of scope.

## Findings during testing

1. Script 091: the attachment-limit path ended with ROLLBACK, which breaks a caller's transaction; changed to COMMIT. Action 9 returned one column instead of two. Fixed, scripts re-applied twice on both databases.
2. Plan check: page 5,000 of the activity list cost 156,421 reads (redundant DioceseId predicate in the list and count paths); removed, 1,073 reads.
3. First local e2e run: 9 failures that were wrong expectations in the script, not defects (an unknown sort column answers 200 because the SQL whitelists it; one attachment count); script corrected.
4. About 275 files of the repository (outside this phase) fail the whitespace format check (mixed LF and CRLF); the files of this phase are CRLF.
