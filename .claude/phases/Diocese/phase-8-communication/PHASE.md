# Phase 8 - Communication: Announcements and the Bishop's Message

State: Testing (built and API-tested 2026-11-16; the owner's click-through and a run through the gateway are open; decisions D18 in IMPLEMENTATION-BRIEF.md) | Depends on: phase 2 (parishes as recipients) | Legacy pages: Announcements (list, add, edit, details modal), Message from the Bishop | New objects (planned): 1 script, 3 tables, ~12 endpoints, ~4 routes in 2 modules

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 5.3 | Announcements `announcement`, `add-announcement`, `edit-announcement/:announcementId` (base64 id), details modal -> `Announcement/*` (7 literals; `Areas/Administration/AnnouncementController`) | `[Diocese].[GetAnnouncementDetails]`, `[SaveAnnouncementDetails]`, `Diocese.Announcements`, `dbo.AnnouncementsXref` | `/announcements` -> `Announcement/*`; `Diocese.Announcement`, `Diocese.AnnouncementParish` | 5 | Tested |
| 5.4 | Bishop's Message `/bishop-message` -> `Announcement/GetBishopMessageDetailsAsync`, `SaveBishopMessageDetailsAsync` | `Diocese.BishopMessages` | `/bishop-message` -> `BishopMessage/GetMessage`, `SaveMessage`; `Diocese.BishopMessage` | 6 | Tested |

## 2. Design

- Announcement: title, HTML body (**sanitised on the server**, not trusted from the browser; the page edits plain text until the design system has a rich-text component, as in the parish and diocese notes), from / to dates, audience = all parishes or a chosen set (rows in `AnnouncementParish`, typed ids), status; list paged, sorted, searched in SQL; ids are plain integers in the query string (the legacy base64 route ids were not protection).
- Bishop's Message: one current message per diocese (insert or update; photo or signature only if the legacy page had them, to confirm at the Designed step).
- Cross-service use: the Parish portal shows the announcements and the bishop's message to parishes in its own phase 9 (Communication). Question Q5: the Parish service reads them through a shared `dbo` view or table, or the tables are created in `dbo` now (rule 0.25: an object common to services lives in `dbo`). Recommendation: create `dbo.Announcement` / `dbo.AnnouncementParish` / `dbo.BishopMessage` here because the Parish portal consumes them, and list them in D2.
- Dashboard cards (phase 9) read the latest message and announcements.

## 3. Optimisations

The legacy `Announcement` actions took the diocese and user ids from the browser; the new ones scope by the token and lists only the caller's diocese.

## 4. Work breakdown

- [x] Q5 answered (dbo, D18); script 100 applied twice to the shared development database (it found `dbo.Announcement` and `dbo.AnnouncementAudience` already there, see D18); plan check at 100,000 rows
- [x] Backend: Announcement (6 endpoints), BishopMessage (2), tests (Diocese API 1,455, Application 1,028), build 0 / 0
- [x] Frontend: `modules/announcements`, `modules/bishop-message`, `npm run check`
- [x] `e2e-phase8.ps1` (51 of 51), `TEST.md`, coverage check, `SUMMARY.md`
- [x] Notes in both places, `MAPPING.md`, `Doc/`

## 5. Definition of done

Gates 1 to 8 for items 5.3 and 5.4. Open for Closed: the run through the gateway and the owner's click-through (every browser case is `Not Run`).
