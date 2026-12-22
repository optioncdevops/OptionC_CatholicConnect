# Input rules: phone, city, website and HTML in plain text

Shared checks of a typed value, applied in the Diocese portal (owner decision 2026-12-22: the Diocese API and the Diocese app only; the shared DPCommon validators and the other services are unchanged). A tester found that the Diocese Profile accepted a fax of `1`, a mobile of `(000) 000-0000`, a city of `12345 @#$`, a website of `http://x` and HTML tags in a name; the same rules now hold in every Diocese form.

## The Diocese Name field (2026-12-22, owner request)

The Diocese Name on the Diocese Profile accepts only what a city accepts: it must start with a letter and hold only letters (accented too), spaces, `.`, `'` and `-` (`IsNameText` / `isNameText`, message "Diocese name must start with a letter and contain only letters, spaces, periods, apostrophes and hyphens."). `Diocese #1`, `Name & Sons`, `Name (Annex)` and any HTML tag are refused, so the name needs no separate HTML check. The same name rule also covers the person names of Religious Orders (first, middle, last; form only, the server is shared DPCommon code), Staff Directory (first, middle, last; form and API) and the Seminary administrator (first, last; form only). The Religious Orders, Staff and Seminary forms validate while typing (`mode: onChange`), like the Diocese Profile. The Ministries names (Council, Commission, Association, Community, Program) use it too, form and API (those forms also validate while typing). The Seminary name, Parish, Cluster, Deanery and the other name fields keep the HTML-tag rule only (they may hold digits or `&`, for example "Seminary 1"); extend `MustBeNameText` / `isNameText` to them if the owner asks.

## Id and code fields (2026-12-22, owner request)

A typed Id or Code (`IsCodeText` / `isCodeText`) starts with a letter or a digit and holds only letters, digits, `.`, `_` and `-`, no space: `CL-001`, `test-1` and `DN_12.A` pass; `<br>`, `DN 12`, `DN@1` and `DN#1` are refused. It applies to Cluster Id, Parish Id, Deanery Id, Institute Id, Staff Id and Institution Code on the forms, and, on the API, to the Cluster, Parish, Deanery, Institute and Staff ids (`MustBeCodeText`, `DioceseMessages.CodeTextInvalid`). The Institution code is validated in shared DPCommon code (not changed), so only its form checks it. The id is typed on Add only (it is read-only on Edit), so a stored id that does not fit, for example a saved `<br>`, stays until it is corrected in the database.

## The four checks

| Check | Passes | Refuses |
|---|---|---|
| Phone, mobile, landline, fax (`IsUsPhoneNumber`) | Ten digits of the North American numbering plan, a leading country code 1 allowed: `(415) 555-2671`, `+1 415-555-2671` | `(000) 000-0000`, `(123) 456-7890` (area code or exchange starting with 0 or 1), service codes N11 (`(911)`, `555-911x`), wrong length, letters, other country codes |
| City (`IsCityName`) | Starts with a letter; letters (accents too), spaces, `.`, `'`, `-`: `St. Louis`, `O'Fallon`, `Winston-Salem` | `12345 @#$`, `Paris 2`, a name that starts with `-` or `.` |
| Website (`IsWebsiteAddress`) | `http://` or `https://` and a domain with a letter-only top-level domain, optional port and path | `http://x`, `https://localhost`, `www.example.org`, `javascript:` |
| HTML in plain text (`ContainsHtmlTag`) | Any text, `5 < 6` included | A `<` followed by a letter, `/`, `!` or `?` (a tag, comment or declaration) |

An empty value passes every check: the required rule of the field decides whether it may be empty. Fax follows the landline rule exactly. The zip code keeps its format (`12345` or `12345-6789`, no comparison with the state) and now refuses a zip that cannot exist: five zeros or a ZIP+4 add-on of four zeros (`00000`, `00000-0000`, `45202-0000`; `IsPossibleZipCode` / `isPossibleZipCode`, message "Enter A Valid Zip Code, For Example 45202.", on every Diocese-section form with a zip code and on the Diocese, Parish, Priest and Staff API validators). Rich-text fields are not checked: they are sanitised on the server (`ConversionHelper.ToSafeRichText`).

## Where the code is

| Side | File | Used as |
|---|---|---|
| Backend checks | `CatholicConnect.Diocese.API/Validators/Common/InputRules.cs` (Diocese API only, owner decision) | `InputRules.IsUsPhoneNumber(...)` etc.; tests `CatholicConnect.Diocese.API.Tests/Validators/Common/InputRulesTests.cs` |
| Backend validator rules | `CatholicConnect.Diocese.API/Validators/Common/InputRuleExtensions.cs` | `.MustBeUsPhoneNumber(msg)`, `.MustBeCityName(msg)`, `.MustBeWebsiteAddress(msg)`, `.MustNotContainHtml(msg)` on a FluentValidation rule; tests `CatholicConnect.Diocese.API.Tests/Validators/Common/InputRuleExtensionsTests.cs` |
| Backend messages | `DioceseMessages.PhoneNumberImpossible`, `CityNameInvalid`, `WebsiteAddressInvalid`, `HtmlTagNotAllowed` | Each holds `{PropertyName}`, which FluentValidation fills with the field name ("Mailing City Must Start With A Letter ...") |
| Frontend checks | `src/app/utilities/textRules.ts` | `isUsPhoneNumber`, `isCityName`, `isWebsiteAddress`, `containsHtmlTag`; in the `diocese` app only (owner decision: Diocese portal only, a deliberate deviation from rule F-15) |

The two sides are written to give the same answer; change both together. The server stays authoritative: the form is a preview.

## Where a Diocese validator uses them

Scope (owner decision 2026-12-22): only the modules of the **Diocese section of the sidebar** (Diocese Profile, Deanery, Parish, Cluster, Religious Congregations, Institutions, Directory, Seminaries, Ministries, and Institutes of the Church Profile menu). The Communication, Administration and Reports sections, the user Profile page and the AI assistant keep their old rules.

- **API:** the validators in `CatholicConnect.Diocese.API/Validators/` of Diocese, Parish, Vicariate, Cluster, Institute, Priest, Staff, Activity, AssociationProcess, Meeting, Ministry and Program, each with tests in `CatholicConnect.Diocese.API.Tests/Validators/`. Where a landline has a country calling code, +1 or no code uses the shared rule and another code keeps its international 4 to 14 digit rule.
- **Frontend:** the `validators/*.validator.ts` of the Diocese app modules `diocese/*` (diocese, parishes, vicariates, clusters, institutions, institutes, congregations), `directory/*` (priests, staff, religious-people), `seminaries` and `ministries/ministries`.

## Not covered (known limits)

- The shared DPCommon validators (religious people, congregation records, owner seminary) and the other services (Parish, Congregation, Seminary, Event, Donor, Job Portal, Parish Acutis) keep their old rules, so a Diocese form that saves through them is stricter than the server for those records.
- The import services (`ParishImportService`, `StaffImportService`, `VicariateImportService`) check an uploaded row with their own patterns and are unchanged: tightening them breaks their tests, whose sample number `(555) 111-2222` has an exchange starting with 1.
- A phone with a country code other than +1 is not accepted by the shared rule; where a form offers a country code, the form uses its own international rule.
