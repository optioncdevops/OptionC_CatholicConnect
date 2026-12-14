# Phase 16 - Tests

## Step A: Head of Family and membership history

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-07) |
| xUnit | `dotnet test CatholicConnect.slnx`: every project passes; new `FamilyHeadControllerTests`, `FamilyHeadValidatorTests`, `FamilyHeadServiceTests` | Pass (2026-12-07; Parish 6,002 API + 2,907 Application after the role 10 test) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-07) |
| Script | `748_Parish_FamilyHead.sql` and `749_Parish_FamilyHead_RefusalCommit.sql`, each run twice with `sqlcmd -C -I -b` on `optionccom_parish`; the second runs changed nothing; backfill 3 open periods for the 3 live members, 10 head-eligible types, both triggers present | Pass (2026-12-07) |
| Database | `db-test-748-family-head.sql`: 34 of 34 assertions pass (T01 to T38, T32 removed, T19b added); R1 to R4 (the report, two result sets) match the expected rows by eye | Pass (2026-12-07; the first run found the ROLLBACK of a refusal inside INSERT ... EXEC, fixed by script 749) |
| Plan | `db-plan-748-family-head.sql` on 10,000 families and 100,000 members: report page 1 171 ms, issue filter 172 ms, search 219 ms, page 100 by name descending 319 ms, eligible members 0 ms; insert of 100,000 members with the trigger 15.9 s (no baseline without the trigger) | Pass with notes: search and page 100 are over the 200 ms target at this volume |
| E2E | `Source/Tests/E2E/Parish/phase-3-people/e2e-phase3.ps1` direct (http://localhost:5084): 39 of 41; E3-02 (13 relationship types), E3-17, E3-18, E3-52, E3-54 updated for step A and passing; E3-41 and E3-46 fail for a reason older than this phase (the script counts photos in `{Doc_BasePath}/Members/Photos`, the API stores them under the `DPCommon` portal folder since 2026-12-02). A FamilyHead e2e script is not written yet; not run through the gateway | Pass with 2 known failures |

### Browser checks for the owner (UI)

| # | Check | State |
|---|---|---|
| UI-1 | Family Details (edit): no Head select; the Members card shows "Change Head Of Family" for Read/Write and not for Read Only | Not Run |
| UI-2 | The dialog lists only active members of 18 or older with an eligible relationship, without the current head; a family with none shows "No Eligible Member" | Not Run |
| UI-3 | Save with an empty member, an empty reason or a future date: inline errors, focus on the first, no API call | Not Run |
| UI-4 | A valid change: toast "Family Details" / the API message, the Head badge moves, the previous and new head with a sign-in get a notification | Not Run |
| UI-5 | Family History: Transfer History and Head Of Family History cards; a change through the dialog shows "Change Head Of Family" with its reason, a change through an import or the member form shows "Family Or Member Save" | Not Run |
| UI-6 | Head Of Family Report: paged on the server, search, sort by Id / Family Name / Issue, the issue filter, Edit opens the family | Not Run |

## Step B: Member Portal (Family Profile, Sacramental Records)

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-07) |
| xUnit | every project passes; new `FamilyProfileControllerTests`, `SacramentalRecordControllerTests`, `SacramentalRecordValidatorTests`, `FamilyProfileServiceTests`, `SacramentalRecordServiceTests` | Pass (2026-12-07; Parish 6,015 API + 2,919 Application) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-07) |
| Scripts | 848, 849 and 850, each twice on `optionccom_parish` (second runs changed nothing); 849 needed 691 to 695 (pastor signatures and logos, not yet on the development database), applied first with the owner's go-ahead, each twice | Pass (2026-12-07) |
| Database | `db-test-848-member-portal.sql`: 22 of 22 asserted checks pass (T01, T02, T06 to T25); R1 to R7 (procedures with several result sets) match by eye | Pass (2026-12-07) |
| Plan | `db-plan-848-member-portal.sql` on 10,000 families, 100,000 members and 50,000 baptisms: records, viewable members and profile 0 ms; Baptism list role 10 not head 89 ms (422 reads), role 10 head 78 ms, staff 31 ms | Pass (2026-12-07) |
| E2E | direct (http://localhost:5084): `e2e-phase5-baptism` 12 / 12, `-eucharist-confirmation` 12 / 12, `-matrimony` 12 / 12, `-anointing-funeral` 11 / 11 (after their clean-up also clears the family heads; the first runs failed on the Family.HeadMemberId foreign key and their five leftover test dioceses were removed with each script's own clean-up block); `e2e-phase3` 39 / 41 (E3-41, E3-46: the older photo-folder issue); new `phase-16-family-household/e2e-phase16-family-head-member-portal.ps1` 13 / 13 (steps A and B through the API and the real FeatureAccessFilter). Not run through the gateway | Pass (2026-12-07) |

### Browser checks for the owner (UI)

| # | Check | State |
|---|---|---|
| UI-7 | Signed in as a member (role 10): the Parish section shows the folder My Family with Family Profile and Sacramental Records | Not Run |
| UI-8 | Family Profile: family information, My Details with the own e-mail, mobile and date of birth, the members with relationship, Head Of Family and You badges, status; no other member's contact details; nothing editable | Not Run |
| UI-9 | Sacramental Records as a member who is not the head: own entries only, no filter | Not Run |
| UI-10 | Sacramental Records as the head: every family member's entries, the Family Member filter; an entry registered in another parish shows that parish | Not Run |
| UI-11 | The register pages (if a parish grants role 10 a register right): a member who is not the head sees only the own entries | Not Run |

## Step D: Households

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-08) |
| xUnit | every project passes; new `HouseholdControllerTests` (16), `HouseholdAccessTests` (6), `HouseholdValidatorTests` (17), `HouseholdServiceTests` (53) | Pass (2026-12-08; Parish 5,985 API + 2,967 Application) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-08) |
| Script | `852_Parish_Household.sql` applied to the development database twice on 2026-12-08 (no error; the second run changed 0 rows) | Pass |
| Database | `db-test-852-household.sql`: T01 to T45 and T35b asserted (objects and menu row 131, every write ActionId with its refusals, head candidates, code kind 11, the trigger on transfer and delete, the frozen inactive household, the inactive check before the address), R1 to R3 by eye; rolled back | Pass: 46 / 46, R1 to R3 as expected, rolled back (2026-12-08) |
| E2E | `e2e-phase16-household.ps1` direct: HH-01 sign-ins; HH-02 401 / 403 / options; HH-03 family choices; HH-04 head candidates (F17); HH-05 save refusals; HH-06 save 201 and `HH0001`; HH-07 details; HH-08 list, filter, bad sort; HH-09 change head; HH-10 associate and remove; HH-11 Family Profile household (F20); HH-12 update, deactivate, frozen (F18); HH-13 delete refused with families (F19), activate, remove; HH-14 transfer leaves the household, delete, history kept; HH-99 clean-up | Pass: 15 / 15 against a Parish API on port 5094 (2026-12-08; the first run failed HH-02 on a wrong property path in the script, `setting.parishCountryId`, fixed) |

### Browser checks for the owner (UI)

| # | Check | State |
|---|---|---|
| UI-12 | People > Households: list paged on the server, search, sort, Filter By Status; View, Edit, Activate / Deactivate and Delete for Read/Write only | Not Run |
| UI-13 | Add Household: the families ticked in the server-paged table (since 2026-12-11: search, paging, the ticks kept across pages and searches, the unticked boxes disabled at 20 with the info alert, the "{n} Selected" badge, Selected Families with Remove), the Head Of Household from the chosen families, the address defaults; the reference shown after save | Not Run |
| UI-14 | Household Details: the four cards; Associate Family, Remove Family Association (reason required), Change Head Of Household ("No Eligible Member" when empty); an inactive household is frozen | Not Run |
| UI-15 | Family Profile (member): the Household card only when the family is in a household | Not Run |

## Step C: Certificate Requests

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-08) |
| xUnit | every project passes; Parish API.Tests 6072, Application.Tests 3015; Report API.Tests 214, Application.Tests 78 (new controller, access, validator and service tests; the Report ticket tests) | Pass (2026-12-08) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-08) |
| Script | `853_Parish_CertificateRequest.sql` applied to the development database twice on 2026-12-08 (no error; the second run changed 0 rows) | Pass |
| Database | `db-test-853-certificate-request.sql`: T01 to T38 with T19b, T22b, T33b (objects and menu rows, eligibility F4/G9, add and refusals, cancel, approve / reject by the issuing parish only, role 10 refused, ticket issue / claim / refill / wrong kind / release / expiry / two tickets, reissue roles and the open-item conflict, history visibility, unique index, unknown ActionId); R1, R2 by eye; rolled back | Pass: 41 / 41 (2026-12-08) |
| E2E | `e2e-phase16-certificate-requests.ps1` direct (port 5094): CR-01 sign-ins; CR-02 401 / 403 / 403; CR-03 eligibility; CR-04 refusals; CR-05 save 201 and CR0001, 409 duplicate; CR-06 my list; CR-07 cancel; CR-08 approvals of each parish; CR-09 decisions and notification; CR-10 ticket; CR-11 claim then no second ticket, "already downloaded"; CR-12 reissue roles and history; CR-99 cleanup | Pass: 13 / 13 (2026-12-08) |
| Regression | `e2e-phase6-requests.ps1` (corrections only, E6A-02b; setup fixed for step B) 11 / 11; `e2e-phase16-household.ps1` 14 / 15 before script 854 (HH-11: another developer's script had overwritten menu row 129), 15 / 15 after it | 2026-12-08 |
| Menu ids (script 854) | applied twice; `db-test-854-menu-renumber.sql` 4 / 4; `db-test-848` 22 / 22, `db-test-852` 46 / 46, `db-test-853` 41 / 41 after it; E2E `e2e-phase16-household` 15 / 15, `e2e-phase16-certificate-requests` 13 / 13, `e2e-phase16-family-head-member-portal` 13 / 13 | Pass (2026-12-08) |

| # | Check | State |
|---|---|---|
| UI-16 | My Family > Certificate Requests: New Request (eligible entries only, purpose required), the grid, Cancel Request, History | Not Run |
| UI-17 | View Certificate: the confirm, the one-time viewer with the issuing parish's header, print / download; back, the row reads "Already Downloaded" | Not Run |
| UI-18 | Certificate Approvals: Pending filter, Approve (note), Reject (reason required), Reissue only for Admin / Pastor, History | Not Run |
| UI-19 | Sacramental Request form: Correction only | Not Run |

## Step E: Family Transfer workflow

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-09) |
| xUnit | Parish API.Tests 6162, Application.Tests 3043 (the three controller test classes, access, validator and service tests of the family transfer) | Pass (2026-12-09) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-09) |
| Script | `855_Parish_FamilyTransferRequest.sql` and `856_Parish_FamilyTransferRequest_ListPaging.sql` (procedure v2, the list pages on keys first) each applied to the development database twice on 2026-12-09 (no error; the second run changed 0 rows) | Pass |
| Database | `db-test-855-family-transfer.sql`: T01 to T37 (objects, menu rows, the dropped immediate transfer; add and its refusals (not the head, own parish, mission parish, another parish's family, a second active request); the member's list; decisions in the wrong place or state; return, correction, approve, accept with the family and member code clashes, the move of the family, members and sign-ins to the destination parish and diocese, the log row, the notifications; the family history with a direct transfer before 855; reject, cancel, codes per source parish; a former head refused); rolled back | Pass: 37 / 37 (2026-12-09, after 855 and after 856) |
| Plan | `db-plan-855-family-transfer.sql`: ActionIds 5, 11 and 12 on 10,000 families, 100,000 requests, 300,000 history rows and 2,000 parishes; record ms and logical reads | 855: Outgoing 1,900 ms, 153,000 reads on `dbo.Parish` (fixed by 856); 856: Outgoing 547 ms (120 reads), Incoming 31 ms, search + sort page 50 1,417 ms, destinations 94 / 558 ms, history < 1 ms (2026-12-09) |
| E2E | `e2e-phase16-family-transfer.ps1` (port 5094): FT-01 sign-ins; FT-02 401 / 403 / 403; FT-03 destinations; FT-04 refusals (400, 400, 403 not the head, 422 own parish); FT-05 save 201 and FT0001, 409 second request; FT-06 the family's list; FT-07 outgoing / incoming / bad box; FT-08 details; FT-09 return and correction; FT-10 approve and the wrong-place refusals, notification; FT-11 accept moves the family, members and sign-ins; FT-12 Transfer History; FT-99 cleanup | Pass: 13 / 13 (2026-12-09) |
| Regression | `e2e-phase16-family-head-member-portal` 13 / 13, `e2e-phase16-household` 15 / 15, `e2e-phase16-certificate-requests` 13 / 13; `e2e-phase3.ps1` 34 / 36 after E3-30 to E3-34 were retired (E3-41, E3-46: the photo folder, failing since before this phase) | 2026-12-09 |

| # | Check | State |
|---|---|---|
| UI-20 | My Family > Family Transfer: New Request for the head (destination search, reason, proposed date, remarks), disabled while a request is open; Correct And Resubmit and Cancel Request for the requester; Details | Not Run |
| UI-21 | Family Transfers: Outgoing / Incoming, Filter By Status; Approve, Return, Reject at the source; Accept, Return, Reject at the destination; Correct And Resubmit, Cancel Request; Details (members, history) | Not Run |
| UI-22 | Families: Request Transfer only with Read/Write on Family Transfers and for an active family; Family History > Transfer History with the new columns and the old direct transfers | Not Run |

## Step F: Family Formation

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-09) |
| xUnit | Parish API.Tests 6245, Application.Tests 3077 (controller, access, validator and service tests of the family formation) | Pass (2026-12-09) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-09) |
| Script | `857_Parish_FamilyFormation.sql` and `858_Parish_FamilyTransferRequest_StaffSignIn.sql` (the step E acceptance refuses a staff sign-in, -6) each applied twice on 2026-12-09 (no error; the second run changed 0 rows) | Pass |
| Database | `db-test-857-family-formation.sql`: T01 to T32 with T13b, T28b, T28c (objects, menu row; add refusals: Member, first member of another parish, unmatched partner, same member, same family, head, destination; same-parish completion with the F25 refusal, the staff-role refusal, the counter code, the members, the empty old family Inactive, the household, the notices; two parishes with the partner approval first, the member code clash; destination with manual codes (-98, -99, the household of another parish); reject, cancel; an active transfer blocks; the partner lookup, its audit and its limit; a family's formations) | Pass: 35 / 35 (2026-12-09, applied); `db-test-855` with T24b (858) 38 / 38 |
| Plan | `db-plan-857-family-formation.sql` on 50,000 requests | Applied: list 62 / 438 ms, search 547 ms (472 reads on Member), History tab 198 ms, candidates 297 ms, parishes 589 ms, family 42 ms (2026-12-09) |
| E2E | `e2e-phase16-family-formation.ps1` (port 5094): FF-01 sign-ins; FF-02 401 / 403; FF-03 options; FF-04 pickers; FF-05 partner lookup (POST; removed with the lookup by script 871); FF-06 refusals; FF-07 save and FF0001, 409; FF-08 list and details; FF-09 the F25 refusal then the completion; FF-10 two parishes; FF-11 reject and cancel; FF-12 History tab and Family History; FF-99 cleanup | Pass: 13 / 13 (2026-12-09) |
| Regression | `e2e-phase16-family-transfer` 13 / 13, `e2e-phase16-family-head-member-portal` 13 / 13, `e2e-phase16-household` 15 / 15, `e2e-phase16-certificate-requests` 13 / 13 | 2026-12-09 |

| # | Check | State |
|---|---|---|
| UI-23 | Family Formations: Requests tab (Awaiting This Parish / All Requests, status filter), History tab; New Request (since script 870: Other Parish, Member Of, Member select, Relationship In The New Family, Add Member, the members grid with Remove; a one-member request, several members, a child member, a member of the other parish; Head Of Family offers only the adult members; Parish Of The New Family only with a member of the other parish), address; Approve (manual family id, household), Reject (reason), Cancel Request, Details | Not Run |
| UI-24 | Families > Family History: the Family Formation History card (one Members column since script 870) | Not Run |

### Script 870: Family Formation with any number of members (2026-12-11)

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings (only the file-lock MSB3027 of running APIs) | Pass (2026-12-11) |
| xUnit | Parish API.Tests 6484, Application.Tests 3163 (validator, controller, access and service tests of the members contract and the partner picker) | Pass (2026-12-11) |
| Frontend | `npm run check` in `Source/Frontend/parish` (only the chunk-size notice) | Pass (2026-12-11) |
| Script | `870_Parish_FamilyFormation_Members.sql` applied twice on 2026-12-11 | Pass |
| Database | `Source/Tests/Database/Parish/family-formation/db-test-870-family-formation-members.sql` (rolled back) 10 / 10; `db-test-857-family-formation.sql` no longer runs against 870 (it calls the 857 parameters; superseded) | Pass (2026-12-11) |
| E2E | `e2e-phase16-family-formation.ps1` (port 5094, the new build): the members body, FF-05b the other parish's member picker, FF-06 empty and duplicate members, FF-13 a one-member request | Pass: 15 / 15 (2026-12-11) |

### Script 871: the partner lookup removed (2026-12-11)

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-11) |
| xUnit | Parish API.Tests 6478, Application.Tests 3162 (the lookup's controller, service, validator and access tests removed; the attribute test checks `FindFamilyFormationPartnerCandidates` is a POST) | Pass (2026-12-11) |
| Frontend | no change; `npm run check` in `Source/Frontend/parish` | Pass (2026-12-11) |
| Script | `871_Parish_FamilyFormation_RemoveLookup.sql` applied twice on 2026-12-11 (exit 0) | Pass |
| Database | `Source/Tests/Database/Parish/family-formation/db-test-871-family-formation-remove-lookup.sql` (read only) 5 / 5; `db-test-870` still 10 / 10 | Pass (2026-12-11) |
| E2E | `e2e-phase16-family-formation.ps1` (port 5094, the new build): the old FF-05 lookup case removed, FF-05b renamed FF-05 (the other parish's member picker) | Pass: 14 / 14 (2026-12-11) |

### Scripts 882 and 883: My Household and the household retire rule (2026-12-14)

| Area | Check | State |
|---|---|---|
| Build | `dotnet build CatholicConnect.slnx --no-incremental` 0 errors, 0 warnings | Pass (2026-12-14) |
| xUnit | Parish API.Tests 6512, Application.Tests 3186 (new `MyHouseholdControllerTests` (7), `MyHouseholdServiceTests` (6); `HouseholdServiceTests` gains the `SetStatusAsync` HasFamilies -> 409 case; with the Sacrament Applications tests of script 877) | Pass (2026-12-14) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-14) |
| Script | `882_Parish_MyHousehold.sql` and `883_Parish_Household_DeactivateWithoutFamilies.sql` applied twice on 2026-12-14 | Pass |
| Database | `Source/Tests/Database/Parish/my-household/db-test-882-my-household.ps1` (SqlClient, rolled back, checksums compared): `usp_MyHousehold_Manage` 1 and 2, menu row 313 and the 313 access of v4 for the head and a non-head; no file for 883 | Pass: 19 / 19 (2026-12-14) |
| E2E | `e2e-phase16-household.ps1` not re-run: HH-12 deactivates a household that still has families and expects 200, which script 883 refuses (409); the case must be changed | Not Run |

| # | Check | State |
|---|---|---|
| UI-26 | Family Profile (any member of a family in a household): the Household card above Family Members (name, reference, head, address, families and members, status, joined on); Parish Registration without the Household rows; View My Household only for the Head of Household | Not Run |
| UI-27 | My Household (Head of Household): in the menu after Family Profile; summary card, Families table, View Members; a member who is not the head has no menu entry and gets the API's 403 on `/my-household` | Not Run |
| UI-28 | Households list and details: Deactivate and Delete only for a household without families; Activate still offered for an inactive household; the new deactivate confirm text | Not Run |

### Script 884: family member requests (2026-12-14)

| Area | Check | State |
|---|---|---|
| xUnit | Parish API.Tests 6521, Application.Tests 3199 (new `FamilyMemberRequestControllerTests` (9 cases), `FamilyMemberRequestServiceTests` (13 cases)) | Pass (2026-12-14) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-14) |
| Script | `884_Parish_FamilyMemberRequest.sql` applied twice on 2026-12-14 (exit 0) | Pass |
| Database | `Source/Tests/Database/Parish/family-member-request/db-test-884-family-member-request.ps1` (SqlClient, rolled back, `Parish.Registration` checksum and `Parish.Member` count compared): ActionIds 9 (saved, -96 twice, -15, 0, -3, -9), 10 (head, non-head), 5 (source, both searches), 4 (source, sender), 11, 2 (the head's family whatever is sent), unknown ActionId 50001 | Pass: 20 / 20 (2026-12-14) |
| E2E | `e2e-phase16-family-member-request.ps1` (port 5199): FMR-01 sign-ins; FMR-02 401 x3; FMR-03 options; FMR-04 empty list, administrator 403; FMR-05 the son 403 (list and add); FMR-06 400; FMR-07 request 201; FMR-08 409 waiting request and existing member; FMR-09 the head's list; FMR-10 New Registrations source Application and family, search "Application"; FMR-11 View: source, sent by, the family's address; FMR-12 approval with another family sent, the person joins the head's family; FMR-13 approved with member id, 4 members on the Family Profile; FMR-14 rejection and its reason; FMR-15 inactive family 409; FMR-99 cleanup | Pass: 16 / 16 (2026-12-14) |

| # | Check | State |
|---|---|---|
| UI-29 | Family Profile (Head of Family of an active family): Add Family Member in the header (not for another member, not for an inactive family); the dialog's required fields and inline errors; Save shows "Request Sent Successfully. The Parish Will Review It." titled Family Profile; the same person again gives the API's 409; the Family Member Requests card under Family Members lists the request as Waiting, then Approved with the Member Id or Rejected with the reason; another member sees neither the button nor the card | Not Run |
| UI-30 | New Registrations: the Source column (Application / Public Registration) on Family Requests and Member Requests; search "Application"; View of an application request shows Source, Sent By and Family; Approve shows the info alert and no family picker, and the person joins the head's family; a public member registration still offers the family picker | Not Run |

## Certificate Return For Correction (script 859)

| Area | Check | State |
|---|---|---|
| xUnit | Parish API.Tests 6259, Application.Tests 3088 (the return and resubmit controller, validator and service tests) | Pass (2026-12-09) |
| Frontend | `npm run check` in `Source/Frontend/parish` | Pass (2026-12-09) |
| Script | `859_Parish_CertificateRequest_ReturnForCorrection.sql` applied twice on 2026-12-09 (no error; the second run changed nothing) | Pass |
| Database | `db-test-859-certificate-return.sql`: T01 to T10 (the widened checks and index; return by staff only, Pending only, the notice; a returned item stays open; resubmit by the requester only, the purpose and remarks corrected, back to Pending, the notice; -7; cancel of a returned item); `db-test-853` 41 / 41 again | Pass: 10 / 10 (2026-12-09) |
| E2E | `e2e-phase16-certificate-requests.ps1` with CR-13 (return without a reason 400; return 200; the member's list shows it returned; resubmit without a purpose 400; resubmit 200; a second resubmit 409) | Pass: 14 / 14 (2026-12-09) |

| # | Check | State |
|---|---|---|
| UI-25 | Certificate Approvals: Return For Correction (reason required); Certificate Requests: the Returned For Correction status, Correct And Resubmit (the parish's reason shown, purpose and remarks), Cancel Request of a returned certificate | Not Run |
