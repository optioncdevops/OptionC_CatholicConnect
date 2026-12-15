namespace CatholicConnect.Seminary.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Seminary microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Seminary for SeminaryController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Seminary.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.Seminary.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Seminary microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The Seminary.UserAccount login the procedure acts for (always the signed-in account, from UserContextData).</summary>
            public const string UserId = "@UserId";

            /// <summary>The Seminary.Seminary row the procedure acts in (the entered seminary, from UserContextData).</summary>
            public const string SeminaryId = "@SeminaryId";

            /// <summary>The record the action acts on.</summary>
            public const string Id = "@Id";
            /// <summary>A name or list value.</summary>
            public const string Name = "@Name";
            /// <summary>An e-mail address.</summary>
            public const string Email = "@Email";
            /// <summary>The stages offered, comma separated ("1,2,3").</summary>
            public const string StageIds = "@StageIds";
            /// <summary>A stage.</summary>
            public const string StageId = "@StageId";
            /// <summary>Whether the row is active.</summary>
            public const string IsActive = "@IsActive";

            /// <summary>A first name.</summary>
            public const string FirstName = "@FirstName";

            /// <summary>A last name.</summary>
            public const string LastName = "@LastName";

            /// <summary>A mobile number.</summary>
            public const string Mobile = "@Mobile";

            /// <summary>A city.</summary>
            public const string City = "@City";

            /// <summary>A first day (of access, of a stage).</summary>
            public const string StartDate = "@StartDate";

            /// <summary>A status: the filter of a list, or the new status of a checklist row.</summary>
            public const string Status = "@Status";

            /// <summary>A Seminary.Document row.</summary>
            public const string DocumentId = "@DocumentId";

            /// <summary>The last day of a period (staff access, a spiritual director), or NULL.</summary>
            public const string EndDate = "@EndDate";

            /// <summary>A note (a checklist row, a stage proposal).</summary>
            public const string Note = "@Note";

            /// <summary>A year level (Seminary.YearLevel): of a new seminarian, a proposed stage or a filter.</summary>
            public const string YearLevelId = "@YearLevelId";

            /// <summary>A Formator (Seminary.Staff): assigned to a new seminarian, or a filter.</summary>
            public const string FormatorStaffId = "@FormatorStaffId";

            /// <summary>A reason (a returned application, a rejected proposal, an out-of-order stage change).</summary>
            public const string Reason = "@Reason";

            /// <summary>The day a change takes effect (a status change, a stage).</summary>
            public const string EffectiveDate = "@EffectiveDate";

            /// <summary>A recommendation: the text of a Minor Seminary transition, or the code of an evaluation (1 to 6).</summary>
            public const string Recommendation = "@Recommendation";

            /// <summary>Seminarians as a JSON array of ids (a Formator assignment, the seminarians of a new evaluation cycle, an enrollment).</summary>
            public const string SeminarianIdsJson = "@SeminarianIdsJson";

            /// <summary>A staff member: the Formator to assign, a spiritual director on the staff, or the Faculty member of a course.</summary>
            public const string StaffId = "@StaffId";

            /// <summary>An academic year: of a new evaluation cycle, a semester or a transcript release.</summary>
            public const string AcademicYearId = "@AcademicYearId";

            /// <summary>The first address line.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>The second address line.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The state.</summary>
            public const string StateId = "@StateId";

            /// <summary>The ZIP code.</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The country.</summary>
            public const string CountryId = "@CountryId";

            /// <summary>One seminarian (an enrollment to remove, a transcript).</summary>
            public const string SeminarianId = "@SeminarianId";

            /// <summary>The term of a semester: 1 Fall, 2 January Term, 3 Spring, 4 Summer.</summary>
            public const string Term = "@Term";

            /// <summary>Who gave the sponsor's approval (name and office).</summary>
            public const string SponsorApprovedBy = "@SponsorApprovedBy";

            /// <summary>The day of the sponsor's approval.</summary>
            public const string SponsorApprovedOn = "@SponsorApprovedOn";

            /// <summary>The comment of a vote (never shown to the seminarian or the sponsor).</summary>
            public const string Comment = "@Comment";

            /// <summary>The development goals.</summary>
            public const string Goals = "@Goals";

            /// <summary>A faculty vote: 1 Advance, 2 Advance With Conditions, 3 Do Not Advance, 4 Abstain.</summary>
            public const string Vote = "@Vote";

            /// <summary>A password: typed on the sign-in form, or by the Admin for a staff member; handled in SQL Server, never returned.</summary>
            public const string Password = "@Password";

            /// <summary>The middle name.</summary>
            public const string MiddleName = "@MiddleName";

            /// <summary>The date of birth.</summary>
            public const string DateOfBirth = "@DateOfBirth";
        }

        /// <summary>
        /// Parameters of the SeminaryController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class Seminary
        {
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedure (Seminary.usp_Authentication_Manage) that no other controller uses.
        /// </summary>
        public static class Authentication
        {
            /// <summary>The Seminary.ModuleFeature whose access right is asked for.</summary>
            public const string FeatureId = "@FeatureId";
        }

        /// <summary>
        /// Parameters of the SeminaryProfileController procedure (Seminary.usp_SeminaryProfile_Manage) that no other controller uses.
        /// </summary>
        public static class SeminaryProfile
        {
            /// <summary>The abbreviation.</summary>
            public const string Abbreviation = "@Abbreviation";

            /// <summary>The seminary type: 1 Minor, 2 Major, 3 Religious.</summary>
            public const string SeminaryType = "@SeminaryType";

            /// <summary>The date the seminary was established.</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>The county.</summary>
            public const string County = "@County";

            /// <summary>The phone.</summary>
            public const string Phone = "@Phone";

            /// <summary>The fax, or NULL.</summary>
            public const string Fax = "@Fax";

            /// <summary>The website.</summary>
            public const string Website = "@Website";

            /// <summary>The month the academic year starts (1 to 12).</summary>
            public const string AcademicYearStartMonth = "@AcademicYearStartMonth";

            /// <summary>The current academic year by name ("2026-2027").</summary>
            public const string CurrentAcademicYear = "@CurrentAcademicYear";
        }
        /// <summary>
        /// Parameters of the StaffController procedure (Seminary.usp_Staff_Manage) that no other controller uses.
        /// </summary>
        public static class Staff
        {
            /// <summary>The role numbers of the staff member as a JSON array, for example [1,3].</summary>
            public const string RoleIds = "@RoleIds";

            /// <summary>Whether the Admin holds the Administration group.</summary>
            public const string HasAdministration = "@HasAdministration";

            /// <summary>Whether the Admin holds the Formation Decisions group.</summary>
            public const string HasFormationDecisions = "@HasFormationDecisions";

            /// <summary>Whether the staff member holds the Confidential Documents right.</summary>
            public const string HasConfidentialDocuments = "@HasConfidentialDocuments";

            /// <summary>The prefix.</summary>
            public const string PrefixId = "@PrefixId";

            /// <summary>The gender (0 Male, 1 Female).</summary>
            public const string Gender = "@Gender";

            /// <summary>The contact e-mail.</summary>
            public const string ContactEmail = "@ContactEmail";

            /// <summary>Whether the mailing address is the address.</summary>
            public const string MailingSameAsAddress = "@MailingSameAsAddress";

            /// <summary>The first mailing address line.</summary>
            public const string MailingAddressLine1 = "@MailingAddressLine1";

            /// <summary>The second mailing address line.</summary>
            public const string MailingAddressLine2 = "@MailingAddressLine2";

            /// <summary>The mailing city.</summary>
            public const string MailingCity = "@MailingCity";

            /// <summary>The mailing state.</summary>
            public const string MailingStateId = "@MailingStateId";

            /// <summary>The mailing zip code.</summary>
            public const string MailingZipCode = "@MailingZipCode";

            /// <summary>The mailing country.</summary>
            public const string MailingCountryId = "@MailingCountryId";

            /// <summary>The notes about the staff member.</summary>
            public const string Notes = "@Notes";

            /// <summary>Whether the sign-in account is locked.</summary>
            public const string IsLocked = "@IsLocked";

            /// <summary>The stored file name of the photo (null removes it).</summary>
            public const string PhotoFileName = "@PhotoFileName";

            /// <summary>The User Rights ticks as JSON.</summary>
            public const string RightsJson = "@RightsJson";
        }
        /// <summary>
        /// Parameters of the SettingsController procedure (Seminary.usp_Settings_Manage) that no other controller uses.
        /// </summary>
        public static class Settings
        {
            /// <summary>The move of a year level: -1 up, 1 down.</summary>
            public const string Step = "@Step";

            /// <summary>The grade ("A-").</summary>
            public const string Grade = "@Grade";

            /// <summary>The grade description.</summary>
            public const string Description = "@Description";

            /// <summary>Whether the grade passes.</summary>
            public const string IsPassing = "@IsPassing";

            /// <summary>The master list: 1 Course Area to 6 Document Type.</summary>
            public const string MasterType = "@MasterType";

            /// <summary>The credit category of a course area: 1 Philosophy, 2 Undergraduate Theology.</summary>
            public const string CreditCategory = "@CreditCategory";

            /// <summary>Whether a checklist item is required.</summary>
            public const string IsRequired = "@IsRequired";

            /// <summary>Whether a checklist item or document type is confidential.</summary>
            public const string IsConfidential = "@IsConfidential";

            /// <summary>Whether a checklist item has an expiry date.</summary>
            public const string HasExpiry = "@HasExpiry";

            /// <summary>The status change types a reason is offered for, comma separated.</summary>
            public const string AppliesTo = "@AppliesTo";

            /// <summary>The philosophy credit hours needed before Theology I.</summary>
            public const string PhilosophyCreditMinimum = "@PhilosophyCreditMinimum";

            /// <summary>The undergraduate theology credit hours needed before Theology I.</summary>
            public const string TheologyCreditMinimum = "@TheologyCreditMinimum";

            /// <summary>The years closed records are kept.</summary>
            public const string RetentionYears = "@RetentionYears";
        }

        /// <summary>
        /// Parameters of the ApplicationController procedure (Seminary.usp_Application_Manage, script 629) that no other controller uses.
        /// </summary>
        public static class Application
        {
            /// <summary>A checklist row of an application (Seminary.ApplicationItem).</summary>
            public const string ItemId = "@ItemId";

            /// <summary>The address line.</summary>
            public const string AddressLine = "@AddressLine";

            /// <summary>The home parish.</summary>
            public const string HomeParish = "@HomeParish";

            /// <summary>The sponsor type: 1 Diocese, 2 Congregation.</summary>
            public const string SponsorType = "@SponsorType";

            /// <summary>The sponsoring diocese or congregation.</summary>
            public const string SponsorId = "@SponsorId";

            /// <summary>The sponsor's contact person.</summary>
            public const string SponsorContact = "@SponsorContact";

            /// <summary>The path: 1 Minor Seminary, 2 College, 3 Pre-Theology.</summary>
            public const string Path = "@Path";

            /// <summary>The intended academic year ("2027-2028").</summary>
            public const string StartYear = "@StartYear";

            /// <summary>Why the applicant starts at a later stage.</summary>
            public const string StartStageReason = "@StartStageReason";

            /// <summary>The prior formation.</summary>
            public const string PriorFormation = "@PriorFormation";

            /// <summary>The education rows as JSON.</summary>
            public const string EducationJson = "@EducationJson";

            /// <summary>The parent or guardian of an applicant under 18.</summary>
            public const string GuardianName = "@GuardianName";

            /// <summary>The e-mail of the parent or guardian.</summary>
            public const string GuardianEmail = "@GuardianEmail";

            /// <summary>The phone of the parent or guardian.</summary>
            public const string GuardianPhone = "@GuardianPhone";

            /// <summary>The city of the home parish (script 866).</summary>
            public const string ParishCity = "@ParishCity";

            /// <summary>The pastor of the home parish (script 866).</summary>
            public const string ParishPastor = "@ParishPastor";

            /// <summary>The phone of the home parish (script 866).</summary>
            public const string ParishPhone = "@ParishPhone";

            /// <summary>The father's name (script 866).</summary>
            public const string FatherName = "@FatherName";

            /// <summary>The father's occupation (script 866).</summary>
            public const string FatherOccupation = "@FatherOccupation";

            /// <summary>The father's phone (script 866).</summary>
            public const string FatherPhone = "@FatherPhone";

            /// <summary>The father's e-mail (script 866).</summary>
            public const string FatherEmail = "@FatherEmail";

            /// <summary>The mother's name (script 866).</summary>
            public const string MotherName = "@MotherName";

            /// <summary>The mother's occupation (script 866).</summary>
            public const string MotherOccupation = "@MotherOccupation";

            /// <summary>The mother's phone (script 866).</summary>
            public const string MotherPhone = "@MotherPhone";

            /// <summary>The mother's e-mail (script 866).</summary>
            public const string MotherEmail = "@MotherEmail";

            /// <summary>Whether the applicant is a United States citizen (script 866).</summary>
            public const string IsUsCitizen = "@IsUsCitizen";

            /// <summary>The country of origin of an applicant who is not a United States citizen (dbo.Country, script 866).</summary>
            public const string OriginCountryId = "@OriginCountryId";

            /// <summary>The ethnicity (script 866).</summary>
            public const string Ethnicity = "@Ethnicity";

            /// <summary>The expiry date of a paper.</summary>
            public const string ExpiresOn = "@ExpiresOn";

            /// <summary>The file name the server gave the stored file.</summary>
            public const string StoredFileName = "@StoredFileName";

            /// <summary>The client's file name, kept for display.</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The content type found from the file's first bytes.</summary>
            public const string ContentType = "@ContentType";

            /// <summary>The file size in bytes.</summary>
            public const string FileSize = "@FileSize";
        }

        /// <summary>
        /// Parameters of the SeminarianController procedure (Seminary.usp_Seminarian_Manage, script 630) that no other controller uses.
        /// </summary>
        public static class Seminarian
        {
            /// <summary>The change: 1 Leave Of Absence, 2 Return From Leave, 3 Withdrawal, 4 Dismissal, 5 Readmission, 6 Minor Seminary Transition.</summary>
            public const string ChangeType = "@ChangeType";

            /// <summary>The expected return of a leave.</summary>
            public const string ExpectedReturnDate = "@ExpectedReturnDate";

            /// <summary>The status change reason (Seminary.MasterValue, list 3).</summary>
            public const string ReasonId = "@ReasonId";

            /// <summary>The summary of the change.</summary>
            public const string Summary = "@Summary";

            /// <summary>The seminary of the portal a minor seminarian moves to.</summary>
            public const string ToSeminaryId = "@ToSeminaryId";

            /// <summary>The name of a seminary outside the portal a minor seminarian moves to.</summary>
            public const string ToSeminaryName = "@ToSeminaryName";

            /// <summary>Whether the minor seminary was completed.</summary>
            public const string IsCompleted = "@IsCompleted";

            /// <summary>The new path: 2 College, 3 Pre-Theology.</summary>
            public const string NewPath = "@NewPath";

            /// <summary>Why the minor seminarian does not continue (NULL when he continues).</summary>
            public const string NotContinuedReason = "@NotContinuedReason";
        }

        /// <summary>
        /// Parameters of the FormationController procedure (Seminary.usp_Formation_Manage, script 631) that no other controller uses.
        /// </summary>
        public static class Formation
        {
            /// <summary>Whether the grid shows only the seminarians with a pending proposal.</summary>
            public const string PendingOnly = "@PendingOnly";

            /// <summary>The year level changes, as JSON ([{"SeminarianId":1,"YearLevelId":2}]).</summary>
            public const string YearLevelsJson = "@YearLevelsJson";

            /// <summary>Whether the sponsor approved the leave.</summary>
            public const string IsApproved = "@IsApproved";
        }

        /// <summary>
        /// Parameters of the EvaluationController procedure (Seminary.usp_Evaluation_Manage, script 632) that no other controller uses.
        /// </summary>
        public static class Evaluation
        {
            /// <summary>An evaluation cycle: the list filter.</summary>
            public const string CycleId = "@CycleId";

            /// <summary>The cycle type: 1 Annual, 2 Mid-Year.</summary>
            public const string CycleType = "@CycleType";

            /// <summary>The Formator evaluation template of a new cycle.</summary>
            public const string TemplateId = "@TemplateId";

            /// <summary>The self-evaluation template of a new cycle, or NULL.</summary>
            public const string SelfTemplateId = "@SelfTemplateId";

            /// <summary>The due date of the self-evaluation.</summary>
            public const string SelfEvaluationDue = "@SelfEvaluationDue";

            /// <summary>The due date of the Formator's draft.</summary>
            public const string DraftDue = "@DraftDue";

            /// <summary>The day the faculty review closes.</summary>
            public const string FacultyReviewDue = "@FacultyReviewDue";

            /// <summary>The due date of the release.</summary>
            public const string ReleaseDue = "@ReleaseDue";

            /// <summary>Who a new cycle covers: 1 all Active, 2 a stage, 3 a year level, 4 the picked seminarians.</summary>
            public const string Scope = "@Scope";

            /// <summary>The narratives per dimension as JSON.</summary>
            public const string DimensionsJson = "@DimensionsJson";

            /// <summary>The answers and ratings per criterion as JSON.</summary>
            public const string AnswersJson = "@AnswersJson";

            /// <summary>The conditions of Advance With Conditions.</summary>
            public const string Conditions = "@Conditions";
        }

        /// <summary>
        /// Parameters of the AcademicsController procedure (Seminary.usp_Academics_Manage, script 633) that no other controller uses.
        /// </summary>
        public static class Academics
        {
            /// <summary>A semester.</summary>
            public const string SemesterId = "@SemesterId";

            /// <summary>The course code.</summary>
            public const string Code = "@Code";

            /// <summary>The course area (Seminary.MasterValue, list 1).</summary>
            public const string AreaId = "@AreaId";

            /// <summary>The credit hours of a course.</summary>
            public const string CreditHours = "@CreditHours";

            /// <summary>The grading mode of a course: 1 Grade Scale, 2 Pass/Fail.</summary>
            public const string GradingMode = "@GradingMode";

            /// <summary>The grades of a course as JSON.</summary>
            public const string GradesJson = "@GradesJson";

            /// <summary>Whether the grades are handed in.</summary>
            public const string Submit = "@Submit";

            /// <summary>Whether missing grades are marked Incomplete when the semester is locked.</summary>
            public const string MarkIncomplete = "@MarkIncomplete";
        }

        /// <summary>
        /// Parameters of the InternshipController procedure (Seminary.usp_Internship_Manage, script 634) that no other controller uses.
        /// </summary>
        public static class Internship
        {
            /// <summary>The placement type (Seminary.MasterValue, list 2).</summary>
            public const string PlacementTypeId = "@PlacementTypeId";

            /// <summary>The parish of a site (dbo.Parish), or NULL.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The supervisor's name.</summary>
            public const string SupervisorName = "@SupervisorName";

            /// <summary>The supervisor's e-mail.</summary>
            public const string SupervisorEmail = "@SupervisorEmail";

            /// <summary>The supervisor's phone.</summary>
            public const string SupervisorPhone = "@SupervisorPhone";

            /// <summary>The internship site.</summary>
            public const string SiteId = "@SiteId";

            /// <summary>How the supervisor evaluates: 1 Parish Portal, 2 Emailed Link, 3 External Evaluation.</summary>
            public const string EvaluationMethod = "@EvaluationMethod";

            /// <summary>The expected hours per week.</summary>
            public const string HoursPerWeek = "@HoursPerWeek";

            /// <summary>A weekly log.</summary>
            public const string LogId = "@LogId";

            /// <summary>The supervisor evaluation: 1 Mid-Point, 2 Final.</summary>
            public const string EvaluationType = "@EvaluationType";

            /// <summary>Who filled in the supervisor evaluation.</summary>
            public const string SubmittedByName = "@SubmittedByName";

            /// <summary>The supervisor evaluation items as JSON.</summary>
            public const string ItemsJson = "@ItemsJson";

            /// <summary>Whether the final supervisor evaluation is attached to the seminarian's open evaluation.</summary>
            public const string AttachToEvaluation = "@AttachToEvaluation";
        }

        /// <summary>
        /// Parameters of the MilestoneController procedure (Seminary.usp_Milestone_Manage, script 635) that no other controller uses.
        /// </summary>
        public static class Milestone
        {
            /// <summary>The milestone: 1 Candidacy, 2 Lector, 3 Acolyte, 4 Diaconate, 5 Priesthood.</summary>
            public const string MilestoneId = "@Milestone";

            /// <summary>The day of the petition.</summary>
            public const string PetitionDate = "@PetitionDate";

            /// <summary>The planned day of the ceremony.</summary>
            public const string PlannedDate = "@PlannedDate";

            /// <summary>The text of the petition letter.</summary>
            public const string PetitionLetter = "@PetitionLetter";

            /// <summary>The day of the declaration of freedom.</summary>
            public const string DeclarationOfFreedomOn = "@DeclarationOfFreedomOn";

            /// <summary>The day of the retreat.</summary>
            public const string RetreatDate = "@RetreatDate";

            /// <summary>The place of the retreat.</summary>
            public const string RetreatPlace = "@RetreatPlace";

            /// <summary>The day the sacramental certificates were received.</summary>
            public const string CertificatesReceivedOn = "@CertificatesReceivedOn";

            /// <summary>The day of the scrutiny.</summary>
            public const string ScrutinyOn = "@ScrutinyOn";

            /// <summary>The day of the promise of celibacy.</summary>
            public const string CelibacyPromiseOn = "@CelibacyPromiseOn";

            /// <summary>The day of perpetual vows.</summary>
            public const string PerpetualVowsOn = "@PerpetualVowsOn";

            /// <summary>Who decided for the sponsor.</summary>
            public const string AuthorityName = "@AuthorityName";

            /// <summary>The office of who decided: 1 Diocesan Bishop, 2 Provincial.</summary>
            public const string AuthorityOffice = "@AuthorityOffice";

            /// <summary>The day of the sponsor's decision.</summary>
            public const string DecisionDate = "@DecisionDate";

            /// <summary>The day of the ceremony.</summary>
            public const string CeremonyDate = "@CeremonyDate";

            /// <summary>The place of the ceremony.</summary>
            public const string CeremonyPlace = "@CeremonyPlace";

            /// <summary>The ordaining bishop.</summary>
            public const string BishopName = "@BishopName";

            /// <summary>The see of the ordaining bishop.</summary>
            public const string BishopSee = "@BishopSee";

            /// <summary>Whether the ordaining bishop is not the sponsor's own bishop.</summary>
            public const string OtherBishop = "@OtherBishop";

            /// <summary>Who issued the dimissorial letter.</summary>
            public const string DimissorialIssuedBy = "@DimissorialIssuedBy";

            /// <summary>The day of the dimissorial letter.</summary>
            public const string DimissorialDate = "@DimissorialDate";
        }

        /// <summary>
        /// Parameters of the DashboardController procedure (Seminary.usp_Dashboard_Manage, script 643) that no other controller uses.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>The days of "the next / more than N days" of the tasks.</summary>
            public const string WindowDays = "@WindowDays";

            /// <summary>The rows of each task list.</summary>
            public const string ListSize = "@ListSize";

            /// <summary>The rows of the staff and the recent activity.</summary>
            public const string TopRows = "@TopRows";
        }
    }
}
