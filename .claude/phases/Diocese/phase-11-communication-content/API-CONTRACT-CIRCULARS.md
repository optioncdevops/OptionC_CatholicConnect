# Circulars - design and API contract (Diocese phase 11 / Parish phase 15, step D)

Builds on steps A (News, `API-CONTRACT.md`), B (Events, `API-CONTRACT-EVENTS.md`) and C (Newsletter, `API-CONTRACT-NEWSLETTER.md`): read them first. **Everything not stated here works exactly as News / Newsletter do** and mirrors their code: the `DPCommon` placement, the explicit portal per controller with a 403 for a token of the other portal, `@CanManage` read by portal, the targeting (AllParishes / parishes / roles), the visibility rule (live, role match, diocese items read-only in the parish), publish / expiry / featured, files under the shared `Doc_BasePath` (folder `Circulars/`), the type checked on the bytes, the edit check before writing bytes, a non-empty download name for a PDF, the rich text through `ConversionHelper.ToSafeRichText`, messages in `DPCommonMessageCatalog`, tests, e2e, the frontend patterns (dirty guard, `keepDirtyValues`, Open on the view page, plural module folder) and the review fixes of steps B and C. Reuse the shared helpers and `Params.Common` names; do not copy them.

Owner decisions (2026-11-24), on top of the earlier steps:
1. **Acknowledgment is per parish**: a parish user with Read/Write on the parish Circulars feature acknowledges once for the whole parish; the Diocese sees a report per target parish.
2. **No notifications** (no e-mail, no in-app): a parish finds new circulars and pending acknowledgments in its Circulars list (filter "Pending Acknowledgment").
3. No public-site features (as before): the audience "Public" of the document is not built; "All Members / Clergy only / Parish Admins only / specific parishes" map to the existing targeting (all or selected parishes plus roles).
4. A parish may issue its own circulars (the document's "create parish circulars (if allowed)": allowed by a Read/Write right on the parish feature, as News). A parish circular is for its own parish only and has no acknowledgment.

## 1. Fields

| Field | Rule |
|---|---|
| CircularNumber | optional on save, 50: when empty the server assigns `{yyyy}/{NNN}` (the issue year, the next number of that owner and year, 3 digits, more when needed) in the same transaction; when given, **unique per owner** (the diocese, or one parish) among the live rows (`"This Circular Number Is Already Used."`, 409). Kept on update unless changed |
| Title | required, 200 (the subject) |
| IssueDate | required date |
| IssuedById | required; master list `dbo.CircularIssuer` (system rows Bishop, Vicar General, Chancellor, Department, Parish Priest + the diocese's own), Diocese Data Acquisition **node 9** "Circular Issuer" (name 100) |
| CategoryId | required; master list `dbo.CircularCategory` (system rows Decree, Pastoral Letter, Liturgical, Collection / Finance, Clergy Assignment, Administrative, Education + the diocese's own), Data Acquisition **node 10** "Circular Category" (name 100) |
| LanguageId | optional; the existing `dbo.Language` (script 089); options return its active rows |
| ShortDescription | required, 500 (plain text) |
| Content | optional rich text, 100,000, `ToSafeRichText` |
| EffectiveDate | optional date, not before IssueDate |
| ExpiresAt | as News (UTC instant); after PublishAt |
| ReadOutInstruction | optional, 300 ("Read at all Masses on 6 December 2026") |
| IsAcknowledgmentRequired, AcknowledgmentDueDate | diocese circulars only (a parish circular sends 0 / NULL, cleared by the service); the due date required when acknowledgment is required, not before IssueDate; NULL otherwise |
| SupersedesId | optional: an earlier circular **of the same owner** (live, not itself, not one that already supersedes this one: no cycle); the superseded circular shows "Superseded" and links to the new one (only for a caller who may open the new one: script 167). A circular can be superseded by at most one circular (filtered unique index) |
| Circular file | **required to publish**: one PDF (kind 2, at most 10 MB), uploaded after the first save, replacing the previous one (as the Newsletter issue file: publish refused without it with `"Upload The Circular File Before Publishing."`, and the file of a Published circular can be replaced but not removed) |
| Attachments | optional, kind 1: PDF, JPEG or PNG (types checked on the bytes; no Office files), 10 MB each, at most 10 |
| Status | 1 Draft, 2 Published, 3 **Withdrawn** (the document's "withdraw"; a withdrawn circular stays visible to its readers with a "Withdrawn" badge and is no longer acknowledgeable; only a manager sees drafts) |
| PublishAt, IsFeatured, AllParishes, ParishIds, RoleIds | as News |

## 2. Acknowledgments

`dbo.CircularAcknowledgment` (CircularId, ParishId, AcknowledgedBy, AcknowledgedAt UTC, unique (CircularId, ParishId)). Rules (server-side):
- Only a **Parish portal** caller with Read/Write on the parish Circulars feature, for a **diocese** circular that requires acknowledgment, is **Published** (not Withdrawn, not expired) and is visible to that parish. A second acknowledgment answers 409 `"This Circular Is Already Acknowledged."`. No un-acknowledge.
- An acknowledgment after the due date is accepted and reported as late.
- Acknowledgment is for the **main parishes** only (script 167, security review 2026-11-24): a sub-parish sees an all-parish diocese circular as it sees News, but its Acknowledge answers 422 `"This Circular Cannot Be Acknowledged."`, and for it `isAcknowledgmentRequired` is false, `acknowledgmentDueDate` and `acknowledgment` null, the list `acknowledgmentStatus` 0 and the Pending Acknowledgment filter empty.
- The **report** (Diocese portal, manager only): one row per target parish (AllParishes: every live main parish of the diocese; otherwise the `CircularParish` rows): ParishId, ParishName, Status (1 Acknowledged, 2 Pending, 3 Overdue = pending after the due date), AcknowledgedByName, AcknowledgedAt, IsLate; paged, searched (parish name prefix), filtered by status, sorted `parishName` (default) / `acknowledgedAt`; plus the summary counts (Total, Acknowledged, Pending, Overdue) in the same call.

## 3. Database (next free script: re-check; 165 expected)

`dbo.CircularIssuer`, `dbo.CircularCategory`, `dbo.Circular`, `dbo.CircularParish`, `dbo.CircularRole`, `dbo.CircularFile`, `dbo.CircularAcknowledgment`; reuse `dbo.NewsIdListType`; indexes with the tables, every foreign key column indexed, a filtered unique index for the number per owner and for SupersedesId. `dbo.usp_Circular_Manage`, ActionId in ascending order with no gaps:

| ActionId | Action |
|---|---|
| 1 to 10 | as Newsletter 1 to 10 (insert with the number assignment, update, delete, get by id, list, options, add file, remove file, file info, ...). Action 10 is **withdraw / republish** (`@Status` 3 or 2) instead of the cover. Action 4 returns item (with SupersededById / SupersededByNumber, the acknowledgment of the caller's parish in the Parish portal), parishes, roles, files, and (Diocese manager) the acknowledgment summary counts |
| 11 | **acknowledge** (Parish portal) |
| 12 | **acknowledgment report** (Diocese portal) |
| 13 | **supersede options**: the earlier live circulars of the caller's owner that can be superseded (Id, Number, Title, IssueDate), searched by number or title prefix, at most 20 |

List (5) filters: `@Search` (number or title prefix), `@CategoryId`, `@IssuedById`, `@Year` (IssueDate, SARGable range), `@Status`, `@LanguageId`, `@IsFeatured`, `@Source` (Parish portal 0 all, 1 own, 2 diocese), `@PendingAcknowledgment` (Parish portal: diocese circulars requiring acknowledgment that this parish has not acknowledged). Sort whitelist `issueDate` (default, latest first), `number`, `title`, `status`, `publishAt`; Id tie-breaker. Row: Id, CircularNumber, Title, CategoryName, IssuedByName, LanguageName, IssueDate, EffectiveDate, Status, PublishAt, IsFeatured, IsDiocese, IsEditable, IsSuperseded, IsAcknowledgmentRequired, AcknowledgmentDueDate, and in the Parish portal AcknowledgedAt (this parish's), in the Diocese portal AcknowledgedCount / TargetCount.

Menu: Diocese "Circulars" next free feature id (after Newsletter, icon from `navIcons.ts`, e.g. `ScrollText` or `FileText` if mapped, route `/circulars`); Parish "Circulars" next free id, child of 17 Communication, after Newsletters, route `/circulars`. Rights copied from Announcements, as News. Before adding, check both `ModuleFeature` tables and `Doc/Frontend/MENUS.md` for an existing Circulars item or placeholder; if one exists, reuse it (as Diocese Calendar was reused).

## 4. API (controller `Circular` in Diocese and Parish, route `Circular/{Action}`)

| Action | Verb | Notes |
|---|---|---|
| `GetCircularList` | GET | `CircularQueryDTO` (paging, search, sort, categoryId?, issuedById?, year?, status?, languageId?, isFeatured?, source?, pendingAcknowledgment?) |
| `GetCircularById` | GET | `id`: `{ item, parishes, roles, files, acknowledgment }` (`acknowledgment`: Parish portal `{ acknowledgedAt, acknowledgedByName }` or null; Diocese manager `{ total, acknowledged, pending, overdue }` or null) |
| `GetCircularOptions` | GET | `{ categories, issuers, languages, roles, parishes }` |
| `GetSupersedeOptions` | GET | `search?`, `excludeId?`: `[{ id, circularNumber, title, issueDate }]` |
| `SaveCircular` POST, `UpdateCircular` PUT, `DeleteCircular` DELETE (`id`) | | as News; `SaveCircular` returns the new id in data |
| `SetCircularStatus` | PUT | `{ id, status }` (2 republish, 3 withdraw); edit check |
| `UploadCircularFile` POST (`circularId`, `file`), `DeleteCircularFile` DELETE (`circularId`), `GetCircularFile` GET (`circularId`) | | the one PDF |
| `UploadAttachment` POST (`circularId`, `file`), `DeleteAttachment` DELETE (`circularId`, `fileId`), `GetAttachment` GET (`circularId`, `fileId`) | | at most 10 |
| `AcknowledgeCircular` | POST | **Parish only**: `{ id }` |
| `GetAcknowledgmentReport` | GET | **Diocese only**: `CircularAcknowledgmentQueryDTO` (paging, search, sort, circularId, status?): `{ summary: { total, acknowledged, pending, overdue }, page: PagedResult<row> }` |

JSON camelCase; dates "yyyy-MM-dd"; `publishAt` / `expiresAt` / `acknowledgedAt` UTC "...Z".

## 5. Frontend (module `src/modules/circulars` in `diocese` and `parish`)

- Routes `/circulars`, `/add-circular`, `/edit-circular`, `/view-circular` (id in the navigation state, F-22); Diocese only: `/circular-acknowledgments` (id in state). Page title "Circulars".
- List: server `DataTable` (Number, Title, Category, Issued By, Issue Date, Status with "Withdrawn" / "Superseded" badges, Acknowledgment column: Parish "Acknowledged" / "Pending" / "Overdue" / "-", Diocese "n / m"), filters Category, Issued By, Year, Status, Language, Featured, and in the parish Source plus a "Pending Acknowledgment" switch, the "Diocese" badge.
- Form: Number (hint: "Leave empty to number it automatically."), Title, Issue Date, Issued By, Category, Language, Short Description, Content (rich text), Effective Date, Read-Out Instruction, Supersedes (searchable select over `GetSupersedeOptions`), in the diocese the Acknowledgment section (Required switch, Due Date) and the Audience section; Publishing (Status Draft / Published only in the form; Withdraw / Republish are row and view actions with a `ConfirmDialog`). Circular-file card and attachments card after the first save.
- View: number, title, the badges (Withdrawn, Superseded with a link to the new circular, "Supersedes {number}" link), issued by, category, language, dates, the read-out instruction in an info `Alert`, short description, `RichTextView`, Open Circular (the PDF, saved under its original name), attachments; Parish portal: an **Acknowledge** button with a `ConfirmDialog` when required, pending and the user can write, otherwise "Acknowledged on {date} by {name}"; Diocese portal: the acknowledgment summary with a link to the report.
- Diocese report page `/circular-acknowledgments`: the summary tiles (shared stat components) and a server `DataTable` (Parish, Status badge, Acknowledged By, Acknowledged At, Late) with a status filter.
- Diocese Data Acquisition: tabs "Circular Issuer" (node 9) and "Circular Category" (node 10).
- Shared module files (hooks, components, partials, index, routes where equal) byte-identical between the two apps; the rest differs on purpose. Everything else as News / Newsletter.
