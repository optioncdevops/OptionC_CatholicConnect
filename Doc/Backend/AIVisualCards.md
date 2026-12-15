# Figure cards and bar charts of the portal chat

> **Scope:** how the Diocese and Parish chat draws, under a data answer, a card with the headline figures and bar charts of the numbers the answer used; where the figures come from, which tools have a card, what it leaves out and why, and how to test it. Built 2026-12-10 (the third of the "next steps" of `Doc/Backend/AIActions.md` section 8); the chart on request (section 5) was added the same day. The service notes are `.claude/architecture/AIAssistant/{backend,frontend,endpoints}.md`. The data answers themselves are in `Doc/Backend/AIDataAnswers.md`.

## 1. What the user sees

When the assistant answers from an overview, birthdays or events tool, a card is drawn under the answer (above the navigation card, if there is one):

- the **headline figures** as small tiles, two to a row (for example **Parishes**, **Pastors**, **Families In The Parishes**);
- for an overview, one or more **bar charts**: each bar is a row with the name and the number and a bar as long as the number is large next to the largest of that chart. The number is always written, so nothing is only in length or colour;
- a short note under a figure, such as the period (`2026-12-07 to 2026-12-13`).

A card has plain text only, in the language of the chat (English or Spanish, Title Case labels).

**Focused cards (2026-12-11).** `AIVisualBuilder.Build` and `BuildOverview` now take the user's question. When the question **names figures** ("how many parishes and pastors?", Spanish and plural forms included; `AIVisualFocus.FindFigures` matches the labels), the card holds only those figures and **no chart**. An overview, summary, chart or breakdown request (`AIVisualFocus.WantsFullCard`, for example "at a glance", "de un vistazo") or a question that names no figure gets the full card. The data rule of the prompt (`AIDataToolPrompt.DataRule`) also says "answer only the figures asked for", so the text and the card agree.

**Source, observations and follow-ups (2026-12-11).** Each card carries a `Source` line ("Diocese Dashboard", "Parish Dashboard", Birthdays, Events; Spanish "Tablero De La Diócesis") and, **only when it has 3 or more figures**, `Observations`: at most 3 short sentences the server writes from the figures (`AIVisualObservations`, no model). The answer also carries up to 3 **suggested follow-up questions** (`FollowUps`, from the fixed `AIFollowUpCatalog`: only for tools the role may read, never the question just asked). All three are stored with the answer in `ExtrasJson`, so a refresh keeps them. The frontend draws a Bar Chart / Table toggle, "Key Observations", a `Source:` footer, a Copy button and the follow-ups ("Suggested Follow-Up Questions" under the last assistant message): `.claude/architecture/AIAssistant/frontend.md`.

## 2. Where it comes from (nothing is written by the model)

The card is built by the server, with no model call and no tokens, from the header and rows of a **successful** data-tool run (`AIDataAnswerService.RunAsync` calls `AIVisualBuilder.Build(toolCode, run.Result, language)` after each run). The words the model wrote are never read. The closed registry is `AIVisualCatalog` (Application `Services/AIVisual`): a figure whose label is not in it is dropped, so free text from the database never reaches a card.

| Tool | Card |
|---|---|
| `GetDioceseOverview` | Title "Diocese Overview". Headline figures (the ones the role may read): Parishes, Pastors, Families In The Parishes, Members In The Parishes. Charts: **People** (Pastors, Staff, Religious Men, Religious Women, Seminarians) and **Organizations** (Parishes, Mission Parishes, Vicariates, Institutes, Ministry Bodies, Programs) |
| `GetParishOverview` | Title "Parish Overview". Headline figures: Families, Members, Councils, Associations. Chart **Groups** (Councils, Associations, Communities, Institutions) |
| `GetFamilyStatistics` | Title "Family Statistics" (added 2026-12-14). Headline figures: Active Families, Inactive Families, New Families This Year, New Families In The Last 30 Days. Charts **Families Now** (active, inactive) and **Changes This Year** (new, made inactive, transferred out, deleted) |
| `GetMemberStatistics` | Title "Member Statistics" (added 2026-12-14). Headline figures: Members, Active Members, Men, Women. Charts **By Gender** and **By Age** (children under 18, adults 18 to 64, seniors 65 and over). A question that names one figure ("How many women...?") shows only that figure |
| `GetBirthdays` (Diocese), `GetMemberBirthdays` (Parish) | Title "Birthdays". Figure **Birthdays** = the exact total of the header, with the period as the note; when some people are only counted (under 18 or an implausible date of birth, `WithheldCount` above 0) also **Named** and **Counted Only**. No card for 0 |
| `GetUpcomingEvents` | Title "Upcoming Events". Figure **Events** = the exact total of the header, with the period. No card for 0 |

Every other tool has no card. The 20 overview figures have an English and a Spanish wording in the catalog. Rules of the builder:

- A figure with no number, a negative number or a label that is not in the catalog is dropped; a headline figure the role may not read is simply not there.
- A chart needs at least 2 bars (`AIVisualLimits.MinBars`) and at least one above 0; its bars are sorted from largest to smallest.
- Birthdays and events use the **exact counts of the header**, not the rows (the rows may be fewer than the total because of the row limit).
- At most 2 cards per answer (`AIVisualLimits.MaxCards`): the last two successful runs that gave figures.

## 3. Rights and scope

The tool only runs for a role that holds the Read right on a page that shows the same data (`usp_DataTool_Rights`, `Doc/Backend/AIDataAnswers.md`), and the procedure counts only what that role may read. The card adds no read of its own: it shows numbers the answer already had. Portal, diocese, parish and user come only from the token.

## 4. When there is no card

The reply carries `visuals` (a list, empty when there is none). It is empty when the answer was refused or replaced by the rule engine, when an approval card was stored, or when a choice was offered. A failed or denied tool run gives none.

## 5. The chart on request

When the user's own message asks for a chart, the card of an events or birthdays answer also carries a **timeline chart**: how many events start, or birthdays fall, on each day of the period. Nothing is added for a user who did not ask: a card without a chart request is exactly the card of section 2. Added 2026-12-10, backend only (no endpoint, script, setting or frontend change).

**What the user sees.** A bar chart in the card, in date order: one bar per day for a period of up to 8 days (`AIVisualLimits.MaxDayBars`), or one bar per week for a longer one (blocks of 7 days from the period start, `AIVisualLimits.WeekDays`; the bar label is the first day of the block, in ISO form; the last block may be shorter). A day or week with none is a bar of 0. Titles: **Events By Day**, **Events By Week Starting**, **Birthdays By Day**, **Birthdays By Week Starting**; when some birthdays are only counted (`WithheldCount` above 0) the chart counts only the named ones and is titled **Named Birthdays By Day** or **Named Birthdays By Week Starting**. Spanish (a first draft): "Eventos Por Día", "Eventos Por Semana Desde", "Cumpleaños Por Día", "Cumpleaños Con Nombre Por Día" and so on.

**Rules.**

- **The server decides, the model is never asked.** `AIVisualRequest.WantsChart(text)` (Application `Services/AIVisual`) checks the **last user message** of the request (the model's words are never read) for a whole word from a closed list, case ignored, accents optional: chart(s), graph(s), diagram(s), visualize, visualise, visualization(s) in English; gráfico(s), gráfica(s), diagrama(s), visualiza, visualizar, visualízame, visualización in Spanish. It is a source-generated regex with a 250 ms time limit. No tokens are used.
- **Which tools.** `GetUpcomingEvents` (both portals), `GetBirthdays` (Diocese) and `GetMemberBirthdays` (Parish), through `AIVisualBuilder.BuildTimeline(toolCode, result, language)`. The chart counts the **rows** of the tool, not the header, which is why the rows-complete rule below exists. `AIDataAnswerService.RunAsync` adds it to the card the successful run already has, so a run with no card (no event or no birthday in the period) has no chart either.
- **The rows-complete rule.** The chart is built only when the rows are the whole answer: the rows dated inside the period equal the expected total (events: the header `TotalCount`; birthdays: `TotalCount` minus `WithheldCount`) **and** the number of rows equals it. Otherwise there is no chart (the row limit cut the list, or an event that began before the period is in it): never a wrong chart. A period of one day or with no dates gives none.
- **The note.** When a chart was requested, a tool run read data successfully, and no card has a chart at the final plain answer, one standard sentence is appended to the answer text: "I could not draw a chart for this answer." (Spanish: "No pude dibujar un gráfico para esta respuesta."). It covers a tool with no chart (mass schedule, staff, announcements and so on), rows that are not complete, and a one-day period. The **overview cards already carry bar charts**, so a chart request over an overview adds nothing and no note. When no data was read (a refusal, a failed or denied run, a question that needs no tool) there is no note.
- The cap of 2 cards per answer (section 2) and the rights (section 3) are unchanged: the chart counts rows the role may already read.

The frontend card draws every chart of a card in list order, so it needed no change.

## 6. Limits and known gaps

- **The fixed tools.** The cards of section 2 and, on request, the timeline of section 5 (events and birthdays, per day or week). No chart of any other tool (mass schedule, staff, announcements and so on), no aggregation of other rows (a list of people is not turned into a chart), no chart type chosen by the model (the model is never asked), no chart for incomplete rows, no other chart over time (a month, a year per month, by type or by parish), no chart library: the panel is narrow, and a labelled bar list reads better than a drawn chart.
- **Stored with the answer since 2026-12-11** (`ConversationMessage.ExtrasJson`, script 082, `AIChatExtras`, with the navigation card and the in-chat form): a page refresh or a reopened conversation shows the cards again. The figures are those of the moment the answer was given, not read again. Before that day they were not stored.
- No setting switches the cards off (they follow `AIChat:DataAnswersEnabled`: with data answers off there is no tool and so no card).
- The Spanish wording is a first draft for a native speaker to review.
- Not run in a browser and not run against a real provider answer.

## 7. Test

Added 2026-12-11 (Application.Tests 2,735 in all after the answer shaping): `AIVisualFocusTests`, `AIVisualBuilderFocusTests` (a named figure gives only its tiles and no chart; the full-card words and an unnamed figure give the full card), `AIFollowUpCatalogTests`, `AIChatServiceFollowUpTests`. Known gaps: the table view always shows the pager; not seen in a browser.

Application.Tests: `AIVisualBuilderTests` (the overview plans, partial rights, a group with all zeros left out, unknown or bad rows dropped, Spanish wording, the birthdays and events cards from the header, the period note, no card for an empty period, the catalog is consistent), `AIDataAnswerServiceVisualTests` (a card per successful run, the last two kept, none for a denied or failed run or a tool with no card), `AIVisualRequestTests` (the asking words in both languages, with and without accent; no request for null, empty or other text), `AIVisualTimelineTests` (events per day, events per week with the Spanish title, the birthdays title by who is counted, incomplete rows give none, a tool or period that does not apply gives none), `AIDataAnswerServiceChartTests` (a chart asked adds the timeline to the card; not asked adds no chart and no note; asked with incomplete rows adds the note; asked of an overview adds nothing; asked with no data read adds no note) and `AIChatServiceVisualTests` (the reply carries the card of an overview answer; none for a replaced or an ordinary answer). The rule that an approval card or a choice leaves `visuals` empty is in the code of `AIChatService` and has no test of its own. Application.Tests 2032 passed (2006 before the chart on request), API.Tests 593, 2625 in all, backend build 0 warnings and 0 errors, on 2026-12-10. Frontend: `npm run check` in `diocese` and `parish` (`AIChatVisualCard`, the two module copies are identical except `aiAssistantPrompts.ts`).
