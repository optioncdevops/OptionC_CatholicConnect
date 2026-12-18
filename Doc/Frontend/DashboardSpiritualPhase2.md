# Parish dashboard, Spiritual Dashboard: Phase 2 findings (2026-12-08)

Status: findings for the owner's decision. Nothing here needed a paid provider, a new package, a schema change or an API change. The redesigned dashboard is described in `.claude/architecture/Parish/pages.md`, "Dashboard redesign, Phase 1 and the premium redesign".

**What was checked, and what was not.** The repository (widget component, liturgy calendar and daily reading modules, data, the widget script's own public options) was read from the code. The provider's subscription and licence terms were **not** seen, no provider API was called by hand and no widget key was read out of the environment files. External providers named below were not contacted, so every statement about them is a candidate to verify.

## 1. Catholic Content widget (existing provider)

- Sealed outside script, closed shadow DOM; the page cannot read or restyle its content. Parts: `saint`, `reading`, `prayer`. Documented options used: `layout`, `headingLevel`, `showImages`, `showDate`, and `accent` (a hex colour), added to the shared component in all eight apps.
- The dashboard uses two instances side by side, `saint` and `prayer`, each with the provider's own attribution. Read from the widget script: the **prayer folds by default** when its text is longer than 280 characters (compact layout; 600 in the card layout) and shows a built-in Show more / Show less button, so a fully open prayer in a screenshot is either a short prayer or a manual expansion. The **saint biography has no fold or preview option**: the provider shows it whole, so a long biography is a provider limitation. Nothing clips the widget or reaches into its DOM; the side-by-side layout is the best supported use of space. A compact saint preview with Read More needs a provider API or a new widget option.
- Staging and Live have no script or key, so the devotional part is absent there.
- Question for the provider: does the subscription include a JSON API (Gospel split out, reflection, liturgical day, colour, rank), what are the redistribution and scripture-copyright terms, and may a key be used from the browser.

## 2. Gospel and Mass readings

| Source | Fit |
|---|---|
| Widget `reading` part | Authoritative text, no structure the page can use; not used |
| `Parish.DailyReading` (feature 63) | Typed by parish staff, not complete each day; not used |
| `LiturgyCalendar/GetLiturgyCalendar` | Existing, read only, one structured row per day (title, first reading, psalm, second reading, acclamation, Gospel, special day, notes); **used for Gospel, readings and special days**, so the two sections never disagree |

The Acutis source's own licence was not examined: confirm the right to show its text on the dashboard.

## 3. Daily reflection, rank, colour, holy days of obligation

No verified source exists in the repository or in the calendar row. Not built and not invented. Options to verify: the provider's API, USCCB (publishes readings and the US calendar; no public API known; scripture text is copyrighted), a maintained open-source calendar library such as romcal (no fee, but US and diocesan variations and holy-day transfers must be tested against the USCCB calendar, and it adds a dependency to every app), or a parish-authored workflow (a table or a News category). Do not build a calendar engine in-house and do not hardcode dates.

## 4. Liturgical season

The shared `app/utilities/liturgicalCalendar.ts` gives the season name only (rule based). It is shown as a badge. Celebration title and special day come from today's calendar row when there is one.

## 5. Parish time zone

The Parish API does not send it; it is `dbo.Diocese.TimeZoneId`, used inside `Parish.fn_StoreToday`. The greeting is therefore neutral. Exposing it needs one field in `usp_Dashboard_Get` and `DashboardParishResult` (an existing behaviour change, not made without approval).

## 6. Root cause of every missing section (traced 2026-12-08)

**Authorization model.** The Parish API gates `PastorMessage`, `LiturgyCalendar` and `DailyReading` with `[FeatureAccess(...)]` (features 91, 58 and 63) on the whole controller; the menu the API sends at sign-in (`accessRight` 1 = Read/Write, 2 = Read Only) is the same right. There is **no separate right to view published spiritual content**: the pages are themselves read views (the Liturgy Calendar is read only for every role), and the dashboard uses `canRead` (any menu entry), never `canWrite`. A role with a Read Only row therefore sees the content; a role with no row gets 403 from the API, so the dashboard does not call it. The front end was not hiding anything the API would allow.

| Section | Cause when missing | Evidence |
|---|---|---|
| Today's Gospel, Mass readings, feast days | The role's menu has no `/liturgy-calendar` row (feature 58), or the Acutis table `ParishAcutis.LiturgyReading` has no row for the day | `LiturgyCalendarController` `[FeatureAccess(LiturgyCalendar)]`; scripts 054 and 148 seed the row per role; with the row and no data the panel shows "The liturgy calendar has no entry for today." |
| Message from the pastor | No `/pastor-message` row (feature 91), or a blank saved message | same pattern; a blank message gives one muted line, and "Write A Message" for a Read/Write role |
| Today's Celebration shown as "Advent" (bug) | **A fallback of this dashboard** printed the season name under Today's Celebration when the role had no calendar access. Removed: the season is never used as the celebration | `DashboardLiturgyToday` |
| Liturgical week, rank, colour, holy day of obligation | **No data**: `ParishAcutis.LiturgyReading` has only date, title, readings, psalm, acclamation, Gospel, day of special and notes (script 040; the legacy `Obligation` column was dropped) | none shown, none inferred |
| Daily reflection | No source in the repository, the calendar row or the widget | section 7 |
| Saint and prayer | The build has no widget script and key (Staging and Live) | not drawn |

The likeliest reason for a screenshot with the pastor block but no liturgy parts is a role that holds Pastor Message and not Liturgy Calendar. Making published content readable without the page's menu row is a **backend authorization change** (for example sending today's liturgy in `Dashboard/GetDashboard` under the dashboard's own right, or a Read Only row for every role): not done, it needs the owner's approval. Meanwhile the overview says "Not available for your role." and no other restricted part is drawn.

## 7. Daily reflection: source investigation

Not available from any approved source today. A public search (2026-12-08) found no documentation of the Catholic Content provider's reflection or API, so ask the provider directly. Findings on the alternatives, all to verify before use:

- **USCCB** (bible.usccb.org): publishes the daily readings; its published terms say no permission or fee is needed to display the daily readings in an RSS feed on a website that does not condition access on something of value, and an unframed link is free; other reproduction (bulletins, worship aids, over 5,000 words) needs a licence from the USCCB (nabperm@usccb.org). It has no reflection feed. Whether the dashboard's use qualifies is a legal question for the owner.
- **Universalis**: a paid publisher (readings and the calendar sold per app); no public API or licence terms were found. Contact the publisher for a data licence and its price.
- **Open-source Catholic readings API** (a community project found in search): free, with readings, calendar and saints, but scripture rights and accuracy are the project's own and unverified.
- **Parish-authored**: a Daily Reflection kept by the parish (a News category, or a small table and page) needs a new publishing workflow, a schema and API change: not started.
- Recommendation: ask the Catholic Content provider whether the subscription includes a reflection and a JSON API (then render it with application components); otherwise approve a parish-authored reflection. No generated reflections.

## 8. Feast days and holy days of obligation

The agenda lists the next days of the Acutis calendar that carry a day of special (date and name). Rank, colour and a holy-day indicator are not in the data, and not every solemnity or special day is a holy day of obligation (the US list and diocesan dispensations differ), so none is marked. A holy-day flag needs a verified US and diocesan source: owner decision.

## 9. Shared component impact (F-15 assessment, 2026-12-08)

- `CatholicContentWidget` (`accent` prop): changed identically in all 8 apps, byte-identical, additive, optional prop: compliant.
- `layout/primitives.tsx`: at HEAD the Parish copy already differed from each of the seven other apps (seven different files), so the byte-identical rule did not hold for this file before this change. The Parish change (Text sizes `xl` and `2xl`, `as` h1 to h3, `font-sans`) is additive and backwards compatible; it was **not** copied, so the drift is not widened with untested code.
- `workspace/MetricGrid.tsx` exists only in Parish and Job Portal (two different files); the Parish `dense` mode is opt-in and the default tiles are unchanged. `ShortcutGrid.tsx` and `FeedColumns.tsx` are new Parish files that no other app imports.
- Recommendation: the owner decides whether to realign `primitives.tsx` and `MetricGrid` across the apps in a separate change.

## 10. Live API validation blocker

The development database host (the Parish API's `ConnectionStrings`, a named SQL Server instance on 192.168.1.7) answers ping from this machine (192.168.1.53), but TCP 1433 is not reachable. A named instance listens on a dynamic port found through SQL Browser (UDP 1434), which was not tested, so the cause is the SQL Server service, the firewall or the port. The local SQL Server Express holds no Catholic Connect database. No configuration was changed and nothing was bypassed. All browser validation used a stand-in API with placeholder data; nothing was validated against actual parish context, roles, spiritual content, news expiry on real rows or tenant isolation. Licensing of the Catholic Content provider and of the Acutis liturgy data is still to be confirmed before production use.

## 11. Open decisions for the owner

1. Licence of the Acutis liturgy data for dashboard display, and the Catholic Content provider's API and terms.
2. A source for the reflection, rank, colour and holy days of obligation.
3. Exposing the parish time zone (one field) for a time-of-day greeting.
4. Two widget instances side by side (current, each repeats the provider attribution) or a single stacked one.
5. Pastor message photograph, title, status and dates (schema change).
6. Validation against real parish data once the development database is reachable.
7. Whether published spiritual content may be shown without the page's menu row (backend change).
8. Whether to realign `primitives.tsx` and `MetricGrid` across the apps (F-15).

## 12. Today's Mass Readings through the widget (2026-12-08, third task)

**Integration.** `DashboardSpiritual` renders the shared `CatholicContentWidget` with `sections={['massreadings']}` as its own full-width row (`id="widgetReadingsOfTheDay"`, same key, accent, theme, loading and attribution as saint and prayer). It does not depend on the `/liturgy-calendar` menu entry and calls no Acutis API. The three widgets (readings, saint, prayer) share one script tag and one provider request (the script caches per key). A build without script or key draws no widget; a role with Liturgy Calendar access then still sees the Acutis Gospel and Readings as the fallback. No property, provider or subscription was added.

**Layout (five rows).** 1 overview (season, today's celebration when permitted); 2 Message From The Pastor beside Daily Reflection (reflection alone when the role has no Pastor Message access); 3 Daily Scripture (readings widget); 4 Saint beside Prayer; 5 Feast Days And Holy Days (permitted roles only). Separate instances were chosen over one combined widget because the provider attribution stays with each part, the prayer keeps its own expansion, and a part that is unavailable does not blank the others. Cost: the credit line repeats three times.

**Actual provider response (this key, 2026-12-08, America/New_York, earlier probe).** HTTP 200, `statusCode` 200, `resultData` with `date`, `timeZone`, `saint` and `prayer` present, **`reading: null`**. No readings, no Gospel.

**Root cause of "Today's readings are not available yet." (as found in the earlier probes; the same key returned a reading in a later probe the same day, so availability is intermittent on the provider's side, see sections 18 and 22)** It is the widget's own message for `reading: null`. The key, script, date, time zone, network and page initialisation are all working (saint and prayer render from the same response). The provider returns no reading for this key and day: a provider data or subscription scope matter, not an application defect. Ask the provider (section 13).

**Gospel.** There is no separate Gospel option or API in the widget (`saint`, `reading`, `prayer` only). The Gospel is one section of the provider's `reading.sections`, so it is **partially implemented**: it appears inside Today's Mass Readings whenever the provider supplies readings, and nothing is duplicated or invented. Layout checks with clearly labelled placeholder responses (reference list only, and full text with the "Read on USCCB" link) showed correct wrapping and the provider's own Gospel section; those payloads were test data, not provider content.

**Failure states (forced at the network layer).** 404, 500 and an empty reading each show the provider's own message ("not available", "could not be loaded", "not available yet"); no key draws nothing. The page cannot detect these states (sealed widget) and does not scrape them, so it cannot switch to the Acutis fallback automatically.

**Today's Celebration.** The widget exposes no celebration, rank, colour, week or obligation data to the page, and no public source was approved. It comes only from the Acutis calendar row, which is permission gated, so a role without access sees the season only; the season is never shown as the celebration. Recommendation: ask the provider for a documented JSON endpoint with liturgical day (celebration, rank, colour, week, holy day of obligation) for the US calendar; otherwise approve a vetted calendar library (for example romcal with the US calendar, tested against the USCCB calendar) or USCCB data under its terms. Authorization change (exposing today's liturgy under the dashboard's own right) is a backend decision, not made.

## 13. Questions for the Catholic Content provider

1. Why does `reading` come back null for our key today? Is Mass readings in our subscription tier, and from what date?
2. Does the response include the Gospel as its own field, and is the response format (`resultData.reading.sections`) a supported, versioned contract?
3. Is there a documented JSON API for browser or server use, with authentication, rate limits and the key's allowed origins?
4. Is a Daily Reflection offered (availability, API access, response format, subscription)?
5. Does the API return the liturgical day: celebration, rank, colour, week, holy day of obligation, for the US calendar and diocesan variations?
6. What are the redistribution rights for scripture and reflection text, and the attribution wording required when the three parts are shown separately?
7. How does the provider choose the date (key time zone, request time zone, parish time zone)?

## 14. Section rearrangement (2026-12-08, fourth task)

Targeted rearrangement only; no API, provider, schema, authorization or shared-component change.

- **Page order** (`DASHBOARD_SECTION_ORDER`): Welcome, Spiritual Dashboard, Parish Life, Parish Administration, Quick Access, footer. Quick Access is the supplementary navigation, last.
- **Spiritual Dashboard rows:** 1 overview; 2 Message From The Pastor alone (permitted roles); 3 Daily Scripture: the Acutis Gospel beside the readings widget only for a role that may read the calendar and only while the calendar is loading or has a Gospel, otherwise the widget uses the full width (no widget build: Acutis Gospel beside Acutis readings); 4 Saint and Prayer widgets in two balanced columns, with the Daily Reflection as one compact line (no verified source, so no reserved middle column; it becomes the middle column when a source is approved); 5 Feast Days And Holy Days (permitted roles).
- **Note on row 3:** when the provider later returns readings, a role with calendar access sees the Gospel twice (the Acutis row and inside the reading widget). This follows the requested layout; the owner may prefer to hide the Acutis Gospel then.
- Dependencies unchanged: sections 6 to 13.

## 15. Existing-functionality completion pass (2026-12-08, sixth task)

No new package, plugin, library, provider, subscription, table, configuration mechanism, API or authorization change. The layout order is unchanged.

**Changes**
- Overview: Liturgical Season (shown as the Sacred Paschal Triduum on Good Friday and Holy Saturday), Liturgical Week (`Week 2 of Advent`, `Holy Week`), Sunday Reading Cycle (`Year B`), Traditional Season Color (Violet, White, Green; hidden on Triduum days because the color of those days is day-specific) and a one-line general description of the season (`SEASON_NOTES` in `utils/liturgicalPeriod.ts`: explanatory text about the season, not daily provider content). The color is never presented as today's celebration color, and no rank, daily color or obligation is inferred.
- Today's Gospel: drawn for every role that may read the liturgy calendar, from the Gospel field of today's Acutis row, with a compact unavailable line when the row has none. A role without that menu entry does not see it (restricted).
- Mass readings: the Catholic Content widget stays the readings source. Acutis readings were **not** used as an automatic fallback: the page cannot see what the sealed widget shows, so a fallback would risk two sources on one screen, and `Parish.DailyReading` is typed by staff, has no celebration key and is not complete each day. Instead a View Daily Reading link (existing `/daily-readings` route) is drawn for a role whose menu holds it.
- Feast days: the heading is now **Upcoming Liturgical Celebrations** with View Calendar, because the records carry a date and a name only (no category, no obligation status), so calling them holy days of obligation would be wrong.

**Calculation review (`utils/liturgicalPeriod.ts`, built on the shared season function).** An offline run over 2,191 days (2025 to 2030, including the leap year 2028) compared season, numbered week and Sunday cycle with an independent maintained calendar library installed only in a scratch folder outside the repository (not a dependency of the project): 0 differences. By design: Holy Thursday is flagged as the day the Triduum begins in the evening; Pentecost Sunday and Ash Wednesday to the first Saturday of Lent carry no week. The Sunday cycle changes on the first Sunday of Advent (Advent 2026 begins Year B). The weekday cycle is not shown. US transferred celebrations (Epiphany, Ascension by province) affect celebrations only, which this view does not claim.

## 16. Requirement traceability (original requirements 1 to 14)

Status: **I** Implemented; **IU** Implemented but content unavailable; **P** Partially implemented; **D** Deferred, missing data source; **R** Restricted by existing permissions. Validation used a stand-in API with placeholder parish data; there was no live API validation. Provider content (saint, prayer, the null reading) is the actual provider's.

| # | Requirement | Status | Visibility | Data source | Content today | Dependency or limitation |
|---|---|---|---|---|---|---|
| 1 | Spiritual Dashboard | P | Everyone (parts by role) | Composed from 3 to 10 | Parts differ | Missing parts below |
| 2 | Welcome Message | P | Everyone | Session user, `GetDashboard` parish, the parish's date (`GetParishClock`, since 2026-12-16; the browser date before) | Real | Neutral greeting kept |
| 3 | Message from the pastor | I, R | Role with `/pastor-message` | `PastorMessage/GetPastorMessage` | Real when saved | No photograph, title, status or dates in the schema |
| 4 | Today's Gospel | P, R | Role with `/liturgy-calendar` | Acutis calendar row, Gospel field | Only when the row has one | The widget has no Gospel option; needs a permitted role and data |
| 5 | Today's Mass Readings | IU | Everyone with the widget build | Catholic Content `reading` | **Intermittent:** `reading: null` in the earlier probes and in the screenshot runs of 2026-12-08; a later probe the same day returned the Immaculate Conception readings (references only, with a USCCB link) | Provider availability and entitlement (section 18) |
| 6 | Saint of the Day | I | Widget build | Catholic Content `saint` | Real (actual provider) | Staging and Live carry no widget script and key |
| 7 | Daily Reflection | D | Everyone | none | None (compact line) | No existing explicit reflection record type or category (section 19) |
| 8 | Prayer of the Day | I | Widget build | Catholic Content `prayer` | Real (actual provider) | The provider's own Show more |
| 9 | Liturgical Season | P | Everyone (celebration: role with the calendar) | Season, week, cycle, color and description computed by rule; celebration from Acutis | Real, rule-computed | No rank, daily color, obligation or diocesan variation: no source (section 17) |
| 10 | Feast days and holy days of obligation | P, R | Role with `/liturgy-calendar` | Acutis `dayOfSpecial` | Only if rows carry one | Date and name only; no obligation status, so titled Upcoming Liturgical Celebrations |
| 11 | Upcoming Parish Events | I, R | Role with `/events` | `ChurchEvent/GetEventList` | Real when events exist | none |
| 12 | Parish Announcements | I, R | Role with the right | `GetDashboard` | Real | none |
| 13 | Parish News and Updates | I, R | Role with `/news` | `News/GetNewsList` | Real | No thumbnail |
| 14 | Quick Access Shortcuts | I | Menu-permitted shortcuts | Session menu | n/a | none |
| extra | Parish Administration | I | Everyone | `Dashboard/GetDashboard` | Real | Preserved |

## 17. Liturgical calendar: findings (investigation only, nothing adopted)

Evaluated before the existing-only instruction; no dependency, subscription or code from it is in the project. The decision is the owner's.

| Option | Findings | Fit |
|---|---|---|
| Maintained library (romcal, MIT) | The current line is the `dev` tag (3.0.0-dev.146, published 2026-12-08), still beta, with a separate plugin per country including `calendar.united-states`; about 2.9 MB core plus 1.3 MB per language plugin; outputs season, week, Sunday and weekday cycle, rank, colors, Triduum, optional memorials and a holy-day flag. It matched the dashboard's season, week and cycle on 2,191 days. **Gaps found:** it flags every Sunday as a day of obligation; it marked All Saints on Monday 2027-11-01 as obligatory although the USCCB rule lifts the obligation for January 1, August 15 and November 1 on a Saturday or Monday (so the rule must be applied on top and checked against the yearly USCCB calendar); Ascension is a province choice (most provinces move it to Sunday) and the library has no diocesan calendars; its own notes say accuracy outside the General Roman Calendar is not guaranteed. | Good base: needs approval, a US rule layer and a per-diocese setting |
| Catholic Content provider | Exposes no celebration, rank, color or obligation to the page; its JSON API is undocumented | Ask the provider (section 18) |
| Acutis (`ParishAcutis.LiturgyReading`) | Date, title, readings, Gospel, day of special, notes: no rank, color, week or obligation; one protected row per day | Already used for the celebration and special days |
| USCCB yearly calendar (PDF at usccb.org) | The authoritative US reference (Sunday cycle, obligation rules, each year's celebrations); a document, not an API; its reuse terms are the USCCB's. I did not download or read the 2027 PDF: the validation against it is still to do | Validation reference, or a yearly import (approval) |

**Recommendation:** once approved, adopt one maintained library as the single source for celebration, rank, color and the US holy-day rule (replacing `liturgicalPeriod.ts`), validate each year against the USCCB PDF, keep parish and diocese specifics in the Acutis rows and add one per-diocese setting for Ascension. Until then the dashboard shows only what the existing code can verify.

## 18. Support request for the Catholic Content provider (no key included)

Subject: Today's readings return null for our widget key.

- **Widget:** the provider script with `sections: ['reading']`, layout compact, an accent set, one page with three instances (reading, saint, prayer) sharing one request. The key is set in our build and is not included here.
- **Request:** `GET /catholic-content/api/v1/DailyWidget/GetDailyWidget?key=<redacted>` on 2026-12-08, answered with the provider's `America/New_York` date.
- **Sanitized response:** HTTP 200, `statusCode` 200, `resultData` = `{ date: "2026-12-08", timeZone: "America/New_York", saint: {name, lived, summary, imageUrl}, reading: null, prayer: {title, text (661 characters)}, creditText: "Daily content from Catholic Content", creditUrl }`.
- **Issue:** `reading` was null although saint and prayer were returned, so the widget showed "Today's readings are not available yet." Later the same day (2026-12-08) the same key returned a reading (title "Solemnity of the Immaculate Conception of the Blessed Virgin Mary", `includesText: false`, five references from Genesis 3:9-15 to Luke 1:26-38, source bible.usccb.org). Please explain the intermittent availability and the timing of the daily data.
- **Questions:** (1) Is the readings section part of our subscription, and why is it null for our key and this date? (2) Does the reading include the Gospel as its own field? (3) Is a Daily Reflection available, and in what form? (4) Is a documented, versioned JSON API available (celebration, rank, color, week, holy day of obligation for the US calendar), with authentication, rate limits and allowed origins? (5) What are the redistribution and attribution terms for scripture and reflection text shown in separate parts? (6) How is the date chosen (key, request or parish time zone)?

## 19. Daily Reflection: review of existing content (2026-12-08)

Reviewed: the provider (no reflection field), Acutis (`LiturgyReading` has none), Pastor Message (one message per parish), News (`dbo.NewsCategory`: system and diocese-defined names, none for a reflection) and Blogs (`Parish.Post` Kind 1, with parish-defined `PostCategory` and tags). No record type or seeded category explicitly identifies a daily reflection, and the latest blog or news item must not be treated as one. **Not built.** Smallest enhancement, for approval: one system category named "Daily Reflection" seeded as a data row, and a dashboard query for the newest published item of that category; no new table.

## 20. Published-content authorization design (for approval, nothing changed)

Today the Parish API protects `PastorMessage`, `LiturgyCalendar` and `DailyReading` with `[FeatureAccess]` on the whole controller, and the menu right is the same right, so viewing published content needs the management page's menu entry. Proposed: (1) keep every management endpoint and attribute unchanged; (2) add read-only, published-only data for the dashboard (for example today's liturgy and the upcoming celebrations inside `Dashboard/GetDashboard`, or a `Dashboard/GetSpiritual` action) under the dashboard's own feature right, for the caller's parish only (the parish id comes from the token, never from the request); (3) no draft, unpublished or other-parish row, and no write path; (4) the frontend then draws the parts for any role that has the dashboard. Compatibility: existing clients and pages are unaffected. Tests: a role with the dashboard but without the page, and another parish's data.

## 21. Deferred features and decisions

1. Provider: readings entitlement (`reading: null`), Gospel, reflection, structured API, licensing (section 18).
2. Rank, daily color, holy days of obligation, transferred celebrations, diocesan variations: calendar source decision (section 17), including the USCCB PDF validation.
3. Daily Reflection record type or category (section 19).
4. Published-content authorization (section 20).
5. Parish time zone for the greeting; pastor photograph, title and dates (schema).
6. Live API validation once the development database is reachable; legal check of the Acutis liturgy data.

## 22. Phase closure (2026-12-08)

**Accepted in this phase** (layout order Welcome, Spiritual Dashboard, Parish Life, Parish Administration, Quick Access, footer): Welcome (neutral greeting), the Spiritual Dashboard panel (liturgical overview with season, week, Sunday reading cycle, traditional season color with an accessible color badge, and description; Pastor's message; Today's Gospel from the Acutis row; Today's Mass Readings, Saint of the Day and Prayer of the Day from the Catholic Content widgets; Daily Reflection as a compact unavailable line; Upcoming Liturgical Celebrations), Parish Life (events, announcements, News & Updates), Parish Administration (equal-width metric tiles, parish details, lists) and Quick Access. Last corrections: "Message from the Pastor", "News & Updates", the season color badge, equal metric tile widths (a short last row ends early), and View Daily Reading drawn for every role whose menu holds `/daily-readings` (with the readings widget, the Acutis Gospel row or, in a build without the widget and a role without the calendar, on its own).

**Original 14 requirements:** section 16 (statuses and sources); deferred items below.

**Deferred (future enhancements, none reported as completed):** dedicated Gospel content from an authoritative daily provider; reliable Catholic Content Mass Readings availability; automated Daily Reflection; complete daily celebration metadata, celebration-specific color, rank, holy days of obligation, transferred celebrations and diocesan variations (calendar source, section 17); published spiritual content authorization independent of management permissions (section 20); a time-of-day greeting (neutral greeting kept; the parish-local date and time themselves are done since 2026-12-16, `Doc/Backend/TimeZones.md`).

**Provider limitations (actual responses, 2026-12-08):** saint and prayer present; the reading was null in earlier probes and later present with references only (`includesText: false`, "Read on USCCB" link); the widget exposes no Gospel option, celebration, rank, color or obligation to the page; the page cannot read a sealed widget's state, so it cannot choose between sources and does not mix the Acutis readings into it. When both the Acutis Gospel row and the widget carry a Gospel they must name the same passage: with live data this is to be checked.

**Licensing verification status:** not verified. Open: the Catholic Content subscription terms and redistribution rights for readings and reflection text; the licence of the Acutis liturgy data for dashboard display; the reuse terms of the USCCB readings the provider quotes. The text shown is the provider's, with its attribution, unaltered.

**Development database blocker:** the Parish API's SQL Server named instance on 192.168.1.7 answers ping but TCP 1433 is unreachable from this machine, and the local SQL Express has no Catholic Connect database. No configuration was changed.

**Validation results (this closure).** `npm run check` in `Source/Frontend/parish` (tsc, ESLint with zero warnings, production build): pass, run after the last code change. The cross-app checks of the shared `CatholicContentWidget` (identical in all eight apps, md5 verified) were run earlier. **Mock-API validation** (a stand-in API with placeholder parish data; not live integration): rendered and reviewed at 1920, 1440, 1280, 1024, 768 and 390, light and dark; populated, empty, loading, failure, restricted-role (no calendar, no pastor message, no events or news, read-only), no-widget, long-pastor-message, Gospel and pastor dialogs, expanded prayer; role with and without `/daily-readings` (link drawn or not); one script tag and one provider request for the three widgets in every widget scenario; forced provider 404, 500 and empty reading show the provider's own messages; a build without script and key draws no widget. **Actual provider** responses (not mocked): saint, prayer, intermittent reading (above). Full-page screenshots: `DashboardScreenshots/`.

**Remaining live API validation:** once the development database is reachable: real roles and menu rights, real pastor message, Acutis liturgy rows (Gospel and special days against the widget's reading), events, news expiry, announcements, administrative counts, parish isolation between two parishes, and the Daily Reading and Liturgy Calendar pages from the new links.

**Dependencies:** no package manifest or lockfile changed; no library, plugin, API, subscription, table or backend authorization was added. An independent calendar library was installed only in a scratch folder outside the repository for a one-off cross-check and the folder was deleted.

## 23. Pastor Dashboard and Member Dashboard (2026-12-08, not committed)

**Architecture.** `DashboardPage` (the route and the nav entry are unchanged) picks the dashboard by the session's active role: `isMemberRole(user.roleId)` (`utils/dashboardRole.ts`, constant `SYSTEM_ROLE_MEMBER = 10`, the seeded system role of `dbo.Role`, script 004; the Parish app has no shared role constants) gives `MemberDashboard`; every other role (Pastor, Admin, parish-defined staff) gives `PastorDashboard`. The role is never read from the menu, and a role switch (`authService.switchRole`) updates the session, so the page follows it. The API still checks every right on every request.

**Pastor preservation.** `PastorDashboard.tsx` and `partials/DashboardListCard.tsx` are the files of baseline `4832dd72` restored byte for byte, except that the component is a named export. Header, seven figure cards, the Saint of the Day widget, Parish Details, banners and the Announcements, Connect Cards, Councils, Groups And Associations and Institutions lists are as before. The Parish Administration partial of the enhancement and the administration section key were removed (unused). Screenshots: `Doc/Frontend/DashboardScreenshots/final/pastor-*`.

**Member Dashboard** (`MemberDashboard.tsx`): Welcome, Spiritual Dashboard, Parish Life, Quick Access (last), footer. No Parish Administration, counts, administrative lists or parish record are drawn. The Pastor's message block is read-only (the Write A Message link was removed). Welcome takes the name and parish from the session, with the neutral line "Welcome, {first name}. Peace be with you." Quick Access is the parishioner set `MEMBER_SHORTCUTS`, only for routes that exist and that the member's menu holds: My Profile, Parish 360 View, My Requests (sacramental requests), Mass Schedule, Mass Requests, Parish Calendar, Daily Reading, Ministries, Parish Store, Notifications, Survey Form. Admin shortcuts (New Registrations, Families, Members, Sacramental Register, Reports, Worship Services) were removed. Not offered as shortcuts: the My Family pages (Family Profile since 2026-12-07, My Parish Profile since 2026-12-10, script 885), which the member reaches from the My Family menu (corrected 2026-12-10: this line said they were not in the app).

**Permission dependencies (unchanged backend).** Every member section shows only when the role's menu holds its page, because the read endpoints are protected by the same `[FeatureAccess]` right: Pastor Message (`/pastor-message`), Gospel and celebrations (`/liturgy-calendar`), events (`/events`), news (`/news`). Script 148 does not grant those to the Member role, so a default member sees the season overview, the widgets (readings, saint, prayer), the reflection line, announcements (from `GetDashboard`, if its `canReadAnnouncements` is true) and Quick Access. `Dashboard/GetDashboard` is still called once, for the announcements and the pastor name; nothing else of its response is drawn. The published-only, parish-scoped read action under the dashboard right in section 20 is the approved-needed fix; nothing was changed in the backend.

**Validation.** `npm run check` in `Source/Frontend/parish`: pass. Mock API only (stand-in with placeholder data, not live): Pastor and Member at 1440, 768 and 390 in light and dark; Member with the default menu and with content rights; loading and API failure (both roles), empty data, a restricted read-only staff role. Screenshots in `Doc/Frontend/DashboardScreenshots/final/`. Not done: a live role switch and live cross-parish checks (development database unreachable, section 22).

## 24. Member Dashboard card refinement (2026-12-08, not committed)

Opt-in `header="band"` on the shared `Card` (default `plain`, so every existing card, including the whole Pastor Dashboard, is unchanged): a header area on the muted surface token with a thin bottom divider, then a separately padded content area. **F-15 impact:** the same edit is in `Card.tsx` of all six apps that carry it (parish, diocese, donor, event, job-portal, seminary); `npm run check` passes in all six. New parish-only `InsetPanel` (workspace) holds the liturgical overview on a subtle neutral inset; the season name is plain semibold text, the traditional color keeps one small dot badge. Used by Spiritual Dashboard, Parish Life, Quick Access, and, at the owner's choice, around the Saint and Prayer of the Day widgets. The provider has no header option (documented options: accent, theme, layout, heading level, images, date), so its own small label remains inside each wrapped widget and repeats the title. View Daily Reading now sits directly under the readings widget; Daily Reflection is one inline row. Screenshots: `DashboardScreenshots/final/` (six widths, both themes). The last Saint/Prayer capture was taken while the provider was still loading, so the loaded state of the wrapped widgets was not re-captured.

Subsections (2026-12-08): parish-only `SubSection` (workspace) replaces `InsetPanel`: one title on a lighter neutral band (`bg-surface-muted/40`, thin bottom line, same text style). Used by Liturgical Overview, Message from the Pastor, Today's Gospel, Daily Reflection, `DashboardBlock` (celebrations and the Parish Life feeds). The three Catholic Content widgets keep the provider title (no supported header option).

**Update 2026-12-14.** Daily Reflection row removed from the Spiritual Dashboard; the Message From The Pastor block is now its last row (same permission rule). See `.claude/architecture/Parish/pages.md`.

**Update 2026-12-14.** Feast Days And Holy Days Of Obligation and Upcoming Parish Events now also show for a role with Parish Calendar only (the Member), from the parish calendar. See `.claude/architecture/Parish/pages.md`.

**Update 2026-12-14.** Parish Announcements row added to the Spiritual Dashboard (see `.claude/architecture/Parish/pages.md`).

**Update 2026-12-14.** Your Parish This Week (next Mass, Mass intention, ministries) added beside the announcements; Faith Formation rows not built (no class schedule data).

## 25. Member Dashboard redesign (2026-12-15, not committed)

Supersedes sections 14, 23 and 24 where they differ. Order: Welcome, Liturgical Overview (season, week, cycle, color, next Mass), Spiritual Life (Today In Church: Gospel and Mass readings in one card; Saint And Prayer on one surface), Message From The Pastor, Parish Life (Parish Calendar And Activities; Parish Communication), Quick Access last, no card around the tiles. Gospel, readings, saint and prayer are read directly from the Catholic Content daily feed (`catholicContentService.ts`, `useDailyContent.ts`, env `VITE_CATHOLIC_CONTENT_API_URL`); without it the build falls back to the liturgy calendar for roles with the Liturgy Calendar page. The provider widget is no longer used on the dashboard. New generic components in `src/app/components/portal` exist in the Parish app only (F-15 open item: `.claude/architecture/Platform/frontend.md`).

## 26. Second refinement of the Member Dashboard (2026-12-15)

Supersedes section 25 where they differ. The dark Liturgical Season banner is gone: `OverviewPanel` (`src/app/components/portal`) is a compact, light, theme-tinted panel with the season, week and description on the left, a restrained season icon on the right, then the Sunday cycle, a color dot with the traditional color, View Liturgical Calendar, and the Next Mass line. Spiritual Life uses `SplitColumns` (about 60 : 40, columns flow independently): Today's Gospel (as a `ScriptureQuote`) and Today's Mass Readings (the Gospel row has no second preview) on the left, a portrait-led Saint of the Day card and a Prayer of the Day card on a subtle tint on the right. Quick Access shows eight tiles per row from the `xl` breakpoint, four from `md`, two on a phone. Pastor message: the empty state is one compact card; `pastorMessageParts` keeps every line of a saved message (text outside a block element, or a heading-only message, used to be dropped and the card said no message was shared; that was a regression of the first redesign, not a data condition). No backend, database or other app was changed.

## 27. Third refinement of the Member Dashboard (2026-12-15)

Supersedes sections 25 and 26 where they differ. **The Catholic Content widget is used as it was** (Gospel, Mass readings, saint and prayer, same options, inside `WidgetFrame`); the direct feed read and its env variable of section 25 were removed. Card headers are a soft tinted strip with an icon tile (`PortalCard`); Parish Life subsections carry small icons; Quick Access tiles have an icon tile and show five to a row on a wide screen. The Liturgical Season card sits beside the welcome and shows an Advent wreath (lit candles = week of Advent) or a season icon, all from the rule-based calendar. The "View Daily Reading" link under the widgets is removed. Announcements: the dashboard showed the same list twice (`Announcement/GetAnnouncements` and `Dashboard/GetDashboard` both call `IAnnouncementRepository.GetListAsync`, so the same procedure with the parish and user from the token); one Announcements section remains, with source, date and preview. No API, database record or page was removed.
