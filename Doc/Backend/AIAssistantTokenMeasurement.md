# AI Assistant token measurement

How to measure the real token effect of the AI chat savings (FAQ answers, history compaction, concise answers, prompt cache) once a provider key exists, and how to estimate beforehand, with no key, whether the prompt cache can work at all. Two tools, no change to the product:

| Tool | Needs | Spends tokens |
|---|---|---|
| `Source/Tests/E2E/AIAssistant/token-savings/Measure-AITokens.ps1` (+ `cases.json`) | a running gateway and AI Assistant API, a real provider key, a portal user token, optionally an Acutis staff token | **yes, real ones** |
| `scripts/ai-knowledge/Measure-AIPromptSize.ps1` | the repository only (it runs the knowledge extractor in dry-run) | no, no key, no network, no database |
| `Source/Tests/E2E/AIAssistant/token-savings/Test-MeasureAITokens.ps1` | nothing (a fake local gateway plays the chat) | no |

## Prerequisites for a real run

1. **A real provider key stored through the staff UI for a test account** (Acutis portal, AI Customers (the Keys table, Add Key) and AI Keys pages), the account and its user enabled, a token limit set on its key if the limit is to be tested (a key with no limit never blocks; there are no model prices and no cost column). Use a test diocese or parish, not a customer.
2. **A portal user token**: sign in as a user of that account on the Diocese or Parish API through the gateway and keep the token in the environment of your shell only (never in a file):

```powershell
$password = Read-Host 'Password' -AsSecureString
$plain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($password))
$answer = Invoke-RestMethod -Method Post -Uri http://localhost:5080/diocese/api/v1/Authentication/SignIn -ContentType 'application/json' -Body (@{ email = '<user e-mail>'; password = $plain } | ConvertTo-Json)
$env:CC_AI_USER_TOKEN = $answer.resultData.token        # Parish: /parish/api/v1/Authentication/SignIn
```

3. **A staff token (optional but needed for the token figures)**: the same call on `/parish-acutis/api/v1/Authentication/SignIn` with an Acutis staff user that has a right on the AI Usage page, into `$env:CC_AI_STAFF_TOKEN`. Without it only the client-side figures (calls, FAQ share, timings) are printed.
4. The gateway (`http://localhost:5080`) and the AI Assistant API are running, the AI database scripts are applied (the savings columns come from the baseline scripts 006 and 016; old scripts 029 and 036).

A token that expires during a long run shows as a failed first call (401): sign in again.

## Safety

- It **spends real tokens** and **writes real chat and usage rows** for the test account. The default is a dry run: nothing is sent unless you pass `-Run`.
- It refuses (exit 2) any gateway that is not `localhost`, `127.0.0.1` or `::1`, also in a dry run, unless `-AllowNonLocal` is given on purpose.
- The tokens are read from the environment, are never printed or written to the result file, and the reply texts are not printed or stored (only their length). `-OutFile` must be outside the repository.
- It never creates FAQ entries. The chat limits apply (about 20 sends a minute per user, a per-day message limit): the script keeps at most 18 sends in any 60 seconds, waits and retries on a 429, and stops at once when the first call fails.

## Commands

```powershell
# 1. dry run (default): what would be sent, no network
powershell -NoProfile -File Source\Tests\E2E\AIAssistant\token-savings\Measure-AITokens.ps1 -Portal Diocese

# 2. a real run: 2 rounds of the 15 sample questions, results in a file outside the repository
powershell -NoProfile -File Source\Tests\E2E\AIAssistant\token-savings\Measure-AITokens.ps1 -Portal Diocese -Run -Rounds 2 -OutFile D:\ai-runs\baseline.json
```

**The FAQ experiment (two runs, the FAQ is staff work in between).**
0. Switch `FaqAutoLearnEnabled` off on the AI Settings page for the whole experiment (since 2026-12-11 the service makes and activates a FAQ entry by itself from a question asked `FaqAutoLearnMinAsks` (3) times, so repeated runs of the sample set would create entries between your two runs), and switch it on again afterwards.
1. Make sure there is no FAQ entry for these questions. Run `-Run -Rounds 1` and keep the table (baseline: every answer comes from the model).
2. In the Acutis portal open the Top Questions page, promote the questions of the sample set that the statistics list (promote them to FAQ answers).
3. Run again with the same options. The FAQ share rises, the weighted tokens fall and "tokens saved by the FAQ" shows the estimate per answer. The repeats of `cases.json` are an exact repeat, case or punctuation variants and a paraphrase: the matcher normalizes case, punctuation and accents and compares word sets, so a paraphrase hits only when its word set is similar enough (the threshold is `AIChat:FaqSimilarityThreshold`).

**The cache experiment (one run, two rounds within 5 minutes).** The provider cache lives about 5 minutes, and the default is two rounds back to back: round 1 writes the stable prefix (cache write tokens), round 2 reads it (cache read tokens, a higher hit ratio, fewer weighted tokens per model call). Use an empty FAQ so round 2 still reaches the model. If cache read stays 0, run the offline estimator below: the stable prefix of the page is probably under the minimum, or the model has no cache.

**Concise answers and history compaction** show in the average output and input tokens. Compare two runs with the setting on and off (`AIChat:ConciseAnswers`), never the rounds of one run. The two follow-up cases of the set (`c04`, `c10`) continue a conversation, so the average input of a follow-up reflects the compacted history.

## Reading the table

| Line | Meaning |
|---|---|
| calls answered / failed | HTTP 200 answers and calls that failed (the run exits 1 when any failed) |
| model answers / FAQ answers / blocked / refused | from the reply fields `isFromFaq`, `isBlocked`, `isRefused` |
| FAQ share | FAQ answers divided by calls answered |
| usage rows | the rows of the usage list inside the run window (matched by their UTC time, plus or minus 5 seconds); it should equal the calls answered, otherwise other traffic was in the window (pass `-AccountId`) or a refused message wrote no row |
| average input / output tokens | per successful model call; input is the uncached input only |
| cache read / write, hit ratio | `read / (input + read + write)`, the same formula as the report |
| total weighted tokens | the counted unit of the usage report and the key token limits (input, output, cache write and cache read each weighted by the token weights) |
| tokens saved by the FAQ | the reported `SavedTokens`: an estimate (`AIChat:FaqEstimatedTokensPerAnswer` per answer), not a measurement |
| estimated cost | **always "n/a" since 2026-12-09**: model prices were removed (script 056), the usage rows carry no cost, and the script still prints the line (it sums a `cost` field that the API no longer returns; the script was not changed) |
| per round | the same figures per round; round 2 differs from round 1 only through the cache or an FAQ entry that exists |

## The offline estimator (no key)

```powershell
powershell -NoProfile -File scripts\ai-knowledge\Measure-AIPromptSize.ps1                       # both portals, minimum 1024
powershell -NoProfile -File scripts\ai-knowledge\Measure-AIPromptSize.ps1 -Portal Parish -CacheMinPrefixTokens 2048
```

It rebuilds the three stable blocks of the system prompt without a provider: the instructions and the concise-answer line (read from `AIChatPrompt.cs`), the rules pack and legend (the seeded locked rules of script 008 and the legend of 018; old script 018) and each page pack (the extractor, `Build-AIKnowledge.ps1 -DryRun -PackReport`, which renders the packs like `usp_Knowledge_RenderPacks`). It prints per portal the pack size distribution, the stable prefix per page, how many pages are **below `CacheMinPrefixTokens`** (those pages are sent uncached) and the 10 largest and smallest pages. The estimate is characters divided by 4 per block, the same as `AIPromptSizeEstimator`; the provider counts real tokens and has its own minimum per model, and staff rules or staff edits of a pack are not known offline. It takes about 25 seconds. It does not include the actions block (placed before the page block and inside the cached start when actions are offered, 2026-12-10, and since 2026-12-11 only while a change is asked; with the 15 actions it was about 580 to 1,870 tokens; **with the 36 actions of 2026-12-11 a role that holds every right gets about 12.9k characters on the Diocese portal (about 3,200 tokens) and about 10.9k on the Parish portal (about 2,700 tokens)**, a role with fewer rights gets less), the data tools block (about 430 to 470, after the page block) or the rules 9 to 12 added to the first block, so a chat with those on carries about 1,000 more tokens in its stable start than this estimate shows.

## What to record in the owner's notes

The date, the commit, the portal, the model, the settings (`ConciseAnswers`, `ConciseWordLimit`, `CacheMinPrefixTokens`, `FaqSimilarityThreshold`, `FaqAutoLearnEnabled`), the number of FAQ entries at the time, and for each run the rounds table (calls, FAQ share, average input and output tokens, cache read and write, hit ratio, weighted tokens, saved tokens, cost). Keep the result file outside the repository and write the comparison (before and after promoting the FAQ, concise on and off, cache on and off) as numbers with the run each came from. The offline estimator output goes in the same notes with the extractor build it was made from.

## Tests

`Source/Tests/E2E/AIAssistant/token-savings/Test-MeasureAITokens.ps1` (65 checks, no Pester): the dry run, every parameter refusal, the token never printed, a full run against a fake local gateway with invented numbers (a test of the script, not a measurement), the 503 and unreachable-gateway failures (exit 1), and the offline estimator on the committed snapshots. The xUnit tests of the chat are in `Source/Backend/tests/` and do not run this tool.
