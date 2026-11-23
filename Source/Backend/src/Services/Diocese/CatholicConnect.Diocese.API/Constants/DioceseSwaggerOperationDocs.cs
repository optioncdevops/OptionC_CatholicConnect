namespace CatholicConnect.Diocese.API.Constants
{
    /// <summary>
    /// Swagger text of the Diocese microservice, one nested class per feature: the controller description used in
    /// <c>[SwaggerTag(...)]</c> and a <c>{Action}Summary</c> / <c>{Action}Description</c> pair per action used in <c>[SwaggerOperation(...)]</c>.
    /// </summary>
    public static class DioceseSwaggerOperationDocs
    {
        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of diocese users: access token, session, role switch, password change and the forgot / reset password flow.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of a diocese user and returns the access token, the user, the roles and the menu.";

            /// <summary>Summary of SwitchRole.</summary>
            public const string SwitchRoleSummary = "Switch role";

            /// <summary>Description of SwitchRole.</summary>
            public const string SwitchRoleDescription = "Issues a new access token and menu for another role the signed-in user holds.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in user, the roles and the menu of the current role, read fresh from the database.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in user's password after checking the current one.";

            /// <summary>Summary of ConsumeLoginTransfer.</summary>
            public const string ConsumeLoginTransferSummary = "Sign in with a transfer";

            /// <summary>Description of ConsumeLoginTransfer.</summary>
            public const string ConsumeLoginTransferDescription = "Signs in as the administrator of a diocese with the one-time transfer an Acutis administrator made; the transfer works once, expires after two minutes and is only valid for this portal.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Forgot password";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Mails a one-time reset link when the e-mail belongs to an account that may sign in; the answer is the same neutral message either way, and the link is never part of the answer.";

            /// <summary>Summary of ResetPassword.</summary>
            public const string ResetPasswordSummary = "Reset password";

            /// <summary>Description of ResetPassword.</summary>
            public const string ResetPasswordDescription = "Sets a new password with the token of a reset link; the token works once and expires after 30 minutes.";
        }

        /// <summary>
        /// Swagger text of DioceseController.
        /// </summary>
        public static class Diocese
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The details of the signed-in user's diocese.";

            /// <summary>Summary of GetDiocese.</summary>
            public const string GetDioceseSummary = "Get diocese";

            /// <summary>Description of GetDiocese.</summary>
            public const string GetDioceseDescription = "Returns the details of the signed-in user's diocese.";

            /// <summary>Summary of GetDioceseOptions.</summary>
            public const string GetDioceseOptionsSummary = "Get diocese form lists";

            /// <summary>Description of GetDioceseOptions.</summary>
            public const string GetDioceseOptionsDescription = "Returns the bishops, pastors, countries and states the diocese details form chooses from.";

            /// <summary>Summary of UpdateDiocese.</summary>
            public const string UpdateDioceseSummary = "Update diocese";

            /// <summary>Description of UpdateDiocese.</summary>
            public const string UpdateDioceseDescription = "Saves the details of the signed-in user's diocese.";
        }

        /// <summary>
        /// Swagger text of VicariateController.
        /// </summary>
        public static class Vicariate
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The vicariates of the signed-in user's diocese.";

            /// <summary>Summary of GetVicariates.</summary>
            public const string GetVicariatesSummary = "List vicariates";

            /// <summary>Description of GetVicariates.</summary>
            public const string GetVicariatesDescription = "Returns one page of the diocese's vicariates, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetVicariate.</summary>
            public const string GetVicariateSummary = "Get vicariate";

            /// <summary>Description of GetVicariate.</summary>
            public const string GetVicariateDescription = "Returns one vicariate of the diocese.";

            /// <summary>Summary of GetVicariateOptions.</summary>
            public const string GetVicariateOptionsSummary = "Get vicariate form lists";

            /// <summary>Description of GetVicariateOptions.</summary>
            public const string GetVicariateOptionsDescription = "Returns the pastors who can be vicar and whether the diocese generates vicariate ids.";

            /// <summary>Summary of SaveVicariate.</summary>
            public const string SaveVicariateSummary = "Add vicariate";

            /// <summary>Description of SaveVicariate.</summary>
            public const string SaveVicariateDescription = "Adds a vicariate to the diocese.";

            /// <summary>Summary of UpdateVicariate.</summary>
            public const string UpdateVicariateSummary = "Update vicariate";

            /// <summary>Description of UpdateVicariate.</summary>
            public const string UpdateVicariateDescription = "Saves the changes to a vicariate of the diocese.";

            /// <summary>Summary of DeleteVicariate.</summary>
            public const string DeleteVicariateSummary = "Delete vicariate";

            /// <summary>Description of DeleteVicariate.</summary>
            public const string DeleteVicariateDescription = "Deletes a vicariate of the diocese.";
        }

        /// <summary>
        /// Swagger text of InstituteController.
        /// </summary>
        public static class Institute
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The religious institutes of the signed-in user's diocese.";

            /// <summary>Summary of GetInstitutes.</summary>
            public const string GetInstitutesSummary = "List institutes";

            /// <summary>Description of GetInstitutes.</summary>
            public const string GetInstitutesDescription = "Returns one page of the diocese's institutes, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetInstitute.</summary>
            public const string GetInstituteSummary = "Get institute";

            /// <summary>Description of GetInstitute.</summary>
            public const string GetInstituteDescription = "Returns one institute of the diocese.";

            /// <summary>Summary of SaveInstitute.</summary>
            public const string SaveInstituteSummary = "Add institute";

            /// <summary>Description of SaveInstitute.</summary>
            public const string SaveInstituteDescription = "Adds an institute to the diocese; the id and the name must be unused in the diocese.";

            /// <summary>Summary of UpdateInstitute.</summary>
            public const string UpdateInstituteSummary = "Update institute";

            /// <summary>Description of UpdateInstitute.</summary>
            public const string UpdateInstituteDescription = "Saves the changes to an institute of the diocese.";

            /// <summary>Summary of DeleteInstitute.</summary>
            public const string DeleteInstituteSummary = "Delete institute";

            /// <summary>Description of DeleteInstitute.</summary>
            public const string DeleteInstituteDescription = "Deletes an institute of the diocese.";
        }
        /// <summary>
        /// Swagger text of ProgramController.
        /// </summary>
        public static class Program
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The programs of the signed-in user's diocese.";

            /// <summary>Summary of GetPrograms.</summary>
            public const string GetProgramsSummary = "List programs";

            /// <summary>Description of GetPrograms.</summary>
            public const string GetProgramsDescription = "Returns one page of the diocese's programs, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetProgram.</summary>
            public const string GetProgramSummary = "Get program";

            /// <summary>Description of GetProgram.</summary>
            public const string GetProgramDescription = "Returns one program of the diocese.";

            /// <summary>Summary of SaveProgram.</summary>
            public const string SaveProgramSummary = "Add program";

            /// <summary>Description of SaveProgram.</summary>
            public const string SaveProgramDescription = "Adds a program to the diocese; the name must be unused in the diocese.";

            /// <summary>Summary of UpdateProgram.</summary>
            public const string UpdateProgramSummary = "Update program";

            /// <summary>Description of UpdateProgram.</summary>
            public const string UpdateProgramDescription = "Saves the changes to a program of the diocese.";

            /// <summary>Summary of DeleteProgram.</summary>
            public const string DeleteProgramSummary = "Delete program";

            /// <summary>Description of DeleteProgram.</summary>
            public const string DeleteProgramDescription = "Deletes a program of the diocese; refused while the program has activities.";
        }

        /// <summary>
        /// Swagger text of the activity controllers (one per owner kind, sharing one set of actions).
        /// </summary>
        public static class Activity
        {
            /// <summary>Text shown under the association activity controller name.</summary>
            public const string AssociationControllerDescription = "The activities of the associations of the signed-in user's diocese.";

            /// <summary>Text shown under the council activity controller name.</summary>
            public const string CouncilControllerDescription = "The activities of the councils of the signed-in user's diocese.";

            /// <summary>Text shown under the commission activity controller name.</summary>
            public const string CommissionControllerDescription = "The activities of the commissions of the signed-in user's diocese.";

            /// <summary>Text shown under the community activity controller name.</summary>
            public const string CommunityControllerDescription = "The activities of the communities of the signed-in user's diocese.";

            /// <summary>Text shown under the program activity controller name.</summary>
            public const string ProgramControllerDescription = "The activities of the programs of the signed-in user's diocese.";

            /// <summary>Summary of GetActivities.</summary>
            public const string GetActivitiesSummary = "List activities";

            /// <summary>Description of GetActivities.</summary>
            public const string GetActivitiesDescription = "Returns one page of the activities of one body or program, latest first by default, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetActivity.</summary>
            public const string GetActivitySummary = "Get activity";

            /// <summary>Description of GetActivity.</summary>
            public const string GetActivityDescription = "Returns one activity with the people heading it.";

            /// <summary>Summary of GetActivityOptions.</summary>
            public const string GetActivityOptionsSummary = "Get activity form lists";

            /// <summary>Description of GetActivityOptions.</summary>
            public const string GetActivityOptionsDescription = "Returns the owner (name, establishment date, active) and the people that may head an activity: the active members of a body, or the active people of the diocese for a program.";

            /// <summary>Summary of SaveActivity.</summary>
            public const string SaveActivitySummary = "Add activity";

            /// <summary>Description of SaveActivity.</summary>
            public const string SaveActivityDescription = "Adds an activity with its organizers; the title must be unused for the owner on that day, the start not before the owner was established.";

            /// <summary>Summary of UpdateActivity.</summary>
            public const string UpdateActivitySummary = "Update activity";

            /// <summary>Description of UpdateActivity.</summary>
            public const string UpdateActivityDescription = "Saves the changes to an activity and replaces its organizers; an update never moves an activity to another owner.";

            /// <summary>Summary of DeleteActivity.</summary>
            public const string DeleteActivitySummary = "Delete activity";

            /// <summary>Description of DeleteActivity.</summary>
            public const string DeleteActivityDescription = "Deletes an activity; the activities of an inactive body cannot be changed.";
        }

        /// <summary>
        /// Swagger text of the meeting (minutes of meeting) controllers (one per ministry kind, sharing one set of actions).
        /// </summary>
        public static class Meeting
        {
            /// <summary>Text shown under the association meeting controller name.</summary>
            public const string AssociationControllerDescription = "The minutes of meeting of the associations of the signed-in user's diocese.";

            /// <summary>Text shown under the council meeting controller name.</summary>
            public const string CouncilControllerDescription = "The minutes of meeting of the councils of the signed-in user's diocese.";

            /// <summary>Text shown under the commission meeting controller name.</summary>
            public const string CommissionControllerDescription = "The minutes of meeting of the commissions of the signed-in user's diocese.";

            /// <summary>Text shown under the community meeting controller name.</summary>
            public const string CommunityControllerDescription = "The minutes of meeting of the communities of the signed-in user's diocese.";

            /// <summary>Summary of GetMeetings.</summary>
            public const string GetMeetingsSummary = "List meetings";

            /// <summary>Description of GetMeetings.</summary>
            public const string GetMeetingsDescription = "Returns one page of the meetings of one body, latest first by default, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetMeeting.</summary>
            public const string GetMeetingSummary = "Get meeting";

            /// <summary>Description of GetMeeting.</summary>
            public const string GetMeetingDescription = "Returns one meeting with its action items and its attachments (names and sizes only).";

            /// <summary>Summary of GetMeetingOptions.</summary>
            public const string GetMeetingOptionsSummary = "Get meeting form lists";

            /// <summary>Description of GetMeetingOptions.</summary>
            public const string GetMeetingOptionsDescription = "Returns the body (name, establishment date, active) and the active members that may be responsible for an action item.";

            /// <summary>Summary of SaveMeeting.</summary>
            public const string SaveMeetingSummary = "Add meeting";

            /// <summary>Description of SaveMeeting.</summary>
            public const string SaveMeetingDescription = "Adds a meeting with its action items; the name must be unused in the body, the end after the start, every responsible person an active member.";

            /// <summary>Summary of UpdateMeeting.</summary>
            public const string UpdateMeetingSummary = "Update meeting";

            /// <summary>Description of UpdateMeeting.</summary>
            public const string UpdateMeetingDescription = "Saves the changes to a meeting; action items left out of the body are kept, a list (even an empty one) replaces them.";

            /// <summary>Summary of DeleteMeeting.</summary>
            public const string DeleteMeetingSummary = "Delete meeting";

            /// <summary>Description of DeleteMeeting.</summary>
            public const string DeleteMeetingDescription = "Deletes a meeting and removes the files of its attachments.";

            /// <summary>Summary of GetMeetingAttachment.</summary>
            public const string GetMeetingAttachmentSummary = "Download attachment";

            /// <summary>Description of GetMeetingAttachment.</summary>
            public const string GetMeetingAttachmentDescription = "Returns the PDF of one attachment of one meeting, found by both identifiers and the diocese.";

            /// <summary>Summary of SaveMeetingAttachment.</summary>
            public const string SaveMeetingAttachmentSummary = "Upload attachment";

            /// <summary>Description of SaveMeetingAttachment.</summary>
            public const string SaveMeetingAttachmentDescription = "Adds one PDF (under 3 MB, at most five per meeting) to a meeting; the stored name is generated by the server.";

            /// <summary>Summary of DeleteMeetingAttachment.</summary>
            public const string DeleteMeetingAttachmentSummary = "Remove attachment";

            /// <summary>Description of DeleteMeetingAttachment.</summary>
            public const string DeleteMeetingAttachmentDescription = "Removes one attachment of one meeting and its file; the attachment must belong to that meeting of the diocese.";
        }

        /// <summary>
        /// Swagger text of MinistryGroupController.
        /// </summary>
        public static class MinistryGroup
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The ministries the signed-in user is an active member of, and the details of each (read only).";

            /// <summary>Summary of GetMyGroups.</summary>
            public const string GetMyGroupsSummary = "List my groups";

            /// <summary>Description of GetMyGroups.</summary>
            public const string GetMyGroupsDescription = "Returns one page of the ministries the signed-in user belongs to, with the member and activity counts and whether the user may edit each.";

            /// <summary>Summary of GetGroup.</summary>
            public const string GetGroupSummary = "Get group";

            /// <summary>Description of GetGroup.</summary>
            public const string GetGroupDescription = "Returns the header of one group; a group the user does not belong to answers as if it did not exist.";

            /// <summary>Summary of GetGroupMembers.</summary>
            public const string GetGroupMembersSummary = "List group members";

            /// <summary>Description of GetGroupMembers.</summary>
            public const string GetGroupMembersDescription = "Returns one page of the members of a group the user belongs to.";

            /// <summary>Summary of GetGroupActivities.</summary>
            public const string GetGroupActivitiesSummary = "List group activities";

            /// <summary>Description of GetGroupActivities.</summary>
            public const string GetGroupActivitiesDescription = "Returns one page of the activities of a group the user belongs to.";

            /// <summary>Summary of GetGroupMeetings.</summary>
            public const string GetGroupMeetingsSummary = "List group minutes";

            /// <summary>Description of GetGroupMeetings.</summary>
            public const string GetGroupMeetingsDescription = "Returns one page of the meetings of a group the user belongs to.";
        }
        /// <summary>
        /// Swagger text of ParishController.
        /// </summary>
        public static class Parish
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The parishes of the signed-in user's diocese, with their administrator account and clergy.";

            /// <summary>Summary of GetParishes.</summary>
            public const string GetParishesSummary = "List parishes";

            /// <summary>Description of GetParishes.</summary>
            public const string GetParishesDescription = "Returns one page of the diocese's parishes, searched, sorted and optionally filtered by vicariate on the server, with the total count.";

            /// <summary>Summary of GetParish.</summary>
            public const string GetParishSummary = "Get parish";

            /// <summary>Description of GetParish.</summary>
            public const string GetParishDescription = "Returns one parish of the diocese with its mission parishes, administrator account (never a password) and clergy.";

            /// <summary>Summary of GetParishOptions.</summary>
            public const string GetParishOptionsSummary = "Get parish form lists";

            /// <summary>Description of GetParishOptions.</summary>
            public const string GetParishOptionsDescription = "Returns the vicariates, the free pastors, the possible clergy, the countries, the states and whether the diocese generates parish ids.";

            /// <summary>Summary of SaveParish.</summary>
            public const string SaveParishSummary = "Add parish";

            /// <summary>Description of SaveParish.</summary>
            public const string SaveParishDescription = "Adds a parish with its administrator account, pastor and clergy.";

            /// <summary>Summary of UpdateParish.</summary>
            public const string UpdateParishSummary = "Update parish";

            /// <summary>Description of UpdateParish.</summary>
            public const string UpdateParishDescription = "Saves the changes to a parish and its administrator account; an empty password keeps the current one.";

            /// <summary>Summary of DeleteParish.</summary>
            public const string DeleteParishSummary = "Delete parish";

            /// <summary>Description of DeleteParish.</summary>
            public const string DeleteParishDescription = "Deletes a parish of the diocese and its administrator account; refused while it has mission parishes.";
        }

        /// <summary>
        /// Swagger text of MissionParishController.
        /// </summary>
        public static class MissionParish
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The mission parishes of the signed-in user's diocese.";

            /// <summary>Summary of GetMissionParishes.</summary>
            public const string GetMissionParishesSummary = "List mission parishes";

            /// <summary>Description of GetMissionParishes.</summary>
            public const string GetMissionParishesDescription = "Returns one page of the diocese's mission parishes, searched, sorted and optionally filtered by parish on the server, with the total count.";

            /// <summary>Summary of GetMissionParish.</summary>
            public const string GetMissionParishSummary = "Get mission parish";

            /// <summary>Description of GetMissionParish.</summary>
            public const string GetMissionParishDescription = "Returns one mission parish of the diocese.";

            /// <summary>Summary of GetMissionParishOptions.</summary>
            public const string GetMissionParishOptionsSummary = "Get mission parish form lists";

            /// <summary>Description of GetMissionParishOptions.</summary>
            public const string GetMissionParishOptionsDescription = "Returns the parishes, the countries, the states and whether the diocese generates mission parish ids.";

            /// <summary>Summary of SaveMissionParish.</summary>
            public const string SaveMissionParishSummary = "Add mission parish";

            /// <summary>Description of SaveMissionParish.</summary>
            public const string SaveMissionParishDescription = "Adds a mission parish to a parish of the diocese.";

            /// <summary>Summary of UpdateMissionParish.</summary>
            public const string UpdateMissionParishSummary = "Update mission parish";

            /// <summary>Description of UpdateMissionParish.</summary>
            public const string UpdateMissionParishDescription = "Saves the changes to a mission parish of the diocese.";

            /// <summary>Summary of DeleteMissionParish.</summary>
            public const string DeleteMissionParishSummary = "Delete mission parish";

            /// <summary>Description of DeleteMissionParish.</summary>
            public const string DeleteMissionParishDescription = "Deletes a mission parish of the diocese.";
        }

        /// <summary>
        /// Swagger text of DioceseSettingController.
        /// </summary>
        public static class DioceseSetting
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The General Settings of the signed-in user's diocese: the id prefixes, the Google Calendar fields, the logo, the digital signature and the banner images.";

            /// <summary>Summary of GetSetting.</summary>
            public const string GetSettingSummary = "Get the settings";

            /// <summary>Description of GetSetting.</summary>
            public const string GetSettingDescription = "Returns the id format switch, the four prefixes, the Google Calendar fields, whether a logo and a signature exist, and the banner images of the diocese; a diocese without saved settings answers typed ids and no prefix.";

            /// <summary>Summary of SaveSetting.</summary>
            public const string SaveSettingSummary = "Save the settings";

            /// <summary>Description of SaveSetting.</summary>
            public const string SaveSettingDescription = "Saves the id format switch, the prefixes (kept only for automatic ids) and the Google Calendar fields of the diocese in one transaction.";

            /// <summary>Summary of GetBanner.</summary>
            public const string GetBannerSummary = "Get a banner image";

            /// <summary>Description of GetBanner.</summary>
            public const string GetBannerDescription = "Returns one banner of the diocese as an image file (image/png or image/jpeg).";

            /// <summary>Summary of SaveBanner.</summary>
            public const string SaveBannerSummary = "Upload a banner image";

            /// <summary>Description of SaveBanner.</summary>
            public const string SaveBannerDescription = "Stores one PNG or JPEG banner (at most 2 MB) of the diocese under a server-chosen name; a diocese keeps at most 10 banners.";

            /// <summary>Summary of DeleteBanner.</summary>
            public const string DeleteBannerSummary = "Delete a banner image";

            /// <summary>Description of DeleteBanner.</summary>
            public const string DeleteBannerDescription = "Deletes one banner of the diocese and its file.";

            /// <summary>Summary of GetLogo.</summary>
            public const string GetLogoSummary = "Get the logo";

            /// <summary>Description of GetLogo.</summary>
            public const string GetLogoDescription = "Returns the logo of the diocese as an image file (image/png or image/jpeg).";

            /// <summary>Summary of SaveLogo.</summary>
            public const string SaveLogoSummary = "Upload the logo";

            /// <summary>Description of SaveLogo.</summary>
            public const string SaveLogoDescription = "Stores one PNG or JPEG logo (at most 1 MB) of the diocese under a server-chosen name and removes the logo it replaces.";

            /// <summary>Summary of GetSignature.</summary>
            public const string GetSignatureSummary = "Get the digital signature";

            /// <summary>Description of GetSignature.</summary>
            public const string GetSignatureDescription = "Returns the digital signature of the diocese as an image file (image/png or image/jpeg).";

            /// <summary>Summary of SaveSignature.</summary>
            public const string SaveSignatureSummary = "Upload the digital signature";

            /// <summary>Description of SaveSignature.</summary>
            public const string SaveSignatureDescription = "Stores one PNG or JPEG digital signature (at most 1 MB) of the diocese under a server-chosen name and removes the signature it replaces.";
        }
        /// <summary>
        /// Swagger text of VicariateImportController.
        /// </summary>
        public static class VicariateImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Import Vicariate page: an Excel template, the validation of an uploaded workbook of vicariates and its saving, all rows or none.";

            /// <summary>Summary of GetVicariateTemplate.</summary>
            public const string GetVicariateTemplateSummary = "Download the vicariate template";

            /// <summary>Description of GetVicariateTemplate.</summary>
            public const string GetVicariateTemplateDescription = "Returns an Excel workbook with the Vicariate headings, the list of vicars the diocese may choose from and the instructions; nothing is stored.";

            /// <summary>Summary of ValidateVicariateImport.</summary>
            public const string ValidateVicariateImportSummary = "Validate a vicariate workbook";

            /// <summary>Description of ValidateVicariateImport.</summary>
            public const string ValidateVicariateImportDescription = "Reads an uploaded .xlsx (at most 2 MB and 1,000 rows) in memory and reports the errors of every row; nothing is saved.";

            /// <summary>Summary of CommitVicariateImport.</summary>
            public const string CommitVicariateImportSummary = "Import a vicariate workbook";

            /// <summary>Description of CommitVicariateImport.</summary>
            public const string CommitVicariateImportDescription = "Validates the uploaded workbook again and saves all its rows as vicariates in one transaction, or none when any row has an error.";
        }

        /// <summary>
        /// Swagger text of ParishImportController.
        /// </summary>
        public static class ParishImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Import Parish page: an Excel template, the validation of an uploaded workbook of parishes with their administrator logins and its saving, all rows or none.";

            /// <summary>Summary of GetParishTemplate.</summary>
            public const string GetParishTemplateSummary = "Download the parish template";

            /// <summary>Description of GetParishTemplate.</summary>
            public const string GetParishTemplateDescription = "Returns an Excel workbook with the Parish headings, the lists of vicariates, free pastors, countries and states and the instructions; nothing is stored.";

            /// <summary>Summary of ValidateParishImport.</summary>
            public const string ValidateParishImportSummary = "Validate a parish workbook";

            /// <summary>Description of ValidateParishImport.</summary>
            public const string ValidateParishImportDescription = "Reads an uploaded .xlsx (at most 2 MB and 1,000 rows) in memory and reports the errors of every row; nothing is saved and no password is returned.";

            /// <summary>Summary of CommitParishImport.</summary>
            public const string CommitParishImportSummary = "Import a parish workbook";

            /// <summary>Description of CommitParishImport.</summary>
            public const string CommitParishImportDescription = "Validates the uploaded workbook again and saves all its rows as parishes with their administrator accounts in one transaction, or none when any row has an error.";
        }

        /// <summary>
        /// Swagger text of StaffImportController.
        /// </summary>
        public static class StaffImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Import Staff page: an Excel template, the validation of an uploaded workbook of staff members and its saving with one default password for the accounts, all rows or none.";

            /// <summary>Summary of GetStaffTemplate.</summary>
            public const string GetStaffTemplateSummary = "Download the staff template";

            /// <summary>Description of GetStaffTemplate.</summary>
            public const string GetStaffTemplateDescription = "Returns an Excel workbook with the Staff headings, the lists of roles, blood groups, parishes, mission parishes, countries and states and the instructions; nothing is stored.";

            /// <summary>Summary of ValidateStaffImport.</summary>
            public const string ValidateStaffImportSummary = "Validate a staff workbook";

            /// <summary>Description of ValidateStaffImport.</summary>
            public const string ValidateStaffImportDescription = "Reads an uploaded .xlsx (at most 2 MB and 1,000 rows) in memory and reports the errors of every row; nothing is saved.";

            /// <summary>Summary of CommitStaffImport.</summary>
            public const string CommitStaffImportSummary = "Import a staff workbook";

            /// <summary>Description of CommitStaffImport.</summary>
            public const string CommitStaffImportDescription = "Validates the uploaded workbook again and saves all its rows as staff members with a sign-in account each, all with the one default password sent in the same form (never returned, never logged), in one transaction, or none when any row has an error.";
        }
        /// <summary>
        /// Swagger text of PriestController.
        /// </summary>
        public static class Priest
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The pastors of the signed-in user's diocese: bishop, pastors, associate and assistant pastors.";

            /// <summary>Summary of GetPriests.</summary>
            public const string GetPriestsSummary = "List pastors";

            /// <summary>Description of GetPriests.</summary>
            public const string GetPriestsDescription = "Returns one page of the diocese's pastors, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetPriest.</summary>
            public const string GetPriestSummary = "Get pastor";

            /// <summary>Description of GetPriest.</summary>
            public const string GetPriestDescription = "Returns one pastor with the sacraments, education, formation and posting history; the password is never returned.";

            /// <summary>Summary of GetPriestOptions.</summary>
            public const string GetPriestOptionsSummary = "Get pastor form lists";

            /// <summary>Description of GetPriestOptions.</summary>
            public const string GetPriestOptionsDescription = "Returns the lists of the Add and Edit Pastor form: blood groups, prefixes, designations, education levels and programs, formation stages, parishes, mission parishes, countries, states and roles.";

            /// <summary>Summary of SavePriest.</summary>
            public const string SavePriestSummary = "Add pastor";

            /// <summary>Description of SavePriest.</summary>
            public const string SavePriestDescription = "Adds a pastor (Bishop, Pastor, Associate Pastor or Assistant Pastor) with the account, profile, sacraments, education and formation rows and the posting, in one transaction.";

            /// <summary>Summary of UpdatePriest.</summary>
            public const string UpdatePriestSummary = "Update pastor";

            /// <summary>Description of UpdatePriest.</summary>
            public const string UpdatePriestDescription = "Saves the changes to a pastor; the role, the parish and the posting are not changed, and an empty password keeps the current one.";

            /// <summary>Summary of DeletePriest.</summary>
            public const string DeletePriestSummary = "Delete pastor";

            /// <summary>Description of DeletePriest.</summary>
            public const string DeletePriestDescription = "Deletes a pastor that is not the pastor or clergy of a parish or the vicar of a vicariate.";

            /// <summary>Summary of GetPriestPhoto.</summary>
            public const string GetPriestPhotoSummary = "Get pastor photo";

            /// <summary>Description of GetPriestPhoto.</summary>
            public const string GetPriestPhotoDescription = "Returns the photo of a pastor as an image.";

            /// <summary>Summary of SavePriestPhoto.</summary>
            public const string SavePriestPhotoSummary = "Save pastor photo";

            /// <summary>Description of SavePriestPhoto.</summary>
            public const string SavePriestPhotoDescription = "Uploads the photo of a pastor (PNG or JPEG, at most 1 MB); a photo it replaces is removed.";

            /// <summary>Summary of DeletePriestPhoto.</summary>
            public const string DeletePriestPhotoSummary = "Delete pastor photo";

            /// <summary>Description of DeletePriestPhoto.</summary>
            public const string DeletePriestPhotoDescription = "Removes the photo of a pastor.";

            /// <summary>Summary of GetPriestSignature.</summary>
            public const string GetPriestSignatureSummary = "Get pastor signature";

            /// <summary>Description of GetPriestSignature.</summary>
            public const string GetPriestSignatureDescription = "Returns the signature of a pastor as an image.";

            /// <summary>Summary of SavePriestSignature.</summary>
            public const string SavePriestSignatureSummary = "Save pastor signature";

            /// <summary>Description of SavePriestSignature.</summary>
            public const string SavePriestSignatureDescription = "Uploads the signature of a pastor (PNG or JPEG, at most 1 MB); a signature it replaces is removed.";

            /// <summary>Summary of DeletePriestSignature.</summary>
            public const string DeletePriestSignatureSummary = "Delete pastor signature";

            /// <summary>Description of DeletePriestSignature.</summary>
            public const string DeletePriestSignatureDescription = "Removes the signature of a pastor.";
        }

        /// <summary>
        /// Swagger text of PastorTransferController.
        /// </summary>
        public static class PastorTransfer
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The transfer of pastors, associate pastors and assistant pastors between the parishes of the signed-in user's diocese.";

            /// <summary>Summary of GetTransferPastors.</summary>
            public const string GetTransferPastorsSummary = "List pastors for transfer";

            /// <summary>Description of GetTransferPastors.</summary>
            public const string GetTransferPastorsDescription = "Returns one page of the diocese's pastors, associate pastors and assistant pastors with the parish each serves and the time in post, searched and sorted on the server, optionally limited to one parish.";

            /// <summary>Summary of GetTransferParishes.</summary>
            public const string GetTransferParishesSummary = "List parishes for transfer";

            /// <summary>Description of GetTransferParishes.</summary>
            public const string GetTransferParishesDescription = "Returns the live parishes of the diocese a person may be transferred to (mission parishes are not listed).";

            /// <summary>Summary of TransferPastors.</summary>
            public const string TransferPastorsSummary = "Transfer pastors";

            /// <summary>Description of TransferPastors.</summary>
            public const string TransferPastorsDescription = "Moves the listed people to their target parishes and roles in one transaction, or none when any move is invalid; closes and opens the posting history and replaces a displaced pastor.";
        }

        /// <summary>
        /// Swagger text of StaffController.
        /// </summary>
        public static class Staff
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The staff of the signed-in user's diocese: sign-in accounts with a staff role or a role the diocese added.";

            /// <summary>Summary of GetStaffMembers.</summary>
            public const string GetStaffMembersSummary = "List staff";

            /// <summary>Description of GetStaffMembers.</summary>
            public const string GetStaffMembersDescription = "Returns one page of the diocese's staff, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetStaff.</summary>
            public const string GetStaffSummary = "Get staff member";

            /// <summary>Description of GetStaff.</summary>
            public const string GetStaffDescription = "Returns one staff member with the profile, the addresses and the role ids; the password is never returned.";

            /// <summary>Summary of GetStaffOptions.</summary>
            public const string GetStaffOptionsSummary = "Get staff form lists";

            /// <summary>Description of GetStaffOptions.</summary>
            public const string GetStaffOptionsDescription = "Returns the roles the diocese may give staff, the prefixes, blood groups, parishes, mission parishes, countries, states and the staff code setting.";

            /// <summary>Summary of GetStaffPhoto.</summary>
            public const string GetStaffPhotoSummary = "Get staff photo";

            /// <summary>Description of GetStaffPhoto.</summary>
            public const string GetStaffPhotoDescription = "Returns the photo of a staff member as an image.";

            /// <summary>Summary of SaveStaff.</summary>
            public const string SaveStaffSummary = "Add staff member";

            /// <summary>Description of SaveStaff.</summary>
            public const string SaveStaffDescription = "Adds a staff member: the sign-in account, the roles, the profile and the staff code (typed or generated) in one transaction.";

            /// <summary>Summary of UpdateStaff.</summary>
            public const string UpdateStaffSummary = "Update staff member";

            /// <summary>Description of UpdateStaff.</summary>
            public const string UpdateStaffDescription = "Updates the account, roles and profile of a staff member; the code and the photo are not changed, and an empty password keeps the current one.";

            /// <summary>Summary of SaveStaffPhoto.</summary>
            public const string SaveStaffPhotoSummary = "Save staff photo";

            /// <summary>Description of SaveStaffPhoto.</summary>
            public const string SaveStaffPhotoDescription = "Uploads the photo of a staff member (PNG or JPEG, at most 1 MB); a photo it replaces is removed.";

            /// <summary>Summary of DeleteStaff.</summary>
            public const string DeleteStaffSummary = "Delete staff member";

            /// <summary>Description of DeleteStaff.</summary>
            public const string DeleteStaffDescription = "Deletes a staff member (the account is disabled and hidden); a caller cannot delete their own account.";

            /// <summary>Summary of DeleteStaffPhoto.</summary>
            public const string DeleteStaffPhotoSummary = "Delete staff photo";

            /// <summary>Description of DeleteStaffPhoto.</summary>
            public const string DeleteStaffPhotoDescription = "Removes the photo of a staff member.";
        }

        /// <summary>
        /// Swagger text of CouncilController.
        /// </summary>
        public static class Council
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The councils of the signed-in user's diocese with their members: list, add, edit, delete and the lists of the member form.";

            /// <summary>Summary of GetCouncils.</summary>
            public const string GetCouncilsSummary = "List councils";

            /// <summary>Description of GetCouncils.</summary>
            public const string GetCouncilsDescription = "Returns one page of the diocese's councils with the active directors and the number of active members, searched by name prefix and sorted on the server.";

            /// <summary>Summary of GetCouncil.</summary>
            public const string GetCouncilSummary = "Get a council";

            /// <summary>Description of GetCouncil.</summary>
            public const string GetCouncilDescription = "Returns one council of the diocese with its description and its live members.";

            /// <summary>Summary of GetCouncilOptions.</summary>
            public const string GetCouncilOptionsSummary = "List council member options";

            /// <summary>Description of GetCouncilOptions.</summary>
            public const string GetCouncilOptionsDescription = "Returns the office-bearer roles and the active people of the diocese a member may be chosen from (clergy, staff, the administrator), filtered by a name prefix.";

            /// <summary>Summary of SaveCouncil.</summary>
            public const string SaveCouncilSummary = "Add a council";

            /// <summary>Description of SaveCouncil.</summary>
            public const string SaveCouncilDescription = "Adds a council to the diocese with its first members in one transaction; the name is unique per diocese.";

            /// <summary>Summary of UpdateCouncil.</summary>
            public const string UpdateCouncilSummary = "Update a council";

            /// <summary>Description of UpdateCouncil.</summary>
            public const string UpdateCouncilDescription = "Updates a council of the diocese; a member list, when sent, becomes the complete list of members (rows with an id are kept with their history).";

            /// <summary>Summary of DeleteCouncil.</summary>
            public const string DeleteCouncilSummary = "Delete a council";

            /// <summary>Description of DeleteCouncil.</summary>
            public const string DeleteCouncilDescription = "Deletes a council of the diocese and its members (soft delete).";
        }
        /// <summary>
        /// Swagger text of CommissionController.
        /// </summary>
        public static class Commission
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The commissions of the signed-in user's diocese with their members: list, add, edit, delete and the lists of the member form.";

            /// <summary>Summary of GetCommissions.</summary>
            public const string GetCommissionsSummary = "List commissions";

            /// <summary>Description of GetCommissions.</summary>
            public const string GetCommissionsDescription = "Returns one page of the diocese's commissions with the active directors and the number of active members, searched by name prefix and sorted on the server.";

            /// <summary>Summary of GetCommission.</summary>
            public const string GetCommissionSummary = "Get a commission";

            /// <summary>Description of GetCommission.</summary>
            public const string GetCommissionDescription = "Returns one commission of the diocese with its description and its live members.";

            /// <summary>Summary of GetCommissionOptions.</summary>
            public const string GetCommissionOptionsSummary = "List commission member options";

            /// <summary>Description of GetCommissionOptions.</summary>
            public const string GetCommissionOptionsDescription = "Returns the office-bearer roles and the active people of the diocese a member may be chosen from (clergy, staff, the administrator), filtered by a name prefix.";

            /// <summary>Summary of SaveCommission.</summary>
            public const string SaveCommissionSummary = "Add a commission";

            /// <summary>Description of SaveCommission.</summary>
            public const string SaveCommissionDescription = "Adds a commission to the diocese with its first members in one transaction; the name is unique per diocese.";

            /// <summary>Summary of UpdateCommission.</summary>
            public const string UpdateCommissionSummary = "Update a commission";

            /// <summary>Description of UpdateCommission.</summary>
            public const string UpdateCommissionDescription = "Updates a commission of the diocese; a member list, when sent, becomes the complete list of members (rows with an id are kept with their history).";

            /// <summary>Summary of DeleteCommission.</summary>
            public const string DeleteCommissionSummary = "Delete a commission";

            /// <summary>Description of DeleteCommission.</summary>
            public const string DeleteCommissionDescription = "Deletes a commission of the diocese and its members (soft delete).";
        }
        /// <summary>
        /// Swagger text of AssociationController.
        /// </summary>
        public static class Association
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The associations of the signed-in user's diocese with their members: list, add, edit, delete and the lists of the member form.";

            /// <summary>Summary of GetAssociations.</summary>
            public const string GetAssociationsSummary = "List associations";

            /// <summary>Description of GetAssociations.</summary>
            public const string GetAssociationsDescription = "Returns one page of the diocese's associations with the active directors and the number of active members, searched by name prefix and sorted on the server.";

            /// <summary>Summary of GetAssociation.</summary>
            public const string GetAssociationSummary = "Get a association";

            /// <summary>Description of GetAssociation.</summary>
            public const string GetAssociationDescription = "Returns one association of the diocese with its description and its live members.";

            /// <summary>Summary of GetAssociationOptions.</summary>
            public const string GetAssociationOptionsSummary = "List association member options";

            /// <summary>Description of GetAssociationOptions.</summary>
            public const string GetAssociationOptionsDescription = "Returns the office-bearer roles and the active people of the diocese a member may be chosen from (clergy, staff, the administrator), filtered by a name prefix.";

            /// <summary>Summary of SaveAssociation.</summary>
            public const string SaveAssociationSummary = "Add a association";

            /// <summary>Description of SaveAssociation.</summary>
            public const string SaveAssociationDescription = "Adds a association to the diocese with its first members in one transaction; the name is unique per diocese.";

            /// <summary>Summary of UpdateAssociation.</summary>
            public const string UpdateAssociationSummary = "Update a association";

            /// <summary>Description of UpdateAssociation.</summary>
            public const string UpdateAssociationDescription = "Updates a association of the diocese; a member list, when sent, becomes the complete list of members (rows with an id are kept with their history).";

            /// <summary>Summary of DeleteAssociation.</summary>
            public const string DeleteAssociationSummary = "Delete a association";

            /// <summary>Description of DeleteAssociation.</summary>
            public const string DeleteAssociationDescription = "Deletes a association of the diocese and its members (soft delete).";
        }
        /// <summary>
        /// Swagger text of CommunityController.
        /// </summary>
        public static class Community
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The communities of the signed-in user's diocese with their members: list, add, edit, delete and the lists of the member form.";

            /// <summary>Summary of GetCommunities.</summary>
            public const string GetCommunitiesSummary = "List communities";

            /// <summary>Description of GetCommunities.</summary>
            public const string GetCommunitiesDescription = "Returns one page of the diocese's communities with the active directors and the number of active members, searched by name prefix and sorted on the server.";

            /// <summary>Summary of GetCommunity.</summary>
            public const string GetCommunitySummary = "Get a community";

            /// <summary>Description of GetCommunity.</summary>
            public const string GetCommunityDescription = "Returns one community of the diocese with its description and its live members.";

            /// <summary>Summary of GetCommunityOptions.</summary>
            public const string GetCommunityOptionsSummary = "List community member options";

            /// <summary>Description of GetCommunityOptions.</summary>
            public const string GetCommunityOptionsDescription = "Returns the office-bearer roles and the active people of the diocese a member may be chosen from (clergy, staff, the administrator), filtered by a name prefix.";

            /// <summary>Summary of SaveCommunity.</summary>
            public const string SaveCommunitySummary = "Add a community";

            /// <summary>Description of SaveCommunity.</summary>
            public const string SaveCommunityDescription = "Adds a community to the diocese with its first members in one transaction; the name is unique per diocese.";

            /// <summary>Summary of UpdateCommunity.</summary>
            public const string UpdateCommunitySummary = "Update a community";

            /// <summary>Description of UpdateCommunity.</summary>
            public const string UpdateCommunityDescription = "Updates a community of the diocese; a member list, when sent, becomes the complete list of members (rows with an id are kept with their history).";

            /// <summary>Summary of DeleteCommunity.</summary>
            public const string DeleteCommunitySummary = "Delete a community";

            /// <summary>Description of DeleteCommunity.</summary>
            public const string DeleteCommunityDescription = "Deletes a community of the diocese and its members (soft delete).";
        }
        /// <summary>
        /// Swagger text of AssociationProcessController.
        /// </summary>
        public static class AssociationProcess
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The process tracking of an association of the signed-in user's diocese: the steps of its process, one of which may be active.";

            /// <summary>Summary of GetAssociationProcesses.</summary>
            public const string GetAssociationProcessesSummary = "List association processes";

            /// <summary>Description of GetAssociationProcesses.</summary>
            public const string GetAssociationProcessesDescription = "Returns the processes of an association, the active one first.";

            /// <summary>Summary of SaveAssociationProcess.</summary>
            public const string SaveAssociationProcessSummary = "Add an association process";

            /// <summary>Description of SaveAssociationProcess.</summary>
            public const string SaveAssociationProcessDescription = "Adds an inactive process to an association; the title is unique within the association and the description is plain text.";

            /// <summary>Summary of UpdateAssociationProcess.</summary>
            public const string UpdateAssociationProcessSummary = "Update an association process";

            /// <summary>Description of UpdateAssociationProcess.</summary>
            public const string UpdateAssociationProcessDescription = "Changes the title and the description of a process.";

            /// <summary>Summary of ActivateAssociationProcess.</summary>
            public const string ActivateAssociationProcessSummary = "Activate an association process";

            /// <summary>Description of ActivateAssociationProcess.</summary>
            public const string ActivateAssociationProcessDescription = "Makes a process the active one of its association and switches the others off in one transaction.";

            /// <summary>Summary of DeactivateAssociationProcess.</summary>
            public const string DeactivateAssociationProcessSummary = "Deactivate an association process";

            /// <summary>Description of DeactivateAssociationProcess.</summary>
            public const string DeactivateAssociationProcessDescription = "Switches a process off, leaving the association with no active process.";

            /// <summary>Summary of DeleteAssociationProcess.</summary>
            public const string DeleteAssociationProcessSummary = "Delete an association process";

            /// <summary>Description of DeleteAssociationProcess.</summary>
            public const string DeleteAssociationProcessDescription = "Deletes a process that is not the active one (soft delete).";
        }

        /// <summary>
        /// Swagger text of UserRightController.
        /// </summary>
        public static class UserRight
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The User Rights screen: the access of the roles of the signed-in diocese to the pages of the Diocese menu.";

            /// <summary>Summary of GetRightRoles.</summary>
            public const string GetRightRolesSummary = "List roles for rights";

            /// <summary>Description of GetRightRoles.</summary>
            public const string GetRightRolesDescription = "Lists the roles the diocese can give rights to: the global roles and the roles the diocese added.";

            /// <summary>Summary of GetRights.</summary>
            public const string GetRightsSummary = "Get the rights of a role";

            /// <summary>Description of GetRights.</summary>
            public const string GetRightsDescription = "Returns the Diocese menu with the access of one role in the signed-in diocese: Deny, Read/Write or Read Only per page.";

            /// <summary>Summary of SaveRights.</summary>
            public const string SaveRightsSummary = "Save the rights of a role";

            /// <summary>Description of SaveRights.</summary>
            public const string SaveRightsDescription = "Saves the access of one role to pages of the Diocese menu in one transaction; refuses to take away the signed-in user's own User Rights access or the Admin role's.";
        }

        /// <summary>
        /// Swagger text of SupportDataController.
        /// </summary>
        public static class SupportData
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Data Acquisition page: the roles of the diocese (editable) and the designations, education levels, programs and ministries roles shared by every diocese (read only).";

            /// <summary>Summary of GetSupportData.</summary>
            public const string GetSupportDataSummary = "List a data acquisition list";

            /// <summary>Description of GetSupportData.</summary>
            public const string GetSupportDataDescription = "Returns one page of one of the five lists, searched by the start of the name and sorted on the server.";

            /// <summary>Summary of GetSupportDataById.</summary>
            public const string GetSupportDataByIdSummary = "Get a data acquisition row";

            /// <summary>Description of GetSupportDataById.</summary>
            public const string GetSupportDataByIdDescription = "Returns one row of one of the five lists.";

            /// <summary>Summary of SaveSupportData.</summary>
            public const string SaveSupportDataSummary = "Add a role";

            /// <summary>Description of SaveSupportData.</summary>
            public const string SaveSupportDataDescription = "Adds a role of the signed-in diocese; only the User Role list can be written, the name is unique among the diocese's roles and the global roles.";

            /// <summary>Summary of UpdateSupportData.</summary>
            public const string UpdateSupportDataSummary = "Rename a role";

            /// <summary>Description of UpdateSupportData.</summary>
            public const string UpdateSupportDataDescription = "Renames a role of the signed-in diocese; a global role cannot be renamed.";

            /// <summary>Summary of DeleteSupportData.</summary>
            public const string DeleteSupportDataSummary = "Delete a role";

            /// <summary>Description of DeleteSupportData.</summary>
            public const string DeleteSupportDataDescription = "Deletes a role of the signed-in diocese with its rights; refused while a live account holds the role, and a global role cannot be deleted.";
        }

        /// <summary>
        /// Swagger text of ProfileController.
        /// </summary>
        public static class Profile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "My Profile: the contact details and the photo of the signed-in user.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get my profile";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the signed-in user's account, role, diocese and contact details, and whether a photo is stored.";

            /// <summary>Summary of GetProfileOptions.</summary>
            public const string GetOptionsSummary = "Get contact options";

            /// <summary>Description of GetProfileOptions.</summary>
            public const string GetOptionsDescription = "Returns the active countries and states for the Contact Details dialog.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get my photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns the signed-in user's photo as a PNG or JPEG image.";

            /// <summary>Summary of UploadPhoto.</summary>
            public const string UploadPhotoSummary = "Upload my photo";

            /// <summary>Description of UploadPhoto.</summary>
            public const string UploadPhotoDescription = "Stores a PNG or JPEG photo of at most 1 MB under a server-chosen name, in the folder the pastor or staff form uses, and replaces the previous one.";

            /// <summary>Summary of UpdateContact.</summary>
            public const string UpdateContactSummary = "Save my contact details";

            /// <summary>Description of UpdateContact.</summary>
            public const string UpdateContactDescription = "Saves the mobile number, the address and the mailing address of the signed-in user; no other detail of the person is changed.";

            /// <summary>Summary of RemovePhoto.</summary>
            public const string RemovePhotoSummary = "Remove my photo";

            /// <summary>Description of RemovePhoto.</summary>
            public const string RemovePhotoDescription = "Removes the signed-in user's photo.";
        }

        /// <summary>
        /// Swagger text of AnnouncementController.
        /// </summary>
        public static class Announcement
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The announcements of the signed-in user's diocese: who sees them is decided on the server, and only the author can change or delete one.";

            /// <summary>Summary of GetAnnouncements.</summary>
            public const string GetAnnouncementsSummary = "List announcements";

            /// <summary>Description of GetAnnouncements.</summary>
            public const string GetAnnouncementsDescription = "Returns one page of the announcements the signed-in user may see (current ones, or with a date range the previous ones, for users who may change announcements), searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetAnnouncement.</summary>
            public const string GetAnnouncementSummary = "Get announcement";

            /// <summary>Description of GetAnnouncement.</summary>
            public const string GetAnnouncementDescription = "Returns one announcement with its text and its audience when the signed-in user may see it.";

            /// <summary>Summary of GetAnnouncementOptions.</summary>
            public const string GetAnnouncementOptionsSummary = "List audiences";

            /// <summary>Description of GetAnnouncementOptions.</summary>
            public const string GetAnnouncementOptionsDescription = "Returns the special audiences and the roles an announcement of the diocese can be posted to.";

            /// <summary>Summary of SaveAnnouncement.</summary>
            public const string SaveAnnouncementSummary = "Add announcement";

            /// <summary>Description of SaveAnnouncement.</summary>
            public const string SaveAnnouncementDescription = "Adds an announcement to the diocese, written by the signed-in user; the title must be unused in the diocese.";

            /// <summary>Summary of UpdateAnnouncement.</summary>
            public const string UpdateAnnouncementSummary = "Update announcement";

            /// <summary>Description of UpdateAnnouncement.</summary>
            public const string UpdateAnnouncementDescription = "Saves the changes to an announcement; only the author can.";

            /// <summary>Summary of DeleteAnnouncement.</summary>
            public const string DeleteAnnouncementSummary = "Delete announcement";

            /// <summary>Description of DeleteAnnouncement.</summary>
            public const string DeleteAnnouncementDescription = "Deletes an announcement of the diocese; only the author can.";
        }

        /// <summary>
        /// Swagger text of BishopMessageController.
        /// </summary>
        public static class BishopMessage
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Bishop's message of the signed-in user's diocese.";

            /// <summary>Summary of GetMessage.</summary>
            public const string GetMessageSummary = "Get the Bishop's message";

            /// <summary>Description of GetMessage.</summary>
            public const string GetMessageDescription = "Returns the diocese's current Bishop's message (plain text), or an empty one when none is saved yet.";

            /// <summary>Summary of SaveMessage.</summary>
            public const string SaveMessageSummary = "Save the Bishop's message";

            /// <summary>Description of SaveMessage.</summary>
            public const string SaveMessageDescription = "Saves the diocese's Bishop's message, replacing the current one.";
        }

        /// <summary>
        /// Swagger text of CongregationReportController (Religious Congregations RC9).
        /// </summary>
        public static class CongregationReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Congregation Report of the signed-in user's diocese: the summary per congregation, the religious away and overdue, the temporary assignments ending, the houses and the works, paged, searched and sorted on the server.";

            /// <summary>Summary of GetSummary.</summary>
            public const string GetSummarySummary = "Congregation report: summary";

            /// <summary>Description of GetSummary.</summary>
            public const string GetSummaryDescription = "Returns one page of the congregations present in the diocese with their houses, members by status, members in formation, away now, overdue, works and parishes.";

            /// <summary>Summary of GetAwayMembers.</summary>
            public const string GetAwayMembersSummary = "Congregation report: away and overdue";

            /// <summary>Description of GetAwayMembers.</summary>
            public const string GetAwayMembersDescription = "Returns one page of the religious of the diocese who are away now (status 1, the default) or overdue (status 2), with the abroad flag and filter.";

            /// <summary>Summary of GetAssignmentsEnding.</summary>
            public const string GetAssignmentsEndingSummary = "Congregation report: assignments ending";

            /// <summary>Description of GetAssignmentsEnding.</summary>
            public const string GetAssignmentsEndingDescription = "Returns one page of the temporary assignments that end within the given number of days (1 to 365, default 30) or are overdue.";

            /// <summary>Summary of GetHouses.</summary>
            public const string GetHousesSummary = "Congregation report: houses";

            /// <summary>Description of GetHouses.</summary>
            public const string GetHousesDescription = "Returns one page of the houses of the congregations present in the diocese with their Local Superior and residents.";

            /// <summary>Summary of GetWorks.</summary>
            public const string GetWorksSummary = "Congregation report: works";

            /// <summary>Description of GetWorks.</summary>
            public const string GetWorksDescription = "Returns one page of the works of the congregations present in the diocese with their head.";
        }

        /// <summary>
        /// Swagger text of PortalReportController (Congregation portal, Religious Congregations RC9).
        /// </summary>
        public static class PortalReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The reports of the Congregation portal in the scope of the signed-in account: the summary per diocese, the members away and overdue and the temporary assignments ending.";

            /// <summary>Summary of GetSummary.</summary>
            public const string GetSummarySummary = "Portal report: summary";

            /// <summary>Description of GetSummary.</summary>
            public const string GetSummaryDescription = "Returns one page of the dioceses where the congregation is present (in the province, or the Local Superior's house) with the member and house counts.";

            /// <summary>Summary of GetAwayMembers.</summary>
            public const string GetAwayMembersSummary = "Portal report: away and overdue";

            /// <summary>Description of GetAwayMembers.</summary>
            public const string GetAwayMembersDescription = "Returns one page of the members in scope who are away now or overdue, with the abroad flag.";

            /// <summary>Summary of GetAssignmentsEnding.</summary>
            public const string GetAssignmentsEndingSummary = "Portal report: assignments ending";

            /// <summary>Description of GetAssignmentsEnding.</summary>
            public const string GetAssignmentsEndingDescription = "Returns one page of the temporary assignments of the members in scope that end within the given number of days or are overdue.";
        }

        /// <summary>
        /// Swagger text of DashboardController.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dashboard of the signed-in user's diocese: counts, upcoming birthdays and jubilees (only for roles that may open a people page), the Bishop's message and the latest announcements.";

            /// <summary>Summary of GetDashboard.</summary>
            public const string GetDashboardSummary = "Get the dashboard";

            /// <summary>Description of GetDashboard.</summary>
            public const string GetDashboardDescription = "Returns the counts of the diocese, the next birthdays within 30 days, the ordination jubilees of the year (25, 40 and 50 years), the latest Bishop's message and the latest announcements the user may see.";
        }

        /// <summary>
        /// Swagger text of ReportController.
        /// </summary>
        public static class Report
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The general reports of the signed-in user's diocese (the directory, the institute report and the pastor transfer report): paged, searched and sorted on the server, never written to a file.";

            /// <summary>Summary of GetDirectoryParishes.</summary>
            public const string GetDirectoryParishesSummary = "Directory: parishes";

            /// <summary>Description of GetDirectoryParishes.</summary>
            public const string GetDirectoryParishesDescription = "Returns one page of the parishes of the diocese with their city, state, phone, e-mail, vicariate and pastors, searched (prefix of the name) and sorted on the server, with the total count.";

            /// <summary>Summary of GetDirectoryMissionParishes.</summary>
            public const string GetDirectoryMissionParishesSummary = "Directory: mission parishes";

            /// <summary>Description of GetDirectoryMissionParishes.</summary>
            public const string GetDirectoryMissionParishesDescription = "Returns one page of the mission parishes of the diocese with their parish and city, searched (prefix of the name) and sorted on the server, with the total count.";

            /// <summary>Summary of GetDirectoryAssociations.</summary>
            public const string GetDirectoryAssociationsSummary = "Directory: associations";

            /// <summary>Description of GetDirectoryAssociations.</summary>
            public const string GetDirectoryAssociationsDescription = "Returns one page of the active associations of the diocese with their office-bearers and active member count, searched (prefix of the name) and sorted on the server, with the total count.";

            /// <summary>Summary of GetDirectoryCommunities.</summary>
            public const string GetDirectoryCommunitiesSummary = "Directory: communities";

            /// <summary>Description of GetDirectoryCommunities.</summary>
            public const string GetDirectoryCommunitiesDescription = "Returns one page of the active communities of the diocese with their president and active member count, searched (prefix of the name) and sorted on the server, with the total count.";

            /// <summary>Summary of GetInstituteReport.</summary>
            public const string GetInstituteReportSummary = "Institute report: institutes";

            /// <summary>Description of GetInstituteReport.</summary>
            public const string GetInstituteReportDescription = "Returns one page of the institutes of the diocese with their member counts, searched (prefix of the name or code) and sorted on the server, with the total count.";

            /// <summary>Summary of GetInstituteMemberReport.</summary>
            public const string GetInstituteMemberReportSummary = "Institute report: members";

            /// <summary>Description of GetInstituteMemberReport.</summary>
            public const string GetInstituteMemberReportDescription = "Returns one page of the pastors who belong to an institute (optionally one institute), searched (prefix of the first or last name) and sorted on the server, with the total count.";

            /// <summary>Summary of GetInstitutionReport.</summary>
            public const string GetInstitutionReportSummary = "Institute report: institutions";

            /// <summary>Description of GetInstitutionReport.</summary>
            public const string GetInstitutionReportDescription = "Returns one page of the institutions of the parishes of the diocese with their member counts, searched (prefix of the name) and sorted on the server, with the total count.";

            /// <summary>Summary of GetPastorTransferReport.</summary>
            public const string GetPastorTransferReportSummary = "Pastor transfer report";

            /// <summary>Description of GetPastorTransferReport.</summary>
            public const string GetPastorTransferReportDescription = "Returns one page of the postings of the pastors of the diocese whose period overlaps the date range (default the last 12 months), optionally for one parish, sorted on the server, with the total count.";

            /// <summary>Summary of GetPastorTransferReportOptions.</summary>
            public const string GetPastorTransferReportOptionsSummary = "Pastor transfer report: parish filter";

            /// <summary>Description of GetPastorTransferReportOptions.</summary>
            public const string GetPastorTransferReportOptionsDescription = "Returns the parishes of the diocese the pastor transfer report can be filtered on.";
        }

        /// <summary>
        /// Swagger text of CustomReportController.
        /// </summary>
        public static class CustomReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The custom reports of the signed-in user's diocese (Pastor, Staff, Religious Men and Religious Women), built from a server-owned column catalogue and run as paged reads.";

            /// <summary>Summary of GetCustomReports.</summary>
            public const string GetCustomReportsSummary = "List custom reports";

            /// <summary>Description of GetCustomReports.</summary>
            public const string GetCustomReportsDescription = "Returns one page of the custom reports of the diocese, searched (prefix of the name or code) and sorted on the server, with the total count.";

            /// <summary>Summary of GetCustomReport.</summary>
            public const string GetCustomReportSummary = "Get custom report";

            /// <summary>Description of GetCustomReport.</summary>
            public const string GetCustomReportDescription = "Returns one custom report of the diocese with the ids of its columns in display order.";

            /// <summary>Summary of GetCustomReportColumns.</summary>
            public const string GetCustomReportColumnsSummary = "List report columns";

            /// <summary>Description of GetCustomReportColumns.</summary>
            public const string GetCustomReportColumnsDescription = "Returns the columns a report of one type can show, grouped by category.";

            /// <summary>Summary of RunCustomReport.</summary>
            public const string RunCustomReportSummary = "Run custom report";

            /// <summary>Description of RunCustomReport.</summary>
            public const string RunCustomReportDescription = "Runs a saved report, or a report type with chosen columns (the builder preview), and returns one page of it as headers and rows with the total count.";

            /// <summary>Summary of SaveCustomReport.</summary>
            public const string SaveCustomReportSummary = "Add custom report";

            /// <summary>Description of SaveCustomReport.</summary>
            public const string SaveCustomReportDescription = "Adds a custom report of one type with its columns to the diocese; the name must be unused for the type.";

            /// <summary>Summary of UpdateCustomReport.</summary>
            public const string UpdateCustomReportSummary = "Update custom report";

            /// <summary>Description of UpdateCustomReport.</summary>
            public const string UpdateCustomReportDescription = "Saves the name, the description and the columns of a custom report; its type never changes.";

            /// <summary>Summary of DeleteCustomReport.</summary>
            public const string DeleteCustomReportSummary = "Delete custom report";

            /// <summary>Description of DeleteCustomReport.</summary>
            public const string DeleteCustomReportDescription = "Deletes a custom report of the diocese.";
        }

        /// <summary>
        /// Swagger text of ReligiousMenController, ReligiousWomenController and SeminariansController (the shared DPCommon religious person service).
        /// </summary>
        public static class ReligiousPerson
        {
            /// <summary>Text shown under the ReligiousMen controller name on the Swagger and Scalar pages.</summary>
            public const string ReligiousMenControllerDescription = "The religious men of the signed-in user's diocese with their sacraments, education, formation, contact details, sign-in account and photo.";

            /// <summary>Text shown under the ReligiousWomen controller name on the Swagger and Scalar pages.</summary>
            public const string ReligiousWomenControllerDescription = "The religious women of the signed-in user's diocese with their sacraments, education, formation, contact details, sign-in account and photo.";

            /// <summary>Text shown under the Seminarians controller name on the Swagger and Scalar pages.</summary>
            public const string SeminariansControllerDescription = "The seminarians of the signed-in user's diocese with their sacraments, education, formation, contact details, sign-in account and photo.";

            /// <summary>Summary of GetPeople.</summary>
            public const string GetPeopleSummary = "Get the people";

            /// <summary>Description of GetPeople.</summary>
            public const string GetPeopleDescription = "Returns one page of the live people of the controller's type in the signed-in user's diocese (server-side paging, search by the prefix of the last name, first name or e-mail, sort by name, designation, parishName or email).";

            /// <summary>Summary of GetPerson.</summary>
            public const string GetPersonSummary = "Get a person";

            /// <summary>Description of GetPerson.</summary>
            public const string GetPersonDescription = "Returns one person of the controller's type in the signed-in user's diocese with the sacraments, the education and the formation; the password is never returned.";

            /// <summary>Summary of GetPersonOptions.</summary>
            public const string GetPersonOptionsSummary = "Get the form lists";

            /// <summary>Description of GetPersonOptions.</summary>
            public const string GetPersonOptionsDescription = "Returns the prefixes, designations, blood groups, parishes, mission parishes, countries, states, education levels and programs, and formation stages of the controller's type.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get the photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns the photo of a person of the controller's type in the signed-in user's diocese as an image file.";

            /// <summary>Summary of SavePerson.</summary>
            public const string SavePersonSummary = "Add a person";

            /// <summary>Description of SavePerson.</summary>
            public const string SavePersonDescription = "Adds a person of the controller's type with the sacraments, the education, the formation and, with sign-in access, an account.";

            /// <summary>Summary of UploadPhoto.</summary>
            public const string UploadPhotoSummary = "Upload the photo";

            /// <summary>Description of UploadPhoto.</summary>
            public const string UploadPhotoDescription = "Stores the photo (PNG or JPEG, at most 1 MB) of a person of the controller's type in the signed-in user's diocese, replacing the previous one.";

            /// <summary>Summary of UpdatePerson.</summary>
            public const string UpdatePersonSummary = "Update a person";

            /// <summary>Description of UpdatePerson.</summary>
            public const string UpdatePersonDescription = "Updates a person of the controller's type in the signed-in user's diocese; an empty password keeps the current one.";

            /// <summary>Summary of RemovePhoto.</summary>
            public const string RemovePhotoSummary = "Remove the photo";

            /// <summary>Description of RemovePhoto.</summary>
            public const string RemovePhotoDescription = "Removes the photo of a person of the controller's type in the signed-in user's diocese.";

            /// <summary>Summary of DeletePerson.</summary>
            public const string DeletePersonSummary = "Delete a person";

            /// <summary>Description of DeletePerson.</summary>
            public const string DeletePersonDescription = "Deletes (soft delete) a person of the controller's type in the signed-in user's diocese with the sign-in account and the photo.";
        }

        /// <summary>
        /// Swagger text of MenCongregationController and WomenCongregationController (the congregations present in the diocese, shared DPCommon service).
        /// </summary>
        public static class Congregation
        {
            /// <summary>Text shown under the MenCongregation controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationControllerDescription = "The congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): list, details, options, master search, provinces, add, edit and remove.";

            /// <summary>Text shown under the WomenCongregation controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationControllerDescription = "The congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): list, details, options, master search, provinces, add, edit and remove.";

            /// <summary>Summary of GetCongregations.</summary>
            public const string GetCongregationsSummary = "Get the congregations";

            /// <summary>Description of GetCongregations.</summary>
            public const string GetCongregationsDescription = "Returns one page of the congregations of the controller's type present in the signed-in user's diocese (server-side paging, search by the prefix of the name or abbreviation, sort by name, abbreviation, province, arrivedOn or status, optional status filter).";

            /// <summary>Summary of GetMasterOptions.</summary>
            public const string GetMasterOptionsSummary = "Search the congregation master";

            /// <summary>Description of GetMasterOptions.</summary>
            public const string GetMasterOptionsDescription = "Returns at most 20 active congregations of the controller's type that are not yet present in the diocese and whose name or abbreviation starts with the search text.";

            /// <summary>Summary of GetProvinceOptions.</summary>
            public const string GetProvinceOptionsSummary = "Get the provinces of a congregation";

            /// <summary>Description of GetProvinceOptions.</summary>
            public const string GetProvinceOptionsDescription = "Returns the active provinces of a congregation of the controller's type; a congregation of the other type gives none.";

            /// <summary>Summary of SaveCongregation.</summary>
            public const string SaveCongregationSummary = "Add a congregation to the diocese";

            /// <summary>Description of SaveCongregation.</summary>
            public const string SaveCongregationDescription = "Adds an active congregation of the master of the controller's type to the signed-in user's diocese with its province and arrival date; a congregation already present or a province of another congregation is refused.";

            /// <summary>Summary of DeleteCongregation.</summary>
            public const string DeleteCongregationSummary = "Remove a congregation from the diocese";

            /// <summary>Description of DeleteCongregation.</summary>
            public const string DeleteCongregationDescription = "Removes (soft delete) a congregation of the controller's type from the signed-in user's diocese; one of another diocese or type is not found, one with houses, parish links or documents is refused (409).";

            /// <summary>Summary of GetCongregation.</summary>
            public const string GetCongregationSummary = "Get a congregation of the diocese";

            /// <summary>Description of GetCongregation.</summary>
            public const string GetCongregationDescription = "Returns one congregation of the controller's type present in the signed-in user's diocese: the presence, the read-only card of the master and the counts of houses, current parish links and documents; one of another diocese or type is not found.";

            /// <summary>Summary of GetCongregationOptions.</summary>
            public const string GetCongregationOptionsSummary = "Get the congregations of the diocese for a select";

            /// <summary>Description of GetCongregationOptions.</summary>
            public const string GetCongregationOptionsDescription = "Returns the active congregations of the controller's type present in the signed-in user's diocese (presence id, name, abbreviation).";

            /// <summary>Summary of UpdateCongregation.</summary>
            public const string UpdateCongregationSummary = "Update a congregation of the diocese";

            /// <summary>Description of UpdateCongregation.</summary>
            public const string UpdateCongregationDescription = "Updates the province, dates, status, agreement, contact and notes of a congregation of the controller's type present in the signed-in user's diocese; the congregation itself never changes, a province of another congregation is refused.";
        }

        /// <summary>
        /// Swagger text of MenCongregationRequestController and WomenCongregationRequestController (the diocese's requests for a new congregation, shared DPCommon service).
        /// </summary>
        public static class CongregationRequest
        {
            /// <summary>Text shown under the MenCongregationRequest controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationRequestControllerDescription = "The signed-in user's diocese asks Acutis to add a congregation of men to the master (menu Religious Men Congregations, feature 71): list, send and withdraw.";

            /// <summary>Text shown under the WomenCongregationRequest controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationRequestControllerDescription = "The signed-in user's diocese asks Acutis to add a congregation of women to the master (menu Religious Women Congregations, feature 72): list, send and withdraw.";

            /// <summary>Summary of GetRequests.</summary>
            public const string GetRequestsSummary = "Get the requests";

            /// <summary>Description of GetRequests.</summary>
            public const string GetRequestsDescription = "Returns one page of the signed-in user's diocese's requests of the controller's type (pending first then newest by default; search by name prefix; sort by requestedAt, name or status; optional status filter).";

            /// <summary>Summary of SaveRequest.</summary>
            public const string SaveRequestSummary = "Send a request";

            /// <summary>Description of SaveRequest.</summary>
            public const string SaveRequestDescription = "Sends a request for a new congregation of the controller's type; a pending request of the same name, or a congregation of that name already present in the diocese, is refused.";

            /// <summary>Summary of WithdrawRequest.</summary>
            public const string WithdrawRequestSummary = "Withdraw a request";

            /// <summary>Description of WithdrawRequest.</summary>
            public const string WithdrawRequestDescription = "Withdraws a pending request of the signed-in user's diocese and the controller's type; a request that is no longer pending is refused.";
        }

        /// <summary>
        /// Swagger text of MenCongregationHouseController and WomenCongregationHouseController (the houses of a congregation present in the diocese, shared DPCommon service).
        /// </summary>
        public static class CongregationHouse
        {
            /// <summary>Text shown under the MenCongregationHouse controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationHouseControllerDescription = "The houses of the congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): list, details, options, add, edit and delete.";

            /// <summary>Text shown under the WomenCongregationHouse controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationHouseControllerDescription = "The houses of the congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): list, details, options, add, edit and delete.";

            /// <summary>Summary of GetHouses.</summary>
            public const string GetHousesSummary = "Get the houses of a congregation";

            /// <summary>Description of GetHouses.</summary>
            public const string GetHousesDescription = "Returns one page of the houses of a congregation of the controller's type in the signed-in user's diocese (server-side paging, search by name prefix, sort by name, type, parish, city, establishedOn or active, optional active filter).";

            /// <summary>Summary of GetHouse.</summary>
            public const string GetHouseSummary = "Get a house";

            /// <summary>Description of GetHouse.</summary>
            public const string GetHouseDescription = "Returns one house with every field of the edit dialog; a house of another diocese or type is not found.";

            /// <summary>Summary of GetHouseOptions.</summary>
            public const string GetHouseOptionsSummary = "Get the house types and houses";

            /// <summary>Description of GetHouseOptions.</summary>
            public const string GetHouseOptionsDescription = "Returns the active house types and the active houses of a congregation of the controller's type in the signed-in user's diocese.";

            /// <summary>Summary of SaveHouse.</summary>
            public const string SaveHouseSummary = "Add a house";

            /// <summary>Description of SaveHouse.</summary>
            public const string SaveHouseDescription = "Adds a house to a congregation of the controller's type in the signed-in user's diocese; a name already used, a parish of another diocese or an inactive house type is refused.";

            /// <summary>Summary of UpdateHouse.</summary>
            public const string UpdateHouseSummary = "Update a house";

            /// <summary>Description of UpdateHouse.</summary>
            public const string UpdateHouseDescription = "Updates a house of a congregation of the controller's type in the signed-in user's diocese with the same rules as the add.";

            /// <summary>Summary of DeleteHouse.</summary>
            public const string DeleteHouseSummary = "Delete a house";

            /// <summary>Description of DeleteHouse.</summary>
            public const string DeleteHouseDescription = "Deletes (soft delete) a house of a congregation of the controller's type in the signed-in user's diocese; one of another diocese or type is not found.";
        }

        /// <summary>
        /// Swagger text of MenCongregationParishController and WomenCongregationParishController (the parish links of a congregation present in the diocese, RC13, shared
        /// DPCommon service).
        /// </summary>
        public static class CongregationParish
        {
            /// <summary>Text shown under the MenCongregationParish controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationParishControllerDescription = "The parishes the congregations of men serve in or are entrusted with in the signed-in user's diocese (menu Religious Men Congregations, feature 71): list, parish search, link, edit, end and delete.";

            /// <summary>Text shown under the WomenCongregationParish controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationParishControllerDescription = "The parishes the congregations of women serve in in the signed-in user's diocese (menu Religious Women Congregations, feature 72; Entrusted is refused): list, parish search, link, edit, end and delete.";

            /// <summary>Summary of GetParishes.</summary>
            public const string GetParishesSummary = "Get the parish links of a congregation";

            /// <summary>Description of GetParishes.</summary>
            public const string GetParishesDescription = "Returns one page of the parish links of a congregation of the controller's type in the signed-in user's diocese (search by parish name prefix, sort by parish, linkKind, startedOn, agreementValidTo or endedOn, optional kind and current / ended filters).";

            /// <summary>Summary of GetParishOptions.</summary>
            public const string GetParishOptionsSummary = "Search the parishes of the diocese";

            /// <summary>Description of GetParishOptions.</summary>
            public const string GetParishOptionsDescription = "Returns at most 20 parishes of the signed-in user's diocese whose name starts with the search text; with a congregation, the parishes it already links with an open link are left out.";

            /// <summary>Summary of SaveParish.</summary>
            public const string SaveParishSummary = "Link a congregation to a parish";

            /// <summary>Description of SaveParish.</summary>
            public const string SaveParishDescription = "Links a congregation of the controller's type to a parish of the signed-in user's diocese as Serves In or (men only) Entrusted; a second open link to the parish, a parish already entrusted or a parish of another diocese is refused.";

            /// <summary>Summary of UpdateParish.</summary>
            public const string UpdateParishSummary = "Update a parish link";

            /// <summary>Description of UpdateParish.</summary>
            public const string UpdateParishDescription = "Updates the kind, start date, agreement end and notes of a parish link; the congregation and the parish never change.";

            /// <summary>Summary of EndParish.</summary>
            public const string EndParishSummary = "End a parish link";

            /// <summary>Description of EndParish.</summary>
            public const string EndParishDescription = "Records the end date of a current parish link; an end before the start or a link already ended is refused.";

            /// <summary>Summary of DeleteParish.</summary>
            public const string DeleteParishSummary = "Delete a parish link";

            /// <summary>Description of DeleteParish.</summary>
            public const string DeleteParishDescription = "Deletes (soft delete) a parish link entered by mistake; one of another diocese or type is not found.";
        }

        /// <summary>
        /// Swagger text of MenCongregationDocumentController and WomenCongregationDocumentController (the documents of a congregation present in the diocese, shared DPCommon
        /// service).
        /// </summary>
        public static class CongregationDocument
        {
            /// <summary>Text shown under the MenCongregationDocument controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationDocumentControllerDescription = "The documents of the congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): list, types, download, upload and delete.";

            /// <summary>Text shown under the WomenCongregationDocument controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationDocumentControllerDescription = "The documents of the congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): list, types, download, upload and delete.";

            /// <summary>Summary of GetDocuments.</summary>
            public const string GetDocumentsSummary = "Get the documents of a congregation";

            /// <summary>Description of GetDocuments.</summary>
            public const string GetDocumentsDescription = "Returns one page of the documents of a congregation of the controller's type in the signed-in user's diocese (search by title prefix, sort by title, type, documentDate or validTo, optional type filter).";

            /// <summary>Summary of GetDocumentTypeOptions.</summary>
            public const string GetDocumentTypeOptionsSummary = "Get the document types";

            /// <summary>Description of GetDocumentTypeOptions.</summary>
            public const string GetDocumentTypeOptionsDescription = "Returns the active congregation document types (Agreement With The Diocese, Bishop's Consent For A House, Decree, Constitutions, Other).";

            /// <summary>Summary of GetDocumentFile.</summary>
            public const string GetDocumentFileSummary = "Download a document";

            /// <summary>Description of GetDocumentFile.</summary>
            public const string GetDocumentFileDescription = "Returns the file of a document of a congregation of the controller's type in the signed-in user's diocese with its stored content type and its original file name; one of another diocese or type is not found.";

            /// <summary>Summary of SaveDocument.</summary>
            public const string SaveDocumentSummary = "Upload a document";

            /// <summary>Description of SaveDocument.</summary>
            public const string SaveDocumentDescription = "Uploads one PDF, JPEG or PNG file of at most 5 MB (checked by extension and first bytes, stored under a server-chosen name) with its type, title, dates and optional house.";

            /// <summary>Summary of DeleteDocument.</summary>
            public const string DeleteDocumentSummary = "Delete a document";

            /// <summary>Description of DeleteDocument.</summary>
            public const string DeleteDocumentDescription = "Deletes (soft delete) a document and removes its file; one of another diocese or type is not found.";
        }

        /// <summary>
        /// Swagger texts of the congregation formation controllers (phase RC3).
        /// </summary>
        public static class CongregationFormation
        {
            /// <summary>Text shown under the MenCongregationFormation controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationFormationControllerDescription = "The formation of the members of the congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): the members in formation with their current stage, the formation history of a member and the men's stages; read only.";

            /// <summary>Text shown under the WomenCongregationFormation controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationFormationControllerDescription = "The formation of the members of the congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): the members in formation with their current stage, the formation history of a member and the women's stages; read only.";

            /// <summary>Summary of GetFormation.</summary>
            public const string GetFormationSummary = "Get the members in formation of a congregation";

            /// <summary>Description of GetFormation.</summary>
            public const string GetFormationDescription = "Returns one page of the members of a congregation of the controller's type in the signed-in user's diocese who are in formation (status In Formation, or Active and neither perpetually professed nor ordained; pastors are not listed), with the current stage (the latest formation row of the person), since, entry and profession dates (server-side paging, search by first or last name prefix, sort by name, kind, stage, since, entryDate, firstProfessionDate or perpetualProfessionDate, optional current-stage filter).";

            /// <summary>Summary of GetMemberFormation.</summary>
            public const string GetMemberFormationSummary = "Get the formation history of a member";

            /// <summary>Description of GetMemberFormation.</summary>
            public const string GetMemberFormationDescription = "Returns the member (religious person or pastor, and the kind) and every formation row of the person in date order; a member of another diocese or type is not found. The rows are changed on the person form.";

            /// <summary>Summary of GetFormationStageOptions.</summary>
            public const string GetFormationStageOptionsSummary = "Get the formation stages of the type";

            /// <summary>Description of GetFormationStageOptions.</summary>
            public const string GetFormationStageOptionsDescription = "Returns the active formation stages of the controller's type: the men's stages (including Temporary Professed, Perpetually Professed and Diaconate) on the Men controller, the women's stages on the Women controller.";
        }

        /// <summary>
        /// Swagger texts of the MenCongregationMember and WomenCongregationMember controllers (the members of a congregation present in the diocese, decision RC5).
        /// </summary>
        public static class CongregationMember
        {
            /// <summary>Text shown under the MenCongregationMember controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationMemberControllerDescription = "The members of the congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): religious men, seminarians and pastors; list, details, person search, add, edit and unlink.";

            /// <summary>Text shown under the WomenCongregationMember controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationMemberControllerDescription = "The members of the congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): religious women; list, details, person search, add, edit and unlink.";

            /// <summary>Summary of GetMembers.</summary>
            public const string GetMembersSummary = "Get the members of a congregation";

            /// <summary>Description of GetMembers.</summary>
            public const string GetMembersDescription = "Returns one page of the members of a congregation of the controller's type in the signed-in user's diocese (server-side paging, search by first or last name prefix, sort by name, kind, status, entryDate, firstProfessionDate or perpetualProfessionDate, optional status filter).";

            /// <summary>Summary of GetMember.</summary>
            public const string GetMemberSummary = "Get a member";

            /// <summary>Description of GetMember.</summary>
            public const string GetMemberDescription = "Returns one member with the person summary and the congregation; a member of another diocese or type is not found.";

            /// <summary>Summary of GetPersonOptions.</summary>
            public const string GetPersonOptionsSummary = "Search the persons who can become members";

            /// <summary>Description of GetPersonOptions.</summary>
            public const string GetPersonOptionsDescription = "Returns at most 20 persons of the signed-in user's diocese who are not yet members of a congregation and whose first or last name starts with the search text: religious men, seminarians and pastors on the Men controller, religious women on the Women controller.";

            /// <summary>Summary of SaveMember.</summary>
            public const string SaveMemberSummary = "Add a member";

            /// <summary>Description of SaveMember.</summary>
            public const string SaveMemberDescription = "Adds an existing person (a religious person or, on the Men controller, a pastor) to a congregation of the controller's type in the signed-in user's diocese; a person of another diocese or type, a person already a member and dates out of order are refused.";

            /// <summary>Summary of UpdateMember.</summary>
            public const string UpdateMemberSummary = "Update a member";

            /// <summary>Description of UpdateMember.</summary>
            public const string UpdateMemberDescription = "Updates the entry and profession dates, the status and the notes of a member; the congregation and the person never change.";

            /// <summary>Summary of DeleteMember.</summary>
            public const string DeleteMemberSummary = "Unlink a member";

            /// <summary>Description of DeleteMember.</summary>
            public const string DeleteMemberDescription = "Unlinks (soft delete) a member from the congregation; the person stays and may join another congregation. One of another diocese or type is not found.";
        }
        /// <summary>
        /// Swagger texts of the MenCongregationAssignment and WomenCongregationAssignment controllers (the assignments of the members of a congregation present in the
        /// diocese, decision RC7, phase RC4).
        /// </summary>
        public static class CongregationAssignment
        {
            /// <summary>Text shown under the MenCongregationAssignment controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationAssignmentControllerDescription = "The assignments of the members of the congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): where a member lives and works; list, details, target options, add, edit, end and delete.";

            /// <summary>Text shown under the WomenCongregationAssignment controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationAssignmentControllerDescription = "The assignments of the members of the congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): where a member lives and works; list, details, target options, add, edit, end and delete.";

            /// <summary>Summary of GetAssignments.</summary>
            public const string GetAssignmentsSummary = "Get the assignments of a congregation or a member";

            /// <summary>Description of GetAssignments.</summary>
            public const string GetAssignmentsDescription = "Returns one page of the assignments of every member of a congregation (presenceId) or of one member (memberId) of the controller's type in the signed-in user's diocese, with the place, role, dates and the status derived on the server date (1 Current, 2 Ending Soon, 3 Overdue, 4 Ended); search by member name or place prefix, sort by member, kind, place, role, startDate, expectedEndDate, endDate or status, optional kind and status filters (1 Current, 2 Ending In 30 Days, 3 Overdue, 4 Ended).";

            /// <summary>Summary of GetAssignment.</summary>
            public const string GetAssignmentSummary = "Get an assignment";

            /// <summary>Description of GetAssignment.</summary>
            public const string GetAssignmentDescription = "Returns one assignment with every field of the edit dialog; one of another diocese or type is not found.";

            /// <summary>Summary of GetTargetOptions.</summary>
            public const string GetTargetOptionsSummary = "Get the places and roles of an assignment kind";

            /// <summary>Description of GetTargetOptions.</summary>
            public const string GetTargetOptionsDescription = "Returns, for one kind, the places (kind 1 the active houses of the congregation, kind 2 the active works of every congregation of the diocese, kind 3 the parish institutions and kind 4 the parishes of the diocese searched by name prefix, at most 20), the roles of the kind (House roles for a residence, Ministry roles otherwise) and, for kind 6, the countries.";

            /// <summary>Summary of SaveAssignment.</summary>
            public const string SaveAssignmentSummary = "Add an assignment";

            /// <summary>Description of SaveAssignment.</summary>
            public const string SaveAssignmentDescription = "Adds an assignment to a member: the kind and its place (a house of the member's congregation, a work of any congregation of the diocese, a parish institution or parish of the diocese, or a place name), the role, temporary with an expected end, the start date. A member has at most one current residence.";

            /// <summary>Summary of UpdateAssignment.</summary>
            public const string UpdateAssignmentSummary = "Update an assignment";

            /// <summary>Description of UpdateAssignment.</summary>
            public const string UpdateAssignmentDescription = "Updates an assignment (the member never changes; an ended assignment keeps its end date); the rules of the add apply.";

            /// <summary>Summary of EndAssignment.</summary>
            public const string EndAssignmentSummary = "End an assignment";

            /// <summary>Description of EndAssignment.</summary>
            public const string EndAssignmentDescription = "Sets the end date of a current assignment (not in the future, not before the start); an assignment already ended is refused.";

            /// <summary>Summary of DeleteAssignment.</summary>
            public const string DeleteAssignmentSummary = "Delete an assignment";

            /// <summary>Description of DeleteAssignment.</summary>
            public const string DeleteAssignmentDescription = "Deletes (soft delete) an assignment entered by mistake; one of another diocese or type is not found.";
        }

        /// <summary>
        /// Swagger texts of the MenCongregationAbsence and WomenCongregationAbsence controllers (the absences of the members of a congregation present in the diocese,
        /// decision RC8, phase RC4).
        /// </summary>
        public static class CongregationAbsence
        {
            /// <summary>Text shown under the MenCongregationAbsence controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationAbsenceControllerDescription = "The absences of the members of the congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): who is away, where and why; list, details, options, add, edit, record return and delete.";

            /// <summary>Text shown under the WomenCongregationAbsence controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationAbsenceControllerDescription = "The absences of the members of the congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): who is away, where and why; list, details, options, add, edit, record return and delete.";

            /// <summary>Summary of GetAbsences.</summary>
            public const string GetAbsencesSummary = "Get the absences of a congregation or a member";

            /// <summary>Description of GetAbsences.</summary>
            public const string GetAbsencesDescription = "Returns one page of the absences of every member of a congregation (presenceId) or of one member (memberId) of the controller's type in the signed-in user's diocese, with the status derived on the server date (1 Planned, 2 Away, 3 Overdue, 4 Returned) and whether the country differs from the diocese's; search by member name, city or host institution prefix, sort by member, purpose, country, city, startDate, expectedReturnDate, returnDate or status, optional status filter (1 Planned, 2 Away Now, 3 Overdue, 4 Returned).";

            /// <summary>Summary of GetAbsence.</summary>
            public const string GetAbsenceSummary = "Get an absence";

            /// <summary>Description of GetAbsence.</summary>
            public const string GetAbsenceDescription = "Returns one absence with every field of the edit dialog; one of another diocese or type is not found.";

            /// <summary>Summary of GetAbsenceOptions.</summary>
            public const string GetAbsenceOptionsSummary = "Get the purposes and countries of an absence";

            /// <summary>Description of GetAbsenceOptions.</summary>
            public const string GetAbsenceOptionsDescription = "Returns the active absence purposes, the active countries and the country of the signed-in user's diocese (the default).";

            /// <summary>Summary of SaveAbsence.</summary>
            public const string SaveAbsenceSummary = "Add an absence";

            /// <summary>Description of SaveAbsence.</summary>
            public const string SaveAbsenceDescription = "Records an absence of a member (purpose, country, city, host institution, address, contact, start, expected return and, for a past absence, the return); absences of one member cannot overlap.";

            /// <summary>Summary of UpdateAbsence.</summary>
            public const string UpdateAbsenceSummary = "Update an absence";

            /// <summary>Description of UpdateAbsence.</summary>
            public const string UpdateAbsenceDescription = "Updates an absence (the member never changes); the rules of the add apply.";

            /// <summary>Summary of RecordReturn.</summary>
            public const string RecordReturnSummary = "Record the return of an absence";

            /// <summary>Description of RecordReturn.</summary>
            public const string RecordReturnDescription = "Sets the return date of an absence (not in the future, not before the start); a return already recorded, or one that makes the absence overlap a later one, is refused.";

            /// <summary>Summary of DeleteAbsence.</summary>
            public const string DeleteAbsenceSummary = "Delete an absence";

            /// <summary>Description of DeleteAbsence.</summary>
            public const string DeleteAbsenceDescription = "Deletes (soft delete) an absence entered by mistake; one of another diocese or type is not found.";
        }

        /// <summary>
        /// Swagger text of MenCongregationWorkController and WomenCongregationWorkController (the works of a congregation present in the diocese, phase RC5, shared DPCommon
        /// service).
        /// </summary>
        public static class CongregationWork
        {
            /// <summary>Text shown under the MenCongregationWork controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationWorkControllerDescription = "The works (schools, hospitals, retreat houses, ...) of the congregations of men present in the signed-in user's diocese (menu Religious Men Congregations, feature 71): list, details, options, add, edit and delete.";

            /// <summary>Text shown under the WomenCongregationWork controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationWorkControllerDescription = "The works (schools, hospitals, retreat houses, ...) of the congregations of women present in the signed-in user's diocese (menu Religious Women Congregations, feature 72): list, details, options, add, edit and delete.";

            /// <summary>Summary of GetWorks.</summary>
            public const string GetWorksSummary = "Get the works of a congregation";

            /// <summary>Description of GetWorks.</summary>
            public const string GetWorksDescription = "Returns one page of the works of a congregation of the controller's type in the signed-in user's diocese (server-side paging, search by name prefix, sort by name, type, parish, city, startedOn or active, optional active and work type filters), each with its head.";

            /// <summary>Summary of GetWork.</summary>
            public const string GetWorkSummary = "Get a work";

            /// <summary>Description of GetWork.</summary>
            public const string GetWorkDescription = "Returns one work with every field of the edit dialog; a work of another diocese or type is not found.";

            /// <summary>Summary of GetWorkOptions.</summary>
            public const string GetWorkOptionsSummary = "Get the work types and the works of the diocese";

            /// <summary>Description of GetWorkOptions.</summary>
            public const string GetWorkOptionsDescription = "Returns the active work types and at most 20 active works of every congregation in the signed-in user's diocese (both types) whose name starts with the search.";

            /// <summary>Summary of SaveWork.</summary>
            public const string SaveWorkSummary = "Add a work";

            /// <summary>Description of SaveWork.</summary>
            public const string SaveWorkDescription = "Adds a work to a congregation of the controller's type in the signed-in user's diocese; a name already used, a parish or parish institution of another diocese or an inactive work type is refused.";

            /// <summary>Summary of UpdateWork.</summary>
            public const string UpdateWorkSummary = "Update a work";

            /// <summary>Description of UpdateWork.</summary>
            public const string UpdateWorkDescription = "Updates a work of a congregation of the controller's type in the signed-in user's diocese with the same rules as the add.";

            /// <summary>Summary of DeleteWork.</summary>
            public const string DeleteWorkSummary = "Delete a work";

            /// <summary>Description of DeleteWork.</summary>
            public const string DeleteWorkDescription = "Deletes (soft delete) a work of a congregation of the controller's type in the signed-in user's diocese; refused while current assignments point at it; one of another diocese or type is not found.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the CongregationAuthenticationController (Congregation portal, scheme "Congregation").
        /// </summary>
        public static class CongregationAuthentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of the Congregation portal (Provincials and Local Superiors): the Congregation access token, the profile, the password change and the forgot / reset password flow.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in to the Congregation portal";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of a congregation account and answers the Congregation token (its own audience: no staff endpoint accepts it) with the account: role, congregation, province and house.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Request a password reset link";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Mails a one-time reset link to a congregation account; the answer is the same neutral message whether or not the e-mail belongs to an account.";

            /// <summary>Summary of ResetPassword.</summary>
            public const string ResetPasswordSummary = "Reset the password";

            /// <summary>Description of ResetPassword.</summary>
            public const string ResetPasswordDescription = "Sets a new password with the token of a reset or invite link; the token works once.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get the signed-in account";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the signed-in congregation account, read fresh: the same object as the user of the sign-in answer.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change the password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the password of the signed-in congregation account when the current password is right.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalDashboardController (Congregation portal).
        /// </summary>
        public static class PortalDashboard
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dashboard of the Congregation portal: counts of the dioceses, houses and members in the scope of the signed-in account.";

            /// <summary>Summary of GetDashboard.</summary>
            public const string GetDashboardSummary = "Get the portal dashboard";

            /// <summary>Description of GetDashboard.</summary>
            public const string GetDashboardDescription = "Returns the dioceses, houses, members, members in formation, away now and overdue, and the pending approvals (0 until approvals exist) of the congregation, the province or the house of a Local Superior.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalPresenceController (Congregation portal).
        /// </summary>
        public static class PortalPresence
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dioceses where the congregation is present, read only in the Congregation portal (the diocese owns the presence and its agreement).";

            /// <summary>Summary of GetPresences.</summary>
            public const string GetPresencesSummary = "List the dioceses of the congregation";

            /// <summary>Description of GetPresences.</summary>
            public const string GetPresencesDescription = "Returns one page of the presences in the scope of the signed-in account (the congregation, the province, or the presence of the house of a Local Superior) with houses, members and away counts; search by diocese name prefix, sort by diocese, province, arrivedOn, status or agreementValidTo, optional status filter (1 Present, 2 Withdrawn).";

            /// <summary>Summary of GetPresence.</summary>
            public const string GetPresenceSummary = "Get one diocese of the congregation";

            /// <summary>Description of GetPresence.</summary>
            public const string GetPresenceDescription = "Returns one presence in scope with the agreement, the contact, the notes and the open parish links; one outside the scope is not found.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalUserController (Congregation portal, Provincial only).
        /// </summary>
        public static class PortalUser
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The accounts a Provincial manages in the Congregation portal: invite, edit, deactivate and send a new password link to the Local Superiors of the houses in scope.";

            /// <summary>Summary of GetUsers.</summary>
            public const string GetUsersSummary = "List the portal accounts";

            /// <summary>Description of GetUsers.</summary>
            public const string GetUsersDescription = "Returns one page of the accounts of the congregation within the province of the Provincial; search by first name, last name or e-mail prefix, sort by name, email, role, province, house, diocese, status or lastSignInAt, optional role and isActive filters.";

            /// <summary>Summary of GetUser.</summary>
            public const string GetUserSummary = "Get a portal account";

            /// <summary>Description of GetUser.</summary>
            public const string GetUserDescription = "Returns one account in the scope of the Provincial; one of another congregation or province is not found.";

            /// <summary>Summary of SaveUser.</summary>
            public const string SaveUserSummary = "Invite a Local Superior";

            /// <summary>Description of SaveUser.</summary>
            public const string SaveUserDescription = "Creates the account of the Local Superior of a house in scope and mails an invite link (valid 7 days) that sets the password; the e-mail must not be used by another account.";

            /// <summary>Summary of UpdateUser.</summary>
            public const string UpdateUserSummary = "Update a Local Superior";

            /// <summary>Description of UpdateUser.</summary>
            public const string UpdateUserDescription = "Updates the names, e-mail and house of a Local Superior in scope (Provincials are managed by Acutis).";

            /// <summary>Summary of DeactivateUser.</summary>
            public const string DeactivateUserSummary = "Deactivate a Local Superior";

            /// <summary>Description of DeactivateUser.</summary>
            public const string DeactivateUserDescription = "Deactivates a Local Superior in scope: the account can no longer sign in and its open session is refused on the next request.";

            /// <summary>Summary of ResetUserPassword.</summary>
            public const string ResetUserPasswordSummary = "Send a new password link";

            /// <summary>Description of ResetUserPassword.</summary>
            public const string ResetUserPasswordDescription = "Mails a new one-time password link (valid 7 days) to a Local Superior in scope; earlier links stop working.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalHouseController (Congregation portal, RC7).
        /// </summary>
        public static class PortalHouse
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The houses of the congregation in the Congregation portal.";

            /// <summary>Summary of GetHouseOptions.</summary>
            public const string GetHouseOptionsSummary = "Get the house types, houses and parishes for a select";

            /// <summary>Description of GetHouseOptions.</summary>
            public const string GetHouseOptionsDescription = "Returns the house types, the active houses in scope (of presenceId when given) and, with presenceId, at most 20 parishes of the diocese of the presence whose name starts with search.";

            /// <summary>Summary of GetHouses.</summary>
            public const string GetHousesSummary = "List the houses";

            /// <summary>Description of GetHouses.</summary>
            public const string GetHousesDescription = "Returns one page of the houses of every presence in scope (optional presenceId and isActive); search by name prefix, sort by name, diocese, type, parish, city, establishedOn or active. A Local Superior sees the own house only.";

            /// <summary>Summary of GetHouse.</summary>
            public const string GetHouseSummary = "Get a house";

            /// <summary>Description of GetHouse.</summary>
            public const string GetHouseDescription = "Returns one house in scope (the Diocese house detail); one of another congregation, province or (Local Superior) another house is not found.";

            /// <summary>Summary of SaveHouse.</summary>
            public const string SaveHouseSummary = "Add a house";

            /// <summary>Description of SaveHouse.</summary>
            public const string SaveHouseDescription = "Adds a house to a presence (diocese) of the congregation in scope with the rules of the Diocese house page; a Provincial only.";

            /// <summary>Summary of UpdateHouse.</summary>
            public const string UpdateHouseSummary = "Update a house";

            /// <summary>Description of UpdateHouse.</summary>
            public const string UpdateHouseDescription = "Updates a house in scope with the rules of the Diocese house page; a Local Superior may update the own house only.";

            /// <summary>Summary of DeleteHouse.</summary>
            public const string DeleteHouseSummary = "Delete a house";

            /// <summary>Description of DeleteHouse.</summary>
            public const string DeleteHouseDescription = "Deletes a house in scope; refused while it has current residents; a Provincial only.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalMemberController (Congregation portal, RC7).
        /// </summary>
        public static class PortalMember
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The members of the congregation in the Congregation portal: the religious person, the membership and the transfer between dioceses.";

            /// <summary>Summary of GetMembers.</summary>
            public const string GetMembersSummary = "List the members";

            /// <summary>Description of GetMembers.</summary>
            public const string GetMembersDescription = "Returns one page of the members of every presence in scope (optional presenceId, houseId of the current residence, memberStatus); search by first or last name prefix, sort by name, diocese, house, kind, status, entryDate, firstProfessionDate or perpetualProfessionDate. A Local Superior sees the current residents of the house.";

            /// <summary>Summary of GetMember.</summary>
            public const string GetMemberSummary = "Get a member";

            /// <summary>Description of GetMember.</summary>
            public const string GetMemberDescription = "Returns one member in scope with the person (birth date, e-mail, mobile, address) and the congregation.";

            /// <summary>Summary of GetTransferHistory.</summary>
            public const string GetTransferHistorySummary = "Get the transfer history of a member";

            /// <summary>Description of GetTransferHistory.</summary>
            public const string GetTransferHistoryDescription = "Returns every move of a member in scope between the dioceses of the congregation, newest first; empty for a member outside the scope.";

            /// <summary>Summary of SaveMember.</summary>
            public const string SaveMemberSummary = "Add a member";

            /// <summary>Description of SaveMember.</summary>
            public const string SaveMemberDescription = "Creates the religious person (role by kind: religious man, seminarian or religious woman) in the diocese of the presence and the membership in one transaction (RC18); a Provincial only.";

            /// <summary>Summary of UpdateMember.</summary>
            public const string UpdateMemberSummary = "Update a member";

            /// <summary>Description of UpdateMember.</summary>
            public const string UpdateMemberDescription = "Updates the religious person and the membership of a member in scope; a pastor member keeps the person record.";

            /// <summary>Summary of TransferMember.</summary>
            public const string TransferMemberSummary = "Transfer a member to another diocese";

            /// <summary>Description of TransferMember.</summary>
            public const string TransferMemberDescription = "Moves a member to another presence of the congregation in scope (RC18): the same person row gets the new diocese, the membership the new presence, the open assignments in the old diocese end on the transfer date and a history row is kept; a Provincial only.";

            /// <summary>Summary of DeleteMember.</summary>
            public const string DeleteMemberSummary = "Delete a member";

            /// <summary>Description of DeleteMember.</summary>
            public const string DeleteMemberDescription = "Unlinks a member in scope (the open assignments end; the person row stays); a Provincial only.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalFormationController (Congregation portal, RC7).
        /// </summary>
        public static class PortalFormation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The formation of the members in the Congregation portal: who is in formation, and the formation rows of a member.";

            /// <summary>Summary of GetFormation.</summary>
            public const string GetFormationSummary = "List the members in formation";

            /// <summary>Description of GetFormation.</summary>
            public const string GetFormationDescription = "Returns one page of the members in formation (the RC3 rule) of every presence in scope (optional presenceId and formationStageId on the current stage); search by name prefix, sort by name, diocese, kind, stage, since, entryDate, firstProfessionDate or perpetualProfessionDate.";

            /// <summary>Summary of GetMemberFormation.</summary>
            public const string GetMemberFormationSummary = "Get the formation of a member";

            /// <summary>Description of GetMemberFormation.</summary>
            public const string GetMemberFormationDescription = "Returns a member in scope with every formation row of the person in date order.";

            /// <summary>Summary of GetFormationStageOptions.</summary>
            public const string GetFormationStageOptionsSummary = "Get the formation stages";

            /// <summary>Description of GetFormationStageOptions.</summary>
            public const string GetFormationStageOptionsDescription = "Returns the active formation stages of the type of the congregation (men or women).";

            /// <summary>Summary of SaveMemberFormation.</summary>
            public const string SaveMemberFormationSummary = "Save a formation row";

            /// <summary>Description of SaveMemberFormation.</summary>
            public const string SaveMemberFormationDescription = "Adds a formation row of a member in scope (id null) or changes one of its rows; a pastor's formation is kept by the diocese.";

            /// <summary>Summary of DeleteMemberFormation.</summary>
            public const string DeleteMemberFormationSummary = "Delete a formation row";

            /// <summary>Description of DeleteMemberFormation.</summary>
            public const string DeleteMemberFormationDescription = "Deletes a formation row of a member in scope.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalAssignmentController (Congregation portal, RC7).
        /// </summary>
        public static class PortalAssignment
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The assignments of the members in the Congregation portal; parish and diocesan posts wait for the approval of the diocese.";

            /// <summary>Summary of GetAssignments.</summary>
            public const string GetAssignmentsSummary = "List the assignments";

            /// <summary>Description of GetAssignments.</summary>
            public const string GetAssignmentsDescription = "Returns one page of the assignments of one member (memberId) or of the members of the presences in scope (optional presenceId); filters assignmentKind, status, approvalStatus; each row carries approvalStatus (1 Pending, 2 Approved, 3 Declined, null when no approval is needed) and approvalNote.";

            /// <summary>Summary of GetAssignment.</summary>
            public const string GetAssignmentSummary = "Get an assignment";

            /// <summary>Description of GetAssignment.</summary>
            public const string GetAssignmentDescription = "Returns one assignment in scope with its approval.";

            /// <summary>Summary of GetTargetOptions.</summary>
            public const string GetTargetOptionsSummary = "Get the places of an assignment kind";

            /// <summary>Description of GetTargetOptions.</summary>
            public const string GetTargetOptionsDescription = "Returns the places of a kind in the diocese of the presence (houses, works, at most 20 parish institutions or parishes by name prefix), the roles of the kind and, for kind 6, the countries; a Provincial only.";

            /// <summary>Summary of SaveAssignment.</summary>
            public const string SaveAssignmentSummary = "Add an assignment";

            /// <summary>Description of SaveAssignment.</summary>
            public const string SaveAssignmentDescription = "Adds an assignment to a member in scope with the rules of the Diocese assignment page; kinds 3 Parish Institution, 4 Parish Ministry and 5 Diocesan Institution Or Office start Pending until the diocese approves them (RC19); a Provincial only.";

            /// <summary>Summary of UpdateAssignment.</summary>
            public const string UpdateAssignmentSummary = "Update an assignment";

            /// <summary>Description of UpdateAssignment.</summary>
            public const string UpdateAssignmentDescription = "Updates an assignment in scope; a change of the kind, place, role or start of a kind 3 to 5 assignment sets it back to Pending; a Provincial only.";

            /// <summary>Summary of EndAssignment.</summary>
            public const string EndAssignmentSummary = "End an assignment";

            /// <summary>Description of EndAssignment.</summary>
            public const string EndAssignmentDescription = "Ends an assignment in scope on the given date (not before its start); a Provincial only.";

            /// <summary>Summary of DeleteAssignment.</summary>
            public const string DeleteAssignmentSummary = "Delete an assignment";

            /// <summary>Description of DeleteAssignment.</summary>
            public const string DeleteAssignmentDescription = "Deletes an assignment in scope; a Provincial only.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalAbsenceController (Congregation portal, RC7).
        /// </summary>
        public static class PortalAbsence
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The away and abroad records of the members in the Congregation portal.";

            /// <summary>Summary of GetAbsences.</summary>
            public const string GetAbsencesSummary = "List the absences";

            /// <summary>Description of GetAbsences.</summary>
            public const string GetAbsencesDescription = "Returns one page of the absences of one member (memberId) or of the members of the presences in scope (optional presenceId); status 1 Planned, 2 Away Now, 3 Overdue, 4 Returned.";

            /// <summary>Summary of GetAbsence.</summary>
            public const string GetAbsenceSummary = "Get an absence";

            /// <summary>Description of GetAbsence.</summary>
            public const string GetAbsenceDescription = "Returns one absence in scope.";

            /// <summary>Summary of GetAbsenceOptions.</summary>
            public const string GetAbsenceOptionsSummary = "Get the absence options";

            /// <summary>Description of GetAbsenceOptions.</summary>
            public const string GetAbsenceOptionsDescription = "Returns the active purposes, the countries and the country of the diocese of presenceId (null without a presence in scope).";

            /// <summary>Summary of SaveAbsence.</summary>
            public const string SaveAbsenceSummary = "Add an absence";

            /// <summary>Description of SaveAbsence.</summary>
            public const string SaveAbsenceDescription = "Records an absence of a member in scope with the rules of the Diocese page (no overlap).";

            /// <summary>Summary of UpdateAbsence.</summary>
            public const string UpdateAbsenceSummary = "Update an absence";

            /// <summary>Description of UpdateAbsence.</summary>
            public const string UpdateAbsenceDescription = "Updates an absence in scope.";

            /// <summary>Summary of RecordReturn.</summary>
            public const string RecordReturnSummary = "Record a return";

            /// <summary>Description of RecordReturn.</summary>
            public const string RecordReturnDescription = "Records the return of an absence in scope (not before its start).";

            /// <summary>Summary of DeleteAbsence.</summary>
            public const string DeleteAbsenceSummary = "Delete an absence";

            /// <summary>Description of DeleteAbsence.</summary>
            public const string DeleteAbsenceDescription = "Deletes an absence in scope.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalWorkController (Congregation portal, RC7).
        /// </summary>
        public static class PortalWork
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The works of the congregation in the Congregation portal (schools, clinics, retreat houses...).";

            /// <summary>Summary of GetWorks.</summary>
            public const string GetWorksSummary = "List the works";

            /// <summary>Description of GetWorks.</summary>
            public const string GetWorksDescription = "Returns one page of the works of every presence in scope (optional presenceId, workTypeId, isActive); search by name prefix, sort by name, diocese, type, parish, city, startedOn or active.";

            /// <summary>Summary of GetWork.</summary>
            public const string GetWorkSummary = "Get a work";

            /// <summary>Description of GetWork.</summary>
            public const string GetWorkDescription = "Returns one work in scope (the Diocese work detail).";

            /// <summary>Summary of GetWorkOptions.</summary>
            public const string GetWorkOptionsSummary = "Get the work options";

            /// <summary>Description of GetWorkOptions.</summary>
            public const string GetWorkOptionsDescription = "Returns the active work types and, with presenceId, at most 20 parishes of the diocese of the presence whose name starts with search.";

            /// <summary>Summary of SaveWork.</summary>
            public const string SaveWorkSummary = "Add a work";

            /// <summary>Description of SaveWork.</summary>
            public const string SaveWorkDescription = "Adds a work to a presence in scope with the rules of the Diocese work page.";

            /// <summary>Summary of UpdateWork.</summary>
            public const string UpdateWorkSummary = "Update a work";

            /// <summary>Description of UpdateWork.</summary>
            public const string UpdateWorkDescription = "Updates a work in scope.";

            /// <summary>Summary of DeleteWork.</summary>
            public const string DeleteWorkSummary = "Delete a work";

            /// <summary>Description of DeleteWork.</summary>
            public const string DeleteWorkDescription = "Deletes a work in scope; refused while members are assigned to it.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PortalParishController (Congregation portal, RC7).
        /// </summary>
        public static class PortalParish
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The parishes the congregation serves in or is entrusted with, in the Congregation portal; a proposed link waits for the approval of the diocese.";

            /// <summary>Summary of GetParishes.</summary>
            public const string GetParishesSummary = "List the parish links";

            /// <summary>Description of GetParishes.</summary>
            public const string GetParishesDescription = "Returns one page of the parish links of every presence in scope (optional presenceId, linkKind, status 1 current / 2 ended, approvalStatus); each row carries approvalStatus (null when the diocese entered the link) and approvalNote.";

            /// <summary>Summary of ProposeParish.</summary>
            public const string ProposeParishSummary = "Propose a parish link";

            /// <summary>Description of ProposeParish.</summary>
            public const string ProposeParishDescription = "Proposes a Serves In or Entrusted (men only) link of a presence in scope to a parish of its diocese; the link is Pending until the diocese approves it (RC19).";
        }

        /// <summary>
        /// Swagger text of MenCongregationApprovalController and WomenCongregationApprovalController (the Diocese Approvals inbox and the read-only switch, phase RC8).
        /// </summary>
        public static class CongregationApproval
        {
            /// <summary>Text shown under the MenCongregationApproval controller name on the Swagger and Scalar pages.</summary>
            public const string MenCongregationApprovalControllerDescription = "The assignments to diocesan posts and the parish links the congregations of men proposed in their portal (menu Religious Men Congregations, feature 71): list, get, approve, decline, pending counts and the read-only switch.";

            /// <summary>Text shown under the WomenCongregationApproval controller name on the Swagger and Scalar pages.</summary>
            public const string WomenCongregationApprovalControllerDescription = "The assignments to diocesan posts and the parish links the congregations of women proposed in their portal (menu Religious Women Congregations, feature 72): list, get, approve, decline, pending counts and the read-only switch.";

            /// <summary>Summary of GetApprovals.</summary>
            public const string GetApprovalsSummary = "Get the approvals";

            /// <summary>Description of GetApprovals.</summary>
            public const string GetApprovalsDescription = "Returns one page of the proposed assignments and parish links of the controller's type in the signed-in user's diocese (optionally of one congregation; filters item kind, status, assignment kind; search by member, congregation or place prefix; sort kind, congregation, member, place, proposedOn, startDate, status; default pending first, newest first).";

            /// <summary>Summary of GetApproval.</summary>
            public const string GetApprovalSummary = "Get one approval item";

            /// <summary>Description of GetApproval.</summary>
            public const string GetApprovalDescription = "Returns one proposed assignment (itemKind 1) or parish link (itemKind 2) of the controller's type in the signed-in user's diocese.";

            /// <summary>Summary of GetPendingCounts.</summary>
            public const string GetPendingCountsSummary = "Get the pending counts";

            /// <summary>Description of GetPendingCounts.</summary>
            public const string GetPendingCountsDescription = "Returns the number of pending items of every congregation of the controller's type in the signed-in user's diocese that has any.";

            /// <summary>Summary of GetPortalManaged.</summary>
            public const string GetPortalManagedSummary = "Get the read-only switch";

            /// <summary>Description of GetPortalManaged.</summary>
            public const string GetPortalManagedDescription = "Tells whether an active portal user of the congregation covers the presence; the diocese then only reads its houses, members, formation, assignments, absences and works.";

            /// <summary>Summary of ApproveItem.</summary>
            public const string ApproveItemSummary = "Approve an item";

            /// <summary>Description of ApproveItem.</summary>
            public const string ApproveItemDescription = "Approves a pending assignment or parish link with an optional note; the approver and the time are recorded.";

            /// <summary>Summary of DeclineItem.</summary>
            public const string DeclineItemSummary = "Decline an item";

            /// <summary>Description of DeclineItem.</summary>
            public const string DeclineItemDescription = "Declines a pending assignment or parish link with a required note; the row stays and is no longer current.";
        }
    }
}