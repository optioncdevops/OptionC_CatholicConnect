# Phase 16 - Family, Household and Member Portal enhancements

State: **In Progress**: every owner decision taken 2026-12-07 (F1 to F16, sections 4 and 5); **step A built and database-tested 2026-12-07** (scripts 748 and 749 applied to the development database; backend, tests and frontend done; `LOG.md`, `TEST.md`); **step B built 2026-12-07** (scripts 848 to 850 applied to the development database 2026-12-07; backend, tests and frontend done); **step D (Households) built 2026-12-08** (script 852 applied to the development database twice 2026-12-08, db-test 46/46 and E2E 15/15 passed; backend, tests, frontend, database test and E2E script done; owner decisions F17 to F20, section 6); **step C (Certificate Requests) built 2026-12-08** (script 853 applied to the development database twice 2026-12-08, db-test 41/41, E2E 13/13; design in section 7); steps E and F Not Started. Not a legacy migration: an owner request ("Master Prompt - Parish Management Functional Enhancements"). Nothing is built; no script, endpoint or page exists yet. The pasted request was cut off in its section 16 (Testing) after "Duplicate"; the rest of section 16 and anything after it is missing.

Service: `Parish` (API port 5084, gateway `/parish`), app `Source/Frontend/parish`, schema `Parish` in `optionccom_parish`. The "Member Portal" is the same `parish` app signed in with role 10 Member (`ParishRoleIds.Member`, phase 14 O6); there is no separate member app.

## 1. What already exists (analysis, read from the code and scripts)

| Area | What is there | Where |
|---|---|---|
| Family | `Parish.Family` (Code unique per parish, address, mailing address, `MissionParishId`, `BaseCommunityId`, **`HeadMemberId`**, IsActive, soft delete) | script 064, 084; `FamilyController` |
| Member | `Parish.Member` with **one** `FamilyId` and `ParishId` (no membership history), `RelationshipTypeId`, `DateOfBirth` NOT NULL, `MaritalStatus`, `UserId` / `HasPortalAccess` (sign-in) | script 064; `MemberController` |
| Relationship | `Parish.RelationshipType` (Id, Name, IsActive), 10 legacy rows: Father, Mother, Grandfather, Grandmother, Legal Guardian, Stepfather, Stepmother, Son, Unknown, Daughter. **No** Self, Husband, Wife, Child, Dependent; no eligibility column | script 063 |
| Head of Family | `Family.HeadMemberId` (the family form's Head select; legacy rule: first member becomes head on insert). No history, no eligibility rule, may be NULL | script 064 |
| Family transfer | `Parish.usp_FamilyTransfer_Manage` 1: **immediate**, same diocese only (P13), one transaction moves the family, its members and their `dbo.UserDetails.ParishId`, clears base community and president; refuses when the family code (-99) or a member code (-13) already exists in the target. `Parish.FamilyTransfer` is the log (from / to parish and mission parish, feedback, date, by). No approval, no status, no destination acceptance | scripts 065, 084; `FamilyTransferController` (feature 5) |
| Sacrament registers | `Parish.Baptism`, `Eucharist`, `Confirmation`, `Matrimony`, `Funeral` (+ Anointing, no certificate), each with its own `ParishId` (the registering parish, **never changed by a transfer**) and a NULL-able `MemberId`. A role 10 caller already sees "the entries of the members of the own family" **within the caller's parish**. `Parish.MemberSacrament` is a free-text summary, not a filed record | scripts 076 to 080, 510 |
| Register requests | `Parish.SacramentRequest`: one entry per request, Kind 1-5, RequestFor 1 certificate / 2 correction, Status 1 requested / 2 approved / 3 rejected, one open request per entry (`UX_SacramentRequest_Open`), decision note, notification to pastor and requester; `/my-requests` for the requester | scripts 081, 098; `SacramentRequestController`, `MySacramentRequest` |
| Certificates | Report service renders the four certificates (DevExpress, per-parish template choice and designer) from ActionId 7 of each register procedure; the Parish app opens a viewer page. No stored PDF, no download control | `Doc/Backend/SacramentCertificates.md`, `BaptismCertificate.md` |
| One-time token pattern | `dbo.LoginTransfer` (single use, 2 minutes, `UsedAt`) | script 076 (dbo) |
| Notifications | `Parish.Notification`, in-app only, plain text title and content, written inside the deciding procedure's transaction. E-mail is off (no SMTP values). No template table | script 081 |
| Codes | `Parish.CodeCounter` (ParishId, CodeKind 1 to 3 by `CK_ParishCodeCounter_CodeKind`) | script 064 |
| Menu and rights | `Parish.ModuleFeature` / `ModuleRight`, feature-level 0 / 1 / 2 per role; role 10 holds Read on a short list (O6) and **no register feature** (9 to 12) | scripts 054, 148, 151 |
| Diocese | the Diocese service reads `Parish.Family` only for counts and delete guards; it has no family, member or register pages | scripts 068, 101 to 106 |

All parishes of all dioceses live in one database (`optionccom_parish`), so a transfer or a family formation across parishes, or across dioceses, can be one SQL transaction: no cross-database workflow is needed.

## 2. Gap analysis

| # | Requirement | Gap | Proposal (reuse first) |
|---|---|---|---|
| G1 | Head of Family flag | `HeadMemberId` exists | **Reuse `Family.HeadMemberId`**; no flag on the member row. Add `Parish.RelationshipType.IsHeadEligible bit` (configurable, not hard-coded ids) and `Parish.FamilyHeadHistory` (FamilyId, previous and new member, effective date, reason, by, at). The change goes through one procedure, atomically |
| G2 | Relationship master | no Self / Husband / Wife / Child / Dependent | seed new rows only if the owner wants them (Q3); never renumber the legacy ids |
| G3 | Legacy families without a valid head | head NULL, archived, deleted, in another family, or ineligible | a read-only **data correction report** (no automatic assignment, no gender or record-order rule) |
| G4 | Membership history (formation, transfer, household) | `Member.FamilyId` only | new `Parish.FamilyMembership` (MemberId, FamilyId, ParishId, RelationshipTypeId, StartedOn, EndedOn, EndReason, source type and reference); backfilled with one open row per live member. `Member.FamilyId` / `ParishId` stay as the current pointer, so the 25+ existing procedures are untouched |
| G5 | Member Portal menus | none | new `ModuleFeature` rows under a "Parish" header for role 10: Family Profile, Sacramental Records, Certificate Requests, Family Transfer, Family Formation. Eligibility (head, adult) is checked by the API per request, not by the menu alone |
| G6 | Family Profile (read-only) | staff Family Details exists, write-oriented | a member endpoint that reads only the caller's own family (resolved from the token's `UserId` -> `Member`), field-level privacy (no other member's e-mail, phone, income, date of birth unless decided, Q8); the shared Family Details view in a read-only mode |
| G7 | Sacramental Records | today: whole family sees the whole family's entries, **current parish only**; members hold no register right | new member endpoint over the five registers by `MemberId` **across parishes** (a baptism registered in the old parish stays visible after a transfer); individual = own entries, head = family entries with a member filter. This **narrows** today's role 10 behaviour (Q7) |
| G8 | Certificate requests, multi-item | `SacramentRequest` is one entry, 3 statuses, no item status | new `Parish.CertificateRequest` (header: reference, requester, date, purpose, remarks, status) and `Parish.CertificateRequestItem` (Kind, EntryId, **issuing ParishId = the entry's register parish**, item status, decision, reason). Keep `SacramentRequest` for corrections; retire its certificate path (Q5) |
| G9 | Eligibility | - | eligible = a live register entry linked to the member (`MemberId`) of a kind with a certificate (Baptism, First Communion, Confirmation, Matrimony); the `MemberSacrament` summary and unlinked entries are not eligible. One open item per entry (filtered unique index) |
| G10 | Approval at the issuing parish | approvals are scoped to the caller's parish | items route to the entry's `ParishId`; a request spanning two parishes is split by item, each parish decides its own items; header status derived from the items |
| G11 | Generate after approval, one-time download | rendered on demand, no control | on approval the Report API renders the PDF and stores it in the Parish portal folder under `Doc_BasePath` (never `wwwroot`); a download asks for a short-lived single-use token (pattern of `dbo.LoginTransfer`); the download claims the item with one conditional UPDATE (concurrent second call loses), streams the file, then marks it downloaded (date, time, user); a failed render or a stream error before completion releases the claim. Admin **reissue** with mandatory reason and history. Limitation: the server cannot know the browser saved the file; "delivered" means the response body was written completely |
| G12 | Households | nothing | new `Parish.Household` (reference via `CodeCounter` kind 11 (built 2026-12-08: the planned kind 4 is already Baptism, kinds 1 to 10 are taken), name, address with the shared controls, `HeadMemberId`, status), `Parish.HouseholdFamily` (StartedOn, EndedOn, reason; filtered unique index on FamilyId WHERE EndedOn IS NULL = one active household per family); feature "Households" under People. Address kept independent of the family address (no overwrite) unless Q10 says otherwise |
| G13 | Transfer workflow | immediate move | new `Parish.FamilyTransferRequest` + status history (Pending Source, Pending Destination, Returned, Rejected, Cancelled, Completed); on final acceptance reuse the existing move logic (moved into one procedure both paths call) and write the existing `Parish.FamilyTransfer` log with the request reference; end the household association, close and reopen membership rows. Code clash at the destination (-99 / -13) needs a rule (Q4) |
| G14 | Cross-diocese transfer | deferred (P13) | same database, so technically one transaction; needs the owner decision of P13 question 2 (Q4) |
| G15 | Family Formation | nothing | new `Parish.FamilyFormationRequest` (+ two consent rows, status history); on completion: new family code from the destination parish's counter, the two members' `FamilyId` / `ParishId` moved, membership rows closed and opened, old families kept, no child moved, an old family whose head leaves must get a new head first |
| G16 | Notifications | in-app only, no templates, no e-mail | in-app `Parish.Notification` rows for every event of section 12 of the request, titles from the message catalog; templates and e-mail only after the SMTP decision (Q9) |
| G17 | Diocese administrator scope | no family or register pages in the Diocese app | backend scope rule now (diocese of the parish), Diocese pages in a later step (Q11) |
| G18 | Head of Family permissions | - | head is derived per request from `Family.HeadMemberId` in SQL (no token claim), so a head change takes effect on the next call with no recalculation job |

## 3. Phased plan (proposed order)

Each step: numbered re-runnable scripts from the next free number (**698** at the time of writing; re-check `Source/Database/2.Script` and other branches), API with xUnit tests, e2e script, `npm run check` in `parish`, architecture notes in both places, security and standards review.

| Step | Content | Depends on |
|---|---|---|
| A Foundation | G1 head eligibility and history (F2), G2 seeds Self, Husband, Wife (F3), G3 correction report, G4 membership history and backfill, the head-change action on Family Details | ready |
| B Member Portal (read) | G5 menu, G6 Family Profile (F16), G7 Sacramental Records (F4) | A |
| C Certificate requests | G8 to G11 with F8 to F10: member request page, parish Certificate Requests page, one-time view in the report viewer, reissue, history, notifications | B |
| D Households | G12 with F12: list, form, details, associate / remove family, change head of household, activate / deactivate, history | A |
| E Family Transfer | G13, G14 with F5 to F7: request (head or admin), source and destination review, completion, Transfer History section; the immediate transfer removed | A, D |
| F Family Formation | G15 with F1, F14, F15: request, consents, reviews, completion, and a **Family Formation History page** (owner request 2026-12-07: its own page listing every formation with previous families and parishes, new family and parish, members, effective date, reference, approvals and status), plus the formation entries in Family Details | A, E |

Step G (Diocese pages and e-mail) is dropped by F11 and F13. Notifications (F11, in-app) are built inside each step.

## 4. Owner decisions (2026-12-07, F1 to F10)

| # | Topic | Decision |
|---|---|---|
| F1 | Family Formation age | **18 and above** on the effective date, from `Member.DateOfBirth` |
| F2 | Head of Family eligibility | **Adults in a parent role**: Father, Mother, Grandfather, Grandmother, Legal Guardian, Stepfather, Stepmother eligible; Son, Daughter, Unknown not; the member must also be 18+ and active. Stored as `Parish.RelationshipType.IsHeadEligible`, never hard-coded ids |
| F3 | New relationship types | **Add Self, Husband, Wife** as new ids after the existing 10 (no renumbering), all head-eligible |
| F4 | Sacramental record visibility | **Own records only; the Head of Family sees every family member's records, adults included**, with a member filter; read across parishes by `MemberId`. Narrows today's role 10 rule (whole family) in the five register list procedures |
| F5 | Immediate admin transfer | **Removed.** The Transfer action of the Families page creates a request; every transfer needs source approval and destination acceptance |
| F6 | Code clash at the destination | **Refuse as now** (-99 family code, -13 member code); the destination cannot accept until staff fix the clash |
| F7 | Cross-diocese transfer | **Allowed**; the source and destination parishes approve as for any transfer; diocese administrators can view, no diocese approval step. Supersedes the deferral of P13 |
| F8 | Certificate request type | New multi-item request (G8); today's Sacramental Requests stay for corrections only (assumed from the owner's answers, not contradicted) |
| F9 | Certificate view and download | **Through the existing report viewer**: an approved item opens in the Report viewer (rendered from the register at that time, no stored PDF), where the member can view, print or download. **Once viewed, the View / Download action is hidden in the member's grid** with an "Already downloaded" state. The open is authorised by a short-lived single-use token claimed on the server (conditional UPDATE), recorded with date, time and user; a failed render releases the claim. Replaces the store-on-approval proposal of G11 |
| F10 | Reissue | **Pastor (6) and Admin (1)** of the issuing parish, mandatory reason, recorded in history |

## 5. Owner decisions, second round (2026-12-07, F11 to F16)

| # | Topic | Decision |
|---|---|---|
| F11 | Notifications | **In-app only, permanently** (`Parish.Notification`, the header bell); no e-mail and no template table. G16 reduces to in-app rows |
| F12 | Households | **Same parish only**: a household belongs to one parish and only that parish's families join it; a transferred family leaves its household. The household address stays independent of the family addresses (no overwrite) |
| F13 | Diocese administrators | **No Diocese pages or diocese access**: families, households, transfers and certificate requests are managed by the parishes only (the owner first said diocese should see transfers and certificate requests, then settled on "it all comes under parish"). G17 dropped; the "Diocese Administrator" rows of the request's access table are not built |
| F14 | Family Formation consent | **Portal confirmation or staff record**: a member with sign-in confirms in the Member Portal; for a member without sign-in, parish staff record the consent with a mandatory note. Both audited |
| F15 | Family Formation within one family | **Not allowed**: the two members must belong to different families |
| F16 | Family Profile privacy | Other members' **name, relationship, Head of Family flag and status** only; e-mail, mobile, date of birth, income and photo hidden. A member sees all of their own details; the family address and phone are shown to all members. Staff pages unchanged |

## 6. Owner decisions, step D (2026-12-08, F17 to F20)

| # | Topic | Decision |
|---|---|---|
| F17 | Head of Household | **The Head of Family rule (F2)**: an active, unarchived member aged 18 or over whose relationship is head-eligible, in one of the household's current families. The family heads are not changed by it |
| F18 | Deactivate | **Keeps the families and freezes the household**: an inactive household cannot be edited, given a family or a new head. Removing a family, activating and the delete check stay allowed |
| F19 | Delete | **Soft delete only when the household has no current families**; the association history is kept |
| F20 | Member Portal | The **Family Profile shows the household** reference, name and Head of Household (when the family is in one) |

No open owner question remains for this phase.

## 7. Step C design (2026-12-08, from G8 to G11, F4, F8 to F11)

Script `853_Parish_CertificateRequest.sql` (853: `origin/dev` uses up to 847).

- **Tables.** `Parish.CertificateRequest` (header: `ParishId` = the requester's parish, `Code` `CR0001` from `CodeCounter` kind 12 of that parish, `RequestedBy`, `Purpose`, `Remarks`, `RequestedAt`; the header status is derived from the items on read). `Parish.CertificateRequestItem` (`Kind` 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony; `EntryId`; `MemberId`; `IssuingParishId` = the entry's register parish; `Status` 1 Pending, 2 Approved, 3 Rejected, 4 Viewed, 5 Cancelled; decision, view and reissue columns; one open item per entry: filtered unique index on `(Kind, EntryId)` where `Status IN (1, 2)`). `Parish.CertificateRequestHistory` (one row per action of an item). `Parish.CertificateViewTicket` (pattern of `dbo.LoginTransfer`: `uniqueidentifier` key, item, user, `ExpiresAt` 2 minutes, `UsedAt`).
- **Eligibility (G9, F4).** A live entry of kind 1 to 4 linked to a member the caller may view in the Member Portal (the own member; the Head of Family every live, not archived member of the family), in any parish (Matrimony: groom or bride). Funeral, Anointing and the `MemberSacrament` summary are not eligible.
- **Approval (G10).** Each item is decided by the staff of its issuing parish (Certificate Requests page, feature 133 beside New Registrations; default rights roles 1, 6, 7, 11, 12 Read/Write). Reject needs a note. **Reissue (F10)**: roles 1 and 6 of the issuing parish, mandatory reason, the item goes from Viewed back to Approved, recorded in the history.
- **Member page (F8).** My Family > Certificate Requests (feature 132; role 10 Read/Write by default): new request (eligible entries, purpose, remarks), my items with their status, cancel a pending item, history, and **View Certificate** on an approved item.
- **One-time view (F9).** View Certificate asks the Parish API for a ticket (approved item of the caller only); the page opens the existing Report viewer with `?ticket=...`; the Report service claims the ticket with one conditional UPDATE (unused, unexpired, same user; the item goes from Approved to Viewed with the date, time and user), then renders the entry for its issuing parish (the register procedure's ActionId 7 with the issuing parish, so the header, logo and signature are the issuing parish's). A failed render releases the claim (Viewed back to Approved). The same ticket may refill the same viewer for 10 minutes (DevExpress may ask for the data again); after that the grid shows "Already downloaded".
- **Template.** The issuing parish's built-in choice for the sacrament (Report Settings); a parish's own (custom) template falls back to its base layout for a member view (open item: the custom layout is read for the token's parish only).
- **Notifications (F11).** New request: an in-app row to every Admin and Pastor of each issuing parish (`ParishId` = that parish). Decision and reissue: a row to the requester (`ParishId` = the requester's parish).
- **Retired (F8).** The "Certificate" choice of Sacramental Requests: new requests accept Correction only (validator and form); old rows and the table are kept.

## 8. Step E decisions and design (2026-12-08, from G13, G14, F5 to F7, F11, F12, F13)

| # | Topic | Decision |
|---|---|---|
| F21 | When the family moves | **At acceptance**: the family, its members and their sign-ins move the moment the destination parish accepts; the requester's proposed date is information only; the acceptance date is the effective transfer date |
| F22 | Who approves and accepts | **Feature rights**: any user with Read/Write on the new Family Transfers page (feature 307) of that parish (by default roles 1, 6, 7, 11, 12, adjustable in User Rights); a Member (role 10) never approves |

Script `855_Parish_FamilyTransferRequest.sql`.

- **Tables.** `Parish.FamilyTransferRequest` (`Code` `FT0001` from `CodeCounter` kind 13 of the source parish; family; source and destination parish; reason, proposed date, remarks; `Status` 1 Pending Source, 2 Pending Destination, 3 Returned, 4 Rejected, 5 Cancelled, 6 Completed; the source and destination decisions; `EffectiveOn`; one active request per family: filtered unique index where `Status IN (1, 2, 3)`), `Parish.FamilyTransferRequestHistory` (one row per action), `Parish.FamilyTransfer` gains `RequestId` (the completed request; the older rows have none).
- **Workflow.** The Head of Family (Member Portal, My Family > Family Transfer, feature 306) or parish staff (Family Transfers page, feature 307, and the Transfer action of the Families page) asks; the source parish approves, returns (for correction) or rejects; the destination parish accepts, returns or rejects; a returned request is corrected and resubmitted by its requester (or the source staff) and starts at the source again; the requester or the source staff cancel while it is pending at the source or returned. Same parish refused; one active request per family; a destination is any live main parish of any diocese (F7). Acceptance refuses a family or member code clash at the destination (F6) and moves the family in one transaction (F21): the family (its mission parish and base community cleared), its live members, their sign-ins (`dbo.UserDetails` parish and diocese), the `Parish.FamilyTransfer` log row with the request; the existing triggers close and open the membership rows (G4) and end the household association (F12).
- **Removed (F5).** The immediate transfer: `FamilyTransferController` (`TransferFamily`, `GetTransferOptions`, `GetFamilyHistory`) and `Parish.usp_FamilyTransfer_Manage` are replaced; the Transfer action of the Families page creates a request.
- **Transfer History.** The Family History page shows, for staff of the family's current parish, every request and every older direct transfer: reference, previous and destination diocese and parish, transfer date, reason, initiated by, approved by, accepted by, status.
- **Notifications (F11).** New or resubmitted: the Admins and Pastor of the source parish. Source approval: the destination's Admins and Pastor and the requester. Returned or rejected: the requester. Completed: the requester, every family member with a sign-in, the source parish's Admins and Pastor.
- **Menus.** 306 Family Transfer (child of 300 My Family, role 10 Read/Write; the API lets only the Head of Family ask), 307 Family Transfers (main menu item, roles 1, 6, 7, 11, 12 Read/Write), in the phase 16 block 300 to 307.

## 9. Step F decisions and design (2026-12-09, from G15, F1, F14, F15)

| # | Topic | Decision |
|---|---|---|
| F23 | Who starts, consent | **Parish staff only, no member consent** (owner 2026-12-09; supersedes F14 for formation): a user with Read/Write on Family Formations starts the request; members are neither asked nor shown a portal page. They are notified in-app (F11) when a formation including them completes |
| F24 | Approvals and destination | **The new family belongs to the parish of one of the two members.** A request whose two members are in different parishes needs the other parish's approval first, then the destination's; a request within one parish, or one whose destination is the partner's parish, needs only the destination's approval. Any diocese (same database, F7) |
| F25 | A leaving Head of Family | **Blocked until changed**: when a member heads an old family that keeps other live members, the destination's approval is refused until staff change that family's head (the existing Change Head Of Family dialog of step A). An old family left with no live member is kept and set Inactive (head cleared). Families are never deleted |
| F26 | History page | **One Family Formations page with two tabs**: Requests (the workflow) and History (the completed formations with the previous families and parishes, the new family and parish, the members, the effective date, the reference and the approvals); plus the formation entries in the Family History page |

Script `857_Parish_FamilyFormation.sql`.

- **Tables.** `Parish.FamilyFormationRequest` (`Code` `FF0001` from `CodeCounter` kind 14 of the requesting parish; `RequestingParishId`, `PartnerParishId` (the other member's parish, may equal it), `DestinationParishId` (one of the two); new family name, phone, e-mail, address (the shared address controls), `HeadMemberId` (one of the two, head-eligible relationship, 18+), the proposed date (information), remarks; `Status` 1 Pending Partner Parish, 2 Pending Destination, 3 Rejected, 4 Canceled, 5 Completed; the partner and destination decisions; `NewFamilyId`, `EffectiveOn` (the completion date)), `Parish.FamilyFormationMember` (two rows per request, the XRef: member, previous family, previous parish, the new relationship), `Parish.FamilyFormationHistory` (one row per action: 1 requested, 2 approved by the partner parish, 3 rejected, 4 canceled, 5 completed). One active request per member (filtered unique index on `FamilyFormationMember` over a persisted active flag is not possible across tables, so the procedure checks it under `UPDLOCK, HOLDLOCK`).
- **Rules (checked at the request and again at completion).** Two different live, active, unarchived members aged 18 or above (F1, on the completion date), in different families (F15); no active formation or family transfer request (step E) for either member's family; the staff caller's parish holds the first member; the partner is picked from the own parish or, in another parish, found by parish, Member Reference and date of birth (staff never browse another parish's members); each new relationship is active, the head's head-eligible (F2).
- **Completion (destination approval, one transaction).** The F25 head rule (-6); a member code clash at the destination for a member who changes parish (-13, F6); the new family code from the destination's counter (kind 1, its prefix) or, when that parish uses manual codes, the code the approver types (-99 when taken); the family created (Active, head set); both members moved (family, parish, relationship), their role 10 sign-ins moved to the destination parish and diocese; an old family with no live member left set Inactive; optionally associated with an active household of the destination parish (F12); the membership triggers of step A close and open the rows (G4). Children and other members are never moved.
- **Procedure** `Parish.usp_FamilyFormation_Manage`: 1 add, 2 cancel (the requesting parish, while pending), 3 own-parish candidates (paged, search), 4 details (request, members, history), 5 list (`@Box` 1 awaiting the caller's parish, 2 every request involving it; status filter; the History tab is box 2 with status Completed), 6 approve (partner, or destination = completion), 7 reject, 8 partner lookup (parish, reference, date of birth), 9 parishes (paged), 10 households of the caller's parish (paged), 11 the formations of one family (Family History page). Same layout as 853 and 855 (2 cancel, 3 a list; recorded in `known-deviations.md`).
- **Notifications (F11).** New request: the Admins and Pastor of the parish that must act. Partner approval: the destination's. Rejected or completed: the requesting parish's (and on completion the two members with a sign-in).
- **Menu.** 308 Family Formations (`/family-formations`, a main menu item, roles 1, 6, 7, 11, 12 Read/Write), in the phase 16 block from 300. No Member Portal page (F23).
- **After the reviews (2026-12-09).** Completion refuses a moving member whose sign-in holds any staff role, primary or in `dbo.UserRole` (-10); the partner lookup is a POST, returns only the name, family, parish and diocese, and is audited in `Parish.FamilyFormationLookup` with at most 20 misses a day per user (the misses of a request naming another parish's member count too); a family's formations list only the formations the caller's parish took part in; members are told the family name, never the staff note; the procedure gained ActionId 12 (the form lists). The same staff-sign-in rule was added to the transfer acceptance by script 858 (-6). Scripts 857 and 858 applied 2026-12-09.
