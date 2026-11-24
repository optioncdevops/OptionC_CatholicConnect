# Religious Congregations: Real Data & End-to-End Validation Report

Run on 2026-11-23 (evening) on the branch `dev_religion_congregation`, following the project lead's "Real Data Testing & Complete End-to-End Workflow Validation" checklist. Facts only.

## 1. Environment and date
- **Database:** `optionccom_parish` on the development server. It was unreachable from 20:58 to about 21:30; nothing was run during that time.
- **Services:** run locally over HTTPS (`--launch-profile https`): ParishAcutis 5081, Diocese 5083, Congregation 5087, and the gateway 5080.
- **Build:** 0 warnings and 0 errors.
- **Unit tests:** 19,084 pass. The 4 failures come from `dev`'s own Scalar change (open item 28).
- **Frontend:** `npm run check` passes in parish-acutis, diocese and congregation.

## 2 to 5. Records created, updated, viewed and deleted
The script is `Source/Tests/E2E/ReligiousCongregation/qa-real-data/qa-real-data.ps1`. Every record is fictional, tagged `ZZ QA RD` or `@qa-rd.catholicconnect.local`, and created through the API that the page itself calls.
- **Created:**
  - 29 congregations: 25 "Society Of Saint ...", one Unicode name, one at the 250-character limit, one from the parallel double save, and one Women congregation;
  - 2 provinces;
  - 2 Provincial accounts;
  - 2 portal houses;
  - 13 Diocese houses.

  Only what has no page in this module was seeded in SQL: 2 dioceses, their staff accounts and rights, and 2 presences.
- **Updated:** 1 congregation (3 fields) and 1 house (2 fields). Both were read back through the API and checked in the database.
- **Viewed and verified:** every created record was read back, with a list read for each paging and sorting case.
- **Deleted:**
  - 1 congregation (soft delete);
  - 1 province, deleted after its Provincial was deactivated;
  - 1 house.

  For each one, a second delete and a later read both answer 404.

## 6. Business workflows run
| Workflow | What was run |
|---|---|
| Acutis congregation master | Create; search, sort and page; edit; delete; Unicode; maximum length; duplicates |
| Portal accounts | Province, then Provincial. Delete and type change are refused. Deactivate, then the delete is allowed and sign-in is refused |
| Portal | Sign in. The header name is right. Phone format, houses, and sort by Type (Houses, Works) and Since (Formation) |
| Diocese houses | Create; edit; paging 5/5/3; sort; duplicate; delete; another diocese and the other type are refused |
| Read-only switch | The diocese cannot write to a congregation that is managed in the portal (409, checked on the server) |
| Security | Anonymous calls answer 401 on all 3 APIs, and a portal token is refused by the Diocese API |

The phase scripts e2e-rc0 to e2e-rc9 were also re-run on the same day after the QA fixes: **339 / 339 pass**. They cover requests and approvals, members, formation, assignments, absences, works, the parish view, reports and the dashboard.

## 7. API and database consistency
- The API and the database agree on every field checked, including the Unicode name byte for byte.
- A delete is soft: the row stays with `IsDeleted = 1`, and its neighbours are untouched.
- Two parallel saves of one record give one 201 and one 409, and one row.
- Counts outside the tag are the same before and after the run.

## 8. Search, sorting, paging and export
- **Paging:** 10/10/5 for 25 records and 5/5/3 for 13, with correct totals and no row repeated across pages.
- **Sorting:** ascending and descending by name, and by Type (portal).
- **Search:** narrows to one record; a search with no match gives an empty 200.
- **Filters:** the Women filter never lists a men congregation.
- **Export:** not run in this pass. Report exports are covered by e2e-rc9.

## 9. Results and defects
- **Result:** 43 cases, 43 pass. Evidence (id, data, record id, expected, actual, status) is in a CSV written by the script, `%TEMP%\cc-run\qa-real-data-evidence.csv` by default.
- **Defects found and fixed in this QA pass, before the run:**
  - QA-A1 to A5 (Acutis): a congregation or province with portal users could be deleted, and its type changed (scripts 480 and 481); the Provincial e-mail allowed spaces; stale lists after a delete or approval.
  - QA-D1 to D3 (Diocese): phone format; Member Details write buttons on a congregation managed in the portal.
  - QA-C1 to C7 (Congregation portal): the header said "All Congregation"; Type and Since sorting; the Diocese Note column; rights per tab; the dashboard on error; e-mail trimmed.
- **Test-script issue:** one first-run failure (A08) was in the script itself: `sqlcmd` cuts a long column at 256 characters. The comparison now runs inside SQL.

## 10. Test data cleanup
Every QA row was removed at the end, whatever the result. Check QA-Z01 confirms it: 0 congregations, 0 accounts and 0 dioceses with the tag remain, and the counts of other rows are unchanged. No real record was changed.

## 11. Outstanding risks and blocked validations
- **Browser checks:** not repeated by Claude; a person checks them in Chrome:
  - the toasts and confirm dialogs;
  - the Save button disabled while a save is running;
  - the read-only notice on Diocese Member Details;
  - the "Diocese Note" column;
  - the portal header after signing in again.
- **Not run:** network interruption and timeouts. When the database was down, every API call answered 500 and the pages showed an error state; that was the only observation.
- **Not run:** concurrent edits of one record. Last write wins across the whole repo (there is no row version).
- **Open decisions:**
  - the diocese can still edit a parish link that the portal proposed while it is pending;
  - a reviewer with only the Congregation Requests right cannot use the "Link To Existing" picker;
  - the backend does not trim text fields in general (`ObjectStringTrimmer` is never called).

## 12. Readiness
The module is ready for the project lead's browser pass and for the review of the pull request into `dev`. The server rules, persistence, paging and sorting, tenant and type isolation, and cleanup are proven with real data. The remaining items are the browser checks and decisions listed in section 11.
