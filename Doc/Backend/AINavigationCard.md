# The navigation card of the portal chat

> **Scope:** how the Diocese and Parish chat shows, under an answer, a card with the menu path to the pages the answer names and buttons that open them; where its content comes from, which pages it leaves out and why, and how to test it. Built 2026-12-10 (the first of the "next steps" of `Doc/Backend/AIActions.md` section 8). The service notes are `.claude/architecture/AIAssistant/{backend,frontend,endpoints}.md`.

## 1. What the user sees

When an answer names pages of the portal (for example "Open `/commissions`, then use `/add-commission`"), a card titled **Open In The Portal** is drawn under the answer:

- the **menu path**, from the menu group to the page (`Group Ministries → Commissions`), in the language of the chat;
- a button **Open {Page}** that opens the page inside the app (no message is sent, no model is called, the chat panel stays open);
- the **add buttons** of that page (for example **Add Commission**) when the user's role may add there.

At most three pages are shown. The step-by-step text is still the answer's own; the card is the part the user clicks.

**List page by default, add pages only on a change request (2026-12-11).** `IAINavigationService.BuildForRoutesAsync` and `BuildAsync` take `includeAddPages` (default false). The card links the **list page** of a topic; the add pages and the add buttons appear only when the user's message, or one of the last two user messages, asks for a change (`AIAccessNotice.AsksForChange`). The how-to answer (`Doc/Backend/AIActions.md` section 3C2) and the page finder pass the flag for an Add question.

## 2. Where it comes from (nothing is written by the model)

| Part | Source |
|---|---|
| Which pages | the routes the **reply text** names (`AIChatRuleEngine.FindRoutes`, the same reading the rule CATALOG_ONLY uses) **and, since 2026-12-11, the page of every data tool that ran successfully** (`AIDataToolCatalog.GetPageRoutes`: for example the Parish announcements tool adds `/announcements`, the overviews add `/`; `IAINavigationService.BuildForRoutesAsync` builds the card for the routes; `Doc/Backend/AIDataAnswers.md` section 2, step 8), each checked against the **Published knowledge catalog** of the portal of the token; a route that is not a Published page is dropped |
| Titles, menu path, routes | the catalog (`AIAssistant.KnowledgePage`: title English and Spanish, parent chain, route); the catalog is built from the portal's own menu and routes |
| Rights | the menu feature of the page (its own, else the nearest parent's): **Read** for a menu page (`usp_DataTool_Rights`), **Read/Write** for an add page and for the add buttons (`usp_Action_Rights`), both read fresh for the user's role. A role that may not open a page gets no button for it |
| Scope | portal, diocese, parish, user and role come only from the token (`UserContextData`) |

The data read is one statement, `QueryText.AIChatNavigationPages`: the pages of the routes, their parents up to four levels and their `/add-` child pages. No new table, procedure or script.

## 3. What it leaves out on purpose

- **A page whose right cannot be known** (no menu feature anywhere in its chain): not shown (fail closed).
- **An edit or detail page**: it needs a record chosen on its list, so a link would open an empty form. The card shows the **menu page it belongs to** instead.
- **A page the role may not open, an add page without the Write right**: not shown. The access notice (`AIActions.md` section 3B) already tells the user when they ask to add something they may not.
- **A refusal, the access notice, an approval card**: never get a card.
- **A route that is not a plain path** (an address, `//host`, a query): not drawn by the page (`isPortalRoute`).

## 4. Limits and known gaps

- The card is built when the answer is sent (before the answer is stored) and, since 2026-12-11, **stored with the answer** (`ConversationMessage.ExtrasJson`, script 082, `AIChatExtras`; `Doc/Backend/AIActions.md` section 3C): a page refresh or a reopened conversation shows it again. The routes were checked against the role's rights when the card was built; a role change after that is not re-read, the portal still refuses what the role may not open.
- It depends on the answer naming a route. The prompt already tells the model to name pages "by their route from the page help"; an answer that names a page only in words gets no card.
- **No setting switches it off** (the AI Settings page is unchanged). It reads only, and a failure gives no card.
- Not run in a browser and not run against a real provider answer.
- Pages whose route needs the portal's own state (not an add page) are never linked; whether every `/add-` page opens with no state was inferred from the catalog names, not checked page by page.

## 5. Test

`AINavigationBuilderTests` (the card from rows: path, add button only with Write, Spanish titles, edit page shown as its menu page, unknown right left out, one page and its add page as one, at most three), `AINavigationServiceTests` (nothing read for no route or an incomplete token, scope from the token, Write read only with an add page, failures give no card; the finder: `FindPagesAsync`, the cache, the Read right still decides), `AIChatServiceNavigationTests` (model and FAQ answers carry it, the access notice never does); for the finder (section 6) `AIPageFinderTests`, `AIChatServicePageFinderTests` and `AIChatFinderQueryTextTests` (`AIPageFinderTests` also covers the report questions of 2026-12-12); for the prefilled page (section 5a) `AIPagePrefillTests` and `AIChatServicePrefillTests`. The SQL statement was run on the local scratch database `aiactions_scratch` inside a rolled-back transaction (page, menu group, add page, edit page, unknown route). Frontend: `npm run check` in `diocese` and `parish` (`AIChatNavigationCard`, the two module copies are identical).

## 5a. A page with prefilled values (added 2026-12-12)

A page of the card may carry `Prefill` (`AINavigationPrefillResult`: the record name, the values by form field name and the required fields still empty). Only the pasted-table answer sets it (`Doc/Backend/AIActions.md` section 3C3): one page per record, all with the route `/add-parish`. The Diocese card then reads "Open Add Parish: {name}" with a line "Not filled yet: ..." and opens the page with `state: { aiPrefill: values }`; the card is stored with the answer (`ExtrasJson`) like any card. The Parish portal has no Add Parish and no prefill. The right to add is the same as for any card with add pages (Read/Write, judged by `BuildForRoutesAsync`).

## 6. The page finder (added 2026-12-11): "find me the Pastor Transfer page"

**Why.** The model only receives the help of the page the user stands on, so it could not name another page, and rule (12) of the prompt made it refuse even a link to a transfer page. The finder answers such a request from the Published knowledge catalog, which knows every page, with **no model call, no tokens, no key and no usage row**. The card it shows is the card of section 1.

**When it runs.** In `AIChatService.SendAIChatMessageAsync`, after the access notice and the zero-token in-chat form (`Doc/Backend/AIActions.md` section 3C) and **before the FAQ lookup**. `AIPageFinder.IsFindRequest` must say yes:

- a locate word (find, open, go, take me, where, show, link ...; Spanish buscar, abrir, donde, llevame, enlace ...) **and** a page word (page, screen, menu, link, route; Spanish pagina, pantalla, enlace, ruta), **or** a "where is ..." question ("where is the transfer", "donde esta el calendario");
- **or (2026-12-12) a report action word and a report word:** `AIPageFinder.ReportActionWords` (open, run, print, generate, export, download, find, go, access ...; Spanish abrir, imprimir, ejecutar, generar, exportar, descargar ...) with `AIPageFinder.ReportWords` (report, informe, reporte ...), so "How do I open the Parish Details report?" and "How do I print the Pastor Transfer report?" get the card of the report page (the Diocese "Parish Details" report is `/reports/directory`, page code `reports-directory`) with no model call. The report action words that are not locate words (run, print, generate, export, download ...) are OPTIONAL search terms: a page need not hold them, but a title that does ("Custom Report Print") ranks higher and is found; "report" is a required term, because it is a word of the report titles. `AIPageFinderCatalogTests` asks for every page of both snapshots by its own title and requires it on the card (a title with a change word, such as Post or Bulk Edit Families, is a change request, not a find request). A fallback on "soft" words was tried and removed (too noisy);
- at most 12 words;
- **no change word** (`AIAccessNotice.AsksForChange`: add, create, edit, update, delete ...). A change word switches the finder off: the message goes on to the access notice, the form, the FAQ and the model as before, so "show me the announcements", "how many parishes" and "add a new announcement" are not find requests.

**Ranking** (`AIPageFinder.ExtractTerms` and `Rank`, pure functions; the text is compared lower case, accents removed, singular and plural forms treated as the same word):

- the search terms are the words of the message without stop, locate and page words, at most 5, in the order of the message;
- a page qualifies when it is available and **every term** is a word of its English or Spanish title, its route (`/reports/pastor-transfer`) or its parent's title, with **at least one term in a title**;
- order: the most terms in one title, a title that is exactly the terms, the fewest other words in the title, the shorter route, then the route text (the same order every time);
- **at most 3 pages**; a page past the third is not offered;
- **unavailable pages are left out:** a page whose English purpose text says it is not available (`AINavigationLimits.UnavailableMarks`: "not available in the portal yet", "not built yet", "no screen of its own"; the words come from the knowledge extractor, `scripts/ai-knowledge`, and the two must be changed together).

**Rights.** The ranked routes go through the same `BuildForRoutesAsync` as section 2, so the user's role still decides: a page it may not open gets no button and a card with no page is not shown. Opening a page is not doing what the page does (the user works on the page and the portal checks the rights again), so a page about a restricted activity is found like any other; rule (12) of the prompt carries a clause saying the same (naming a page or giving its link is always allowed).

**Cache.** The pages of the Published catalog of one portal are read once (`QueryText.AIChatFinderPages`) and kept in memory **10 minutes**, under a key of portal and Published version number (`QueryText.AIChatPublishedVersion`, read each time: one row), so a new publication is used at once. No table, procedure or script.

**Answer.** A fixed text, English or Spanish ("one page" or "several pages" wording), and the navigation card, both stored with the message like any answer (`ExtrasJson`). No card (nothing found, or the role may open none) or a failure (logged as a warning) lets the message go on to the FAQ and the model.

**Known gaps.** A find request that also holds a change word goes to the model; a message of more than 12 words is not a find request; never run in a browser, against the shared database or a real provider; the plan of the two statements was not measured at volume (about 250 pages per portal).
