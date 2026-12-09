namespace CatholicConnect.Institution.API.Constants
{
    /// <summary>
    /// Swagger text of the Institution microservice (the Institution portal). The controller descriptions are used in <c>[SwaggerTag(...)]</c>; the operation summary and
    /// description pairs (<c>{Action}Summary</c>, a few words, and <c>{Action}Description</c>, one sentence) in <c>[SwaggerOperation(...)]</c> on every action, grouped in nested
    /// classes per feature.
    /// </summary>
    public static class InstitutionSwaggerOperationDocs
    {
        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Sign-in of the Institution portal: e-mail and password, CFR launch, Choose Your Institution, the session, forgot and set password, change password.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Signs an Institution portal account in with e-mail and password; an account with several institutions gets the choice token and the list.";

            /// <summary>Summary of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchSummary = "Sign in from CFR";

            /// <summary>Description of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchDescription = "Exchanges the one-time CFR launch code and signs the account in to the institution the launch names.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Forgot password";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Mails a one-time link to set a new password when the e-mail belongs to an account; the answer is always the same.";

            /// <summary>Summary of SetPassword.</summary>
            public const string SetPasswordSummary = "Set password";

            /// <summary>Description of SetPassword.</summary>
            public const string SetPasswordDescription = "Sets the password with the token of an invitation or forgot-password link; the token works once.";

            /// <summary>Summary of GetInstitutions.</summary>
            public const string GetInstitutionsSummary = "Institutions of the account";

            /// <summary>Description of GetInstitutions.</summary>
            public const string GetInstitutionsDescription = "Returns the institutions the signed-in account may open, for Choose Your Institution.";

            /// <summary>Summary of SelectInstitution.</summary>
            public const string SelectInstitutionSummary = "Choose an institution";

            /// <summary>Description of SelectInstitution.</summary>
            public const string SelectInstitutionDescription = "Issues the token of the chosen institution when the account holds an active access to it.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in account, its role and its menu in the institution of its token.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in account's password after checking the current one.";
        }

        /// <summary>
        /// Swagger text of ProfileController.
        /// </summary>
        public static class Profile
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "My Profile of the signed-in Institution portal account.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "My profile";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the signed-in account's names, e-mail, role and job role in the institution of its token.";

            /// <summary>Summary of UpdateProfile.</summary>
            public const string UpdateProfileSummary = "Update my profile";

            /// <summary>Description of UpdateProfile.</summary>
            public const string UpdateProfileDescription = "Updates the signed-in account's first and last name; the e-mail is the login and does not change.";
        }

        /// <summary>
        /// Swagger text of MenuController.
        /// </summary>
        public static class Menu
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The menu of the signed-in account in its institution.";

            /// <summary>Summary of GetMenu.</summary>
            public const string GetMenuSummary = "Menu";

            /// <summary>Description of GetMenu.</summary>
            public const string GetMenuDescription = "Returns the menu entries the signed-in account may open in its institution, with View or Manage access.";
        }

        /// <summary>
        /// Swagger text of InstitutionController.
        /// </summary>
        public static class Institution
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Institution Profile of the signed-in institution: the owner fields read only, the institution's own fields and its logo.";

            /// <summary>Summary of GetInstitutionProfile.</summary>
            public const string GetInstitutionProfileSummary = "Institution profile";

            /// <summary>Description of GetInstitutionProfile.</summary>
            public const string GetInstitutionProfileDescription = "Returns the institution of the token with its owner fields (read only), its own fields and its supporting parishes.";

            /// <summary>Summary of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsSummary = "Profile form lists";

            /// <summary>Description of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsDescription = "Returns the active countries and states of the Institution Profile form.";

            /// <summary>Summary of GetInstitutionLogo.</summary>
            public const string GetInstitutionLogoSummary = "Institution logo";

            /// <summary>Description of GetInstitutionLogo.</summary>
            public const string GetInstitutionLogoDescription = "Returns the logo of the institution as a PNG or JPEG image; 404 when there is none.";

            /// <summary>Summary of UpdateInstitutionProfile.</summary>
            public const string UpdateInstitutionProfileSummary = "Update institution profile";

            /// <summary>Description of UpdateInstitutionProfile.</summary>
            public const string UpdateInstitutionProfileDescription = "Saves the address, contact details, motto, vision, mission and logo of the institution; the owner fields cannot be changed here.";
        }

        /// <summary>
        /// Swagger text of JobRoleController.
        /// </summary>
        public static class JobRole
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The job roles the institution keeps for its staff (positions such as Principal or Nurse), each with a shared category.";

            /// <summary>Summary of GetJobRoles.</summary>
            public const string GetJobRolesSummary = "Job roles";

            /// <summary>Description of GetJobRoles.</summary>
            public const string GetJobRolesDescription = "Returns one page of the institution's job roles, searched, sorted and filtered on the server.";

            /// <summary>Summary of GetJobRoleById.</summary>
            public const string GetJobRoleByIdSummary = "Job role";

            /// <summary>Description of GetJobRoleById.</summary>
            public const string GetJobRoleByIdDescription = "Returns one job role of the institution.";

            /// <summary>Summary of GetJobRoleOptions.</summary>
            public const string GetJobRoleOptionsSummary = "Active job roles";

            /// <summary>Description of GetJobRoleOptions.</summary>
            public const string GetJobRoleOptionsDescription = "Returns the institution's active job roles for the staff form (needs the Staff right).";

            /// <summary>Summary of GetJobRoleCategories.</summary>
            public const string GetJobRoleCategoriesSummary = "Job role categories";

            /// <summary>Description of GetJobRoleCategories.</summary>
            public const string GetJobRoleCategoriesDescription = "Returns the shared job role categories.";

            /// <summary>Summary of SaveJobRole.</summary>
            public const string SaveJobRoleSummary = "Add job role";

            /// <summary>Description of SaveJobRole.</summary>
            public const string SaveJobRoleDescription = "Adds a job role; the name must be unique among the institution's roles.";

            /// <summary>Summary of UpdateJobRole.</summary>
            public const string UpdateJobRoleSummary = "Update job role";

            /// <summary>Description of UpdateJobRole.</summary>
            public const string UpdateJobRoleDescription = "Renames, recategorises, reorders, activates or deactivates a job role; a seeded role keeps its system code.";

            /// <summary>Summary of DeleteJobRole.</summary>
            public const string DeleteJobRoleSummary = "Delete job role";

            /// <summary>Description of DeleteJobRole.</summary>
            public const string DeleteJobRoleDescription = "Deletes a job role that no current staff member holds; a role in use can only be deactivated.";
        }

        /// <summary>
        /// Swagger text of InstitutionDocumentController.
        /// </summary>
        public static class InstitutionDocument
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The documents of the institution: charters, recognition decrees, agreements, licences and certificates (PDF, JPEG or PNG up to 5 MB).";

            /// <summary>Summary of GetDocuments.</summary>
            public const string GetDocumentsSummary = "Documents";

            /// <summary>Description of GetDocuments.</summary>
            public const string GetDocumentsDescription = "Returns one page of the institution's documents, searched, sorted and filtered on the server.";

            /// <summary>Summary of GetDocumentById.</summary>
            public const string GetDocumentByIdSummary = "Document";

            /// <summary>Description of GetDocumentById.</summary>
            public const string GetDocumentByIdDescription = "Returns one document of the institution with its notes.";

            /// <summary>Summary of GetDocumentTypes.</summary>
            public const string GetDocumentTypesSummary = "Document types";

            /// <summary>Description of GetDocumentTypes.</summary>
            public const string GetDocumentTypesDescription = "Returns the shared document types.";

            /// <summary>Summary of GetDocumentFile.</summary>
            public const string GetDocumentFileSummary = "Download document";

            /// <summary>Description of GetDocumentFile.</summary>
            public const string GetDocumentFileDescription = "Returns the file of one document of the institution.";

            /// <summary>Summary of SaveDocument.</summary>
            public const string SaveDocumentSummary = "Upload document";

            /// <summary>Description of SaveDocument.</summary>
            public const string SaveDocumentDescription = "Uploads a PDF, JPEG or PNG document of at most 5 MB with its type, title and dates.";

            /// <summary>Summary of UpdateDocument.</summary>
            public const string UpdateDocumentSummary = "Update document";

            /// <summary>Description of UpdateDocument.</summary>
            public const string UpdateDocumentDescription = "Changes the type, title, dates and notes of a document; the file is not replaced.";

            /// <summary>Summary of DeleteDocument.</summary>
            public const string DeleteDocumentSummary = "Delete document";

            /// <summary>Description of DeleteDocument.</summary>
            public const string DeleteDocumentDescription = "Deletes a document of the institution and its stored file.";
        }

        /// <summary>
        /// Swagger text of StaffController.
        /// </summary>
        public static class Staff
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff of the institution: entered people and people picked from the diocese, their job roles and history, Can Sign In and the Admin flag.";

            /// <summary>Summary of GetStaffList.</summary>
            public const string GetStaffListSummary = "Staff list";

            /// <summary>Description of GetStaffList.</summary>
            public const string GetStaffListDescription = "Returns one page of the institution's staff with the status, job role and source filters.";

            /// <summary>Summary of GetStaff.</summary>
            public const string GetStaffSummary = "Staff row";

            /// <summary>Description of GetStaff.</summary>
            public const string GetStaffDescription = "Returns one staff row and the person's role history in the institution.";

            /// <summary>Summary of GetStaffPeople.</summary>
            public const string GetStaffPeopleSummary = "Person search";

            /// <summary>Description of GetStaffPeople.</summary>
            public const string GetStaffPeopleDescription = "Searches the parish members, pastors or religious of the institution's diocese for the staff form.";

            /// <summary>Summary of SaveStaff.</summary>
            public const string SaveStaffSummary = "Add staff";

            /// <summary>Description of SaveStaff.</summary>
            public const string SaveStaffDescription = "Adds a staff row for an entered person or a person picked from the diocese.";

            /// <summary>Summary of UpdateStaff.</summary>
            public const string UpdateStaffSummary = "Update staff";

            /// <summary>Description of UpdateStaff.</summary>
            public const string UpdateStaffDescription = "Updates a current staff row; a new job role ends the row and starts a new one, so the history is kept.";

            /// <summary>Summary of EndStaff.</summary>
            public const string EndStaffSummary = "End staff row";

            /// <summary>Description of EndStaff.</summary>
            public const string EndStaffDescription = "Ends a current staff row; the login is switched off when the person has no other current row.";

            /// <summary>Summary of SetStaffSignIn.</summary>
            public const string SetStaffSignInSummary = "Can Sign In";

            /// <summary>Description of SetStaffSignIn.</summary>
            public const string SetStaffSignInDescription = "Switches the sign-in of a staff person on (account and invitation) or off; Institution Admin only.";

            /// <summary>Summary of SetStaffAdmin.</summary>
            public const string SetStaffAdminSummary = "Admin flag";

            /// <summary>Description of SetStaffAdmin.</summary>
            public const string SetStaffAdminDescription = "Marks or unmarks a staff row as Institution Admin; at least one active Admin remains.";

            /// <summary>Summary of DeleteStaff.</summary>
            public const string DeleteStaffSummary = "Delete staff row";

            /// <summary>Description of DeleteStaff.</summary>
            public const string DeleteStaffDescription = "Deletes a staff row entered by mistake.";
        }

        /// <summary>
        /// Swagger text of StaffImportController.
        /// </summary>
        public static class StaffImport
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Import Staff: the Excel template, the check of an upload and the confirm that saves the valid rows.";

            /// <summary>Summary of GetStaffTemplate.</summary>
            public const string GetStaffTemplateSummary = "Import template";

            /// <summary>Description of GetStaffTemplate.</summary>
            public const string GetStaffTemplateDescription = "Returns the Import Staff Excel template with the institution's active job roles.";

            /// <summary>Summary of ValidateStaffImport.</summary>
            public const string ValidateStaffImportSummary = "Check import";

            /// <summary>Description of ValidateStaffImport.</summary>
            public const string ValidateStaffImportDescription = "Reads an uploaded workbook and returns the errors of every row without saving anything.";

            /// <summary>Summary of CommitStaffImport.</summary>
            public const string CommitStaffImportSummary = "Confirm import";

            /// <summary>Description of CommitStaffImport.</summary>
            public const string CommitStaffImportDescription = "Checks the workbook again, saves every row without an error and invites the rows with Can Sign In.";
        }

        /// <summary>
        /// Swagger text of StaffAccessController.
        /// </summary>
        public static class StaffAccess
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Access tab of a staff person: None, View or Manage on each module the Institution Admin may give.";

            /// <summary>Summary of GetStaffAccess.</summary>
            public const string GetStaffAccessSummary = "Staff access";

            /// <summary>Description of GetStaffAccess.</summary>
            public const string GetStaffAccessDescription = "Returns the access of a staff person on each grantable module; Institution Admin only.";

            /// <summary>Summary of SaveStaffAccess.</summary>
            public const string SaveStaffAccessSummary = "Save staff access";

            /// <summary>Description of SaveStaffAccess.</summary>
            public const string SaveStaffAccessDescription = "Saves the access of a staff person on the grantable modules; Institution Admin only.";
        }

        /// <summary>
        /// Swagger text of DashboardController.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The dashboard of the Institution portal.";

            /// <summary>Summary of GetDashboard.</summary>
            public const string GetDashboardSummary = "Dashboard";

            /// <summary>Description of GetDashboard.</summary>
            public const string GetDashboardDescription = "Returns the counts of the institution: current staff, staff who can sign in, documents and those expiring within 90 days, job roles.";
        }

        /// <summary>
        /// Swagger text of SafeEnvironmentController (phase IN5).
        /// </summary>
        public static class SafeEnvironment
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The safe-environment record of a staff person: background check, training, renewal date, status and a copy of the proof.";

            /// <summary>Summary of GetSafeEnvironment.</summary>
            public const string GetSafeEnvironmentSummary = "Safe environment";

            /// <summary>Description of GetSafeEnvironment.</summary>
            public const string GetSafeEnvironmentDescription = "Returns the safe-environment record of a staff person and its status (Compliant, Due Soon, Expired, Not Cleared).";

            /// <summary>Summary of GetSafeEnvironmentFile.</summary>
            public const string GetSafeEnvironmentFileSummary = "Download safe-environment copy";

            /// <summary>Description of GetSafeEnvironmentFile.</summary>
            public const string GetSafeEnvironmentFileDescription = "Returns the stored copy of a safe-environment record.";

            /// <summary>Summary of SaveSafeEnvironment.</summary>
            public const string SaveSafeEnvironmentSummary = "Add safe environment";

            /// <summary>Description of SaveSafeEnvironment.</summary>
            public const string SaveSafeEnvironmentDescription = "Adds the safe-environment record of a staff person, with an optional PDF, JPEG or PNG copy of at most 5 MB.";

            /// <summary>Summary of UpdateSafeEnvironment.</summary>
            public const string UpdateSafeEnvironmentSummary = "Update safe environment";

            /// <summary>Description of UpdateSafeEnvironment.</summary>
            public const string UpdateSafeEnvironmentDescription = "Changes a safe-environment record; a new copy replaces the old one.";

            /// <summary>Summary of DeleteSafeEnvironment.</summary>
            public const string DeleteSafeEnvironmentSummary = "Delete safe environment";

            /// <summary>Description of DeleteSafeEnvironment.</summary>
            public const string DeleteSafeEnvironmentDescription = "Deletes a safe-environment record and its copy.";
        }

        /// <summary>
        /// Swagger text of StaffCredentialController (phase IN5).
        /// </summary>
        public static class StaffCredential
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The licences, certifications and catechist certifications of a staff person, with expiry dates and copies.";

            /// <summary>Summary of GetStaffCredentials.</summary>
            public const string GetStaffCredentialsSummary = "Licences and certifications";

            /// <summary>Description of GetStaffCredentials.</summary>
            public const string GetStaffCredentialsDescription = "Returns one page of the licences and certifications of a staff person, of one kind or all.";

            /// <summary>Summary of GetStaffCredentialById.</summary>
            public const string GetStaffCredentialByIdSummary = "Licence or certification";

            /// <summary>Description of GetStaffCredentialById.</summary>
            public const string GetStaffCredentialByIdDescription = "Returns one licence or certification with its notes.";

            /// <summary>Summary of GetCredentialTypes.</summary>
            public const string GetCredentialTypesSummary = "Credential types";

            /// <summary>Description of GetCredentialTypes.</summary>
            public const string GetCredentialTypesDescription = "Returns the active types of a kind of licence or certification.";

            /// <summary>Summary of GetStaffCredentialFile.</summary>
            public const string GetStaffCredentialFileSummary = "Download credential copy";

            /// <summary>Description of GetStaffCredentialFile.</summary>
            public const string GetStaffCredentialFileDescription = "Returns the stored copy of a licence or certification.";

            /// <summary>Summary of SaveStaffCredential.</summary>
            public const string SaveStaffCredentialSummary = "Add licence or certification";

            /// <summary>Description of SaveStaffCredential.</summary>
            public const string SaveStaffCredentialDescription = "Adds a licence, certification or catechist certification of a staff person, with an optional copy.";

            /// <summary>Summary of UpdateStaffCredential.</summary>
            public const string UpdateStaffCredentialSummary = "Update licence or certification";

            /// <summary>Description of UpdateStaffCredential.</summary>
            public const string UpdateStaffCredentialDescription = "Changes a licence or certification; a new copy replaces the old one.";

            /// <summary>Summary of DeleteStaffCredential.</summary>
            public const string DeleteStaffCredentialSummary = "Delete licence or certification";

            /// <summary>Description of DeleteStaffCredential.</summary>
            public const string DeleteStaffCredentialDescription = "Deletes a licence or certification and its copy.";
        }

        /// <summary>
        /// Swagger text of StaffRecognitionController (phase IN5).
        /// </summary>
        public static class StaffRecognition
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The role history, years of service and recognitions of a staff person, with the milestone suggestions.";

            /// <summary>Summary of GetServiceRecord.</summary>
            public const string GetServiceRecordSummary = "Service record";

            /// <summary>Description of GetServiceRecord.</summary>
            public const string GetServiceRecordDescription = "Returns the role history, the years of service (gaps excluded) and the milestones reached and not yet awarded.";

            /// <summary>Summary of GetStaffRecognitions.</summary>
            public const string GetStaffRecognitionsSummary = "Recognitions";

            /// <summary>Description of GetStaffRecognitions.</summary>
            public const string GetStaffRecognitionsDescription = "Returns one page of the recognitions of a staff person.";

            /// <summary>Summary of GetStaffRecognitionById.</summary>
            public const string GetStaffRecognitionByIdSummary = "Recognition";

            /// <summary>Description of GetStaffRecognitionById.</summary>
            public const string GetStaffRecognitionByIdDescription = "Returns one recognition with its note.";

            /// <summary>Summary of SaveStaffRecognition.</summary>
            public const string SaveStaffRecognitionSummary = "Add recognition";

            /// <summary>Description of SaveStaffRecognition.</summary>
            public const string SaveStaffRecognitionDescription = "Records a recognition of a staff person, or confirms a suggested milestone.";

            /// <summary>Summary of UpdateStaffRecognition.</summary>
            public const string UpdateStaffRecognitionSummary = "Update recognition";

            /// <summary>Description of UpdateStaffRecognition.</summary>
            public const string UpdateStaffRecognitionDescription = "Changes a recognition.";

            /// <summary>Summary of DeleteStaffRecognition.</summary>
            public const string DeleteStaffRecognitionSummary = "Delete recognition";

            /// <summary>Description of DeleteStaffRecognition.</summary>
            public const string DeleteStaffRecognitionDescription = "Deletes a recognition.";
        }

        /// <summary>
        /// Swagger text of StaffExitController (the Exit tab of Staff Details, IN5).
        /// </summary>
        public static class StaffExit
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The exit of a staff person: recording it ends every current role of the person here and switches the sign in off.";

            /// <summary>Summary of GetStaffExit.</summary>
            public const string GetStaffExitSummary = "Exit";

            /// <summary>Description of GetStaffExit.</summary>
            public const string GetStaffExitDescription = "Returns the newest exit of a staff person and whether the person still has a current role here.";

            /// <summary>Summary of GetExitReasons.</summary>
            public const string GetExitReasonsSummary = "Exit reasons";

            /// <summary>Description of GetExitReasons.</summary>
            public const string GetExitReasonsDescription = "Returns the active exit reasons.";

            /// <summary>Summary of SaveStaffExit.</summary>
            public const string SaveStaffExitSummary = "Record exit";

            /// <summary>Description of SaveStaffExit.</summary>
            public const string SaveStaffExitDescription = "Records the exit of a staff person, ends every current role of the person here and switches the sign in off, in one transaction.";

            /// <summary>Summary of UpdateStaffExit.</summary>
            public const string UpdateStaffExitSummary = "Update exit";

            /// <summary>Description of UpdateStaffExit.</summary>
            public const string UpdateStaffExitDescription = "Changes the reason, the rehire flag and the note of an exit; the date is kept.";
        }

        /// <summary>
        /// Swagger text of ComplianceRenewalController (phase IN5).
        /// </summary>
        public static class ComplianceRenewal
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Compliance Renewals list and dashboard card: safe-environment renewals and expiring licences and certifications of the current staff.";

            /// <summary>Summary of GetComplianceRenewals.</summary>
            public const string GetComplianceRenewalsSummary = "Compliance renewals";

            /// <summary>Description of GetComplianceRenewals.</summary>
            public const string GetComplianceRenewalsDescription = "Returns one page of the items to renew, filtered by window (overdue, 30, 60, 90 days) and kind.";

            /// <summary>Summary of GetComplianceSummary.</summary>
            public const string GetComplianceSummarySummary = "Compliance summary";

            /// <summary>Description of GetComplianceSummary.</summary>
            public const string GetComplianceSummaryDescription = "Returns the counts of the Compliance Renewals dashboard card.";
        }
    }
}
