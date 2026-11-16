# Phase 7 - API contract for the frontend (`parish-acutis`): Import Readings

Built and tested against the real API and the development database (`e2e-phase7.ps1`, 43 / 43 direct, 2026-11-12). Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. The envelope, the rights rules and the toast rule are those of phase 6 (`../phase-6-liturgy-calendar/API-CONTRACT.md`): the HTTP status equals `statusCode`, show `statusMessage` **unchanged** in the toast titled with the page title. The three actions are on the same controller as the readings, `LiturgyReading/{Action}`, and need the **Liturgy Calendar** right (menu feature 9): `GetTemplate` (GET) is open to Read Only, `ImportValidate` and `ImportCommit` (POST) need **Read/Write** (Read Only gets 403, no right 403, no token 401). Hide the Import Reading button when the menu entry has `accessRight` 2.

## The file

One Excel workbook (`.xlsx`), at most **2 MB** and **1,000 data rows**; the first worksheet holds the readings, any other worksheet is ignored. The template (`GetTemplate`) has the worksheet **Reading** with these headings in row 1 (a `*` marks a required column) and a second worksheet **Instructions**:

| Column | Heading | Required | Rule (server, authoritative) |
|---|---|---|---|
| A | `Date *` | yes | an Excel date cell, or text `yyyy-MM-dd`; year 1900 to 2100, a future date is allowed; one reading per date: a date repeated in the file or already used by a reading that is not deleted is refused |
| B | `Title *` | yes | at most 500 characters |
| C | `First Reading *` | yes | at most 20,000 characters |
| D | `Psalm` | no | at most 20,000; empty becomes `null` |
| E | `Second Reading` | no | same |
| F | `Alleluia *` | yes | at most 20,000 |
| G | `Gospel *` | yes | at most 20,000 |
| H | `Day Of Special` | no | at most 20,000; empty becomes `null` |
| I | `Notes` | no | same |

- The headings are compared ignoring case and the spaces around them (`day of special` and the legacy `Day of Special` are accepted); the order is fixed. A column after I is ignored.
- Texts are trimmed; **line breaks inside a cell are kept**; every Unicode character is kept. Blank rows (every cell empty) are skipped and not counted; every other row keeps its **worksheet row number** (the first data row is 2).
- Nothing is ever stored as a file; the API reads the upload in memory.

## Calls

### `GET LiturgyReading/GetTemplate`

200: the **file itself** (not the JSON envelope): `Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, `Content-Disposition: attachment; filename=LiturgyReadingTemplate.xlsx`, `X-Content-Type-Options: nosniff`. Fetch it as a blob (`responseType: 'blob'`) because the call needs the bearer token. 401, 403, 500 answer the JSON envelope.

### `POST LiturgyReading/ImportValidate` (multipart/form-data, field name `file`)

Checks the workbook and **saves nothing**. A workbook that can be read is answered **200** even when rows have errors; read the counts:

```json
{ "statusCode": 200, "statusMessage": "Data Validated With Errors.", "resultData": {
  "totalRows": 12, "validRows": 1, "errorRows": 11,
  "rows":   [ { "rowNumber": 2, "liturgyDate": null, "liturgyTitle": "E2E7 Err Row2", "isValid": false } ],
  "errors": [ { "rowNumber": 2, "column": "Date", "message": "Date Is Required." } ] } }
```

- `statusMessage` is **"Data Validated Successfully."** when `errorRows` is 0 (then `errors` is `[]`), otherwise **"Data Validated With Errors."**. Show it unchanged.
- `rows` has every data row in worksheet order: `liturgyDate` is `yyyy-MM-dd` or `null` (empty or not a date, a text that is not exactly that format), `liturgyTitle` is the trimmed title (`""` when empty), `isValid` is false when the row has at least one error. `totalRows = validRows + errorRows`.
- `errors` is ordered by row, then by column. `column` is `Date`, `Title`, `First Reading`, `Psalm`, `Second Reading`, `Alleluia`, `Gospel`, `Day Of Special` or `Notes`. At most **200** errors are listed: when there are more, the 201st entry is a closing note `{ "rowNumber": 0, "column": "", "message": "Only The First 200 Errors Are Listed." }` (`errorRows` still counts every row with an error). Show a row-0 entry as a note, not as a row.
- Row messages (Title Case, the add-form texts where they exist): "Date Is Required.", "Date Must Be A Valid Date In The Format yyyy-MM-dd.", "Date Must Be Between The Years 1900 And 2100.", "Date Is Already Used In Row {n} Of This File." (every later row of a repeated date names the first row), "A Reading Already Exists For This Date.", "Title Is Required.", "Title Must Be At Most 500 Characters.", "First Reading Is Required.", "First Reading Must Be At Most 20,000 Characters.", "Psalms Must Be At Most 20,000 Characters.", "Second Reading Must Be At Most 20,000 Characters.", "Alleluia Is Required.", "Alleluia Must Be At Most 20,000 Characters.", "Gospel Is Required.", "Gospel Must Be At Most 20,000 Characters.", "Day Of Special Must Be At Most 20,000 Characters.", "Notes Must Be At Most 20,000 Characters.".

**Problems with the file itself** answer no `resultData`; show `statusMessage`:

| Status | `statusMessage` | When |
|---|---|---|
| 400 | `"Invalid Request."` with `errors[0].message` = "File Is Required." / "File Is Empty." / "File Must Be At Most 2 MB." / "File Must Be An Excel Workbook (.xlsx)." | the upload validator (no `file` part, 0 bytes, over 2 MB, a name that does not end in `.xlsx`); show `errorMessage()` of the error list |
| 422 | "File Must Be An Excel Workbook (.xlsx)." | named `.xlsx` but not a zip package (no `PK` signature) |
| 422 | "File Is Not A Valid Excel Workbook." | a zip package that Excel cannot open |
| 422 | "Heading Of Column B Must Be Title *." | the first heading that is wrong (column letter and the expected text) |
| 422 | "The File Has No Data Rows." | headings only, or only blank rows (the downloaded template as it is gives this) |
| 422 | "The File Has More Than 1,000 Rows." | more than 1,000 data rows, or a worksheet too large to read (more than 5,000 rows used) |

The client check of the page (extension `.xlsx`, not empty, at most 2 MB) mirrors the 400 cases and runs before the post.

### `POST LiturgyReading/ImportCommit` (multipart/form-data, field name `file`)

Checks the file **again** (a previous validation is never trusted) and saves **all rows in one transaction, or none**. The creator is the signed-in user from the token; send nothing else (a `createdBy`, `userId` or `isDeleted` field is ignored).

- **201** `"Imported Successfully."`, `resultData` = `{ "importedRows": 3 }`. Refetch the calendar and the grid.
- **422** `"The File Has Errors. Nothing Was Saved."`, `resultData` = the same object as `ImportValidate` (`totalRows`, `validRows`, `errorRows`, `rows`, `errors`): not even the valid rows are saved. Also 422 when a date of the file already has a reading.
- **409** `"A Reading Already Exists For This Date."`: a date was taken by another request between the check and the save; nothing was saved (rare; show the message).
- The problems with the file itself of `ImportValidate` answer the same 400 / 422 here. 401, 403 (Read Only, no right), 500 as usual.

## Notes for the page

- Route `/import-reading` (title "Import Readings"), reached by the **Import Reading** button of `/liturgy-calendar` (Read/Write only; keep it hidden for Read Only). The legacy four steps: 1 Download Template (`GetTemplate`), 2 Upload Data (choose the file; check extension, size and emptiness on the client), 3 Validate Data (`ImportValidate`: show the counts and the rows with their errors; Next only when `errorRows` is 0), 4 Save Data (`ImportCommit`, then the toast with `statusMessage` and back to `/liturgy-calendar`). Use the shared `Stepper`, `FileUpload`, `DataTable` (client mode over `rows`; the list is at most 1,000 rows) and the shared notify (F-11).
- A 422 of `ImportCommit` carries the same data as a validation: show the errors the same way.
- The date of an Excel date cell and of a text date both arrive as `yyyy-MM-dd`; never convert through a `Date` with a time zone.
