# Time zones

Stored instants are UTC. A user sees them in the time zone of the diocese.

- `dbo.Diocese.TimeZoneId` holds an IANA id, one of seven USA zones; NULL means not configured and nothing is assumed (script `159_Diocese_TimeZone_BishopMessage_V2.sql`, applied to Development 2026-11-24). Each diocese must be set after deployment (General Settings, Time Zone card; API `DioceseSetting/GetTimeZone`, `SaveTimeZone`).
- Backend: `CatholicConnect.Unified/UsaTimeZones.cs` lists the zones (IANA id, Windows id) and converts a diocese-local day or day range to UTC (`LocalDayStartToUtc`, `LocalDayRangeToUtc`, DST-safe). The Bishop's Message history sends UTC bounds to SQL (start inclusive, end exclusive). Order: diocese zone, else the browser zone sent as a fallback while none is set, else UTC.
- Frontend: `src/app/utilities/timeZone.ts` (the same file in all nine apps) formats an instant in a zone (`formatUtcInstantInZone`, `isoDateInZone`, `isoTimeInZone`, `browserTimeZoneId`).
- Parish dashboard (2026-12-16): "today" and "now" are the server's time in the zone of the parish's diocese, not the device's clock. `Dashboard/GetParishClock` returns the UTC time and `TimeZoneId`; `useParishMoment` (`parish` app, `modules/dashboard`) adds the time since the answer. A diocese without a zone: the browser's zone; no answer from the API: the device clock.
- The legacy Acutis source hard-codes India Standard Time on the server; here it is configurable per diocese.
- Not migrated yet: Audit History, News and Announcements, Events, Calendar, Notifications, Scheduled Activities, Reports, Excel / PDF / CSV / Print exports and `ConversionHelper.FormatDateTime` still use the browser or server zone. Date-only fields (birthdays, sacramental dates) must never be converted.

Notes: `.claude/architecture/Diocese/backend.md`, `.claude/architecture/Platform/backend.md`.
