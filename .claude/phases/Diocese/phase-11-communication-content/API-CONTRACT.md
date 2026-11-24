# News - design and API contract (Diocese phase 11, Parish phase 15, step A)

Owner request 2026-11-23: the communication content of the Google document "News / Events / Newsletter / Parish Calendar / Circulars", built **News first**, in both portals, under the **Communication** menu. Owner decisions (2026-11-23):

1. News first; Events, Newsletter, Circulars, Parish Calendar follow as later steps after review.
2. A diocese item is **targeted**: the Diocese picks the parishes (all, or selected) and the roles (none = everyone); it shows **read-only** in the Parish portal of those parishes to users holding one of those roles. Only the Diocese edits it.
3. Later modules **extend and replace** the existing Parish Newsletters and Mass Schedule (not this step).
4. **No public-website features**: no slug, no SEO title or description, no "Public" visibility, no anonymous endpoints, no .ics. Not built.

Not in this step (say so in the summary): inline images inside the rich text (the gallery is shown under the body instead); the Diocese view or moderation of parish items (optional in the document); notifications.

## 1. Where the code lives

News is written by both portals and read across them, the case of `DPCommon` (decision P28 and Platform backend note item 11): objects in `dbo`, shared code in `Source/Backend/src/Shared/Common/DPCommon` (`CatholicConnect.DPCommon.Application` / `.Infrastructure`, mirroring `ReligiousPerson`), files under the shared `Doc_BasePath` (`DPCommon`) folder `News/`, messages in `DPCommonMessageCatalog`. Each service has only a thin `NewsController` with its own menu right check. The scope comes from `UserContextData`: `DioceseId` always; `ParishId` NULL for a Diocese portal user, the user's parish for a Parish portal user (as `ReligiousPerson` does).

## 2. Database (script `158_dbo_News.sql`; re-check the folder for the next free number before writing; re-runnable)

| Object | Columns / purpose |
|---|---|
| `dbo.NewsCategory` | Id, DioceseId NULL (NULL = a system category offered in every diocese, `IsSystem` 1, read-only), Name nvarchar(100), IsSystem, IsDeleted, audit. Unique live name per diocese (`DioceseId`, `Name`) and among the system rows. Seed system rows: Press Releases, In Memoriam, Clergy Assignments, From The Bishop, Education News, Conferences, Holy Days |
| `dbo.News` | Id, DioceseId, ParishId NULL (NULL = diocese item), CategoryId (FK), NewsType tinyint (1 Vatican, 2 Diocese, 3 Parish), Title nvarchar(200), NewsDate date, NewsTime time(0) NULL, Author nvarchar(150) NULL, ShortDescription nvarchar(500), Description nvarchar(max) (sanitized rich text), VideoUrl nvarchar(500) NULL, SourceUrl nvarchar(500) NULL, BannerOriginalName nvarchar(255) NULL, BannerStoredName nvarchar(100) NULL, Status tinyint (1 Draft, 2 Published, 3 Archived), PublishAt datetime2(0) (UTC), ExpiresAt datetime2(0) NULL (UTC, > PublishAt), IsFeatured bit, AllParishes bit (diocese item only; 0 for a parish item), IsDeleted, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt. Checks on NewsType, Status, the dates, `ParishId IS NULL OR AllParishes = 0` |
| `dbo.NewsParish` | NewsId, ParishId; PK (NewsId, ParishId); index on ParishId. The target parishes of a diocese item when AllParishes = 0 |
| `dbo.NewsRole` | NewsId, RoleId (FK dbo.Role); PK (NewsId, RoleId). The audience roles; no row = every user of the scope |
| `dbo.NewsTag` | NewsId, Tag nvarchar(50); PK (NewsId, Tag) |
| `dbo.NewsFile` | Id, NewsId, Kind tinyint (1 gallery image, 2 attachment), OriginalName nvarchar(255), StoredName nvarchar(100) unique, ContentType nvarchar(100), SizeBytes int, SortOrder int, CreatedBy, CreatedAt. Hard delete (the service deletes the file) |
| Table types | `dbo.NewsIdListType` (Id int PK) for parishes and roles, `dbo.NewsTagType` (Tag nvarchar(50) PK) |
| Indexes | the list of a diocese (`DioceseId, ParishId, IsDeleted, NewsDate DESC, Id DESC` INCLUDE the list columns), the list of a parish (`ParishId, ...`), the diocese items reaching a parish (through `NewsParish.ParishId` and a filtered index on `AllParishes = 1`); check the plan at 100,000 rows as the earlier phases did |

`dbo.usp_News_Manage` (`@ActionId` 1 to 10, `DefaultNumber`, unknown value THROWs). Always `@DioceseId`, `@ParishId` (NULL = Diocese portal), `@CallerId`, `@CanManage` bit (the caller holds Read/Write on the News feature: the service computes it from the feature right, never from the request):

| ActionId | Action | Result |
|---|---|---|
| 1 | insert (TVPs for parishes, roles, tags) | new Id; -5 category not offered (not a live system category or one of the diocese); -2 NewsType not allowed for the portal (Diocese 1 or 2, Parish 1 or 3); -6 a role not offered; -7 a parish not a live parish of the diocese, or AllParishes 0 with no parish (Diocese portal; ignored in the Parish portal) |
| 2 | update (same values, `@Id`) | 1; 0 not an item of the caller's scope (a Diocese portal caller edits only `ParishId IS NULL` of the diocese, a Parish portal caller only `ParishId = @ParishId`); -5 / -2 / -6 / -7. TVP rows replaced in the transaction; DioceseId, ParishId, CreatedBy never change |
| 3 | delete (soft) | 1, 0 |
| 4 | get by id | result sets: the item (all columns, CategoryName, `IsEditable` = in the caller's own scope and `@CanManage`, `IsDiocese` = ParishId IS NULL, banner present flag), its parishes (Id, Name), roles (Id, Name), tags, files (Id, Kind, OriginalName, ContentType, SizeBytes, SortOrder). Empty when not visible (rule below) |
| 5 | list, paged | page rows: Id, Title, CategoryName, NewsType, NewsDate, NewsTime, Status, PublishAt, ExpiresAt, IsFeatured, IsDiocese, IsEditable, HasBanner; then TotalCount. Filters: `@Search` (title prefix), `@CategoryId`, `@Status`, `@NewsType`, `@IsFeatured`, `@Source` (Parish portal: 0 all, 1 own parish, 2 diocese). Sort whitelist `newsDate` (default, latest first), `title`, `publishAt`, `status`; Id tie-breaker |
| 6 | options | result sets: categories (Id, Name, IsSystem) offered to the diocese; roles offered (Diocese portal: global roles RoleType 0, not deleted, no diocese, no parish; Parish portal: those plus the parish's own roles, RoleType 2 with `ParishId = @ParishId`); parishes (Id, Name) of the diocese, live main parishes, Diocese portal only (empty for the Parish portal) |
| 7 | add file (`@NewsId`, Kind, names, type, size) | new file Id; 0 not an editable item of the scope; -8 too many files of the kind (20 gallery images, 10 attachments) |
| 8 | remove file (`@NewsId`, `@FileId`) | one row: Result 1 and the StoredName the service deletes, or 0 |
| 9 | file info (`@NewsId`, `@FileId` NULL = the banner) | StoredName, OriginalName, ContentType of a file of a **visible** item, or no row |
| 10 | set banner (`@NewsId`, names; NULL names = remove) | one row: Result 1 and PreviousStoredName (the service deletes it), or 0 |

**Visibility (actions 4, 5, 9).** "Live" means `Status = 2 AND PublishAt <= SYSUTCDATETIME() AND (ExpiresAt IS NULL OR ExpiresAt > SYSUTCDATETIME())`. "Role match" means the item has no `NewsRole` row, or the caller holds one of its roles (`dbo.UserDetails.PrimaryRoleId` or `dbo.UserRole`, as script 100 reads them).
- Diocese portal: the diocese items of the diocese (`ParishId IS NULL`). With `@CanManage` 1: every status. Without: live ones only (no role match, as diocese users are not the audience).
- Parish portal, own items (`ParishId = @ParishId`): with `@CanManage` 1 every status; without, live and role match.
- Parish portal, diocese items (`ParishId IS NULL`, same diocese): live, (`AllParishes = 1` or a `NewsParish` row for `@ParishId`), and role match. Always `IsEditable` 0.

## 3. Backend

Shared (`DPCommon`): `INewsService` / `NewsService` (the only try/catch, `ResultArgs`, `AppLogger`), `INewsRepository` / `NewsRepository` (Dapper through `IDapperHandler`, names in `StoredProcedure.cs` / `Params.cs` (`Params.News`)), DTOs and Results with inheritance (`NewsDTO`, `NewsUpdateDTO : NewsDTO`, `NewsQueryDTO : PagedQueryDTO`, `NewsFileUploadDTO`, ...), `NewsLimits` constants, FluentValidation validators, `DPCommonExtension` registration. `Description` goes through `ConversionHelper.ToSafeRichText()` before saving. Files: banner and gallery JPEG/PNG up to 5 MB, attachments PDF up to 10 MB, the type checked on the bytes, server-chosen names under `News/` of the service file root, deleted after a remove or replace (not on the soft delete), served only after action 9 says the item is visible.

Validation: Title required, 200 max; ShortDescription required, 500 max; Description 100,000 max after sanitizing; CategoryId > 0; NewsType 1 to 3; NewsDate required; Author 150; VideoUrl / SourceUrl absolute http or https, 500 max; Status 1 to 3; PublishAt required; ExpiresAt after PublishAt; Tags up to 10, each 1 to 50, distinct; RoleIds distinct, positive; ParishIds distinct, positive, required when AllParishes is false (the Diocese controller only; the Parish controller ignores AllParishes and ParishIds).

Controllers `NewsController` in `Diocese` and `Parish` (route `News/{Action}`, every action checks the service's menu right on the News feature: read actions need Read Only or Read/Write, change actions Read/Write; the controller tells the shared service the portal through `UserContextData`, nothing from the request):

| Action | Verb | Input | Output |
|---|---|---|---|
| `GetNewsList` | GET | `NewsQueryDTO` (pageNumber, pageSize, search, sortBy, sortDescending, categoryId?, status?, newsType?, isFeatured?, source?) | `PagedResult<NewsListResult>` |
| `GetNewsById` | GET | `id` | `NewsDetailResult` (item, parishes, roles, tags, files); 404 when not visible |
| `GetNewsOptions` | GET | - | `NewsOptionsResult` (categories, roles, parishes) |
| `SaveNews` | POST | `NewsDTO` (categoryId, newsType, title, newsDate, newsTime?, author?, shortDescription, description, videoUrl?, sourceUrl?, status, publishAt, expiresAt?, isFeatured, allParishes, parishIds[], roleIds[], tags[]) | 201, new id, "Saved Successfully." |
| `UpdateNews` | PUT | `NewsUpdateDTO` (id + the same) | 200 "Updated Successfully."; 404 not in scope |
| `DeleteNews` | DELETE | `id` | 200 "Deleted Successfully."; 404 |
| `UploadBanner` | POST multipart | `newsId`, `file` | 200; 404; 400 type or size |
| `RemoveBanner` | DELETE | `newsId` | 200; 404 |
| `GetBanner` | GET | `newsId` | the image file; 404 |
| `UploadFile` | POST multipart | `newsId`, `kind` (1 image, 2 attachment), `file` | 201 file id; 404; 400 type, size or count |
| `DeleteFile` | DELETE | `newsId`, `fileId` | 200; 404 |
| `GetFile` | GET | `newsId`, `fileId` | the file; 404 |

Every outcome carries an explicit `StatusCode` and a Title Case `StatusMessage` from `DPCommonMessageCatalog`. The JSON names are camelCase. `publishAt` and `expiresAt` are ISO 8601 UTC instants ("...Z"); `newsDate` "yyyy-MM-dd"; `newsTime` "HH:mm" or null.

Menu (as built in script 158): `Diocese.ModuleFeature` **59** "News" (45 was taken by Diocese Directory), a top-level item after Announcements under the Communication section header (ParentId NULL, icon `FileText`), route `/news`; `Parish.ModuleFeature` **114** "News" (111 to 113 were taken), child of 17 Communication, route `/news`. The News Category list of Data Acquisition is SupportData node 6 (script 159). Default rights: mirror how scripts 101 / 105 (the dashboards) granted a new feature, Read/Write to the roles that manage Announcements of that portal and Read Only to the roles that read them.

Categories: the Diocese **Data Acquisition** page (feature 36, `SupportData`) gets one more list, "News Category", over `dbo.NewsCategory` (system rows read-only, like the global roles), by extending `Diocese.usp_SupportData_Manage` in a new script (never edit an applied script).

Tests: `DPCommon.Application.Tests` (service, validators), `Diocese.API.Tests` and `Parish.API.Tests` (controllers: right check, every action), plus the Data Acquisition list. E2E: `Source/Tests/E2E/Diocese/phase-11-communication-content/e2e-news.ps1` covering both portals, including a diocese item targeted to one parish and one role, seen by a parish user holding that role and not by another parish or another role. Database check `Source/Tests/Database/Diocese/phase-11-communication-content/check_158.sql`.

## 4. Frontend (apps `diocese` and `parish`, module `src/modules/news`)

- Routes `/news` (list), `/add-news`, `/edit-news`, `/view-news` (the id travels in the navigation state, never in the path: rule F-22, as `/connect-card` and `/post`). Page title "News".
- List: `DataTable` with the `server` prop (`PageQuery` / `PagedResult<T>`, debounced search), columns Title, Category, Type, News Date, Status, Publish At, Featured; filters Category, Status, Type, Featured; Parish app also Source (All, Parish, Diocese), with a "Diocese" badge on diocese rows. Add / Edit / Delete only where `isEditable`.
- Form: Category, Type (Diocese: Vatican, Diocese; Parish: Vatican, Parish), Title, News Date, News Time, Author, Short Description, Description (the shared `RichTextEditor`), Video URL, Source URL, Tags, Status, Publish At, Expires At, Featured; Audience: Diocese app "All Parishes" switch + Parishes multi-select + Roles multi-select; Parish app Roles multi-select. Banner, gallery images and attachments are uploaded after the first save (the form switches to edit mode with the new id).
- View: banner, title, date line, author, category, short description, rich text through the shared `RichTextView`, video link, source link, gallery, attachments (authenticated download), tags.
- Shared components only, Title Case labels, the API's `statusMessage` in a toast titled "News", shared loaders. A change to shared `src/app` code is made in all six apps, byte-identical (F-15).
