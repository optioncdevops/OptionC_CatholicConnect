# E. Scholarship area (legacy OptionCSIS Diocese Portal)

Read-only discovery of `Areas/Scholarship` in `OptionC.DiocesePortal` (ASP.NET Core 2.2 MVC) and the `optionccom` objects it uses. Discovery date: 2026-11-18. Row counts only; no row values were read.

Sources read:

- `Areas/Scholarship/Controllers/ScholarshipController.cs` (1,369 lines, 31 public methods)
- `Areas/Scholarship/Data/ScholarshipRepository.cs` (`IscholarshipRepository`, 18 methods)
- `Areas/Scholarship/Models/*.cs`, plus `Models/SchoalshipDpChanges.txt`: notes on a database change that create `Diocese.SIS_scholarship_*` copies of 4 procedures. These copies are not in the database; the `DioceseNew.*` copies are the ones in use.
- Views: `StudentList`, `StudentDetails`, `DonorList`, `DonorDetails`, `FileList`, `ScholarshipUpload`, `ManualUpdate`, `EnrollmentVerificationExport` (empty), `ScholarshipList` (empty), the shared partials `_SelectScholarshipMenuPartial` and `_SelectScholarshipMenuDatePartial`
- JavaScript: `wwwroot/js/Scholarship/scholarship-upload.js`, `scholarship_validation.js`, `ManualUpdate.js` (fully commented out, and its `<script>` tag is commented out too), `wwwroot/js/plugins/jquery_validation/Scholarship/Scholarship.js`, and the inline scripts in each view
- `Models/CloudFileStorage.cs` (Azure Blob helper), `OptionCSIS.Framework/CommonURLRouting.cs` (`ScholarshipRouting`), `OptionCSIS.DBEngine/SQLServerHandler.cs` (how parameters are bound), `Views/Shared/_LayoutMenu.cshtml` (menu entry), `Startup.cs` (routes, no global filter)

## Cross-cutting facts

- **Routing.** Actions that have `[Route(...)]` answer only at that root URL (for example `/student-list`, with no area prefix). Actions without it answer through the conventional area route `/{area}/{controller}/{action}`, for example `/Scholarship/Scholarship/UploadFilestudent`. No action has a verb attribute, so **every action accepts any HTTP verb**. No action has `[ValidateAntiForgeryToken]`.
- **Helper methods are actions.** The public helpers `SaveUniqueFile`, `SaveUniqueFileTemplate` and `SaveScholarshipFile` have no `[NonAction]`, so MVC exposes them as actions too (see Defects).
- **Authentication and authorization.** No `[Authorize]`, no base controller, no global filter (Startup only calls `UseAuthentication`). The only check in the area is in `StudentList`:

  ```csharp
  if (HttpContext.Session.GetString(UserRightConstants.Admin_ManageFiles) != null && HttpContext.Session.GetString(UserRightConstants.Admin_ManageClergy).ToString() == "1")
  ```

  It checks permissions 5024 (`Admin_ManageFiles`) and 5023 (`Admin_ManageClergy`), not `Scholarship_General = 5030`, the permission meant to manage donors. In `_LayoutMenu.cshtml` the menu check for 5030 is commented out, so the "Scholarships" menu item (`/student-list`) shows for every signed-in user. A second menu block that tests `UserRightConstants.liScholarships` sits inside a commented-out navbar, and that constant does not exist.
- **Diocese scope.** Every action reads `Session["DioceseID"] ?? "177"`. With no session (anonymous caller) the action runs against **diocese 177, the demo diocese**. The procedures do filter by `@DioceseID`, so a signed-in user cannot reach another diocese's rows by changing an id. The exception is the "matched on application ID" step of the intended import procedure (see Import).
- **Data access.** All calls are stored procedures through `ISqlServerHanlder`:
  - `FetchDatabyClass<T>`: the procedure returns `FOR XML PATH` and the result is deserialized into the page model.
  - `ExecuteCommand`: returns `Success=false` on any SQL exception, including a `RAISERROR`, and logs it.
  - `FetchData(DataSet)`: on error it returns `Success=false` and a null data source.
  - `DataValue` entries go to `@{FieldName}` verbatim. An empty string becomes `DBNull`.
- **Files.** There are 3 kinds of storage.
  - **Azure Blob** through `CloudFileStorage`, using the connection string in `AppSettings.StorageConnectionString` from `ConfigurationSettings.json`, which is read from the web root path.
    - Student files: container `angel-program-{SchoolYear}`, prefixed `demo-` when the diocese is 177.
    - Templates: container `diocese-{DioceseID}`.
  - **Server disk** under `ApplicationFilePath.Doc_BasePath\Diocese\Scholarship\ScholarshipUpload\` for the Excel import and its results file. The browser then downloads the results file from `AppSettings.DocBaseURL + \Diocese\Scholarship\ScholarshipUpload\{file}`.
  - **Web root**, `wwwroot\Attachments\StudentsFile\` and `wwwroot\Attachments\FileTemplates\`. Only dead code and the exposed helper actions write there.
- **Errors.** Exceptions are caught and written by `new ErrorLog().WriteLog(ex)` (framework error log). No mail is sent anywhere in this area.
- **"School year" rule.** It differs by place:
  - `scholarship_getStudentListPage`, `getDonorListPage` and `getEnrollmentExport` use **August–December**: the current year, otherwise the year before.
  - `DioceseNew.scholarship_getManualUpdatePage`, `DateUtilities.GetSchoolYear()` (the menu) and the intended import procedure use **September–December**.

  So in August the list pages and the menu disagree by one year.
- **Program.** All list and detail pages show only `ScholarshipStudent.ScholarshipProgramID = 3` ("Angel Award"). The enrollment export shows every program. `SMS.ScholarshipPrograms` has 10 rows (reference data):

  | ID | Program |
  |---|---|
  | 1 | DOB |
  | 2 | NIAF Award |
  | 3 | Angel Award |
  | 4 | BSP |
  | 5 | Evangilization |
  | 6 | Teddy Forstmann |
  | 7 | Tristate |
  | 8 | Teacher |
  | 9 | St. Bridget/St. Francis Cabrini |
  | 10 | Embassy SEAST |

- **Scholarship "files".** These are `dbo.Document` rows with `DocumentCategoryID = 1` (21 rows, 2 dioceses; 10 have a template). Each student requirement is a `dbo.StudentDocument` row (`UserID`, `DocumentID`, `SchoolYear`, `FilePath`, `ReceivedDateTime`). `Document.GroupName` (`First`/`Second`/`Third`/`Fourth`) is the donor "mailing" a file belongs to. Several list procedures exclude the documents `'Trimester 1 Report Card'` and `'End of Year Report Card'` by name.

## Feature table

`R` = read, `W` = write. "Sess" = permission read from the session. Procedure schemas: `D.` = `Diocese.`, `DN.` = `DioceseNew.`.

| # | Feature | Route | Controller/action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules / validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Area index | `/Scholarship/Scholarship/Index` (conventional) | `Index()` | any | `return View()`, but no `Index.cshtml` exists, so it fails with HTTP 500 | none | – | – | – | – | – |
| 2 | Student list | `/student-list?schoolYear=&schoolID=` | `StudentList(int schoolYear, int schoolID)` | any (GET link) | Grid of Angel scholarship students for a year. Columns: OptionC ID, name (link to details), school, grade, Enrolled?, family phone/email, donor (link), donor ID, amount, # required, # missing, then one column per active scholarship document showing the received date or "Not Required". Year switcher (previous / current / next). Client DataTable with export buttons (copy/print/pdf/excel via jszip, pdfmake) | **Sess 5024 not null AND 5023 == "1"**, else redirect `Dashboard/NoAccess` | ScholarshipStudent, StudentDocument, Document, ScholarshipDonor, StudentsAndProspects (view), Organization (view), SMS.Families, SchoolYear, StudentGradeLevels, GradeLevels | – | `D.scholarship_getStudentListPage` (uses `dbo.FormatPhone`) | `schoolYear=0` sends NULL, so the procedure picks the default year (Aug rule). `schoolID=0` sends NULL. Filters: program 3, `Amount != 0`, diocese. Rows without a family or a grade level are dropped by inner joins. "Enrolled?" is "No" if `IsLoginDisabled` or `IsProspect` | none |
| 3 | Donor list | `/donar-list?schoolYear=` (typo kept in the route) | `DonorList(int schoolYear)` | any | Donors with at least 1 Angel student who has at least 1 category-1 document in the year. Columns: name (link), Internal ID, assigned students, total files (received), notes, and per mailing (1st–4th) a **PDF** and a **ZIP** download link | **none** | ScholarshipStudent, UsersSimple (view), Organization (view), StudentDocument, Document, ScholarshipDonor | – | `D.scholarship_getDonorListPage` | Year 0 sends NULL (Aug rule). The procedure computes `MissingFileCount`, but the model has no property for it, so it is never shown. A second insert of donors with 0 students is dead: the final `WHERE d.Students > 0` removes them | none |
| 4 | Donor details | `/donor-details?DonorID=&schoolYear=` | `DonorDetails(int DonorID, int schoolYear)` | any | Donor form (Name, Internal ID read-only, Notes), "Download 1st..4th Mailing" ZIP buttons, and a table of the donor's Angel students for the year with a received/missing icon per file and the amount | **none** | ScholarshipDonor, ScholarshipStudent, UsersSimple, StudentDocument, Document | – | `D.scholarship_getDonorDetailsPage` | Filtered by diocese and donor id. If `schoolYear` is 0 the procedure gets NULL and no students are shown | none |
| 5 | Save donor | `/save-donor-details` (AJAX POST from donor details) | `SaveDonorDetails(int DonorID, string DonorName, string Notes)` | any (JS uses POST) | Updates the donor's name and notes | **none** | – | ScholarshipDonor (Name, Notes, UpdatedDateTime) | `D.scholarship_updateDonorDetails` | Client (`Scholarship.js`, prove plugin, matched by element id): Donor Name, Internal ID and **Notes** are all required. Notes `maxlength=800`; Internal ID `maxlength=20`. Server: no validation. Parameters are `@Name varchar(100)` (column is 200) and `@Notes varchar(1000)`, so longer values are silently cut. Rows affected are not checked, so success is reported even if no row matched | Returns `1`/`0` as JSON. Toasts: "Saved successfully." / "Sorry, Unable to Save." (title "Donar Details") |
| 6 | Donor mailing PDF | `/download-donor-pdf?SchoolYear=&ScholarshipDonorID=&GroupName=First\|Second\|Third\|Fourth` | `GetDonorFilesPage(...)` | any (GET link) | Builds one PDF (PdfSharp): a cover page "`{group}` mailing for {donor} {InternalID}" (`group` is always empty), then per student a page "{FirstName} {first letter of LastName}", then each received file of that mailing group. PDF files have their pages appended; images are rotated to portrait, scaled to at most 500×750 and drawn on an A4 page. File name: `{letters of donor name} {InternalID}.pdf` | **none** | ScholarshipDonor, ScholarshipStudent, UsersSimple, StudentDocument, Document (GroupName) + Azure Blob | – | `D.scholarship_getDonorFilesPage` | Received files only (`ReceivedDateTime IS NOT NULL`), category 1, Angel, `Amount != 0`, `Document.GroupName = @GroupName`. `ScholarshipDonorID=0` is sent as 0, not NULL, so the "all donors" mode cannot be used | Reads blobs from `[demo-]angel-program-{SchoolYear}`. Calls `CreateIfNotExistsAsync` on the container (not awaited). On error returns `View("DonorList")` with no model, which throws again |
| 7 | Donor mailing ZIP | `/download-donor-files?...` (same parameters) | `GetDonorFilesZip(...)` | any (GET link) | Meant to zip each student file (images converted to PDF). **All `archive.CreateEntry` lines are commented out, so the ZIP is always empty.** It still downloads every image blob and renders it. File name `donor files.zip`, or `{donor prefix}.zip` when a donor is given | **none** | same as 6 | – | `D.scholarship_getDonorFilesPage` | as 6 | Blob reads as in 6. On error redirects to `DonorList` |
| 8 | Student details | `/student-details?StudentId=&Message=` | `StudentDetails(long StudentId, int Message)` | any | Read-only header (school year, student name, amount, donor). Files table: name, accepted types, received on, and links "Upload New File" / "Download File" / "Remove File" / "Remove Requirement". `StudentId` is `ScholarshipStudentID` | **none** | ScholarshipStudent, ScholarshipDonor, StudentsAndProspects, Organization, StudentDocument, Document | – | `D.scholarship_getStudentDetailsPage` | Diocese and Angel filters. The `@SchoolYear` lookup itself is not filtered by diocese, but the output is. `Message` codes become toasts (see the Messages section) | none |
| 9 | Upload student file | `POST /Scholarship/Scholarship/UploadFilestudent` (multipart: `file-0`, `ID`=StudentDocumentID, `studentId`=UserID) | `UploadFilestudent()` | any (JS POST) | Uploads one file for a student requirement to Azure Blob as `{Last}.{First}.{UserID}\{DocumentName}{ext}` (letters only, from `dbo.RemoveNonAlphaCharacters`). Deletes the previous blob if one exists, then sets `FilePath` and `ReceivedDateTime` | **none** | StudentDocument, Document, UsersSimple, Organization | StudentDocument (FilePath, ReceivedDateTime) | `D.scholarship_getUploadDocumentPage`, `DN.scholarship_updateDocument` (uses `dbo.System_getCurrentSchoolDateTime(OrgID)`) | Client: the regex `(.*?)\.(png\|pdf\|jpg\|jpeg)$` is written in a JS string, so `\.` becomes `.` and any character before the extension passes. Message "Please select correct file format". Server: no extension, size or content check, and `Document.AcceptedFormat` is not enforced. Only `Files[0]` is used. `ReceivedDateTime` = current time in the school's time zone | Blob delete (not awaited) and upload in `[demo-]angel-program-{SchoolYear}`. Returns `1`/`0`, then the page redirects to `student-details?...&Message=` |
| 10 | Download student file | `/Scholarship/Scholarship/DownloadStudentFile?Id=&DocId=&StudentId=` | `DownloadStudentFile(...)` | any (GET link) | Streams the blob as `application/force-download` | **none** | as 9 | – | `D.scholarship_getUploadDocumentPage` | No file: `return View("StudentDetails", new { ... })` passes an anonymous object as the model, so the view fails | Blob read |
| 11 | Remove student file | `/Scholarship/Scholarship/RemoveFiles?Id=&DocId=&StudentId=` | `RemoveFiles(...)` | **any (GET link)** | Deletes the blob and clears the file: `FilePath = ''` (empty string, not NULL) and `ReceivedDateTime = NULL` | **none** | as 9 | StudentDocument | `D.scholarship_getUploadDocumentPage`, `DN.scholarship_updateDocument` (`@Path` default `''`) | No confirmation on the client | Blob delete. Redirects with Message 11/12 |
| 12 | Remove requirement | `/Scholarship/Scholarship/RemoveRequirement?Id=&DocId=&StudentId=` | `RemoveRequirement(...)` | **any (GET link)** | Deletes the blob and **deletes the `StudentDocument` row** | **none** | as 9 | StudentDocument (DELETE) | `D.scholarship_getUploadDocumentPage`, `D.scholarship_deleteDocumentRequirement` | Client confirm: "Are you sure you want to remove requirement this file?" (Yes/No). The container test compares the diocese with `" 177"` (leading space), so demo-diocese deletes target the **non-demo** container | Blob delete. Redirects with Message -2/-3 |
| 13 | File (template) list | `/file-list?Message=` | `FileList(int Message)` | any | Lists scholarship documents (category 1) of the diocese: name, "Hidden From Family" Yes/No, and links "Upload New Template" / "Download Template" / "Delete Template" | **none** | Document, DocumentCategory | – | `D.scholarship_getFileListPage` | Shows inactive documents too (no `Active` filter) | none |
| 14 | Upload template | `POST /Scholarship/Scholarship/UploadFileList/` (multipart: `file-0`, `ID`=DocumentID) | `UploadFileList()` | any (JS POST) | Uploads a template to blob `diocese-{DioceseID}`, path `Scholarship File Templates\{DocumentName} Template{ext}`. Deletes the old blob, then sets `Document.TemplatePath` | **none** | Document, DocumentCategory | Document (TemplatePath) | `D.scholarship_getFileDetailsPage`, `DN.scholarship_updateDocumentTemplate` | Client regex: png, pdf, jpg, jpeg, docx (listed twice), xls, xlsx, txt (same escaping flaw). Server: none. A template is per diocese and **is also served to families and schools** (see Tables) | Blob delete and upload. Returns `1`/`0` |
| 15 | Download template | `/Scholarship/Scholarship/DownloadFileList?DocId=` | `DownloadFileList(int DocId)` | any | Streams the template blob | **none** | Document | – | `D.scholarship_getFileDetailsPage` | No template: `View("FileList", anon)` fails (wrong model) | Blob read |
| 16 | Delete template | `/Scholarship/Scholarship/RemoveFileList?DocId=` | `RemoveFileList(int DocId)` | **any (GET link)** | Deletes the blob and sets `TemplatePath = NULL` | **none** | Document | Document | `D.scholarship_getFileDetailsPage`, `DN.scholarship_updateDocumentTemplate` (`''` becomes NULL) | No confirmation | Blob delete. Redirects with Message 3/4 |
| 17 | Scholarship upload page | `/scholarship-upload` | `ScholarshipUpload(int Msg=-1)` | any | Dropzone page. Posts to action 18 | **none** | – | – | – | Dropzone: `acceptedFiles: '.xlsx'`, `maxFiles: 1`, auto-process | none |
| 18 | Excel import (award file) | `POST /Scholarship/Scholarship/UploadScholarshipFile` (Dropzone field `file`) | `UploadScholarshipFile(List<IFormFile> file)` | any | Saves the file to disk, reads sheet 1 with ClosedXML, turns it into `<applicants><applicant>...` XML, calls the import procedure, writes a 5-sheet results workbook to disk and returns its file name. The browser then opens `DocBaseURL\Diocese\Scholarship\ScholarshipUpload\{name}`. **Broken: see Import** | **none** | (intended) StudentsAndProspects, Organization, ScholarshipStudent, ScholarshipDonor, Document, tools.FACTSOrgIDMatch, GradeLevels, UserDisableReasons | (intended) ScholarshipDonor, ScholarshipStudent, StudentDocument | **Calls `D.scholarship_insertStudent` (wrong procedure).** Written for `D.scholarship_insertMatchedStudents` | See Import | Disk writes: the original file (its own name) and `{DioceseID}_scholarship_upload_{guid}.xlsx`. Both stay forever |
| 19 | Enrollment verification export | `/enrollment-verification-export?schoolYear=` (menu: current and next year) | `EnrollmentVerificationExport(int schoolYear)` | any | Excel file (GemBox `CommonMethods.ExportToExcelnorowsWithDataType`) of every scholarship applicant or awardee of the year, with awards, previous awards, records at other schools and attendance | **none** | ScholarshipStudent, StudentsAndProspects, Organization, SMS.ScholarshipPrograms, StudentGradeLevels, SchoolYear, GradeLevels, SMS.UserDisableReasons + attendance views through `dbo.getStudentSchoolAttendance` | – | `D.scholarship_getEnrollmentExport` (uses `dbo.System_getCurrentSchoolYearID`, `dbo.getStudentSchoolAttendance`) | Includes awards of 0 and NULL programs (the comment says "applicants...not necessarily awarded"). Attendance is for the school's **current** year, not the year asked for. Grade is the student's current grade | Download `{y}_{y+1}_EnrollmentVerificationExport_{ShortDate}.xlsx`. The date contains `/`, so the file name is invalid |
| 20 | Manual update page | `/manual-update` | `ManualUpdate()` | any | Two forms. "Add a Scholarship Student Match": student lookup + FACTS Student ID. "Remove a Match Scholarship Student": student lookup. Year radio: SchoolYear or **SchoolYear+1 (default)** | **none** | – | – | `DN.scholarship_getManualUpdatePage` | Toasts come from TempData (1/0/3/4) | none |
| 21 | Student lookup | `GET /Scholarship/Scholarship/StudentSearch?Scholarship=0\|1&schoolYear=&searchTerm=` | `StudentSearch(int schoolYear, int Scholarship)` | any (select2 AJAX) | Returns `[{id, text}]`. `text` = "FullName : DOB : OptionCID : DioceseUserID or (none) : School". `Scholarship=0` finds students **not** yet in ScholarshipStudent for the year (add). `1` finds students who **are** (remove) | **none** | StudentsAndProspects, Organization, ScholarshipStudent | – | `DN.scholarship_getStudentSearchPage` | select2 `minimumInputLength: 3`. Procedure: trimmed term with length 2 or less returns nothing. A numeric term searches by OptionC user id. Otherwise `FullName LIKE term%`. Only `Permission = 3` (students and prospects) in the diocese. **`schoolYear` is fixed when select2 starts, so changing the radio does not change the search year** | none |
| 22 | Add manual match | `POST Scholarship/Scholarship/InsertStudent` (relative URL; works only from a root page) | `InsertStudent(int studentID, int schoolYear, string ExternalApplicationStudentID)` | any | Inserts `ScholarshipStudent(UserID, SchoolYear, ExternalApplicationStudentID)` with no program, amount, donor or documents. Purpose: link a FACTS student id to an OptionC student so the next import matches "on application ID" | **none** | StudentsAndProspects, Organization | ScholarshipStudent (INSERT) | `D.scholarship_insertStudent` | Client: student and FACTS Student ID required (`maxlength=50`; column 100). Server/SQL: the student must belong to the diocese, else `RAISERROR 'Student could not be found.'`. **No duplicate check** (index `IX_UserID_SchoolYear` is not unique). The row has a NULL program, so it never shows on the Student list | TempData 1/0. Returns `null` and the page reloads |
| 23 | Remove manual match | `POST Scholarship/Scholarship/RemoveStudent` | `RemoveStudent(int studentID, int schoolYear)` | any | `DELETE ScholarshipStudent WHERE UserID AND SchoolYear`: removes **every** award row of that student for the year (all programs, imported amounts included), not only the manual match. StudentDocument rows are left behind | **none** | StudentsAndProspects, Organization | ScholarshipStudent (DELETE) | `D.scholarship_deleteStudent` | Client: student required. Info text: "should only be used when a student was matched incorrectly during the scholarship import process". Same diocese check / RAISERROR as 22 | TempData 3/4 |
| 24 | Local student file upload (dead) | `/Scholarship/Scholarship/UploadFiles` | `UploadFiles()` | any | Old version of 9: writes to `wwwroot\Attachments\StudentsFile\{original name}` and stores the bare file name as `FilePath`. No view calls it, but the route is open | **none** | – | StudentDocument | `DN.scholarship_updateDocument` | none | **Anonymous file write into the web root** |
| 25–27 | Exposed helpers | `/Scholarship/Scholarship/SaveUniqueFile`, `/SaveUniqueFileTemplate`, `/SaveScholarshipFile` | public methods taking `IFormFile` | any | Write the posted file to `wwwroot\Attachments\StudentsFile\`, `wwwroot\Attachments\FileTemplates\`, or `Doc_BasePath\Diocese\Scholarship\ScholarshipUpload\` under its **original name** (overwrites). They return the computed name, but the "unique" name is never used for the write | **none** | – | – | – | none | Anonymous disk writes |

### Messages (all hard-coded in views; the server returns codes)

| Page | Code | Toast |
|---|---|---|
| StudentDetails | 1 | success "Your file has been uploaded Successfully." |
| StudentDetails | -1 | error "Unable to  upload the  File." (the server never returns -1; it returns 0, which shows nothing) |
| StudentDetails | 11 / 12 | "Your file has been removed Successfully." / "Unable to  remove the  File." |
| StudentDetails | -2 / -3 | "Your Requirement has been removed Successfully." / "Unable to  remove the  Requirement." |
| FileList | 1 / -1 | "Your file has been uploaded Successfully." / "Unable to  upload the  File." (-1 is never sent) |
| FileList | 3 / 4 | "Your file has been removed Successfully." / "Unable to  remove the File." |
| ManualUpdate | 1 / 0 | "Saved Successfully" / "Sorry, Unable to Save." |
| ManualUpdate | 3 / 4 | "Student Removed Successfully." / "Sorry, Unable to Remve Student." (typo) |
| DonorDetails | 1 / 0 | "Saved successfully." / "Sorry, Unable to Save." (title "Donar Details") |
| ScholarshipUpload | `"error"` | "Sorry, but something happened that we didn't expect.  Please check the format of your upload file." |
| ScholarshipUpload | file name | "Your file has been uploaded and a results file should download now." |
| Import results | missing columns | sheet `ERROR`: "Not all expected columns were entered in the uploaded spreadsheet. Missing: a, b, ..." |

## Import (Excel award file), detail

**Upload path.**

1. Dropzone (`.xlsx`, 1 file) posts to `UploadScholarshipFile`.
2. `SaveScholarshipFile` writes the file to `Doc_BasePath\Diocese\Scholarship\ScholarshipUpload\{original name}`. Any file of the same name from any diocese is overwritten.
3. ClosedXML opens it and reads `Worksheet(1)`.

**Header row.** Each header cell is reduced to letters only (`[^a-zA-Z]` removed), so "Donor's Name" becomes `DonorsName`. Repeated `ApplicantAddress` headers become `ApplicantAddress1`, `2`, `3`. Each recognised header is removed from the expected list.

**Expected columns (26), checked by name only, never by type:** `AppID, StudentIDFACTS, StudentFirstName, StudentLastName, InstitutionName, DonorsName, DonorsID, TeddyForstmannReturning, BishopsScholarshipReturning, DOBScholarshipReturning, EvangelizationReturningFixed, AngelReturning, NIAFNatlItalianAmericanFoundReturning, TriStateItalianAmericanCongressReturning, TeddyForstmannNewKOnly, TeddyForstmannNewGrades, TeacherNew, TeacherScholarshipReturning, EvangelizationGrNew, EvangelizationNewKindergarten, DOBNew, AngelNew, StBridgetStFrancisCabriniCAParishFund, EmbassySEASTFund, TotalAmount, SchoolYear`.

- **Missing columns.** The test is `expectedColumns.Count > 1`, so **one missing column is accepted silently**. 2 or more produce a workbook with a single `ERROR` sheet.
- **Rows.** Each data row is copied from `FirstCellUsed` to `LastCellUsed` into column index 0, 1, ..., so a row whose first cell is blank **shifts every value one column left**.
- **Dates.** Any column whose name ends in `Date` (for example `StudentBirthDate`) is parsed with `double.Parse` as an OLE date and then `ToShortDateString()`. A date stored as text throws, and the whole import fails with "error".
- **No other validation.** There are no checks per column (numbers, required values, amounts), no row limit and no file-size limit.

**The call that runs today.** The XML is sent as `@ApplicantXml` with `@DioceseID` and `@SiteLoginID` to **`Diocese.scholarship_insertStudent`**. That procedure takes `@StudentID, @SchoolYear, @ExternalApplicationStudentID` and has no `@ApplicantXml`. SQL Server rejects the call, `FetchData` returns a null data set, `resultsDS.Tables[0]` throws, and the user gets "error". **The import cannot work in the current code.** No other source in the repository calls the real procedure.

**The intended procedure.** The 5 result sheets match `Diocese.scholarship_insertMatchedStudents` (modified 2021-05-21) exactly: `DUPLICATE STUDENTS`, `UNMATCHED SCHOOLS`, `UNMATCHED STUDENTS`, `PARTIALLY MATCHED STUDENTS`, `MATCHED AND IMPORTED`. Its logic, for the rebuild:

1. **Parse.** XML fields map as follows:

   | XML field | Stored as |
   |---|---|
   | `StudentFirstName` / `StudentLastName` | first / last name (LTRIM) |
   | `StudentBirthDate` | DOB (DATE) |
   | `InstitutionName` | school name |
   | `StudentIDFACTS` | `ExternalApplicationStudentID` |
   | `AppID` | `ExternalApplicationID` |
   | `FamilyID` | `ExternalApplicationFamilyID` |
   | `SchoolYear` | `INT(LEFT(value,4))`, for example "2019-2020" gives 2019 |
   | `DonorID` / `DonorName` | donor |
   | `GradeLabel`, `ApplicantName`, `ApplicantAddress1..3`, `ApplicantCity/State/PostalCode` | carried to the output only |

   **Amounts per program:**

   | Program | Amount |
   |---|---|
   | 6 Teddy Forstmann | `TeddyForstmannReturning + TeddyForstmannNewGrades + TeddyForstmannNewKOnly` |
   | 3 Angel | `AngelReturning + AngelNew` |
   | 4 Bishops/BSP | `BishopsScholarshipReturning` |
   | 1 DOB | `DOBScholarshipReturning + DOBNew` |
   | 5 Evangelization | `EvangelizationGrNew + EvangelizationKRetStudentSiblings + EvangelizationReturningFixed + EvangelizationScholarshipReturningPercentage` |
   | 8 Teacher | `TeacherScholarshipNew + TeacherScholarshipReturning` |
   | 2 NIAF | `NIAFNatlItalianAmericanFoundReturning` |
   | 7 TriState | `TriStateItalianAmericanCongressReturning` |
   | 9 St Bridget/St Francis | `StBrigidStFrancisCabriniParishFund` |
   | 10 Embassy SEAST | `EmbassySEASTFund` |
   | (output only) | `TotalAmount` is carried, never checked against the sum |

   **Mismatches between the controller and the procedure.** In SQL, `NULL + x` is NULL and a missing XML element is NULL. The controller requires different names from the ones the procedure reads:

   | Controller requires | Procedure reads | Effect |
   |---|---|---|
   | `DonorsName` / `DonorsID` | `DonorName` / `DonorID` | No donor is ever created or linked |
   | `TeacherNew` | `TeacherScholarshipNew` | Teacher amount is NULL |
   | `EvangelizationNewKindergarten` | `EvangelizationKRetStudentSiblings` and `EvangelizationScholarshipReturningPercentage` (not required by the controller) | Evangelization amount is NULL |
   | `StBridgetStFrancisCabriniCAParishFund` | `StBrigidStFrancisCabriniParishFund` | Amount is NULL |
   | (not in the list) | `StudentBirthDate` | Date of birth is required for matching but never checked |

2. **Duplicates.** Rows with the same First+Last+DOB+SchoolName: every copy is returned in result set 1 and removed from the import.
3. **School match.** `tools.FACTSOrgIDMatch.SchoolName` (83 rows) gives `OrgID`, restricted to `Organization.DioId = @DioceseID`. School names that do not match go to result set 2.
4. **Student match.** Applied in order; each step only touches rows still at Certainty 0:

   | Step | Rule | Certainty | Notes text |
   |---|---|---|---|
   | a | `ScholarshipStudent.ExternalApplicationStudentID` = FACTS id AND same SchoolYear AND `Active=1` (set by manual match, action 22, or an earlier import). **No diocese filter** | 100 | "matched on application ID" |
   | b | First + Last + DOB + matched OrganizationID; active students first, then disabled | 100 | "matched on optioncid, last name, first name, dob and school" |
   | c | Last + `LEFT(First,5)` + DOB + Org | 70 | "matched on last name, first 5 characters of first name, dob" |
   | d | Last + DOB + Org | 50 | "matched on last name, dob" |

5. **Writes (one transaction), Certainty 100 only.**
   - **Donors.** Insert `ScholarshipDonor(DioceseID, InternalID, Name)` for new `DonorID` values on rows with Angel > 0 (first name per id).
   - **Existing award rows.** For a matching (User, Year, Program) row: set `Amount`; set `ScholarshipDonorID` if the amount > 0, else NULL; set the program to NULL if the amount is 0.
   - **New award rows.** Insert a row (with the External ids) for each program with an amount > 0 that is not there yet.
   - **No award.** Insert a row with Amount 0 and NULL program when the student has no row for the year at all.
   - **Clean-up.** Delete NULL-program rows where an award > 0 exists, and delete duplicate NULL-program rows (keep the newest).
   - **Angel documents.** Only for the **current** school year (Sep rule) and only if the student has no `StudentDocument` for that year: insert one `StudentDocument` per active category-1 `Document` of the diocese whose `GradeLevelIDs` contains the student's grade, or whose `GradeLevelIDs` is NULL.
6. **Output.** Result sets 3 (Certainty 0, with match status and applicant address), 4 (Certainty 50/70, with the OptionC candidate's id, name, DOB, prospect/active/disabled reason) and 5 (Certainty 100, with OptionC id, FACTS ids, grade, school, prospect/active status). The 5 sets become the 5 sheets.

**Also in the database, not used by the portal.**

- `Diocese.scholarship_importScholarshipStudents` (2019): the older format, matching on `StudentInternalID` = `'c' + OptionCID`.
- `Diocese.scholarship_getStudentMatchingResults`: a preview with no writes.
- The `_TEST` copies of both.

**Storage of results.** `{DioceseID}_scholarship_upload_{guid}.xlsx` in the same disk folder. It is downloaded by direct URL under `DocBaseURL`, with no authorization. `workbookBytes` is computed and never used. Nothing deletes the uploads or the results. The repository also has 2 old result workbooks committed under `wwwroot/Attachments/ScholarshipUploadFiles/` (not opened).

## Calculations and statuses

- **Student amount** (list, details, donor details): `ScholarshipStudent.Amount` of the program-3 row. Rows with `Amount = 0` are hidden from the lists, but the details page still shows them if opened directly.
- **# Required** (student list): number of `StudentDocument` rows of the student for the year. The `Document` filters (category 1, report cards excluded) sit in the LEFT JOIN's ON clause, so **they do not reduce the count**. It counts every document, while the columns shown exclude report cards.
- **# Received**: rows with `ReceivedDateTime` set. **# Missing** = Required − Received.
- **Per-document cell**: the `ReceivedDateTime` as MM/dd/yyyy, blank if not received, "Not Required" if the student has no row for that document.
- **Enrolled?**: "No" if `IsLoginDisabled = 1` or `IsProspect = 1`, else "Yes".
- **Donor list**:
  - StudentCount = `COUNT(DISTINCT UserID)` among students with at least 1 category-1 document row.
  - FileCount = received category-1 documents.
  - MissingFileCount is computed but not shown.
- **File received status**: set by the upload (`ReceivedDateTime` = school-local now) and cleared by Remove File. The colour is green (`text-success`) if received, red otherwise.
- **Enrollment export columns**: OptionCID, FACTSStudentID, DioceseID (DioceseUserID), FirstName, LastName, GradeLevel, School, Gender, StudentType (Prospect/Student), IsActive, DisabledDate, DisabledReason, DisabledExplaination, CurrentAward (names of programs with an amount, space separated), CurrentAwardAmount, PreviousAwards (`[yyyy-yyyy : program : $amount]`), RecordsAtOtherSchools (other `StudentsAndProspects` rows with the same `DioceseUserID` in the diocese, excluding demo schools, with the years of their grade levels), FirstAttendanceDate, LastAttendanceDate, DaysPresent, RegistrationDate.

## Workflows

1. **Yearly award cycle.**
   1. The diocese exports the FACTS award spreadsheet and uploads it in Scholarship Upload (action 18; broken today).
   2. The results workbook lists duplicates, unmatched schools, unmatched and partial students.
   3. Staff fix the matches in Manual Update (22): pick the student, enter the FACTS Student ID.
   4. The file is uploaded again, and step 4a now matches these students "on application ID".
   5. Wrong matches are removed with 23.
2. **Document collection (Angel program).**
   1. The import creates the `StudentDocument` requirements per grade.
   2. Files are uploaded by the diocese here (9), by families (`Family.student_updateDocument`, `SIS.Family_student_updateDocument`) and by schools (`School.scholarship_updateDocument`), all into the same rows and the same blob containers.
   3. The diocese tracks completeness on the Student list and Donor list.
   4. Requirements are removed per student (12).
3. **Templates.** Uploaded per document (14). Families and schools download them (`Family.student_getScholarshipTemplatePath`, `School.scholarship_getFileTemplatePath`).
4. **Donor mailings.** For each mailing group (First to Fourth, `Document.GroupName`) the diocese downloads a PDF (6; partly broken) or a ZIP (7; always empty) of the received files per donor, shows students as "First L.", and sends them to the donor outside the system.
5. **Enrollment verification.** An Excel file per year, for checking awardees against enrollment and attendance.

## Tables and procedures of this area

"Other proc refs" = number of distinct stored procedures in `optionccom` that reference the object (`sys.sql_expression_dependencies`), **excluding the 17 procedures this portal calls**. "Row count" = `sys.partitions`. Views show no row count.

| Object | Kind | R/W by this area | Other proc refs | Row count | Notes |
|---|---|---|---|---|---|
| dbo.ScholarshipStudent | table | R/W (insert, delete, and update through the intended import) | 10 | 31,657 | Also used by `Billing.tuitionwizard_getScholarships`, `Diocese.report_getProspectExportData`, `Family.student_getScholarshipPage`, `Reports.getSchoolArchiveData`, `School.scholarship_getRecipientListPage`, `School.scholarship_getStudentDetailsPage`, and the import procedures, so **the school, family and billing systems read it**. By program: 1 = 10,642; 2 = 56; 3 = 3,715; 4 = 6,349; 5 = 788; 6 = 745; 7 = 190; 8 = 68; 9 = 76; 10 = 357; NULL = 8,671 (7,030 of them with a FACTS id). School years 2016–2021; 3 dioceses. `DioId` is filled on 5,713 rows, but this area never writes it |
| dbo.ScholarshipDonor | table | R/W (update; insert through the intended import) | 6 | 442 | `Diocese.scholarship_insertDonor` / `updateDonor` (not called by the portal), `Reports.getSchoolArchiveData`, the import procedures. 2 dioceses |
| dbo.StudentDocument | table | R/W (update, delete; insert through the intended import) | 13 | 19,404 | Written also by `Family.student_updateDocument`, `SIS.Family_student_updateDocument` and `School.scholarship_updateDocument`, and read by Family/School pages, so **shared with the family and school portals**. 10,574 rows received; latest SchoolYear 2020 |
| dbo.Document | table | R/W (`TemplatePath`) | 10 | 21 (category 1: 21; 10 with a template) | Read by Family and School scholarship procedures, so a template change here is seen by families and schools. GroupName: First 6, Second 6, Third 4, Fourth 5 |
| dbo.DocumentCategory | table | R | 0 | 1 | |
| dbo.StudentsAndProspects | view (Users_BASE, Admissions.Prospects, Admissions.ApplicationStatusTypes, SMS.FamilyUsers) | R | 17 | – | |
| dbo.UsersSimple | view (Users_BASE, OrganizationIntegrations) | R | 1,225 | – | |
| dbo.Organization | view (Organization_BASE) | R | 1,040 | – | |
| dbo.Users_BASE | table (under the views) | R | 392 | 1,287,924 | |
| dbo.Organization_BASE | table | R | 201 | 19,626 | |
| Admissions.Prospects | table | R (view) | 86 | 182,944 | |
| Admissions.ApplicationStatusTypes | table | R (view) | 91 | 3,821 | |
| SMS.FamilyUsers | table | R (view) | 314 | 1,261,748 | |
| dbo.OrganizationIntegrations | table | R (view) | 52 | 42 | |
| SMS.Families | table | R (family email/phone) | 314 | 541,833 | |
| dbo.SchoolYear | table | R | 170 | 6,409 | |
| dbo.StudentGradeLevels | table | R | 133 | 1,515,954 | |
| dbo.GradeLevels | table | R | 752 | 23 | |
| SMS.ScholarshipPrograms | table | R | 2 | 10 | `Reports.getSchoolArchiveData`, `tools.getBrooklynEnrollmentVerification` |
| SMS.UserDisableReasons | table | R | 24 | 33 | |
| tools.FACTSOrgIDMatch | table | R (intended import only) | 3 | 83 | School-name to OrgID map for FACTS |
| dbo.TimeZones, dbo.OrganizationSettings | tables (through functions) | R | 25 / 160 | 7 / 19,624 | through `System_getCurrentSchoolDateTime` / `System_getCurrentSchoolYearID` |
| Attendance views: dbo.AttendanceHistory, AttendanceStatus (table, 9,058 rows), ClassAttendanceRecords, ClassAttendanceRegistrations, Classes, Courses, SchoolYears, Terms | views/table (through `dbo.getStudentSchoolAttendance`) | R (export only) | 120 / 120 / 179 / 105 / 874 / 540 / 258 / 617 | – | **school-system** attendance data |
| dbo.ScholarshipStudent_Backup | table | not used | 0 | 21,338 | leftover backup |

Procedures called by the portal (all read in full):

| Procedure | Used by | R/W | Tables (R/W) | Nested |
|---|---|---|---|---|
| Diocese.scholarship_getStudentListPage | 2 | R | ScholarshipStudent R, StudentsAndProspects R, Organization R, StudentDocument R, Document R, ScholarshipDonor R, SMS.Families R, SchoolYear R, StudentGradeLevels R, GradeLevels R | dbo.FormatPhone |
| Diocese.scholarship_getDonorListPage | 3 | R | ScholarshipStudent, UsersSimple, Organization, StudentDocument, Document, ScholarshipDonor (R) | – |
| Diocese.scholarship_getDonorDetailsPage | 4 | R | ScholarshipDonor, ScholarshipStudent, UsersSimple, StudentDocument, Document (R) | – |
| Diocese.scholarship_updateDonorDetails | 5 | W | ScholarshipDonor W (in a transaction) | – |
| Diocese.scholarship_getDonorFilesPage | 6, 7 | R | ScholarshipDonor, ScholarshipStudent, UsersSimple, StudentDocument, Document (R) | – |
| Diocese.scholarship_getStudentDetailsPage | 8 | R | ScholarshipStudent, ScholarshipDonor, StudentsAndProspects, Organization, StudentDocument, Document (R) | – |
| Diocese.scholarship_getUploadDocumentPage | 9–12, 24 | R | StudentDocument, Document, UsersSimple, Organization (R) | dbo.RemoveNonAlphaCharacters |
| DioceseNew.scholarship_updateDocument | 9, 11, 24 | W | StudentDocument W; UsersSimple, Organization R | dbo.System_getCurrentSchoolDateTime → System_getSchoolTimeZoneOffset (Organization, TimeZones) |
| Diocese.scholarship_deleteDocumentRequirement | 12 | W | StudentDocument W (DELETE); UsersSimple, Organization R | – |
| Diocese.scholarship_getFileListPage | 13 | R | Document, DocumentCategory | – |
| Diocese.scholarship_getFileDetailsPage | 14–16 | R | Document, DocumentCategory | – |
| DioceseNew.scholarship_updateDocumentTemplate | 14, 16 | W | Document W | – |
| Diocese.scholarship_getEnrollmentExport | 19 | R | ScholarshipStudent, StudentsAndProspects, Organization, SMS.ScholarshipPrograms, StudentGradeLevels, SchoolYear, GradeLevels, SMS.UserDisableReasons | dbo.System_getCurrentSchoolYearID → System_getSchoolYearID (OrganizationSettings, SchoolYears, FormatDateTime); dbo.getStudentSchoolAttendance (attendance views, StringSplit) |
| DioceseNew.scholarship_getManualUpdatePage | 20 | – | none (computes the year only) | – |
| DioceseNew.scholarship_getStudentSearchPage | 21 | R | StudentsAndProspects, Organization, ScholarshipStudent | – |
| Diocese.scholarship_insertStudent | 22 (and wrongly 18) | W | ScholarshipStudent W; StudentsAndProspects, Organization R | – |
| Diocese.scholarship_deleteStudent | 23 | W | ScholarshipStudent W (DELETE); StudentsAndProspects, Organization R | – |
| *(intended)* Diocese.scholarship_insertMatchedStudents | 18 (not wired) | W | ScholarshipDonor W, ScholarshipStudent R/W, StudentDocument R/W, Document R, StudentsAndProspects R, Organization R, tools.FACTSOrgIDMatch R, GradeLevels R, SMS.UserDisableReasons R | dbo.StringSplit |

No procedure in this area references another database or a linked server; every reference is inside `optionccom`. `sys.sql_expression_dependencies` lists 3 "cross-database" hits in the import procedures (`t.x.value`), but these are XML method calls misread as names in 3 parts, not real references. Transactions:

- `updateDonorDetails` uses an explicit transaction.
- The intended import wraps its writes in one transaction.
- Every procedure sets `READ UNCOMMITTED`.

## Defects and security notes

**Security (high).**

1. **No authorization on 26 of 27 endpoints.** Only `StudentList` checks a permission, and it checks the wrong ones (5023/5024 instead of 5030). Donor data, student files, template and requirement deletion, manual matches, the enrollment export (student PII and attendance) and the import are open to **any signed-in user of any role**.
2. **Anonymous access falls back to the demo diocese 177.** Without a session the actions run with `DioceseID = 177`, and the upload, delete and export endpoints all work.
3. **Anonymous file writes into the web root.** `UploadFiles`, `SaveUniqueFile` and `SaveUniqueFileTemplate` are reachable actions. They write any posted file, under its original name and with any extension, to `wwwroot\Attachments\...`, which `UseStaticFiles` serves: stored XSS and malware hosting are possible. `SaveScholarshipFile` writes to `Doc_BasePath`.
4. **No upload validation on the server** (extension, MIME type, size, content) for student files, templates or the Excel import. The client regexes have an unescaped `.`.
5. **State changes by GET and no CSRF protection.** Remove File, Remove Requirement and Delete Template are plain links, and no endpoint has an antiforgery token.
6. **Import result files hold student PII** (names, DOB, applicant address, FACTS ids). They are written to a disk folder and handed out through a direct `DocBaseURL` link, with no access control and no clean-up. The original uploads stay under their original names. 2 old result files are committed in `wwwroot/Attachments/ScholarshipUploadFiles/` (not opened during this discovery).
7. **The Azure storage connection string** is read from `ConfigurationSettings.json` in the **web root** (`SISSessionRepository.ReadData(WebRootPath)`). If the deployed file sits in `wwwroot`, `UseStaticFiles` may serve it. The file is not in the repository.
8. **Cross-diocese match.** Step 4a of the intended import matches `ExternalApplicationStudentID` with no diocese filter, so a FACTS id linked in another diocese would attach awards to that diocese's student.

**Functional defects.**

9. **The Excel import is broken.** The repository calls `Diocese.scholarship_insertStudent` instead of `scholarship_insertMatchedStudents`. Even when rewired:
   - 6 column names disagree with the procedure: donors, Teacher, Evangelization and St Bridget would come out NULL.
   - One missing column is tolerated (`Count > 1`).
   - Rows with a blank first cell shift one column left.
   - Text dates throw.
10. **The donor ZIP is always empty**: every entry creation is commented out.
11. **The donor PDF is unreliable.** `DownloadToStreamAsync` is not awaited and the stream position is not reset before reading, so files often render as "Error adding document..." pages or blank pages. The cover title loses the group name (`group` is never set). `FilePath.Substring(Length-4)` throws on short paths, and the `.pdf` test is case-sensitive.
12. **`RemoveRequirement` uses the wrong container for the demo diocese** (`" 177"` with a leading space).
13. **Blob `DeleteAsync` and `CreateIfNotExistsAsync` are never awaited** (fire-and-forget), so errors are lost.
14. **Error paths render views with the wrong or no model**: `DownloadStudentFile`, `DownloadFileList` and `GetDonorFilesPage` throw a second time. `Index` has no view.
15. **`StudentList` can throw a NullReferenceException**: 5024 is present but 5023 is absent, and `.ToString()` is called on null.
16. **Upload failures show nothing.** The controller returns `0`, the views only toast on `-1`, and after an exception the redirect gets `Message=null`.
17. **Manual match:** no duplicate check; the inserted row has no program, so it never appears on the lists; Remove deletes **every** award row for the year and leaves the requirements behind; the select2 search year is fixed when the page loads.
18. **# Required** counts report cards and other non-scholarship documents (the filter is in the LEFT JOIN's ON clause).
19. **Donor list hides donors** whose students have no document rows, and the code that adds donors with 0 students is dead.
20. **Enrollment export:** attendance is for the current school year whatever year is chosen; the file name contains `/`.
21. **The school-year rule is inconsistent** (August vs September); in August the list pages and the menu disagree.
22. **Donor save:** the Notes field is required on the client, but nothing is checked on the server; `@Name` is cut at 100 characters (the column holds 200); success is reported even when no row was updated.
23. **AJAX URLs are relative** (`Scholarship/Scholarship/InsertStudent`) and work only because the page lives at the root.
24. **Dead files and clutter:** `ManualUpdate.js` is all comments; `EnrollmentVerificationExport.cshtml` and `ScholarshipList.cshtml` are empty; `UploadFiles` is unused; `Models/SchoalshipDpChanges.txt` holds SQL notes inside the source tree; the `_TEST` procedures and `ScholarshipStudent_Backup` (21,338 rows) remain in the database.
25. **Typos shown to users:** "donar-list", "Donar Details", "Sholarships" (header partial), "Scholarchip", "Remve", "remove requirement this file".

## Open questions

1. Is the scholarship (Angel program, FACTS import) still in use by any diocese? The latest data is school year 2021 (ScholarshipStudent) and 2020 (StudentDocument). If it is not, should the area be migrated at all, or only archived read-only?
2. Which permission should guard the area in the new system: `Scholarship_General` (5030), as the enum comment says, or the 5023/5024 pair used today?
3. Should the rebuilt import follow `scholarship_insertMatchedStudents`, and with which header names: the controller's list or the procedure's? A current FACTS export sample is needed.
4. Is `tools.FACTSOrgIDMatch` maintained by hand? The new system needs a way to manage the school-name to school mapping.
5. Where do student files live now, in which Azure storage account and which `angel-program-{year}` containers, and must they be migrated or only linked? Families and schools write the same `StudentDocument` rows; does the new Diocese service own these tables or share them with the Parish/School side?
6. Should the donor mailing PDF/ZIP be fixed (a real ZIP with every file) or dropped?
7. Is the "only certainty 100 is written" rule still wanted, with partial matches (70/50) resolved by hand through Manual Update?
8. Should Remove Match delete only the manual link (`ExternalApplicationStudentID`), or every award of the year as it does today?
9. Which school-year rule is authoritative: August or September?
10. Should the enrollment export use attendance for the chosen year? Which columns does the diocese actually use?
11. Do the old upload and result workbooks under `Doc_BasePath\Diocese\Scholarship\ScholarshipUpload\` and `wwwroot/Attachments/ScholarshipUploadFiles/` need purging? They contain student PII.
