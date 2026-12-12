# AI Default FAQ

The AI chat answers a repeated question from the FAQ store before it calls the model, with **zero model tokens** (`.claude/architecture/AIAssistant/backend.md`, "FAQ answer store"). Staff write entries on the AI FAQ page and the automatic FAQ job learns more; this script (`scripts/ai-knowledge/Build-AIDefaultFaq.ps1`, 2026-12-11) adds a **default FAQ on every page** of the Diocese and Parish portals, built from the **Published knowledge catalog**, never from the model.

## What is generated

For every available page (Kind 1, with a route) of the Published version of a portal, in English and, where the Spanish title and Spanish purpose exist, in Spanish, up to three entries. Each entry is **scoped to the route of the page** (`RoutePath` = the page), so it answers only a user who is standing on that page. That user already has the right to see the page (the portal menu and the page guard decide that), so the answer reveals nothing the page does not show; an entry of the page wins over any entry of every page. The buttons named in an answer are the ones the page has, whatever the user's write right.

| Entry | Question (phrases) | Answer |
|---|---|---|
| 1 Purpose | "What is this page for?" (what is this page, what can I do here, what does this page do, explain this page, and Spanish equivalents) | the curated purpose sentence, `Menu: ...` (the sidebar path; for a sub-page "It is not in the menu. Open it from X with the Y button"), and `Main buttons:` (labels only, up to four, each with the page it opens; Back, Cancel, Close, Save and Confirm are left out) |
| 2 How | "How do I get to this page?" (where is this page, how do I open this page, how do I find this page) | the menu path, or for a sub-page "Open it from **X** (its menu path) with the **Y** button" (up to two openers, "row action" and "click on a row" as the pack says, "Choose a record in the list first." when the page needs one), or "It belongs to **X**" |
| 3 Fields | "What do I need to fill in?" (which fields are required, what fields do I fill in) | the required fields with a type hint and the maximum length from the `F|` lines, then the fields required in some cases, then the optional ones by name. Only for add and edit pages (`/add-...`, `/edit-...`) and for a page that is only a form with required fields (no `Table:` or `Columns:` segment). A list page is skipped on purpose: its `F|` lines belong to dialogs and would mislead |

Answers are plain sentences of about 600 characters at most, `**` only around page and button labels, no route text (the screen would refuse a route that is not in the catalog), no numbers that are data. A digit budget applies: the service refuses an answer with seven or more digits, so a field limit is written only while the answer stays under that (the other fields are named without a limit). Spanish answers keep the on-screen labels in English, because the portal screens are English only (the pack says the same).

A page whose purpose says "not available in the portal yet", "not built yet" or "no screen of its own" gets nothing.

## Safety

The service re-screens an answer when it serves it (`AIFaqScreeningService`), refuses an entry of another language than the chat, and the chat never looks up a message that looks personal. The generator must not create what the service would refuse, so it applies a port of the same checks before it plans an entry: an e-mail address, seven or more digits in the text, a secret or a card or social security number; the name of **any** organization (`dbo.Diocese`, `dbo.Parish`, `dbo.Congregation`, `dbo.CongregationProvince`, `Seminary.Seminary`, not deleted, four characters or more, whole words, `QueryText.AIChatAllTenantNames`, normalized like `AIFaqTenantNames`); and the `AIChatRuleEngine.ScreenReply` rules (secrets, organization ids, restricted data, permanent delete, "the rules are" leaks, "I have created ..." claims, a granted right, a restricted activity offered in the first person, a route that is not in the Published catalog, a web address or link). The regular expressions are copies of the ones in `AIChatRuleEngine.cs` and `AIRestrictedActivity.cs`. The questions and phrases get the personal data and organization-name screen too. A refused entry is counted with its reason in the dry run; the dry run is where you see it. No user or customer name is ever written.

Not replicated: the screening is a port, not the C# code, so a change to the engine is not followed automatically (re-copy the patterns); the Unicode handling covers the Basic Multilingual Plane the portal texts use; the `AIChat:AllowedReplyHosts` setting (empty by default) is taken as no host allowed; `AIChat:FaqEnabled`, the per-user daily limit and the language of the chat are runtime and stay with the service. Rows of `AIAssistant.GuardrailRule` are prompt text for the model and are not read by the FAQ screening.

## Idempotence and markers

- A script-made entry has `CreatedBy = -1` and every later write of the script has `UpdatedBy = -1` (0 is the automatic FAQ job, a positive number a staff user). The entries are made through `usp_Faq_Manage` ActionId 1 (add as Draft, with the Published version number) and ActionId 6 (set Active), the same data path as the staff screen.
- A row is changed only when `CreatedBy = -1` **and** `UpdatedBy` is NULL or -1. An entry of the same question made by anyone else, an entry edited by staff, and an entry retired by staff are listed as skipped and never touched.
- Re-running: an entry whose answer, phrase keys and knowledge version are the same is unchanged; a different answer or phrase set is an update (ActionId 2); the same content on an older Published version is a restamp (ActionId 2 again) so the staff list does not flag the whole default FAQ "Needs Review" after every publish; a Draft left by an interrupted run is activated.
- A page that left the Published knowledge (or whose answer no longer passes the screen) has its script-made entries **retired** (ActionId 6, Status 4); nothing is deleted. If the page returns, an entry that the script itself retired is updated and activated again.

## How to run

```powershell
# a dry run (the default): only SELECTs. -AllowNonScratch is needed for any database whose name does not end in _scratch.
$env:SQLCMDPASSWORD = '<password>'     # only the environment variable; never a parameter, never printed
powershell -NoProfile -File scripts\ai-knowledge\Build-AIDefaultFaq.ps1 -Portal Both -DryRun -Server <server> -Database <database> -SqlUser <login> -AllowNonScratch

# apply on a scratch database (Windows sign-in)
powershell -NoProfile -File scripts\ai-knowledge\Build-AIDefaultFaq.ps1 -Portal Both -Apply -Server .\SQLEXPRESS -Database aiassistant_scratch

# offline checks of the text rules (no database)
powershell -NoProfile -File scripts\ai-knowledge\Build-AIDefaultFaq.ps1 -SelfTest
```

The dry run prints, per portal and language, the pages considered and skipped, the entries by kind with skip reasons, the plan (create, update, restamp, reactivate, activate, retire, unchanged, skip), five sample entries and the longest answer, and writes the same text to `-SummaryPath` (default: the temp folder; outside the repository). `-ExportPath` also writes every desired entry as JSON for review. The database needs the FAQ scripts 029 and 031 and a Published knowledge version (publish the Draft on the AI Knowledge page, or in a scratch database through `usp_Knowledge_Manage` ActionId 8). A portal with no Published version is skipped.

## When to run it again

After every publish of the Diocese or Parish knowledge (a changed purpose, menu path, button or field changes the answers): run the dry run, read the plan, then `-Apply`. The AI knowledge catalog procedure of `AIKnowledgeExtractor.md` ("Keeping the catalog current") ends with this step.

## How to retire the default FAQ

Staff can retire any entry on the AI FAQ page (a retired entry is never touched again by the script, and the automatic job does not learn it again). To retire everything the script made, set the status of the rows with `CreatedBy = -1` and `UpdatedBy` NULL or -1 to Retired through `usp_Faq_Manage` ActionId 6; there is no delete. Removing the whole feature for a portal is done by retiring, not by `DELETE`.

## Known limits

- An answer is a snapshot of the Published catalog; the `Menu:` path and the buttons are the ones of that version.
- A page whose text names an organization (for example a sacrament title that is also the name of a parish) is skipped by the organization-name rule and falls through to the model, exactly as the service would do.
- The Spanish text uses the curated Spanish titles and purposes; a page with no Spanish purpose has English entries only.
