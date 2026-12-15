namespace CatholicConnect.Seminary.API.Constants
{
    /// <summary>
    /// Swagger text of the Seminary microservice. The controller description is used in <c>[SwaggerTag(...)]</c> on the controller; the operation summary and description are
    /// used in <c>[SwaggerOperation(Summary = ..., Description = ...)]</c> on every action. Operation constants come in pairs per endpoint, named after the action:
    /// <c>{Action}Summary</c> (a few words) and <c>{Action}Description</c> (one sentence), grouped in a nested class per feature.
    /// </summary>
    public static class SeminarySwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string SeminaryControllerDescription = "Endpoints for Seminary operations.";

        /// <summary>
        /// Swagger text of AuthenticationController (the sign-in of the Seminary Portal).
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of the Seminary Portal: the token, the choice of a seminary, the session with its menu and the seminaries a person may enter.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign In";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password and issues a Seminary Portal token; a person linked to two or more seminaries must then choose one.";

            /// <summary>Summary of ChooseSeminary.</summary>
            public const string ChooseSeminarySummary = "Choose Seminary";

            /// <summary>Description of ChooseSeminary.</summary>
            public const string ChooseSeminaryDescription = "Enters or switches to one of the signed-in person's seminaries and issues a token for it, with its menu.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get Session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in person in the entered seminary, the menu and the seminaries the person may enter.";

            /// <summary>Summary of GetMySeminaries.</summary>
            public const string GetMySeminariesSummary = "Get My Seminaries";

            /// <summary>Description of GetMySeminaries.</summary>
            public const string GetMySeminariesDescription = "Lists the seminaries the signed-in person may enter, for the Choose Seminary page and the seminary switcher.";
        }

        /// <summary>
        /// Swagger text of SeminaryProfileController.
        /// </summary>
        public static class SeminaryProfile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Administration > Seminary Profile: the details of the entered seminary that its Admin may change, with the owner, the located-in diocese and the status read only.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get Profile";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the entered seminary with its stages and its current academic year.";

            /// <summary>Summary of UpdateProfile.</summary>
            public const string UpdateProfileSummary = "Update Profile";

            /// <summary>Description of UpdateProfile.</summary>
            public const string UpdateProfileDescription = "Changes the details, stages, address, contact and academic year of the entered seminary (Administration group).";
        }

        /// <summary>
        /// Swagger text of StaffController.
        /// </summary>
        public static class Staff
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Administration > Staff And Rights: the staff of the entered seminary with their roles, permission groups and dates, the User Rights matrix and the passwords the Admin types.";

            /// <summary>Summary of GetStaffList.</summary>
            public const string GetStaffListSummary = "Get Staff List";

            /// <summary>Description of GetStaffList.</summary>
            public const string GetStaffListDescription = "Returns one page of the staff of the entered seminary, searched and sorted on the server.";

            /// <summary>Summary of GetStaff.</summary>
            public const string GetStaffSummary = "Get Staff";

            /// <summary>Description of GetStaff.</summary>
            public const string GetStaffDescription = "Returns one staff member with every field of the Edit Staff form.";

            /// <summary>Summary of GetUserRights.</summary>
            public const string GetUserRightsSummary = "Get User Rights";

            /// <summary>Description of GetUserRights.</summary>
            public const string GetUserRightsDescription = "Returns the User Rights matrix: every staff member whose access has not ended with the ticked menus.";

            /// <summary>Summary of GetStaffOptions.</summary>
            public const string GetStaffOptionsSummary = "Get Staff Options";

            /// <summary>Description of GetStaffOptions.</summary>
            public const string GetStaffOptionsDescription = "Returns the lists of Add Staff and Edit Staff: the roles (the role number that is stored and the name that is shown), the prefixes, the countries and the states.";

            /// <summary>Summary of GetStaffPhoto.</summary>
            public const string GetStaffPhotoSummary = "Get Staff Photo";

            /// <summary>Description of GetStaffPhoto.</summary>
            public const string GetStaffPhotoDescription = "Returns the photo of a staff member as an image; 404 when the person has none.";

            /// <summary>Summary of SaveStaffPhoto.</summary>
            public const string SaveStaffPhotoSummary = "Save Staff Photo";

            /// <summary>Description of SaveStaffPhoto.</summary>
            public const string SaveStaffPhotoDescription = "Saves the photo of a staff member: a PNG or JPEG image of at most 1 MB, checked by its first bytes.";

            /// <summary>Summary of DeleteStaffPhoto.</summary>
            public const string DeleteStaffPhotoSummary = "Delete Staff Photo";

            /// <summary>Description of DeleteStaffPhoto.</summary>
            public const string DeleteStaffPhotoDescription = "Removes the photo of a staff member and deletes the file.";

            /// <summary>Summary of SetStaffActive.</summary>
            public const string SetStaffActiveSummary = "Set Staff Active";

            /// <summary>Description of SetStaffActive.</summary>
            public const string SetStaffActiveDescription = "Makes the sign-in account of a staff member active or inactive; the Administrator and the caller's own account cannot be made inactive.";

            /// <summary>Summary of SaveStaff.</summary>
            public const string SaveStaffSummary = "Save Staff";

            /// <summary>Description of SaveStaff.</summary>
            public const string SaveStaffDescription = "Adds a staff member; a person without a Seminary Portal account gets one with the password the Admin types.";

            /// <summary>Summary of UpdateStaff.</summary>
            public const string UpdateStaffSummary = "Update Staff";

            /// <summary>Description of UpdateStaff.</summary>
            public const string UpdateStaffDescription = "Changes the roles, permission groups, rights and dates of a staff member; a change of roles resets the User Rights to the defaults.";

            /// <summary>Summary of EndStaffAccess.</summary>
            public const string EndStaffAccessSummary = "End Staff Access";

            /// <summary>Description of EndStaffAccess.</summary>
            public const string EndStaffAccessDescription = "Ends the access of a staff member today (not the Administrator, not oneself).";

            /// <summary>Summary of SaveUserRights.</summary>
            public const string SaveUserRightsSummary = "Save User Rights";

            /// <summary>Description of SaveUserRights.</summary>
            public const string SaveUserRightsDescription = "Saves the User Rights matrix; the changes apply at the next sign-in.";

            /// <summary>Summary of SetStaffPassword.</summary>
            public const string SetStaffPasswordSummary = "Set Staff Password";

            /// <summary>Description of SetStaffPassword.</summary>
            public const string SetStaffPasswordDescription = "Replaces the password of a staff member with the one the Admin types.";
        }

        /// <summary>
        /// Swagger text of SettingsController.
        /// </summary>
        public static class Settings
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Administration > Settings: year levels, grade scale, the master lists, the theology prerequisite minimums and the retention of closed records of the entered seminary.";

            /// <summary>Summary of GetSettings.</summary>
            public const string GetSettingsSummary = "Get Settings";

            /// <summary>Description of GetSettings.</summary>
            public const string GetSettingsDescription = "Returns every list of the Settings page of the entered seminary.";

            /// <summary>Summary of SaveYearLevel.</summary>
            public const string SaveYearLevelSummary = "Save Year Level";

            /// <summary>Description of SaveYearLevel.</summary>
            public const string SaveYearLevelDescription = "Adds (id 0) or changes a year level.";

            /// <summary>Summary of SaveGrade.</summary>
            public const string SaveGradeSummary = "Save Grade";

            /// <summary>Description of SaveGrade.</summary>
            public const string SaveGradeDescription = "Adds (id 0) or changes a grade of the grade scale.";

            /// <summary>Summary of SaveMasterValue.</summary>
            public const string SaveMasterValueSummary = "Save Master Value";

            /// <summary>Description of SaveMasterValue.</summary>
            public const string SaveMasterValueDescription = "Adds (id 0) or changes a value of a master list.";

            /// <summary>Summary of MoveYearLevel.</summary>
            public const string MoveYearLevelSummary = "Move Year Level";

            /// <summary>Description of MoveYearLevel.</summary>
            public const string MoveYearLevelDescription = "Moves a year level one place up or down.";

            /// <summary>Summary of SaveSettingValues.</summary>
            public const string SaveSettingValuesSummary = "Save Setting Values";

            /// <summary>Description of SaveSettingValues.</summary>
            public const string SaveSettingValuesDescription = "Saves the theology prerequisite minimums and the retention of closed records.";

            /// <summary>Summary of DeleteYearLevel.</summary>
            public const string DeleteYearLevelSummary = "Delete Year Level";

            /// <summary>Description of DeleteYearLevel.</summary>
            public const string DeleteYearLevelDescription = "Deletes a year level that is not in use.";

            /// <summary>Summary of DeleteGrade.</summary>
            public const string DeleteGradeSummary = "Delete Grade";

            /// <summary>Description of DeleteGrade.</summary>
            public const string DeleteGradeDescription = "Deletes a grade that is not in use.";

            /// <summary>Summary of DeleteMasterValue.</summary>
            public const string DeleteMasterValueSummary = "Delete Master Value";

            /// <summary>Description of DeleteMasterValue.</summary>
            public const string DeleteMasterValueDescription = "Deletes a master list value that is not in use.";
        }

        /// <summary>
        /// Swagger text of ApplicationController (Admissions).
        /// </summary>
        public static class Application
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Admissions: the applications of the entered seminary, their checklist and papers, the duplicate check, Accept (the seminarian record is created) and Return.";

            /// <summary>Summary of GetApplications.</summary>
            public const string GetApplicationsSummary = "Get Applications";

            /// <summary>Description of GetApplications.</summary>
            public const string GetApplicationsDescription = "Returns one page of the applications of the entered seminary, filtered by status, searched and sorted on the server.";

            /// <summary>Summary of GetApplicationCounts.</summary>
            public const string GetApplicationCountsSummary = "Get Application Counts";

            /// <summary>Description of GetApplicationCounts.</summary>
            public const string GetApplicationCountsDescription = "Returns the number of applications of the entered seminary, in all and by status, for the counts beside the Admissions tabs.";

            /// <summary>Summary of GetApplication.</summary>
            public const string GetApplicationSummary = "Get Application";

            /// <summary>Description of GetApplication.</summary>
            public const string GetApplicationDescription = "Returns one application with its checklist, its activity and what the caller may do.";

            /// <summary>Summary of GetApplicationLookups.</summary>
            public const string GetApplicationLookupsSummary = "Get Application Lookups";

            /// <summary>Description of GetApplicationLookups.</summary>
            public const string GetApplicationLookupsDescription = "Returns the sponsors, the Formators, the year levels and the current academic year.";

            /// <summary>Summary of GetApplicationDuplicates.</summary>
            public const string GetApplicationDuplicatesSummary = "Get Application Duplicates";

            /// <summary>Description of GetApplicationDuplicates.</summary>
            public const string GetApplicationDuplicatesDescription = "Returns the seminarians and applications of any seminary with the same name and date of birth, or the same e-mail.";

            /// <summary>Summary of GetApplicationDocument.</summary>
            public const string GetApplicationDocumentSummary = "Get Application Document";

            /// <summary>Description of GetApplicationDocument.</summary>
            public const string GetApplicationDocumentDescription = "Downloads one paper; a confidential paper needs the Confidential Documents right, and every view or refusal is audited.";

            /// <summary>Summary of GetApplicationDocumentLink.</summary>
            public const string GetApplicationDocumentLinkSummary = "Get Application Document Link";

            /// <summary>Description of GetApplicationDocumentLink.</summary>
            public const string GetApplicationDocumentLinkDescription = "Gives the relative path of one paper and a signed token valid for five minutes, after the same rights check and audit as a download; the browser opens {document base URL}/{relativePath}?token={token}.";

            /// <summary>Summary of SaveApplication.</summary>
            public const string SaveApplicationSummary = "Save Application";

            /// <summary>Description of SaveApplication.</summary>
            public const string SaveApplicationDescription = "Adds a paper application with its number and checklist.";

            /// <summary>Summary of SaveApplicationDocument.</summary>
            public const string SaveApplicationDocumentSummary = "Save Application Document";

            /// <summary>Description of SaveApplicationDocument.</summary>
            public const string SaveApplicationDocumentDescription = "Attaches a PDF, JPG, PNG or WebP paper (checked from its first bytes) to one checklist row as a new version.";

            /// <summary>Summary of UpdateChecklistItem.</summary>
            public const string UpdateChecklistItemSummary = "Update Checklist Item";

            /// <summary>Description of UpdateChecklistItem.</summary>
            public const string UpdateChecklistItemDescription = "Marks one checklist row Missing, Received or Waived with a note and an expiry date; the application status follows.";

            /// <summary>Summary of UpdateApplication.</summary>
            public const string UpdateApplicationSummary = "Update Application";

            /// <summary>Description of UpdateApplication.</summary>
            public const string UpdateApplicationDescription = "Changes the details of an open application (New, Missing Items or Ready); the checklist, status and number stay as they are.";

            /// <summary>Summary of AcceptApplication.</summary>
            public const string AcceptApplicationSummary = "Accept Application";

            /// <summary>Description of AcceptApplication.</summary>
            public const string AcceptApplicationDescription = "Accepts a Ready application and creates the seminarian record (Formation Decisions group).";

            /// <summary>Summary of ReturnApplication.</summary>
            public const string ReturnApplicationSummary = "Return Application";

            /// <summary>Description of ReturnApplication.</summary>
            public const string ReturnApplicationDescription = "Returns an open application to the sponsor with a reason (Formation Decisions group).";
        }

        /// <summary>
        /// Swagger text of SeminarianController (Seminarians).
        /// </summary>
        public static class Seminarian
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Seminarians: the list and profiles of the seminarians the caller may see (Admin all, Formator his assigned seminarians, Faculty a summary), Change Status and the papers of a profile.";

            /// <summary>Summary of GetSeminarians.</summary>
            public const string GetSeminariansSummary = "Get Seminarians";

            /// <summary>Description of GetSeminarians.</summary>
            public const string GetSeminariansDescription = "Returns one page of the seminarians the caller may see, filtered by status and stage, searched and sorted on the server.";

            /// <summary>Summary of GetSeminarian.</summary>
            public const string GetSeminarianSummary = "Get Seminarian";

            /// <summary>Description of GetSeminarian.</summary>
            public const string GetSeminarianDescription = "Returns the profile of one seminarian: personal details, sponsor, formation, stage history, papers and history (a summary for Faculty).";

            /// <summary>Summary of GetSeminarianLookups.</summary>
            public const string GetSeminarianLookupsSummary = "Get Seminarian Lookups";

            /// <summary>Description of GetSeminarianLookups.</summary>
            public const string GetSeminarianLookupsDescription = "Returns the stages, year levels, Formators, status change reasons and the other seminaries.";

            /// <summary>Summary of GetSeminarianDocument.</summary>
            public const string GetSeminarianDocumentSummary = "Get Seminarian Document";

            /// <summary>Description of GetSeminarianDocument.</summary>
            public const string GetSeminarianDocumentDescription = "Downloads one paper of a seminarian seen in full; a confidential paper needs the Confidential Documents right, and every view or refusal is audited.";

            /// <summary>Summary of ChangeSeminarianStatus.</summary>
            public const string ChangeSeminarianStatusSummary = "Change Seminarian Status";

            /// <summary>Description of ChangeSeminarianStatus.</summary>
            public const string ChangeSeminarianStatusDescription = "Records a leave, return, withdrawal, dismissal, readmission or Minor Seminary transition and notifies the sponsor (Formation Decisions group).";
        }

        /// <summary>
        /// Swagger text of FormationController (module 5).
        /// </summary>
        public static class Formation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Formation: the grid of the seminarians in formation (Admin all, Formator his assigned seminarians), stage proposals and approvals, Formators, spiritual directors, year levels, out-of-order stage changes and the sponsor's decision on a leave.";

            /// <summary>Summary of GetFormation.</summary>
            public const string GetFormationSummary = "Get Formation Grid";

            /// <summary>Description of GetFormation.</summary>
            public const string GetFormationDescription = "Returns one page of the seminarians in formation the caller sees, filtered by stage, Formator, year level and pending proposal, searched and sorted on the server.";

            /// <summary>Summary of GetFormationProposals.</summary>
            public const string GetFormationProposalsSummary = "Get Pending Proposals";

            /// <summary>Description of GetFormationProposals.</summary>
            public const string GetFormationProposalsDescription = "Returns one page of the pending stage proposals of the seminarians the caller sees.";

            /// <summary>Summary of GetFormationLookups.</summary>
            public const string GetFormationLookupsSummary = "Get Formation Lookups";

            /// <summary>Description of GetFormationLookups.</summary>
            public const string GetFormationLookupsDescription = "Returns the stages, year levels, Formators and staff of the entered seminary and what the caller may do (Admin, Formation Decisions).";

            /// <summary>Summary of GetProposalChecks.</summary>
            public const string GetProposalChecksSummary = "Get Proposal Checks";

            /// <summary>Description of GetProposalChecks.</summary>
            public const string GetProposalChecksDescription = "Returns the checks of a move to a stage: a released evaluation recommending Advance, the credit hours before Configuration, the Diaconate before Vocational Synthesis.";

            /// <summary>Summary of ProposeStage.</summary>
            public const string ProposeStageSummary = "Propose Next Stage";

            /// <summary>Description of ProposeStage.</summary>
            public const string ProposeStageDescription = "Records a proposal of the next stage by the seminarian's Formator or an Admin when every check is met, and notifies the deciding Admins.";

            /// <summary>Summary of ApproveProposal.</summary>
            public const string ApproveProposalSummary = "Approve Proposal";

            /// <summary>Description of ApproveProposal.</summary>
            public const string ApproveProposalDescription = "Approves a pending proposal: closes the current stage and opens the proposed one (Formation Decisions group).";

            /// <summary>Summary of RejectProposal.</summary>
            public const string RejectProposalSummary = "Reject Proposal";

            /// <summary>Description of RejectProposal.</summary>
            public const string RejectProposalDescription = "Rejects a pending proposal with a reason and notifies the proposer (Formation Decisions group).";

            /// <summary>Summary of AssignFormator.</summary>
            public const string AssignFormatorSummary = "Assign Formator";

            /// <summary>Description of AssignFormator.</summary>
            public const string AssignFormatorDescription = "Assigns a Formator to one or more seminarians from a day, closing their previous assignment (Formation Decisions group).";

            /// <summary>Summary of SaveSpiritualDirector.</summary>
            public const string SaveSpiritualDirectorSummary = "Record Spiritual Director";

            /// <summary>Description of SaveSpiritualDirector.</summary>
            public const string SaveSpiritualDirectorDescription = "Records the spiritual director of a seminarian, name and dates only (Admin).";

            /// <summary>Summary of SaveYearLevels.</summary>
            public const string SaveYearLevelsSummary = "Set Year Levels";

            /// <summary>Description of SaveYearLevels.</summary>
            public const string SaveYearLevelsDescription = "Saves the year levels of seminarians, each of his current stage, all or nothing (Admin).";

            /// <summary>Summary of SkipStage.</summary>
            public const string SkipStageSummary = "Change Stage Out Of Order";

            /// <summary>Description of SkipStage.</summary>
            public const string SkipStageDescription = "Moves a seminarian to a stage out of order with a reason and the sponsor's approval (Formation Decisions group).";

            /// <summary>Summary of DecideLeave.</summary>
            public const string DecideLeaveSummary = "Record Sponsor Decision On Leave";

            /// <summary>Description of DecideLeave.</summary>
            public const string DecideLeaveDescription = "Records the sponsor's approval or refusal of the leave that waits for it (Formation Decisions group).";
        }

        /// <summary>
        /// Swagger text of EvaluationController (module 6).
        /// </summary>
        public static class Evaluation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Evaluations: cycles, the Formator's draft, the faculty review with votes, the Admin's recommendation and signature, the release to the sponsor and corrections. A seminarian's spiritual director is excluded from his evaluations.";

            /// <summary>Summary of GetEvaluations.</summary>
            public const string GetEvaluationsSummary = "Get Evaluations";

            /// <summary>Description of GetEvaluations.</summary>
            public const string GetEvaluationsDescription = "Returns one page of the evaluations the caller sees, filtered by cycle and status, searched and sorted on the server.";

            /// <summary>Summary of GetEvaluation.</summary>
            public const string GetEvaluationSummary = "Get Evaluation";

            /// <summary>Description of GetEvaluation.</summary>
            public const string GetEvaluationDescription = "Returns one evaluation with its form, votes, versions, history, completed courses, attached supervisor evaluations and the caller's permissions.";

            /// <summary>Summary of GetEvaluationLookups.</summary>
            public const string GetEvaluationLookupsSummary = "Get Evaluation Lookups";

            /// <summary>Description of GetEvaluationLookups.</summary>
            public const string GetEvaluationLookupsDescription = "Returns the cycles, templates, rating scale, academic years, stages, year levels and, for an Admin with Formation Decisions, the Active seminarians and those with no evaluation in the open cycle.";

            /// <summary>Summary of OpenEvaluationCycle.</summary>
            public const string OpenEvaluationCycleSummary = "Open Evaluation Cycle";

            /// <summary>Description of OpenEvaluationCycle.</summary>
            public const string OpenEvaluationCycleDescription = "Opens a cycle (or extends the open cycle of that name) with a draft per chosen Active seminarian and notifies the seminarians and the Formators (Formation Decisions group).";

            /// <summary>Summary of CreateEvaluationCorrection.</summary>
            public const string CreateEvaluationCorrectionSummary = "Create Correction";

            /// <summary>Description of CreateEvaluationCorrection.</summary>
            public const string CreateEvaluationCorrectionDescription = "Starts a new Draft version of a released evaluation; the sponsor sees both versions (Formation Decisions group).";

            /// <summary>Summary of SaveEvaluationDraft.</summary>
            public const string SaveEvaluationDraftSummary = "Save Draft";

            /// <summary>Description of SaveEvaluationDraft.</summary>
            public const string SaveEvaluationDraftDescription = "Saves the Formator's narratives, ratings and development goals of a Draft or Sent Back evaluation.";

            /// <summary>Summary of SubmitEvaluation.</summary>
            public const string SubmitEvaluationSummary = "Submit For Faculty Review";

            /// <summary>Description of SubmitEvaluation.</summary>
            public const string SubmitEvaluationDescription = "Saves the draft and opens the faculty review once the self-evaluation is submitted or waived.";

            /// <summary>Summary of WaiveSelfEvaluation.</summary>
            public const string WaiveSelfEvaluationSummary = "Waive Self-Evaluation";

            /// <summary>Description of WaiveSelfEvaluation.</summary>
            public const string WaiveSelfEvaluationDescription = "Waives a pending self-evaluation with a reason (Formation Decisions group).";

            /// <summary>Summary of VoteOnEvaluation.</summary>
            public const string VoteOnEvaluationSummary = "Vote";

            /// <summary>Description of VoteOnEvaluation.</summary>
            public const string VoteOnEvaluationDescription = "Records or replaces the caller's vote and comment during an open faculty review (Formators and Faculty).";

            /// <summary>Summary of CloseEvaluationReview.</summary>
            public const string CloseEvaluationReviewSummary = "Close Review";

            /// <summary>Description of CloseEvaluationReview.</summary>
            public const string CloseEvaluationReviewDescription = "Closes the faculty review (Formation Decisions group).";

            /// <summary>Summary of SendEvaluationBack.</summary>
            public const string SendEvaluationBackSummary = "Send Back";

            /// <summary>Description of SendEvaluationBack.</summary>
            public const string SendEvaluationBackDescription = "Sends a reviewed evaluation back to the Formator with a note (Formation Decisions group).";

            /// <summary>Summary of SignEvaluation.</summary>
            public const string SignEvaluationSummary = "Sign Evaluation";

            /// <summary>Description of SignEvaluation.</summary>
            public const string SignEvaluationDescription = "Records the Admin's recommendation and signature; the draft's author cannot sign (Formation Decisions group).";

            /// <summary>Summary of ReleaseEvaluation.</summary>
            public const string ReleaseEvaluationSummary = "Release Evaluation";

            /// <summary>Description of ReleaseEvaluation.</summary>
            public const string ReleaseEvaluationDescription = "Releases a read evaluation to the sponsor when the consent form is signed, and locks it (Formation Decisions group).";
        }

        /// <summary>
        /// Swagger text of AcademicsController (module 7).
        /// </summary>
        public static class Academics
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Academics: semesters, courses, enrollment, grades (no GPA: a grade from the seminary's scale, Pass/Fail, Incomplete or Withdrawn), the semester lock that totals the credits, and transcripts with their release to the sponsor.";

            /// <summary>Summary of GetAcademicLookups.</summary>
            public const string GetAcademicLookupsSummary = "Get Academic Lookups";

            /// <summary>Description of GetAcademicLookups.</summary>
            public const string GetAcademicLookupsDescription = "Returns the semesters, academic years, course areas, Faculty, year levels, grade scale and, for the Administration group, the seminarians in formation.";

            /// <summary>Summary of GetCourses.</summary>
            public const string GetCoursesSummary = "Get Courses";

            /// <summary>Description of GetCourses.</summary>
            public const string GetCoursesDescription = "Returns one page of the courses of a semester the caller sees (an Admin all, a Faculty member his own), searched and sorted on the server.";

            /// <summary>Summary of GetCourse.</summary>
            public const string GetCourseSummary = "Get Course";

            /// <summary>Description of GetCourse.</summary>
            public const string GetCourseDescription = "Returns one course with its enrolled seminarians and their grades.";

            /// <summary>Summary of GetLockPreview.</summary>
            public const string GetLockPreviewSummary = "Get Lock Preview";

            /// <summary>Description of GetLockPreview.</summary>
            public const string GetLockPreviewDescription = "Returns the courses of a semester with missing grades and how many each misses.";

            /// <summary>Summary of GetTranscripts.</summary>
            public const string GetTranscriptsSummary = "Get Transcripts";

            /// <summary>Description of GetTranscripts.</summary>
            public const string GetTranscriptsDescription = "Returns one page of the seminarians with their credits, prerequisites and last release (Admin).";

            /// <summary>Summary of GetTranscript.</summary>
            public const string GetTranscriptSummary = "Get Transcript";

            /// <summary>Description of GetTranscript.</summary>
            public const string GetTranscriptDescription = "Returns the transcript of one seminarian: the locked results by semester, the credits against the prerequisites and the releases (Admin).";

            /// <summary>Summary of AddSemester.</summary>
            public const string AddSemesterSummary = "Set Up Semester";

            /// <summary>Description of AddSemester.</summary>
            public const string AddSemesterDescription = "Sets up a term of an academic year (Administration group).";

            /// <summary>Summary of AddCourse.</summary>
            public const string AddCourseSummary = "Add Course";

            /// <summary>Description of AddCourse.</summary>
            public const string AddCourseDescription = "Adds a course to a semester that is not locked (Administration group).";

            /// <summary>Summary of EnrollSeminarians.</summary>
            public const string EnrollSeminariansSummary = "Enroll Seminarians";

            /// <summary>Description of EnrollSeminarians.</summary>
            public const string EnrollSeminariansDescription = "Enrolls everyone in formation of a year level, or the picked seminarians, in a course (Administration group).";

            /// <summary>Summary of ReleaseTranscript.</summary>
            public const string ReleaseTranscriptSummary = "Release Transcript";

            /// <summary>Description of ReleaseTranscript.</summary>
            public const string ReleaseTranscriptDescription = "Records the release of a transcript to the sponsor when the consent form is signed (Admin).";

            /// <summary>Summary of UpdateCourse.</summary>
            public const string UpdateCourseSummary = "Edit Course";

            /// <summary>Description of UpdateCourse.</summary>
            public const string UpdateCourseDescription = "Changes a course of a semester that is not locked; the grading mode is kept once a grade is entered (Administration group).";

            /// <summary>Summary of SaveGrades.</summary>
            public const string SaveGradesSummary = "Save Grades";

            /// <summary>Description of SaveGrades.</summary>
            public const string SaveGradesDescription = "Saves, or submits, the grades of a course (its Faculty member or an Admin) until the semester is locked.";

            /// <summary>Summary of LockSemester.</summary>
            public const string LockSemesterSummary = "Lock Semester";

            /// <summary>Description of LockSemester.</summary>
            public const string LockSemesterDescription = "Locks a semester and totals the credits; missing grades block it unless marked Incomplete (Administration group).";

            /// <summary>Summary of RemoveEnrollment.</summary>
            public const string RemoveEnrollmentSummary = "Remove Enrollment";

            /// <summary>Description of RemoveEnrollment.</summary>
            public const string RemoveEnrollmentDescription = "Removes a seminarian from a course of a semester that is not locked (Administration group).";
        }

        /// <summary>
        /// Swagger text of InternshipController (module 8).
        /// </summary>
        public static class Internship
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Internships: the sites, the placements and their steps (proposed, the sponsor's site approval, started, the final supervisor evaluation, reviewed), weekly hours and supervisor evaluations.";

            /// <summary>Summary of GetInternshipLookups.</summary>
            public const string GetInternshipLookupsSummary = "Get Internship Lookups";

            /// <summary>Description of GetInternshipLookups.</summary>
            public const string GetInternshipLookupsDescription = "Returns the active sites, placement types, rating scale and, for the Administration group, the Active seminarians.";

            /// <summary>Summary of GetSites.</summary>
            public const string GetSitesSummary = "Get Sites";

            /// <summary>Description of GetSites.</summary>
            public const string GetSitesDescription = "Returns one page of the internship sites, searched and sorted on the server.";

            /// <summary>Summary of GetPlacements.</summary>
            public const string GetPlacementsSummary = "Get Placements";

            /// <summary>Description of GetPlacements.</summary>
            public const string GetPlacementsDescription = "Returns one page of the placements the caller sees (an Admin all, a Formator his seminarians'), filtered by status and seminarian, searched and sorted on the server.";

            /// <summary>Summary of GetPlacement.</summary>
            public const string GetPlacementSummary = "Get Placement";

            /// <summary>Description of GetPlacement.</summary>
            public const string GetPlacementDescription = "Returns one placement with its weekly logs, supervisor evaluations and history.";

            /// <summary>Summary of AddSite.</summary>
            public const string AddSiteSummary = "Add Site";

            /// <summary>Description of AddSite.</summary>
            public const string AddSiteDescription = "Adds an internship site with its default type and supervisor (Administration group).";

            /// <summary>Summary of AddPlacement.</summary>
            public const string AddPlacementSummary = "Add Placement";

            /// <summary>Description of AddPlacement.</summary>
            public const string AddPlacementDescription = "Proposes a placement; it waits for the sponsor's site approval (Administration group).";

            /// <summary>Summary of UpdateSite.</summary>
            public const string UpdateSiteSummary = "Edit Site";

            /// <summary>Description of UpdateSite.</summary>
            public const string UpdateSiteDescription = "Changes an internship site (Administration group).";

            /// <summary>Summary of UpdatePlacement.</summary>
            public const string UpdatePlacementSummary = "Edit Placement";

            /// <summary>Description of UpdatePlacement.</summary>
            public const string UpdatePlacementDescription = "Changes a placement while it is Proposed (Administration group).";

            /// <summary>Summary of RecordSiteApproval.</summary>
            public const string RecordSiteApprovalSummary = "Record Site Approval";

            /// <summary>Description of RecordSiteApproval.</summary>
            public const string RecordSiteApprovalDescription = "Records the sponsor's approval of the site, given outside the portal (Administration group).";

            /// <summary>Summary of StartPlacement.</summary>
            public const string StartPlacementSummary = "Start Placement";

            /// <summary>Description of StartPlacement.</summary>
            public const string StartPlacementDescription = "Starts an approved placement and opens its mid-point and final supervisor evaluations (Administration group).";

            /// <summary>Summary of ConfirmWeek.</summary>
            public const string ConfirmWeekSummary = "Confirm Week";

            /// <summary>Description of ConfirmWeek.</summary>
            public const string ConfirmWeekDescription = "Confirms a logged week for a supervisor without a login (Administration group).";

            /// <summary>Summary of RecordSupervisorEvaluation.</summary>
            public const string RecordSupervisorEvaluationSummary = "Record Supervisor Evaluation";

            /// <summary>Description of RecordSupervisorEvaluation.</summary>
            public const string RecordSupervisorEvaluationDescription = "Records a mid-point or final supervisor evaluation received outside the portal; the final moves the placement to Final Submitted (Administration group).";

            /// <summary>Summary of ReviewPlacement.</summary>
            public const string ReviewPlacementSummary = "Mark Reviewed";

            /// <summary>Description of ReviewPlacement.</summary>
            public const string ReviewPlacementDescription = "Marks the final supervisor evaluation reviewed and can attach it to the seminarian's open annual evaluation (Administration group).";
        }

        /// <summary>
        /// Swagger text of DashboardController (module 1).
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Dashboard: the figures, seminarians by stage, admissions by month, staff, tasks and recent activity of the entered seminary.";

            /// <summary>Summary of GetDashboard.</summary>
            public const string GetDashboardSummary = "Get Dashboard";

            /// <summary>Description of GetDashboard.</summary>
            public const string GetDashboardDescription = "Returns the Dashboard of the entered seminary in one call (read only; data only for an active staff member).";
        }

        /// <summary>
        /// Swagger text of MilestoneController (module 9).
        /// </summary>
        public static class Milestone
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Milestones: petitions for Candidacy, Lector, Acolyte, Diaconate and Priesthood with their canonical checks, the faculty vote, the recommendation to the sponsor, the sponsor's decision and the ceremony.";

            /// <summary>Summary of GetMilestoneLookups.</summary>
            public const string GetMilestoneLookupsSummary = "Get Milestone Lookups";

            /// <summary>Description of GetMilestoneLookups.</summary>
            public const string GetMilestoneLookupsDescription = "Returns what the caller may do and, for an Admin with Formation Decisions, the Active seminarians.";

            /// <summary>Summary of GetPetitions.</summary>
            public const string GetPetitionsSummary = "Get Petitions";

            /// <summary>Description of GetPetitions.</summary>
            public const string GetPetitionsDescription = "Returns one page of the petitions the caller sees, filtered by milestone and status, searched and sorted on the server.";

            /// <summary>Summary of GetPetition.</summary>
            public const string GetPetitionSummary = "Get Petition";

            /// <summary>Description of GetPetition.</summary>
            public const string GetPetitionDescription = "Returns one petition with its canonical checks (computed now), votes and history.";

            /// <summary>Summary of AddPetition.</summary>
            public const string AddPetitionSummary = "Add Petition";

            /// <summary>Description of AddPetition.</summary>
            public const string AddPetitionDescription = "Enters a paper petition for a seminarian (Formation Decisions group).";

            /// <summary>Summary of SavePetitionDetails.</summary>
            public const string SavePetitionDetailsSummary = "Save Petition Details";

            /// <summary>Description of SavePetitionDetails.</summary>
            public const string SavePetitionDetailsDescription = "Saves the planned day, the letter and the documents the canonical checks need (Formation Decisions group).";

            /// <summary>Summary of OpenPetitionVoting.</summary>
            public const string OpenPetitionVotingSummary = "Open Voting";

            /// <summary>Description of OpenPetitionVoting.</summary>
            public const string OpenPetitionVotingDescription = "Opens the faculty vote on a petition and notifies the voters (Formation Decisions group).";

            /// <summary>Summary of VoteOnPetition.</summary>
            public const string VoteOnPetitionSummary = "Vote";

            /// <summary>Description of VoteOnPetition.</summary>
            public const string VoteOnPetitionDescription = "Records or replaces the caller's vote; the seminarian's spiritual director cannot vote (Formators and Faculty).";

            /// <summary>Summary of SendPetitionToSponsor.</summary>
            public const string SendPetitionToSponsorSummary = "Send To Sponsor";

            /// <summary>Description of SendPetitionToSponsor.</summary>
            public const string SendPetitionToSponsorDescription = "Records the recommendation and sends the petition to the sponsor when every canonical check passes (Formation Decisions group).";

            /// <summary>Summary of RecordPetitionDecision.</summary>
            public const string RecordPetitionDecisionSummary = "Record Decision";

            /// <summary>Description of RecordPetitionDecision.</summary>
            public const string RecordPetitionDecisionDescription = "Records the sponsor's decision, given outside the portal (Formation Decisions group).";

            /// <summary>Summary of RecordCeremony.</summary>
            public const string RecordCeremonySummary = "Record Ceremony";

            /// <summary>Description of RecordCeremony.</summary>
            public const string RecordCeremonyDescription = "Records the ceremony of a called petition with the ordaining bishop and the dimissorial letter when needed (Formation Decisions group).";
        }
    }
}
