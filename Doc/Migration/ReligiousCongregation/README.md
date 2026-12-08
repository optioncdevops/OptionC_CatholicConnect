# Religious Congregations - grooming and design

> **Status:** Design accepted with the proposed defaults (owner, 2026-11-19: "do as which is best, will change it by showing review"); the owner reviews each phase as it is built. Plan and status board: `.claude/phases/ReligiousCongregation/PHASES.md`.
> **Branch:** `dev_religion_congregation`.

## 1. Purpose

Catholic Connect covers the Church from the diocese down to its institutions. Religious congregations (orders of men and women such as the Jesuits, the Salesians, the IHM Sisters or the Sisters of Charity) live and work inside a diocese. They have houses, run schools and hospitals, serve in parishes, send members to other institutions for a time and send members abroad for studies or missions.

This module adds two menus to the Diocese portal:

| Menu | Covers |
|---|---|
| **Religious Men Congregations** | Orders and societies of priests and brothers (clerical or lay), including their religious seminarians |
| **Religious Women Congregations** | Orders and societies of sisters |

## 2. How it works in the US (the facts the design follows)

- **The diocese is the customer.** Most US dioceses keep the register of congregations working in them in an Office for Consecrated Life (also called the Vicar or Delegate for Religious).
- **A congregation is not owned by the diocese.** Its chain is Generalate → US Province → local House. One province usually covers many dioceses, and one congregation can be present in many dioceses.
- **Canon law decides who owns which data:**
  - The bishop gives written consent before a house is opened in the diocese (c. 609).
  - A work or parish the bishop entrusts to a congregation needs a written agreement (c. 681, c. 520).
  - The bishop appoints a religious to a diocesan office on the superior's proposal (c. 682).
  - Vows, formation, moves between houses and health are the congregation's internal life.
- **Canonical right:** most congregations are of *Pontifical right*. A *Diocesan right* congregation is founded in one diocese and stays under that bishop's care.
- **Forms:** a *religious institute* (public vows) or a *society of apostolic life* (no public vows, for example the Vincentians or the Maryknoll Fathers). A men's congregation is *clerical* (mostly priests) or *lay* (brothers).

## 3. What exists today, and what this module changes

| Existing | Where | What this module does with it |
|---|---|---|
| Religious Men, Religious Women, Seminarians pages (features 15, 16, 43) | `dbo.ReligiousPerson` type 8 / 9 / 35, DPCommon (Diocese and Parish) | **Kept.** A person is recorded there once and becomes a congregation **member** through a link. The lists get a Congregation column. |
| Pastors (Priests page) | `Diocese.Person` + `dbo.UserDetails` (pastor = `UserId`), column `Diocese.Person.InstituteId` | A religious priest becomes a member of a men's congregation through his `UserId`. `InstituteId` is replaced by the membership (RC10). |
| Institutes page (feature 12) | `Diocese.Institute` (Code, Name, ManageBy 1 Men / 2 Women, per diocese) | This is the legacy **per-diocese congregation list**. It is **retired**: its rows become congregation requests (RC10). |
| Formation history of a person | `dbo.ReligiousPersonFormation`, `dbo.FormationStage` (14 stages, men and women) | **Reused** for the Formation tab. Three men's stages are added (RC9). |
| Parish institutions (schools, hospitals of a parish) | `Parish.Institution`, `Parish.InstitutionMember` | **Referenced**: a member can be assigned to a parish institution, and a congregation's work can point at one. **Replaced by the institution register (Institutions IN1, 2026-12-01, `Doc/Migration/Institution/README.md` 5.4):** both tables are dropped by script 814 (written, not applied). |
| Legacy `dbo.ReligiousCongregation` (CHMS) | legacy database, 0 rows | Not migrated (nothing to migrate). |

## 4. Decisions (proposed, waiting for approval)

| # | Decision | Why |
|---|---|---|
| RC1 | **Who enters the data.** The diocese (Office for Consecrated Life) enters everything with the existing Diocese login. From phase RC6, an invited **congregation user** (the Local Superior or Provincial Delegate) signs in to the same Diocese portal, sees only their own congregation and maintains its houses, members, formation, assignments, absences and works. The presence, agreement, entrusted parishes and agreement documents stay diocese-only. | Matches who owns what under canon law. No new app or sign-in service is needed. |
| RC2 | **One global congregation master** in `dbo`, maintained by the platform admin in the **Acutis** portal (ParishAcutis service). A diocese cannot create a master row: it sends a **request**, and Acutis approves it (as a new congregation or linked to an existing one) or rejects it. On approval, the congregation is added to the requesting diocese automatically. | One row per congregation in the whole US: no duplicate spellings, national reports work, and a member keeps their congregation when they move to another diocese. |
| RC3 | **Two menus, one data model.** `CongregationType` 1 = Men, 2 = Women (the values `Diocese.Institute.ManageBy` already uses). Diocese menu: group **70 Religious Congregations** (Church Profile section, beside Institutes) with **71 Religious Men Congregations** and **72 Religious Women Congregations**. | The same tables and procedures serve both menus. A Men endpoint can never read or change a Women row: every procedure checks the type. |
| RC4 | **All congregation objects are in `dbo` and the code is in DPCommon** (Diocese and Parish). The Acutis master code is in ParishAcutis. | The Parish portal reads congregations (RC12), and the owner decision of 2026-11-12 puts DPCommon objects in `dbo`. |
| RC5 | **A member is an existing person.** A member links one `dbo.ReligiousPerson` (Men: type 8 or 35, Women: type 9) or one pastor (`dbo.UserDetails.Id`, men only). A person belongs to **one** congregation at a time. | No second list of people. Photo, sacraments, education and formation stay on the person. |
| RC6 | **Same tabs for both menus.** Both get a **Parishes** tab (RC13); only men can mark a parish **Entrusted**, and men also get the ordination stages. Women get no ordination items. Health and care are covered by the member status (Infirm, Retired) and notes. A separate health module stays out of scope until the owner asks. | One page module driven by the type, like `modules/ministries`. |
| RC7 | **Assignments** (where a member lives and works) are one table with six kinds: Residence (a house of the congregation), Congregation Work (a work of **any** congregation in the diocese), Parish Institution (`Parish.Institution`), Parish Ministry (a parish), **since Institutions IN1, 2026-12-01: kind 2 is Institution (an institution of the register of the diocese with a job role of that institution) and kind 3 is retired (refused); the labels are Residence, Institution, Parish Ministry, Diocesan Institution Or Office, Other / External**, Diocesan Institution or Office (text), Other / External (text, city, country). Each has a role, a start date, an **Is Temporary** flag with an expected end date, and an actual end date. A member has at most **one current residence**; ministries can overlap. | Covers "a sister goes to another hospital for the time being" (a temporary assignment with an expected end) and keeps the full history. |
| RC8 | **Away and abroad** is its own table: purpose (Higher Studies, Mission Assignment, Official / Congregation Business, Sabbatical / Renewal, Medical Treatment, Home Leave / Family Visit, Retreat / Chapter Meeting, Other), country, city, host institution, contact abroad, start date, expected return and actual return. The status is derived and never stored: Planned, Away, Overdue (past the expected return), Returned. Absences of one member cannot overlap. A member keeps their residence while away. | Answers "who is away now, where, why, and who is late coming back". |
| RC9 | **Formation reuses `dbo.ReligiousPersonFormation`.** New stages 15 Temporary Professed (men), 16 Perpetually Professed (men) and 17 Diaconate are seeded. The member row holds Entry Date, First Profession Date and Perpetual Profession Date. **Religious seminarians:** a type-35 seminarian can be a member of a men's congregation. The Seminarians page shows "Diocesan" when he is not. | Seminarians come in without a new person type. |
| RC10 | **`Diocese.Institute` is retired.** A one-time script turns each live institute into a pending request that carries its old id (`LegacyInstituteId`). When Acutis approves it, the pastors whose `Diocese.Person.InstituteId` points at it become members of the congregation. The Institutes menu (12) is then hidden, and the Institute report (script 102) reads congregations. | Avoids two lists of the same thing. |
| RC11 | **Thin controllers per menu.** Each sub-feature has one abstract base controller in the Diocese API with the actions, and two derived controllers (`Men…`, `Women…`) that carry `[FeatureAccess(71 / 72)]` and the type. | Fits the "one feature right per controller" rule of `FeatureAccessFilter` without copying action code. |
| RC12 | **The Parish portal reads, never writes:** congregations linked to the parish (serving or entrusted), congregations with a house in the parish, works located in the parish, and the religious serving in the parish or its institutions. | In the US a congregation does not belong to a parish. The diocese and the congregation keep the data. |
| RC13 | **Direct congregation-parish link** (owner, 2026-11-19). `dbo.CongregationParish` links a congregation's presence to a parish of the same diocese with a kind: 1 **Serves In** (men and women, any number of parishes, for example a sisters' community that serves a parish without a house there) or 2 **Entrusted** (men only, canon 520, one congregation per parish at a time). One **Parishes** tab on both menus. Built in RC1. | A congregation can serve a parish as a body before or without any house, work or named member being recorded. |

## 5. Database (all `dbo`, scripts numbered when the phase starts; numbered from 142 (RC0 to RC2: 142 to 160, renamed 460 to 478 at the merge of `dev` on 2026-11-23), because branch `dev_event` already uses 121 to 141)

Common columns of every main table: `IsDeleted bit`, `CreatedBy int`, `CreatedAt datetime2(3)` (UTC default), `UpdatedBy int`, `UpdatedAt datetime2(3)`. Keys are `int IDENTITY`. Every foreign key and every list filter or sort column is indexed in the same script. Uniqueness rules apply to live rows only (`WHERE IsDeleted = 0`).

### 5.1 Lookups (seeded with `MERGE`, ids fixed)

| Table | Rows |
|---|---|
| `dbo.CongregationHouseType` | 1 Convent, 2 Friary, 3 Monastery, 4 Residence, 5 Formation House, 6 Novitiate, 7 Retirement / Infirmary House, 8 Provincial House, 9 Other |
| `dbo.CongregationWorkType` | 1 Elementary School, 2 High School, 3 College / University, 4 Hospital, 5 Clinic / Health Center, 6 Retreat House, 7 Home For The Aged, 8 Children's Home, 9 Social Service Center, 10 Campus Ministry, 11 Other |
| `dbo.CongregationRole` (`AppliesTo` 1 House, 2 Ministry) | House: 1 Local Superior, 2 Assistant Superior, 3 Bursar, 4 Formator, 5 Novice Director, 6 Vocation Director, 7 Member. Ministry: 8 Pastor, 9 Associate Pastor, 10 Chaplain, 11 Principal, 12 Teacher, 13 Administrator, 14 Nurse, 15 Pastoral Associate, 16 Director Of Religious Education, 17 Youth Minister, 18 Parish Secretary, 19 Other |
| `dbo.AbsencePurpose` | 1 Higher Studies, 2 Mission Assignment, 3 Official / Congregation Business, 4 Sabbatical / Renewal, 5 Medical Treatment, 6 Home Leave / Family Visit, 7 Retreat / Chapter Meeting, 8 Other |
| `dbo.CongregationDocumentType` | 1 Agreement With The Diocese, 2 Bishop's Consent For A House, 3 Decree, 4 Constitutions, 5 Other |
| `dbo.FormationStage` (existing, new rows) | 15 Temporary Professed (men), 16 Perpetually Professed (men), 17 Diaconate |

Fixed values held by `CHECK` constraints and C# constants instead of tables: `CongregationType` (1 Men, 2 Women), `CanonicalRight` (1 Pontifical, 2 Diocesan), `InstituteForm` (1 Religious Institute, 2 Society Of Apostolic Life), presence `Status` (1 Active, 2 Withdrawn), request `Status` (1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn), `MemberStatus` (1 Active, 2 In Formation, 3 Retired, 4 Infirm, 5 Exclaustrated, 6 Left The Congregation, 7 Deceased), `AssignmentKind` (1 to 6, RC7).

### 5.2 Master (written only by ParishAcutis)

**`dbo.Congregation`**: one row per congregation in the system.

| Column | Type | Rule |
|---|---|---|
| `Id` | int identity | PK |
| `CongregationType` | tinyint | 1 / 2 |
| `Name` | nvarchar(250) | required; unique per type |
| `Abbreviation` | nvarchar(20) null | postnominal, e.g. SJ, SDB, IHM |
| `CanonicalRight` | tinyint | 1 / 2 |
| `InstituteForm` | tinyint | 1 / 2 |
| `IsClerical` | bit null | men only (null for women, by `CHECK`) |
| `HomeDioceseId` | int null | FK `dbo.Diocese`; required when Diocesan right |
| `Founder`, `FoundedPlace` | nvarchar(150) null | |
| `FoundedYear` | smallint null | 1000 to current year |
| `Charism` | nvarchar(1000) null | plain text |
| `FeastDay` | nvarchar(100) null | |
| `GeneralateAddress` / `GeneralateCity` / `GeneralateCountryId` | nvarchar(255) / nvarchar(100) / int null | FK `dbo.Country` |
| `Website` | nvarchar(255) null | |
| `LogoFileName` | nvarchar(255) null | server-named file |
| `IsActive` | bit | default 1 |

Indexes: `UX_Congregation_CongregationType_Name`, `IX_Congregation_List (CongregationType, Name) INCLUDE (Abbreviation, CanonicalRight, IsActive)`.

**`dbo.CongregationProvince`**: `Id`, `CongregationId` (FK), `Name` nvarchar(150) (unique per congregation), the address columns (`AddressLine1/2`, `City`, `StateId`, `ZipCode`, `CountryId`), `ProvincialSuperior` nvarchar(150) null, `Email`, `Phone`, `Website`, `IsActive`. Index on `CongregationId`.

**`dbo.CongregationRequest`**: `Id`, `DioceseId` (FK), `CongregationType`, `Name` nvarchar(250), `Abbreviation`, `ProvinceName` nvarchar(150) null, `Website` null, `Notes` nvarchar(1000) null, `Status`, `CongregationId` null (set on approval), `LegacyInstituteId` null (RC10), `ReviewNote` nvarchar(500) null (required on reject), `RequestedBy`, `RequestedAt`, `ReviewedBy`, `ReviewedAt`, and (owner decision 2026-11-24, option A, script 483) `CanonicalRight` tinyint null (1 Pontifical, 2 Diocesan), `InstituteForm` tinyint null (1 Religious Institute, 2 Society Of Apostolic Life), `IsClerical` bit null (men only, CHECK); NULL = not stated (the rows older than script 483). Indexes: `(Status, RequestedAt)`, `(DioceseId, Status)`. Rule: one pending request per diocese, type and name. The Request New Congregation dialog asks Canonical Right and Form (required, default Pontifical / Religious Institute) and, on the Men menu, Clerical Or Lay (required); a Diocesan request has no home diocese field: the requesting diocese is the home diocese.

### 5.3 Per diocese (written by the Diocese portal; later also by congregation users)

**`dbo.CongregationPresence`**: the congregation in this diocese.

| Column | Type | Rule |
|---|---|---|
| `Id` | int identity | PK |
| `DioceseId` | int | FK; from the token, never from the request |
| `CongregationId` | int | FK; unique per diocese |
| `ProvinceId` | int null | FK; must belong to the congregation |
| `ArrivedOn` | date null | |
| `Status` / `WithdrawnOn` | tinyint / date null | `WithdrawnOn` required when Withdrawn |
| `AgreementSignedOn` / `AgreementValidTo` | date null | ValidTo ≥ SignedOn |
| `ContactName`, `ContactEmail`, `ContactPhone` | nvarchar | the diocese's contact for the congregation |
| `Notes` | nvarchar(max) null | plain text |

Indexes: `UX_CongregationPresence_DioceseId_CongregationId`, `IX_CongregationPresence_List (DioceseId, Status) INCLUDE (CongregationId, ProvinceId)`.

**`dbo.CongregationHouse`**: `Id`, `PresenceId` (FK), `Name` nvarchar(200) (unique per presence), `HouseTypeId` (FK), `ParishId` null (FK `dbo.Parish`: the parish it lies in), `BishopConsentOn` date null, `EstablishedOn` date null, `ClosedOn` date null, the address columns, `Phone`, `Email`, `Notes`, `IsActive`. Indexes on `PresenceId` and `ParishId`. The local superior is not stored here: it is the current Residence assignment with role Local Superior.

**`dbo.CongregationMember`**

| Column | Type | Rule |
|---|---|---|
| `Id` | int identity | PK |
| `PresenceId` | int | FK |
| `ReligiousPersonId` | int null | FK `dbo.ReligiousPerson`; Men: type 8 or 35, Women: type 9 |
| `UserId` | int null | FK `dbo.UserDetails`; a pastor; men only |
| `PersonKey` | computed, persisted | `ReligiousPersonId` or `-UserId`; `CHECK` exactly one of the two is set |
| `EntryDate`, `FirstProfessionDate`, `PerpetualProfessionDate` | date null | in order when present |
| `MemberStatus` / `StatusDate` | tinyint / date null | |
| `Notes` | nvarchar(2000) null | |

Indexes: `UX_CongregationMember_PersonKey` (one congregation per person, live rows), `IX_CongregationMember_List (PresenceId, MemberStatus)`.

**`dbo.CongregationAssignment`** (RC7)

| Column | Type | Rule |
|---|---|---|
| `Id` | int identity | PK |
| `MemberId` | int | FK |
| `AssignmentKind` | tinyint | 1 to 6 |
| `HouseId` | int null | kind 1; house of the member's own presence |
| `WorkId` | int null | kind 2; a work of any presence in the same diocese. **Replaced in Institutions IN1, 2026-12-01** by `InstitutionId` (FK `dbo.Institution`, same diocese) and `InstitutionJobRoleId` (FK `Institution.JobRole`), script 799; `WorkId` dropped by 814 (written, not applied) |
| `ParishInstitutionId` | int null | kind 3; FK `Parish.Institution`, same diocese. **Kind 3 refused since Institutions IN1, 2026-12-01**; the column is dropped by 814 (written, not applied) |
| `ParishId` | int null | kind 4; same diocese |
| `PlaceName` / `PlaceCity` / `PlaceCountryId` | nvarchar(200) / nvarchar(100) / int null | kinds 5 and 6 |
| `RoleId` / `RoleNote` | int / nvarchar(100) null | FK `dbo.CongregationRole`: House roles for kind 1, Ministry roles otherwise; note required for Other |
| `IsTemporary` / `ExpectedEndDate` | bit / date null | expected end required when temporary |
| `StartDate` / `EndDate` | date / date null | `EndDate` null = current |
| `Notes` | nvarchar(1000) null | |

`CHECK`: exactly the target columns of the kind are filled. Indexes: `UX_CongregationAssignment_CurrentResidence (MemberId) WHERE AssignmentKind = 1 AND EndDate IS NULL AND IsDeleted = 0`, `IX (MemberId, StartDate)`, `IX (HouseId)`, `IX (WorkId)`, `IX (ParishInstitutionId)`, `IX (ParishId)`, and a filtered index for current temporary assignments by `ExpectedEndDate`.

**`dbo.CongregationAbsence`** (RC8): `Id`, `MemberId` (FK), `AbsencePurposeId` (FK), `CountryId` (FK, required), `City` nvarchar(100), `HostInstitution` nvarchar(200) null, `AddressAbroad` nvarchar(255) null, `ContactPhone`, `ContactEmail`, `StartDate`, `ExpectedReturnDate` null, `ReturnDate` null, `Notes`. `CHECK`: the return dates are not before the start. "Abroad" means the country differs from the diocese's country, and it is computed on read. Indexes: `(MemberId, StartDate)`, and `IX_CongregationAbsence_Open (MemberId) INCLUDE (ExpectedReturnDate, CountryId) WHERE ReturnDate IS NULL AND IsDeleted = 0`.

**`dbo.CongregationWork`** (**retired in Institutions IN1, 2026-12-01:** a congregation's work is now a kind 3 institution of the register owned by one of its presences; `dbo.CongregationWork` and `dbo.CongregationWorkType` are dropped by script 814, written, not applied): `Id`, `PresenceId` (FK), `WorkTypeId` (FK), `Name` nvarchar(200) (unique per presence), `ParishId` null (located in), `ParishInstitutionId` null (when the parish already records it), `StartedOn` / `EndedOn` date null, the address columns, `Phone`, `Email`, `Website`, `Notes`, `IsActive`. Indexes on `PresenceId` and `ParishId`. The head of a work is the current assignment with a ministry role such as Principal or Administrator.

**`dbo.CongregationParish`** (RC13): `Id`, `PresenceId` (FK), `ParishId` (FK, same diocese), `LinkKind` tinyint (1 Serves In, 2 Entrusted; `CHECK`; Entrusted only for a men's congregation, checked by the procedure), `StartedOn` date, `AgreementValidTo` date null (Entrusted), `EndedOn` date null, `Notes`. One live open link per presence and parish (`UX (PresenceId, ParishId) WHERE EndedOn IS NULL AND IsDeleted = 0`). A parish is entrusted to one congregation at a time: `UX (ParishId) WHERE LinkKind = 2 AND EndedOn IS NULL AND IsDeleted = 0`.

**`dbo.CongregationDocument`**: `Id`, `PresenceId` (FK), `HouseId` null (for a bishop's consent), `DocumentTypeId` (FK), `Title` nvarchar(200), `DocumentDate` date null, `ValidTo` date null, `FileName` (server-named), `OriginalFileName`, `ContentType`, `SizeBytes`. Files: PDF, JPEG or PNG, up to 5 MB, under `Doc_BasePath/Congregations/Documents` (the shared DPCommon folder).

**Phase RC6:** `dbo.CongregationUser` (`UserId`, `PresenceId`, `IsActive`), one new role "Congregation Superior" in `dbo.Role` (next free id) and its default rights on features 71 and 72.

### 5.4 Stored procedures (`@ActionId` in order, `DefaultNumber` in C#)

| Procedure | Caller | Actions |
|---|---|---|
| `dbo.usp_Congregation_Manage` | ParishAcutis | 1 insert, 2 update, 3 delete (refused when present in a diocese), 4 get, 5 list (paged), 6 options, 7 set logo, 8 clear logo |
| `dbo.usp_CongregationProvince_Manage` | ParishAcutis | 1 insert, 2 update, 3 delete (refused when used), 4 get, 5 list, 6 options |
| `dbo.usp_CongregationRequest_Manage` | Diocese, ParishAcutis | 1 insert, 2 withdraw, 3 approve (one transaction: create or link the master, create the presence, move the legacy institute's pastors in as members), 4 reject, 5 list, 6 get |
| `dbo.usp_CongregationPresence_Manage` | Diocese (+ Parish read) | 1 insert, 2 update, 3 delete (refused with houses, parish links or documents in RC1; members and works when those tables come), 4 get, 5 list, 6 options, 7 master options (type, not yet present), 8 province options |
| `dbo.usp_CongregationHouse_Manage` | Diocese | 1 insert, 2 update, 3 delete (refused with current residents: added in RC4, when residents exist), 4 get, 5 list, 6 options |
| `dbo.usp_CongregationMember_Manage` | Diocese | 1 insert, 2 update, 3 delete (unlink; ends open assignments), 4 get, 5 list, 6 person options (unlinked persons of the right type, name prefix) |
| `dbo.usp_CongregationAssignment_Manage` | Diocese | 1 insert, 2 update, 3 end, 4 delete, 5 get, 6 list (current / ending soon / ended), 7 target options (by kind) |
| `dbo.usp_CongregationAbsence_Manage` | Diocese | 1 insert, 2 update, 3 record return, 4 delete, 5 get, 6 list (away now / overdue / planned / returned) |
| `dbo.usp_CongregationWork_Manage` | Diocese | 1 insert, 2 update, 3 delete (refused with current assignments), 4 get, 5 list, 6 options (every work in the diocese). **Dropped by 814 (Institutions IN1, 2026-12-01, not applied); no caller since IN1** |
| `dbo.usp_CongregationParish_Manage` | Diocese | 1 insert, 2 update, 3 end, 4 delete, 5 list (filter kind, current / ended), 6 parish options (parishes of the diocese not yet linked) |
| `dbo.usp_CongregationDocument_Manage` | Diocese | 1 insert, 2 delete, 3 get, 4 list, 5 type options |
| `dbo.usp_CongregationFormation_Get` | Diocese | members in formation: current stage (latest `ReligiousPersonFormation` row), since, profession dates |
| `dbo.usp_CongregationParishView_Get` | Parish | the four read sets of RC12 for the token's parish |
| `dbo.usp_CongregationReport_Get` | Diocese | phase RC7 (section 8) |

Built in RC0 (2026-11-19): `usp_Congregation_Manage` action 6 also answers the live dioceses (the home diocese select); an approval as new creates the master with the canonical right, form and Clerical Or Lay the diocese stated in the request (since 2026-11-24, scripts 483 and 484; a Diocesan master gets the requesting diocese as its home diocese; a request that states nothing, sent before script 483, gives Pontifical / Religious Institute as before; Acutis can still edit the master), linking to an existing master changes nothing on it, and the province named by the request is found by name in the master or created; scripts 465 and 466 are later versions of the request and master procedures (same actions and codes).

Built in RC1 (2026-11-19): scripts 467 to 470. `usp_CongregationDocument_Manage` has action 5 (document type options). The presence delete (script 469, version 2) is refused with houses, parish links (current or ended) or documents; members and works join the check when their tables come. The house delete is not refused for current residents yet: that check is added in RC4. Parish options (action 6 of `usp_CongregationParish_Manage`) serve two callers: with a presence id (Add Parish dialog) the parishes already linked are left out, without one (house form) every parish of the diocese is offered. RC10 was built in RC1: script 470 turned the live `Diocese.Institute` rows into pending requests (0 on the development database) and set `Diocese.ModuleFeature` 12 to `IsActive = 0` (the menu is hidden; the Institutes API and the rights stay, because the access check does not read `IsActive`); the pastors' `Diocese.Person.InstituteId` move in RC2.

Built in RC2 (2026-11-19): scripts 471 to 478. `usp_CongregationMember_Manage` action 5 has the Status filter only (the House filter comes with RC4); action 6 (person options) offers on the Men menu the religious men (role 8), the seminarians (35) and the pastors with primary role 4 (Bishop), 6, 11 or 12, on the Women menu the religious women (9), at most 20. A membership with status 6 Left The Congregation shows as "Diocesan" in the person lists (scripts 475, 476) but still holds the person: the person cannot join another congregation until the membership is deleted (unlinked). The presence delete (script 473, version 3) is also refused with live members. RC10 is completed by script 474 (request version 3): approving a Men request with a `LegacyInstituteId` inserts the requesting diocese's pastors whose `Diocese.Person.InstituteId` is that institute as Active members, already-members skipped; the column is left as is. The plan check at 100,000 people found that action 6 scanned `dbo.ReligiousPerson` (3,348 reads); scripts 477 and 478 (versions 2 and 3) choose the candidates of each source on key columns first (89 reads).

Built in RC3 (2026-11-19): scripts 300 and 301 (numbered from 300, see `.claude/phases/ReligiousCongregation/BUILD-BRIEF.md`). Script 300 seeds the stages 15 to 17; the Religious Men, Seminarians and Pastors forms offer and accept them with no code change (their procedures read `dbo.FormationStage` by `IsForWomen`). The formation procedure has three actions, so it is named `dbo.usp_CongregationFormation_Manage` (not `_Get`): 1 formation list, 2 member history (the person's `dbo.ReligiousPersonFormation` rows, or `Diocese.PersonFormation` for a pastor), 3 stage options of the type. **In-formation rule (RC3):** a live member who is a religious person (pastors are not listed) with status 2 In Formation, or status 1 Active, not perpetually professed (no Perpetual Profession Date and the current stage is not 14 or 16) and not ordained; the current stage is the latest formation row by date. Religious seminarians (type 35 members of a men's congregation) are listed on the Men menu like any other member.

**Changed 2026-11-27 (owner): no Diaconate in the Congregation portal.** The congregation records religious-life formation (aspirancy, postulancy, novitiate, vows); priestly formation and ordination (Diaconate, Priesthood) belong to the Seminary module, which goes live on the same day, so an ordination is recorded in one place. Script `618_Congregation_Formation_NoDiaconate.sql` (written, not applied) stops the portal offering or saving stage 17; rows already recorded stay. The shared `dbo.FormationStage` list is not changed: it also serves the Religious Men, Seminarians and Pastors pages, and its split into religious and priestly stages is to be agreed with the Seminary developer. A religious seminarian (for example a Jesuit in temporary vows) has both: his vows here and his priestly stages and ordination in the Seminary portal, which the congregation will show read only.

Built in RC4 (2026-11-20): scripts 302 to 307. Both procedures have seven actions: the absence procedure adds action 7 (purposes, countries and the diocese's country: no lookup endpoint is reachable with features 71 / 72) and the assignment action 7 also returns the roles of the kind and, for kind 6, the countries. **Kind 2 Congregation Work** needs `dbo.CongregationWork` (RC5): `WorkId` exists without its foreign key and the procedure answers -9 (the API 422 "Congregation Work Assignments Are Not Available Yet.") until RC5 adds the table, the foreign key and a new procedure version. Kind 5 (Q1, free text) has a place name and an optional city, kind 6 also an optional country. The assignment status is derived on the server date: 1 Current, 2 Ending Soon (expected end within 30 days), 3 Overdue (temporary, past the expected end, not ended), 4 Ended; the absence status: 1 Planned, 2 Away, 3 Overdue, 4 Returned (the Away Now filter lists Away and Overdue); abroad = the country differs from `dbo.Diocese.CountryId`. Absences of a member cannot overlap (each starts on or before the other's end; the end is the return, else the expected return, else open); a past absence can be recorded with its return date (Q2: record only). The house delete is refused with current residents (house v2), the member unlink ends the open assignments on the server date and leaves the absences (member v4), and the list counts Away Now (presence v4). Script 307 (assignment v2) came from the plan check.

Built in RC5 (2026-11-20): scripts 330 to 336 (the RC5 number range 330 to 349, because RC6 is built in parallel). `dbo.CongregationWork` has the columns of 5.3; when only a parish institution is given the work's parish is set to that institution's parish, and an institution of another parish than the one given is refused. The head of a work is derived: the latest current kind 2 assignment with role 11 Principal or 13 Administrator. `usp_CongregationWork_Manage` action 6 returns the work types and the active works of every presence of the diocese (both types). Kind 2 assignments are accepted by assignment v3 (333): a live work of a live presence of the same diocese, either type; the foreign key `FK_CongregationAssignment_CongregationWork` exists (330). The presence delete is also refused with works (v5, 332). `usp_CongregationParishView_Get` keeps the `_Get` name with three actions (1 congregations, 2 religious serving, 3 one congregation); "related to the parish" = an active presence with an open Serves In / Entrusted link, a house or a work located in the parish; "religious serving" = current assignments of kind 4 to the parish, kind 3 to its institutions and kind 2 to works located in the parish (the works were added to the design's "parish or its institutions"; confirm at the RC5 review). Script 336 (v2) came from the plan check. The Parish menu entry is `Parish.ModuleFeature` 113 Religious Congregations (335), rights copied from 100 Institutions.

Built in RC9 (2026-11-20, reports and dashboard): scripts 420 to 423. The report procedure kept the design's name `dbo.usp_CongregationReport_Get` (5 actions: 1 summary per presence, 2 away members, 3 assignments ending, 4 houses, 5 works) and serves both the Diocese report (scope `@DioceseId`) and the portal (scope congregation / province / house from the token); script 423 (v2) came from the plan check. Away Now counts every live member (any status, as the congregation list), the overdue are absences past their expected return, abroad compares the country with the presence diocese's; the assignments report lists open temporary assignments within the window (1 to 365 days, default 30) and the overdue ones. A Local Superior's summary counts the house and its current residents; works and parishes are 0 for a Local Superior (they belong to the presence), and the portal works list is not exposed. The Dashboard v5 (421) adds Congregations (present) and Religious Away Now; the Institutes card stays (it still counts the retired `Diocese.Institute`).

Every Diocese procedure takes `@DioceseId` and `@CongregationType` from the server, and from RC6 also `@PresenceId` for a congregation user. A row of another diocese, of the other type or of another presence answers "not found". The answer codes follow the existing ones (0 not found, -99 duplicate, -4 in use). New codes are listed in each script header, for example: type does not match, person already in another congregation, absences overlap, member already has a current residence, assignment target outside the diocese.

## 6. API

Route template `api/v1/[controller]/[action]`. Each list is server-paged (`PagedQueryDTO` in, `PagedResult<T>` out). Messages come from the service's catalog ("Saved Successfully.", "Updated Successfully.", "Deleted Successfully."). Business code is in DPCommon (Diocese / Parish) and ParishAcutis.

### 6.1 ParishAcutis (Acutis portal; new features 12 Congregations and 13 Congregation Requests — first 10 / 11, moved by script 482 on 2026-11-24)

| Controller | Actions |
|---|---|
| `Congregation` | `GetCongregations`, `GetCongregation`, `GetCongregationOptions`, `SaveCongregation`, `UpdateCongregation`, `DeleteCongregation`, `GetCongregationLogo`, `SaveCongregationLogo`, `DeleteCongregationLogo` |
| `CongregationProvince` | `GetProvinces`, `GetProvince`, `SaveProvince`, `UpdateProvince`, `DeleteProvince` |
| `CongregationRequest` | `GetRequests`, `GetRequest`, `ApproveRequest` (as new, or link to an existing congregation), `RejectRequest` |

### 6.2 Diocese (features 71 Men, 72 Women; RC11 `Men…` / `Women…` pairs)

| Controller pair | Actions |
|---|---|
| `{Men|Women}Congregation` | `GetCongregations`, `GetCongregation`, `GetCongregationOptions`, `GetMasterOptions`, `GetProvinceOptions`, `SaveCongregation`, `UpdateCongregation`, `DeleteCongregation` |
| `{Men|Women}CongregationRequest` | `GetRequests`, `SaveRequest`, `WithdrawRequest` |
| `{Men|Women}CongregationHouse` | `GetHouses`, `GetHouse`, `GetHouseOptions`, `SaveHouse`, `UpdateHouse`, `DeleteHouse` |
| `{Men|Women}CongregationMember` | `GetMembers`, `GetMember`, `GetPersonOptions`, `SaveMember`, `UpdateMember`, `DeleteMember` |
| `{Men|Women}CongregationFormation` | `GetFormation`, `GetMemberFormation`, `GetFormationStageOptions` (RC3) |
| `{Men|Women}CongregationAssignment` | `GetAssignments`, `GetAssignment`, `GetTargetOptions`, `SaveAssignment`, `UpdateAssignment`, `EndAssignment`, `DeleteAssignment` |
| `{Men|Women}CongregationAbsence` | `GetAbsences`, `GetAbsence`, `GetAbsenceOptions` (RC4), `SaveAbsence`, `UpdateAbsence`, `RecordReturn`, `DeleteAbsence` |
| `{Men|Women}CongregationWork` | `GetWorks`, `GetWork`, `GetWorkOptions`, `SaveWork`, `UpdateWork`, `DeleteWork` (**removed in Institutions IN1, 2026-12-01**; `{Men|Women}CongregationAssignment/GetJobRoleOptions` added for kind 2 Institution) |
| `{Men|Women}CongregationParish` | `GetParishes`, `GetParishOptions`, `SaveParish`, `UpdateParish`, `EndParish`, `DeleteParish` (Entrusted refused on the Women menu) |
| `{Men|Women}CongregationDocument` | `GetDocuments`, `GetDocumentTypeOptions`, `GetDocumentFile`, `SaveDocument`, `DeleteDocument` |
| `CongregationReport` (RC7 phase) | `GetSummary`, `GetAwayMembers`, `GetAssignmentsEnding`, `GetHouses`, `GetWorks` |

That is about 50 actions per menu.

### 6.3 Parish (one new Parish feature, read only)

| Controller | Actions |
|---|---|
| `ParishCongregation` | `GetCongregations` (congregations linked to the parish as Serves In or Entrusted, houses in the parish, works in the parish), `GetReligiousServing` (current assignments to the parish or its institutions), `GetCongregation` (profile view) |

## 7. Pages

All labels are Title Case. Lists use the shared `DataTable` with the `server` prop, and every wait uses the shared loaders. Toasts show the page title and the API message unchanged.

### 7.1 Diocese app: one module `congregations`, driven by the type

| Route | Page |
|---|---|
| `/religious-men-congregations`, `/religious-women-congregations` | **List**: Congregation, Abbreviation, Province, Houses, Members, Away Now, Status. Buttons **Add Congregation** and **Request New Congregation** (modal). Second tab **My Requests** (Pending / Approved / Rejected, Withdraw). |
| `/add-religious-men-congregation`, `/edit-religious-men-congregation` (and `women`) | **Form**: Congregation (searchable, from the master), Province, Arrived On, Status, Withdrawn On, Agreement Signed On, Agreement Valid To, Contact Name, Contact Email, Contact Phone, Notes. |
| `/religious-men-congregation` (id in `location.state`) | **Congregation Details** with tabs: **Profile** (master card, read only, plus the presence), **Houses**, **Members**, **Formation**, **Assignments**, **Away & Abroad**, **Works** (since Institutions IN1, 2026-12-01 **Institutions**: read only, the kind 3 institutions of the presence, a row opens the institution), **Parishes**, **Documents** |
| `/religious-men-congregation-member` | **Member Details** with tabs: **Details** (person summary, Entry Date, First Profession, Perpetual Profession, Status), **Assignments** (timeline), **Away & Abroad**, **Formation** (read; Edit opens the person form) |

What each tab shows:
- **Houses:** Name, Type, Parish, Local Superior, Residents, Established On, Active.
- **Members:** Name, Kind (Priest / Brother / Seminarian / Sister), House, House Role, Status, Away. Filters: Status, House. **Add Member** picks an existing person, with a link to add a new person on the Religious Men / Women / Seminarians page.
- **Formation:** Member, Current Stage, Since, First Profession, Perpetual Profession.
- **Assignments:** Member, Kind, Place, Role, Temporary, Start, Expected End. Filters: Current, Ending In 30 Days, Ended.
- **Away & Abroad:** Member, Purpose, Country, City, Host Institution, Start, Expected Return, Status. Filters: Away Now, Overdue, Planned, Returned.
- **Works:** Name, Type, Parish, Head, Started On, Active. (Replaced in Institutions IN1, 2026-12-01 by the read-only **Institutions** tab over the register.)
- **Parishes:** Parish, Link (Serves In / Entrusted), Started On, Agreement Valid To, Ended On. Add Parish (kind, parish, start date, notes); Entrusted offered on the Men menu only.
- **Documents:** Type, Title, Date, Valid To, Download, Delete.

**Form pages (owner, 2026-11-26): add and edit are pages, never dialogs, in the `diocese`, `congregation` and `parish-acutis` apps.** Diocese: Add Congregation (`/add-religious-men-congregation`, `/add-religious-women-congregation`, the same page as Edit), Request New Congregation (`/request-religious-{men|women}-congregation`), and the add / edit pages of houses, members (add), assignments, absences, works, parish links and documents (`/add-religious-{men|women}-congregation-{house|member|assignment|absence|work|parish|document}`, `/edit-…` where editable); they return to the tab they came from. Congregation portal: `/add-house`, `/edit-house`, `/add-work`, `/edit-work`, `/add-user`, `/edit-user`, `/propose-parish`, `/add-assignment`, `/edit-assignment`, `/add-absence`, `/edit-absence`, `/add-formation-stage`, `/edit-formation-stage`. Acutis: `/add-congregation-user`, `/edit-congregation-user`. One-step actions stay dialogs (End Assignment, End Link, Record Return, Transfer, Approve / Decline, Reset Password, Reject Request) and so do read-only views. Every list keeps the Actions column first; every form has Save first, then Cancel. The note on RC1 below is history.

Built in RC1 (2026-11-19): **Add Congregation** stays a modal on the list; there is no `/add-religious-men-congregation` or `/add-religious-women-congregation` route. The edit routes (`/edit-religious-men-congregation`, `/edit-religious-women-congregation`) and the details routes exist; the details page has the tabs Profile, Houses, Parishes and Documents, and RC2 to RC5 append the others.

Built in RC2 (2026-11-19): the **Members** tab shows Name, Kind, Status, Entry Date, First Profession, Perpetual Profession, with the Status filter only; the House, House Role and Away columns and the House filter come with RC4. **Add Member** searches the person on the server and links to the Religious Men / Seminarians (Men) or Religious Women (Women) page; row actions View and Delete. Member Details (`/religious-men-congregation-member`, `/religious-women-congregation-member`, member id in `location.state`) has the tab **Details** (person summary read only; Entry Date, First Profession Date, Perpetual Profession Date, Status, Status Date, Notes); RC3 and RC4 append Formation, Assignments, Away & Abroad. The list has the Members column (Away Now comes with RC4) and the Profile tab a Members count. The Congregation column is on Religious Men, Religious Women and Seminarians in the `diocese` and `parish` apps and on Pastors in `diocese`.

Built in RC3 (2026-11-19): the **Formation** tab of Congregation Details shows Member, Kind, Current Stage, Since, First Profession, Perpetual Profession with a Stage filter (the men's stages including Diaconate on the Men menu, the women's stages on the Women menu) and View; the **Formation** tab of Member Details lists the person's rows read only, with **Edit** opening the person's own form (Religious Men, Seminarians, Religious Women or Pastors).

Built in RC4 (2026-11-20): the **Assignments** tab (Congregation Details: Member, Kind, Place, Role, Temporary, Start Date, Expected End Date, End Date, Status; Member Details: the same without Member) has the Kind and Status filters (Current, Ending In 30 Days, Overdue, Ended), Add Assignment (kind-driven place, role of the kind, Temporary with Expected End Date; Congregation Work not offered until RC5), Edit, End Assignment and Delete; the **Away & Abroad** tab (Member, Purpose, Country with an Abroad chip, City, Host Institution, Start Date, Expected Return Date, Return Date, Status) has the Status filter (Away Now, Overdue, Planned, Returned), Add Absence, Edit, Record Return and Delete. The Members tab has the House, House Role and Away columns and the House filter; the Houses tab Local Superior and Residents; the list and the Profile tab Away Now.

Built in RC5 (2026-11-20): the **Works** tab (Name, Type, Parish, Head, City, Started On, Active; Active and Type filters; Add Work, Edit, Delete refused while current assignments point at the work) sits between Away & Abroad and Parishes; the work dialog searches the parish and the parish institution on the server; the Profile tab shows the Works count; the assignment dialog offers Congregation Work with a server-searched work select (works of every congregation of the diocese).

Built in RC9 (2026-11-20): the Institute Report (feature 37, `/reports/institutes`) is replaced by the **Congregation Report** `/reports/congregations` (script 422 retitles and reroutes menu 37; the rights rows are kept): tabs **Summary** (Congregation, Type, Province, Status, Houses, Members, Active, In Formation, Retired, Infirm, Exclaustrated, Left, Deceased, Away Now, Overdue, Works, Parishes; Type and Status filters), **Away & Overdue** (Member, Congregation, Purpose, Country, Abroad, City, Host Institution, Start Date, Expected Return Date, Days Overdue, Contact Phone, Status; Type, Status Away Now / Overdue and Abroad filters), **Assignments Ending** (Member, Congregation, Kind, Place, Role, Start Date, Expected End Date, Days Left, Status; Type, Status and Within 30 / 60 / 90 / 180 / 365 days), **Houses** and **Works** (Type and Active filters); each with Export CSV of the whole list and Print. The Institute Report endpoints of `ReportController` keep working on feature 37 but no menu item links them. The Dashboard shows the **Congregations** and **Religious Away Now** cards.

Changes to existing Diocese pages:
- The Religious Men, Religious Women, Seminarians and Pastors lists get a **Congregation** column ("Diocesan" when none).
- The Institutes menu is hidden after RC10.
- The Dashboard gets **Congregations** and **Religious Away Now** cards in phase RC7.

### 7.2 Acutis app (`parish-acutis`)

| Route | Page |
|---|---|
| `/congregations` | Master list: Name, Abbreviation, Type, Canonical Right, Dioceses, Active. Filters: Type, Right. |
| `/add-congregation`, `/edit-congregation` | Form (section 5.2 fields, logo), with a **Provinces** tab |
| `/congregation-requests` | Requests: Diocese, Type, Name, Requested On, Status (Pending first) |
| `/congregation-request` | Review: the request, similar names already in the master, then **Approve As New**, **Link To Existing** or **Reject** (with a note) |

### 7.3 Parish app (`parish`)

| Route | Page |
|---|---|
| `/religious-congregations` | Read only. Tab **Congregations** (linked as Serves In or Entrusted, house in the parish, works in the parish) and tab **Religious Serving Here** (member, congregation, place, role, temporary, start, expected end) |

Built in RC5 (2026-11-20): module `religious-congregations` of the `parish` app, menu feature 113. **Congregations** (Congregation, Abbreviation, Type, Link, Since, Houses Here, Works Here, Serving Here; Type filter; View opens a read-only dialog with the profile and the houses and works in the parish) and **Religious Serving Here** (Member, Congregation, Place, Role, Temporary, Start Date, Expected End Date, Status; Type filter), both server-paged.

## 8. Phases (all in scope; each phase is built, tested and closed before the next)

| Phase | Content | Services and apps |
|---|---|---|
| **RC0 Master, requests and the diocese list** | Lookups, `dbo.Congregation`, `CongregationProvince`, `CongregationRequest`, `CongregationPresence` (an approval creates it); Acutis master and review pages; the two Diocese list pages with Add Congregation (from the master), Request New Congregation and My Requests; Diocese features 70 to 72 and Acutis features 10 and 11 with their default rights | ParishAcutis, Diocese; `parish-acutis`, `diocese` |
| **RC1 Presence details, houses, parishes, documents** | `CongregationHouse`, `CongregationParish` (RC13), `CongregationDocument`; the edit form and the details page (Profile, Houses, Parishes, Documents); RC10 migration of `Diocese.Institute` | Diocese; `diocese` |
| **RC2 Members** | `CongregationMember`; Members tab and Member Details; pastors as members; the Congregation column on the existing person lists | Diocese; `diocese` |
| **RC3 Formation** | New formation stages, profession dates, Formation tab, religious seminarians | Diocese; `diocese` |
| **RC4 Assignments and away / abroad** | `CongregationAssignment`, `CongregationAbsence`; the Assignments and Away & Abroad tabs (both on the congregation and on the member) | Diocese; `diocese` |
| **RC5 Works, Parish view** | `CongregationWork`; the Works tab; the Parish read page | Diocese, Parish; `diocese`, `parish` |
| **RC6 Congregation portal: foundation** (option C, section 10) | `dbo.CongregationUser` and the two congregation roles; the `Congregation` sign-in (own JWT audience) issued by the Diocese service; Acutis onboards a congregation's first Provincial; the Provincial invites Local Superiors; scope by congregation, province and house in every procedure; new app `congregation` (shell, sign-in, dashboard, user management) | Diocese, ParishAcutis; `congregation`, `parish-acutis` |
| **RC7 Congregation portal: managing members** | the portal screens over the RC1 to RC5 data across every diocese where the congregation is present: houses, members (the congregation owns the person record), formation, assignments, away and abroad, works; **Transfer** of a member to another diocese (the same person record moves) | Diocese; `congregation` |
| **RC8 Diocese approvals and read-only switch** | approval status on assignments to diocesan posts and on entrusted parishes; the Diocese **Approvals** inbox; the diocese edits a congregation's members only while that congregation has no active portal user, otherwise reads | Diocese; `diocese`, `congregation` |
| **RC9 Reports and dashboard** | summary by congregation, away and overdue list, assignments ending soon, houses and works lists; Dashboard cards; Institute report replaced; the same reports scoped to the congregation in its portal | Diocese; `diocese`, `congregation` |

Each phase gets the usual control files (`.claude/phases/Diocese/` or a new `.claude/phases/ReligiousCongregation/`, open question 8), with scripts, unit tests, database tests at 100,000 rows, an end-to-end script and `npm run check` on every app it touches. The architecture notes are updated in the same change.

**Scripts and their run order (2026-11-23, merge of `dev`).** The scripts of RC0 to RC2 were `142` to `160`; at the merge of `origin/dev` (which has its own `142` to `156`) they were renamed **`460` to `478`** (owner-approved; same order, the rest of each name kept, only the file names and comments changed). The module's 84 scripts run in this order, not in number order: `460`-`478`, `300`-`307`, `330`-`336`, `350`-`355`, `390`-`405`, `420`-`423`, `370`-`378`, `440`-`454`. Use `Source/Database/ReligiousCongregation-RunScripts.ps1` (`-Server`, `-Database`, `-User` with the password in `SQLCMDPASSWORD`, `-ListOnly`); it stops at the first error. **Re-run them only in this order:** several procedures have versions in more than one range, so re-running an older procedure version after a newer one would put the old version back (`Source/Database/2.Script/README.md`, "Religious Congregations: run order").

## 9. Owner questions (settled 2026-11-19 with the proposed defaults; the owner may change any of them at a phase review)

| # | Question | Needed by | Decision |
|---|---|---|---|
| Q1 | A sister can work in a **diocesan** hospital or school, but there is no diocese-level institution record today. Is free text enough (assignment kind 5), or do you want a new Diocese Institutions feature? | RC4 | Free text now; a Diocese Institutions feature later if asked |
| Q2 | Should a member's absence need **approval** (the member asks, the superior approves), or is it record-only? | RC4 | Record-only |
| Q3 | Should the system **notify** anyone (e-mail) when a member is overdue from abroad or a temporary assignment passes its expected end? | RC7 | Dashboard and report only; no e-mail |
| Q4 | Retire the **Institutes** menu (feature 12) once its rows are migrated (RC10)? | RC1 | Yes |
| Q5 | Can a **parish** user propose a religious serving in their parish, or only see it? | RC5 | Only see it |
| Q6 | A congregation user is invited **per diocese**, so a provincial with houses in five dioceses needs five invites. Acceptable for now? | RC6 | Yes; a cross-diocese provincial portal is a later product decision |
| Q7 | Do women's congregations need a **health and care** module (care level, infirmary, medical history) beyond the Infirm / Retired status? | after RC7 | Not now |
| Q8 | Track the phases under `.claude/phases/Diocese/` (as phases 11 to 18) or in a new `.claude/phases/ReligiousCongregation/` folder? | RC0 | New folder, because the module spans three services |

Each "Decision" column above is the default that was proposed, accepted as is. A change made at a review is recorded here with its date, and in the `LOG.md` of the phase it affects.


## 10. Option C: the Congregation portal (owner decision 2026-11-20)

The owner's lead asked for a portal where the congregation's head signs in and manages and assigns the members. That matches how US congregations work: the superior assigns members, and the diocese approves only what touches its own parishes, institutions and offices (c. 682, c. 681, c. 520). Of three options presented (A: the diocese enters everything; B: a separate congregation portal; C: hybrid), the owner chose **C, hybrid**. Decisions RC1 (who enters the data) and the old RC6 phase are replaced by the following; decisions RC14 to RC20 were taken with the proposed defaults and are open for the owner's review.

| # | Decision | Why |
|---|---|---|
| RC14 | **Ownership split.** The congregation (through its portal) owns its houses, members, formation, assignments, away and abroad, and its works. The diocese owns the presence and agreement, the parish links (Serves In / Entrusted), documents, and the approval of diocesan posts. The parish reads. Acutis keeps the master and the requests. | Same split as canon law. |
| RC15 | **Who signs in for a congregation.** Two roles: **Provincial** (every presence of the congregation, or of their province when the congregation has provinces) and **Local Superior** (their own house: its residents, their assignments and absences). Acutis onboards a congregation by creating its first Provincial (Acutis portal, a Users tab on the congregation); the Provincial invites Local Superiors. | The province is the unit that manages members in the US; a local superior runs one house. |
| RC16 | **Replaced by RC10 (2026-11-23, owner decision):** the portal API is its own Congregation service (`CatholicConnect.Congregation`, port 5087, gateway prefix `/congregation`) on the same database `optionccom_parish`, with the same project structure and rules as Diocese and Parish; the `congregation` app joins the byte-identical set of rule F-15 and takes its menu from the server. Reason: same structure and rules as Diocese and Parish. Original decision: **Where it runs.** A new frontend app `Source/Frontend/congregation` (next free dev port) with its own copy of the shared code, outside the byte-identical set of rule F-15 like `event-acutis`. The API is the **Diocese service** with a second JWT scheme `Congregation` and its own audience (`{Audience}.Congregation`), following the Event participant scheme; the controllers reuse the DPCommon services. No seventh backend service. | Reuses every procedure and service built in RC0 to RC5; the audience rule keeps a congregation token out of every staff endpoint and the reverse. |
| RC17 | **Scope.** A congregation token carries the user, the congregation, the province (or none) and the house (Local Superior); every procedure the portal calls takes them from the server and returns only rows of presences of that congregation (and province, and house). | Same pattern as the diocese and parish scope. |
| RC18 | **The congregation owns the person record.** A member added in the portal creates the `dbo.ReligiousPerson` in the diocese of the presence it is added to. **Transfer** moves a member to the congregation's presence in another diocese: the same person row gets the new diocese, the membership gets the new presence, open assignments in the old diocese end, and the move is kept in a history row. | A sister moving between dioceses keeps one record and one history. |
| RC19 | **Approvals.** An assignment of kind 3 (parish institution), 4 (parish ministry) or 5 (diocesan institution or office) proposed from the portal (since Institutions IN1, 2026-12-01: kinds 2 Institution, unless the institution is the congregation's own, 4 and 5; kind 3 is retired), and a Serves In or Entrusted link proposed from the portal, starts as **Pending**; the diocese approves or declines it in an **Approvals** inbox (with a note). Residence, own works, other / external assignments and absences need no approval; the diocese sees them. | c. 837 (appointment on the superior's proposal) and c. 520 / 681 (entrusted parishes and works). |
| RC20 | **Read-only switch.** Many congregations will not subscribe at first. The diocese keeps editing a congregation's houses, members, formation, assignments and absences **while that congregation has no active portal user**; once it has one, the diocese reads those and keeps only its own items and the approvals. | Works on day one for every diocese and hands over cleanly when a congregation is onboarded. |

Effect on the phases: RC0 to RC5 stand unchanged (the portal is built on their data); the old RC6 (a congregation user inside the Diocese portal) is dropped; RC6 to RC9 in section 8 replace the old RC6 and RC7.

Questions to confirm with the owner's lead (the defaults above apply until answered): whether Local Superiors sign in at all; whether a Provincial sees every diocese of the province; whether the diocese must also see all religious living in it for safe-environment checks and faculties; which assignments need approval; who sells to and onboards a congregation (Acutis by default).

### 10.1 Owner answers (2026-11-20)

The owner accepted the suggested answers: Provincial **and** Local Superiors sign in (a Local Superior sees and edits only their own house: residents, absences, day-to-day details; only the Provincial adds, transfers and assigns members); a Provincial sees every diocese of the province on one screen; the diocese sees **every** religious living in its territory (read only) and approves only the posts of RC19; Acutis onboards each province (a diocese can request it).

### 10.2 Portal API contract (shared by the backend phases RC6 to RC8 and the `congregation` app)

**Since RC10 (2026-11-23):** gateway prefix `/congregation` (the Congregation service, port 5087); the controllers are renamed to feature names (`CongregationAuthentication` -> `Authentication`, `Portal{X}` -> `{X}`: `Dashboard`, `Presence`, `House`, `Member`, `Formation`, `Assignment`, `Absence`, `Work`, `Parish`, `User`, `Report`), with the same actions, verbs and bodies, plus `Authentication/GetSession`; every controller is `[Authorize]` on the service's default JWT scheme, which has its own audience `CatholicConnect.Clients.Congregation` (no second scheme), and carries `[FeatureAccess]` (menu rights in `Congregation.ModuleFeature` / `Congregation.ModuleRight`, Provincial-only actions as before); the sign-in answer carries `user.roleId` / `user.roleName` (instead of `user.role`), `roles` and `menu` (the menu comes from the server). The table below keeps the RC6 names; the current routes are in `.claude/architecture/Congregation/endpoints.md`.

Until RC10: gateway prefix `/diocese`, route template `api/v1/{Controller}/{Action}`, every portal controller `[Authorize(AuthenticationSchemes = "Congregation")]` except sign-in; roles: 1 Provincial, 2 Local Superior; scope from the token (RC17), never from the request.

| Controller | Actions | Notes |
|---|---|---|
| `CongregationAuthentication` | `SignIn` (anonymous; body `{ email, password }`; answer `{ token, user: { userId, firstName, lastName, email, role, congregationId, congregationName, congregationType, provinceId, provinceName, houseId, houseName } }`), `ForgotPassword`, `ResetPassword` (anonymous), `GetProfile`, `ChangePassword` | passwords as `Source/Database/README.md` rules 9 to 11 (encrypted in SQL Server) |
| `PortalDashboard` | `GetDashboard` | counts: dioceses, houses, members, in formation, away now, overdue, pending approvals |
| `PortalPresence` | `GetPresences` (the dioceses where the congregation is present, within the province), `GetPresence` | read only (the diocese owns them) |
| `PortalHouse` | `GetHouses`, `GetHouse`, `GetHouseOptions`, `SaveHouse`, `UpdateHouse`, `DeleteHouse` | `presenceId` in the body / query; Local Superior: own house, update only |
| `PortalMember` | `GetMembers`, `GetMember`, `SaveMember` (creates the religious person in the presence's diocese and the membership), `UpdateMember`, `DeleteMember`, `TransferMember` (to another presence of the congregation, RC18), `GetTransferHistory` | Local Superior: residents of own house, update only |
| `PortalFormation` | `GetFormation`, `GetMemberFormation`, `GetFormationStageOptions`, `SaveMemberFormation`, `DeleteMemberFormation` | the portal edits formation rows itself |
| `PortalAssignment` | `GetAssignments`, `GetAssignment`, `GetTargetOptions`, `SaveAssignment`, `UpdateAssignment`, `EndAssignment`, `DeleteAssignment` | kinds 3, 4, 5 start Pending (RC19; since Institutions IN1, 2026-12-01: kinds 2 Institution (unless the institution is the congregation's own), 4, 5; `GetJobRoleOptions` added); Provincial only |
| `PortalAbsence` | `GetAbsences`, `GetAbsence`, `GetAbsenceOptions`, `SaveAbsence`, `UpdateAbsence`, `RecordReturn`, `DeleteAbsence` | Local Superior: own house |
| `PortalWork` | `GetWorks`, `GetWork`, `GetWorkOptions`, `SaveWork`, `UpdateWork`, `DeleteWork` (the Congregation service's `Work` controller, **removed in Institutions IN1, 2026-12-01**: replaced by `Institution` (10) and `InstitutionParish` (4), menu row 8 Institutions; `Assignment/GetJobRoleOptions` added) | Provincial only |
| `PortalParish` | `GetParishes`, `ProposeParish` (Pending until the diocese approves) | |
| `PortalUser` | `GetUsers`, `GetUser`, `SaveUser` (invite a Local Superior of one house), `UpdateUser`, `DeactivateUser`, `ResetUserPassword` | Provincial only |

Acutis side (ParishAcutis, feature 10): `CongregationUser/GetUsers`, `SaveUser` (the first Provincial of a congregation or province), `UpdateUser`, `DeactivateUser`, `ResetUserPassword`. Diocese side (RC8): `CongregationApproval/GetApprovals`, `GetApproval`, `ApproveItem`, `DeclineItem` on features 71 / 72.

**Built in RC8 (2026-11-23, approvals and read-only switch).** Database (scripts 370 to 378, on the RC7 columns of 390 / 403): `usp_CongregationApproval_Manage` (list, get, approve, decline: the declined row ends, pending counts), `usp_CongregationPresence_PortalManaged`, portal v2 / v3 (`PendingApprovalCount`, approved-only `ParishCount`), assignment v4 and parish link v2 (`ApprovalStatus` in the Diocese lists). Diocese API: `Men/WomenCongregationApproval` (`GetApprovals`, `GetApproval`, `GetPendingCounts`, `GetPortalManaged`, `ApproveItem`, `DeclineItem`; features 71 / 72). RC20 is enforced by the DPCommon house, member, assignment, absence and work services (409 "This Congregation Manages These Records In Its Portal."). What differs from the table above: the controller is `Men|WomenCongregationApproval` (RC11), not `CongregationApproval`; two extra reads (`GetPendingCounts`, `GetPortalManaged`).

The `congregation` app (until RC10; since RC10 it is in the F-15 set and its menu comes from the server, see "Built in RC10"): port 5187, own copy of the shared code (from `parish`, the reference app), outside the F-15 set like `event-acutis`; static menu by role: Dashboard, Dioceses, Houses, Members, Formation, Assignments, Away & Abroad, Works, Parishes, Users (Provincial), My Profile.

**Built in RC6 (2026-11-20, portal foundation).** Database (all `dbo`, scripts 350 to 355): `UserDetails.HasCongregationPortalAccess`, `CongregationUser`, `CongregationPasswordReset`, `usp_CongregationAuthentication_Manage`, `usp_CongregationPasswordReset_Manage`, `usp_CongregationUser_Manage`, `usp_CongregationPortal_Manage`. Diocese API: the `Congregation` scheme (audience `{JWTSetting:Audience}.Congregation`), a fresh account check before every portal request (`CongregationAccessFilter`), and `CongregationAuthentication`, `PortalDashboard`, `PortalPresence`, `PortalHouse` (only `GetHouseOptions`) and `PortalUser` (15 routes). ParishAcutis: `CongregationUser` on feature 10; the parish-acutis app has a Users tab on the congregation form. Mail is off: every link is logged as not sent. What differs from the table above:

- The `SignIn` answer also has `expiresAt`.
- `PortalUser/SaveUser` takes no password: it sends an invite link that is valid for 7 days. `DeactivateUser` and `ResetUserPassword` are PUT `{ id }`, and the reset sends a new 7-day link (as item 11 of `PORTAL-FRONTEND-SHAPES.md`).
- `PortalHouse` has only `GetHouseOptions` in RC6; the other actions and the other portal controllers come in RC7. The dashboard `pendingApprovalCount` is 0 until RC8.

**Built in RC9 (2026-11-20, portal reports, backend only; the page belongs to the `congregation` app).** `PortalReport/GetSummary`, `GetAwayMembers`, `GetAssignmentsEnding` (GET, query string, Congregation scheme, `[CongregationAccess]` for both roles): the same query and row shapes as the Diocese `CongregationReport` actions without `congregationType` (refused with 400 "The Selected Filter Is Not Valid."); `presenceId` narrows to one diocese. Scope from the token (RC17): a Provincial of a province sees its presences, a Provincial without province the whole congregation, a Local Superior the presence of the house, the house and its current residents. Detail: `.claude/architecture/Diocese/endpoints.md` (RC9).
- Acutis `CongregationUser/SaveUser` takes a typed password and confirm, because mail is off. `DeactivateUser` and `ResetUserPassword` are PUT bodies that carry `congregationId` (`{ id, congregationId }`; the reset also carries `newPassword`, `confirmPassword`).

**Built in RC7 (2026-11-20, managing members).** Database (all `dbo`, scripts 390 to 405, each applied twice): the approval columns `ApprovalStatus` (1 Pending, 2 Approved, 3 Declined; NULL when no approval is needed or the diocese entered the row), `ApprovalNote`, `ApprovedBy`, `ApprovedAt` on `CongregationAssignment` and `CongregationParish` (RC19), `CongregationMemberTransfer` (RC18), `fn_CongregationPortalScope` and seven portal procedures `usp_CongregationPortal{House,Member,Formation,Assignment,Absence,Work,Parish}_Manage`, which take the scope from the token and run the Diocese procedures of RC1 to RC5 with the presence's diocese and type for every write; the Parish view (v3) and the Diocese presence `ParishCount` (v6) count only approved or no-approval rows. Diocese API: `PortalHouse` completed and `PortalMember`, `PortalFormation`, `PortalAssignment`, `PortalAbsence`, `PortalWork` and `PortalParish` added (39 routes, 54 portal routes in all); a Local Superior works on the own house and its current residents, the Provincial-only actions answer 403 for a Local Superior. A portal assignment of kind 3, 4 or 5 answers "Saved Successfully. The Diocese Will Review It.", a parish proposal "Proposed Successfully. The Diocese Will Review It.", a transfer "Transferred Successfully.". The `congregation` app is joined to the API: Dashboard, Dioceses, Houses, Members (with Formation, Assignments and Away & Abroad inside the members module), Works, Parishes, Users, My Profile. What differs from the table above:

- `GetHouse` and `GetWork` return the Diocese detail without `dioceseName` (the list rows carry it).
- `SaveMember` requires an e-mail, unique among religious persons (409 otherwise); the app's member form requires it.
- A member created by the portal gets as `DesignationId` the lowest active designation for religious (open item).
- `SaveMemberFormation` is one POST for add and edit (`id` null to add).
- The dashboard `pendingApprovalCount` stays 0 and the portal presence `parishCount` still counts Pending links until RC8 writes the next version of `usp_CongregationPortal_Manage`; the Diocese assignment and parish link lists still show Pending rows without their status until then.

**Built in RC10 (2026-11-23, the Congregation service).** Owner decision of the same day: the portal backend is its own (seventh) service `CatholicConnect.Congregation` on the same database `optionccom_parish` (it replaces RC16), with the same project structure and rules as Diocese and Parish. Backend: `src/Services/Congregation/CatholicConnect.Congregation.{API,Application,Infrastructure}`, port 5087, gateway prefix `/congregation` (all four gateway settings files), Swagger document and log name `Congregation`, `ApiActionName.Congregation` (58 names; the 13 portal-only names left `ApiActionName.Diocese`); one feature folder per controller in every layer (Authentication, Dashboard, Presence, House, Member, Formation, Assignment, Absence, Work, Parish, User, Report); 58 routes, the RC6 / RC7 / RC9 portal routes renamed (actions, verbs and bodies unchanged) plus `Authentication/GetSession`. JWT: the default scheme with the audience `CatholicConnect.Clients.Congregation` (a staff token is refused here, a congregation token everywhere else; `AddCongregationAudienceCheck` stops the host unless the audience ends with `.Congregation`); this service issues the congregation tokens (claims as RC6). Access: `[Authorize]` on every controller (SignIn, ForgotPassword, ResetPassword anonymous) and `[FeatureAccess(CongregationFeature.X)]` (Provincial-only where RC15 applies), checked by `FeatureAccessFilter` -> `AuthenticationService.CheckFeatureAccessAsync`: the account is re-read (401 when inactive or changed), a Local Superior on a Provincial action 403, then the role's right (GET needs Read Only or Read/Write, other verbs Read/Write). Settings: `PasswordReset:ResetUrl` (replaces the Diocese `CongregationPasswordReset:ResetUrl`), file folder `D:\CatholicConnectData\Congregation\` (since 2026-12-02 the portal folder `Congregation`, set in code, under the common `Doc_BasePath` `D:\CatholicConnectData\`; the same path). Database (scripts 440 to 454): schema `Congregation` (440), `Congregation.ModuleFeature` (14 rows) and `Congregation.ModuleRight` (default rights per portal role) (441), `Congregation.usp_ModuleRight_Manage` (442), and the portal function and procedures used only by this service moved from `dbo` with identical bodies (443 to 453: `fn_PortalScope`, `usp_Authentication_Manage`, `usp_PasswordReset_Manage`, `usp_Portal_Manage`, `usp_{House,Member,Formation,Assignment,Absence,Work,Parish}_Manage`); 440 to 453 applied twice on 2026-11-23; `454_dbo_CongregationPortal_Drop.sql` (drops the `dbo` copies) written, not applied (the drop needs the owner's go-ahead). The congregation tables, `dbo.usp_CongregationUser_Manage` (ParishAcutis and Congregation) and `dbo.usp_CongregationReport_Get` (Diocese and Congregation) stay in `dbo`. DPCommon is now shared by Diocese, Parish and Congregation (the group-library rule reads "two or more services"); the congregation report data layer moved there from the Diocese service. The Diocese service lost the portal (57 routes; 423 -> 366 endpoints), its second scheme and the `CongregationPasswordReset` settings; it keeps the staff features, the approvals (RC8) and the Congregation Report (RC9). Tests: 17,420 passed, 0 failed (Congregation API 108, Application 109; Diocese API 2,754, Application 1,100; DPCommon 506; Gateway 93); database tests `phase-10-congregation-service` (db-test-440 24 / 26 until 454 is applied; RC6 / RC7 / RC8 db-tests on the new names 67 / 67, 84 / 84, 45 / 45); e2e on :5087 rc6 61 / 61, rc7 41 / 41, rc8 17 / 17, rc9 24 / 24. Frontend: the `congregation` app calls `/congregation` (`authApi: 'congregation'`, every module service on the new controller names), its shared code is byte-identical with `parish` (rule F-15) except the per-app files and the extra hook `usePortalRole.ts`, the menu comes from the sign-in / session answer, `.env.pilot` added; `npm run check` passes. Open: the shared header shows "All Congregation" for a congregation user (a shared change); the Reports page (feature 14 inactive).

Endpoint detail: `.claude/architecture/Congregation/endpoints.md` (the portal since RC10, with the old Diocese route of each), `.claude/architecture/Diocese/endpoints.md` and `.claude/architecture/ParishAcutis/endpoints.md`.
