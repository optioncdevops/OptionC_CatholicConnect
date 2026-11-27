# Newsletter - design and API contract (Diocese phase 11 / Parish phase 15, step C)

Builds on steps A (News, `API-CONTRACT.md`) and B (Events, `API-CONTRACT-EVENTS.md`): read both first. **Everything not stated here works exactly as News does** and mirrors the News and ChurchEvent code: the `DPCommon` placement, the explicit portal per controller with a 403 for a token of the other portal, `@CanManage` read by portal, the targeting (AllParishes / parishes / roles), the visibility rule ("live", "role match", diocese items read-only in the parish), status / publish / expiry / featured, files under the shared `Doc_BasePath` (folder `Newsletters/`), the type checked on the bytes, the edit check before writing bytes, a non-empty download name for a PDF (fall back to the stored name), the messages in `DPCommonMessageCatalog`, and the tests and e2e coverage. Reuse the shared helpers and `Params.Common` names the Events step made common; do not copy them.

Owner decisions (2026-11-23 / 24), on top of those of steps A and B:
1. **Extend and replace** the existing Parish "Newsletters" (Parish feature 20, route `/newsletters`, `Parish.Newsletter`, script 093, decision P57). The Parish portal keeps **feature 20, its id, its route and its rights**; the screen behind it becomes the new Newsletter module. The existing rows are **migrated** into the new tables. The old Parish code (controller, service, repository, DTOs, results, limits, validators, constants, tests, frontend module `newsletters`) is **removed** in the same change; the old table and procedure stay in the database untouched (never edit an applied script, never drop data), and are marked retired in the notes.
2. No public-site features (no slug, SEO, public visibility, anonymous endpoints, no Issuu embed): an external link opens in a new tab through `openInNewTab`.
3. The Diocese portal gets a new menu item "Newsletter" under Communication (next free feature id, after Events, icon e.g. `Newspaper` / `BookOpen` from `navIcons.ts`, route `/newsletters`, rights copied from Announcements as News).

## 1. Fields

| Field | Rule |
|---|---|
| PublicationId | required; a master list `dbo.NewsletterPublication` (system rows "Magazine", "Weekly Bulletin", "Parish Newsletter", "Guide", "Other" + the diocese's own), the Diocese Data Acquisition list **node 8** "Newsletter Publication" (name 100). Parish users choose from the diocese's list, as News categories |
| Title | required, 200 |
| IssuePeriod | optional, 100 ("Summer/Fall 2026", "Week of Nov 23") |
| IssueDate | required date |
| ShortDescription | optional, 500 (plain text) |
| SourceType | required: 1 File, 2 External Link |
| ExternalUrl | required when SourceType 2 (absolute http / https, 500); NULL when 1 (cleared by the service when switched off, as Events does) |
| Issue file | when SourceType 1: one file, **PDF, JPEG or PNG, at most 10 MB** (lowered from 20 MB after the security review, 2026-11-24: the gateway's request body limit is 10 MB, as for News and Events; the old module took the same types at 5 MB; JPEG/PNG kept so migrated rows and scanned bulletins stay valid). Uploaded after the first save (as the Events flyer: kind 2, a new upload replaces the old one in the same transaction and the service deletes the old file). A **Published** item with SourceType 1 must have its file: publishing without it is refused (`"Upload The Newsletter File Before Publishing."`), so save as Draft, upload, then publish |
| Cover image | optional; the banner pattern of News (JPEG/PNG 5 MB, `UploadCover` / `RemoveCover` / `GetCover`) |
| IsCurrent | bit. **At most one current issue per publication and owner** (the diocese, or one parish): setting it on clears it on the others of the same publication and owner in the same transaction (filtered unique index as the backstop) |
| Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, ParishIds, RoleIds | as News (no tags, no gallery, no attachments) |

## 2. Migration of the old Parish newsletters

In the new script, idempotent (a `LegacyNewsletterId` column with a filtered unique index, or a NOT EXISTS on it):

- One `dbo.Newsletter` row per live `Parish.Newsletter` row: owner the parish (its diocese from `dbo.Parish`), PublicationId the diocese's system "Parish Newsletter" row, Title = Name, IssueDate = DateFrom, IssuePeriod = the old range as text when DateTo is set ("yyyy-MM-dd to yyyy-MM-dd" in a Title-Case-free plain form, e.g. `2026-11-01 - 2026-11-30`) else NULL, SourceType 1, Status Published, PublishAt = CreatedAt, IsCurrent 0, no roles (every role), the audit columns copied.
- The file: one `dbo.NewsletterFile` row (kind 2) per migrated row, with the same StoredFileName, OriginalFileName, ContentType, SizeBytes. **The bytes are not moved by SQL**: the files stay in the Parish service's `Doc_BasePath` Newsletter folder. Add a one-time copy step, `Source/Tests/E2E/Diocese/phase-11-communication-content/copy-legacy-newsletters.ps1` (parameters: the source folder and the target `DPCommon` `Newsletters` folder; copies, never deletes, skips files already there, reports missing ones), run it on the dev machine, and record it in the notes and the go-live notes (`Source/Database/1.GoLiveScript` README or the phase PHASE.md "Go-live" line).
- `check_{N}.sql` proves: the counts match, a re-run adds nothing, every migrated row is visible to its parish and to no other parish.

## 3. Database (next free script: re-check; 163 expected)

`dbo.NewsletterPublication`, `dbo.Newsletter`, `dbo.NewsletterParish`, `dbo.NewsletterRole`, `dbo.NewsletterFile`; reuse `dbo.NewsIdListType`; indexes with the tables, every foreign key column indexed. `dbo.usp_Newsletter_Manage`, ActionId in ascending order with no gaps:

| ActionId | Action |
|---|---|
| 1 to 10 | as News 1 to 10 (insert, update, delete, get by id, list, options, add file, remove file, file info, set cover); action 4 returns item, parishes, roles, files; action 7 with kind 2 replaces the previous issue file and returns its stored name |
| 11 | **set current**: `@Id`, `@IsCurrent`; the edit check as update; clears the other current issue of the same publication and owner |

Insert and update also honour `IsCurrent` the same way. List (5) filters: `@Search` (title prefix), `@PublicationId`, `@Status`, `@IsFeatured`, `@IsCurrent`, `@Year` (IssueDate year, SARGable as a date range), `@Source` (Parish portal 0 all, 1 own, 2 diocese). Sort whitelist `issueDate` (default, latest first), `title`, `status`, `publishAt`; Id tie-breaker. List row: Id, Title, PublicationName, IssuePeriod, IssueDate, SourceType, HasFile, HasCover, IsCurrent, Status, PublishAt, IsFeatured, IsDiocese, IsEditable.

Menu: Diocese "Newsletter" next free feature id (route `/newsletters`). Parish feature 20 keeps its row; re-check it sits under 17 Communication and, if needed, update only its sort order so it follows Events (115).

## 4. API (controller `Newsletter` in Diocese and Parish, route `Newsletter/{Action}`)

The Parish service's old `NewsletterController` is replaced by the new one (same class name, new namespace and actions); the old action names in `ApiActionName.Parish` are removed with it.

| Action | Verb | Notes |
|---|---|---|
| `GetNewsletterList` | GET | `NewsletterQueryDTO` (paging, search, sort, publicationId?, status?, isFeatured?, isCurrent?, year?, source?) |
| `GetNewsletterById` | GET | `id`: `{ item, parishes, roles, files }` |
| `GetNewsletterOptions` | GET | `{ publications, roles, parishes }` |
| `SaveNewsletter` POST, `UpdateNewsletter` PUT, `DeleteNewsletter` DELETE (`id`) | | as News |
| `SetCurrentNewsletter` | PUT | `{ id, isCurrent }` |
| `UploadCover` POST, `RemoveCover` DELETE, `GetCover` GET | | as the News banner (`newsletterId`) |
| `UploadIssueFile` POST (`newsletterId`, `file`), `DeleteIssueFile` DELETE, `GetIssueFile` GET (`newsletterId`) | | one file; replaces the previous one |

JSON camelCase; `issueDate` "yyyy-MM-dd"; `publishAt` / `expiresAt` UTC "...Z". `SaveNewsletter` returns the new id in the standard data field.

## 5. Frontend (module `src/modules/newsletters` in `diocese` and `parish`, plural as F-1 / F-27 require; it replaces the old parish `newsletters` module, which was deleted)

Open (save the issue file or open the external link) is on the view page only; the list's row menu and the Current Issues strip lead to `/view-newsletter` (standards review 2026-11-24: no second call for the link, no unindicated 20 MB download from a menu, no content-type converter in the module).

- Routes `/newsletters` (list), `/add-newsletter`, `/edit-newsletter`, `/view-newsletter` (id in the navigation state, F-22). Page title "Newsletter".
- `/newsletters`: a **Current Issues** strip (the current issue of each publication: cover tile, title, period, Open button) above the server `DataTable` archive (Cover thumbnail optional, Title, Publication, Issue Period, Issue Date, Current, Status, Featured) with filters Publication, Year, Status, Featured and, in the parish, Source with the "Diocese" badge. Open: a file downloads or opens (PDF in a new tab through a blob, as Events' flyer), a link opens through `openInNewTab`.
- Form: Publication, Title, Issue Period, Issue Date, Short Description, Source Type (File / External Link; the link field shows only for Link), Current Issue switch, Publishing and Audience sections as News. Cover and issue-file cards appear after the first save (`validate...Files` in the validator, `resetOptions: { keepDirtyValues: true }`, `dirty={isDirty} submitting={isSubmitting}` on `Form`).
- View: cover, title, publication, period, date, short description, the Open button, the audience card in the diocese.
- Diocese Data Acquisition: the eighth tab "Newsletter Publication", node 8.
- Shared files of the module (hooks, components, partial cards, index) byte-identical between the two apps, as Events. Everything else as News: shared components only, Title Case, server messages, shared loaders, no shared `src/app` change without telling the coordinator.
