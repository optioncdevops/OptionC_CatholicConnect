namespace CatholicConnect.Parish.API.Constants
{
    /// <summary>
    /// Swagger text of the Parish microservice. The controller description is used in
    /// <c>[SwaggerTag(ParishSwaggerOperationDocs.ParishControllerDescription)]</c> on the controller; the operation summary and description are used in
    /// <c>[SwaggerOperation(Summary = ParishSwaggerOperationDocs.GetXxxSummary, Description = ParishSwaggerOperationDocs.GetXxxDescription)]</c> on every action.
    /// Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and <c>{Action}Description</c>
    /// (one sentence), grouped in a nested class per feature.
    /// </summary>
    public static class ParishSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string ParishControllerDescription = "Endpoints for Parish operations.";

        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of parish users: access token, session, role switch and password change.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of a parish user and returns the access token, the user, the roles and the menu.";

            /// <summary>Summary of SwitchRole.</summary>
            public const string SwitchRoleSummary = "Switch role";

            /// <summary>Description of SwitchRole.</summary>
            public const string SwitchRoleDescription = "Issues a new access token and menu for another role the signed-in user holds.";

            /// <summary>Summary of SwitchParish.</summary>
            public const string SwitchParishSummary = "Switch parish";

            /// <summary>Description of SwitchParish.</summary>
            public const string SwitchParishDescription = "Issues a new access token for another parish of the cluster the signed-in user's own parish belongs to; the user keeps the rights of the own parish.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in user, the roles and the menu of the current role, read fresh from the database.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in user's password after checking the current one.";

            /// <summary>Summary of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchSummary = "Sign in from CFR";

            /// <summary>Description of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchDescription = "Signs a parish user in with the one-time code CFR put in the launch URL: the API exchanges the code with CFR, which proves the e-mail and the parish the person chose, and signs in the matching Parish portal account without a password.";

            /// <summary>Summary of ConsumeLoginTransfer.</summary>
            public const string ConsumeLoginTransferSummary = "Sign in with a transfer";

            /// <summary>Description of ConsumeLoginTransfer.</summary>
            public const string ConsumeLoginTransferDescription = "Signs in as the administrator of a parish with the one-time transfer an Acutis administrator made; the transfer works once, expires after two minutes and is only valid for this portal.";
        }

        /// <summary>
        /// Swagger text of UserRightController.
        /// </summary>
        public static class UserRight
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The menu rights of the roles in the signed-in user's parish: which roles may open which pages, read only or read and write.";

            /// <summary>Summary of GetRightRoles.</summary>
            public const string GetRightRolesSummary = "Get roles of the parish";

            /// <summary>Description of GetRightRoles.</summary>
            public const string GetRightRolesDescription = "Returns the roles whose rights the parish can edit: the global roles plus the roles the parish added, by name.";

            /// <summary>Summary of GetRights.</summary>
            public const string GetRightsSummary = "Get rights of a role";

            /// <summary>Description of GetRights.</summary>
            public const string GetRightsDescription = "Returns the Parish menu with the effective access of one role in the signed-in user's parish (the parish row, else the default of the role, else Deny); headers and groups are marked as not grantable.";

            /// <summary>Summary of SaveRights.</summary>
            public const string SaveRightsSummary = "Save rights of a role";

            /// <summary>Description of SaveRights.</summary>
            public const string SaveRightsDescription = "Saves the access of one role to the pages of the Parish menu for the signed-in user's parish in one transaction; refuses a header, a role of another parish and any save that would take away the User Rights access of the signed-in user or of the Admin role.";
        }

        /// <summary>
        /// Swagger text of SupportDataController.
        /// </summary>
        public static class SupportData
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The support lists of the signed-in user's parish (Data Acquisition): song categories, parish roles, study levels, programs, occupations, blog and forum categories and tags.";

            /// <summary>Summary of GetSupportData.</summary>
            public const string GetSupportDataSummary = "Get a support list";

            /// <summary>Description of GetSupportData.</summary>
            public const string GetSupportDataDescription = "Returns one page of a list of the parish, searched by the start of the name and sorted by name (or by study level for programs), with the flags that say whether a row is read only or in use.";

            /// <summary>Summary of GetSupportDataById.</summary>
            public const string GetSupportDataByIdSummary = "Get a support row";

            /// <summary>Description of GetSupportDataById.</summary>
            public const string GetSupportDataByIdDescription = "Returns one row of a list of the parish for the edit form.";

            /// <summary>Summary of GetStudyLevelOptions.</summary>
            public const string GetStudyLevelOptionsSummary = "Get study levels";

            /// <summary>Description of GetStudyLevelOptions.</summary>
            public const string GetStudyLevelOptionsDescription = "Returns the study levels of the parish by name, for the Program form and the Program list filter.";

            /// <summary>Summary of SaveSupportData.</summary>
            public const string SaveSupportDataSummary = "Add a support row";

            /// <summary>Description of SaveSupportData.</summary>
            public const string SaveSupportDataDescription = "Adds a row to a list of the parish; the name must be free in that list, and a program needs a study level of the parish. A new parish role gets no right until the User Rights screen grants it.";

            /// <summary>Summary of UpdateSupportData.</summary>
            public const string UpdateSupportDataSummary = "Rename a support row";

            /// <summary>Description of UpdateSupportData.</summary>
            public const string UpdateSupportDataDescription = "Renames a row of a list of the parish (and moves a program to another study level); a global role is read only.";

            /// <summary>Summary of DeleteSupportData.</summary>
            public const string DeleteSupportDataSummary = "Delete a support row";

            /// <summary>Description of DeleteSupportData.</summary>
            public const string DeleteSupportDataDescription = "Deletes a row of a list of the parish; a global role and a row that other records refer to are refused.";
        }

        /// <summary>
        /// Swagger text of CertificateTemplateController (Report Settings).
        /// </summary>
        public static class CertificateTemplate
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The certificate templates of the signed-in user's parish: the built-in layouts and the parish's own designs each sacrament certificate can be printed with, and the one the parish uses.";

            /// <summary>Summary of GetCertificateTemplates.</summary>
            public const string GetCertificateTemplatesSummary = "Get the certificate templates";

            /// <summary>Description of GetCertificateTemplates.</summary>
            public const string GetCertificateTemplatesDescription = "Returns every certificate template of the four sacraments the parish can use, built-in and its own, with the one the parish prints marked as selected.";

            /// <summary>Summary of GetCertificateTemplateOptions.</summary>
            public const string GetCertificateTemplateOptionsSummary = "Get the template choices";

            /// <summary>Description of GetCertificateTemplateOptions.</summary>
            public const string GetCertificateTemplateOptionsDescription = "Returns the templates a certificate can be printed with and the one the parish prints by default, for the certificate pages.";

            /// <summary>Summary of CreateCertificateTemplate.</summary>
            public const string CreateCertificateTemplateSummary = "Create a certificate template";

            /// <summary>Description of CreateCertificateTemplate.</summary>
            public const string CreateCertificateTemplateDescription = "Creates a template of the parish for one sacrament, blank or as an independent copy of a template it can use, to be designed in the report designer.";

            /// <summary>Summary of SaveCertificateTemplate.</summary>
            public const string SaveCertificateTemplateSummary = "Save a certificate template";

            /// <summary>Description of SaveCertificateTemplate.</summary>
            public const string SaveCertificateTemplateDescription = "Sets the template the parish prints one sacrament certificate with.";

            /// <summary>Summary of UpdateCertificateTemplate.</summary>
            public const string UpdateCertificateTemplateSummary = "Rename a certificate template";

            /// <summary>Description of UpdateCertificateTemplate.</summary>
            public const string UpdateCertificateTemplateDescription = "Changes the name and description of one of the parish's own certificate templates.";

            /// <summary>Summary of DeleteCertificateTemplate.</summary>
            public const string DeleteCertificateTemplateSummary = "Delete a certificate template";

            /// <summary>Description of DeleteCertificateTemplate.</summary>
            public const string DeleteCertificateTemplateDescription = "Deletes one of the parish's own certificate templates; where the parish had chosen it, it prints its default layout again.";

            /// <summary>Summary of GetCertificateTemplateBanner.</summary>
            public const string GetCertificateTemplateBannerSummary = "Get a template banner";

            /// <summary>Description of GetCertificateTemplateBanner.</summary>
            public const string GetCertificateTemplateBannerDescription = "Returns the banner image of one of the parish's own certificate templates, the picture its tile shows on the Report Settings page.";

            /// <summary>Summary of UploadCertificateTemplateBanner.</summary>
            public const string UploadCertificateTemplateBannerSummary = "Upload a template banner";

            /// <summary>Description of UploadCertificateTemplateBanner.</summary>
            public const string UploadCertificateTemplateBannerDescription = "Stores a PNG or JPEG image of at most 1 MB as the banner of one of the parish's own certificate templates, replacing the previous one.";

            /// <summary>Summary of RemoveCertificateTemplateBanner.</summary>
            public const string RemoveCertificateTemplateBannerSummary = "Remove a template banner";

            /// <summary>Description of RemoveCertificateTemplateBanner.</summary>
            public const string RemoveCertificateTemplateBannerDescription = "Removes the banner image of one of the parish's own certificate templates; its tile shows the placeholder again.";
        }

        /// <summary>
        /// Swagger text of ParishSettingController.
        /// </summary>
        public static class ParishSetting
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The General Settings of the signed-in user's parish: the optional id and register prefixes, the Member Portal switches and the banner images (the public registration switch is set on New Registrations).";

            /// <summary>Summary of GetSetting.</summary>
            public const string GetSettingSummary = "Get the settings";

            /// <summary>Description of GetSetting.</summary>
            public const string GetSettingDescription = "Returns the code format switch, the nine prefixes, the registration switch and the banner images of the parish; a parish without saved settings has automatic ids and no prefix.";

            /// <summary>Summary of SaveSetting.</summary>
            public const string SaveSettingSummary = "Save the settings";

            /// <summary>Description of SaveSetting.</summary>
            public const string SaveSettingDescription = "Saves the code format switch, the optional prefixes (kept only for automatic ids; an id without a prefix is the number alone) and the Member Portal switches of the parish in one transaction; the registration switch is kept.";

            /// <summary>Summary of GetBanner.</summary>
            public const string GetBannerSummary = "Get a banner image";

            /// <summary>Description of GetBanner.</summary>
            public const string GetBannerDescription = "Returns one banner of the parish as an image file (image/png or image/jpeg).";

            /// <summary>Summary of SaveBanner.</summary>
            public const string SaveBannerSummary = "Upload a banner image";

            /// <summary>Description of SaveBanner.</summary>
            public const string SaveBannerDescription = "Stores one PNG or JPEG banner (at most 2 MB) of the parish under a server-chosen name; a parish keeps at most 10 banners.";

            /// <summary>Summary of DeleteBanner.</summary>
            public const string DeleteBannerSummary = "Delete a banner image";

            /// <summary>Description of DeleteBanner.</summary>
            public const string DeleteBannerDescription = "Deletes one banner of the parish and its file.";
        }

        /// <summary>
        /// Swagger text of ProfileController.
        /// </summary>
        public static class Profile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in user's own profile: the account (read only), the contact details and the photo.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get my profile";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the name, e-mail, role and parish of the signed-in user with the mobile number, the mailing and physical addresses and whether a photo is stored.";

            /// <summary>Summary of GetOptions.</summary>
            public const string GetOptionsSummary = "Get the contact options";

            /// <summary>Description of GetOptions.</summary>
            public const string GetOptionsDescription = "Returns the active countries (with whether they have states) and the active states with their country, for the Contact Details dialog.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get my photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns the photo of the signed-in user as an image file (image/png or image/jpeg).";

            /// <summary>Summary of UploadPhoto.</summary>
            public const string UploadPhotoSummary = "Upload my photo";

            /// <summary>Description of UploadPhoto.</summary>
            public const string UploadPhotoDescription = "Stores a PNG or JPEG photo (at most 1 MB) of the signed-in user under a server-chosen name and removes the previous one.";

            /// <summary>Summary of UpdateContact.</summary>
            public const string UpdateContactSummary = "Save my contact details";

            /// <summary>Description of UpdateContact.</summary>
            public const string UpdateContactDescription = "Saves the mobile number, the mailing address and the physical address (or marks it the same as the mailing address) of the signed-in user; a state must belong to its country and is required where the country has states.";

            /// <summary>Summary of UpdateMobile.</summary>
            public const string UpdateMobileSummary = "Save my mobile number";

            /// <summary>Description of UpdateMobile.</summary>
            public const string UpdateMobileDescription = "Saves only the mobile number of the signed-in user (at least 10 digits); the addresses are left as they are.";

            /// <summary>Summary of ChangeEmail.</summary>
            public const string ChangeEmailSummary = "Change my sign-in email";

            /// <summary>Description of ChangeEmail.</summary>
            public const string ChangeEmailDescription = "Changes the sign-in e-mail of the signed-in user after checking the current password; an e-mail used by another account is refused (409). The CFR user worker pushes the new e-mail on its next round.";

            /// <summary>Summary of RemovePhoto.</summary>
            public const string RemovePhotoSummary = "Remove my photo";

            /// <summary>Description of RemovePhoto.</summary>
            public const string RemovePhotoDescription = "Removes the photo of the signed-in user and its file.";

            /// <summary>Summary of GetMySignature.</summary>
            public const string GetMySignatureSummary = "Get my signature";

            /// <summary>Description of GetMySignature.</summary>
            public const string GetMySignatureDescription = "Returns the signature of the signed-in user as an image (PNG or JPEG); a Member has none.";

            /// <summary>Summary of UploadMySignature.</summary>
            public const string UploadMySignatureSummary = "Upload my signature";

            /// <summary>Description of UploadMySignature.</summary>
            public const string UploadMySignatureDescription = "Stores one PNG or JPEG signature (at most 1 MB) of the signed-in user under a server-chosen name and removes the signature it replaces; it is printed where the user signs a certificate. A Member cannot have one.";

            /// <summary>Summary of RemoveMySignature.</summary>
            public const string RemoveMySignatureSummary = "Remove my signature";

            /// <summary>Description of RemoveMySignature.</summary>
            public const string RemoveMySignatureDescription = "Removes the signature of the signed-in user and its file.";
        }

        /// <summary>
        /// Swagger text of ChurchProfileController.
        /// </summary>
        public static class ChurchProfile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The diocese and the deanery of the signed-in user's parish, read only.";

            /// <summary>Summary of GetDiocese.</summary>
            public const string GetDioceseSummary = "Get the diocese";

            /// <summary>Description of GetDiocese.</summary>
            public const string GetDioceseDescription = "Returns the diocese of the parish with its bishop and the number of parishes, mission parishes and deaneries.";

            /// <summary>Summary of GetVicariate.</summary>
            public const string GetVicariateSummary = "Get the deanery";

            /// <summary>Description of GetVicariate.</summary>
            public const string GetVicariateDescription = "Returns the deanery of the parish with its vicar and counts; 404 when the parish has no deanery.";
        }

        /// <summary>
        /// Swagger text of ParishProfileController.
        /// </summary>
        public static class ParishProfile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The profile of the signed-in user's parish: the details, clergy, logo and mission parishes; the edit of the profile; the current pastors.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get the parish profile";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the parish with the names of its diocese, deanery, parish priest, state and country, its clergy (the parish priest first with isParishPriest, then the pastors, associate and assistant pastors), its mission parishes, whether a logo is stored, its office timings by day and time (kept on Worship Settings), its mass schedule from today, its active ministries, its active staff (name, designation and contact e-mail) and the pastor message (the text and its last save; null when none is saved), for every role that may open the Parish page.";

            /// <summary>Summary of GetOptions.</summary>
            public const string GetOptionsSummary = "Get the profile form lists";

            /// <summary>Description of GetOptions.</summary>
            public const string GetOptionsDescription = "Returns the deaneries of the diocese, the pastor candidates (for the Parish Priest and the Pastors selects), the clergy candidates, the countries and the states for the edit form.";

            /// <summary>Summary of GetLogo.</summary>
            public const string GetLogoSummary = "Get the parish logo";

            /// <summary>Description of GetLogo.</summary>
            public const string GetLogoDescription = "Returns the logo of the parish as an image file (image/png or image/jpeg).";

            /// <summary>Summary of GetPastors.</summary>
            public const string GetPastorsSummary = "Get the pastors";

            /// <summary>Description of GetPastors.</summary>
            public const string GetPastorsDescription = "Returns the current parish priest (role Parish Priest, isParishPriest), pastors, associate pastors and assistant pastors of the parish with their role and e-mail.";

            /// <summary>Summary of GetParishCluster.</summary>
            public const string GetParishClusterSummary = "Get the cluster of the parish";

            /// <summary>Description of GetParishCluster.</summary>
            public const string GetParishClusterDescription = "Returns the cluster the parish belongs to (kept by the Diocese portal) with its main parish, its parishes and the clergy serving it; the cluster is null when the parish is in no cluster.";

            /// <summary>Summary of GetPastorHistory.</summary>
            public const string GetPastorHistorySummary = "Get the pastor history";

            /// <summary>Description of GetPastorHistory.</summary>
            public const string GetPastorHistoryDescription = "Returns one page of the priests posted to the parish with their role and the dates from and to (no end date while still serving), newest first by default; sort keys pastor, role, dateFrom, dateTo.";

            /// <summary>Summary of UpdateParish.</summary>
            public const string UpdateParishSummary = "Save the parish profile";

            /// <summary>Description of UpdateParish.</summary>
            public const string UpdateParishDescription = "Saves the details, deanery, parish priest, pastors and other clergy of the parish in one transaction (a person in one list only, the parish priest in none), with a new logo (PNG or JPEG, at most 1 MB) or the current one removed; the code and the diocese never change.";
        }

        /// <summary>
        /// Swagger text of MissionParishController.
        /// </summary>
        public static class MissionParish
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The mission parishes of the signed-in user's parish.";

            /// <summary>Summary of GetMissionParishes.</summary>
            public const string GetMissionParishesSummary = "Get the mission parishes";

            /// <summary>Description of GetMissionParishes.</summary>
            public const string GetMissionParishesDescription = "Returns one page of the mission parishes of the parish, searched by the start of the name or code and sorted by code, name, patron, establishment date or city.";

            /// <summary>Summary of GetMissionParish.</summary>
            public const string GetMissionParishSummary = "Get a mission parish";

            /// <summary>Description of GetMissionParish.</summary>
            public const string GetMissionParishDescription = "Returns one mission parish of the parish for the edit form.";

            /// <summary>Summary of GetOptions.</summary>
            public const string GetOptionsSummary = "Get the mission parish form lists";

            /// <summary>Description of GetOptions.</summary>
            public const string GetOptionsDescription = "Returns the countries, the states, whether the diocese generates the codes and the main parish's country and state (the defaults of a new form).";

            /// <summary>Summary of SaveMissionParish.</summary>
            public const string SaveMissionParishSummary = "Add a mission parish";

            /// <summary>Description of SaveMissionParish.</summary>
            public const string SaveMissionParishDescription = "Adds a mission parish to the parish; the code is generated from the diocese counter or typed when the diocese does not generate codes; the e-mail must be free.";

            /// <summary>Summary of UpdateMissionParish.</summary>
            public const string UpdateMissionParishSummary = "Update a mission parish";

            /// <summary>Description of UpdateMissionParish.</summary>
            public const string UpdateMissionParishDescription = "Updates a mission parish of the parish; the code never changes.";

            /// <summary>Summary of DeleteMissionParish.</summary>
            public const string DeleteMissionParishSummary = "Delete a mission parish";

            /// <summary>Description of DeleteMissionParish.</summary>
            public const string DeleteMissionParishDescription = "Deletes (soft delete) a mission parish of the parish; refused while users are attached to it or it owns or houses an institution of the register.";
        }

        /// <summary>
        /// Swagger text of FamilyController.
        /// </summary>
        public static class Family
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The families of the signed-in user's parish: the list, the add with the first members, the edit, the delete and the bulk edit.";

            /// <summary>Summary of GetFamilies.</summary>
            public const string GetFamiliesSummary = "Get families";

            /// <summary>Description of GetFamilies.</summary>
            public const string GetFamiliesDescription = "Returns one page of the families of the parish, searched and sorted on the server; a Member sees the own family only.";

            /// <summary>Summary of GetFamily.</summary>
            public const string GetFamilySummary = "Get a family";

            /// <summary>Description of GetFamily.</summary>
            public const string GetFamilyDescription = "Returns one family of the parish with its members, the head first.";

            /// <summary>Summary of GetFamilyOptions.</summary>
            public const string GetFamilyOptionsSummary = "Get family form lists";

            /// <summary>Description of GetFamilyOptions.</summary>
            public const string GetFamilyOptionsDescription = "Returns the mission parishes, countries, states, the code setting and the lookups of the Add Member dialog in one call.";

            /// <summary>Summary of GetFamilyHouseholds.</summary>
            public const string GetFamilyHouseholdsSummary = "Get households for a new family";

            /// <summary>Description of GetFamilyHouseholds.</summary>
            public const string GetFamilyHouseholdsDescription = "Returns one page of the active households of the parish, searched on code and name, for the Household select of the Add Family form when Create As Household is not ticked.";

            /// <summary>Summary of SaveFamily.</summary>
            public const string SaveFamilySummary = "Add a family";

            /// <summary>Description of SaveFamily.</summary>
            public const string SaveFamilyDescription = "Adds a family with its first members in one transaction; the codes are generated from the parish counters or typed when the parish types its ids; a member given sign-in access gets an account; the family either becomes a new household of its own (Create As Household) or joins a chosen active household.";

            /// <summary>Summary of UpdateFamily.</summary>
            public const string UpdateFamilySummary = "Update a family";

            /// <summary>Description of UpdateFamily.</summary>
            public const string UpdateFamilyDescription = "Updates a family of the parish; the code never changes and a status change cascades to the members and their sign-in.";

            /// <summary>Summary of DeleteFamily.</summary>
            public const string DeleteFamilySummary = "Delete a family";

            /// <summary>Description of DeleteFamily.</summary>
            public const string DeleteFamilyDescription = "Deletes (soft delete) a family of the parish; refused while it has live members.";

            /// <summary>Summary of BulkUpdateFamilies.</summary>
            public const string BulkUpdateFamiliesSummary = "Bulk edit families";

            /// <summary>Description of BulkUpdateFamilies.</summary>
            public const string BulkUpdateFamiliesDescription = "Changes only the filled fields of the selected families; a status change cascades to the members and their sign-in.";
        }

        /// <summary>
        /// Swagger text of FamilyHeadController.
        /// </summary>
        public static class FamilyHead
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Changes the Head of Family of a family of the signed-in user's parish, shows the head history and lists the families whose head is not valid.";

            /// <summary>Summary of GetFamilyHeadCandidates.</summary>
            public const string GetFamilyHeadCandidatesSummary = "Get head candidates";

            /// <summary>Description of GetFamilyHeadCandidates.</summary>
            public const string GetFamilyHeadCandidatesDescription = "Returns the active members of a family, 18 or older, whose relationship is head-eligible, with the current head flagged.";

            /// <summary>Summary of GetFamilyHeadHistory.</summary>
            public const string GetFamilyHeadHistorySummary = "Get head history";

            /// <summary>Description of GetFamilyHeadHistory.</summary>
            public const string GetFamilyHeadHistoryDescription = "Returns the changes of the Head of Family of a family of the parish, latest first, whatever path made them.";

            /// <summary>Summary of GetFamilyHeadIssues.</summary>
            public const string GetFamilyHeadIssuesSummary = "Get head of family report";

            /// <summary>Description of GetFamilyHeadIssues.</summary>
            public const string GetFamilyHeadIssuesDescription = "Returns one page of the families of the parish whose head is missing or not valid, with the reason and the number of eligible members; nothing is changed.";

            /// <summary>Summary of ChangeFamilyHead.</summary>
            public const string ChangeFamilyHeadSummary = "Change the head of family";

            /// <summary>Description of ChangeFamilyHead.</summary>
            public const string ChangeFamilyHeadDescription = "Makes an eligible member the Head of Family in one transaction, records the previous and the new head with the effective date and the reason, and notifies both.";
        }

        /// <summary>
        /// Swagger texts of HouseholdController (feature 303 Households, script 852).
        /// </summary>
        public static class Household
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Manages the households of the signed-in user's parish: the families that live together, their own address and the Head of Household.";

            /// <summary>Summary of GetHouseholds.</summary>
            public const string GetHouseholdsSummary = "Get households";

            /// <summary>Description of GetHouseholds.</summary>
            public const string GetHouseholdsDescription = "Returns one page of the households of the parish with the head, the number of families and members, the address and the status; searched, sorted and filtered on the server.";

            /// <summary>Summary of GetHousehold.</summary>
            public const string GetHouseholdSummary = "Get a household";

            /// <summary>Description of GetHousehold.</summary>
            public const string GetHouseholdDescription = "Returns a household of the parish with its current families, the members of those families and the association history.";

            /// <summary>Summary of GetHouseholdOptions.</summary>
            public const string GetHouseholdOptionsSummary = "Get household form lists";

            /// <summary>Description of GetHouseholdOptions.</summary>
            public const string GetHouseholdOptionsDescription = "Returns the countries, the states and the parish's country and state for the household form.";

            /// <summary>Summary of GetHouseholdFamilyChoices.</summary>
            public const string GetHouseholdFamilyChoicesSummary = "Get families that may join";

            /// <summary>Description of GetHouseholdFamilyChoices.</summary>
            public const string GetHouseholdFamilyChoicesDescription = "Returns one page of the live, active families of the parish that belong to no household.";

            /// <summary>Summary of GetHouseholdHeadCandidates.</summary>
            public const string GetHouseholdHeadCandidatesSummary = "Get head of household candidates";

            /// <summary>Description of GetHouseholdHeadCandidates.</summary>
            public const string GetHouseholdHeadCandidatesDescription = "Returns the active members, 18 or older with a head-eligible relationship, of the chosen families and of the household's current families.";

            /// <summary>Summary of SaveHousehold.</summary>
            public const string SaveHouseholdSummary = "Add a household";

            /// <summary>Description of SaveHousehold.</summary>
            public const string SaveHouseholdDescription = "Adds a household with a generated reference, its families and its Head of Household in one transaction.";

            /// <summary>Summary of UpdateHousehold.</summary>
            public const string UpdateHouseholdSummary = "Update a household";

            /// <summary>Description of UpdateHousehold.</summary>
            public const string UpdateHouseholdDescription = "Changes the name and the address of an active household; the families and the head change through their own actions.";

            /// <summary>Summary of DeleteHousehold.</summary>
            public const string DeleteHouseholdSummary = "Delete a household";

            /// <summary>Description of DeleteHousehold.</summary>
            public const string DeleteHouseholdDescription = "Deletes a household that has no current families; the association history is kept.";

            /// <summary>Summary of AssociateHouseholdFamily.</summary>
            public const string AssociateHouseholdFamilySummary = "Associate a family";

            /// <summary>Description of AssociateHouseholdFamily.</summary>
            public const string AssociateHouseholdFamilyDescription = "Adds a live family of the parish that belongs to no household to an active household.";

            /// <summary>Summary of RemoveHouseholdFamily.</summary>
            public const string RemoveHouseholdFamilySummary = "Remove a family association";

            /// <summary>Description of RemoveHouseholdFamily.</summary>
            public const string RemoveHouseholdFamilyDescription = "Ends the association of a family with a household with the reason; the family is not changed and the family of the head cannot be removed.";

            /// <summary>Summary of ChangeHouseholdHead.</summary>
            public const string ChangeHouseholdHeadSummary = "Change the head of household";

            /// <summary>Description of ChangeHouseholdHead.</summary>
            public const string ChangeHouseholdHeadDescription = "Makes an eligible member of a current family the Head of Household of an active household; no family relationship changes.";

            /// <summary>Summary of SetHouseholdStatus.</summary>
            public const string SetHouseholdStatusSummary = "Activate or deactivate a household";

            /// <summary>Description of SetHouseholdStatus.</summary>
            public const string SetHouseholdStatusDescription = "Activates or deactivates a household; only a household without families may be deactivated, and an inactive household cannot be changed until it is activated.";
        }
        /// <summary>
        /// Swagger texts of CertificateRequestController (feature 304 Certificate Requests, script 853).
        /// </summary>
        public static class CertificateRequest
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The member's certificate requests: ask for Baptism, First Holy Communion, Confirmation and Matrimony certificates and view an approved one once.";

            /// <summary>Summary of GetCertificateEntries.</summary>
            public const string GetCertificateEntriesSummary = "Get certificate entries";

            /// <summary>Description of GetCertificateEntries.</summary>
            public const string GetCertificateEntriesDescription = "Returns the Baptism, First Holy Communion, Confirmation and Matrimony entries of the members the caller may see in the Member Portal (the own member; the Head of Family the whole family), in any parish, with whether each already has an open request.";

            /// <summary>Summary of GetMyCertificateRequests.</summary>
            public const string GetMyCertificateRequestsSummary = "Get my certificate requests";

            /// <summary>Description of GetMyCertificateRequests.</summary>
            public const string GetMyCertificateRequestsDescription = "Returns one page of the certificates of the caller's requests with the issuing parish, the status, the decision and whether it was already viewed; searched, sorted and filtered on the server.";

            /// <summary>Summary of GetMyCertificateRequestHistory.</summary>
            public const string GetMyCertificateRequestHistorySummary = "Get the history of my certificate";

            /// <summary>Description of GetMyCertificateRequestHistory.</summary>
            public const string GetMyCertificateRequestHistoryDescription = "Returns every action on a certificate of the caller's request (requested, approved, rejected, viewed, reissued, cancelled), latest first.";

            /// <summary>Summary of SaveCertificateRequest.</summary>
            public const string SaveCertificateRequestSummary = "Request certificates";

            /// <summary>Description of SaveCertificateRequest.</summary>
            public const string SaveCertificateRequestDescription = "Adds a request for one or more certificates with a generated reference; each certificate goes to the parish that holds the register entry, whose Admins and Pastor are notified.";

            /// <summary>Summary of IssueCertificateTicket.</summary>
            public const string IssueCertificateTicketSummary = "Get a view ticket";

            /// <summary>Description of IssueCertificateTicket.</summary>
            public const string IssueCertificateTicketDescription = "Issues a ticket valid for 2 minutes that lets the Report viewer show an approved certificate once; once viewed the certificate is marked as downloaded.";

            /// <summary>Summary of CancelCertificateRequestItem.</summary>
            public const string CancelCertificateRequestItemSummary = "Cancel a certificate request";

            /// <summary>Description of CancelCertificateRequestItem.</summary>
            public const string CancelCertificateRequestItemDescription = "Cancels a certificate of the caller's request while it is pending or returned for correction; the history keeps it.";

            /// <summary>Summary of ResubmitCertificateRequestItem.</summary>
            public const string ResubmitCertificateRequestItemSummary = "Resubmit a returned certificate";

            /// <summary>Description of ResubmitCertificateRequestItem.</summary>
            public const string ResubmitCertificateRequestItemDescription = "Corrects the purpose and remarks of the request and sends a certificate returned for correction back to the issuing parish (Pending).";
        }

        /// <summary>
        /// Swagger texts of CertificateApprovalController (feature 305 Certificate Approvals, script 853).
        /// </summary>
        public static class CertificateApproval
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The certificates the signed-in user's parish issues: approve, reject and reissue the requests of members of any parish for its register entries.";

            /// <summary>Summary of GetCertificateApprovals.</summary>
            public const string GetCertificateApprovalsSummary = "Get certificate approvals";

            /// <summary>Description of GetCertificateApprovals.</summary>
            public const string GetCertificateApprovalsDescription = "Returns one page of the certificates whose register entry is in the parish, with the requester, the member, the status and the decision; searched, sorted and filtered on the server.";

            /// <summary>Summary of GetCertificateApprovalHistory.</summary>
            public const string GetCertificateApprovalHistorySummary = "Get the history of a certificate";

            /// <summary>Description of GetCertificateApprovalHistory.</summary>
            public const string GetCertificateApprovalHistoryDescription = "Returns every action on a certificate the parish issues (requested, approved, rejected, viewed, reissued, cancelled), latest first.";

            /// <summary>Summary of ApproveCertificateRequestItem.</summary>
            public const string ApproveCertificateRequestItemSummary = "Approve a certificate";

            /// <summary>Description of ApproveCertificateRequestItem.</summary>
            public const string ApproveCertificateRequestItemDescription = "Approves a pending certificate; the requester is notified and may then view it once.";

            /// <summary>Summary of RejectCertificateRequestItem.</summary>
            public const string RejectCertificateRequestItemSummary = "Reject a certificate";

            /// <summary>Description of RejectCertificateRequestItem.</summary>
            public const string RejectCertificateRequestItemDescription = "Rejects a pending certificate with a reason; the requester is notified.";

            /// <summary>Summary of ReturnCertificateRequestItem.</summary>
            public const string ReturnCertificateRequestItemSummary = "Return a certificate for correction";

            /// <summary>Description of ReturnCertificateRequestItem.</summary>
            public const string ReturnCertificateRequestItemDescription = "Returns a pending certificate to the requester for correction with a reason; the requester corrects the purpose and remarks and resubmits it.";

            /// <summary>Summary of ReissueCertificateRequestItem.</summary>
            public const string ReissueCertificateRequestItemSummary = "Reissue a certificate";

            /// <summary>Description of ReissueCertificateRequestItem.</summary>
            public const string ReissueCertificateRequestItemDescription = "Lets the requester view an already downloaded certificate once more; only an Admin or the Pastor of the issuing parish, with a reason kept in the history.";
        }
        /// <summary>
        /// Swagger texts of MyFamilyTransferController (feature 306 Family Transfer, script 855).
        /// </summary>
        public static class MyFamilyTransfer
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The member's family transfer requests: the Head of Family asks to move the family to another parish and follows the request.";

            /// <summary>Summary of GetMyFamilyTransfers.</summary>
            public const string GetMyFamilyTransfersSummary = "Get my family transfers";

            /// <summary>Description of GetMyFamilyTransfers.</summary>
            public const string GetMyFamilyTransfersDescription = "Returns every transfer request of the caller's own family with the parishes, the status and the parish notes, latest first.";

            /// <summary>Summary of GetMyFamilyTransfer.</summary>
            public const string GetMyFamilyTransferSummary = "Get my family transfer";

            /// <summary>Description of GetMyFamilyTransfer.</summary>
            public const string GetMyFamilyTransferDescription = "Returns a transfer request of the caller's family with the members it moves and its history.";

            /// <summary>Summary of GetMyFamilyTransferDestinations.</summary>
            public const string GetMyFamilyTransferDestinationsSummary = "Get transfer destinations";

            /// <summary>Description of GetMyFamilyTransferDestinations.</summary>
            public const string GetMyFamilyTransferDestinationsDescription = "Returns one page of the live main parishes of every diocese other than the caller's, with the diocese and the city; searched on the server.";

            /// <summary>Summary of SaveMyFamilyTransfer.</summary>
            public const string SaveMyFamilyTransferSummary = "Request a family transfer";

            /// <summary>Description of SaveMyFamilyTransfer.</summary>
            public const string SaveMyFamilyTransferDescription = "Adds a transfer request for the caller's family with a generated reference; only the Head of Family may ask; the source parish's Admins and Pastor are notified.";

            /// <summary>Summary of UpdateMyFamilyTransfer.</summary>
            public const string UpdateMyFamilyTransferSummary = "Resubmit my family transfer";

            /// <summary>Description of UpdateMyFamilyTransfer.</summary>
            public const string UpdateMyFamilyTransferDescription = "Corrects a request that was returned for correction and sends it to the source parish again.";

            /// <summary>Summary of CancelMyFamilyTransfer.</summary>
            public const string CancelMyFamilyTransferSummary = "Cancel my family transfer";

            /// <summary>Description of CancelMyFamilyTransfer.</summary>
            public const string CancelMyFamilyTransferDescription = "Cancels a request of the caller while it is pending at the source parish or returned; the history keeps it.";
        }

        /// <summary>
        /// Swagger texts of FamilyTransferController (feature 307 Family Transfers, script 855).
        /// </summary>
        public static class FamilyTransfer
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The family transfer requests the signed-in user's parish sends and receives: ask, approve, return, reject and accept.";

            /// <summary>Summary of GetFamilyTransfers.</summary>
            public const string GetFamilyTransfersSummary = "Get family transfers";

            /// <summary>Description of GetFamilyTransfers.</summary>
            public const string GetFamilyTransfersDescription = "Returns one page of the outgoing (the parish's families leaving) or incoming (approved by the source parish) transfer requests; searched, sorted and filtered on the server.";

            /// <summary>Summary of GetFamilyTransfer.</summary>
            public const string GetFamilyTransferSummary = "Get a family transfer";

            /// <summary>Description of GetFamilyTransfer.</summary>
            public const string GetFamilyTransferDescription = "Returns a transfer request the parish sends or receives, with the members it moves and its history.";

            /// <summary>Summary of GetFamilyTransferDestinations.</summary>
            public const string GetFamilyTransferDestinationsSummary = "Get transfer destinations";

            /// <summary>Description of GetFamilyTransferDestinations.</summary>
            public const string GetFamilyTransferDestinationsDescription = "Returns one page of the live main parishes of every diocese other than the parish, with the diocese and the city; searched on the server.";

            /// <summary>Summary of SaveFamilyTransfer.</summary>
            public const string SaveFamilyTransferSummary = "Request a family transfer";

            /// <summary>Description of SaveFamilyTransfer.</summary>
            public const string SaveFamilyTransferDescription = "Adds a transfer request for a family of the parish with a generated reference; the request starts pending at the source parish, whose Admins and Pastor are notified.";

            /// <summary>Summary of UpdateFamilyTransfer.</summary>
            public const string UpdateFamilyTransferSummary = "Resubmit a family transfer";

            /// <summary>Description of UpdateFamilyTransfer.</summary>
            public const string UpdateFamilyTransferDescription = "Corrects a request of the parish that was returned for correction and sends it to the source parish again.";

            /// <summary>Summary of CancelFamilyTransfer.</summary>
            public const string CancelFamilyTransferSummary = "Cancel a family transfer";

            /// <summary>Description of CancelFamilyTransfer.</summary>
            public const string CancelFamilyTransferDescription = "Cancels a request of the parish while it is pending at the source parish or returned; the history keeps it.";

            /// <summary>Summary of ApproveFamilyTransfer.</summary>
            public const string ApproveFamilyTransferSummary = "Approve a family transfer";

            /// <summary>Description of ApproveFamilyTransfer.</summary>
            public const string ApproveFamilyTransferDescription = "Approves a request for the source parish and forwards it to the destination parish, whose Admins and Pastor and the requester are notified.";

            /// <summary>Summary of ReturnFamilyTransfer.</summary>
            public const string ReturnFamilyTransferSummary = "Return a family transfer";

            /// <summary>Description of ReturnFamilyTransfer.</summary>
            public const string ReturnFamilyTransferDescription = "Sends a request back to its requester for correction (the source parish while it is pending there, the destination parish while it is pending there).";

            /// <summary>Summary of RejectFamilyTransfer.</summary>
            public const string RejectFamilyTransferSummary = "Reject a family transfer";

            /// <summary>Description of RejectFamilyTransfer.</summary>
            public const string RejectFamilyTransferDescription = "Rejects a request (the source parish while it is pending there, the destination parish while it is pending there); the requester is notified.";

            /// <summary>Summary of AcceptFamilyTransfer.</summary>
            public const string AcceptFamilyTransferSummary = "Accept a family transfer";

            /// <summary>Description of AcceptFamilyTransfer.</summary>
            public const string AcceptFamilyTransferDescription = "Accepts a request for the destination parish: the family, its members and their sign-ins move in one transaction; a family or member code clash refuses it.";
        }

        /// <summary>
        /// Swagger texts of FamilyTransferHistoryController (feature 5 Families, script 855).
        /// </summary>
        public static class FamilyTransferHistory
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Transfer History of a family of the signed-in user's parish.";

            /// <summary>Summary of GetFamilyTransferHistory.</summary>
            public const string GetFamilyTransferHistorySummary = "Get the transfer history of a family";

            /// <summary>Description of GetFamilyTransferHistory.</summary>
            public const string GetFamilyTransferHistoryDescription = "Returns every transfer of a family of the parish: reference, previous and destination diocese and parish, date, reason, initiated, approved and accepted by, status; latest first.";
        }
        /// <summary>
        /// Swagger texts of FamilyFormationController (feature 308, script 857).
        /// </summary>
        public static class FamilyFormation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The family formation requests of the signed-in user's parish: request, approve, reject, cancel, and the completed formations.";

            /// <summary>Summary of GetFamilyFormations.</summary>
            public const string GetFamilyFormationsSummary = "Get family formations";

            /// <summary>Description of GetFamilyFormations.</summary>
            public const string GetFamilyFormationsDescription = "Returns one page of the family formation requests awaiting the parish (Box 1) or involving it (Box 2); searched, sorted and filtered on the server. The History tab is Box 2 with status 5.";

            /// <summary>Summary of GetFamilyFormation.</summary>
            public const string GetFamilyFormationSummary = "Get a family formation";

            /// <summary>Description of GetFamilyFormation.</summary>
            public const string GetFamilyFormationDescription = "Returns a family formation request the parish requested, takes part in or receives, with its two members (previous family and parish, new relationship) and its history.";

            /// <summary>Summary of GetFamilyFormationCandidates.</summary>
            public const string GetFamilyFormationCandidatesSummary = "Get family formation candidates";

            /// <summary>Description of GetFamilyFormationCandidates.</summary>
            public const string GetFamilyFormationCandidatesDescription = "Returns one page of the live, active, unarchived members of any age of the parish, with their family, whether they head it and whether they are adults (only an adult may head the new family).";

            /// <summary>Summary of FindFamilyFormationPartnerCandidates.</summary>
            public const string FindFamilyFormationPartnerCandidatesSummary = "Find family formation candidates of the partner parish";

            /// <summary>Description of FindFamilyFormationPartnerCandidates.</summary>
            public const string FindFamilyFormationPartnerCandidatesDescription = "Returns one page of the live, active, unarchived members of the given live main parish other than the caller's, with their family, whether they head it and whether they are adults, without the date of birth; staff with Read/Write only, and every read is audited. A parish that is not valid gives an empty page.";

            /// <summary>Summary of GetFamilyFormationParishes.</summary>
            public const string GetFamilyFormationParishesSummary = "Get family formation parishes";

            /// <summary>Description of GetFamilyFormationParishes.</summary>
            public const string GetFamilyFormationParishesDescription = "Returns one page of the live main parishes of every diocese other than the caller's; search on parish, diocese and city.";

            /// <summary>Summary of GetFamilyFormationHouseholds.</summary>
            public const string GetFamilyFormationHouseholdsSummary = "Get family formation households";

            /// <summary>Summary of GetFamilyFormationOptions.</summary>
            public const string GetFamilyFormationOptionsSummary = "Get the family formation form lists";

            /// <summary>Description of GetFamilyFormationOptions.</summary>
            public const string GetFamilyFormationOptionsDescription = "Returns the active relationship types (with whether each may head a family), the countries and states, and the parish's country and state.";

            /// <summary>Description of GetFamilyFormationHouseholds.</summary>
            public const string GetFamilyFormationHouseholdsDescription = "Returns one page of the active households of the parish the new family may join.";

            /// <summary>Summary of SaveFamilyFormation.</summary>
            public const string SaveFamilyFormationSummary = "Request a family formation";

            /// <summary>Description of SaveFamilyFormation.</summary>
            public const string SaveFamilyFormationDescription = "Asks to form a new family from two eligible adult members of different families; the new family belongs to the parish of one of them; the partner parish (when it is not the destination) and the destination parish approve.";

            /// <summary>Summary of CancelFamilyFormation.</summary>
            public const string CancelFamilyFormationSummary = "Cancel a family formation";

            /// <summary>Description of CancelFamilyFormation.</summary>
            public const string CancelFamilyFormationDescription = "Cancels a request the parish made while it is pending.";

            /// <summary>Summary of ApproveFamilyFormation.</summary>
            public const string ApproveFamilyFormationSummary = "Approve a family formation";

            /// <summary>Description of ApproveFamilyFormation.</summary>
            public const string ApproveFamilyFormationDescription = "Approves for the partner parish, or for the destination parish, which creates the new family and moves the two members (their sign-ins with them) in one transaction; a leaving head whose family keeps members, a code clash or a missing manual code refuses it.";

            /// <summary>Summary of RejectFamilyFormation.</summary>
            public const string RejectFamilyFormationSummary = "Reject a family formation";

            /// <summary>Description of RejectFamilyFormation.</summary>
            public const string RejectFamilyFormationDescription = "Rejects a request with a reason; the requesting parish is notified.";
        }

        /// <summary>
        /// Swagger texts of FamilyFormationHistoryController (feature 5 Families, script 857).
        /// </summary>
        public static class FamilyFormationHistory
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The family formations of a family of the signed-in user's parish.";

            /// <summary>Summary of GetFamilyFormationHistory.</summary>
            public const string GetFamilyFormationHistorySummary = "Get the family formations of a family";

            /// <summary>Description of GetFamilyFormationHistory.</summary>
            public const string GetFamilyFormationHistoryDescription = "Returns every formation a family of the parish was a previous family or the new family of: reference, members, previous families and parishes, new family and parish, dates, approvals, status; latest first.";
        }

        /// <summary>
        /// Swagger text of FamilyProfileController.
        /// </summary>
        public static class FamilyProfile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Shows the signed-in member's own family in the Member Portal; the Head of Family updates its phone, e-mail and addresses while General Settings allows it.";

            /// <summary>Summary of GetMyFamilyProfile.</summary>
            public const string GetMyFamilyProfileSummary = "Get my family profile";

            /// <summary>Description of GetMyFamilyProfile.</summary>
            public const string GetMyFamilyProfileDescription = "Returns the family of the member linked to the signed-in account with its addresses and whether the caller may edit it, and its members; another member shows only the name, relationship, head flag, status and whether a photo is stored.";

            /// <summary>Summary of UpdateMyFamily.</summary>
            public const string UpdateMyFamilySummary = "Update my family";

            /// <summary>Description of UpdateMyFamily.</summary>
            public const string UpdateMyFamilyDescription = "Saves the home phone, e-mail, physical address and mailing address of the signed-in member's family; allowed to the Head of Family only, while General Settings allows the family head to update the family. The name, code, status and members stay with the parish office.";
        }

        /// <summary>
        /// Swagger text of MemberProfileController.
        /// </summary>
        public static class MemberProfile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "My Profile of a member in the Member Portal: the member linked to the signed-in account, the own mobile, e-mail and photo (while General Settings allows it) and the photos of the family's members.";

            /// <summary>Summary of GetMyMemberProfile.</summary>
            public const string GetMyMemberProfileSummary = "Get my member profile";

            /// <summary>Description of GetMyMemberProfile.</summary>
            public const string GetMyMemberProfileDescription = "Returns the member linked to the signed-in account (personal details, contact, family, parish, household, whether the contact may be edited) and the family's members without their contact details; 404 when the account is not linked to a member.";

            /// <summary>Summary of GetMyMemberPhoto.</summary>
            public const string GetMyMemberPhotoSummary = "Get a family member photo";

            /// <summary>Description of GetMyMemberPhoto.</summary>
            public const string GetMyMemberPhotoDescription = "Returns the photo of the signed-in member, or of the member given when that member is of the same family, as an image file; 404 when there is none.";

            /// <summary>Summary of UploadMyMemberPhoto.</summary>
            public const string UploadMyMemberPhotoSummary = "Upload my member photo";

            /// <summary>Description of UploadMyMemberPhoto.</summary>
            public const string UploadMyMemberPhotoDescription = "Stores a PNG or JPEG photo of at most 1 MB for the signed-in member, replacing the previous one; allowed while General Settings allows members to update their contact.";

            /// <summary>Summary of UpdateMyMemberContact.</summary>
            public const string UpdateMyMemberContactSummary = "Update my member contact";

            /// <summary>Description of UpdateMyMemberContact.</summary>
            public const string UpdateMyMemberContactDescription = "Saves the mobile number and e-mail of the signed-in member; allowed while General Settings allows members to update their contact. The sign-in e-mail does not change.";

            /// <summary>Summary of RemoveMyMemberPhoto.</summary>
            public const string RemoveMyMemberPhotoSummary = "Remove my member photo";

            /// <summary>Description of RemoveMyMemberPhoto.</summary>
            public const string RemoveMyMemberPhotoDescription = "Removes the photo of the signed-in member and its file; allowed while General Settings allows members to update their contact.";
        }

        /// <summary>
        /// Swagger text of SacramentalRecordController.
        /// </summary>
        public static class SacramentalRecord
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Shows the signed-in member's sacramental register entries in the Member Portal, or the whole family's for its head, from every parish.";

            /// <summary>Summary of GetMySacramentalRecordMembers.</summary>
            public const string GetMySacramentalRecordMembersSummary = "Get my viewable family members";

            /// <summary>Description of GetMySacramentalRecordMembers.</summary>
            public const string GetMySacramentalRecordMembersDescription = "Returns the members whose sacramental records the signed-in member may see: the member, or every member of the family for its head.";

            /// <summary>Summary of GetMySacramentalRecords.</summary>
            public const string GetMySacramentalRecordsSummary = "Get my sacramental records";

            /// <summary>Description of GetMySacramentalRecords.</summary>
            public const string GetMySacramentalRecordsDescription = "Returns the register entries of the viewable members (baptism, holy eucharist, confirmation, matrimony, funeral, anointing) in every parish, optionally for one member.";

            /// <summary>Summary of GetMySacramentStatus.</summary>
            public const string GetMySacramentStatusSummary = "Get my sacrament status";

            /// <summary>Description of GetMySacramentStatus.</summary>
            public const string GetMySacramentStatusDescription = "Returns, for each viewable member, whether Baptism, First Communion, Confirmation and Marriage were received: a register entry in any parish or a date in the member's sacrament summary.";
        }

        /// <summary>
        /// Swagger text of MemberController.
        /// </summary>
        public static class Member
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The members of the signed-in user's parish: the list, the add and edit with the photo, the sign-in access and the sacrament summary, the delete, and the archive with its list and restore.";

            /// <summary>Summary of GetMembers.</summary>
            public const string GetMembersSummary = "Get members";

            /// <summary>Description of GetMembers.</summary>
            public const string GetMembersDescription = "Returns one page of the live, not archived members of the parish, searched and sorted on the server; a Member sees the own family only.";

            /// <summary>Summary of GetMember.</summary>
            public const string GetMemberSummary = "Get a member";

            /// <summary>Description of GetMember.</summary>
            public const string GetMemberDescription = "Returns one member of the parish with its sacrament summary; the password is never part of the answer.";

            /// <summary>Summary of GetMemberOptions.</summary>
            public const string GetMemberOptionsSummary = "Get member form lists";

            /// <summary>Description of GetMemberOptions.</summary>
            public const string GetMemberOptionsDescription = "Returns the families, prefixes, ethnicities, blood groups, relationships, study levels, programs, occupations and the code setting in one call.";

            /// <summary>Summary of GetMemberPhoto.</summary>
            public const string GetMemberPhotoSummary = "Get a member photo";

            /// <summary>Description of GetMemberPhoto.</summary>
            public const string GetMemberPhotoDescription = "Returns the photo of a member of the parish as an image file.";

            /// <summary>Summary of SaveMember.</summary>
            public const string SaveMemberSummary = "Add a member";

            /// <summary>Description of SaveMember.</summary>
            public const string SaveMemberDescription = "Adds a member to a family of the parish; the code is generated from the parish counter or typed; a member given sign-in access gets an account with the typed password, encrypted in SQL Server.";

            /// <summary>Summary of UpdateMember.</summary>
            public const string UpdateMemberSummary = "Update a member";

            /// <summary>Description of UpdateMember.</summary>
            public const string UpdateMemberDescription = "Updates a member of the parish with its photo, sign-in access and sacrament summary; the code never changes and an empty password keeps the current one.";

            /// <summary>Summary of DeleteMember.</summary>
            public const string DeleteMemberSummary = "Delete a member";

            /// <summary>Description of DeleteMember.</summary>
            public const string DeleteMemberDescription = "Deletes (soft delete) a member of the parish with the sign-in account; refused for the head of a family.";

            /// <summary>Summary of ArchiveMember.</summary>
            public const string ArchiveMemberSummary = "Archive a member";

            /// <summary>Description of ArchiveMember.</summary>
            public const string ArchiveMemberDescription = "Archives a member of the parish: the member leaves the lists and loses sign-in but stays in the family; refused for the head of a family.";

            /// <summary>Summary of RestoreMember.</summary>
            public const string RestoreMemberSummary = "Restore a member";

            /// <summary>Description of RestoreMember.</summary>
            public const string RestoreMemberDescription = "Restores an archived member of the parish; sign-in comes back when the member and the family are active.";

            /// <summary>Summary of GetArchivedMembers.</summary>
            public const string GetArchivedMembersSummary = "Get archived members";

            /// <summary>Description of GetArchivedMembers.</summary>
            public const string GetArchivedMembersDescription = "Returns one page of the archived members of the parish, latest archived first by default.";
        }

        /// <summary>
        /// Swagger text of MemberNoteController.
        /// </summary>
        public static class MemberNote
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dated notes on a member of the signed-in user's parish.";

            /// <summary>Summary of GetNotes.</summary>
            public const string GetNotesSummary = "Get notes";

            /// <summary>Description of GetNotes.</summary>
            public const string GetNotesDescription = "Returns the notes of a member of the parish, latest first.";

            /// <summary>Summary of GetNote.</summary>
            public const string GetNoteSummary = "Get a note";

            /// <summary>Description of GetNote.</summary>
            public const string GetNoteDescription = "Returns one note of a member of the parish.";

            /// <summary>Summary of SaveNote.</summary>
            public const string SaveNoteSummary = "Add a note";

            /// <summary>Description of SaveNote.</summary>
            public const string SaveNoteDescription = "Adds a dated note on a member of the parish; the same note on the same date is refused.";

            /// <summary>Summary of UpdateNote.</summary>
            public const string UpdateNoteSummary = "Update a note";

            /// <summary>Description of UpdateNote.</summary>
            public const string UpdateNoteDescription = "Updates a note of a member of the parish; the member never changes.";

            /// <summary>Summary of DeleteNote.</summary>
            public const string DeleteNoteSummary = "Delete a note";

            /// <summary>Description of DeleteNote.</summary>
            public const string DeleteNoteDescription = "Deletes (soft delete) a note of a member of the parish.";
        }

        /// <summary>
        /// Swagger text of StaffController.
        /// </summary>
        public static class Staff
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The staff accounts of the signed-in user's parish with their roles, contact details and photo; the roles that may be given are decided on the server.";

            /// <summary>Summary of GetStaffList.</summary>
            public const string GetStaffListSummary = "Get the staff";

            /// <summary>Description of GetStaffList.</summary>
            public const string GetStaffListDescription = "Returns one page of the live, not archived staff of the parish (server-side paging, search by the prefix of the last name, first name, code or sign-in e-mail, sort by code, name, role, createdOn or status).";

            /// <summary>Summary of GetStaff.</summary>
            public const string GetStaffSummary = "Get a staff member";

            /// <summary>Description of GetStaff.</summary>
            public const string GetStaffDescription = "Returns one staff member of the parish with the roles held; the password is never returned.";

            /// <summary>Summary of GetStaffOptions.</summary>
            public const string GetStaffOptionsSummary = "Get the staff form lists";

            /// <summary>Description of GetStaffOptions.</summary>
            public const string GetStaffOptionsDescription = "Returns the roles the signed-in user may give, the prefixes, blood groups, mission parishes, countries, states and the code setting.";

            /// <summary>Summary of GetStaffPhoto.</summary>
            public const string GetStaffPhotoSummary = "Get the photo of a staff member";

            /// <summary>Description of GetStaffPhoto.</summary>
            public const string GetStaffPhotoDescription = "Returns the photo of a staff member of the parish as an image file.";

            /// <summary>Summary of GetArchivedStaff.</summary>
            public const string GetArchivedStaffSummary = "Get the archived staff";

            /// <summary>Description of GetArchivedStaff.</summary>
            public const string GetArchivedStaffDescription = "Returns one page of the archived staff of the parish (Archive Users).";

            /// <summary>Summary of SaveStaff.</summary>
            public const string SaveStaffSummary = "Add a staff member";

            /// <summary>Description of SaveStaff.</summary>
            public const string SaveStaffDescription = "Adds a staff member with the sign-in account, the roles, the contact details and an optional PNG or JPEG photo (multipart); the code is generated when the parish generates ids.";

            /// <summary>Summary of UpdateStaff.</summary>
            public const string UpdateStaffSummary = "Update a staff member";

            /// <summary>Description of UpdateStaff.</summary>
            public const string UpdateStaffDescription = "Updates a staff member (multipart); an empty password keeps the current one, the code never changes; the own roles and status and an Admin account are protected.";

            /// <summary>Summary of ArchiveStaff.</summary>
            public const string ArchiveStaffSummary = "Archive a staff member";

            /// <summary>Description of ArchiveStaff.</summary>
            public const string ArchiveStaffDescription = "Archives a staff member of the parish; the account is switched off; the own account and an Admin account are protected.";

            /// <summary>Summary of RestoreStaff.</summary>
            public const string RestoreStaffSummary = "Restore a staff member";

            /// <summary>Description of RestoreStaff.</summary>
            public const string RestoreStaffDescription = "Restores an archived staff member of the parish and switches the account on again.";

            /// <summary>Summary of DeleteStaff.</summary>
            public const string DeleteStaffSummary = "Delete a staff member";

            /// <summary>Description of DeleteStaff.</summary>
            public const string DeleteStaffDescription = "Deletes (soft delete) a staff member of the parish with the sign-in account; the own account and an Admin account are protected.";

            /// <summary>Summary of GetStaffSignature.</summary>
            public const string GetStaffSignatureSummary = "Get staff signature";

            /// <summary>Description of GetStaffSignature.</summary>
            public const string GetStaffSignatureDescription = "Returns the signature of a staff member of the parish as an image (PNG or JPEG).";

            /// <summary>Summary of SaveStaffSignature.</summary>
            public const string SaveStaffSignatureSummary = "Upload staff signature";

            /// <summary>Description of SaveStaffSignature.</summary>
            public const string SaveStaffSignatureDescription = "Stores one PNG or JPEG signature (at most 1 MB) of a staff member of the parish under a server-chosen name and removes the signature it replaces; it is printed where the user signs a certificate.";

            /// <summary>Summary of DeleteStaffSignature.</summary>
            public const string DeleteStaffSignatureSummary = "Delete staff signature";

            /// <summary>Description of DeleteStaffSignature.</summary>
            public const string DeleteStaffSignatureDescription = "Removes the signature of a staff member of the parish and its file.";
        }

        /// <summary>
        /// Swagger text of StaffNoteController.
        /// </summary>
        public static class StaffNote
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dated notes on a staff member of the signed-in user's parish.";

            /// <summary>Summary of GetNotes.</summary>
            public const string GetNotesSummary = "Get notes";

            /// <summary>Description of GetNotes.</summary>
            public const string GetNotesDescription = "Returns the notes of a staff member of the parish, latest first.";

            /// <summary>Summary of GetNote.</summary>
            public const string GetNoteSummary = "Get a note";

            /// <summary>Description of GetNote.</summary>
            public const string GetNoteDescription = "Returns one note of a staff member of the parish.";

            /// <summary>Summary of SaveNote.</summary>
            public const string SaveNoteSummary = "Add a note";

            /// <summary>Description of SaveNote.</summary>
            public const string SaveNoteDescription = "Adds a dated note on a staff member of the parish; the same note on the same date is refused.";

            /// <summary>Summary of UpdateNote.</summary>
            public const string UpdateNoteSummary = "Update a note";

            /// <summary>Description of UpdateNote.</summary>
            public const string UpdateNoteDescription = "Updates a note of a staff member of the parish; the staff member never changes.";

            /// <summary>Summary of DeleteNote.</summary>
            public const string DeleteNoteSummary = "Delete a note";

            /// <summary>Description of DeleteNote.</summary>
            public const string DeleteNoteDescription = "Deletes (soft delete) a note of a staff member of the parish.";
        }

        /// <summary>
        /// Swagger text of ReligiousMenController, ReligiousWomenController and SeminariansController (the shared DPCommon religious person service).
        /// </summary>
        public static class ReligiousPerson
        {
            /// <summary>Text shown under the ReligiousMen controller name on the Swagger and Scalar pages.</summary>
            public const string ReligiousMenControllerDescription = "The religious men of the signed-in user's parish with their sacraments, education, formation, contact details, sign-in account and photo.";

            /// <summary>Text shown under the ReligiousWomen controller name on the Swagger and Scalar pages.</summary>
            public const string ReligiousWomenControllerDescription = "The religious women of the signed-in user's parish with their sacraments, education, formation, contact details, sign-in account and photo.";

            /// <summary>Text shown under the Seminarians controller name on the Swagger and Scalar pages.</summary>
            public const string SeminariansControllerDescription = "The seminarians of the signed-in user's parish with their sacraments, education, formation, contact details, sign-in account and photo.";

            /// <summary>Summary of GetPeople.</summary>
            public const string GetPeopleSummary = "Get the people";

            /// <summary>Description of GetPeople.</summary>
            public const string GetPeopleDescription = "Returns one page of the live people of the controller's type in the signed-in user's parish (server-side paging, search by the prefix of the last name, first name or e-mail, sort by name, designation, parishName or email).";

            /// <summary>Summary of GetPerson.</summary>
            public const string GetPersonSummary = "Get a person";

            /// <summary>Description of GetPerson.</summary>
            public const string GetPersonDescription = "Returns one person of the controller's type in the signed-in user's parish with the sacraments, the education and the formation; the password is never returned.";

            /// <summary>Summary of GetPersonOptions.</summary>
            public const string GetPersonOptionsSummary = "Get the form lists";

            /// <summary>Description of GetPersonOptions.</summary>
            public const string GetPersonOptionsDescription = "Returns the prefixes, designations, blood groups, mission parishes, countries, states, education levels and programs, and formation stages of the controller's type.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get the photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns the photo of a person of the controller's type in the signed-in user's parish as an image file.";

            /// <summary>Summary of SavePerson.</summary>
            public const string SavePersonSummary = "Add a person";

            /// <summary>Description of SavePerson.</summary>
            public const string SavePersonDescription = "Adds a person of the controller's type with the sacraments, the education, the formation and, with sign-in access, an account.";

            /// <summary>Summary of UploadPhoto.</summary>
            public const string UploadPhotoSummary = "Upload the photo";

            /// <summary>Description of UploadPhoto.</summary>
            public const string UploadPhotoDescription = "Stores the photo (PNG or JPEG, at most 1 MB) of a person of the controller's type in the signed-in user's parish, replacing the previous one.";

            /// <summary>Summary of UpdatePerson.</summary>
            public const string UpdatePersonSummary = "Update a person";

            /// <summary>Description of UpdatePerson.</summary>
            public const string UpdatePersonDescription = "Updates a person of the controller's type in the signed-in user's parish; an empty password keeps the current one.";

            /// <summary>Summary of RemovePhoto.</summary>
            public const string RemovePhotoSummary = "Remove the photo";

            /// <summary>Description of RemovePhoto.</summary>
            public const string RemovePhotoDescription = "Removes the photo of a person of the controller's type in the signed-in user's parish.";

            /// <summary>Summary of DeletePerson.</summary>
            public const string DeletePersonSummary = "Delete a person";

            /// <summary>Description of DeletePerson.</summary>
            public const string DeletePersonDescription = "Deletes (soft delete) a person of the controller's type in the signed-in user's parish with the sign-in account and the photo.";
        }

        /// <summary>
        /// Swagger texts of InstitutionController (phase IN1: the institution register, dbo.usp_Institution_Manage).
        /// </summary>
        public static class Institution
        {
            /// <summary>Text shown under the Institution controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The institutions of the signed-in user's parish in the institution register (menu Institutions, feature 100): those the parish or one of its missions owns, those located in it and those it supports. List, details, similar names, add, edit, close, reopen and delete; the parish changes only what it owns.";

            /// <summary>Summary of GetInstitutions.</summary>
            public const string GetInstitutionsSummary = "Get the institutions";

            /// <summary>Description of GetInstitutions.</summary>
            public const string GetInstitutionsDescription = "Returns one page of the institutions the signed-in user's parish reads (server-side paging, search by name or code prefix, sort by name, type, owner, parish, establishedOn or status, optional tab (1 owned, 2 located in, 3 supported), owner kind, type and status filters).";

            /// <summary>Summary of GetInstitution.</summary>
            public const string GetInstitutionSummary = "Get an institution";

            /// <summary>Description of GetInstitution.</summary>
            public const string GetInstitutionDescription = "Returns one institution the signed-in user's parish reads with its owner, parish, address, counts and whether the parish may change it.";

            /// <summary>Summary of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsSummary = "Get the institution options";

            /// <summary>Description of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsDescription = "Returns the active institution types, the live parishes of the diocese, the job role categories, the document types and the owners the parish may choose (itself and its mission parishes).";

            /// <summary>Summary of GetSimilarInstitutions.</summary>
            public const string GetSimilarInstitutionsSummary = "Get similar institution names";

            /// <summary>Description of GetSimilarInstitutions.</summary>
            public const string GetSimilarInstitutionsDescription = "Returns at most ten live institutions of the diocese whose name is the same as or similar to the name typed (St / Saint, punctuation and spaces ignored).";

            /// <summary>Summary of GetInstitutionAdministrators.</summary>
            public const string GetInstitutionAdministratorsSummary = "Get the administrators of an institution";

            /// <summary>Description of GetInstitutionAdministrators.</summary>
            public const string GetInstitutionAdministratorsDescription = "Returns the current administrators of an institution the signed-in user's parish reads and whether their sign-in account exists yet.";

            /// <summary>Summary of SaveInstitution.</summary>
            public const string SaveInstitutionSummary = "Add an institution";

            /// <summary>Description of SaveInstitution.</summary>
            public const string SaveInstitutionDescription = "Adds an institution owned by the signed-in user's parish or one of its missions, with the starter job roles of its type and, when given, its first administrator.";

            /// <summary>Summary of UpdateInstitution.</summary>
            public const string UpdateInstitutionSummary = "Update an institution";

            /// <summary>Description of UpdateInstitution.</summary>
            public const string UpdateInstitutionDescription = "Updates the owner fields of an institution the signed-in user's parish owns; the institution's own fields are kept by the institution.";

            /// <summary>Summary of CloseInstitution.</summary>
            public const string CloseInstitutionSummary = "Close an institution";

            /// <summary>Description of CloseInstitution.</summary>
            public const string CloseInstitutionDescription = "Closes an institution the signed-in user's parish owns, with the closing date and reason; it stays in the register as closed.";

            /// <summary>Summary of ReopenInstitution.</summary>
            public const string ReopenInstitutionSummary = "Reopen an institution";

            /// <summary>Description of ReopenInstitution.</summary>
            public const string ReopenInstitutionDescription = "Reopens a closed institution the signed-in user's parish owns.";

            /// <summary>Summary of RevokeInstitutionAdministrator.</summary>
            public const string RevokeInstitutionAdministratorSummary = "Revoke the Institution portal access of an administrator";

            /// <summary>Description of RevokeInstitutionAdministrator.</summary>
            public const string RevokeInstitutionAdministratorDescription = "Revokes the Institution portal access of the current administrators (no staffId) or of one staff member of an institution the signed-in user's parish owns: the sign-in to that institution is switched off, unused password links are cancelled and the account loses the portal when no other institution is left.";

            /// <summary>Summary of ReplaceInstitutionAdministrator.</summary>
            public const string ReplaceInstitutionAdministratorSummary = "Name a new administrator of an institution";

            /// <summary>Description of ReplaceInstitutionAdministrator.</summary>
            public const string ReplaceInstitutionAdministratorDescription = "Names a new administrator of an open institution the signed-in user's parish owns: the current administrators lose their Institution portal access and are ended, the new one is added with the same job role and invited by e-mail.";

            /// <summary>Summary of DeleteInstitution.</summary>
            public const string DeleteInstitutionSummary = "Delete an institution";

            /// <summary>Description of DeleteInstitution.</summary>
            public const string DeleteInstitutionDescription = "Deletes an institution the signed-in user's parish owns and that has no current staff other than its administrator (an institution with staff is closed instead).";
        }

        /// <summary>
        /// Swagger texts of InstitutionParishController (phase IN1).
        /// </summary>
        public static class InstitutionParish
        {
            /// <summary>Text shown under the InstitutionParish controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The parishes that support an institution the signed-in user's parish reads (menu Institutions, feature 100): list, add, end and delete; changes only on an institution the parish owns.";

            /// <summary>Summary of GetSupportingParishes.</summary>
            public const string GetSupportingParishesSummary = "Get the supporting parishes";

            /// <summary>Description of GetSupportingParishes.</summary>
            public const string GetSupportingParishesDescription = "Returns the current and past supporting parishes of an institution the signed-in user's parish reads, current ones first.";

            /// <summary>Summary of SaveSupportingParish.</summary>
            public const string SaveSupportingParishSummary = "Add a supporting parish";

            /// <summary>Description of SaveSupportingParish.</summary>
            public const string SaveSupportingParishDescription = "Adds a parish of the diocese as a supporting parish of an institution the signed-in user's parish owns.";

            /// <summary>Summary of EndSupportingParish.</summary>
            public const string EndSupportingParishSummary = "End a supporting parish";

            /// <summary>Description of EndSupportingParish.</summary>
            public const string EndSupportingParishDescription = "Ends the support of a parish for an institution the signed-in user's parish owns.";

            /// <summary>Summary of DeleteSupportingParish.</summary>
            public const string DeleteSupportingParishSummary = "Delete a supporting parish";

            /// <summary>Description of DeleteSupportingParish.</summary>
            public const string DeleteSupportingParishDescription = "Deletes a supporting parish entered by mistake from an institution the signed-in user's parish owns.";
        }

        /// <summary>
        /// Swagger texts of StaffImportController.
        /// </summary>
        public static class StaffImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The staff Excel import of the signed-in user's parish: the template, the upload checked row by row, the review, the confirm and the discard.";

            /// <summary>Summary of GetStaffTemplate.</summary>
            public const string GetStaffTemplateSummary = "Get the staff template";

            /// <summary>Description of GetStaffTemplate.</summary>
            public const string GetStaffTemplateDescription = "Returns the staff import template (.xlsx) with the drop-down lists of the parish.";

            /// <summary>Summary of GetStaffImport.</summary>
            public const string GetStaffImportSummary = "Get the pending staff upload";

            /// <summary>Description of GetStaffImport.</summary>
            public const string GetStaffImportDescription = "Returns the pending staff upload of the parish with its row and error counts, or null when nothing is pending.";

            /// <summary>Summary of GetStaffImportRows.</summary>
            public const string GetStaffImportRowsSummary = "Get the pending staff rows";

            /// <summary>Description of GetStaffImportRows.</summary>
            public const string GetStaffImportRowsDescription = "Returns one page of the pending staff rows with the message of each error (filter on errors, search by the prefix of a name or the sign-in e-mail); never the password.";

            /// <summary>Summary of UploadStaffFile.</summary>
            public const string UploadStaffFileSummary = "Upload a staff file";

            /// <summary>Description of UploadStaffFile.</summary>
            public const string UploadStaffFileDescription = "Reads the filled template (multipart, at most 5 MB, 1,000 rows) in memory and replaces the pending upload with its rows, each checked against every rule.";

            /// <summary>Summary of ConfirmStaffImport.</summary>
            public const string ConfirmStaffImportSummary = "Confirm the staff import";

            /// <summary>Description of ConfirmStaffImport.</summary>
            public const string ConfirmStaffImportDescription = "Saves the rows without an error of the reviewed pending upload as staff members (sign-in account with the Staff role) in one transaction.";

            /// <summary>Summary of DiscardStaffImport.</summary>
            public const string DiscardStaffImportSummary = "Discard the staff upload";

            /// <summary>Description of DiscardStaffImport.</summary>
            public const string DiscardStaffImportDescription = "Removes the pending staff upload of the parish.";
        }

        /// <summary>
        /// Swagger texts of FamilyImportController.
        /// </summary>
        public static class FamilyImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The families and members Excel import of the signed-in user's parish: the template, the upload checked row by row, the review, the confirm and the discard.";

            /// <summary>Summary of GetFamilyTemplate.</summary>
            public const string GetFamilyTemplateSummary = "Get the families template";

            /// <summary>Description of GetFamilyTemplate.</summary>
            public const string GetFamilyTemplateDescription = "Returns the families and members import template (.xlsx, a Families and a Members sheet) with the drop-down lists of the parish.";

            /// <summary>Summary of GetFamilyImport.</summary>
            public const string GetFamilyImportSummary = "Get the pending families upload";

            /// <summary>Description of GetFamilyImport.</summary>
            public const string GetFamilyImportDescription = "Returns the pending families and members upload of the parish with the family and member counts and their error counts, or null.";

            /// <summary>Summary of GetFamilyImportRows.</summary>
            public const string GetFamilyImportRowsSummary = "Get the pending family rows";

            /// <summary>Description of GetFamilyImportRows.</summary>
            public const string GetFamilyImportRowsDescription = "Returns one page of the pending family rows with the message of each error (filter on errors, search by the prefix of the name or the family ref).";

            /// <summary>Summary of GetMemberImportRows.</summary>
            public const string GetMemberImportRowsSummary = "Get the pending member rows";

            /// <summary>Description of GetMemberImportRows.</summary>
            public const string GetMemberImportRowsDescription = "Returns one page of the pending member rows with the message of each error (filter on errors, search by the prefix of a name or the family ref); never the password.";

            /// <summary>Summary of UploadFamilyFile.</summary>
            public const string UploadFamilyFileSummary = "Upload a families file";

            /// <summary>Description of UploadFamilyFile.</summary>
            public const string UploadFamilyFileDescription = "Reads the filled template (multipart, at most 5 MB, 2,000 families, 10,000 members) in memory and replaces the pending upload with its rows, each checked; a family is imported whole or not at all.";

            /// <summary>Summary of ConfirmFamilyImport.</summary>
            public const string ConfirmFamilyImportSummary = "Confirm the families import";

            /// <summary>Description of ConfirmFamilyImport.</summary>
            public const string ConfirmFamilyImportDescription = "Saves the families without an error of the reviewed pending upload with their members in one transaction.";

            /// <summary>Summary of DiscardFamilyImport.</summary>
            public const string DiscardFamilyImportSummary = "Discard the families upload";

            /// <summary>Description of DiscardFamilyImport.</summary>
            public const string DiscardFamilyImportDescription = "Removes the pending families and members upload of the parish.";
        }

        /// <summary>
        /// Swagger text of BaptismController.
        /// </summary>
        public static class Baptism
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The baptism register of the signed-in user's parish, its member picker and its certificate.";

            /// <summary>Summary of GetBaptisms.</summary>
            public const string GetBaptismsSummary = "Get the baptism register";

            /// <summary>Description of GetBaptisms.</summary>
            public const string GetBaptismsDescription = "Returns one page of the baptism register (server-side paging, search by the prefix of the last name, the first name or the id, optional date range, sort by code, name, baptismName, ministerName or baptismDate; default the newest first). A parishioner sees the entries of the own family.";

            /// <summary>Summary of GetBaptism.</summary>
            public const string GetBaptismSummary = "Get a baptism entry";

            /// <summary>Description of GetBaptism.</summary>
            public const string GetBaptismDescription = "Returns one baptism entry of the parish with the member code and family name.";

            /// <summary>Summary of GetBaptismOptions.</summary>
            public const string GetBaptismOptionsSummary = "Get the baptism form defaults";

            /// <summary>Description of GetBaptismOptions.</summary>
            public const string GetBaptismOptionsDescription = "Returns whether the parish's codes are generated, the baptism prefix, the parish name (the default place) and the pastor name (the default minister).";

            /// <summary>Summary of SearchBaptismMembers.</summary>
            public const string SearchBaptismMembersSummary = "Search the members for the baptism form";

            /// <summary>Description of SearchBaptismMembers.</summary>
            public const string SearchBaptismMembersDescription = "Returns one page of the live members of the parish searched by the prefix of the last or first name (not for a parishioner).";

            /// <summary>Summary of GetBaptismMember.</summary>
            public const string GetBaptismMemberSummary = "Get a member for the baptism form";

            /// <summary>Description of GetBaptismMember.</summary>
            public const string GetBaptismMemberDescription = "Returns the names, gender, date of birth, family and baptism data of one live member of the parish, to prefill the form (not for a parishioner).";

            /// <summary>Summary of GetBaptismCertificate.</summary>
            public const string GetBaptismCertificateSummary = "Get a baptism certificate";

            /// <summary>Description of GetBaptismCertificate.</summary>
            public const string GetBaptismCertificateDescription = "Returns the entry, the parish header (name, address, diocese, pastor, logo as base64) and the issue date for the certificate print page; nothing is stored.";

            /// <summary>Summary of SaveBaptism.</summary>
            public const string SaveBaptismSummary = "Add a baptism entry";

            /// <summary>Description of SaveBaptism.</summary>
            public const string SaveBaptismDescription = "Adds a baptism entry for a member or a non-member; the id is generated from the parish prefix and counter unless the parish types its ids; a member has at most one live baptism.";

            /// <summary>Summary of UpdateBaptism.</summary>
            public const string UpdateBaptismSummary = "Update a baptism entry";

            /// <summary>Description of UpdateBaptism.</summary>
            public const string UpdateBaptismDescription = "Updates a baptism entry of the parish; the id never changes; the member cannot be changed while the member has a live eucharist, confirmation or matrimony entry.";

            /// <summary>Summary of DeleteBaptism.</summary>
            public const string DeleteBaptismSummary = "Delete a baptism entry";

            /// <summary>Description of DeleteBaptism.</summary>
            public const string DeleteBaptismDescription = "Deletes (soft delete) a baptism entry of the parish; refused while the member has a live eucharist, confirmation or matrimony entry.";
        }

        /// <summary>
        /// Swagger text of EucharistController.
        /// </summary>
        public static class Eucharist
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The holy eucharist register of the signed-in user's parish, its member picker and its certificate.";

            /// <summary>Summary of GetEucharists.</summary>
            public const string GetEucharistsSummary = "Get the holy eucharist register";

            /// <summary>Description of GetEucharists.</summary>
            public const string GetEucharistsDescription = "Returns one page of the holy eucharist register (server-side paging, search by the prefix of the last name, the first name or the id, optional date range, sort by code, name, ministerName or eucharistDate; default the newest first). A parishioner sees the entries of the own family.";

            /// <summary>Summary of GetEucharist.</summary>
            public const string GetEucharistSummary = "Get a holy eucharist entry";

            /// <summary>Description of GetEucharist.</summary>
            public const string GetEucharistDescription = "Returns one holy eucharist entry of the parish with the member code and family name.";

            /// <summary>Summary of GetEucharistOptions.</summary>
            public const string GetEucharistOptionsSummary = "Get the holy eucharist form defaults";

            /// <summary>Description of GetEucharistOptions.</summary>
            public const string GetEucharistOptionsDescription = "Returns whether the parish's codes are generated, the holy eucharist prefix, the parish name (the default place) and the pastor name (the default minister).";

            /// <summary>Summary of SearchEucharistMembers.</summary>
            public const string SearchEucharistMembersSummary = "Search the members for the holy eucharist form";

            /// <summary>Description of SearchEucharistMembers.</summary>
            public const string SearchEucharistMembersDescription = "Returns one page of the live members of the parish searched by the prefix of the last or first name (not for a parishioner).";

            /// <summary>Summary of GetEucharistMember.</summary>
            public const string GetEucharistMemberSummary = "Get a member for the holy eucharist form";

            /// <summary>Description of GetEucharistMember.</summary>
            public const string GetEucharistMemberDescription = "Returns the names, family and baptism data (parents, date, place) of one live member of the parish, to prefill the form (not for a parishioner).";

            /// <summary>Summary of GetEucharistCertificate.</summary>
            public const string GetEucharistCertificateSummary = "Get a holy eucharist certificate";

            /// <summary>Description of GetEucharistCertificate.</summary>
            public const string GetEucharistCertificateDescription = "Returns the entry, the parish header (name, address, diocese, pastor, logo as base64) and the issue date for the certificate print page; nothing is stored.";

            /// <summary>Summary of SaveEucharist.</summary>
            public const string SaveEucharistSummary = "Add a holy eucharist entry";

            /// <summary>Description of SaveEucharist.</summary>
            public const string SaveEucharistDescription = "Adds a holy eucharist entry for a member or a non-member; the id is generated from the parish prefix and counter unless the parish types its ids; a member has at most one live entry and needs a baptism (an entry, or a baptism date on the member profile), and the reconciliation is not after the eucharist.";

            /// <summary>Summary of UpdateEucharist.</summary>
            public const string UpdateEucharistSummary = "Update a holy eucharist entry";

            /// <summary>Description of UpdateEucharist.</summary>
            public const string UpdateEucharistDescription = "Updates a holy eucharist entry of the parish; the id never changes; the baptism rule applies when the member changes.";

            /// <summary>Summary of DeleteEucharist.</summary>
            public const string DeleteEucharistSummary = "Delete a holy eucharist entry";

            /// <summary>Description of DeleteEucharist.</summary>
            public const string DeleteEucharistDescription = "Deletes (soft delete) a holy eucharist entry of the parish.";
        }

        /// <summary>
        /// Swagger text of ConfirmationController.
        /// </summary>
        public static class Confirmation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The confirmation register of the signed-in user's parish, its member picker and its certificate.";

            /// <summary>Summary of GetConfirmations.</summary>
            public const string GetConfirmationsSummary = "Get the confirmation register";

            /// <summary>Description of GetConfirmations.</summary>
            public const string GetConfirmationsDescription = "Returns one page of the confirmation register (server-side paging, search by the prefix of the last name, the first name or the id, optional date range, sort by code, name, confirmationName, ministerName or confirmationDate; default the newest first). A parishioner sees the entries of the own family.";

            /// <summary>Summary of GetConfirmation.</summary>
            public const string GetConfirmationSummary = "Get a confirmation entry";

            /// <summary>Description of GetConfirmation.</summary>
            public const string GetConfirmationDescription = "Returns one confirmation entry of the parish with the member code and family name, and the member's baptism (the entry, else the member profile date).";

            /// <summary>Summary of GetConfirmationOptions.</summary>
            public const string GetConfirmationOptionsSummary = "Get the confirmation form defaults";

            /// <summary>Description of GetConfirmationOptions.</summary>
            public const string GetConfirmationOptionsDescription = "Returns whether the parish's codes are generated, the confirmation prefix, the parish name (the default place) and the pastor name (the default minister).";

            /// <summary>Summary of SearchConfirmationMembers.</summary>
            public const string SearchConfirmationMembersSummary = "Search the members for the confirmation form";

            /// <summary>Description of SearchConfirmationMembers.</summary>
            public const string SearchConfirmationMembersDescription = "Returns one page of the live members of the parish searched by the prefix of the last or first name (not for a parishioner).";

            /// <summary>Summary of GetConfirmationMember.</summary>
            public const string GetConfirmationMemberSummary = "Get a member for the confirmation form";

            /// <summary>Description of GetConfirmationMember.</summary>
            public const string GetConfirmationMemberDescription = "Returns the names, family and baptism data (parents, date, place) of one live member of the parish, to prefill the form (not for a parishioner).";

            /// <summary>Summary of GetConfirmationCertificate.</summary>
            public const string GetConfirmationCertificateSummary = "Get a confirmation certificate";

            /// <summary>Description of GetConfirmationCertificate.</summary>
            public const string GetConfirmationCertificateDescription = "Returns the entry, the parish header (name, address, diocese, pastor, logo as base64) and the issue date for the certificate print page; nothing is stored.";

            /// <summary>Summary of SaveConfirmation.</summary>
            public const string SaveConfirmationSummary = "Add a confirmation entry";

            /// <summary>Description of SaveConfirmation.</summary>
            public const string SaveConfirmationDescription = "Adds a confirmation entry for a member or a non-member; the id is generated from the parish prefix and counter unless the parish types its ids; a member has at most one live entry and needs a baptism (an entry, or a baptism date on the member profile).";

            /// <summary>Summary of UpdateConfirmation.</summary>
            public const string UpdateConfirmationSummary = "Update a confirmation entry";

            /// <summary>Description of UpdateConfirmation.</summary>
            public const string UpdateConfirmationDescription = "Updates a confirmation entry of the parish; the id never changes; the baptism rule applies when the member changes.";

            /// <summary>Summary of DeleteConfirmation.</summary>
            public const string DeleteConfirmationSummary = "Delete a confirmation entry";

            /// <summary>Description of DeleteConfirmation.</summary>
            public const string DeleteConfirmationDescription = "Deletes (soft delete) a confirmation entry of the parish.";
        }

        /// <summary>
        /// Swagger text of MatrimonyController.
        /// </summary>
        public static class Matrimony
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The matrimony register of the signed-in user's parish, its member picker and its certificate.";

            /// <summary>Summary of GetMatrimonies.</summary>
            public const string GetMatrimoniesSummary = "Get the matrimony register";

            /// <summary>Description of GetMatrimonies.</summary>
            public const string GetMatrimoniesDescription = "Returns one page of the matrimony register (server-side paging, search by the prefix of the groom's or the bride's last or first name or of the id, optional date range, sort by code, groomName, brideName, ministerName or marriageDate; default the newest first). A parishioner sees the entries where the groom or the bride is of the own family.";

            /// <summary>Summary of GetMatrimony.</summary>
            public const string GetMatrimonySummary = "Get a matrimony entry";

            /// <summary>Description of GetMatrimony.</summary>
            public const string GetMatrimonyDescription = "Returns one matrimony entry of the parish with the member code and family name of each linked spouse.";

            /// <summary>Summary of GetMatrimonyOptions.</summary>
            public const string GetMatrimonyOptionsSummary = "Get the matrimony form defaults";

            /// <summary>Description of GetMatrimonyOptions.</summary>
            public const string GetMatrimonyOptionsDescription = "Returns whether the parish's codes are generated, the matrimony prefix, the parish name (the default place) and the pastor name (the default minister).";

            /// <summary>Summary of SearchMatrimonyMembers.</summary>
            public const string SearchMatrimonyMembersSummary = "Search the members for the matrimony form";

            /// <summary>Description of SearchMatrimonyMembers.</summary>
            public const string SearchMatrimonyMembersDescription = "Returns one page of the live members of the parish searched by the prefix of the last or first name (not for a parishioner).";

            /// <summary>Summary of GetMatrimonyMember.</summary>
            public const string GetMatrimonyMemberSummary = "Get a member for the matrimony form";

            /// <summary>Description of GetMatrimonyMember.</summary>
            public const string GetMatrimonyMemberDescription = "Returns the names, date of birth, family and baptism data (parents, date) of one live member of the parish, to prefill the groom or the bride (not for a parishioner).";

            /// <summary>Summary of GetMatrimonyCertificate.</summary>
            public const string GetMatrimonyCertificateSummary = "Get a matrimony certificate";

            /// <summary>Description of GetMatrimonyCertificate.</summary>
            public const string GetMatrimonyCertificateDescription = "Returns the entry, the parish header (name, address, diocese, pastor, logo as base64) and the issue date for the certificate print page; nothing is stored.";

            /// <summary>Summary of SaveMatrimony.</summary>
            public const string SaveMatrimonySummary = "Add a matrimony entry";

            /// <summary>Description of SaveMatrimony.</summary>
            public const string SaveMatrimonyDescription = "Adds a matrimony entry; the groom and the bride are each a member of the parish or a non-member; the id is generated from the parish prefix and counter unless the parish types its ids; a linked spouse needs a baptism (an entry, or a baptism date on the member profile); the same member is not both spouses, and a member has one live entry per marriage date.";

            /// <summary>Summary of UpdateMatrimony.</summary>
            public const string UpdateMatrimonySummary = "Update a matrimony entry";

            /// <summary>Description of UpdateMatrimony.</summary>
            public const string UpdateMatrimonyDescription = "Updates a matrimony entry of the parish; the id never changes; the baptism rule applies to a spouse who changes.";

            /// <summary>Summary of DeleteMatrimony.</summary>
            public const string DeleteMatrimonySummary = "Delete a matrimony entry";

            /// <summary>Description of DeleteMatrimony.</summary>
            public const string DeleteMatrimonyDescription = "Deletes (soft delete) a matrimony entry of the parish.";
        }

        /// <summary>
        /// Swagger text of AnointingController.
        /// </summary>
        public static class Anointing
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The anointing of the sick register of the signed-in user's parish and its member picker.";

            /// <summary>Summary of GetAnointings.</summary>
            public const string GetAnointingsSummary = "Get the anointing of the sick register";

            /// <summary>Description of GetAnointings.</summary>
            public const string GetAnointingsDescription = "Returns one page of the anointing of the sick register (server-side paging, search by the prefix of the last name, the first name or the id, optional date range, sort by code, name, ministerName or anointingDate; default the newest first). A parishioner sees the entries of the own family.";

            /// <summary>Summary of GetAnointing.</summary>
            public const string GetAnointingSummary = "Get an anointing of the sick entry";

            /// <summary>Description of GetAnointing.</summary>
            public const string GetAnointingDescription = "Returns one anointing of the sick entry of the parish with the member code and family name.";

            /// <summary>Summary of GetAnointingOptions.</summary>
            public const string GetAnointingOptionsSummary = "Get the anointing of the sick form defaults";

            /// <summary>Description of GetAnointingOptions.</summary>
            public const string GetAnointingOptionsDescription = "Returns whether the parish's codes are generated, the anointing prefix, the parish name (the default place) and the pastor name (the default minister).";

            /// <summary>Summary of SearchAnointingMembers.</summary>
            public const string SearchAnointingMembersSummary = "Search the members for the anointing of the sick form";

            /// <summary>Description of SearchAnointingMembers.</summary>
            public const string SearchAnointingMembersDescription = "Returns one page of the live members of the parish searched by the prefix of the last or first name (not for a parishioner).";

            /// <summary>Summary of GetAnointingMember.</summary>
            public const string GetAnointingMemberSummary = "Get a member for the anointing of the sick form";

            /// <summary>Description of GetAnointingMember.</summary>
            public const string GetAnointingMemberDescription = "Returns the names and family of one live member of the parish, to prefill the form (not for a parishioner).";

            /// <summary>Summary of SaveAnointing.</summary>
            public const string SaveAnointingSummary = "Add an anointing of the sick entry";

            /// <summary>Description of SaveAnointing.</summary>
            public const string SaveAnointingDescription = "Adds an anointing of the sick entry for a member or a non-member; the id is generated from the parish prefix and counter unless the parish types its ids; a member is anointed once per date; no baptism is required.";

            /// <summary>Summary of UpdateAnointing.</summary>
            public const string UpdateAnointingSummary = "Update an anointing of the sick entry";

            /// <summary>Description of UpdateAnointing.</summary>
            public const string UpdateAnointingDescription = "Updates an anointing of the sick entry of the parish; the id never changes.";

            /// <summary>Summary of DeleteAnointing.</summary>
            public const string DeleteAnointingSummary = "Delete an anointing of the sick entry";

            /// <summary>Description of DeleteAnointing.</summary>
            public const string DeleteAnointingDescription = "Deletes (soft delete) an anointing of the sick entry of the parish.";
        }

        /// <summary>
        /// Swagger text of FuneralController.
        /// </summary>
        public static class Funeral
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The bereavement and funerals register of the signed-in user's parish, its member picker and its certificate.";

            /// <summary>Summary of GetFunerals.</summary>
            public const string GetFuneralsSummary = "Get the bereavement and funerals register";

            /// <summary>Description of GetFunerals.</summary>
            public const string GetFuneralsDescription = "Returns one page of the bereavement and funerals register (server-side paging, search by the prefix of the last name, the first name or the id, optional range of the date of death, sort by code, name, ministerName, deathDate or burialDate; default the newest death first). A parishioner sees the entries of the own family.";

            /// <summary>Summary of GetFuneral.</summary>
            public const string GetFuneralSummary = "Get a funeral entry";

            /// <summary>Description of GetFuneral.</summary>
            public const string GetFuneralDescription = "Returns one funeral entry of the parish with the member code and family name.";

            /// <summary>Summary of GetFuneralOptions.</summary>
            public const string GetFuneralOptionsSummary = "Get the funeral form defaults";

            /// <summary>Description of GetFuneralOptions.</summary>
            public const string GetFuneralOptionsDescription = "Returns whether the parish's codes are generated, the bereavement prefix, the parish name (the default place) and the pastor name (the default minister).";

            /// <summary>Summary of SearchFuneralMembers.</summary>
            public const string SearchFuneralMembersSummary = "Search the members for the funeral form";

            /// <summary>Description of SearchFuneralMembers.</summary>
            public const string SearchFuneralMembersDescription = "Returns one page of the live members of the parish searched by the prefix of the last or first name (not for a parishioner).";

            /// <summary>Summary of GetFuneralMember.</summary>
            public const string GetFuneralMemberSummary = "Get a member for the funeral form";

            /// <summary>Description of GetFuneralMember.</summary>
            public const string GetFuneralMemberDescription = "Returns the names and family of one live member of the parish, to prefill the form (not for a parishioner).";

            /// <summary>Summary of GetFuneralCertificate.</summary>
            public const string GetFuneralCertificateSummary = "Get a death and burial certificate";

            /// <summary>Description of GetFuneralCertificate.</summary>
            public const string GetFuneralCertificateDescription = "Returns the entry, the parish header (name, address, diocese, pastor, logo as base64) and the issue date for the certificate print page; nothing is stored.";

            /// <summary>Summary of SaveFuneral.</summary>
            public const string SaveFuneralSummary = "Add a funeral entry";

            /// <summary>Description of SaveFuneral.</summary>
            public const string SaveFuneralDescription = "Adds a funeral entry for a member or a non-member; the id is generated from the parish prefix and counter unless the parish types its ids; a member has at most one live funeral; the member and the member's sign-in account become inactive.";

            /// <summary>Summary of UpdateFuneral.</summary>
            public const string UpdateFuneralSummary = "Update a funeral entry";

            /// <summary>Description of UpdateFuneral.</summary>
            public const string UpdateFuneralDescription = "Updates a funeral entry of the parish; the id never changes; a funeral moved to another person restores the previous person and deactivates the new one.";

            /// <summary>Summary of DeleteFuneral.</summary>
            public const string DeleteFuneralSummary = "Delete a funeral entry";

            /// <summary>Description of DeleteFuneral.</summary>
            public const string DeleteFuneralDescription = "Deletes (soft delete) a funeral entry of the parish and restores the member and the member's sign-in account to the states the funeral took.";
        }

        /// <summary>
        /// Swagger text of BaptismImportController.
        /// </summary>
        public static class BaptismImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Excel import of the baptism register of the signed-in user's parish: template, upload, review, confirm, discard.";

            /// <summary>Summary of GetBaptismTemplate.</summary>
            public const string GetBaptismTemplateSummary = "Download the baptism import template";

            /// <summary>Description of GetBaptismTemplate.</summary>
            public const string GetBaptismTemplateDescription = "Returns the Excel template of the baptism register (one sheet; the Member Id column links an entry to a member by the member code; the code column is read only when the parish types its codes).";

            /// <summary>Summary of GetBaptismImport.</summary>
            public const string GetBaptismImportSummary = "Get the pending baptism upload";

            /// <summary>Description of GetBaptismImport.</summary>
            public const string GetBaptismImportDescription = "Returns the pending baptism upload of the parish (file, time, uploader, row and error counts), or no data when there is none.";

            /// <summary>Summary of GetBaptismImportRows.</summary>
            public const string GetBaptismImportRowsSummary = "Get the rows of the pending baptism upload";

            /// <summary>Description of GetBaptismImportRows.</summary>
            public const string GetBaptismImportRowsDescription = "Returns one page of the rows of the pending baptism upload with their error messages (filter: all, with errors, without errors; search by the prefix of the last or first name or the member id).";

            /// <summary>Summary of UploadBaptismFile.</summary>
            public const string UploadBaptismFileSummary = "Upload a baptism workbook";

            /// <summary>Description of UploadBaptismFile.</summary>
            public const string UploadBaptismFileDescription = "Reads the baptism workbook (at most 2,000 rows), checks every row with the rules of the register form and keeps it as the pending upload, replacing an earlier one.";

            /// <summary>Summary of ConfirmBaptismImport.</summary>
            public const string ConfirmBaptismImportSummary = "Import the valid baptism rows";

            /// <summary>Description of ConfirmBaptismImport.</summary>
            public const string ConfirmBaptismImportDescription = "Saves the rows without an error of the pending baptism upload as register entries in one transaction (the conflicts are checked again) and removes the upload.";

            /// <summary>Summary of DiscardBaptismImport.</summary>
            public const string DiscardBaptismImportSummary = "Discard the pending baptism upload";

            /// <summary>Description of DiscardBaptismImport.</summary>
            public const string DiscardBaptismImportDescription = "Deletes the pending baptism upload of the parish and its rows.";
        }

        /// <summary>
        /// Swagger text of EucharistImportController.
        /// </summary>
        public static class EucharistImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Excel import of the holy eucharist register of the signed-in user's parish: template, upload, review, confirm, discard.";

            /// <summary>Summary of GetEucharistTemplate.</summary>
            public const string GetEucharistTemplateSummary = "Download the holy eucharist import template";

            /// <summary>Description of GetEucharistTemplate.</summary>
            public const string GetEucharistTemplateDescription = "Returns the Excel template of the holy eucharist register (one sheet; the Member Id column links an entry to a member by the member code; the code column is read only when the parish types its codes).";

            /// <summary>Summary of GetEucharistImport.</summary>
            public const string GetEucharistImportSummary = "Get the pending holy eucharist upload";

            /// <summary>Description of GetEucharistImport.</summary>
            public const string GetEucharistImportDescription = "Returns the pending holy eucharist upload of the parish (file, time, uploader, row and error counts), or no data when there is none.";

            /// <summary>Summary of GetEucharistImportRows.</summary>
            public const string GetEucharistImportRowsSummary = "Get the rows of the pending holy eucharist upload";

            /// <summary>Description of GetEucharistImportRows.</summary>
            public const string GetEucharistImportRowsDescription = "Returns one page of the rows of the pending holy eucharist upload with their error messages (filter: all, with errors, without errors; search by the prefix of the last or first name or the member id).";

            /// <summary>Summary of UploadEucharistFile.</summary>
            public const string UploadEucharistFileSummary = "Upload a holy eucharist workbook";

            /// <summary>Description of UploadEucharistFile.</summary>
            public const string UploadEucharistFileDescription = "Reads the holy eucharist workbook (at most 2,000 rows), checks every row with the rules of the register form and keeps it as the pending upload, replacing an earlier one.";

            /// <summary>Summary of ConfirmEucharistImport.</summary>
            public const string ConfirmEucharistImportSummary = "Import the valid holy eucharist rows";

            /// <summary>Description of ConfirmEucharistImport.</summary>
            public const string ConfirmEucharistImportDescription = "Saves the rows without an error of the pending holy eucharist upload as register entries in one transaction (the conflicts are checked again) and removes the upload.";

            /// <summary>Summary of DiscardEucharistImport.</summary>
            public const string DiscardEucharistImportSummary = "Discard the pending holy eucharist upload";

            /// <summary>Description of DiscardEucharistImport.</summary>
            public const string DiscardEucharistImportDescription = "Deletes the pending holy eucharist upload of the parish and its rows.";
        }

        /// <summary>
        /// Swagger text of ConfirmationImportController.
        /// </summary>
        public static class ConfirmationImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Excel import of the confirmation register of the signed-in user's parish: template, upload, review, confirm, discard.";

            /// <summary>Summary of GetConfirmationTemplate.</summary>
            public const string GetConfirmationTemplateSummary = "Download the confirmation import template";

            /// <summary>Description of GetConfirmationTemplate.</summary>
            public const string GetConfirmationTemplateDescription = "Returns the Excel template of the confirmation register (one sheet; the Member Id column links an entry to a member by the member code; the code column is read only when the parish types its codes).";

            /// <summary>Summary of GetConfirmationImport.</summary>
            public const string GetConfirmationImportSummary = "Get the pending confirmation upload";

            /// <summary>Description of GetConfirmationImport.</summary>
            public const string GetConfirmationImportDescription = "Returns the pending confirmation upload of the parish (file, time, uploader, row and error counts), or no data when there is none.";

            /// <summary>Summary of GetConfirmationImportRows.</summary>
            public const string GetConfirmationImportRowsSummary = "Get the rows of the pending confirmation upload";

            /// <summary>Description of GetConfirmationImportRows.</summary>
            public const string GetConfirmationImportRowsDescription = "Returns one page of the rows of the pending confirmation upload with their error messages (filter: all, with errors, without errors; search by the prefix of the last or first name or the member id).";

            /// <summary>Summary of UploadConfirmationFile.</summary>
            public const string UploadConfirmationFileSummary = "Upload a confirmation workbook";

            /// <summary>Description of UploadConfirmationFile.</summary>
            public const string UploadConfirmationFileDescription = "Reads the confirmation workbook (at most 2,000 rows), checks every row with the rules of the register form and keeps it as the pending upload, replacing an earlier one.";

            /// <summary>Summary of ConfirmConfirmationImport.</summary>
            public const string ConfirmConfirmationImportSummary = "Import the valid confirmation rows";

            /// <summary>Description of ConfirmConfirmationImport.</summary>
            public const string ConfirmConfirmationImportDescription = "Saves the rows without an error of the pending confirmation upload as register entries in one transaction (the conflicts are checked again) and removes the upload.";

            /// <summary>Summary of DiscardConfirmationImport.</summary>
            public const string DiscardConfirmationImportSummary = "Discard the pending confirmation upload";

            /// <summary>Description of DiscardConfirmationImport.</summary>
            public const string DiscardConfirmationImportDescription = "Deletes the pending confirmation upload of the parish and its rows.";
        }

        /// <summary>
        /// Swagger text of MatrimonyImportController.
        /// </summary>
        public static class MatrimonyImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Excel import of the matrimony register of the signed-in user's parish: template, upload, review, confirm, discard.";

            /// <summary>Summary of GetMatrimonyTemplate.</summary>
            public const string GetMatrimonyTemplateSummary = "Download the matrimony import template";

            /// <summary>Description of GetMatrimonyTemplate.</summary>
            public const string GetMatrimonyTemplateDescription = "Returns the Excel template of the matrimony register (one sheet; the Member Id column links an entry to a member by the member code; the code column is read only when the parish types its codes).";

            /// <summary>Summary of GetMatrimonyImport.</summary>
            public const string GetMatrimonyImportSummary = "Get the pending matrimony upload";

            /// <summary>Description of GetMatrimonyImport.</summary>
            public const string GetMatrimonyImportDescription = "Returns the pending matrimony upload of the parish (file, time, uploader, row and error counts), or no data when there is none.";

            /// <summary>Summary of GetMatrimonyImportRows.</summary>
            public const string GetMatrimonyImportRowsSummary = "Get the rows of the pending matrimony upload";

            /// <summary>Description of GetMatrimonyImportRows.</summary>
            public const string GetMatrimonyImportRowsDescription = "Returns one page of the rows of the pending matrimony upload with their error messages (filter: all, with errors, without errors; search by the prefix of the last or first name or the member id).";

            /// <summary>Summary of UploadMatrimonyFile.</summary>
            public const string UploadMatrimonyFileSummary = "Upload a matrimony workbook";

            /// <summary>Description of UploadMatrimonyFile.</summary>
            public const string UploadMatrimonyFileDescription = "Reads the matrimony workbook (at most 2,000 rows), checks every row with the rules of the register form and keeps it as the pending upload, replacing an earlier one.";

            /// <summary>Summary of ConfirmMatrimonyImport.</summary>
            public const string ConfirmMatrimonyImportSummary = "Import the valid matrimony rows";

            /// <summary>Description of ConfirmMatrimonyImport.</summary>
            public const string ConfirmMatrimonyImportDescription = "Saves the rows without an error of the pending matrimony upload as register entries in one transaction (the conflicts are checked again) and removes the upload.";

            /// <summary>Summary of DiscardMatrimonyImport.</summary>
            public const string DiscardMatrimonyImportSummary = "Discard the pending matrimony upload";

            /// <summary>Description of DiscardMatrimonyImport.</summary>
            public const string DiscardMatrimonyImportDescription = "Deletes the pending matrimony upload of the parish and its rows.";
        }

        /// <summary>
        /// Swagger text of CommunicationCenterController.
        /// </summary>
        public static class CommunicationCenter
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Communication Center of the signed-in user: SMS, email and notification preferences with news categories, prayer requests, messages with the parish office and newsletter subscriptions.";

            /// <summary>Summary of GetCommunicationPreferences.</summary>
            public const string GetCommunicationPreferencesSummary = "Get my alert preferences";

            /// <summary>Description of GetCommunicationPreferences.</summary>
            public const string GetCommunicationPreferencesDescription = "Returns the SMS, email and notification switches, the quiet hours and the news categories of the diocese with my switches.";

            /// <summary>Summary of SaveCommunicationPreferences.</summary>
            public const string SaveCommunicationPreferencesSummary = "Save my alert preferences";

            /// <summary>Description of SaveCommunicationPreferences.</summary>
            public const string SaveCommunicationPreferencesDescription = "Stores the channel switches, the quiet hours and the switches per news category of the signed-in user.";

            /// <summary>Summary of GetPrayerWall.</summary>
            public const string GetPrayerWallSummary = "Get the prayer wall";

            /// <summary>Description of GetPrayerWall.</summary>
            public const string GetPrayerWallDescription = "Returns one page of the prayer requests of the parish that are on the wall and still valid.";

            /// <summary>Summary of GetMyPrayerRequests.</summary>
            public const string GetMyPrayerRequestsSummary = "Get my prayer requests";

            /// <summary>Description of GetMyPrayerRequests.</summary>
            public const string GetMyPrayerRequestsDescription = "Returns one page of the prayer requests the signed-in user submitted.";

            /// <summary>Summary of GetClergyPrayerRequests.</summary>
            public const string GetClergyPrayerRequestsSummary = "Get the clergy prayer requests";

            /// <summary>Description of GetClergyPrayerRequests.</summary>
            public const string GetClergyPrayerRequestsDescription = "Returns one page of the prayer requests shared with the clergy; refused to a member.";

            /// <summary>Summary of SavePrayerRequest.</summary>
            public const string SavePrayerRequestSummary = "Submit a prayer request";

            /// <summary>Description of SavePrayerRequest.</summary>
            public const string SavePrayerRequestDescription = "Stores a prayer request with who may see it and the date it is valid until.";

            /// <summary>Summary of TogglePrayerRequestPrayed.</summary>
            public const string TogglePrayerRequestPrayedSummary = "Toggle I prayed";

            /// <summary>Description of TogglePrayerRequestPrayed.</summary>
            public const string TogglePrayerRequestPrayedDescription = "Turns the signed-in user's I prayed mark on or off for a request on the wall.";

            /// <summary>Summary of GetConversations.</summary>
            public const string GetConversationsSummary = "Get my conversations";

            /// <summary>Description of GetConversations.</summary>
            public const string GetConversationsDescription = "Returns one page of the conversations of the signed-in user; the office sees every conversation sent to the parish office, a priest the ones sent to him.";

            /// <summary>Summary of GetMessageRecipients.</summary>
            public const string GetMessageRecipientsSummary = "Get message recipients";

            /// <summary>Description of GetMessageRecipients.</summary>
            public const string GetMessageRecipientsDescription = "Returns the pastor, the associate pastors and the assistant pastors of the parish a new message can go to, besides the parish office.";

            /// <summary>Summary of GetConversationMessages.</summary>
            public const string GetConversationMessagesSummary = "Get the messages of a conversation";

            /// <summary>Description of GetConversationMessages.</summary>
            public const string GetConversationMessagesDescription = "Returns one page of the messages of a conversation the signed-in user may see.";

            /// <summary>Summary of StartConversation.</summary>
            public const string StartConversationSummary = "Start a conversation";

            /// <summary>Description of StartConversation.</summary>
            public const string StartConversationDescription = "Starts a conversation with the parish office with a subject and a first message.";

            /// <summary>Summary of ReplyConversation.</summary>
            public const string ReplyConversationSummary = "Reply in a conversation";

            /// <summary>Description of ReplyConversation.</summary>
            public const string ReplyConversationDescription = "Adds a message to a conversation and answers the new message id; a reply of the office notifies the member.";

            /// <summary>Summary of SaveConversationAttachment.</summary>
            public const string SaveConversationAttachmentSummary = "Attach a file to a message";

            /// <summary>Description of SaveConversationAttachment.</summary>
            public const string SaveConversationAttachmentDescription = "Stores a PDF, JPG, PNG or WebP file (at most 10 MB, 5 per message) on the caller's own message, within 30 minutes of sending it.";

            /// <summary>Summary of GetConversationAttachment.</summary>
            public const string GetConversationAttachmentSummary = "Download a message attachment";

            /// <summary>Description of GetConversationAttachment.</summary>
            public const string GetConversationAttachmentDescription = "Answers one file attached to a message of a conversation the caller may see.";

            /// <summary>Summary of GetPastorPosts.</summary>
            public const string GetPastorPostsSummary = "Get pastor letters or bulletins";

            /// <summary>Description of GetPastorPosts.</summary>
            public const string GetPastorPostsDescription = "Answers one page of the pastor letters (PostType 1) or parish bulletins (PostType 2) of the caller's parish, newest first.";

            /// <summary>Summary of GetPastorPostSummary.</summary>
            public const string GetPastorPostSummarySummary = "Get the pastor post summary";

            /// <summary>Description of GetPastorPostSummary.</summary>
            public const string GetPastorPostSummaryDescription = "Answers the number of letters and bulletins published in the last 7 days and whether the caller may publish.";

            /// <summary>Summary of SavePastorPost.</summary>
            public const string SavePastorPostSummary = "Publish a pastor letter or bulletin";

            /// <summary>Description of SavePastorPost.</summary>
            public const string SavePastorPostDescription = "Publishes a pastor letter or parish bulletin for the caller's parish; refused to a member.";

            /// <summary>Summary of DeletePastorPost.</summary>
            public const string DeletePastorPostSummary = "Remove a pastor letter or bulletin";

            /// <summary>Description of DeletePastorPost.</summary>
            public const string DeletePastorPostDescription = "Removes a pastor letter or parish bulletin of the caller's parish; refused to a member.";

            /// <summary>Summary of MarkConversationRead.</summary>
            public const string MarkConversationReadSummary = "Mark a conversation read";

            /// <summary>Description of MarkConversationRead.</summary>
            public const string MarkConversationReadDescription = "Marks the unread messages of the other side of a conversation read.";

            /// <summary>Summary of GetNewsletterSubscriptions.</summary>
            public const string GetNewsletterSubscriptionsSummary = "Get my newsletter subscriptions";

            /// <summary>Description of GetNewsletterSubscriptions.</summary>
            public const string GetNewsletterSubscriptionsDescription = "Returns the newsletter publications of the diocese with the signed-in user's subscriptions.";

            /// <summary>Summary of SaveNewsletterSubscription.</summary>
            public const string SaveNewsletterSubscriptionSummary = "Save a newsletter subscription";

            /// <summary>Description of SaveNewsletterSubscription.</summary>
            public const string SaveNewsletterSubscriptionDescription = "Subscribes the signed-in user to a publication or unsubscribes them.";

            /// <summary>Summary of UnsubscribeAllNewsletters.</summary>
            public const string UnsubscribeAllNewslettersSummary = "Unsubscribe from all newsletters";

            /// <summary>Description of UnsubscribeAllNewsletters.</summary>
            public const string UnsubscribeAllNewslettersDescription = "Turns every newsletter subscription of the signed-in user off.";
        }

        /// <summary>
        /// Swagger text of NotificationController.
        /// </summary>
        public static class Notification
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The in-app notifications of the signed-in user: the bell, the list, mark read and delete.";

            /// <summary>Summary of GetNotifications.</summary>
            public const string GetNotificationsSummary = "Get my notifications";

            /// <summary>Description of GetNotifications.</summary>
            public const string GetNotificationsDescription = "Returns one page of the signed-in user's notifications of the parish, the newest first (optionally the unread only).";

            /// <summary>Summary of GetNotificationSummary.</summary>
            public const string GetNotificationSummarySummary = "Get the notification bell";

            /// <summary>Description of GetNotificationSummary.</summary>
            public const string GetNotificationSummaryDescription = "Returns the number of unread notifications of the signed-in user and the five newest of them.";

            /// <summary>Summary of MarkNotificationRead.</summary>
            public const string MarkNotificationReadSummary = "Mark a notification read";

            /// <summary>Description of MarkNotificationRead.</summary>
            public const string MarkNotificationReadDescription = "Marks one notification of the signed-in user read.";

            /// <summary>Summary of MarkAllNotificationsRead.</summary>
            public const string MarkAllNotificationsReadSummary = "Mark every notification read";

            /// <summary>Description of MarkAllNotificationsRead.</summary>
            public const string MarkAllNotificationsReadDescription = "Marks every unread notification of the signed-in user in the parish read.";

            /// <summary>Summary of DeleteNotification.</summary>
            public const string DeleteNotificationSummary = "Delete a notification";

            /// <summary>Description of DeleteNotification.</summary>
            public const string DeleteNotificationDescription = "Deletes (soft delete) one notification of the signed-in user.";
        }

        /// <summary>
        /// Swagger text of SacramentApplicationController.
        /// </summary>
        public static class SacramentApplication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The sacrament applications of the Head of Family (Baptism, First Holy Communion, Confirmation of a family member): listed, approved and rejected on New Registrations.";

            /// <summary>Summary of GetSacramentApplications.</summary>
            public const string GetSacramentApplicationsSummary = "Get the sacrament applications";

            /// <summary>Description of GetSacramentApplications.</summary>
            public const string GetSacramentApplicationsDescription = "Returns one page of the sacrament applications of the parish (filters sacrament and status; search by member, family, notes or requester; the newest first), each with whether the sacrament is recorded by now.";

            /// <summary>Summary of ApproveSacramentApplication.</summary>
            public const string ApproveSacramentApplicationSummary = "Approve a sacrament application";

            /// <summary>Description of ApproveSacramentApplication.</summary>
            public const string ApproveSacramentApplicationDescription = "Approves a pending application of the parish with an optional note (refused once the sacrament is recorded); the head gets a notification.";

            /// <summary>Summary of RejectSacramentApplication.</summary>
            public const string RejectSacramentApplicationSummary = "Reject a sacrament application";

            /// <summary>Description of RejectSacramentApplication.</summary>
            public const string RejectSacramentApplicationDescription = "Rejects a pending application of the parish with a reason; the head gets a notification.";
        }

        /// <summary>
        /// Swagger text of MySacramentApplicationController.
        /// </summary>
        public static class MySacramentApplication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sacrament Applications in the Member Portal: the Head of Family applies for Baptism, First Holy Communion or Confirmation of a family member and follows the decision.";

            /// <summary>Summary of GetMySacramentApplications.</summary>
            public const string GetMySacramentApplicationsSummary = "Get my sacrament applications";

            /// <summary>Description of GetMySacramentApplications.</summary>
            public const string GetMySacramentApplicationsDescription = "Returns one page of the applications of the signed-in member's family (the own applications for a member who is not the head), with the decision.";

            /// <summary>Summary of GetMySacramentApplicationOptions.</summary>
            public const string GetMySacramentApplicationOptionsSummary = "Get the application form options";

            /// <summary>Description of GetMySacramentApplicationOptions.</summary>
            public const string GetMySacramentApplicationOptionsDescription = "Returns whether the signed-in member is the Head of Family and the family members the head may apply for, with the sacraments each received and has open.";

            /// <summary>Summary of AddMySacramentApplication.</summary>
            public const string AddMySacramentApplicationSummary = "Apply for a sacrament";

            /// <summary>Description of AddMySacramentApplication.</summary>
            public const string AddMySacramentApplicationDescription = "The Head of Family applies for Baptism, First Holy Communion or Confirmation of a family member other than the head; refused when received already, out of order or already open; the parish Admins and Pastors get a notification.";
        }

        /// <summary>
        /// Swagger text of MyHouseholdController.
        /// </summary>
        public static class MyHousehold
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Household information in the Member Portal: every member sees the household of the own family; the Head of Household also sees the families of the household and their members.";

            /// <summary>Summary of GetMyHousehold.</summary>
            public const string GetMyHouseholdSummary = "Get my household";

            /// <summary>Description of GetMyHousehold.</summary>
            public const string GetMyHouseholdDescription = "Returns the household of the signed-in member's family (code, name, Head of Household, address, status, counts and whether the caller is its head), or no data when the family is in no household.";

            /// <summary>Summary of GetMyHouseholdFamilies.</summary>
            public const string GetMyHouseholdFamiliesSummary = "Get the families of my household";

            /// <summary>Description of GetMyHouseholdFamilies.</summary>
            public const string GetMyHouseholdFamiliesDescription = "Returns the current families of the household and their members (name, relationship, head flags, status) for the Head of Household only; read only.";
        }

        /// <summary>
        /// Swagger text of FamilyMemberRequestController.
        /// </summary>
        public static class FamilyMemberRequest
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Requests of the Head of Family in the Member Portal for a new member of the family; the parish approves or rejects them on New Registrations, and an approved person becomes a member of that family.";

            /// <summary>Summary of GetMyFamilyMemberRequests.</summary>
            public const string GetMyFamilyMemberRequestsSummary = "Get my family member requests";

            /// <summary>Description of GetMyFamilyMemberRequests.</summary>
            public const string GetMyFamilyMemberRequestsDescription = "Returns the requests of the signed-in Head of Family for new family members (person, relationship, status, dates, rejection reason and the member id given on approval), newest first; another member is refused.";

            /// <summary>Summary of GetFamilyMemberRequestOptions.</summary>
            public const string GetFamilyMemberRequestOptionsSummary = "Get the family member request lists";

            /// <summary>Description of GetFamilyMemberRequestOptions.</summary>
            public const string GetFamilyMemberRequestOptionsDescription = "Returns the active prefixes, ethnicities, blood groups and relationship types of the Add Family Member dialog.";

            /// <summary>Summary of AddMyFamilyMemberRequest.</summary>
            public const string AddMyFamilyMemberRequestSummary = "Request a new family member";

            /// <summary>Description of AddMyFamilyMemberRequest.</summary>
            public const string AddMyFamilyMemberRequestDescription = "Sends a request of the signed-in Head of Family for a new member of the family to the parish's New Registrations page (source Application, the family fixed); approved, the person becomes a member of the family.";
        }

        /// <summary>
        /// Swagger text of SacramentRequestController.
        /// </summary>
        public static class SacramentRequest
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The correction requests about register entries: sent from a register list by a user with read access, approved or rejected on Certificate Approvals.";

            /// <summary>Summary of GetSacramentRequests.</summary>
            public const string GetSacramentRequestsSummary = "Get the register requests";

            /// <summary>Description of GetSacramentRequests.</summary>
            public const string GetSacramentRequestsDescription = "Returns one page of the register requests of the parish (filters register and status; search by the prefix of the entry code or of the requester name; the newest first).";

            /// <summary>Summary of ApproveSacramentRequest.</summary>
            public const string ApproveSacramentRequestSummary = "Approve a register request";

            /// <summary>Description of ApproveSacramentRequest.</summary>
            public const string ApproveSacramentRequestDescription = "Approves an open request of the parish with an optional note; the requester gets a notification.";

            /// <summary>Summary of RejectSacramentRequest.</summary>
            public const string RejectSacramentRequestSummary = "Reject a register request";

            /// <summary>Description of RejectSacramentRequest.</summary>
            public const string RejectSacramentRequestDescription = "Rejects an open request of the parish with a reason; the requester gets a notification.";

            /// <summary>Summary of RequestBaptismEntry.</summary>
            public const string RequestBaptismEntrySummary = "Request a baptism certificate or correction";

            /// <summary>Description of RequestBaptismEntry.</summary>
            public const string RequestBaptismEntryDescription = "Asks for a certificate or a correction of a baptism entry of the parish (a parishioner: an entry of the own family; Read Only is enough); one open request per entry; the parish pastor gets a notification.";

            /// <summary>Summary of RequestEucharistEntry.</summary>
            public const string RequestEucharistEntrySummary = "Request a holy eucharist certificate or correction";

            /// <summary>Description of RequestEucharistEntry.</summary>
            public const string RequestEucharistEntryDescription = "Asks for a certificate or a correction of a holy eucharist entry of the parish (a parishioner: an entry of the own family; Read Only is enough); one open request per entry; the parish pastor gets a notification.";

            /// <summary>Summary of RequestConfirmationEntry.</summary>
            public const string RequestConfirmationEntrySummary = "Request a confirmation certificate or correction";

            /// <summary>Description of RequestConfirmationEntry.</summary>
            public const string RequestConfirmationEntryDescription = "Asks for a certificate or a correction of a confirmation entry of the parish (a parishioner: an entry of the own family; Read Only is enough); one open request per entry; the parish pastor gets a notification.";

            /// <summary>Summary of RequestMatrimonyEntry.</summary>
            public const string RequestMatrimonyEntrySummary = "Request a matrimony certificate or correction";

            /// <summary>Description of RequestMatrimonyEntry.</summary>
            public const string RequestMatrimonyEntryDescription = "Asks for a certificate or a correction of a matrimony entry of the parish (a parishioner: an entry of the own family; Read Only is enough); one open request per entry; the parish pastor gets a notification.";

            /// <summary>Summary of RequestFuneralEntry.</summary>
            public const string RequestFuneralEntrySummary = "Request a funeral certificate or correction";

            /// <summary>Description of RequestFuneralEntry.</summary>
            public const string RequestFuneralEntryDescription = "Asks for a certificate or a correction of a funeral entry of the parish (a parishioner: an entry of the own family; Read Only is enough); one open request per entry; the parish pastor gets a notification.";
        }

        /// <summary>
        /// Swagger text of MySacramentRequestController.
        /// </summary>
        public static class MySacramentRequest
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in user's own register requests: the decision, the note and, for an approved request, the corrected entry.";

            /// <summary>Summary of GetMySacramentRequests.</summary>
            public const string GetMySacramentRequestsSummary = "Get my register requests";

            /// <summary>Description of GetMySacramentRequests.</summary>
            public const string GetMySacramentRequestsDescription = "Returns one page of the signed-in user's own register requests in the parish (filters register and status; search by the prefix of the entry code; the newest first) with the decision and, for an approved request, the entry's current date, place, minister, book, page, entry number and notations. No menu right is needed: the rows are the caller's own.";
        }

        /// <summary>
        /// Swagger text of PublicRegistrationController.
        /// </summary>
        public static class PublicRegistration
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The public online registration of a parish (no sign-in, rate limited): the page of a registration key and the family and member submissions.";

            /// <summary>Summary of GetRegistrationForm.</summary>
            public const string GetRegistrationFormSummary = "Get the public registration page";

            /// <summary>Description of GetRegistrationForm.</summary>
            public const string GetRegistrationFormDescription = "Returns the parish card (name, address, pastor name, whether registration is open) and the lists of the registration forms for a registration key, including the parish's study levels, programs (with their study level) and occupations for the member form.";

            /// <summary>Summary of RegisterFamily.</summary>
            public const string RegisterFamilySummary = "Register a family";

            /// <summary>Description of RegisterFamily.</summary>
            public const string RegisterFamilyDescription = "Sends a family with its members to the parish of the registration key; nothing of it can be read back; the pastor gets a notification.";

            /// <summary>Summary of RegisterMember.</summary>
            public const string RegisterMemberSummary = "Register a member";

            /// <summary>Description of RegisterMember.</summary>
            public const string RegisterMemberDescription = "Sends one person who wants to join the parish of the registration key, with the person's own address and the optional study level, program, occupation and annual income; the pastor gets a notification.";
        }

        /// <summary>
        /// Swagger text of RegistrationController.
        /// </summary>
        public static class Registration
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The online registrations of the parish on New Registrations: list, view, approve (the family or member is created), reject, the link and its switch, and the family picker.";

            /// <summary>Summary of GetRegistrations.</summary>
            public const string GetRegistrationsSummary = "Get the registrations";

            /// <summary>Description of GetRegistrations.</summary>
            public const string GetRegistrationsDescription = "Returns one page of the online registrations of the parish (filters type and status; search by the prefix of the name or e-mail; the newest first or by name).";

            /// <summary>Summary of GetRegistration.</summary>
            public const string GetRegistrationSummary = "Get one registration";

            /// <summary>Description of GetRegistration.</summary>
            public const string GetRegistrationDescription = "Returns one registration of the parish with its address and its people (a member's study level, program, occupation and annual income included).";

            /// <summary>Summary of GetRegistrationLink.</summary>
            public const string GetRegistrationLinkSummary = "Get the registration link";

            /// <summary>Description of GetRegistrationLink.</summary>
            public const string GetRegistrationLinkDescription = "Returns the registration key of the parish (created when missing) and whether registration is open.";

            /// <summary>Summary of SearchRegistrationFamilies.</summary>
            public const string SearchRegistrationFamiliesSummary = "Search the families for a member registration";

            /// <summary>Description of SearchRegistrationFamilies.</summary>
            public const string SearchRegistrationFamiliesDescription = "Returns one page of the families of the parish by the prefix of the name or code, for the family a registered member joins.";

            /// <summary>Summary of ApproveRegistration.</summary>
            public const string ApproveRegistrationSummary = "Approve a registration";

            /// <summary>Description of ApproveRegistration.</summary>
            public const string ApproveRegistrationDescription = "Approves a waiting registration: a family registration becomes a family with its members, a member registration a member of the chosen family or, when no family is given, the head of a one-person family named after the member; no sign-in account is created.";

            /// <summary>Summary of RejectRegistration.</summary>
            public const string RejectRegistrationSummary = "Reject a registration";

            /// <summary>Description of RejectRegistration.</summary>
            public const string RejectRegistrationDescription = "Rejects a waiting registration with a reason.";

            /// <summary>Summary of SetRegistrationLink.</summary>
            public const string SetRegistrationLinkSummary = "Turn the registration link on or off";

            /// <summary>Description of SetRegistrationLink.</summary>
            public const string SetRegistrationLinkDescription = "Turns the public registration link of the parish on or off; the registration key stays the same.";
        }

        /// <summary>
        /// Swagger text of the ministry controllers (CouncilController, AssociationController, CommunityController share the actions of MinistryControllerBase).
        /// </summary>
        public static class Ministry
        {
            /// <summary>Text shown under CouncilController on the Swagger and Scalar pages.</summary>
            public const string CouncilDescription = "The councils of the parish and their members (menu Council).";

            /// <summary>Text shown under AssociationController on the Swagger and Scalar pages.</summary>
            public const string AssociationDescription = "The associations of the parish and their members (menu Associations).";

            /// <summary>Text shown under CommunityController on the Swagger and Scalar pages.</summary>
            public const string CommunityDescription = "The communities of the parish and their members (menu Communities).";

            /// <summary>Summary of GetMinistries.</summary>
            public const string GetMinistriesSummary = "Get the ministries";

            /// <summary>Description of GetMinistries.</summary>
            public const string GetMinistriesDescription = "Returns one page of the ministries of the controller's kind of the parish (search by the prefix of the name; sort name, establishedOn, status) with the active directors and member count.";

            /// <summary>Summary of GetMinistry.</summary>
            public const string GetMinistrySummary = "Get one ministry";

            /// <summary>Description of GetMinistry.</summary>
            public const string GetMinistryDescription = "Returns one ministry of the controller's kind of the parish with its active member count.";

            /// <summary>Summary of GetMinistryOptions.</summary>
            public const string GetMinistryOptionsSummary = "Get the member dialog lists";

            /// <summary>Description of GetMinistryOptions.</summary>
            public const string GetMinistryOptionsDescription = "Returns the management roles and the member types of the member dialog.";

            /// <summary>Summary of SaveMinistry.</summary>
            public const string SaveMinistrySummary = "Add a ministry";

            /// <summary>Description of SaveMinistry.</summary>
            public const string SaveMinistryDescription = "Adds a ministry of the controller's kind to the parish; the name is unique for the kind in the parish.";

            /// <summary>Summary of UpdateMinistry.</summary>
            public const string UpdateMinistrySummary = "Update a ministry";

            /// <summary>Description of UpdateMinistry.</summary>
            public const string UpdateMinistryDescription = "Updates a ministry of the controller's kind of the parish; an inactive ministry keeps its members read only.";

            /// <summary>Summary of DeleteMinistry.</summary>
            public const string DeleteMinistrySummary = "Delete a ministry";

            /// <summary>Description of DeleteMinistry.</summary>
            public const string DeleteMinistryDescription = "Deletes (soft delete) a ministry of the controller's kind of the parish with its members.";

            /// <summary>Summary of GetMinistryMembers.</summary>
            public const string GetMinistryMembersSummary = "Get the members of a ministry";

            /// <summary>Description of GetMinistryMembers.</summary>
            public const string GetMinistryMembersDescription = "Returns the members of one ministry of the parish, the active first, by role and name.";

            /// <summary>Summary of GetMinistryMember.</summary>
            public const string GetMinistryMemberSummary = "Get one member of a ministry";

            /// <summary>Description of GetMinistryMember.</summary>
            public const string GetMinistryMemberDescription = "Returns one member row of a ministry of the parish.";

            /// <summary>Summary of SearchMinistryPeople.</summary>
            public const string SearchMinistryPeopleSummary = "Search the people for a ministry member";

            /// <summary>Description of SearchMinistryPeople.</summary>
            public const string SearchMinistryPeopleDescription = "Returns one page of the members or religious people of the parish, or the pastors of its diocese, by the prefix of the last or first name.";

            /// <summary>Summary of SaveMinistryMember.</summary>
            public const string SaveMinistryMemberSummary = "Add a member to a ministry";

            /// <summary>Description of SaveMinistryMember.</summary>
            public const string SaveMinistryMemberDescription = "Adds a member with a role, the date of joining and the status to an active ministry of the parish.";

            /// <summary>Summary of UpdateMinistryMember.</summary>
            public const string UpdateMinistryMemberSummary = "Update a member of a ministry";

            /// <summary>Description of UpdateMinistryMember.</summary>
            public const string UpdateMinistryMemberDescription = "Updates a member of an active ministry of the parish (the exit date with the Exit status only).";

            /// <summary>Summary of DeleteMinistryMember.</summary>
            public const string DeleteMinistryMemberSummary = "Remove a member of a ministry";

            /// <summary>Description of DeleteMinistryMember.</summary>
            public const string DeleteMinistryMemberDescription = "Removes (soft delete) a member of an active ministry of the parish.";
        }

        /// <summary>
        /// Swagger text of ParishProgramController.
        /// </summary>
        public static class ParishProgram
        {
            /// <summary>Text shown under ParishProgramController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The programs of the parish (menu Programs).";

            /// <summary>Summary of GetPrograms.</summary>
            public const string GetProgramsSummary = "Get the programs";

            /// <summary>Description of GetPrograms.</summary>
            public const string GetProgramsDescription = "Returns one page of the programs of the parish (search by the prefix of the name; sort name, establishedOn, status).";

            /// <summary>Summary of GetProgram.</summary>
            public const string GetProgramSummary = "Get one program";

            /// <summary>Description of GetProgram.</summary>
            public const string GetProgramDescription = "Returns one program of the parish.";

            /// <summary>Summary of SaveProgram.</summary>
            public const string SaveProgramSummary = "Add a program";

            /// <summary>Description of SaveProgram.</summary>
            public const string SaveProgramDescription = "Adds a program to the parish; the name is unique in the parish.";

            /// <summary>Summary of UpdateProgram.</summary>
            public const string UpdateProgramSummary = "Update a program";

            /// <summary>Description of UpdateProgram.</summary>
            public const string UpdateProgramDescription = "Updates a program of the parish (status Pending, In Progress or Completed).";

            /// <summary>Summary of DeleteProgram.</summary>
            public const string DeleteProgramSummary = "Delete a program";

            /// <summary>Description of DeleteProgram.</summary>
            public const string DeleteProgramDescription = "Deletes (soft delete) a program of the parish.";
        }

        /// <summary>
        /// Swagger text of the activity controllers (ActivityController and the parent controllers share the actions of ActivityControllerBase).
        /// </summary>
        public static class Activity
        {
            /// <summary>Text shown under ActivityController on the Swagger and Scalar pages.</summary>
            public const string ChurchDescription = "The church activities of the parish (menu Activities).";

            /// <summary>Text shown under CouncilActivityController on the Swagger and Scalar pages.</summary>
            public const string CouncilDescription = "The activities of the councils (the Council page's right).";

            /// <summary>Text shown under AssociationActivityController on the Swagger and Scalar pages.</summary>
            public const string AssociationDescription = "The activities of the associations (the Associations page's right).";

            /// <summary>Text shown under CommunityActivityController on the Swagger and Scalar pages.</summary>
            public const string CommunityDescription = "The activities of the communities (the Communities page's right).";

            /// <summary>Text shown under ProgramActivityController on the Swagger and Scalar pages.</summary>
            public const string ProgramDescription = "The activities of the programs (the Programs page's right).";

            /// <summary>Summary of GetActivities.</summary>
            public const string GetActivitiesSummary = "Get the activities";

            /// <summary>Description of GetActivities.</summary>
            public const string GetActivitiesDescription = "Returns one page of the activities of one parent of the controller's kind (the church: none), latest first (search by the prefix of the title; sort startsAt, title, status) with the organiser names.";

            /// <summary>Summary of GetActivity.</summary>
            public const string GetActivitySummary = "Get one activity";

            /// <summary>Description of GetActivity.</summary>
            public const string GetActivityDescription = "Returns one activity of the controller's kind of the parish with its organisers.";

            /// <summary>Summary of GetActivityOptions.</summary>
            public const string GetActivityOptionsSummary = "Get the activity form lists";

            /// <summary>Description of GetActivityOptions.</summary>
            public const string GetActivityOptionsDescription = "Returns the parent (name, establishment date, status) and the Headed By choices: ministries for the church and programs, active members for a ministry, members of its families for a base community.";

            /// <summary>Summary of SaveActivity.</summary>
            public const string SaveActivitySummary = "Add an activity";

            /// <summary>Description of SaveActivity.</summary>
            public const string SaveActivityDescription = "Adds an activity to a parent of the controller's kind; the parent must be active, the start not before its establishment date, the organisers its own, and the title free on the day.";

            /// <summary>Summary of UpdateActivity.</summary>
            public const string UpdateActivitySummary = "Update an activity";

            /// <summary>Description of UpdateActivity.</summary>
            public const string UpdateActivityDescription = "Updates an activity of the controller's kind of the parish; the organisers are replaced.";

            /// <summary>Summary of DeleteActivity.</summary>
            public const string DeleteActivitySummary = "Delete an activity";

            /// <summary>Description of DeleteActivity.</summary>
            public const string DeleteActivityDescription = "Deletes (soft delete) an activity of the controller's kind of the parish; refused while its parent is inactive.";
        }

        /// <summary>
        /// Swagger text of the meeting controllers (CouncilMeetingController, AssociationMeetingController and CommunityMeetingController share the actions of
        /// MeetingControllerBase).
        /// </summary>
        public static class Meeting
        {
            /// <summary>Text shown under CouncilMeetingController on the Swagger and Scalar pages.</summary>
            public const string CouncilDescription = "The minutes of meeting of the councils (the Council page's right).";

            /// <summary>Text shown under AssociationMeetingController on the Swagger and Scalar pages.</summary>
            public const string AssociationDescription = "The minutes of meeting of the associations (the Associations page's right).";

            /// <summary>Text shown under CommunityMeetingController on the Swagger and Scalar pages.</summary>
            public const string CommunityDescription = "The minutes of meeting of the communities (the Communities page's right).";

            /// <summary>Summary of GetMeetings.</summary>
            public const string GetMeetingsSummary = "Get the meetings";

            /// <summary>Description of GetMeetings.</summary>
            public const string GetMeetingsDescription = "Returns one page of the meetings of one ministry of the controller's kind, latest first (search by the prefix of the name; sort startsAt, name) with the action item and attachment counts.";

            /// <summary>Summary of GetMeeting.</summary>
            public const string GetMeetingSummary = "Get one meeting";

            /// <summary>Description of GetMeeting.</summary>
            public const string GetMeetingDescription = "Returns one meeting of the controller's kind of the parish with the ministry, the action items (with the responsible names) and the attachments (name and size).";

            /// <summary>Summary of GetMeetingOptions.</summary>
            public const string GetMeetingOptionsSummary = "Get the meeting form lists";

            /// <summary>Description of GetMeetingOptions.</summary>
            public const string GetMeetingOptionsDescription = "Returns the ministry (name, establishment date, status) and the responsible person choices (its active members, with their roles).";

            /// <summary>Summary of GetMeetingAttachment.</summary>
            public const string GetMeetingAttachmentSummary = "Get a meeting attachment";

            /// <summary>Description of GetMeetingAttachment.</summary>
            public const string GetMeetingAttachmentDescription = "Returns one PDF attachment of a meeting of the controller's kind of the parish as a file.";

            /// <summary>Summary of SaveMeeting.</summary>
            public const string SaveMeetingSummary = "Add a meeting";

            /// <summary>Description of SaveMeeting.</summary>
            public const string SaveMeetingDescription = "Adds a meeting to a ministry of the controller's kind; the ministry must be active, the start not before its establishment date, the responsible persons its active members, and the name free in the ministry.";

            /// <summary>Summary of SaveMeetingAttachment.</summary>
            public const string SaveMeetingAttachmentSummary = "Upload a meeting attachment";

            /// <summary>Description of SaveMeetingAttachment.</summary>
            public const string SaveMeetingAttachmentDescription = "Uploads one PDF file (at most 3 MB) to a meeting; a meeting keeps at most 5 files, stored outside any public folder under a server-chosen name.";

            /// <summary>Summary of UpdateMeeting.</summary>
            public const string UpdateMeetingSummary = "Update a meeting";

            /// <summary>Description of UpdateMeeting.</summary>
            public const string UpdateMeetingDescription = "Updates a meeting of the controller's kind of the parish; the action items are replaced.";

            /// <summary>Summary of DeleteMeeting.</summary>
            public const string DeleteMeetingSummary = "Delete a meeting";

            /// <summary>Description of DeleteMeeting.</summary>
            public const string DeleteMeetingDescription = "Deletes (soft delete) a meeting of the controller's kind of the parish; refused while its ministry is inactive.";

            /// <summary>Summary of DeleteMeetingAttachment.</summary>
            public const string DeleteMeetingAttachmentSummary = "Remove a meeting attachment";

            /// <summary>Description of DeleteMeetingAttachment.</summary>
            public const string DeleteMeetingAttachmentDescription = "Removes one attachment of a meeting and its file; refused while the ministry is inactive.";
        }

        /// <summary>
        /// Swagger text of MyMinistryController (the Groups page).
        /// </summary>
        public static class MyMinistry
        {
            /// <summary>Text shown under MyMinistryController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in user's councils, associations and communities (menu Groups): read by their members, edited by their active office bearers.";

            /// <summary>Summary of GetMyMinistries.</summary>
            public const string GetMyMinistriesSummary = "Get my ministries";

            /// <summary>Description of GetMyMinistries.</summary>
            public const string GetMyMinistriesDescription = "Returns the councils, associations and communities of the parish in which the signed-in user holds an active member row, with the user's roles and the member, activity and meeting counts.";

            /// <summary>Summary of GetMyMinistry.</summary>
            public const string GetMyMinistrySummary = "Get one of my ministries";

            /// <summary>Description of GetMyMinistry.</summary>
            public const string GetMyMinistryDescription = "Returns one of the signed-in user's ministries with its member rows; 404 when the user is not an active member of it.";

            /// <summary>Summary of GetMyMinistryActivities.</summary>
            public const string GetMyMinistryActivitiesSummary = "Get the activities of one of my ministries";

            /// <summary>Description of GetMyMinistryActivities.</summary>
            public const string GetMyMinistryActivitiesDescription = "Returns one page of the activities of one of the signed-in user's ministries (search by the prefix of the title; sort startsAt, title) with the organisers, the sponsor and the expenses; an empty page when the user is not an active member.";

            /// <summary>Summary of GetMyMinistryMeetings.</summary>
            public const string GetMyMinistryMeetingsSummary = "Get the meetings of one of my ministries";

            /// <summary>Description of GetMyMinistryMeetings.</summary>
            public const string GetMyMinistryMeetingsDescription = "Returns one page of the meetings of one of the signed-in user's ministries (search by the prefix of the name; sort startsAt, name); an empty page when the user is not an active member.";

            /// <summary>Summary of GetMyMinistryMeeting.</summary>
            public const string GetMyMinistryMeetingSummary = "Get one meeting of one of my ministries";

            /// <summary>Description of GetMyMinistryMeeting.</summary>
            public const string GetMyMinistryMeetingDescription = "Returns one meeting of one of the signed-in user's ministries with its action items and attachments; 404 otherwise.";

            /// <summary>Summary of GetMyMinistryAttachment.</summary>
            public const string GetMyMinistryAttachmentSummary = "Get a meeting attachment of one of my ministries";

            /// <summary>Description of GetMyMinistryAttachment.</summary>
            public const string GetMyMinistryAttachmentDescription = "Returns one PDF attachment of a meeting of one of the signed-in user's ministries as a file; 404 otherwise.";

            /// <summary>Summary of GetMyMinistryForEdit.</summary>
            public const string GetMyMinistryForEditSummary = "Get one of my ministries for editing";

            /// <summary>Description of GetMyMinistryForEdit.</summary>
            public const string GetMyMinistryForEditDescription = "Returns the edit form of one of the signed-in user's ministries (the same shape as GetMinistry of its kind); 403 unless the user is an active office bearer of it.";

            /// <summary>Summary of GetMyMinistryOptions.</summary>
            public const string GetMyMinistryOptionsSummary = "Get the member dialog lists of Groups";

            /// <summary>Description of GetMyMinistryOptions.</summary>
            public const string GetMyMinistryOptionsDescription = "Returns the management roles and the member types of the member dialog opened from Groups.";

            /// <summary>Summary of GetMyMinistryMembers.</summary>
            public const string GetMyMinistryMembersSummary = "Get the members of one of my ministries";

            /// <summary>Description of GetMyMinistryMembers.</summary>
            public const string GetMyMinistryMembersDescription = "Returns the members of one of the signed-in user's ministries for editing, the active first; 403 unless the user is an active office bearer of it.";

            /// <summary>Summary of GetMyMinistryMember.</summary>
            public const string GetMyMinistryMemberSummary = "Get one member of one of my ministries";

            /// <summary>Description of GetMyMinistryMember.</summary>
            public const string GetMyMinistryMemberDescription = "Returns one member row of one of the signed-in user's ministries for the edit dialog; 403 unless the user is an active office bearer of its ministry.";

            /// <summary>Summary of SearchMyMinistryPeople.</summary>
            public const string SearchMyMinistryPeopleSummary = "Search the people for a member of one of my ministries";

            /// <summary>Description of SearchMyMinistryPeople.</summary>
            public const string SearchMyMinistryPeopleDescription = "Returns one page of the people of one member type the parish may add to one of the signed-in user's ministries; 403 unless the user is an active office bearer of it.";

            /// <summary>Summary of UpdateMyMinistry.</summary>
            public const string UpdateMyMinistrySummary = "Update one of my ministries";

            /// <summary>Description of UpdateMyMinistry.</summary>
            public const string UpdateMyMinistryDescription = "Updates one of the signed-in user's ministries with the rules of its kind; 403 unless the user is an active office bearer of it (Read Only on Groups is enough).";

            /// <summary>Summary of SaveMyMinistryMember.</summary>
            public const string SaveMyMinistryMemberSummary = "Add a member to one of my ministries";

            /// <summary>Description of SaveMyMinistryMember.</summary>
            public const string SaveMyMinistryMemberDescription = "Adds a member to one of the signed-in user's ministries with the rules of its kind and answers the new identifier; 403 unless the user is an active office bearer of it (Read Only on Groups is enough).";

            /// <summary>Summary of UpdateMyMinistryMember.</summary>
            public const string UpdateMyMinistryMemberSummary = "Update a member of one of my ministries";

            /// <summary>Description of UpdateMyMinistryMember.</summary>
            public const string UpdateMyMinistryMemberDescription = "Updates a member row of one of the signed-in user's ministries with the rules of its kind; 403 unless the user is an active office bearer of its ministry (Read Only on Groups is enough).";

            /// <summary>Summary of DeleteMyMinistryMember.</summary>
            public const string DeleteMyMinistryMemberSummary = "Remove a member of one of my ministries";

            /// <summary>Description of DeleteMyMinistryMember.</summary>
            public const string DeleteMyMinistryMemberDescription = "Removes a member row of one of the signed-in user's ministries; 403 unless the user is an active office bearer of its ministry (Read Only on Groups is enough).";
        }

        /// <summary>
        /// Swagger text of DailyReadingController.
        /// </summary>
        public static class DailyReading
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The parish's daily readings (menu Daily Reading).";

            /// <summary>Summary of GetDailyReadings.</summary>
            public const string GetDailyReadingsSummary = "Get the daily readings";

            /// <summary>Description of GetDailyReadings.</summary>
            public const string GetDailyReadingsDescription = "Returns one page of the daily readings of the parish, latest first (search by the prefix of the title or the book; sort readingDate, title, bookName).";

            /// <summary>Summary of GetDailyReading.</summary>
            public const string GetDailyReadingSummary = "Get one daily reading";

            /// <summary>Description of GetDailyReading.</summary>
            public const string GetDailyReadingDescription = "Returns one daily reading of the parish with its content.";

            /// <summary>Summary of SaveDailyReading.</summary>
            public const string SaveDailyReadingSummary = "Add a daily reading";

            /// <summary>Description of SaveDailyReading.</summary>
            public const string SaveDailyReadingDescription = "Adds a daily reading; the title must be free in the parish.";

            /// <summary>Summary of UpdateDailyReading.</summary>
            public const string UpdateDailyReadingSummary = "Update a daily reading";

            /// <summary>Description of UpdateDailyReading.</summary>
            public const string UpdateDailyReadingDescription = "Updates a daily reading of the parish; the title must be free in the parish.";

            /// <summary>Summary of DeleteDailyReading.</summary>
            public const string DeleteDailyReadingSummary = "Delete a daily reading";

            /// <summary>Description of DeleteDailyReading.</summary>
            public const string DeleteDailyReadingDescription = "Deletes (soft delete) a daily reading of the parish.";
        }

        /// <summary>
        /// Swagger text of SongController.
        /// </summary>
        public static class Song
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The song library of the parish: songs with a category, a link and lyrics (menu Song Library).";

            /// <summary>Summary of GetSongs.</summary>
            public const string GetSongsSummary = "Get the songs";

            /// <summary>Description of GetSongs.</summary>
            public const string GetSongsDescription = "Returns one page of the songs of the parish (search by the prefix of the title; sort title, category; an optional category filter).";

            /// <summary>Summary of GetSong.</summary>
            public const string GetSongSummary = "Get one song";

            /// <summary>Description of GetSong.</summary>
            public const string GetSongDescription = "Returns one song of the parish with its category and lyrics.";

            /// <summary>Summary of GetSongOptions.</summary>
            public const string GetSongOptionsSummary = "Get the song categories";

            /// <summary>Description of GetSongOptions.</summary>
            public const string GetSongOptionsDescription = "Returns the song categories of the parish (the Data Acquisition list).";

            /// <summary>Summary of SaveSong.</summary>
            public const string SaveSongSummary = "Add a song";

            /// <summary>Description of SaveSong.</summary>
            public const string SaveSongDescription = "Adds a song; the category must be of the parish, the name free in the parish, the link an http or https address.";

            /// <summary>Summary of SaveSongCategory.</summary>
            public const string SaveSongCategorySummary = "Add a song category";

            /// <summary>Description of SaveSongCategory.</summary>
            public const string SaveSongCategoryDescription = "Adds a song category to the parish (the inline add of the song form); the name must be free in the parish.";

            /// <summary>Summary of UpdateSong.</summary>
            public const string UpdateSongSummary = "Update a song";

            /// <summary>Description of UpdateSong.</summary>
            public const string UpdateSongDescription = "Updates a song of the parish.";

            /// <summary>Summary of DeleteSong.</summary>
            public const string DeleteSongSummary = "Delete a song";

            /// <summary>Description of DeleteSong.</summary>
            public const string DeleteSongDescription = "Deletes (soft delete) a song of the parish.";
        }

        /// <summary>
        /// Swagger text of MassScheduleController.
        /// </summary>
        public static class MassSchedule
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The mass schedule of the parish and its mission parishes, with the places (menu Mass Schedule).";

            /// <summary>Summary of GetMassChurches.</summary>
            public const string GetMassChurchesSummary = "Get the churches of the mass schedule";

            /// <summary>Description of GetMassChurches.</summary>
            public const string GetMassChurchesDescription = "Returns the signed-in parish and its live mission parishes with their schedule counts.";

            /// <summary>Summary of GetMassSchedule.</summary>
            public const string GetMassScheduleSummary = "Get the mass schedule of a church";

            /// <summary>Description of GetMassSchedule.</summary>
            public const string GetMassScheduleDescription = "Returns one row per time of the live schedules of the parish or one of its mission parishes: the type, the days, the date, the description, the time, the place, the language and the note.";

            /// <summary>Summary of GetMassScheduleEntry.</summary>
            public const string GetMassScheduleEntrySummary = "Get one mass schedule";

            /// <summary>Description of GetMassScheduleEntry.</summary>
            public const string GetMassScheduleEntryDescription = "Returns one schedule with its days and times.";

            /// <summary>Summary of GetMassScheduleOptions.</summary>
            public const string GetMassScheduleOptionsSummary = "Get the mass schedule form lists";

            /// <summary>Description of GetMassScheduleOptions.</summary>
            public const string GetMassScheduleOptionsDescription = "Returns the schedule types, the days, the places of the parish and the active languages.";

            /// <summary>Summary of GetMassPlaces.</summary>
            public const string GetMassPlacesSummary = "Get the places";

            /// <summary>Description of GetMassPlaces.</summary>
            public const string GetMassPlacesDescription = "Returns the places of the parish with whether a schedule uses them.";

            /// <summary>Summary of SaveMassSchedule.</summary>
            public const string SaveMassScheduleSummary = "Add a mass schedule";

            /// <summary>Description of SaveMassSchedule.</summary>
            public const string SaveMassScheduleDescription = "Adds a schedule to the parish or one of its mission parishes: one daily schedule per church, a day used by one weekly or monthly schedule of its type, one feast or special service per date; at least one time.";

            /// <summary>Summary of SaveMassPlace.</summary>
            public const string SaveMassPlaceSummary = "Add or rename a place";

            /// <summary>Description of SaveMassPlace.</summary>
            public const string SaveMassPlaceDescription = "Adds a place (id 0) or renames one; the name must be free in the parish.";

            /// <summary>Summary of UpdateMassSchedule.</summary>
            public const string UpdateMassScheduleSummary = "Update a mass schedule";

            /// <summary>Description of UpdateMassSchedule.</summary>
            public const string UpdateMassScheduleDescription = "Updates a schedule; the church and the type are the row's, the days and times are replaced.";

            /// <summary>Summary of DeleteMassSchedule.</summary>
            public const string DeleteMassScheduleSummary = "Delete a mass schedule";

            /// <summary>Description of DeleteMassSchedule.</summary>
            public const string DeleteMassScheduleDescription = "Deletes (soft delete) a schedule of the parish or one of its mission parishes.";

            /// <summary>Summary of DeleteMassPlace.</summary>
            public const string DeleteMassPlaceSummary = "Delete a place";

            /// <summary>Description of DeleteMassPlace.</summary>
            public const string DeleteMassPlaceDescription = "Deletes (soft delete) a place; refused while a schedule uses it.";
        }

        /// <summary>
        /// Swagger text of MassRequestController.
        /// </summary>
        public static class MassRequest
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The mass requests of the parish: staff ask for a family, member or visitor and approve or reject; a parishioner (role 10) asks for a mass and sees only the own requests (menu Mass Requests).";

            /// <summary>Summary of GetMassRequests.</summary>
            public const string GetMassRequestsSummary = "Get the mass requests";

            /// <summary>Description of GetMassRequests.</summary>
            public const string GetMassRequestsDescription = "Returns one page of the mass requests of the parish (a parishioner of role 10: the own requests), filtered by status, church and request date, searched and sorted on the server.";

            /// <summary>Summary of GetMassRequest.</summary>
            public const string GetMassRequestSummary = "Get a mass request";

            /// <summary>Description of GetMassRequest.</summary>
            public const string GetMassRequestDescription = "Returns one mass request of the parish (a parishioner of role 10: an own request only).";

            /// <summary>Summary of GetMassRequestOptions.</summary>
            public const string GetMassRequestOptionsSummary = "Get the mass request form lists";

            /// <summary>Description of GetMassRequestOptions.</summary>
            public const string GetMassRequestOptionsDescription = "Returns the parish and its mission parishes, whether the caller has the member view, and the caller's own member for role 10.";

            /// <summary>Summary of SearchMassRequestMembers.</summary>
            public const string SearchMassRequestMembersSummary = "Search the members for a mass request";

            /// <summary>Description of SearchMassRequestMembers.</summary>
            public const string SearchMassRequestMembersDescription = "Returns one page of the live members of the parish by a prefix of the last name, member code or family name; refused to role 10.";

            /// <summary>Summary of SaveMassRequest.</summary>
            public const string SaveMassRequestSummary = "Add a mass request";

            /// <summary>Description of SaveMassRequest.</summary>
            public const string SaveMassRequestDescription = "Adds a mass request for a family, member or visitor; a parishioner of role 10 always asks for the own member.";

            /// <summary>Summary of UpdateMassRequest.</summary>
            public const string UpdateMassRequestSummary = "Update a mass request";

            /// <summary>Description of UpdateMassRequest.</summary>
            public const string UpdateMassRequestDescription = "Updates a mass request while it is Requested (a parishioner of role 10: an own request only).";

            /// <summary>Summary of DeleteMassRequest.</summary>
            public const string DeleteMassRequestSummary = "Delete a mass request";

            /// <summary>Description of DeleteMassRequest.</summary>
            public const string DeleteMassRequestDescription = "Deletes (soft delete) a mass request while it is Requested (a parishioner of role 10: an own request only).";

            /// <summary>Summary of ApproveMassRequest.</summary>
            public const string ApproveMassRequestSummary = "Approve a mass request";

            /// <summary>Description of ApproveMassRequest.</summary>
            public const string ApproveMassRequestDescription = "Approves a Requested mass request with the amount recorded and sends the decision mail; staff only.";

            /// <summary>Summary of RejectMassRequest.</summary>
            public const string RejectMassRequestSummary = "Reject a mass request";

            /// <summary>Description of RejectMassRequest.</summary>
            public const string RejectMassRequestDescription = "Rejects a Requested mass request with the reason and sends the decision mail; staff only.";
        }

        /// <summary>
        /// Swagger text of MassRequestReportController.
        /// </summary>
        public static class MassRequestReport
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The mass request report of the parish: list, print and Excel export (menu Mass Requests under the reports).";

            /// <summary>Summary of GetMassRequestReport.</summary>
            public const string GetMassRequestReportSummary = "Get the mass request report";

            /// <summary>Description of GetMassRequestReport.</summary>
            public const string GetMassRequestReportDescription = "Returns one page of the mass requests of the parish by request date, status and church.";

            /// <summary>Summary of PrintMassRequestReport.</summary>
            public const string PrintMassRequestReportSummary = "Print the mass request report";

            /// <summary>Description of PrintMassRequestReport.</summary>
            public const string PrintMassRequestReportDescription = "Returns every row of the mass request report with the parish letterhead for printing.";

            /// <summary>Summary of ExportMassRequestReport.</summary>
            public const string ExportMassRequestReportSummary = "Export the mass request report";

            /// <summary>Description of ExportMassRequestReport.</summary>
            public const string ExportMassRequestReportDescription = "Returns the mass request report as an Excel workbook.";
        }

        /// <summary>
        /// Swagger text of LiturgyCalendarController.
        /// </summary>
        public static class LiturgyCalendar
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The liturgy readings of the Acutis portal, read only; the Parish Calendar opens the readings of one day here (menu Parish Calendar).";

            /// <summary>Summary of GetLiturgyCalendar.</summary>
            public const string GetLiturgyCalendarSummary = "Get the liturgy calendar";

            /// <summary>Description of GetLiturgyCalendar.</summary>
            public const string GetLiturgyCalendarDescription = "Returns the readings (date, title, first reading, psalm, second reading, alleluia, gospel, day of special, notes) of a range of at most 62 days.";
        }

        /// <summary>
        /// Swagger text of ParishCalendarController.
        /// </summary>
        public static class ParishCalendar
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Parish Calendar (menu Parish Calendar): everything the parish has on a date, by category, and the calendar items added from the calendar.";

            /// <summary>Summary of GetParishCalendar.</summary>
            public const string GetParishCalendarSummary = "Get the parish calendar";

            /// <summary>Description of GetParishCalendar.</summary>
            public const string GetParishCalendarDescription = "Returns the entries of a range of at most 62 days: calendar items (one row per day of a recurring item), activities, meetings, worship services, rehearsals, mass times and readings, each with its category.";

            /// <summary>Summary of GetParishCalendarOptions.</summary>
            public const string GetParishCalendarOptionsSummary = "Get the calendar categories";

            /// <summary>Description of GetParishCalendarOptions.</summary>
            public const string GetParishCalendarOptionsDescription = "Returns the active categories of the Parish Calendar with their colour tones, in display order, and whether each is filled from the Activities page only.";

            /// <summary>Summary of GetCalendarItem.</summary>
            public const string GetCalendarItemSummary = "Get a calendar item";

            /// <summary>Description of GetCalendarItem.</summary>
            public const string GetCalendarItemDescription = "Returns one calendar item of the signed-in parish with all its details.";

            /// <summary>Summary of SaveCalendarItem.</summary>
            public const string SaveCalendarItemSummary = "Add a calendar item";

            /// <summary>Description of SaveCalendarItem.</summary>
            public const string SaveCalendarItemDescription = "Adds an item (category, title, times, recurrence, location, coordinator, audience, reminder, status); refused when another item uses the location at the same time, and for an activity category (activities are added on the Activities page).";

            /// <summary>Summary of UpdateCalendarItem.</summary>
            public const string UpdateCalendarItemSummary = "Update a calendar item";

            /// <summary>Description of UpdateCalendarItem.</summary>
            public const string UpdateCalendarItemDescription = "Updates a calendar item of the signed-in parish; refused when another item uses the location at the same time, and for an activity category.";

            /// <summary>Summary of DeleteCalendarItem.</summary>
            public const string DeleteCalendarItemSummary = "Delete a calendar item";

            /// <summary>Description of DeleteCalendarItem.</summary>
            public const string DeleteCalendarItemDescription = "Deletes (soft delete) a calendar item of the signed-in parish.";
        }

        /// <summary>
        /// Swagger text of WorshipServiceController.
        /// </summary>
        public static class WorshipService
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The worship services of the parish: add, edit, clone, delete and keep a service as a template (menu Worship Services).";

            /// <summary>Summary of GetWorshipServices.</summary>
            public const string GetWorshipServicesSummary = "Get the worship services";

            /// <summary>Description of GetWorshipServices.</summary>
            public const string GetWorshipServicesDescription = "Returns one page of the live services of the parish, latest first (search by the prefix of the title; sort serviceDate, title).";

            /// <summary>Summary of GetWorshipService.</summary>
            public const string GetWorshipServiceSummary = "Get one worship service";

            /// <summary>Description of GetWorshipService.</summary>
            public const string GetWorshipServiceDescription = "Returns one service of the parish with its schedule memo and template flag.";

            /// <summary>Summary of GetWorshipServiceOptions.</summary>
            public const string GetWorshipServiceOptionsSummary = "Get the default service times";

            /// <summary>Description of GetWorshipServiceOptions.</summary>
            public const string GetWorshipServiceOptionsDescription = "Returns the worship settings of the parish (the weekday, Sunday and special mass and rehearsal times, each null when not set) that prefill a new service.";

            /// <summary>Summary of SaveWorshipService.</summary>
            public const string SaveWorshipServiceSummary = "Add a worship service";

            /// <summary>Description of SaveWorshipService.</summary>
            public const string SaveWorshipServiceDescription = "Adds a service; the title must be free and no other live service of the parish may start at the same date and time.";

            /// <summary>Summary of UpdateWorshipService.</summary>
            public const string UpdateWorshipServiceSummary = "Update a worship service";

            /// <summary>Description of UpdateWorshipService.</summary>
            public const string UpdateWorshipServiceDescription = "Updates a service and sets or clears its template flag; the title and the start are checked against the other live services.";

            /// <summary>Summary of CloneWorshipService.</summary>
            public const string CloneWorshipServiceSummary = "Clone a worship service";

            /// <summary>Description of CloneWorshipService.</summary>
            public const string CloneWorshipServiceDescription = "Creates a new service from the given columns with copies of the source's teams and members, schedule items and songs, and rehearsals (dates shifted), in one transaction.";

            /// <summary>Summary of DeleteWorshipService.</summary>
            public const string DeleteWorshipServiceSummary = "Delete a worship service";

            /// <summary>Description of DeleteWorshipService.</summary>
            public const string DeleteWorshipServiceDescription = "Deletes (soft delete) a service of the parish.";
        }

        /// <summary>
        /// Swagger text of WorshipTemplateController.
        /// </summary>
        public static class WorshipTemplate
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The worship templates of the parish: the services kept as templates (menu Worship Templates).";

            /// <summary>Summary of GetWorshipTemplates.</summary>
            public const string GetWorshipTemplatesSummary = "Get the worship templates";

            /// <summary>Description of GetWorshipTemplates.</summary>
            public const string GetWorshipTemplatesDescription = "Returns one page of the live templates of the parish, latest templated first (search by the prefix of the title; sort templatedAt, title).";

            /// <summary>Summary of RemoveWorshipTemplate.</summary>
            public const string RemoveWorshipTemplateSummary = "Remove a worship template";

            /// <summary>Description of RemoveWorshipTemplate.</summary>
            public const string RemoveWorshipTemplateDescription = "Clears the template flag of a template; the service itself stays.";
        }

        /// <summary>
        /// Swagger text of WorshipSettingController.
        /// </summary>
        public static class WorshipSetting
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The default mass and rehearsal times of the parish that prefill a new service and rehearsal, and the parish office timings (menu Worship Settings).";

            /// <summary>Summary of GetWorshipSetting.</summary>
            public const string GetWorshipSettingSummary = "Get the worship settings";

            /// <summary>Description of GetWorshipSetting.</summary>
            public const string GetWorshipSettingDescription = "Returns the twelve default times of the parish, each null when not set, and its office timings by day and time.";

            /// <summary>Summary of SaveWorshipSetting.</summary>
            public const string SaveWorshipSettingSummary = "Save the worship settings";

            /// <summary>Description of SaveWorshipSetting.</summary>
            public const string SaveWorshipSettingDescription = "Saves the twelve default times of the parish (when both times of a pair are given the end is after the start) and replaces its office timings (at most 21; a week day, the closing after the opening, no overlap within a day).";
        }

        /// <summary>
        /// Swagger text of WorshipServiceItemController.
        /// </summary>
        public static class WorshipServiceItem
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The schedule items of a worship service, with their team and songs (menu Worship Services).";

            /// <summary>Summary of GetWorshipServiceItems.</summary>
            public const string GetWorshipServiceItemsSummary = "Get the schedule items";

            /// <summary>Description of GetWorshipServiceItems.</summary>
            public const string GetWorshipServiceItemsDescription = "Returns the live items of a service by order number with the team name and the song titles.";

            /// <summary>Summary of GetWorshipServiceItem.</summary>
            public const string GetWorshipServiceItemSummary = "Get one schedule item";

            /// <summary>Description of GetWorshipServiceItem.</summary>
            public const string GetWorshipServiceItemDescription = "Returns one item of a service of the parish with its song ids.";

            /// <summary>Summary of GetWorshipServiceItemOptions.</summary>
            public const string GetWorshipServiceItemOptionsSummary = "Get the schedule item form lists";

            /// <summary>Description of GetWorshipServiceItemOptions.</summary>
            public const string GetWorshipServiceItemOptionsDescription = "Returns the live teams of the service and the live songs of the parish.";

            /// <summary>Summary of SaveWorshipServiceItem.</summary>
            public const string SaveWorshipServiceItemSummary = "Add a schedule item";

            /// <summary>Description of SaveWorshipServiceItem.</summary>
            public const string SaveWorshipServiceItemDescription = "Adds an item to a service: the team must be a team of the service, the songs songs of the parish, the order number free in the service.";

            /// <summary>Summary of UpdateWorshipServiceItem.</summary>
            public const string UpdateWorshipServiceItemSummary = "Update a schedule item";

            /// <summary>Description of UpdateWorshipServiceItem.</summary>
            public const string UpdateWorshipServiceItemDescription = "Updates an item and replaces its songs; the service is the item's.";

            /// <summary>Summary of DeleteWorshipServiceItem.</summary>
            public const string DeleteWorshipServiceItemSummary = "Delete a schedule item";

            /// <summary>Description of DeleteWorshipServiceItem.</summary>
            public const string DeleteWorshipServiceItemDescription = "Deletes (soft delete) an item; refused while a rehearsal uses it.";
        }

        /// <summary>
        /// Swagger text of RehearsalController.
        /// </summary>
        public static class Rehearsal
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The rehearsals of a worship service, each for one schedule item (menu Worship Services).";

            /// <summary>Summary of GetRehearsals.</summary>
            public const string GetRehearsalsSummary = "Get the rehearsals";

            /// <summary>Description of GetRehearsals.</summary>
            public const string GetRehearsalsDescription = "Returns the live rehearsals of a service by date and start with the title of the schedule item.";

            /// <summary>Summary of GetRehearsal.</summary>
            public const string GetRehearsalSummary = "Get one rehearsal";

            /// <summary>Description of GetRehearsal.</summary>
            public const string GetRehearsalDescription = "Returns one rehearsal of a service of the parish.";

            /// <summary>Summary of GetRehearsalOptions.</summary>
            public const string GetRehearsalOptionsSummary = "Get the rehearsal form lists";

            /// <summary>Description of GetRehearsalOptions.</summary>
            public const string GetRehearsalOptionsDescription = "Returns the live schedule items of the service (id, order number, title) for the Schedule select.";

            /// <summary>Summary of SaveRehearsal.</summary>
            public const string SaveRehearsalSummary = "Add a rehearsal";

            /// <summary>Description of SaveRehearsal.</summary>
            public const string SaveRehearsalDescription = "Adds a rehearsal to a service; the schedule item must be an item of that service.";

            /// <summary>Summary of UpdateRehearsal.</summary>
            public const string UpdateRehearsalSummary = "Update a rehearsal";

            /// <summary>Description of UpdateRehearsal.</summary>
            public const string UpdateRehearsalDescription = "Updates a rehearsal; the service is the rehearsal's.";

            /// <summary>Summary of DeleteRehearsal.</summary>
            public const string DeleteRehearsalSummary = "Delete a rehearsal";

            /// <summary>Description of DeleteRehearsal.</summary>
            public const string DeleteRehearsalDescription = "Deletes (soft delete) a rehearsal.";
        }

        /// <summary>
        /// Swagger text of the worship team controllers (WorshipTeamController and WorshipServiceTeamController share the actions of WorshipTeamControllerBase).
        /// </summary>
        public static class WorshipTeam
        {
            /// <summary>Text shown under WorshipTeamController on the Swagger and Scalar pages.</summary>
            public const string ParishDescription = "The parish-level worship teams with their members (the Teams and Roles page's right).";

            /// <summary>Text shown under WorshipServiceTeamController on the Swagger and Scalar pages.</summary>
            public const string ServiceDescription = "The worship teams of one service with their members (the Worship Services page's right).";

            /// <summary>Summary of GetWorshipTeams.</summary>
            public const string GetWorshipTeamsSummary = "Get the worship teams";

            /// <summary>Description of GetWorshipTeams.</summary>
            public const string GetWorshipTeamsDescription = "Returns the live teams of the controller's scope by name with their active and inactive member counts.";

            /// <summary>Summary of GetWorshipTeam.</summary>
            public const string GetWorshipTeamSummary = "Get one worship team";

            /// <summary>Description of GetWorshipTeam.</summary>
            public const string GetWorshipTeamDescription = "Returns one team of the controller's scope with its members (user, worship role, active).";

            /// <summary>Summary of GetWorshipTeamOptions.</summary>
            public const string GetWorshipTeamOptionsSummary = "Get the team form lists";

            /// <summary>Description of GetWorshipTeamOptions.</summary>
            public const string GetWorshipTeamOptionsDescription = "Returns the worship roles of the parish and the sign-in roles held by its active users.";

            /// <summary>Summary of GetWorshipTeamUsers.</summary>
            public const string GetWorshipTeamUsersSummary = "Get the users for a team";

            /// <summary>Description of GetWorshipTeamUsers.</summary>
            public const string GetWorshipTeamUsersDescription = "Returns the active users of the parish by name, only those holding the given sign-in role when one is given.";

            /// <summary>Summary of SaveWorshipTeam.</summary>
            public const string SaveWorshipTeamSummary = "Add a worship team";

            /// <summary>Description of SaveWorshipTeam.</summary>
            public const string SaveWorshipTeamDescription = "Adds a team with its members to the controller's scope; the members must be active users and the roles worship roles of the parish, the name free in the scope.";

            /// <summary>Summary of UpdateWorshipTeam.</summary>
            public const string UpdateWorshipTeamSummary = "Update a worship team";

            /// <summary>Description of UpdateWorshipTeam.</summary>
            public const string UpdateWorshipTeamDescription = "Updates a team of the controller's scope and replaces its members.";

            /// <summary>Summary of DeleteWorshipTeam.</summary>
            public const string DeleteWorshipTeamSummary = "Delete a worship team";

            /// <summary>Description of DeleteWorshipTeam.</summary>
            public const string DeleteWorshipTeamDescription = "Deletes (soft delete) a team of the controller's scope; refused while a schedule item uses it.";
        }

        /// <summary>
        /// Swagger text of WorshipRoleController.
        /// </summary>
        public static class WorshipRole
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The worship roles of the parish that team members hold (menu Teams and Roles).";

            /// <summary>Summary of GetWorshipRoles.</summary>
            public const string GetWorshipRolesSummary = "Get the worship roles";

            /// <summary>Description of GetWorshipRoles.</summary>
            public const string GetWorshipRolesDescription = "Returns the live worship roles of the parish by name with whether a team member uses them.";

            /// <summary>Summary of SaveWorshipRole.</summary>
            public const string SaveWorshipRoleSummary = "Add or rename a worship role";

            /// <summary>Description of SaveWorshipRole.</summary>
            public const string SaveWorshipRoleDescription = "Adds a role (id 0) or renames one; the name must be free in the parish.";

            /// <summary>Summary of DeleteWorshipRole.</summary>
            public const string DeleteWorshipRoleSummary = "Delete a worship role";

            /// <summary>Description of DeleteWorshipRole.</summary>
            public const string DeleteWorshipRoleDescription = "Deletes (soft delete) a role; refused while a member of a live team uses it.";
        }

        /// <summary>
        /// Swagger text of PastorMessageController.
        /// </summary>
        public static class PastorMessage
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The message of the pastor to the parish, one plain-text message per parish (menu Pastor Message).";

            /// <summary>Summary of GetPastorMessage.</summary>
            public const string GetPastorMessageSummary = "Get the pastor message";

            /// <summary>Description of GetPastorMessage.</summary>
            public const string GetPastorMessageDescription = "Returns the pastor message of the parish with its last change; an empty message when none is saved.";

            /// <summary>Summary of SavePastorMessage.</summary>
            public const string SavePastorMessageSummary = "Save the pastor message";

            /// <summary>Description of SavePastorMessage.</summary>
            public const string SavePastorMessageDescription = "Saves the pastor message of the parish, replacing the current one.";
        }

        /// <summary>
        /// Swagger text of AnnouncementController.
        /// </summary>
        public static class Announcement
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The announcements of the parish and those of the diocese addressed to it, shown to the audience they name (menu Announcements).";

            /// <summary>Summary of GetAnnouncements.</summary>
            public const string GetAnnouncementsSummary = "Get the announcements";

            /// <summary>Description of GetAnnouncements.</summary>
            public const string GetAnnouncementsDescription = "Returns one page of the announcements the caller may see: the current ones, or those inside a range of at most one year (search by the prefix of the title; sort dateFrom, title).";

            /// <summary>Summary of GetAnnouncement.</summary>
            public const string GetAnnouncementSummary = "Get one announcement";

            /// <summary>Description of GetAnnouncement.</summary>
            public const string GetAnnouncementDescription = "Returns one announcement the caller may see with its content, author and audience.";

            /// <summary>Summary of GetAnnouncementOptions.</summary>
            public const string GetAnnouncementOptionsSummary = "Get the announcement audiences";

            /// <summary>Description of GetAnnouncementOptions.</summary>
            public const string GetAnnouncementOptionsDescription = "Returns the audiences a parish announcement may address: All, Family Head, Ministries Head and the roles of the parish.";

            /// <summary>Summary of SaveAnnouncement.</summary>
            public const string SaveAnnouncementSummary = "Add an announcement";

            /// <summary>Description of SaveAnnouncement.</summary>
            public const string SaveAnnouncementDescription = "Adds an announcement of the parish written by the caller; the title must be free in the parish and every audience one a parish may address.";

            /// <summary>Summary of UpdateAnnouncement.</summary>
            public const string UpdateAnnouncementSummary = "Update an announcement";

            /// <summary>Description of UpdateAnnouncement.</summary>
            public const string UpdateAnnouncementDescription = "Updates an announcement of the parish; only its author may change it.";

            /// <summary>Summary of DeleteAnnouncement.</summary>
            public const string DeleteAnnouncementSummary = "Delete an announcement";

            /// <summary>Description of DeleteAnnouncement.</summary>
            public const string DeleteAnnouncementDescription = "Deletes (soft delete) an announcement of the parish; only its author may delete it.";
        }

        /// <summary>
        /// Swagger text of NewsletterController.
        /// </summary>
        public static class Newsletter
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The newsletters of the signed-in user's parish (issues of a publication given as a file or an external link, with a cover, one current issue per publication, targeted to roles) and, read only, the diocese newsletters targeted to the parish and to one of the user's roles (menu Newsletters).";

            /// <summary>Summary of GetNewsletterList.</summary>
            public const string GetNewsletterListSummary = "List newsletters";

            /// <summary>Description of GetNewsletterList.</summary>
            public const string GetNewsletterListDescription = "Returns one page of the newsletters the signed-in user may see (latest issue first by default), filtered by publication, status, featured, current and year, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetNewsletterById.</summary>
            public const string GetNewsletterByIdSummary = "Get a newsletter";

            /// <summary>Description of GetNewsletterById.</summary>
            public const string GetNewsletterByIdDescription = "Returns one newsletter the signed-in user may see with its target parishes, audience roles and issue file.";

            /// <summary>Summary of GetNewsletterOptions.</summary>
            public const string GetNewsletterOptionsSummary = "List newsletter form options";

            /// <summary>Description of GetNewsletterOptions.</summary>
            public const string GetNewsletterOptionsDescription = "Returns the publications, the audience roles and (Diocese portal) the parishes the newsletter form and filters offer.";

            /// <summary>Summary of SaveNewsletter.</summary>
            public const string SaveNewsletterSummary = "Add a newsletter";

            /// <summary>Description of SaveNewsletter.</summary>
            public const string SaveNewsletterDescription = "Adds a newsletter in the signed-in user's scope and returns its identifier; a File newsletter is published only once its file is uploaded.";

            /// <summary>Summary of UpdateNewsletter.</summary>
            public const string UpdateNewsletterSummary = "Update a newsletter";

            /// <summary>Description of UpdateNewsletter.</summary>
            public const string UpdateNewsletterDescription = "Updates a newsletter of the signed-in user's scope and replaces its audience.";

            /// <summary>Summary of DeleteNewsletter.</summary>
            public const string DeleteNewsletterSummary = "Delete a newsletter";

            /// <summary>Description of DeleteNewsletter.</summary>
            public const string DeleteNewsletterDescription = "Deletes (soft delete) a newsletter of the signed-in user's scope.";

            /// <summary>Summary of SetCurrentNewsletter.</summary>
            public const string SetCurrentNewsletterSummary = "Set the current issue";

            /// <summary>Description of SetCurrentNewsletter.</summary>
            public const string SetCurrentNewsletterDescription = "Makes a newsletter the current issue of its publication (the previous current issue of the same owner is cleared), or not current.";

            /// <summary>Summary of UploadCover.</summary>
            public const string UploadCoverSummary = "Upload a newsletter cover";

            /// <summary>Description of UploadCover.</summary>
            public const string UploadCoverDescription = "Stores the cover of a newsletter (a PNG or JPEG image of at most 5 MB), replacing the previous one.";

            /// <summary>Summary of RemoveCover.</summary>
            public const string RemoveCoverSummary = "Remove a newsletter cover";

            /// <summary>Description of RemoveCover.</summary>
            public const string RemoveCoverDescription = "Removes the cover of a newsletter and its file.";

            /// <summary>Summary of GetCover.</summary>
            public const string GetCoverSummary = "Get a newsletter cover";

            /// <summary>Description of GetCover.</summary>
            public const string GetCoverDescription = "Returns the cover of a newsletter the signed-in user may see as an image file.";

            /// <summary>Summary of UploadIssueFile.</summary>
            public const string UploadIssueFileSummary = "Upload a newsletter file";

            /// <summary>Description of UploadIssueFile.</summary>
            public const string UploadIssueFileDescription = "Stores the issue file of a newsletter (a PDF, PNG or JPEG file of at most 10 MB), replacing the previous one, and returns its identifier.";

            /// <summary>Summary of DeleteIssueFile.</summary>
            public const string DeleteIssueFileSummary = "Delete a newsletter file";

            /// <summary>Description of DeleteIssueFile.</summary>
            public const string DeleteIssueFileDescription = "Removes the issue file of a newsletter that is not a published File newsletter, and its file.";

            /// <summary>Summary of GetIssueFile.</summary>
            public const string GetIssueFileSummary = "Get a newsletter file";

            /// <summary>Description of GetIssueFile.</summary>
            public const string GetIssueFileDescription = "Returns the issue file of a newsletter the signed-in user may see (a PDF as a download, an image inline).";
        }

        /// <summary>
        /// Swagger text of the Circular controller.
        /// </summary>
        public static class Circular
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The circulars of the signed-in user's parish and, read only, the diocese circulars targeted to the parish and to one of the user's roles, with their PDF and attachments; a diocese circular that requires it is acknowledged once for the parish (menu Circulars).";

            /// <summary>Summary of GetCircularList.</summary>
            public const string GetCircularListSummary = "List circulars";

            /// <summary>Description of GetCircularList.</summary>
            public const string GetCircularListDescription = "Returns one page of the circulars the signed-in user may see (latest issue first by default), filtered by category, issuer, year, status, language, featured, source and pending acknowledgment, searched by number or title and sorted on the server, with the total count.";

            /// <summary>Summary of GetCircularById.</summary>
            public const string GetCircularByIdSummary = "Get a circular";

            /// <summary>Description of GetCircularById.</summary>
            public const string GetCircularByIdDescription = "Returns one circular the signed-in user may see with its target parishes, audience roles, files and the acknowledgment (the parish's own, or the summary for a diocese manager).";

            /// <summary>Summary of GetCircularOptions.</summary>
            public const string GetCircularOptionsSummary = "List circular form options";

            /// <summary>Description of GetCircularOptions.</summary>
            public const string GetCircularOptionsDescription = "Returns the categories, issuers, languages, audience roles and (Diocese portal) parishes the circular form and filters offer.";

            /// <summary>Summary of GetSupersedeOptions.</summary>
            public const string GetSupersedeOptionsSummary = "List supersede options";

            /// <summary>Description of GetSupersedeOptions.</summary>
            public const string GetSupersedeOptionsDescription = "Returns at most 20 circulars of the same owner that the edited or a new circular can supersede, searched by number or title.";

            /// <summary>Summary of SaveCircular.</summary>
            public const string SaveCircularSummary = "Add a circular";

            /// <summary>Description of SaveCircular.</summary>
            public const string SaveCircularDescription = "Adds a circular in the signed-in user's scope and returns its identifier; an empty number is assigned as year/sequence, and a circular is published only once its PDF is uploaded.";

            /// <summary>Summary of UpdateCircular.</summary>
            public const string UpdateCircularSummary = "Update a circular";

            /// <summary>Description of UpdateCircular.</summary>
            public const string UpdateCircularDescription = "Updates a circular of the signed-in user's scope and replaces its audience; an empty number keeps the number.";

            /// <summary>Summary of DeleteCircular.</summary>
            public const string DeleteCircularSummary = "Delete a circular";

            /// <summary>Description of DeleteCircular.</summary>
            public const string DeleteCircularDescription = "Deletes (soft delete) a circular of the signed-in user's scope.";

            /// <summary>Summary of SetCircularStatus.</summary>
            public const string SetCircularStatusSummary = "Withdraw or republish a circular";

            /// <summary>Description of SetCircularStatus.</summary>
            public const string SetCircularStatusDescription = "Withdraws a published circular (it stays visible with a Withdrawn badge) or republishes a withdrawn one.";

            /// <summary>Summary of UploadCircularFile.</summary>
            public const string UploadCircularFileSummary = "Upload the circular file";

            /// <summary>Description of UploadCircularFile.</summary>
            public const string UploadCircularFileDescription = "Stores the PDF of a circular, replacing the previous one.";

            /// <summary>Summary of DeleteCircularFile.</summary>
            public const string DeleteCircularFileSummary = "Remove the circular file";

            /// <summary>Description of DeleteCircularFile.</summary>
            public const string DeleteCircularFileDescription = "Removes the PDF of a draft circular; the PDF of a published or withdrawn circular can only be replaced.";

            /// <summary>Summary of GetCircularFile.</summary>
            public const string GetCircularFileSummary = "Get the circular file";

            /// <summary>Description of GetCircularFile.</summary>
            public const string GetCircularFileDescription = "Returns the PDF of a circular the signed-in user may see, with its file name.";

            /// <summary>Summary of UploadAttachment.</summary>
            public const string UploadAttachmentSummary = "Upload an attachment";

            /// <summary>Description of UploadAttachment.</summary>
            public const string UploadAttachmentDescription = "Stores an attachment (PDF, PNG or JPEG) of a circular; a circular holds at most 10.";

            /// <summary>Summary of DeleteAttachment.</summary>
            public const string DeleteAttachmentSummary = "Remove an attachment";

            /// <summary>Description of DeleteAttachment.</summary>
            public const string DeleteAttachmentDescription = "Removes an attachment of a circular of the signed-in user's scope.";

            /// <summary>Summary of GetAttachment.</summary>
            public const string GetAttachmentSummary = "Get an attachment";

            /// <summary>Description of GetAttachment.</summary>
            public const string GetAttachmentDescription = "Returns an attachment of a circular the signed-in user may see.";

            /// <summary>Summary of AcknowledgeCircular.</summary>
            public const string AcknowledgeCircularSummary = "Acknowledge a circular";

            /// <summary>Description of AcknowledgeCircular.</summary>
            public const string AcknowledgeCircularDescription = "Records that the signed-in user's parish acknowledged a published diocese circular that requires it; a parish acknowledges once.";
        }

        /// <summary>
        /// Swagger text of ConnectCardController.
        /// </summary>
        public static class ConnectCard
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The connect cards of the parish (Page, Link, Quote and Gallery cards) with their days, the roles they are shown to, a background image and the images of a Gallery Card (menu Connect Cards).";

            /// <summary>Summary of GetConnectCards.</summary>
            public const string GetConnectCardsSummary = "Get the connect cards";

            /// <summary>Description of GetConnectCards.</summary>
            public const string GetConnectCardsDescription = "Returns one page of the connect cards the caller may see: the Admin and the Pastor every card, the author his own, the others the cards shown to their role today (search by a part of the name; sort name, dateFrom, type; an optional card type).";

            /// <summary>Summary of GetConnectCard.</summary>
            public const string GetConnectCardSummary = "Get one connect card";

            /// <summary>Description of GetConnectCard.</summary>
            public const string GetConnectCardDescription = "Returns one connect card the caller may see with its content, the roles it is shown to and the images of a Gallery Card.";

            /// <summary>Summary of GetConnectCardOptions.</summary>
            public const string GetConnectCardOptionsSummary = "Get the connect card lists";

            /// <summary>Description of GetConnectCardOptions.</summary>
            public const string GetConnectCardOptionsDescription = "Returns the card types and the roles a parish card may be shown to.";

            /// <summary>Summary of GetConnectCardBackground.</summary>
            public const string GetConnectCardBackgroundSummary = "Get a connect card background";

            /// <summary>Description of GetConnectCardBackground.</summary>
            public const string GetConnectCardBackgroundDescription = "Returns the background image (JPEG or PNG) of one connect card the caller may see.";

            /// <summary>Summary of GetConnectCardImage.</summary>
            public const string GetConnectCardImageSummary = "Get a gallery image";

            /// <summary>Description of GetConnectCardImage.</summary>
            public const string GetConnectCardImageDescription = "Returns one image (JPEG or PNG) of a Gallery Card the caller may see.";

            /// <summary>Summary of SaveConnectCard.</summary>
            public const string SaveConnectCardSummary = "Add a connect card";

            /// <summary>Description of SaveConnectCard.</summary>
            public const string SaveConnectCardDescription = "Adds a connect card written by the caller with its background (a JPEG or PNG image of at most 2 MB, checked by its signature and stored outside any public folder under a server-chosen name); the name must be free in the parish, every role one a parish may address and the fields those of the card type.";

            /// <summary>Summary of SaveConnectCardImage.</summary>
            public const string SaveConnectCardImageSummary = "Add a gallery image";

            /// <summary>Description of SaveConnectCardImage.</summary>
            public const string SaveConnectCardImageDescription = "Adds an image (a JPEG or PNG image of at most 2 MB) to a Gallery Card written by the caller; a card holds at most 10 images.";

            /// <summary>Summary of UpdateConnectCard.</summary>
            public const string UpdateConnectCardSummary = "Update a connect card";

            /// <summary>Description of UpdateConnectCard.</summary>
            public const string UpdateConnectCardDescription = "Updates a connect card of the parish; only its author may change it; a new background replaces the current one, without one the current background is kept unless it is removed.";

            /// <summary>Summary of DeleteConnectCard.</summary>
            public const string DeleteConnectCardSummary = "Delete a connect card";

            /// <summary>Description of DeleteConnectCard.</summary>
            public const string DeleteConnectCardDescription = "Deletes (soft delete) a connect card of the parish; only its author may delete it; its images are kept with the row.";

            /// <summary>Summary of DeleteConnectCardImage.</summary>
            public const string DeleteConnectCardImageSummary = "Remove a gallery image";

            /// <summary>Description of DeleteConnectCardImage.</summary>
            public const string DeleteConnectCardImageDescription = "Removes an image of a Gallery Card written by the caller, and its file.";
        }

        /// <summary>
        /// Swagger text of the post controllers (BlogController, ForumController: the actions of PostControllerBase).
        /// </summary>
        public static class Post
        {
            /// <summary>Text shown under BlogController on the Swagger and Scalar pages.</summary>
            public const string BlogDescription = "The blogs of the parish: posts with a category, tags, a media link and an optional image (menu Blogs).";

            /// <summary>Text shown under ForumController on the Swagger and Scalar pages.</summary>
            public const string ForumDescription = "The forums of the parish: posts with a category, tags and a media link, never an image (menu Forums).";

            /// <summary>Summary of GetPosts.</summary>
            public const string GetPostsSummary = "Get the posts";

            /// <summary>Description of GetPosts.</summary>
            public const string GetPostsDescription = "Returns one page of the posts of the kind with their category, author and like, dislike and comment counts (search by the prefix of the title; sort postDate, the default and latest first, or title; an optional category and tag).";

            /// <summary>Summary of GetPost.</summary>
            public const string GetPostSummary = "Get one post";

            /// <summary>Description of GetPost.</summary>
            public const string GetPostDescription = "Returns one post of the kind with its content, tags, like and dislike counts, the caller's reaction and its comments, newest first.";

            /// <summary>Summary of GetPostOptions.</summary>
            public const string GetPostOptionsSummary = "Get the categories and tags";

            /// <summary>Description of GetPostOptions.</summary>
            public const string GetPostOptionsDescription = "Returns the categories and the tags of the parish, each with its number of posts of the kind.";

            /// <summary>Summary of GetPostImage.</summary>
            public const string GetPostImageSummary = "Get a post image";

            /// <summary>Description of GetPostImage.</summary>
            public const string GetPostImageDescription = "Returns the image (JPEG or PNG) of one post of the kind.";

            /// <summary>Summary of SavePost.</summary>
            public const string SavePostSummary = "Add a post";

            /// <summary>Description of SavePost.</summary>
            public const string SavePostDescription = "Adds a post of the kind written by the caller; a blog post may carry an image (a JPEG or PNG image of at most 2 MB, checked by its signature and stored outside any public folder under a server-chosen name), a forum post never; the title must be free for the kind in the parish and the category and tags those of the parish.";

            /// <summary>Summary of UpdatePost.</summary>
            public const string UpdatePostSummary = "Update a post";

            /// <summary>Description of UpdatePost.</summary>
            public const string UpdatePostDescription = "Updates a post of the kind and replaces its tags; a new image replaces the current one, without one the current image is kept unless it is removed.";

            /// <summary>Summary of DeletePost.</summary>
            public const string DeletePostSummary = "Delete a post";

            /// <summary>Description of DeletePost.</summary>
            public const string DeletePostDescription = "Deletes (soft delete) a post of the kind; its image is kept with the row.";
        }

        /// <summary>
        /// Swagger text of the post interaction controllers (BlogInteractionController, ForumInteractionController: the actions of
        /// PostInteractionControllerBase).
        /// </summary>
        public static class PostInteraction
        {
            /// <summary>Text shown under BlogInteractionController on the Swagger and Scalar pages.</summary>
            public const string BlogDescription = "The comments and the likes of the blogs of the parish; reading the Blogs page is enough (menu Blogs).";

            /// <summary>Text shown under ForumInteractionController on the Swagger and Scalar pages.</summary>
            public const string ForumDescription = "The comments and the likes of the forums of the parish; reading the Forums page is enough (menu Forums).";

            /// <summary>Summary of SavePostComment.</summary>
            public const string SavePostCommentSummary = "Add a comment";

            /// <summary>Description of SavePostComment.</summary>
            public const string SavePostCommentDescription = "Adds a comment of the caller to a post of the kind; it is published at once.";

            /// <summary>Summary of UpdatePostComment.</summary>
            public const string UpdatePostCommentSummary = "Update a comment";

            /// <summary>Description of UpdatePostComment.</summary>
            public const string UpdatePostCommentDescription = "Changes a comment on a post of the kind; only its author may change it.";

            /// <summary>Summary of DeletePostComment.</summary>
            public const string DeletePostCommentSummary = "Delete a comment";

            /// <summary>Description of DeletePostComment.</summary>
            public const string DeletePostCommentDescription = "Deletes (soft delete) a comment on a post of the kind; its author, the Admin or the Pastor may delete it.";

            /// <summary>Summary of SavePostReaction.</summary>
            public const string SavePostReactionSummary = "Like or dislike a post";

            /// <summary>Description of SavePostReaction.</summary>
            public const string SavePostReactionDescription = "Sets the caller's like or dislike of a post of the kind, replacing the previous one.";

            /// <summary>Summary of DeletePostReaction.</summary>
            public const string DeletePostReactionSummary = "Remove a reaction";

            /// <summary>Description of DeletePostReaction.</summary>
            public const string DeletePostReactionDescription = "Removes the caller's like or dislike of a post of the kind.";
        }

        /// <summary>
        /// Swagger texts of SurveyController.
        /// </summary>
        public static class Survey
        {
            /// <summary>Text shown under SurveyController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The surveys of the parish and their questions (menu Survey).";

            /// <summary>Summary of GetSurveys.</summary>
            public const string GetSurveysSummary = "List the surveys";

            /// <summary>Description of GetSurveys.</summary>
            public const string GetSurveysDescription = "Returns one page of the surveys of the parish with their question counts (search: prefix of the name; sort: name, status, createdAt).";

            /// <summary>Summary of GetSurvey.</summary>
            public const string GetSurveySummary = "Get a survey";

            /// <summary>Description of GetSurvey.</summary>
            public const string GetSurveyDescription = "Returns one survey of the parish with its question count.";

            /// <summary>Summary of SaveSurvey.</summary>
            public const string SaveSurveySummary = "Add a survey";

            /// <summary>Description of SaveSurvey.</summary>
            public const string SaveSurveyDescription = "Adds a survey to the parish; the name is unique in the parish.";

            /// <summary>Summary of UpdateSurvey.</summary>
            public const string UpdateSurveySummary = "Update a survey";

            /// <summary>Description of UpdateSurvey.</summary>
            public const string UpdateSurveyDescription = "Changes the name, the description or the status of a survey of the parish.";

            /// <summary>Summary of DeleteSurvey.</summary>
            public const string DeleteSurveySummary = "Delete a survey";

            /// <summary>Description of DeleteSurvey.</summary>
            public const string DeleteSurveyDescription = "Deletes (soft delete) a survey of the parish together with its questions.";

            /// <summary>Summary of GetSurveyQuestions.</summary>
            public const string GetSurveyQuestionsSummary = "List the questions of a survey";

            /// <summary>Description of GetSurveyQuestions.</summary>
            public const string GetSurveyQuestionsDescription = "Returns the live questions of one survey of the parish by order, with their option texts joined.";

            /// <summary>Summary of GetSurveyQuestion.</summary>
            public const string GetSurveyQuestionSummary = "Get a question";

            /// <summary>Description of GetSurveyQuestion.</summary>
            public const string GetSurveyQuestionDescription = "Returns one question of a survey of the parish with its options.";

            /// <summary>Summary of SaveSurveyQuestion.</summary>
            public const string SaveSurveyQuestionSummary = "Add a question";

            /// <summary>Description of SaveSurveyQuestion.</summary>
            public const string SaveSurveyQuestionDescription = "Adds a question to a survey of the parish: a text question without options, a choice question with 2 to 20 different options.";

            /// <summary>Summary of UpdateSurveyQuestion.</summary>
            public const string UpdateSurveyQuestionSummary = "Update a question";

            /// <summary>Description of UpdateSurveyQuestion.</summary>
            public const string UpdateSurveyQuestionDescription = "Changes a question and its options; an option kept by its text keeps its answers, a removed one is soft deleted.";

            /// <summary>Summary of DeleteSurveyQuestion.</summary>
            public const string DeleteSurveyQuestionSummary = "Delete a question";

            /// <summary>Description of DeleteSurveyQuestion.</summary>
            public const string DeleteSurveyQuestionDescription = "Deletes (soft delete) a question of a survey of the parish.";

            /// <summary>Summary of GetSurveyResults.</summary>
            public const string GetSurveyResultsSummary = "Get the results of a survey";

            /// <summary>Description of GetSurveyResults.</summary>
            public const string GetSurveyResultsDescription = "Returns the response count of a survey, the answer count of each question and the times each option was chosen; no name of a person.";

            /// <summary>Summary of GetSurveyTextAnswers.</summary>
            public const string GetSurveyTextAnswersSummary = "List the text answers of a question";

            /// <summary>Description of GetSurveyTextAnswers.</summary>
            public const string GetSurveyTextAnswersDescription = "Returns one page of the text answers of a question of a survey of the parish, the latest first; no name of a person.";
        }

        /// <summary>
        /// Swagger texts of SurveyResponseController.
        /// </summary>
        public static class SurveyResponse
        {
            /// <summary>Text shown under SurveyResponseController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Survey Form: the open surveys of the parish and the caller's answers, once per survey (menu Survey Form).";

            /// <summary>Summary of GetOpenSurveys.</summary>
            public const string GetOpenSurveysSummary = "List the open surveys";

            /// <summary>Description of GetOpenSurveys.</summary>
            public const string GetOpenSurveysDescription = "Returns one page of the active surveys of the parish that have questions, with whether the caller answered each.";

            /// <summary>Summary of GetSurveyForm.</summary>
            public const string GetSurveyFormSummary = "Get the form of a survey";

            /// <summary>Description of GetSurveyForm.</summary>
            public const string GetSurveyFormDescription = "Returns an open survey with its questions and options, and whether the caller answered it.";

            /// <summary>Summary of SaveSurveyResponse.</summary>
            public const string SaveSurveyResponseSummary = "Send the answers to a survey";

            /// <summary>Description of SaveSurveyResponse.</summary>
            public const string SaveSurveyResponseDescription = "Saves the caller's answers to an open survey, once; reading the Survey Form page is enough.";
        }

        /// <summary>
        /// Swagger texts of AuditReportController.
        /// </summary>
        public static class AuditReport
        {
            /// <summary>Text shown under AuditReportController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The audit report of the parish: the families registered, the baptisms, the confirmations and the matrimonies per year (menu Audit Report).";

            /// <summary>Summary of GetAuditReport.</summary>
            public const string GetAuditReportSummary = "Get the audit report";

            /// <summary>Description of GetAuditReport.</summary>
            public const string GetAuditReportDescription = "Returns one row per year (at most 50) with the counts of the category asked, by the registration and sacrament dates.";
        }

        /// <summary>
        /// Swagger texts of ClusterDashboardController.
        /// </summary>
        public static class ClusterDashboard
        {
            /// <summary>Text shown under ClusterDashboardController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Cluster Dashboard of a parish that belongs to a cluster: the figures of every parish of the cluster and their totals, the upcoming events and the open approvals (menu Cluster Dashboard).";

            /// <summary>Summary of GetClusterDashboard.</summary>
            public const string GetClusterDashboardSummary = "Get the cluster dashboard";

            /// <summary>Description of GetClusterDashboard.</summary>
            public const string GetClusterDashboardDescription = "Returns the cluster of the parish, its parishes, the figures of the selected parishes for the period with their totals, the upcoming events and the open approvals.";
        }

        /// <summary>
        /// Swagger texts of DashboardController.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under DashboardController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dashboard of the parish: the parish header, the figures, the banners, the latest announcements, the current connect cards, the councils, associations and institutions the role may read (menu Dashboard).";

            /// <summary>Summary of GetDashboard.</summary>
            public const string GetDashboardSummary = "Get the dashboard";

            /// <summary>Description of GetDashboard.</summary>
            public const string GetDashboardDescription = "Returns the parish header with its logo and pastor, the figures and sections the caller's role may read, the banners, the five latest announcements and the current connect cards the caller may see.";

            /// <summary>Summary of GetDashboardBanner.</summary>
            public const string GetDashboardBannerSummary = "Get a dashboard banner";

            /// <summary>Description of GetDashboardBanner.</summary>
            public const string GetDashboardBannerDescription = "Returns one banner image of the parish (image/png or image/jpeg); a banner of another parish answers 404.";
        }

        /// <summary>
        /// Swagger texts of Parish360Controller.
        /// </summary>
        public static class Parish360
        {
            /// <summary>Text shown under Parish360Controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Parish 360 View: a read-only summary of the signed-in parish with its profile, clergy, cluster, counts, recent sacraments and upcoming activities (menu Parish 360 View).";

            /// <summary>Summary of GetParish360.</summary>
            public const string GetParish360Summary = "Get the Parish 360 View";

            /// <summary>Description of GetParish360.</summary>
            public const string GetParish360Description = "Returns the parish header with its logo, the counts of families, members and ministries, and the clergy, mission parishes, latest register entries and next activities the caller's role may read.";
        }

        /// <summary>
        /// Swagger texts of MemberReportController.
        /// </summary>
        public static class MemberReport
        {
            /// <summary>Text shown under MemberReportController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The member reports of the parish: Birthday Report (feature 72), Member Statistics (74), Parish Member (96) and Member Notes (77); each as a page, a print with the letterhead (at most 2,000 rows) and an Excel export (at most 20,000 rows).";

            /// <summary>Summary of GetBirthdays.</summary>
            public const string GetBirthdaysSummary = "Get the birthday report";

            /// <summary>Description of GetBirthdays.</summary>
            public const string GetBirthdaysDescription = "Returns one page of the active members whose birthday (month and day) falls from FromDate to ToDate; the range may cross the new year.";

            /// <summary>Summary of PrintBirthdays.</summary>
            public const string PrintBirthdaysSummary = "Print the birthday report";

            /// <summary>Description of PrintBirthdays.</summary>
            public const string PrintBirthdaysDescription = "Returns every matching row with the parish letterhead, the title and the filter lines; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportBirthdays.</summary>
            public const string ExportBirthdaysSummary = "Export the birthday report";

            /// <summary>Description of ExportBirthdays.</summary>
            public const string ExportBirthdaysDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetRegisteredMembers.</summary>
            public const string GetRegisteredMembersSummary = "Get the member statistics report";

            /// <summary>Description of GetRegisteredMembers.</summary>
            public const string GetRegisteredMembersDescription = "Returns one page of the members added from FromDate to ToDate, latest first by default.";

            /// <summary>Summary of PrintRegisteredMembers.</summary>
            public const string PrintRegisteredMembersSummary = "Print the member statistics report";

            /// <summary>Description of PrintRegisteredMembers.</summary>
            public const string PrintRegisteredMembersDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportRegisteredMembers.</summary>
            public const string ExportRegisteredMembersSummary = "Export the member statistics report";

            /// <summary>Description of ExportRegisteredMembers.</summary>
            public const string ExportRegisteredMembersDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetParishMembers.</summary>
            public const string GetParishMembersSummary = "Get the parish member report";

            /// <summary>Description of GetParishMembers.</summary>
            public const string GetParishMembersDescription = "Returns one page of the members filtered by the added range, the date of birth range, the gender and the marital status (each optional).";

            /// <summary>Summary of PrintParishMembers.</summary>
            public const string PrintParishMembersSummary = "Print the parish member report";

            /// <summary>Description of PrintParishMembers.</summary>
            public const string PrintParishMembersDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportParishMembers.</summary>
            public const string ExportParishMembersSummary = "Export the parish member report";

            /// <summary>Description of ExportParishMembers.</summary>
            public const string ExportParishMembersDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetMemberNotes.</summary>
            public const string GetMemberNotesSummary = "Get the member notes report";

            /// <summary>Description of GetMemberNotes.</summary>
            public const string GetMemberNotesDescription = "Returns one page of the notes of the members dated from FromDate to ToDate, latest first by default.";

            /// <summary>Summary of PrintMemberNotes.</summary>
            public const string PrintMemberNotesSummary = "Print the member notes report";

            /// <summary>Description of PrintMemberNotes.</summary>
            public const string PrintMemberNotesDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportMemberNotes.</summary>
            public const string ExportMemberNotesSummary = "Export the member notes report";

            /// <summary>Description of ExportMemberNotes.</summary>
            public const string ExportMemberNotesDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";
        }

        /// <summary>
        /// Swagger texts of DirectoryReportController.
        /// </summary>
        public static class DirectoryReport
        {
            /// <summary>Text shown under DirectoryReportController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The member directory of the parish (feature 76): active and inactive members, religious men and women, the clergy and the families, with the family drill-down.";

            /// <summary>Summary of GetDirectory.</summary>
            public const string GetDirectorySummary = "Get a member directory";

            /// <summary>Description of GetDirectory.</summary>
            public const string GetDirectoryDescription = "Returns one page of a directory type (1 active members, 2 inactive members, 3 religious men, 4 religious women, 5 clergy, 6 families).";

            /// <summary>Summary of PrintDirectory.</summary>
            public const string PrintDirectorySummary = "Print a member directory";

            /// <summary>Description of PrintDirectory.</summary>
            public const string PrintDirectoryDescription = "Returns every row of the type with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportDirectory.</summary>
            public const string ExportDirectorySummary = "Export a member directory";

            /// <summary>Description of ExportDirectory.</summary>
            public const string ExportDirectoryDescription = "Returns every row of the type as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetDirectoryFamily.</summary>
            public const string GetDirectoryFamilySummary = "Get a family with its members";

            /// <summary>Description of GetDirectoryFamily.</summary>
            public const string GetDirectoryFamilyDescription = "Returns a family of the parish with its live members, the head first; a family of another parish answers 404.";
        }

        /// <summary>
        /// Swagger texts of ParishReportController (the family statistics, the ministry members report and the parish ministries report).
        /// </summary>
        public static class ParishReport
        {
            /// <summary>Text shown under ParishReportController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The family statistics (feature 73), the ministry members report (95, the legacy Tags) and the parish ministries report (97), each with print and Excel export.";

            /// <summary>Summary of GetFamilyStatisticsOptions.</summary>
            public const string GetFamilyStatisticsOptionsSummary = "Get the family statistics filters";

            /// <summary>Description of GetFamilyStatisticsOptions.</summary>
            public const string GetFamilyStatisticsOptionsDescription = "Returns the years (from the parish's start to this year, latest first) and the parish with its mission parishes.";

            /// <summary>Summary of GetFamilyStatistics.</summary>
            public const string GetFamilyStatisticsSummary = "Get the family statistics";

            /// <summary>Description of GetFamilyStatistics.</summary>
            public const string GetFamilyStatisticsDescription = "Returns one row per month of the year that has started: new, active at the month's end, made inactive, deleted and transferred families; a church that is not of the parish answers 422.";

            /// <summary>Summary of PrintFamilyStatistics.</summary>
            public const string PrintFamilyStatisticsSummary = "Print the family statistics";

            /// <summary>Description of PrintFamilyStatistics.</summary>
            public const string PrintFamilyStatisticsDescription = "Returns the months of the year with the parish letterhead.";

            /// <summary>Summary of ExportFamilyStatistics.</summary>
            public const string ExportFamilyStatisticsSummary = "Export the family statistics";

            /// <summary>Description of ExportFamilyStatistics.</summary>
            public const string ExportFamilyStatisticsDescription = "Returns the months of the year as an .xlsx workbook.";

            /// <summary>Summary of GetMinistryOptions.</summary>
            public const string GetMinistryOptionsSummary = "Get the ministries of a kind";

            /// <summary>Description of GetMinistryOptions.</summary>
            public const string GetMinistryOptionsDescription = "Returns the live ministries of a kind (1 association, 2 council, 4 community) of the parish, by name.";

            /// <summary>Summary of GetMinistryMembers.</summary>
            public const string GetMinistryMembersSummary = "Get the ministry members report";

            /// <summary>Description of GetMinistryMembers.</summary>
            public const string GetMinistryMembersDescription = "Returns one page of the members of the ministries of a kind, all of them or one, with the role, the dates and the status.";

            /// <summary>Summary of PrintMinistryMembers.</summary>
            public const string PrintMinistryMembersSummary = "Print the ministry members report";

            /// <summary>Description of PrintMinistryMembers.</summary>
            public const string PrintMinistryMembersDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422, a ministry that is not of the parish 404.";

            /// <summary>Summary of ExportMinistryMembers.</summary>
            public const string ExportMinistryMembersSummary = "Export the ministry members report";

            /// <summary>Description of ExportMinistryMembers.</summary>
            public const string ExportMinistryMembersDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422, a ministry that is not of the parish 404.";

            /// <summary>Summary of GetMinistries.</summary>
            public const string GetMinistriesSummary = "Get the parish ministries report";

            /// <summary>Description of GetMinistries.</summary>
            public const string GetMinistriesDescription = "Returns one page of the ministries of one kind or of every kind, with the heads, the establishment date, the status and the active member count.";

            /// <summary>Summary of PrintMinistries.</summary>
            public const string PrintMinistriesSummary = "Print the parish ministries report";

            /// <summary>Description of PrintMinistries.</summary>
            public const string PrintMinistriesDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportMinistries.</summary>
            public const string ExportMinistriesSummary = "Export the parish ministries report";

            /// <summary>Description of ExportMinistries.</summary>
            public const string ExportMinistriesDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";
        }

        /// <summary>
        /// Swagger texts of SacramentReportController.
        /// </summary>
        public static class SacramentReport
        {
            /// <summary>Text shown under SacramentReportController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The sacramental reports: baptism (feature 79), holy eucharist (80), confirmation (81), matrimony (82) and bereavement and funeral (83), each over a date range with print and Excel export.";

            /// <summary>Summary of GetBaptismReport.</summary>
            public const string GetBaptismReportSummary = "Get the baptism report";

            /// <summary>Description of GetBaptismReport.</summary>
            public const string GetBaptismReportDescription = "Returns one page of the live baptism entries of the parish dated in the range, with the register book reference.";

            /// <summary>Summary of PrintBaptismReport.</summary>
            public const string PrintBaptismReportSummary = "Print the baptism report";

            /// <summary>Description of PrintBaptismReport.</summary>
            public const string PrintBaptismReportDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportBaptismReport.</summary>
            public const string ExportBaptismReportSummary = "Export the baptism report";

            /// <summary>Description of ExportBaptismReport.</summary>
            public const string ExportBaptismReportDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetEucharistReport.</summary>
            public const string GetEucharistReportSummary = "Get the holy eucharist report";

            /// <summary>Description of GetEucharistReport.</summary>
            public const string GetEucharistReportDescription = "Returns one page of the live holy eucharist entries of the parish dated in the range, with the register book reference.";

            /// <summary>Summary of PrintEucharistReport.</summary>
            public const string PrintEucharistReportSummary = "Print the holy eucharist report";

            /// <summary>Description of PrintEucharistReport.</summary>
            public const string PrintEucharistReportDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportEucharistReport.</summary>
            public const string ExportEucharistReportSummary = "Export the holy eucharist report";

            /// <summary>Description of ExportEucharistReport.</summary>
            public const string ExportEucharistReportDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetConfirmationReport.</summary>
            public const string GetConfirmationReportSummary = "Get the confirmation report";

            /// <summary>Description of GetConfirmationReport.</summary>
            public const string GetConfirmationReportDescription = "Returns one page of the live confirmation entries of the parish dated in the range, with the register book reference.";

            /// <summary>Summary of PrintConfirmationReport.</summary>
            public const string PrintConfirmationReportSummary = "Print the confirmation report";

            /// <summary>Description of PrintConfirmationReport.</summary>
            public const string PrintConfirmationReportDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportConfirmationReport.</summary>
            public const string ExportConfirmationReportSummary = "Export the confirmation report";

            /// <summary>Description of ExportConfirmationReport.</summary>
            public const string ExportConfirmationReportDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetMatrimonyReport.</summary>
            public const string GetMatrimonyReportSummary = "Get the matrimony report";

            /// <summary>Description of GetMatrimonyReport.</summary>
            public const string GetMatrimonyReportDescription = "Returns one page of the live matrimony entries of the parish dated in the range, with the register book reference.";

            /// <summary>Summary of PrintMatrimonyReport.</summary>
            public const string PrintMatrimonyReportSummary = "Print the matrimony report";

            /// <summary>Description of PrintMatrimonyReport.</summary>
            public const string PrintMatrimonyReportDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportMatrimonyReport.</summary>
            public const string ExportMatrimonyReportSummary = "Export the matrimony report";

            /// <summary>Description of ExportMatrimonyReport.</summary>
            public const string ExportMatrimonyReportDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";

            /// <summary>Summary of GetFuneralReport.</summary>
            public const string GetFuneralReportSummary = "Get the bereavement and funeral report";

            /// <summary>Description of GetFuneralReport.</summary>
            public const string GetFuneralReportDescription = "Returns one page of the live bereavement and funeral entries of the parish dated in the range, with the register book reference.";

            /// <summary>Summary of PrintFuneralReport.</summary>
            public const string PrintFuneralReportSummary = "Print the bereavement and funeral report";

            /// <summary>Description of PrintFuneralReport.</summary>
            public const string PrintFuneralReportDescription = "Returns every matching row with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportFuneralReport.</summary>
            public const string ExportFuneralReportSummary = "Export the bereavement and funeral report";

            /// <summary>Description of ExportFuneralReport.</summary>
            public const string ExportFuneralReportDescription = "Returns every matching row as an .xlsx workbook; more than 20,000 rows answer 422.";
        }

        /// <summary>
        /// Swagger texts of MailingLabelController.
        /// </summary>
        public static class MailingLabel
        {
            /// <summary>Text shown under MailingLabelController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The mailing labels (feature 71): the labels of the families, members, staff, clergy or religious people of the parish in one of the five formats, printed by the browser on Avery 5160 sheets.";

            /// <summary>Summary of GetMailingLabels.</summary>
            public const string GetMailingLabelsSummary = "Get the mailing labels";

            /// <summary>Description of GetMailingLabels.</summary>
            public const string GetMailingLabelsDescription = "Returns the labels of the target in the format, sorted by the name: the addressee and, for formats 1 and 2, the mailing address; a family format gives one label per family and is refused for the staff, the clergy and the religious people; more than 3,000 labels answer 422.";
        }

        /// <summary>
        /// Swagger texts of CustomReportController.
        /// </summary>
        public static class CustomReport
        {
            /// <summary>Text shown under CustomReportController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The custom reports (feature 70): the column catalogue of a report type, the saved reports of the parish, the preview, the run, the print and the Excel export (whitelisted columns, decision P73).";

            /// <summary>Summary of GetCustomReportColumns.</summary>
            public const string GetCustomReportColumnsSummary = "Get the columns of a report type";

            /// <summary>Description of GetCustomReportColumns.</summary>
            public const string GetCustomReportColumnsDescription = "Returns the catalogue columns of a custom report type (1 Member, 2 Staff, 3 Family, 6 Religious Men, 7 Religious Women) by category and order.";

            /// <summary>Summary of GetCustomReports.</summary>
            public const string GetCustomReportsSummary = "Get the custom reports";

            /// <summary>Description of GetCustomReports.</summary>
            public const string GetCustomReportsDescription = "Returns one page of the live custom reports of the parish (search on the prefix of the name or the code; sort name, code, reportType, createdAt).";

            /// <summary>Summary of GetCustomReport.</summary>
            public const string GetCustomReportSummary = "Get a custom report";

            /// <summary>Description of GetCustomReport.</summary>
            public const string GetCustomReportDescription = "Returns the custom report with its chosen columns in order.";

            /// <summary>Summary of PreviewCustomReport.</summary>
            public const string PreviewCustomReportSummary = "Preview a custom report";

            /// <summary>Description of PreviewCustomReport.</summary>
            public const string PreviewCustomReportDescription = "Returns one page of the chosen catalogue columns of the type for the people of the parish (the column names come from the catalogue only, decision P73).";

            /// <summary>Summary of RunCustomReport.</summary>
            public const string RunCustomReportSummary = "Run a custom report";

            /// <summary>Description of RunCustomReport.</summary>
            public const string RunCustomReportDescription = "Returns one page of a saved custom report.";

            /// <summary>Summary of PrintCustomReport.</summary>
            public const string PrintCustomReportSummary = "Print a custom report";

            /// <summary>Description of PrintCustomReport.</summary>
            public const string PrintCustomReportDescription = "Returns every row of the report with the parish letterhead; more than 2,000 rows answer 422.";

            /// <summary>Summary of ExportCustomReport.</summary>
            public const string ExportCustomReportSummary = "Export a custom report";

            /// <summary>Description of ExportCustomReport.</summary>
            public const string ExportCustomReportDescription = "Returns every row of the report as an .xlsx workbook, each column typed (text, date, number); more than 20,000 rows answer 422.";

            /// <summary>Summary of SaveCustomReport.</summary>
            public const string SaveCustomReportSummary = "Save a custom report";

            /// <summary>Description of SaveCustomReport.</summary>
            public const string SaveCustomReportDescription = "Saves the report with its type, name, description and columns; the code (CR/MR/0001) is given by the server.";

            /// <summary>Summary of UpdateCustomReport.</summary>
            public const string UpdateCustomReportSummary = "Update a custom report";

            /// <summary>Description of UpdateCustomReport.</summary>
            public const string UpdateCustomReportDescription = "Replaces the name, the description and the columns of the report; the type stays.";

            /// <summary>Summary of DeleteCustomReport.</summary>
            public const string DeleteCustomReportSummary = "Delete a custom report";

            /// <summary>Description of DeleteCustomReport.</summary>
            public const string DeleteCustomReportDescription = "Deletes (soft delete) the report; its code is never given again.";
        }

        /// <summary>
        /// Swagger text of ParishCongregationController (the read-only Religious Congregations page, decision RC12, shared DPCommon service).
        /// </summary>
        public static class ParishCongregation
        {
            /// <summary>Text shown under the ParishCongregation controller name on the Swagger and Scalar pages.</summary>
            public const string ParishCongregationControllerDescription = "The religious congregations related to the signed-in user's parish (an open Serves In or Entrusted link, a house or a work located in the parish) and the religious serving there (menu Religious Congregations, feature 113): read only.";

            /// <summary>Summary of GetCongregations.</summary>
            public const string GetCongregationsSummary = "Get the congregations of the parish";

            /// <summary>Description of GetCongregations.</summary>
            public const string GetCongregationsDescription = "Returns one page of the active congregations of the diocese related to the signed-in user's parish (an open parish link, a house or a work located in it) with the link, the houses, works and religious serving there (server-side paging, search by name or abbreviation prefix, sort by name, type or link, optional type filter).";

            /// <summary>Summary of GetReligiousServing.</summary>
            public const string GetReligiousServingSummary = "Get the religious serving in the parish";

            /// <summary>Description of GetReligiousServing.</summary>
            public const string GetReligiousServingDescription = "Returns one page of the current assignments of religious to the signed-in user's parish, its institutions or the works located in it: member, congregation, place, role, temporary, start, expected end and status (server-side paging, search by member or congregation prefix, sort, optional type filter).";

            /// <summary>Summary of GetCongregation.</summary>
            public const string GetCongregationSummary = "Get a congregation of the parish";

            /// <summary>Description of GetCongregation.</summary>
            public const string GetCongregationDescription = "Returns the profile of a congregation related to the signed-in user's parish with its houses and works located in the parish; any other congregation is not found.";
        }

        /// <summary>
        /// Swagger text of NewsController.
        /// </summary>
        public static class News
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The news of the signed-in user's parish, with a banner, a gallery and attachments, and, read only, the diocese's news targeted to the parish and the user's role.";

            /// <summary>Summary of GetNewsList.</summary>
            public const string GetNewsListSummary = "List news";

            /// <summary>Description of GetNewsList.</summary>
            public const string GetNewsListDescription = "Returns one page of the news items the signed-in user may see, latest first by default, filtered, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetNewsById.</summary>
            public const string GetNewsByIdSummary = "Get a news item";

            /// <summary>Description of GetNewsById.</summary>
            public const string GetNewsByIdDescription = "Returns one news item the signed-in user may see with its target parishes, audience roles, tags, gallery images and attachments.";

            /// <summary>Summary of GetNewsOptions.</summary>
            public const string GetNewsOptionsSummary = "List news form options";

            /// <summary>Description of GetNewsOptions.</summary>
            public const string GetNewsOptionsDescription = "Returns the categories, the audience roles and (Diocese portal) the parishes the news form offers.";

            /// <summary>Summary of SaveNews.</summary>
            public const string SaveNewsSummary = "Add a news item";

            /// <summary>Description of SaveNews.</summary>
            public const string SaveNewsDescription = "Adds a news item in the signed-in user's parish and returns its identifier.";

            /// <summary>Summary of UpdateNews.</summary>
            public const string UpdateNewsSummary = "Update a news item";

            /// <summary>Description of UpdateNews.</summary>
            public const string UpdateNewsDescription = "Updates a news item of the signed-in user's parish and replaces its audience and tags.";

            /// <summary>Summary of DeleteNews.</summary>
            public const string DeleteNewsSummary = "Delete a news item";

            /// <summary>Description of DeleteNews.</summary>
            public const string DeleteNewsDescription = "Deletes (soft delete) a news item of the signed-in user's parish.";

            /// <summary>Summary of UploadBanner.</summary>
            public const string UploadBannerSummary = "Upload a news banner";

            /// <summary>Description of UploadBanner.</summary>
            public const string UploadBannerDescription = "Stores the banner of a news item (a PNG or JPEG image of at most 5 MB), replacing the previous one.";

            /// <summary>Summary of RemoveBanner.</summary>
            public const string RemoveBannerSummary = "Remove a news banner";

            /// <summary>Description of RemoveBanner.</summary>
            public const string RemoveBannerDescription = "Removes the banner of a news item and its file.";

            /// <summary>Summary of GetBanner.</summary>
            public const string GetBannerSummary = "Get a news banner";

            /// <summary>Description of GetBanner.</summary>
            public const string GetBannerDescription = "Returns the banner of a news item the signed-in user may see as an image file.";

            /// <summary>Summary of UploadFile.</summary>
            public const string UploadFileSummary = "Upload a news file";

            /// <summary>Description of UploadFile.</summary>
            public const string UploadFileDescription = "Stores a gallery image (PNG or JPEG, at most 5 MB, 20 per item) or a PDF attachment (at most 10 MB, 10 per item) of a news item and returns its identifier.";

            /// <summary>Summary of ConvertEventToNews.</summary>
            public const string ConvertEventToNewsSummary = "Convert an event to news";

            /// <summary>Description of ConvertEventToNews.</summary>
            public const string ConvertEventToNewsDescription = "Creates a draft news item from a finished, published event of the caller's scope (title, descriptions, date, audience, banner, gallery and flyer copied; the event is not changed) and returns its identifier, or the news item already made from the event.";

            /// <summary>Summary of DeleteFile.</summary>
            public const string DeleteFileSummary = "Delete a news file";

            /// <summary>Description of DeleteFile.</summary>
            public const string DeleteFileDescription = "Removes a gallery image or attachment of a news item and its file.";

            /// <summary>Summary of GetFile.</summary>
            public const string GetFileSummary = "Get a news file";

            /// <summary>Description of GetFile.</summary>
            public const string GetFileDescription = "Returns a gallery image or attachment of a news item the signed-in user may see.";
        }

        /// <summary>
        /// Swagger text of ChurchEventController.
        /// </summary>
        public static class ChurchEvent
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The events of the signed-in user's parish, and read only the diocese's events targeted to the parish and the user's role: one-day, multi-day and weekly or monthly repeating events with a banner, a gallery and a flyer, and their calendar.";

            /// <summary>Summary of GetEventList.</summary>
            public const string GetEventListSummary = "List events";

            /// <summary>Description of GetEventList.</summary>
            public const string GetEventListDescription = "Returns one page of the events the signed-in user may see (upcoming first or latest first by default), filtered, searched and sorted on the server, with the total count.";

            /// <summary>Summary of GetEventById.</summary>
            public const string GetEventByIdSummary = "Get an event";

            /// <summary>Description of GetEventById.</summary>
            public const string GetEventByIdDescription = "Returns one event the signed-in user may see with its target parishes, audience roles, gallery images, flyer and up to five related upcoming events of the same category.";

            /// <summary>Summary of GetEventOptions.</summary>
            public const string GetEventOptionsSummary = "List event form options";

            /// <summary>Description of GetEventOptions.</summary>
            public const string GetEventOptionsDescription = "Returns the categories, the audience roles and (Diocese portal) the parishes the event form and filters offer.";

            /// <summary>Summary of GetEventCalendar.</summary>
            public const string GetEventCalendarSummary = "Get the event calendar";

            /// <summary>Description of GetEventCalendar.</summary>
            public const string GetEventCalendarDescription = "Returns one row per occurrence (repeating events expanded) of the published events the signed-in user may see between two days at most 62 days apart.";

            /// <summary>Summary of SaveEvent.</summary>
            public const string SaveEventSummary = "Add an event";

            /// <summary>Description of SaveEvent.</summary>
            public const string SaveEventDescription = "Adds an event in the signed-in user's scope and returns its identifier.";

            /// <summary>Summary of UpdateEvent.</summary>
            public const string UpdateEventSummary = "Update an event";

            /// <summary>Description of UpdateEvent.</summary>
            public const string UpdateEventDescription = "Updates an event of the signed-in user's scope and replaces its audience.";

            /// <summary>Summary of DeleteEvent.</summary>
            public const string DeleteEventSummary = "Delete an event";

            /// <summary>Description of DeleteEvent.</summary>
            public const string DeleteEventDescription = "Deletes (soft delete) an event of the signed-in user's scope.";

            /// <summary>Summary of UploadBanner.</summary>
            public const string UploadBannerSummary = "Upload an event banner";

            /// <summary>Description of UploadBanner.</summary>
            public const string UploadBannerDescription = "Stores the banner of an event (a PNG or JPEG image of at most 5 MB), replacing the previous one.";

            /// <summary>Summary of RemoveBanner.</summary>
            public const string RemoveBannerSummary = "Remove an event banner";

            /// <summary>Description of RemoveBanner.</summary>
            public const string RemoveBannerDescription = "Removes the banner of an event and its file.";

            /// <summary>Summary of GetBanner.</summary>
            public const string GetBannerSummary = "Get an event banner";

            /// <summary>Description of GetBanner.</summary>
            public const string GetBannerDescription = "Returns the banner of an event the signed-in user may see as an image file.";

            /// <summary>Summary of UploadFile.</summary>
            public const string UploadFileSummary = "Upload an event file";

            /// <summary>Description of UploadFile.</summary>
            public const string UploadFileDescription = "Stores a gallery image (PNG or JPEG, at most 5 MB, 20 per event) or the flyer (PNG, JPEG or PDF, at most 10 MB, replacing the previous flyer) of an event and returns its identifier.";

            /// <summary>Summary of DeleteFile.</summary>
            public const string DeleteFileSummary = "Delete an event file";

            /// <summary>Description of DeleteFile.</summary>
            public const string DeleteFileDescription = "Removes a gallery image or the flyer of an event and its file.";

            /// <summary>Summary of GetFile.</summary>
            public const string GetFileSummary = "Get an event file";

            /// <summary>Description of GetFile.</summary>
            public const string GetFileDescription = "Returns a gallery image or the flyer of an event the signed-in user may see.";
        }

        /// <summary>Swagger text of StoreCategoryController (menu Administration > Virtual Store, Categories tab).</summary>
        public static class StoreCategory
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The categories of the Virtual Store of the parish (Devotional Items, Books And Resources and so on), kept by the staff with Read/Write on the Virtual Store.";

            /// <summary>Summary of GetStoreCategories.</summary>
            public const string GetStoreCategoriesSummary = "List store categories";

            /// <summary>Description of GetStoreCategories.</summary>
            public const string GetStoreCategoriesDescription = "Returns one page of the Virtual Store categories of the signed-in user's parish with the number of items in each, searched by the start of the name and sorted by name or display order.";

            /// <summary>Summary of GetStoreCategory.</summary>
            public const string GetStoreCategorySummary = "Get a store category";

            /// <summary>Description of GetStoreCategory.</summary>
            public const string GetStoreCategoryDescription = "Returns one Virtual Store category of the signed-in user's parish with the number of its published and total items.";

            /// <summary>Summary of GetStoreCategoryOptions.</summary>
            public const string GetStoreCategoryOptionsSummary = "List store categories in use";

            /// <summary>Description of GetStoreCategoryOptions.</summary>
            public const string GetStoreCategoryOptionsDescription = "Returns the Virtual Store categories in use, for the Category select.";

            /// <summary>Summary of SaveStoreCategory.</summary>
            public const string SaveStoreCategorySummary = "Add a store category";

            /// <summary>Description of SaveStoreCategory.</summary>
            public const string SaveStoreCategoryDescription = "Adds a Virtual Store category to the signed-in user's parish; the name must be new in the parish.";

            /// <summary>Summary of UpdateStoreCategory.</summary>
            public const string UpdateStoreCategorySummary = "Update a store category";

            /// <summary>Description of UpdateStoreCategory.</summary>
            public const string UpdateStoreCategoryDescription = "Updates a Virtual Store category; setting it to not in use hides it and its items from the members.";

            /// <summary>Summary of DeleteStoreCategory.</summary>
            public const string DeleteStoreCategorySummary = "Delete a store category";

            /// <summary>Description of DeleteStoreCategory.</summary>
            public const string DeleteStoreCategoryDescription = "Deletes a Virtual Store category that holds no item, archived ones included.";
        }

        /// <summary>Swagger text of StoreUnitController (menu Master, Unit tab).</summary>
        public static class StoreUnit
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The units of the Virtual Store (Piece, Box and so on): the system units shared by every parish and the units the parish adds, kept by the staff with Read/Write on the Virtual Store.";

            /// <summary>Summary of GetStoreUnits.</summary>
            public const string GetStoreUnitsSummary = "List store units";

            /// <summary>Description of GetStoreUnits.</summary>
            public const string GetStoreUnitsDescription = "Returns one page of the system units and the units of the signed-in user's parish with the number of items that use each, searched by the start of the name and sorted by name, items or status.";

            /// <summary>Summary of GetStoreUnit.</summary>
            public const string GetStoreUnitSummary = "Get a store unit";

            /// <summary>Description of GetStoreUnit.</summary>
            public const string GetStoreUnitDescription = "Returns one Virtual Store unit visible to the signed-in user's parish with the number of items that use it.";

            /// <summary>Summary of SaveStoreUnit.</summary>
            public const string SaveStoreUnitSummary = "Add a store unit";

            /// <summary>Description of SaveStoreUnit.</summary>
            public const string SaveStoreUnitDescription = "Adds a unit to the signed-in user's parish; the name must be new among the system units and the units of the parish.";

            /// <summary>Summary of UpdateStoreUnit.</summary>
            public const string UpdateStoreUnitSummary = "Update a store unit";

            /// <summary>Description of UpdateStoreUnit.</summary>
            public const string UpdateStoreUnitDescription = "Updates a unit of the parish; a system unit cannot be changed and a unit that items use cannot be set to inactive.";

            /// <summary>Summary of DeleteStoreUnit.</summary>
            public const string DeleteStoreUnitSummary = "Delete a store unit";

            /// <summary>Description of DeleteStoreUnit.</summary>
            public const string DeleteStoreUnitDescription = "Deletes a unit of the parish that no item uses; a system unit cannot be deleted.";
        }

        /// <summary>Swagger text of StoreItemController (menu Administration > Virtual Store, Items tab).</summary>
        public static class StoreItem
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The items of the Virtual Store of the parish for the staff: the list with its filters, the item form with its photos and history, the publish status, the quantity, the print and the export. Needs Read/Write on the Virtual Store.";

            /// <summary>Summary of GetStoreItems.</summary>
            public const string GetStoreItemsSummary = "List store items";

            /// <summary>Description of GetStoreItems.</summary>
            public const string GetStoreItemsDescription = "Returns one page of the Virtual Store items of the signed-in user's parish with the category, availability, publish status, featured and stale filters.";

            /// <summary>Summary of GetStoreItem.</summary>
            public const string GetStoreItemSummary = "Get a store item";

            /// <summary>Description of GetStoreItem.</summary>
            public const string GetStoreItemDescription = "Returns one Virtual Store item with its photos, its note for the office and the row version the update must send back.";

            /// <summary>Summary of GetStoreItemOptions.</summary>
            public const string GetStoreItemOptionsSummary = "List item form options";

            /// <summary>Description of GetStoreItemOptions.</summary>
            public const string GetStoreItemOptionsDescription = "Returns the categories in use, the units, the publish statuses and the availabilities for the item form and the filters.";

            /// <summary>Summary of GetStoreItemOverview.</summary>
            public const string GetStoreItemOverviewSummary = "Get the store dashboard";

            /// <summary>Description of GetStoreItemOverview.</summary>
            public const string GetStoreItemOverviewDescription = "Returns the counts of the items by publish status and availability, the items by category and the ten recently updated items for the Virtual Store tab of the staff.";

            /// <summary>Summary of GetStoreItemImage.</summary>
            public const string GetStoreItemImageSummary = "Get a store item photo";

            /// <summary>Description of GetStoreItemImage.</summary>
            public const string GetStoreItemImageDescription = "Returns one photo of a Virtual Store item of the signed-in user's parish as an image file.";

            /// <summary>Summary of GetStoreItemHistory.</summary>
            public const string GetStoreItemHistorySummary = "Get the history of a store item";

            /// <summary>Description of GetStoreItemHistory.</summary>
            public const string GetStoreItemHistoryDescription = "Returns the last 20 changes of a Virtual Store item: created, quantity and publish status, with the user and the reason.";

            /// <summary>Summary of GetStoreItemAnnouncement.</summary>
            public const string GetStoreItemAnnouncementSummary = "Get the announcement text of a store item";

            /// <summary>Description of GetStoreItemAnnouncement.</summary>
            public const string GetStoreItemAnnouncementDescription = "Returns the title, the text and the photo that fill a new parish announcement about a published item; nothing is saved.";

            /// <summary>Summary of PrintStoreItems.</summary>
            public const string PrintStoreItemsSummary = "Print the store items";

            /// <summary>Description of PrintStoreItems.</summary>
            public const string PrintStoreItemsDescription = "Returns the Virtual Store items that match the filters with the parish letterhead, ready to print.";

            /// <summary>Summary of ExportStoreItems.</summary>
            public const string ExportStoreItemsSummary = "Export the store items";

            /// <summary>Description of ExportStoreItems.</summary>
            public const string ExportStoreItemsDescription = "Returns the Virtual Store items that match the filters as an Excel workbook.";

            /// <summary>Summary of SaveStoreItem.</summary>
            public const string SaveStoreItemSummary = "Add a store item";

            /// <summary>Description of SaveStoreItem.</summary>
            public const string SaveStoreItemDescription = "Adds a Virtual Store item as a Draft, or as Published when PublishAfterSave is set; the name must be new in the category and the code in the parish.";

            /// <summary>Summary of SaveStoreItemImage.</summary>
            public const string SaveStoreItemImageSummary = "Add a store item photo";

            /// <summary>Description of SaveStoreItemImage.</summary>
            public const string SaveStoreItemImageDescription = "Stores a JPEG or PNG photo of at most 2 MB for a Virtual Store item (five at most; the first one is the main photo) and returns its identifier.";

            /// <summary>Summary of UpdateStoreItem.</summary>
            public const string UpdateStoreItemSummary = "Update a store item";

            /// <summary>Description of UpdateStoreItem.</summary>
            public const string UpdateStoreItemDescription = "Updates a Virtual Store item; a change made by someone else since the form was read answers 409.";

            /// <summary>Summary of UpdateStoreItemStatus.</summary>
            public const string UpdateStoreItemStatusSummary = "Change the status of store items";

            /// <summary>Description of UpdateStoreItemStatus.</summary>
            public const string UpdateStoreItemStatusDescription = "Publishes, unpublishes, archives, restores, features or unfeatures one item or many ticked items.";

            /// <summary>Summary of UpdateStoreItemQuantity.</summary>
            public const string UpdateStoreItemQuantitySummary = "Update the quantity of a store item";

            /// <summary>Description of UpdateStoreItemQuantity.</summary>
            public const string UpdateStoreItemQuantityDescription = "Sets the quantity of a Virtual Store item, or adds an adjustment to it, with a reason written to the history.";

            /// <summary>Summary of UpdateStoreItemQuantities.</summary>
            public const string UpdateStoreItemQuantitiesSummary = "Update the quantity of many store items";

            /// <summary>Description of UpdateStoreItemQuantities.</summary>
            public const string UpdateStoreItemQuantitiesDescription = "Saves the quantity grid: the new quantity of many Virtual Store items in one transaction.";

            /// <summary>Summary of UpdateStoreItemMainImage.</summary>
            public const string UpdateStoreItemMainImageSummary = "Choose the main photo of a store item";

            /// <summary>Description of UpdateStoreItemMainImage.</summary>
            public const string UpdateStoreItemMainImageDescription = "Makes one photo of a Virtual Store item its main photo.";

            /// <summary>Summary of DeleteStoreItem.</summary>
            public const string DeleteStoreItemSummary = "Delete a store item";

            /// <summary>Description of DeleteStoreItem.</summary>
            public const string DeleteStoreItemDescription = "Deletes a Virtual Store item that is a Draft and was never published; any other item is archived instead.";

            /// <summary>Summary of DeleteStoreItemImage.</summary>
            public const string DeleteStoreItemImageSummary = "Delete a store item photo";

            /// <summary>Description of DeleteStoreItemImage.</summary>
            public const string DeleteStoreItemImageDescription = "Removes a photo of a Virtual Store item and its file; the next photo becomes the main one when the main photo is removed.";
        }

        /// <summary>Swagger text of StoreInventoryController (menu Administration > Virtual Store, the Inventory tab, feature 119).</summary>
        public static class StoreInventory
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The stock ledger of the Virtual Store of the parish for the staff: the stock balance, the history, the movement report and the low stock list with their print and export, and the postings Stock In, Stock Out, Adjustment, bulk adjustment and Reversal. A posted movement is never changed or deleted.";

            /// <summary>Summary of GetStockBalance.</summary>
            public const string GetStockBalanceSummary = "List stock balance";

            /// <summary>Description of GetStockBalance.</summary>
            public const string GetStockBalanceDescription = "Returns one page of the items with their physical stock, low stock level and availability, with search, sort and the category and availability filters.";

            /// <summary>Summary of GetStockSummary.</summary>
            public const string GetStockSummarySummary = "Get stock cards";

            /// <summary>Description of GetStockSummary.</summary>
            public const string GetStockSummaryDescription = "Returns the number of items, the number at or below their low stock level and the number out of stock.";

            /// <summary>Summary of GetStockMovements.</summary>
            public const string GetStockMovementsSummary = "List stock history";

            /// <summary>Description of GetStockMovements.</summary>
            public const string GetStockMovementsDescription = "Returns one page of the stock movements, newest first, with search, sort and the item, category, type and date filters.";

            /// <summary>Summary of GetMovementReport.</summary>
            public const string GetMovementReportSummary = "Get movement report";

            /// <summary>Description of GetMovementReport.</summary>
            public const string GetMovementReportDescription = "Returns, per item, the opening balance, receipts, issues, adjustments, reversals and closing balance of a period, and the totals.";

            /// <summary>Summary of GetLowStock.</summary>
            public const string GetLowStockSummary = "List low stock";

            /// <summary>Description of GetLowStock.</summary>
            public const string GetLowStockDescription = "Returns one page of the items at or below their low stock level, the out of stock items included.";

            /// <summary>Summary of GetStockItemOptions.</summary>
            public const string GetStockItemOptionsSummary = "List stock item options";

            /// <summary>Description of GetStockItemOptions.</summary>
            public const string GetStockItemOptionsDescription = "Returns at most 50 items that are not archived for the item select of the stock forms.";

            /// <summary>Summary of PrintStockBalance.</summary>
            public const string PrintStockBalanceSummary = "Print stock balance";

            /// <summary>Description of PrintStockBalance.</summary>
            public const string PrintStockBalanceDescription = "Returns the stock balance that matches the filters with the letterhead, ready to print.";

            /// <summary>Summary of ExportStockBalance.</summary>
            public const string ExportStockBalanceSummary = "Export stock balance";

            /// <summary>Description of ExportStockBalance.</summary>
            public const string ExportStockBalanceDescription = "Returns the stock balance that matches the filters as an Excel workbook.";

            /// <summary>Summary of PrintStockMovements.</summary>
            public const string PrintStockMovementsSummary = "Print stock history";

            /// <summary>Description of PrintStockMovements.</summary>
            public const string PrintStockMovementsDescription = "Returns the stock history that matches the filters with the letterhead, ready to print.";

            /// <summary>Summary of ExportStockMovements.</summary>
            public const string ExportStockMovementsSummary = "Export stock history";

            /// <summary>Description of ExportStockMovements.</summary>
            public const string ExportStockMovementsDescription = "Returns the stock history that matches the filters as an Excel workbook.";

            /// <summary>Summary of PrintLowStock.</summary>
            public const string PrintLowStockSummary = "Print low stock";

            /// <summary>Description of PrintLowStock.</summary>
            public const string PrintLowStockDescription = "Returns the low stock list with the letterhead, ready to print.";

            /// <summary>Summary of ExportLowStock.</summary>
            public const string ExportLowStockSummary = "Export low stock";

            /// <summary>Description of ExportLowStock.</summary>
            public const string ExportLowStockDescription = "Returns the low stock list as an Excel workbook.";

            /// <summary>Summary of SaveStockIn.</summary>
            public const string SaveStockInSummary = "Post stock in";

            /// <summary>Description of SaveStockIn.</summary>
            public const string SaveStockInDescription = "Posts a Stock In (a purchase or a donation) of one item; a repeated submission key posts nothing twice.";

            /// <summary>Summary of SaveStockOut.</summary>
            public const string SaveStockOutSummary = "Post stock out";

            /// <summary>Description of SaveStockOut.</summary>
            public const string SaveStockOutDescription = "Posts a Stock Out (damage, loss, internal use or free distribution) of one item; the quantity cannot exceed the physical stock.";

            /// <summary>Summary of SaveAdjustment.</summary>
            public const string SaveAdjustmentSummary = "Post adjustment";

            /// <summary>Description of SaveAdjustment.</summary>
            public const string SaveAdjustmentDescription = "Posts an Adjustment to the counted quantity of one item with a required reason; the difference is recorded.";

            /// <summary>Summary of SaveBulkStockIn.</summary>
            public const string SaveBulkStockInSummary = "Post bulk stock in";

            /// <summary>Description of SaveBulkStockIn.</summary>
            public const string SaveBulkStockInDescription = "Posts a Stock In (a purchase or a donation) of many items at once, all or none; a repeated submission key posts nothing twice.";

            /// <summary>Summary of SaveBulkAdjustment.</summary>
            public const string SaveBulkAdjustmentSummary = "Post bulk adjustment";

            /// <summary>Description of SaveBulkAdjustment.</summary>
            public const string SaveBulkAdjustmentDescription = "Posts the counted quantity of many items at once, one Adjustment movement for each changed item.";

            /// <summary>Summary of ReverseMovement.</summary>
            public const string ReverseMovementSummary = "Reverse movement";

            /// <summary>Description of ReverseMovement.</summary>
            public const string ReverseMovementDescription = "Posts a linked Reversal of a movement that is not a reversal and not yet reversed, with a required reason.";
        }

        /// <summary>Swagger text of StoreCatalogController (menu Administration > Virtual Store, the member page).</summary>
        public static class StoreCatalog
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Virtual Store as the members see it: the banner with the hours and contact, the published items with their quantity and status, and their photos. Information only; nothing can be bought.";

            /// <summary>Summary of GetCatalogBanner.</summary>
            public const string GetCatalogBannerSummary = "Get the store banner";

            /// <summary>Description of GetCatalogBanner.</summary>
            public const string GetCatalogBannerDescription = "Returns the store name, contact, notice and opening hours; answered while the store is switched off too, so the page can say it is not available.";

            /// <summary>Summary of GetCatalogItems.</summary>
            public const string GetCatalogItemsSummary = "List catalogue items";

            /// <summary>Description of GetCatalogItems.</summary>
            public const string GetCatalogItemsDescription = "Returns one page of the published items of the categories in use, with the quantity and the price only as the store settings allow.";

            /// <summary>Summary of GetCatalogItem.</summary>
            public const string GetCatalogItemSummary = "Get a catalogue item";

            /// <summary>Description of GetCatalogItem.</summary>
            public const string GetCatalogItemDescription = "Returns one published item with its full description and photos.";

            /// <summary>Summary of GetCatalogHighlights.</summary>
            public const string GetCatalogHighlightsSummary = "List featured and new items";

            /// <summary>Description of GetCatalogHighlights.</summary>
            public const string GetCatalogHighlightsDescription = "Returns the featured items and the new arrivals, at most twelve of each.";

            /// <summary>Summary of GetCatalogOptions.</summary>
            public const string GetCatalogOptionsSummary = "List catalogue categories";

            /// <summary>Description of GetCatalogOptions.</summary>
            public const string GetCatalogOptionsDescription = "Returns the categories that hold a published item, with the number of items.";

            /// <summary>Summary of GetCatalogImage.</summary>
            public const string GetCatalogImageSummary = "Get a catalogue item photo";

            /// <summary>Description of GetCatalogImage.</summary>
            public const string GetCatalogImageDescription = "Returns one photo of a published item as an image file.";
        }

        /// <summary>Swagger text of StoreSettingController (the Store Settings tab of the Virtual Store page).</summary>
        public static class StoreSetting
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Virtual Store settings of the parish: switching the store on or off, its name, contact, opening hours, notice, and whether members see the prices and the exact quantity. The Admin by default.";

            /// <summary>Summary of GetStoreSetting.</summary>
            public const string GetStoreSettingSummary = "Get the store settings";

            /// <summary>Description of GetStoreSetting.</summary>
            public const string GetStoreSettingDescription = "Returns the Virtual Store settings of the parish with the seven opening hours; a parish that never saved them gets the defaults.";

            /// <summary>Summary of SaveStoreSetting.</summary>
            public const string SaveStoreSettingSummary = "Save the store settings";

            /// <summary>Description of SaveStoreSetting.</summary>
            public const string SaveStoreSettingDescription = "Saves the Virtual Store settings and the opening hours of the parish; turning the store off never deletes items.";
        }

        /// <summary>Swagger text of StoreSaleController (menu Administration > Virtual Store, the Sales tab, feature 120).</summary>
        public static class StoreSale
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The physical sales of the Virtual Store for the parish office: the sales history and its export, the receipt of a sale, the summary cards, the options of the New Sale form (settings, items and members) and the sale itself with its discount, tax and payments. Every sale takes its stock from the inventory ledger.";

            /// <summary>Summary of GetSales.</summary>
            public const string GetSalesSummary = "List sales";

            /// <summary>Description of GetSales.</summary>
            public const string GetSalesDescription = "Returns one page of the sales of the parish with search, sort and the day, payment method, status and member filters.";

            /// <summary>Summary of GetSale.</summary>
            public const string GetSaleSummary = "Get a sale";

            /// <summary>Description of GetSale.</summary>
            public const string GetSaleDescription = "Returns one sale found by identifier or receipt number with its lines, payments, returns and the store details of the receipt.";

            /// <summary>Summary of GetSalesSummary.</summary>
            public const string GetSalesSummarySummary = "Get sales cards";

            /// <summary>Description of GetSalesSummary.</summary>
            public const string GetSalesSummaryDescription = "Returns the number of sales, gross sales, discounts, tax, total, returns and net sales of a period of parish-local days.";

            /// <summary>Summary of GetSaleOptions.</summary>
            public const string GetSaleOptionsSummary = "Get sale options";

            /// <summary>Description of GetSaleOptions.</summary>
            public const string GetSaleOptionsDescription = "Returns the tax rate, currency, receipt prefix, return period and the highest discount the signed-in role may give.";

            /// <summary>Summary of SearchSaleItems.</summary>
            public const string SearchSaleItemsSummary = "Search items to sell";

            /// <summary>Description of SearchSaleItems.</summary>
            public const string SearchSaleItemsDescription = "Returns at most 30 items that are not archived and have a price, for the item search of the New Sale form.";

            /// <summary>Summary of SearchSaleMembers.</summary>
            public const string SearchSaleMembersSummary = "Search members";

            /// <summary>Description of SearchSaleMembers.</summary>
            public const string SearchSaleMembersDescription = "Returns at most 20 members of the parish whose name, phone or e-mail address starts with the search.";

            /// <summary>Summary of ExportSales.</summary>
            public const string ExportSalesSummary = "Export sales";

            /// <summary>Description of ExportSales.</summary>
            public const string ExportSalesDescription = "Returns the sales that match the filters as an Excel workbook with the letterhead of the parish.";

            /// <summary>Summary of SaveSale.</summary>
            public const string SaveSaleSummary = "Save a sale";

            /// <summary>Description of SaveSale.</summary>
            public const string SaveSaleDescription = "Completes a sale: checks the items, stock, discount limit and payments, numbers the receipt and posts the Sale movements in one transaction; a repeated submission key answers the first sale.";
        }

        /// <summary>Swagger text of StoreSaleSettingController (menu Administration > Virtual Store, the Sales Settings page, feature 118).</summary>
        public static class StoreSaleSetting
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The sales settings of the Virtual Store for the administrator: the tax rate, the receipt numbering and footer, the return period and the discount limit of the staff.";

            /// <summary>Summary of GetSalesSettings.</summary>
            public const string GetSalesSettingsSummary = "Get sales settings";

            /// <summary>Description of GetSalesSettings.</summary>
            public const string GetSalesSettingsDescription = "Returns the sales settings of the parish; a parish that never saved them gets the defaults.";

            /// <summary>Summary of SaveSalesSettings.</summary>
            public const string SaveSalesSettingsSummary = "Save sales settings";

            /// <summary>Description of SaveSalesSettings.</summary>
            public const string SaveSalesSettingsDescription = "Saves the tax rate, receipt prefix and footer, return period and staff discount limit of the parish.";
        }

        /// <summary>Swagger text of StoreReturnController (menu Administration > Virtual Store, the Returns tab, feature 121).</summary>
        public static class StoreReturn
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The returns and refunds of the Virtual Store for the people who approve them: the returns list and its export, one return, the sale a return starts from and the return itself with its refund record. Returned units go back to the stock unless they are marked damaged.";

            /// <summary>Summary of GetReturns.</summary>
            public const string GetReturnsSummary = "List returns";

            /// <summary>Description of GetReturns.</summary>
            public const string GetReturnsDescription = "Returns one page of the returns of the parish with search, sort and the day and sale filters, and the totals of every matching return.";

            /// <summary>Summary of GetReturn.</summary>
            public const string GetReturnSummary = "Get a return";

            /// <summary>Description of GetReturn.</summary>
            public const string GetReturnDescription = "Returns one return with its lines.";

            /// <summary>Summary of GetSaleForReturn.</summary>
            public const string GetSaleForReturnSummary = "Find a sale to return";

            /// <summary>Description of GetSaleForReturn.</summary>
            public const string GetSaleForReturnDescription = "Returns the sale found by identifier or receipt number with its lines and what was already returned.";

            /// <summary>Summary of ExportReturns.</summary>
            public const string ExportReturnsSummary = "Export returns";

            /// <summary>Description of ExportReturns.</summary>
            public const string ExportReturnsDescription = "Returns the returns that match the filters as an Excel workbook with the letterhead of the parish.";

            /// <summary>Summary of SaveReturn.</summary>
            public const string SaveReturnSummary = "Save a return";

            /// <summary>Description of SaveReturn.</summary>
            public const string SaveReturnDescription = "Records a return and its refund within the return period, restocks the units that are not damaged and keeps the user as the approver; a repeated submission key answers the first return.";
        }

        /// <summary>Swagger text of StoreShopController (menu Administration > Virtual Store, the member tabs Shop, My Cart, My Orders, My Receipts and My Returns, feature 124).</summary>
        public static class StoreShop
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The member shopping of the Virtual Store: the shop options, the cart, placing an order that reserves the stock for pickup, and the orders, receipts and returns of the signed-in member. A member sees only their own rows, and every change is refused while ordering is switched off.";

            /// <summary>Summary of GetShopOptions.</summary>
            public const string GetShopOptionsSummary = "Get shop options";

            /// <summary>Description of GetShopOptions.</summary>
            public const string GetShopOptionsDescription = "Returns whether ordering is on, whether the signed-in user has a member profile, the hold time, the limits, the tax rate and the number of cart lines.";

            /// <summary>Summary of GetCart.</summary>
            public const string GetCartSummary = "Get my cart";

            /// <summary>Description of GetCart.</summary>
            public const string GetCartDescription = "Returns the cart lines of the signed-in member with the current price, the available stock and the problem of each line, and the totals with tax.";

            /// <summary>Summary of SaveCartLine.</summary>
            public const string SaveCartLineSummary = "Save a cart line";

            /// <summary>Description of SaveCartLine.</summary>
            public const string SaveCartLineDescription = "Adds an item to the cart, changes its quantity or removes it (quantity 0); refused while ordering is off.";

            /// <summary>Summary of ClearCart.</summary>
            public const string ClearCartSummary = "Clear my cart";

            /// <summary>Description of ClearCart.</summary>
            public const string ClearCartDescription = "Removes every line of the cart of the signed-in member; refused while ordering is off.";

            /// <summary>Summary of PlaceOrder.</summary>
            public const string PlaceOrderSummary = "Place an order";

            /// <summary>Description of PlaceOrder.</summary>
            public const string PlaceOrderDescription = "Turns the cart into an order for pickup, saves the prices and tax, reserves the available stock for the hold time and clears the cart in one transaction; a repeated submission key answers the first order.";

            /// <summary>Summary of GetMyOrders.</summary>
            public const string GetMyOrdersSummary = "List my orders";

            /// <summary>Description of GetMyOrders.</summary>
            public const string GetMyOrdersDescription = "Returns one page of the orders of the signed-in member with search, sort and the status filter.";

            /// <summary>Summary of GetMyOrder.</summary>
            public const string GetMyOrderSummary = "Get my order";

            /// <summary>Description of GetMyOrder.</summary>
            public const string GetMyOrderDescription = "Returns one order of the signed-in member with its lines and status history; another member's order is not found.";

            /// <summary>Summary of CancelMyOrder.</summary>
            public const string CancelMyOrderSummary = "Cancel my order";

            /// <summary>Description of CancelMyOrder.</summary>
            public const string CancelMyOrderDescription = "Cancels an order of the signed-in member that is New or Confirmed and releases its reserved stock.";

            /// <summary>Summary of GetMyReceipts.</summary>
            public const string GetMyReceiptsSummary = "List my receipts";

            /// <summary>Description of GetMyReceipts.</summary>
            public const string GetMyReceiptsDescription = "Returns one page of the sales of which the signed-in member is the buyer, with search by receipt number and sort.";

            /// <summary>Summary of GetMyReceipt.</summary>
            public const string GetMyReceiptSummary = "Get my receipt";

            /// <summary>Description of GetMyReceipt.</summary>
            public const string GetMyReceiptDescription = "Returns one sale of the signed-in member with its lines, payments and returns; another member's sale is not found.";

            /// <summary>Summary of GetMyReturns.</summary>
            public const string GetMyReturnsSummary = "List my returns";

            /// <summary>Description of GetMyReturns.</summary>
            public const string GetMyReturnsDescription = "Returns one page of the returns of the sales of the signed-in member, with search and sort.";

            /// <summary>Summary of GetDeliveryFee.</summary>
            public const string GetDeliveryFeeSummary = "Get the delivery fee";

            /// <summary>Description of GetDeliveryFee.</summary>
            public const string GetDeliveryFeeDescription = "Returns the delivery zone, the fee and the totals of the cart of the signed-in member for a ZIP code, so the cart can show them before the order is placed; refused when delivery is off or no zone covers the ZIP code.";

            /// <summary>Summary of GetMyDeliveryZones.</summary>
            public const string GetMyDeliveryZonesSummary = "List delivery zones";

            /// <summary>Description of GetMyDeliveryZones.</summary>
            public const string GetMyDeliveryZonesDescription = "Returns the active delivery zones of the parish with their ZIP prefixes, fees and free-above amounts; empty while delivery is not available.";
        }

        /// <summary>Swagger text of StoreOrderController (menu Administration > Virtual Store, the Orders tab, feature 123).</summary>
        public static class StoreOrder
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The order queue of the Virtual Store for the parish office: the orders list and its export, one order, the cards by status, the steps Confirmed, Packed and Ready For Pickup, the completion at pickup that creates the receipt, the cancellation and the extension of a hold.";

            /// <summary>Summary of GetOrders.</summary>
            public const string GetOrdersSummary = "List orders";

            /// <summary>Description of GetOrders.</summary>
            public const string GetOrdersDescription = "Returns one page of the orders of the parish with search, sort and the status, day, member and expiring filters.";

            /// <summary>Summary of GetOrder.</summary>
            public const string GetOrderSummary = "Get an order";

            /// <summary>Description of GetOrder.</summary>
            public const string GetOrderDescription = "Returns one order with its member, lines, status history and reservations.";

            /// <summary>Summary of GetOrderSummary.</summary>
            public const string GetOrderSummarySummary = "Get order cards";

            /// <summary>Description of GetOrderSummary.</summary>
            public const string GetOrderSummaryDescription = "Returns the number of orders by status, the open orders and the open orders that expire within 24 hours.";

            /// <summary>Summary of ExportOrders.</summary>
            public const string ExportOrdersSummary = "Export orders";

            /// <summary>Description of ExportOrders.</summary>
            public const string ExportOrdersDescription = "Returns the orders that match the filters as an Excel workbook with the letterhead of the parish.";

            /// <summary>Summary of ChangeOrderStatus.</summary>
            public const string ChangeOrderStatusSummary = "Change an order status";

            /// <summary>Description of ChangeOrderStatus.</summary>
            public const string ChangeOrderStatusDescription = "Moves an order forward to Confirmed, Packed or Ready For Pickup and writes the status history.";

            /// <summary>Summary of CompleteOrder.</summary>
            public const string CompleteOrderSummary = "Complete an order";

            /// <summary>Description of CompleteOrder.</summary>
            public const string CompleteOrderDescription = "Completes an order at pickup: checks the payments, creates the receipt with the saved prices, posts the Sale movements and fulfils the reservations in one transaction; a repeated submission key answers the first receipt.";

            /// <summary>Summary of CancelOrder.</summary>
            public const string CancelOrderSummary = "Cancel an order";

            /// <summary>Description of CancelOrder.</summary>
            public const string CancelOrderDescription = "Cancels an order that is not completed, with a required reason, and releases its reserved stock.";

            /// <summary>Summary of ExtendOrder.</summary>
            public const string ExtendOrderSummary = "Extend an order hold";

            /// <summary>Description of ExtendOrder.</summary>
            public const string ExtendOrderDescription = "Adds hours to the end of the hold of an open order and of its reservations.";
        }

        /// <summary>Swagger text of StoreDeliveryController (menu Administration > Virtual Store, the Delivery tab, feature 125).</summary>
        public static class StoreDelivery
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The delivery of the Virtual Store for the parish office: the delivery zones, the delivery queue and one delivery with its address, and the steps pack, ship with carrier and tracking number, out for delivery, delivered with the payment, delivery failed and return to the parish.";

            /// <summary>Summary of GetDeliveryZones.</summary>
            public const string GetDeliveryZonesSummary = "List delivery zones";

            /// <summary>Description of GetDeliveryZones.</summary>
            public const string GetDeliveryZonesDescription = "Returns one page of the delivery zones of the parish with the number of open orders of each, with search, sort and the active filter.";

            /// <summary>Summary of GetDeliveryZone.</summary>
            public const string GetDeliveryZoneSummary = "Get a delivery zone";

            /// <summary>Description of GetDeliveryZone.</summary>
            public const string GetDeliveryZoneDescription = "Returns one delivery zone with its ZIP prefixes, fee and free-above amount.";

            /// <summary>Summary of SaveDeliveryZone.</summary>
            public const string SaveDeliveryZoneSummary = "Save a delivery zone";

            /// <summary>Description of SaveDeliveryZone.</summary>
            public const string SaveDeliveryZoneDescription = "Adds a delivery zone, or changes it when the zone is given; refuses a ZIP prefix that belongs to another zone and a name that another live zone uses.";

            /// <summary>Summary of DeleteDeliveryZone.</summary>
            public const string DeleteDeliveryZoneSummary = "Delete a delivery zone";

            /// <summary>Description of DeleteDeliveryZone.</summary>
            public const string DeleteDeliveryZoneDescription = "Deletes a delivery zone; refused while an open delivery order uses it, and a zone that orders used is marked deleted instead of removed.";

            /// <summary>Summary of GetDeliveries.</summary>
            public const string GetDeliveriesSummary = "List deliveries";

            /// <summary>Description of GetDeliveries.</summary>
            public const string GetDeliveriesDescription = "Returns one page of the delivery orders of the parish with the city and ZIP code only, with search by order number or recipient name, sort, the status, zone and day filters, and the cards by status.";

            /// <summary>Summary of GetDelivery.</summary>
            public const string GetDeliverySummary = "Get a delivery";

            /// <summary>Description of GetDelivery.</summary>
            public const string GetDeliveryDescription = "Returns one delivery order with the member, the full address, the shipment, the lines and the delivery history; a pickup order is not found.";

            /// <summary>Summary of GetDeliveryReport.</summary>
            public const string GetDeliveryReportSummary = "Get delivery report";

            /// <summary>Description of GetDeliveryReport.</summary>
            public const string GetDeliveryReportDescription = "Returns the delivery orders placed in a range of days by status, by zone and by carrier, with the delivery fees and the average hours to deliver.";

            /// <summary>Summary of PackDelivery.</summary>
            public const string PackDeliverySummary = "Pack a delivery";

            /// <summary>Description of PackDelivery.</summary>
            public const string PackDeliveryDescription = "Moves a New or Confirmed delivery order to Packed.";

            /// <summary>Summary of ShipDelivery.</summary>
            public const string ShipDeliverySummary = "Ship a delivery";

            /// <summary>Description of ShipDelivery.</summary>
            public const string ShipDeliveryDescription = "Ships a Packed delivery order with its carrier and tracking number, deducts the stock and fulfils the reservations in one transaction.";

            /// <summary>Summary of MarkOutForDelivery.</summary>
            public const string MarkOutForDeliverySummary = "Mark out for delivery";

            /// <summary>Description of MarkOutForDelivery.</summary>
            public const string MarkOutForDeliveryDescription = "Moves a Shipped order, or an order whose delivery failed, to Out For Delivery.";

            /// <summary>Summary of MarkDelivered.</summary>
            public const string MarkDeliveredSummary = "Mark a delivery as delivered";

            /// <summary>Description of MarkDelivered.</summary>
            public const string MarkDeliveredDescription = "Records the hand-over of a delivery order and the payment received on delivery, creates the receipt once with the delivery fee as a fee line, and moves the order to Delivered; a repeated submission key answers the first receipt.";

            /// <summary>Summary of MarkDeliveryFailed.</summary>
            public const string MarkDeliveryFailedSummary = "Mark a delivery as failed";

            /// <summary>Description of MarkDeliveryFailed.</summary>
            public const string MarkDeliveryFailedDescription = "Records that the delivery of a Shipped or Out For Delivery order failed, with a required reason that only the staff sees.";

            /// <summary>Summary of ReturnDeliveryToParish.</summary>
            public const string ReturnDeliveryToParishSummary = "Return a delivery to the parish";

            /// <summary>Description of ReturnDeliveryToParish.</summary>
            public const string ReturnDeliveryToParishDescription = "Returns a delivery order whose delivery failed to the parish: the quantities go back in stock except for the items marked damaged, which need a note.";
        }

        /// <summary>Swagger text of StoreOrderSettingController (menu Administration > Virtual Store, the Order Settings page, feature 118).</summary>
        public static class StoreOrderSetting
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The order settings of the Virtual Store for the administrator: whether members may order, how long an order is held, the limits per member and order and the pickup instructions.";

            /// <summary>Summary of GetOrderSettings.</summary>
            public const string GetOrderSettingsSummary = "Get order settings";

            /// <summary>Description of GetOrderSettings.</summary>
            public const string GetOrderSettingsDescription = "Returns the order settings of the parish; a parish that never saved them gets the defaults with ordering off.";

            /// <summary>Summary of SaveOrderSettings.</summary>
            public const string SaveOrderSettingsSummary = "Save order settings";

            /// <summary>Description of SaveOrderSettings.</summary>
            public const string SaveOrderSettingsDescription = "Saves whether members may order, the hold time, the open orders and lines limits and the pickup instructions of the parish.";
        }

        /// <summary>Swagger text of StoreSalesReportController (menu Administration > Virtual Store, the Reports tab, feature 122).</summary>
        public static class StoreSalesReport
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The financial reports of the Virtual Store for the people who approve refunds: the daily sales, the item sales and the payment summary of a period, with their Excel exports.";

            /// <summary>Summary of GetDailySales.</summary>
            public const string GetDailySalesSummary = "Get daily sales";

            /// <summary>Description of GetDailySales.</summary>
            public const string GetDailySalesDescription = "Returns one page of days with the sales, discounts, tax, total, returns and net sales, and the totals of the period (at most 366 days).";

            /// <summary>Summary of GetItemSales.</summary>
            public const string GetItemSalesSummary = "Get item sales";

            /// <summary>Description of GetItemSales.</summary>
            public const string GetItemSalesDescription = "Returns one page of items with the quantity sold, returned and net and the net amount of a period, with search, sort and the category filter.";

            /// <summary>Summary of GetPaymentSummary.</summary>
            public const string GetPaymentSummarySummary = "Get payment summary";

            /// <summary>Description of GetPaymentSummary.</summary>
            public const string GetPaymentSummaryDescription = "Returns for each payment method the payments, the amount received, the refunds and the net of a period, with the totals.";

            /// <summary>Summary of ExportDailySales.</summary>
            public const string ExportDailySalesSummary = "Export daily sales";

            /// <summary>Description of ExportDailySales.</summary>
            public const string ExportDailySalesDescription = "Returns the daily sales report as an Excel workbook with a totals row.";

            /// <summary>Summary of ExportItemSales.</summary>
            public const string ExportItemSalesSummary = "Export item sales";

            /// <summary>Description of ExportItemSales.</summary>
            public const string ExportItemSalesDescription = "Returns the item sales report as an Excel workbook with a totals row.";

            /// <summary>Summary of ExportPaymentSummary.</summary>
            public const string ExportPaymentSummarySummary = "Export payment summary";

            /// <summary>Description of ExportPaymentSummary.</summary>
            public const string ExportPaymentSummaryDescription = "Returns the payment summary as an Excel workbook with a totals row.";
        }

        /// <summary>Swagger text of the member payment actions of StoreShopController (Virtual Store, the member tabs, feature 124).</summary>
        public static class StoreShopPayment
        {
            /// <summary>Summary of StartPayment.</summary>
            public const string StartPaymentSummary = "Start payment";

            /// <summary>Description of StartPayment.</summary>
            public const string StartPaymentDescription = "Starts the online payment of an order of the signed-in member and returns the address of the provider's hosted payment page; the amount is the stored order total and the card is entered only on the provider's page.";

            /// <summary>Summary of PayOrder.</summary>
            public const string PayOrderSummary = "Pay order";

            /// <summary>Description of PayOrder.</summary>
            public const string PayOrderDescription = "Takes the payment of an order of the signed-in member with the card or bank account typed on the checkout page: the details go to the payment provider server to server, are never stored, and the stored order total is charged.";

            /// <summary>Summary of GetPaymentStatus.</summary>
            public const string GetPaymentStatusSummary = "Get payment status";

            /// <summary>Description of GetPaymentStatus.</summary>
            public const string GetPaymentStatusDescription = "Returns the payment status of an order of the signed-in member: paid, awaiting, being confirmed, failed or refunded, with the end of the hold; no gateway data.";

            /// <summary>Summary of ConfirmReturn.</summary>
            public const string ConfirmReturnSummary = "Confirm payment return";

            /// <summary>Description of ConfirmReturn.</summary>
            public const string ConfirmReturnDescription = "Reads the signed return of the provider's hosted page as a hint and returns the payment status from the server; it never marks an order paid.";
        }

        /// <summary>Swagger text of StorePaymentOfficeController (menu Administration > Virtual Store, the Online Payment tab, feature 126).</summary>
        public static class StorePaymentOffice
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The online payments of the Virtual Store for the parish office: the payment settings and merchant account, the payments queue with its detail and report, and the refunds of cancelled paid orders and returns.";

            /// <summary>Summary of GetPaymentSettings.</summary>
            public const string GetPaymentSettingsSummary = "Get payment settings";

            /// <summary>Description of GetPaymentSettings.</summary>
            public const string GetPaymentSettingsDescription = "Returns whether online payment is on, the hold time and the merchant account status; the merchant key is never returned.";

            /// <summary>Summary of SavePaymentSettings.</summary>
            public const string SavePaymentSettingsSummary = "Save payment settings";

            /// <summary>Description of SavePaymentSettings.</summary>
            public const string SavePaymentSettingsDescription = "Saves whether online payment is on, whether pay at pickup stays allowed and the hold time of an unpaid online order; turning it on needs a ready merchant account.";

            /// <summary>Summary of SavePaymentAccount.</summary>
            public const string SavePaymentAccountSummary = "Save MattMoney settings";

            /// <summary>Description of SavePaymentAccount.</summary>
            public const string SavePaymentAccountDescription = "Saves MattMoney's organization id, the organization key and application key (stored encrypted, never returned; an empty key keeps the stored one) and the accepted methods; the API checks a new organization key with MattMoney.";

            /// <summary>Summary of GetPaymentAccount.</summary>
            public const string GetPaymentAccountSummary = "Get MattMoney settings";

            /// <summary>Description of GetPaymentAccount.</summary>
            public const string GetPaymentAccountDescription = "Returns MattMoney's organization id, whether the organization key and the application key are saved and which methods the parish takes; never a key.";

            /// <summary>Summary of GetPayments.</summary>
            public const string GetPaymentsSummary = "Get payments";

            /// <summary>Description of GetPayments.</summary>
            public const string GetPaymentsDescription = "Returns one page of the online payments with search by order or payment number or member name, filters by status and day, sort, and the cards.";

            /// <summary>Summary of GetPayment.</summary>
            public const string GetPaymentSummary = "Get payment";

            /// <summary>Description of GetPayment.</summary>
            public const string GetPaymentDescription = "Returns one online payment with its provider events, refunds and history; no raw body and no card data.";

            /// <summary>Summary of GetPaymentReport.</summary>
            public const string GetPaymentReportSummary = "Get payment report";

            /// <summary>Description of GetPaymentReport.</summary>
            public const string GetPaymentReportDescription = "Returns the online payments by day for a period: paid, refunded, net and failed, with the totals.";

            /// <summary>Summary of ExportPayments.</summary>
            public const string ExportPaymentsSummary = "Export payments";

            /// <summary>Description of ExportPayments.</summary>
            public const string ExportPaymentsDescription = "Returns the online payments that match the filters as an Excel file.";

            /// <summary>Summary of RequestRefund.</summary>
            public const string RequestRefundSummary = "Request refund";

            /// <summary>Description of RequestRefund.</summary>
            public const string RequestRefundDescription = "Requests a refund of a cancelled paid order or of a return and sends it to the payment gateway; it needs Read/Write on the payments and on the returns.";

            /// <summary>Summary of RetryRefund.</summary>
            public const string RetryRefundSummary = "Retry refund";

            /// <summary>Description of RetryRefund.</summary>
            public const string RetryRefundDescription = "Sends a failed or manual pending refund to the payment gateway again; it needs Read/Write on the payments and on the returns.";

            /// <summary>Summary of MarkRefundDone.</summary>
            public const string MarkRefundDoneSummary = "Mark refund done";

            /// <summary>Description of MarkRefundDone.</summary>
            public const string MarkRefundDoneDescription = "Closes a refund the office made by hand in the payment provider admin by typing its reference; it needs Read/Write on the payments and on the returns.";
        }

        /// <summary>Swagger text of StorePaymentWebhookController (the anonymous MattMoney webhook).</summary>
        public static class StorePaymentWebhook
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The MattMoney webhook of the Virtual Store: the final word on a bank debit, a void, a refund, a return or a dispute. It has no sign-in; a secret key in the URL and the Organization Key in the body are its controls.";

            /// <summary>Summary of Webhook.</summary>
            public const string WebhookSummary = "Receive MattMoney webhook";

            /// <summary>Description of Webhook.</summary>
            public const string WebhookDescription = "Receives a MattMoney transaction event named by its TransRefID; the key query value must match the secret of the store; it is applied once through the payment procedure and the stored amount decides.";
        }

        /// <summary>Swagger text of StorePaymentCallbackController (the anonymous callback of the payment provider).</summary>
        public static class StorePaymentCallback
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The callback of the payment provider: signed events about online payments. It has no sign-in; the signature of the request body is its only control.";

            /// <summary>Summary of Callback.</summary>
            public const string CallbackSummary = "Receive payment callback";

            /// <summary>Description of Callback.</summary>
            public const string CallbackDescription = "Receives a payment event of the provider, signed in the X-Payment-Signature header over the raw body; it is applied once, a repeat is answered as already received, and the stored amount decides.";
        }

        /// <summary>
        /// Swagger texts of InstitutionReportController (Institutions phase IN4).
        /// </summary>
        public static class InstitutionReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Institutions report and the Institutions dashboard card of the Parish portal, in the scope of the token: paged, searched and sorted on the server, read only.";

            /// <summary>Summary of GetInstitutionReport.</summary>
            public const string GetInstitutionReportSummary = "Institutions report";

            /// <summary>Description of GetInstitutionReport.</summary>
            public const string GetInstitutionReportDescription = "Returns one page of the institutions of the scope with their type, owner, diocese, located-in parish, head, current staff, staff who can sign in, dates and status.";

            /// <summary>Summary of GetInstitutionReportSummary.</summary>
            public const string GetInstitutionReportSummarySummary = "Institutions report: dashboard counts";

            /// <summary>Description of GetInstitutionReportSummary.</summary>
            public const string GetInstitutionReportSummaryDescription = "Returns the total, active and closed institutions of the scope, the counts by owner kind and by type, and on the Parish portal the owned, located-in and supported counts.";

            /// <summary>Summary of GetInstitutionReportOptions.</summary>
            public const string GetInstitutionReportOptionsSummary = "Institutions report: filters";

            /// <summary>Description of GetInstitutionReportOptions.</summary>
            public const string GetInstitutionReportOptionsDescription = "Returns the active institution types and the parishes of the scope for the filters of the Institutions report.";
        }

        /// <summary>
        /// Swagger text of InstitutionComplianceController (the Safe Environment Compliance report, Institutions phase IN5).
        /// </summary>
        public static class InstitutionCompliance
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Safe Environment Compliance report of the institutions in the caller's scope: counts of current staff by status, no names.";

            /// <summary>Summary of GetInstitutionCompliance.</summary>
            public const string GetInstitutionComplianceSummary = "Safe environment compliance";

            /// <summary>Description of GetInstitutionCompliance.</summary>
            public const string GetInstitutionComplianceDescription = "Returns one page of the active institutions of the scope with the counts of current staff compliant, due soon, expired and not cleared.";

            /// <summary>Summary of GetInstitutionComplianceSummary.</summary>
            public const string GetInstitutionComplianceSummarySummary = "Safe environment compliance totals";

            /// <summary>Description of GetInstitutionComplianceSummary.</summary>
            public const string GetInstitutionComplianceSummaryDescription = "Returns the totals of the Safe Environment Compliance report over the whole scope.";
        }

        /// <summary>
        /// Swagger text of CommunityDirectoryController (the read-only Community Directory of the caller's parish, script 860).
        /// </summary>
        public static class CommunityDirectory
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Community Directory of the caller's parish: counts, parish card, families, staff, associations, councils, meetings, schools, communities, search and the caller's household listing.";

            /// <summary>Summary of GetCommunityDirectorySummary.</summary>
            public const string GetCommunityDirectorySummarySummary = "Community directory counts";

            /// <summary>Description of GetCommunityDirectorySummary.</summary>
            public const string GetCommunityDirectorySummaryDescription = "Returns the number of families, members, staff, associations, councils and communities of the caller's parish.";

            /// <summary>Summary of GetCommunityDirectoryFamilies.</summary>
            public const string GetCommunityDirectoryFamiliesSummary = "Community directory families";

            /// <summary>Description of GetCommunityDirectoryFamilies.</summary>
            public const string GetCommunityDirectoryFamiliesDescription = "Returns one page of the families of the caller's parish (search anywhere in code, name, head, phone, e-mail and city).";

            /// <summary>Summary of GetCommunityDirectoryStaff.</summary>
            public const string GetCommunityDirectoryStaffSummary = "Community directory staff";

            /// <summary>Description of GetCommunityDirectoryStaff.</summary>
            public const string GetCommunityDirectoryStaffDescription = "Returns one page of the staff of the caller's parish who are not archived.";

            /// <summary>Summary of GetCommunityDirectoryMinistries.</summary>
            public const string GetCommunityDirectoryMinistriesSummary = "Community directory ministries";

            /// <summary>Description of GetCommunityDirectoryMinistries.</summary>
            public const string GetCommunityDirectoryMinistriesDescription = "Returns one page of the associations (kind 1), councils (kind 2) or communities (kind 4) of the caller's parish with their leaders and member counts.";

            /// <summary>Summary of GetCommunityDirectoryParish.</summary>
            public const string GetCommunityDirectoryParishSummary = "Community directory parish";

            /// <summary>Description of GetCommunityDirectoryParish.</summary>
            public const string GetCommunityDirectoryParishDescription = "Returns the parish card of the caller's parish: name, diocese, deanery, address, phones, e-mail, website, the clergy and the recurring Mass times.";

            /// <summary>Summary of GetCommunityDirectoryCouncils.</summary>
            public const string GetCommunityDirectoryCouncilsSummary = "Community directory councils";

            /// <summary>Description of GetCommunityDirectoryCouncils.</summary>
            public const string GetCommunityDirectoryCouncilsDescription = "Returns the active councils of the caller's parish with their active members, roles and terms.";

            /// <summary>Summary of GetCommunityDirectoryMeetings.</summary>
            public const string GetCommunityDirectoryMeetingsSummary = "Community directory meetings";

            /// <summary>Description of GetCommunityDirectoryMeetings.</summary>
            public const string GetCommunityDirectoryMeetingsDescription = "Returns at most six upcoming and six past meetings of the councils of the caller's parish.";

            /// <summary>Summary of GetCommunityDirectorySchools.</summary>
            public const string GetCommunityDirectorySchoolsSummary = "Community directory schools";

            /// <summary>Description of GetCommunityDirectorySchools.</summary>
            public const string GetCommunityDirectorySchoolsDescription = "Returns the active elementary and high schools of the caller's parish with their active staff.";

            /// <summary>Summary of SearchCommunityDirectory.</summary>
            public const string SearchCommunityDirectorySummary = "Community directory search";

            /// <summary>Description of SearchCommunityDirectory.</summary>
            public const string SearchCommunityDirectoryDescription = "Returns one page of the families, staff, associations, councils and communities of the caller's parish whose name contains the search text.";

            /// <summary>Summary of GetCommunityDirectoryLetters.</summary>
            public const string GetCommunityDirectoryLettersSummary = "Community directory letters";

            /// <summary>Description of GetCommunityDirectoryLetters.</summary>
            public const string GetCommunityDirectoryLettersDescription = "Returns the first letters A to Z of the family names of the caller's parish.";

            /// <summary>Summary of GetMyDirectoryListing.</summary>
            public const string GetMyDirectoryListingSummary = "My household's directory listing";

            /// <summary>Description of GetMyDirectoryListing.</summary>
            public const string GetMyDirectoryListingDescription = "Returns whether the caller's household is listed in the member directory and which details it shares; no data when the caller belongs to no family.";

            /// <summary>Summary of SaveMyDirectoryListing.</summary>
            public const string SaveMyDirectoryListingSummary = "Save my household's directory listing";

            /// <summary>Description of SaveMyDirectoryListing.</summary>
            public const string SaveMyDirectoryListingDescription = "Stores whether the caller's household is listed and which details it shares; any member of the family with a sign-in may change it.";

            /// <summary>Summary of GetDirectoryContacts.</summary>
            public const string GetDirectoryContactsSummary = "List who to contact for each topic";

            /// <summary>Description of GetDirectoryContacts.</summary>
            public const string GetDirectoryContactsDescription = "Returns the parish's \"Who to contact for...\" topics by display order, with the message person and whether the caller may write to them.";

            /// <summary>Summary of GetDirectoryContactById.</summary>
            public const string GetDirectoryContactByIdSummary = "Get a who-to-contact topic";

            /// <summary>Description of GetDirectoryContactById.</summary>
            public const string GetDirectoryContactByIdDescription = "Returns one \"Who to contact for...\" topic of the caller's parish for the edit form.";

            /// <summary>Summary of GetDirectoryContactOptions.</summary>
            public const string GetDirectoryContactOptionsSummary = "List who a topic may write to";

            /// <summary>Description of GetDirectoryContactOptions.</summary>
            public const string GetDirectoryContactOptionsDescription = "Returns the parish priest, the clergy and the staff of the caller's parish with an active sign-in.";

            /// <summary>Summary of SaveDirectoryContact.</summary>
            public const string SaveDirectoryContactSummary = "Add a who-to-contact topic";

            /// <summary>Description of SaveDirectoryContact.</summary>
            public const string SaveDirectoryContactDescription = "Adds a topic; the topic is unique in the parish, the list holds at most 50 topics and the message person must be a priest or staff member who signs in.";

            /// <summary>Summary of UpdateDirectoryContact.</summary>
            public const string UpdateDirectoryContactSummary = "Update a who-to-contact topic";

            /// <summary>Description of UpdateDirectoryContact.</summary>
            public const string UpdateDirectoryContactDescription = "Updates a topic of the caller's parish with the same rules as an add.";

            /// <summary>Summary of DeleteDirectoryContact.</summary>
            public const string DeleteDirectoryContactSummary = "Delete a who-to-contact topic";

            /// <summary>Description of DeleteDirectoryContact.</summary>
            public const string DeleteDirectoryContactDescription = "Removes a topic of the caller's parish from the list.";
        }

        /// <summary>
        /// Swagger text of PrayerWallController (the member prayer wall).
        /// </summary>
        public static class PrayerWall
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The member side of the parish prayer wall: read the wall, say \"I prayed\", send a prayer request and manage your own requests (menu Prayer Wall).";

            /// <summary>Summary of GetPrayerWall.</summary>
            public const string GetPrayerWallSummary = "Get the prayer wall";

            /// <summary>Description of GetPrayerWall.</summary>
            public const string GetPrayerWallDescription = "Returns one page of the active intentions the parish shares on the wall, newest first, optionally of one category, with whether the caller prayed and posted them.";

            /// <summary>Summary of GetPrayerWallSummary.</summary>
            public const string GetPrayerWallSummarySummary = "Get the prayer wall figures";

            /// <summary>Description of GetPrayerWallSummary.</summary>
            public const string GetPrayerWallSummaryDescription = "Returns the number of intentions on the wall, the prayers offered for them and the active prayer chain members.";

            /// <summary>Summary of PrayForRequest.</summary>
            public const string PrayForRequestSummary = "Say I prayed";

            /// <summary>Description of PrayForRequest.</summary>
            public const string PrayForRequestDescription = "Records that the caller prayed for an intention on the wall; a second press withdraws the prayer again.";

            /// <summary>Summary of SavePrayerRequest.</summary>
            public const string SavePrayerRequestSummary = "Send a prayer request";

            /// <summary>Description of SavePrayerRequest.</summary>
            public const string SavePrayerRequestDescription = "Saves a prayer request of the caller for the parish prayer wall, the prayer chain only or the clergy only.";

            /// <summary>Summary of GetMyPrayerRequests.</summary>
            public const string GetMyPrayerRequestsSummary = "Get my prayer requests";

            /// <summary>Description of GetMyPrayerRequests.</summary>
            public const string GetMyPrayerRequestsDescription = "Returns one page of the caller's own prayer requests with their audience, status and prayers.";

            /// <summary>Summary of CloseMyPrayerRequest.</summary>
            public const string CloseMyPrayerRequestSummary = "Close my prayer request";

            /// <summary>Description of CloseMyPrayerRequest.</summary>
            public const string CloseMyPrayerRequestDescription = "Closes an active prayer request of the caller so it leaves the wall.";

            /// <summary>Summary of DeleteMyPrayerRequest.</summary>
            public const string DeleteMyPrayerRequestSummary = "Delete my prayer request";

            /// <summary>Description of DeleteMyPrayerRequest.</summary>
            public const string DeleteMyPrayerRequestDescription = "Deletes a prayer request of the caller (soft delete), whatever its status.";
        }

        /// <summary>
        /// Swagger text of RosaryController (the Rosary tab of the Prayer page).
        /// </summary>
        public static class Rosary
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Rosary guide of the member Prayer page: the mysteries of the four sets and the prayers of the beads (menu Prayer).";

            /// <summary>Summary of GetRosary.</summary>
            public const string GetRosarySummary = "Get the Rosary";

            /// <summary>Description of GetRosary.</summary>
            public const string GetRosaryDescription = "Returns the twenty mysteries with their fruits and the prayers needed to pray the Rosary bead by bead.";
        }

        /// <summary>
        /// Swagger text of NovenaController (the Novenas tab of the Prayer page).
        /// </summary>
        public static class Novena
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The novenas of the member Prayer page: join a novena, check off each day, set a reminder and an intention, and leave it again (menu Prayer).";

            /// <summary>Summary of GetNovenas.</summary>
            public const string GetNovenasSummary = "Get the novenas";

            /// <summary>Description of GetNovenas.</summary>
            public const string GetNovenasDescription = "Returns one page of the novenas of the parish with their status today and the caller's reminder, intention and checked days; the in-progress ones come first.";

            /// <summary>Summary of JoinNovena.</summary>
            public const string JoinNovenaSummary = "Join a novena";

            /// <summary>Description of JoinNovena.</summary>
            public const string JoinNovenaDescription = "Joins a novena that has not ended yet with an optional reminder time and intention.";

            /// <summary>Summary of UpdateNovenaJoin.</summary>
            public const string UpdateNovenaJoinSummary = "Change a novena reminder";

            /// <summary>Description of UpdateNovenaJoin.</summary>
            public const string UpdateNovenaJoinDescription = "Changes the reminder time and the intention of a novena the caller joined.";

            /// <summary>Summary of LeaveNovena.</summary>
            public const string LeaveNovenaSummary = "Leave a novena";

            /// <summary>Description of LeaveNovena.</summary>
            public const string LeaveNovenaDescription = "Leaves a joined novena and removes the days the caller checked off.";

            /// <summary>Summary of CheckNovenaDay.</summary>
            public const string CheckNovenaDaySummary = "Check off a novena day";

            /// <summary>Description of CheckNovenaDay.</summary>
            public const string CheckNovenaDayDescription = "Checks a day of a joined novena off, or takes the check away again; a day that has not come yet is refused.";
        }

        /// <summary>
        /// Swagger text of ReadingController (the Bible readings tab of the Prayer page).
        /// </summary>
        public static class Reading
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Mass readings of the member Prayer page: the readings of today and the Gospel text (menu Prayer).";

            /// <summary>Summary of GetTodayReadings.</summary>
            public const string GetTodayReadingsSummary = "Get the readings of today";

            /// <summary>Description of GetTodayReadings.</summary>
            public const string GetTodayReadingsDescription = "Returns the first reading, the psalm, the second reading, the Alleluia verse and the Gospel of today with the Gospel text, and the link to the USCCB page of the day; a reading the parish entered replaces the church-wide one.";

            /// <summary>Summary of GetReadings.</summary>
            public const string GetReadingsSummary = "Get the readings of a date";

            /// <summary>Description of GetReadings.</summary>
            public const string GetReadingsDescription = "Returns the liturgical day and every Mass reading of the given date (today when none is given) with the full text, one verse per line, and the link to the USCCB page of the day; a reading the parish entered replaces the church-wide one.";
        }

        /// <summary>
        /// Swagger text of ReadingPlanController (the reading plan on the Bible readings tab).
        /// </summary>
        public static class ReadingPlan
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The reading plan of the member Prayer page: the plan that runs today and the passages the caller has read (menu Prayer).";

            /// <summary>Summary of GetReadingPlan.</summary>
            public const string GetReadingPlanSummary = "Get the reading plan";

            /// <summary>Description of GetReadingPlan.</summary>
            public const string GetReadingPlanDescription = "Returns the reading plan that runs today with its passages and which of them the caller has read; the plan has no passages when none runs.";

            /// <summary>Summary of CheckPlanItem.</summary>
            public const string CheckPlanItemSummary = "Mark a passage read";

            /// <summary>Description of CheckPlanItem.</summary>
            public const string CheckPlanItemDescription = "Marks a passage of the reading plan read, or takes the mark away again.";
        }

        /// <summary>
        /// Swagger text of TodayController (the Today tab of the Prayer page).
        /// </summary>
        public static class Today
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Today tab of the member Prayer page: the liturgical day, the candles, the caller's novena and the prayer of the day (menu Prayer).";

            /// <summary>Summary of GetToday.</summary>
            public const string GetTodaySummary = "Get the Today tab";

            /// <summary>Description of GetToday.</summary>
            public const string GetTodayDescription = "Returns the liturgical day of today, the number of candles burning in the parish and the end of the caller's own candle, the novena the caller is praying today and the Angelus.";
        }

        /// <summary>
        /// Swagger text of CandleController (the votive candle on the Today tab).
        /// </summary>
        public static class Candle
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The votive candle of the member Prayer page: light a candle with a private intention (menu Prayer).";

            /// <summary>Summary of LightCandle.</summary>
            public const string LightCandleSummary = "Light a candle";

            /// <summary>Description of LightCandle.</summary>
            public const string LightCandleDescription = "Lights a votive candle that burns for 24 hours with an optional private intention; a member can have one candle burning at a time.";
        }

        /// <summary>
        /// Swagger text of JournalController (the prayer journal on the Today tab).
        /// </summary>
        public static class Journal
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The private prayer journal of the member Prayer page: read, add and delete the caller's own entries (menu Prayer).";

            /// <summary>Summary of GetJournalEntries.</summary>
            public const string GetJournalEntriesSummary = "Get my prayer journal";

            /// <summary>Description of GetJournalEntries.</summary>
            public const string GetJournalEntriesDescription = "Returns one page of the caller's own prayer journal entries, newest first.";

            /// <summary>Summary of SaveJournalEntry.</summary>
            public const string SaveJournalEntrySummary = "Save a journal entry";

            /// <summary>Description of SaveJournalEntry.</summary>
            public const string SaveJournalEntryDescription = "Saves a thought, grace or intention in the caller's prayer journal, dated today.";

            /// <summary>Summary of DeleteJournalEntry.</summary>
            public const string DeleteJournalEntrySummary = "Delete a journal entry";

            /// <summary>Description of DeleteJournalEntry.</summary>
            public const string DeleteJournalEntryDescription = "Deletes an entry of the caller's own prayer journal.";
        }

        /// <summary>
        /// Swagger text of ResourceController (the Catholic resources tab of the Prayer page).
        /// </summary>
        public static class Resource
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Catholic resources of the member Prayer page: links every parish shows and the items of the caller's parish (menu Prayer).";

            /// <summary>Summary of GetResources.</summary>
            public const string GetResourcesSummary = "Get the Catholic resources";

            /// <summary>Description of GetResources.</summary>
            public const string GetResourcesDescription = "Returns the resource links of the Church and of the parish, and the items under From the Parish, each in its set order.";

            /// <summary>Summary of GetResourceFile.</summary>
            public const string GetResourceFileSummary = "Get the file of a resource";

            /// <summary>Description of GetResourceFile.</summary>
            public const string GetResourceFileDescription = "Returns the uploaded PDF, PNG or JPEG file of a resource of the parish, served inline; 404 when the resource has no file.";
        }

        /// <summary>
        /// Swagger text of PrayerRequestController (the staff prayer requests page).
        /// </summary>
        public static class PrayerRequest
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff side of the prayer wall: every prayer request of the parish with its requester and audience, hide, close or delete a request, mark Mass intentions and keep the prayer chain members (menu Prayer Requests).";

            /// <summary>Summary of GetPrayerRequests.</summary>
            public const string GetPrayerRequestsSummary = "Get the prayer requests";

            /// <summary>Description of GetPrayerRequests.</summary>
            public const string GetPrayerRequestsDescription = "Returns one page of the prayer requests of the parish, filtered by audience, category and status, searched and sorted on the server.";

            /// <summary>Summary of GetPrayerRequest.</summary>
            public const string GetPrayerRequestSummary = "Get a prayer request";

            /// <summary>Description of GetPrayerRequest.</summary>
            public const string GetPrayerRequestDescription = "Returns one prayer request of the parish with the real requester.";

            /// <summary>Summary of UpdatePrayerRequestStatus.</summary>
            public const string UpdatePrayerRequestStatusSummary = "Set the prayer request status";

            /// <summary>Description of UpdatePrayerRequestStatus.</summary>
            public const string UpdatePrayerRequestStatusDescription = "Sets a prayer request to Active, Closed or Hidden; only Active requests with the wall audience are shown on the wall.";

            /// <summary>Summary of SetPrayerRequestMassIntention.</summary>
            public const string SetPrayerRequestMassIntentionSummary = "Set the Mass intention flag";

            /// <summary>Description of SetPrayerRequestMassIntention.</summary>
            public const string SetPrayerRequestMassIntentionDescription = "Sets whether a prayer request is included in the Mass intentions.";

            /// <summary>Summary of DeletePrayerRequest.</summary>
            public const string DeletePrayerRequestSummary = "Delete a prayer request";

            /// <summary>Description of DeletePrayerRequest.</summary>
            public const string DeletePrayerRequestDescription = "Deletes a prayer request of the parish (soft delete).";

            /// <summary>Summary of GetPrayerChainMembers.</summary>
            public const string GetPrayerChainMembersSummary = "Get the prayer chain members";

            /// <summary>Description of GetPrayerChainMembers.</summary>
            public const string GetPrayerChainMembersDescription = "Returns one page of the members of the parish prayer chain, searched by name.";

            /// <summary>Summary of SavePrayerChainMember.</summary>
            public const string SavePrayerChainMemberSummary = "Add a prayer chain member";

            /// <summary>Description of SavePrayerChainMember.</summary>
            public const string SavePrayerChainMemberDescription = "Adds a member of the parish to the prayer chain.";

            /// <summary>Summary of DeletePrayerChainMember.</summary>
            public const string DeletePrayerChainMemberSummary = "Remove a prayer chain member";

            /// <summary>Description of DeletePrayerChainMember.</summary>
            public const string DeletePrayerChainMemberDescription = "Removes a member from the parish prayer chain.";
        }

        /// <summary>
        /// Swagger text of LivestreamController (the Livestream and videos tab of the Prayer page).
        /// </summary>
        public static class Livestream
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The parish livestream of the member Prayer page: the featured broadcast, the upcoming ones, the recorded homilies and the faith formation videos (menu Prayer).";

            /// <summary>Summary of GetLivestream.</summary>
            public const string GetLivestreamSummary = "Get the livestream and videos";

            /// <summary>Description of GetLivestream.</summary>
            public const string GetLivestreamDescription = "Returns the featured broadcast (live, next or just ended), the upcoming broadcasts, the latest recorded homilies and the formation videos with the caller's progress.";
        }

        /// <summary>
        /// Swagger text of VideoController (the faith formation video progress).
        /// </summary>
        public static class Video
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The progress of a member on the faith formation videos of the Prayer page (menu Prayer).";

            /// <summary>Summary of SaveVideoProgress.</summary>
            public const string SaveVideoProgressSummary = "Save my video progress";

            /// <summary>Description of SaveVideoProgress.</summary>
            public const string SaveVideoProgressDescription = "Marks a video as watched (1) or as continue watching (2) for the caller. A watched video stays watched.";
        }

        /// <summary>
        /// Swagger text of AdorationController (the Eucharistic adoration hours of the Prayer page).
        /// </summary>
        public static class Adoration
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Eucharistic adoration hours of the member Prayer page: see a day with its adorers, sign up for an hour and cancel (menu Prayer).";

            /// <summary>Summary of GetAdoration.</summary>
            public const string GetAdorationSummary = "Get the adoration hours";

            /// <summary>Description of GetAdoration.</summary>
            public const string GetAdorationDescription = "Returns the day (the given date, or the next day with hours) with its hours, the adorers of each and whether the caller keeps it.";

            /// <summary>Summary of SignUpAdoration.</summary>
            public const string SignUpAdorationSummary = "Sign up for an adoration hour";

            /// <summary>Description of SignUpAdoration.</summary>
            public const string SignUpAdorationDescription = "Signs the caller up for an upcoming adoration hour of the parish; 409 when already signed up, 404 when the hour is gone.";

            /// <summary>Summary of CancelAdoration.</summary>
            public const string CancelAdorationSummary = "Cancel my adoration hour";

            /// <summary>Description of CancelAdoration.</summary>
            public const string CancelAdorationDescription = "Removes the caller's sign-up for an adoration hour; 404 when the caller was not signed up.";
        }

        /// <summary>
        /// Swagger text of LivestreamEventController (the staff maintenance of the parish broadcasts).
        /// </summary>
        public static class LivestreamEvent
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the parish livestream events shown on the Livestream tab of the Prayer page: list, add or change, and delete (Prayer Content).";

            /// <summary>Summary of GetLivestreamEvents.</summary>
            public const string GetLivestreamEventsSummary = "List the livestream events";

            /// <summary>Description of GetLivestreamEvents.</summary>
            public const string GetLivestreamEventsDescription = "Returns one page of the parish's livestream events, searched on title and presider, newest first by default.";

            /// <summary>Summary of SaveLivestreamEvent.</summary>
            public const string SaveLivestreamEventSummary = "Save a livestream event";

            /// <summary>Description of SaveLivestreamEvent.</summary>
            public const string SaveLivestreamEventDescription = "Adds an event when the identifier is 0, else changes it; 404 when the event is not found.";

            /// <summary>Summary of DeleteLivestreamEvent.</summary>
            public const string DeleteLivestreamEventSummary = "Delete a livestream event";

            /// <summary>Description of DeleteLivestreamEvent.</summary>
            public const string DeleteLivestreamEventDescription = "Removes an event of the parish from the Livestream tab; 404 when it is not found.";
        }

        /// <summary>
        /// Swagger text of ParishVideoController (the staff maintenance of the parish videos).
        /// </summary>
        public static class ParishVideo
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the recorded homilies and faith formation videos of the Livestream tab: list, add or change, and delete (Prayer Content).";

            /// <summary>Summary of GetParishVideos.</summary>
            public const string GetParishVideosSummary = "List the videos";

            /// <summary>Description of GetParishVideos.</summary>
            public const string GetParishVideosDescription = "Returns one page of the parish's videos, searched on title, subtitle and category, newest first by default.";

            /// <summary>Summary of SaveParishVideo.</summary>
            public const string SaveParishVideoSummary = "Save a video";

            /// <summary>Description of SaveParishVideo.</summary>
            public const string SaveParishVideoDescription = "Adds a video when the identifier is 0, else changes it; 404 when the video is not found.";

            /// <summary>Summary of DeleteParishVideo.</summary>
            public const string DeleteParishVideoSummary = "Delete a video";

            /// <summary>Description of DeleteParishVideo.</summary>
            public const string DeleteParishVideoDescription = "Removes a video of the parish from the Livestream tab; 404 when it is not found.";
        }

        /// <summary>
        /// Swagger text of AdorationHourController (the staff maintenance of the adoration hours).
        /// </summary>
        public static class AdorationHour
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the Eucharistic adoration hours members sign up for: list with the adorers of each, add a range of hours, change and delete (Prayer Content).";

            /// <summary>Summary of GetAdorationHours.</summary>
            public const string GetAdorationHoursSummary = "List the adoration hours";

            /// <summary>Description of GetAdorationHours.</summary>
            public const string GetAdorationHoursDescription = "Returns one page of the parish's adoration hours with the number of adorers, searched on location, latest day first by default.";

            /// <summary>Summary of SaveAdorationHour.</summary>
            public const string SaveAdorationHourSummary = "Save adoration hours";

            /// <summary>Description of SaveAdorationHour.</summary>
            public const string SaveAdorationHourDescription = "Adds every missing hour from the start hour to the end hour of a day when the identifier is 0, else moves or renames that hour; 409 when the slot is taken.";

            /// <summary>Summary of DeleteAdorationHour.</summary>
            public const string DeleteAdorationHourSummary = "Delete an adoration hour";

            /// <summary>Description of DeleteAdorationHour.</summary>
            public const string DeleteAdorationHourDescription = "Removes an adoration hour of the parish; 404 when it is not found.";
        }

        /// <summary>
        /// Swagger text of ParishDailyReadingController (the staff maintenance of daily readings).
        /// </summary>
        public static class ParishDailyReading
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the parish's own Mass readings shown on the Bible Readings tab, over the church-wide ones (Prayer Content).";

            /// <summary>Summary of GetParishDailyReadings.</summary>
            public const string GetParishDailyReadingsSummary = "List the daily readings";

            /// <summary>Description of GetParishDailyReadings.</summary>
            public const string GetParishDailyReadingsDescription = "Returns one page of the parish's own daily readings, searched and sorted on the server.";

            /// <summary>Summary of SaveParishDailyReading.</summary>
            public const string SaveParishDailyReadingSummary = "Save a reading";

            /// <summary>Description of SaveParishDailyReading.</summary>
            public const string SaveParishDailyReadingDescription = "Adds a reading when the identifier is 0, else changes it; 404 when it is not found. 409 when the parish already has that kind of reading on that date.";

            /// <summary>Summary of DeleteParishDailyReading.</summary>
            public const string DeleteParishDailyReadingSummary = "Delete a reading";

            /// <summary>Description of DeleteParishDailyReading.</summary>
            public const string DeleteParishDailyReadingDescription = "Removes a reading of the parish; 404 when it is not found.";

        }

        /// <summary>
        /// Swagger text of ParishReadingPlanController (the staff maintenance of reading plans).
        /// </summary>
        public static class ParishReadingPlan
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the parish's own reading plans with their passages (Prayer Content).";

            /// <summary>Summary of GetParishReadingPlans.</summary>
            public const string GetParishReadingPlansSummary = "List the reading plans";

            /// <summary>Description of GetParishReadingPlans.</summary>
            public const string GetParishReadingPlansDescription = "Returns one page of the parish's own reading plans, searched and sorted on the server.";

            /// <summary>Summary of SaveParishReadingPlan.</summary>
            public const string SaveParishReadingPlanSummary = "Save a reading plan";

            /// <summary>Description of SaveParishReadingPlan.</summary>
            public const string SaveParishReadingPlanDescription = "Adds a reading plan when the identifier is 0, else changes it; 404 when it is not found.";

            /// <summary>Summary of DeleteParishReadingPlan.</summary>
            public const string DeleteParishReadingPlanSummary = "Delete a reading plan";

            /// <summary>Description of DeleteParishReadingPlan.</summary>
            public const string DeleteParishReadingPlanDescription = "Removes a reading plan of the parish; 404 when it is not found.";

            /// <summary>Summary of GetParishReadingPlan.</summary>
            public const string GetParishReadingPlanSummary = "Get a reading plan";

            /// <summary>Description of GetParishReadingPlan.</summary>
            public const string GetParishReadingPlanDescription = "Returns one reading plan of the parish with its passages in order; 404 when it is not found.";

        }

        /// <summary>
        /// Swagger text of ParishNovenaController (the staff maintenance of novenas).
        /// </summary>
        public static class ParishNovena
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the parish's own novenas (Prayer Content).";

            /// <summary>Summary of GetParishNovenas.</summary>
            public const string GetParishNovenasSummary = "List the novenas";

            /// <summary>Description of GetParishNovenas.</summary>
            public const string GetParishNovenasDescription = "Returns one page of the parish's own novenas, searched and sorted on the server.";

            /// <summary>Summary of SaveParishNovena.</summary>
            public const string SaveParishNovenaSummary = "Save a novena";

            /// <summary>Description of SaveParishNovena.</summary>
            public const string SaveParishNovenaDescription = "Adds a novena when the identifier is 0, else changes it; 404 when it is not found.";

            /// <summary>Summary of DeleteParishNovena.</summary>
            public const string DeleteParishNovenaSummary = "Delete a novena";

            /// <summary>Description of DeleteParishNovena.</summary>
            public const string DeleteParishNovenaDescription = "Removes a novena of the parish; 404 when it is not found.";

        }

        /// <summary>
        /// Swagger text of LiturgicalDayController (the staff maintenance of liturgical days).
        /// </summary>
        public static class LiturgicalDay
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the parish's own liturgical days shown on the Today tab, over the church-wide ones (Prayer Content).";

            /// <summary>Summary of GetLiturgicalDays.</summary>
            public const string GetLiturgicalDaysSummary = "List the liturgical days";

            /// <summary>Description of GetLiturgicalDays.</summary>
            public const string GetLiturgicalDaysDescription = "Returns one page of the parish's own liturgical days, searched and sorted on the server.";

            /// <summary>Summary of SaveLiturgicalDay.</summary>
            public const string SaveLiturgicalDaySummary = "Save a liturgical day";

            /// <summary>Description of SaveLiturgicalDay.</summary>
            public const string SaveLiturgicalDayDescription = "Adds a liturgical day when the identifier is 0, else changes it; 404 when it is not found. 409 when the parish already has a row for that date.";

            /// <summary>Summary of DeleteLiturgicalDay.</summary>
            public const string DeleteLiturgicalDaySummary = "Delete a liturgical day";

            /// <summary>Description of DeleteLiturgicalDay.</summary>
            public const string DeleteLiturgicalDayDescription = "Removes a liturgical day of the parish; 404 when it is not found.";

        }

        /// <summary>
        /// Swagger text of CatholicResourceController (the staff maintenance of resources).
        /// </summary>
        public static class CatholicResource
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the parish's own links and items of the Catholic Resources tab (Prayer Content).";

            /// <summary>Summary of GetCatholicResources.</summary>
            public const string GetCatholicResourcesSummary = "List the resources";

            /// <summary>Description of GetCatholicResources.</summary>
            public const string GetCatholicResourcesDescription = "Returns one page of the parish's own resources, searched and sorted on the server.";

            /// <summary>Summary of SaveCatholicResource.</summary>
            public const string SaveCatholicResourceSummary = "Save a resource";

            /// <summary>Description of SaveCatholicResource.</summary>
            public const string SaveCatholicResourceDescription = "Adds a resource when the identifier is 0, else changes it; 404 when it is not found.";

            /// <summary>Summary of DeleteCatholicResource.</summary>
            public const string DeleteCatholicResourceSummary = "Delete a resource";

            /// <summary>Description of DeleteCatholicResource.</summary>
            public const string DeleteCatholicResourceDescription = "Removes a resource of the parish; 404 when it is not found.";

            /// <summary>Summary of UploadCatholicResourceFile.</summary>
            public const string UploadCatholicResourceFileSummary = "Upload the file of a resource";

            /// <summary>Description of UploadCatholicResourceFile.</summary>
            public const string UploadCatholicResourceFileDescription = "Stores a PDF, PNG or JPEG file of at most 10 MB on a resource of the parish, replacing the file it had; 422 when the content is none of the three.";

            /// <summary>Summary of DeleteCatholicResourceFile.</summary>
            public const string DeleteCatholicResourceFileSummary = "Remove the file of a resource";

            /// <summary>Description of DeleteCatholicResourceFile.</summary>
            public const string DeleteCatholicResourceFileDescription = "Removes the uploaded file of a resource of the parish; the resource and its link stay; 404 when the resource is not found.";

        }

        /// <summary>
        /// Swagger text of ParishRosaryGatheringController.
        /// </summary>
        public static class ParishRosaryGathering
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff maintenance of the parish's rosary gatherings shown on the Rosary tab (Prayer Content).";

            /// <summary>Summary of GetParishRosaryGatherings.</summary>
            public const string GetParishRosaryGatheringsSummary = "List the rosary gatherings";

            /// <summary>Description of GetParishRosaryGatherings.</summary>
            public const string GetParishRosaryGatheringsDescription = "Returns one page of the parish's rosary gatherings, searched and sorted on the server.";

            /// <summary>Summary of SaveParishRosaryGathering.</summary>
            public const string SaveParishRosaryGatheringSummary = "Save a rosary gathering";

            /// <summary>Description of SaveParishRosaryGathering.</summary>
            public const string SaveParishRosaryGatheringDescription = "Adds a gathering when the identifier is 0, else changes it; 404 when it is not found.";

            /// <summary>Summary of DeleteParishRosaryGathering.</summary>
            public const string DeleteParishRosaryGatheringSummary = "Delete a rosary gathering";

            /// <summary>Description of DeleteParishRosaryGathering.</summary>
            public const string DeleteParishRosaryGatheringDescription = "Removes a gathering of the parish; 404 when it is not found.";
        }

        /// <summary>
        /// Swagger text of RosaryGatheringController.
        /// </summary>
        public static class RosaryGathering
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The rosary gatherings of the caller's parish for the Rosary tab (Pray With The Parish).";

            /// <summary>Summary of GetRosaryGatherings.</summary>
            public const string GetRosaryGatheringsSummary = "Get the rosary gatherings";

            /// <summary>Description of GetRosaryGatherings.</summary>
            public const string GetRosaryGatheringsDescription = "Returns the gatherings of the caller's parish in their order.";
        }

        /// <summary>
        /// Swagger text of LivestreamReminderController.
        /// </summary>
        public static class LivestreamReminder
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The caller's choice to be notified when a livestream goes live.";

            /// <summary>Summary of GetLivestreamReminder.</summary>
            public const string GetLivestreamReminderSummary = "Get the going-live notice";

            /// <summary>Description of GetLivestreamReminder.</summary>
            public const string GetLivestreamReminderDescription = "Returns whether the caller asked to be notified when the parish goes live.";

            /// <summary>Summary of SaveLivestreamReminder.</summary>
            public const string SaveLivestreamReminderSummary = "Save the going-live notice";

            /// <summary>Description of SaveLivestreamReminder.</summary>
            public const string SaveLivestreamReminderDescription = "Turns the going-live notice on or off for the caller.";
        }

        /// <summary>
        /// Swagger text of LivestreamGoLiveController.
        /// </summary>
        public static class LivestreamGoLive
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff Go Live action: tells the members who asked for it that a livestream event is live (Prayer Content).";

            /// <summary>Summary of GoLiveLivestream.</summary>
            public const string GoLiveLivestreamSummary = "Announce a livestream";

            /// <summary>Description of GoLiveLivestream.</summary>
            public const string GoLiveLivestreamDescription = "Writes a bell notice for every member who asked for it, once per event; 404 when the event is not found and 409 when it was already announced.";
        }

        /// <summary>
        /// Swagger text of NovenaMemberController.
        /// </summary>
        public static class NovenaMember
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff list of the members of a novena (Prayer Content).";

            /// <summary>Summary of GetNovenaMembers.</summary>
            public const string GetNovenaMembersSummary = "List the members of a novena";

            /// <summary>Description of GetNovenaMembers.</summary>
            public const string GetNovenaMembersDescription = "Returns one page of the members who joined a novena of the parish; their private intention is not returned.";
        }

        /// <summary>
        /// Swagger text of AdorationAdorerController.
        /// </summary>
        public static class AdorationAdorer
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The staff list of the adorers of an adoration hour (Prayer Content).";

            /// <summary>Summary of GetAdorationAdorers.</summary>
            public const string GetAdorationAdorersSummary = "List the adorers of an hour";

            /// <summary>Description of GetAdorationAdorers.</summary>
            public const string GetAdorationAdorersDescription = "Returns one page of the members signed up for an adoration hour of the parish.";
        }

        /// <summary>
        /// Swagger text of DocumentLibraryController.
        /// </summary>
        public static class DocumentLibrary
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The document library of the parish (menu Document Library): the categories and the documents (View Only, View And Download or Link) with their files per language, publish and expiry days and the details shown to parishioners. Only the Parish Admin and the Pastor change it.";

            /// <summary>Summary of GetDocumentCategories.</summary>
            public const string GetDocumentCategoriesSummary = "Get the document categories";

            /// <summary>Description of GetDocumentCategories.</summary>
            public const string GetDocumentCategoriesDescription = "Returns one page of the document categories of the parish with the number of documents in each (search by a part of the name; sort sortOrder, name, documents, status; an optional active filter). The six default categories are added the first time a parish has none.";

            /// <summary>Summary of GetDocumentCategory.</summary>
            public const string GetDocumentCategorySummary = "Get one document category";

            /// <summary>Description of GetDocumentCategory.</summary>
            public const string GetDocumentCategoryDescription = "Returns one document category of the parish for the edit form.";

            /// <summary>Summary of GetDocumentCategoryOptions.</summary>
            public const string GetDocumentCategoryOptionsSummary = "Get the document library lists";

            /// <summary>Description of GetDocumentCategoryOptions.</summary>
            public const string GetDocumentCategoryOptionsDescription = "Returns the active categories, the active languages, the access modes and the statuses for the document form and the grid filters.";

            /// <summary>Summary of GetLibraryDocuments.</summary>
            public const string GetLibraryDocumentsSummary = "Get the library documents";

            /// <summary>Description of GetLibraryDocuments.</summary>
            public const string GetLibraryDocumentsDescription = "Returns one page of the documents of the parish, drafts included (search by a part of the title or the keywords; sort updatedAt, title, category, accessMode, status, publishFrom; optional category, status, access mode and featured filters) with their languages, file count, views and downloads.";

            /// <summary>Summary of GetLibraryDocument.</summary>
            public const string GetLibraryDocumentSummary = "Get one library document";

            /// <summary>Description of GetLibraryDocument.</summary>
            public const string GetLibraryDocumentDescription = "Returns one document of the parish with every field of the form and its current files per language.";

            /// <summary>Summary of GetLibraryDocumentFile.</summary>
            public const string GetLibraryDocumentFileSummary = "Open a library document file";

            /// <summary>Description of GetLibraryDocumentFile.</summary>
            public const string GetLibraryDocumentFileDescription = "Returns one file of a document of the parish inline, for the staff to check it; never cached.";

            /// <summary>Summary of SaveDocumentCategory.</summary>
            public const string SaveDocumentCategorySummary = "Add a document category";

            /// <summary>Description of SaveDocumentCategory.</summary>
            public const string SaveDocumentCategoryDescription = "Adds a document category; the name must be free in the parish. Parish Admin or Pastor only.";

            /// <summary>Summary of SaveDocument.</summary>
            public const string SaveDocumentSummary = "Add a document";

            /// <summary>Description of SaveDocument.</summary>
            public const string SaveDocumentDescription = "Adds a document (multipart form): a link for a Link document, otherwise its first file of at most 10 MB with its language (View Only: PDF, JPG, PNG; View And Download: also DOCX, XLSX, DOC, XLS), checked by its signature and stored under a server-chosen name. The title must be free; at most 4 published documents are featured. A link that starts with / must be one of the portal pages of GetDocumentPortalPages (422 otherwise). RemindDue asks for the due-date reminder (needs the tag and its date); NotifyParishioners notifies every parishioner when the document is added published and live. Parish Admin or Pastor only.";

            /// <summary>Summary of UpdateDocumentCategory.</summary>
            public const string UpdateDocumentCategorySummary = "Update a document category";

            /// <summary>Description of UpdateDocumentCategory.</summary>
            public const string UpdateDocumentCategoryDescription = "Updates a document category of the parish; an inactive category hides its documents from the Documents Center. Parish Admin or Pastor only.";

            /// <summary>Summary of UpdateDocument.</summary>
            public const string UpdateDocumentSummary = "Update a document";

            /// <summary>Description of UpdateDocument.</summary>
            public const string UpdateDocumentDescription = "Updates a document of the parish (multipart form); a given file adds the file of its language or replaces the current one. A link that starts with / must be one of the portal pages of GetDocumentPortalPages (422 otherwise). Parish Admin or Pastor only.";

            /// <summary>Summary of SetDocumentStatus.</summary>
            public const string SetDocumentStatusSummary = "Publish or unpublish a document";

            /// <summary>Description of SetDocumentStatus.</summary>
            public const string SetDocumentStatusDescription = "Sets the status of a document (1 Draft, 2 Published); at most 4 published documents are featured. With NotifyParishioners, a draft that becomes published and is live today notifies every parishioner once. Parish Admin or Pastor only.";

            /// <summary>Summary of DeleteDocumentCategory.</summary>
            public const string DeleteDocumentCategorySummary = "Delete a document category";

            /// <summary>Description of DeleteDocumentCategory.</summary>
            public const string DeleteDocumentCategoryDescription = "Deletes a document category that holds no document. Parish Admin or Pastor only.";

            /// <summary>Summary of DeleteDocument.</summary>
            public const string DeleteDocumentSummary = "Delete a document";

            /// <summary>Description of DeleteDocument.</summary>
            public const string DeleteDocumentDescription = "Deletes a document of the parish; its files and activity are kept for the record. Parish Admin or Pastor only.";

            /// <summary>Summary of RemoveDocumentFile.</summary>
            public const string RemoveDocumentFileSummary = "Remove a document file";

            /// <summary>Description of RemoveDocumentFile.</summary>
            public const string RemoveDocumentFileDescription = "Removes one current file of a document; a document with a file keeps at least one. Parish Admin or Pastor only.";

            /// <summary>Summary of GetDocumentActivity.</summary>
            public const string GetDocumentActivitySummary = "Get who viewed or downloaded a document";

            /// <summary>Description of GetDocumentActivity.</summary>
            public const string GetDocumentActivityDescription = "Returns one page of the previews and downloads of a document of the parish: the user, the kind (1 Preview, 2 Download), the language of the file and the time (UTC). Optional activityType; search the user's name; sort createdAt (default, newest first), userName, activityType.";

            /// <summary>Summary of GetDocumentPortalPages.</summary>
            public const string GetDocumentPortalPagesSummary = "Get the portal pages a link may open";

            /// <summary>Description of GetDocumentPortalPages.</summary>
            public const string GetDocumentPortalPagesDescription = "Returns the portal pages (id, title, route) every parishioner of the parish can open; a Link document that starts with / must open one of them.";

            /// <summary>Summary of GetDocumentActivityReport.</summary>
            public const string GetDocumentActivityReportSummary = "Get the document activity report";

            /// <summary>Description of GetDocumentActivityReport.</summary>
            public const string GetDocumentActivityReportDescription = "Returns one page of the documents of the parish with their previews, downloads and distinct users between startDate and endDate (both required, both included, at most 366 days). Optional category; search the title; sort previews (default), downloads, users, title, category, lastActivity.";

            /// <summary>Summary of GetExpiringDocuments.</summary>
            public const string GetExpiringDocumentsSummary = "Get the documents that expire soon";

            /// <summary>Description of GetExpiringDocuments.</summary>
            public const string GetExpiringDocumentsDescription = "Returns one page of the published documents of the parish that expire in the next 30 days, with the days left. Optional category; search the title; sort expireOn (default, soonest first), title.";

            /// <summary>Summary of GetDocumentFamilies.</summary>
            public const string GetDocumentFamiliesSummary = "Get the families for a document audience";

            /// <summary>Description of GetDocumentFamilies.</summary>
            public const string GetDocumentFamiliesDescription = "Returns one page of the active families of the parish (id, code, name, head of family, member count) for the Selected Families audience of a document. Search the code or the name; always by name. Parish Admin or Pastor only.";

            /// <summary>Summary of GetDocumentFormFields.</summary>
            public const string GetDocumentFormFieldsSummary = "Get the form fields of a PDF file";

            /// <summary>Description of GetDocumentFormFields.</summary>
            public const string GetDocumentFormFieldsDescription = "Reads the AcroForm fields of one PDF file of a document (name, type, fillable) for the field map of a personalized document; 422 when the file is not a PDF or cannot be read. Parish Admin or Pastor only.";

            /// <summary>Summary of GetPersonalisationKeys.</summary>
            public const string GetPersonalisationKeysSummary = "Get the personalization data keys";

            /// <summary>Description of GetPersonalisationKeys.</summary>
            public const string GetPersonalisationKeysDescription = "Returns the fixed list of the data keys (member, family, address, parish, today's date) a PDF field of a personalized document can be filled from.";

            /// <summary>Summary of SaveDocumentFieldMap.</summary>
            public const string SaveDocumentFieldMapSummary = "Save the field map of a PDF file";

            /// <summary>Description of SaveDocumentFieldMap.</summary>
            public const string SaveDocumentFieldMapDescription = "Replaces the field map of one current PDF file of a personalized document: each row maps a text field of the PDF to a data key. An empty list clears the map. Parish Admin or Pastor only.";
        }

        /// <summary>
        /// Swagger text of DocumentFormController.
        /// </summary>
        public static class DocumentForm
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Online Forms of the Document Library (access mode Online Form, feature 320): the fields of a form, its submissions, one submission with its answers, the review and the Excel export. Parish Admin or Pastor only.";

            /// <summary>Summary of GetDocumentForm.</summary>
            public const string GetDocumentFormSummary = "Get the fields of an online form";

            /// <summary>Description of GetDocumentForm.</summary>
            public const string GetDocumentFormDescription = "Returns an Online Form document of the parish with all its fields (active or not, with whether a field has answers: its type is then locked).";

            /// <summary>Summary of SaveDocumentForm.</summary>
            public const string SaveDocumentFormSummary = "Save the fields of an online form";

            /// <summary>Description of SaveDocumentForm.</summary>
            public const string SaveDocumentFormDescription = "Saves the full field list of an Online Form: rows with an id are updated, rows without one are added, left-out fields are deleted (or deactivated when answered). At most 40 active fields; the type of an answered field cannot change; a published form keeps at least one active field.";

            /// <summary>Summary of GetFormSubmissions.</summary>
            public const string GetFormSubmissionsSummary = "Get the submissions of an online form";

            /// <summary>Description of GetFormSubmissions.</summary>
            public const string GetFormSubmissionsDescription = "Returns one page of the submissions of an Online Form. Optional status (1 New, 2 Reviewed); search the submitter or the family; sort submittedAt (default, newest first), userName, familyName, status.";

            /// <summary>Summary of GetFormSubmission.</summary>
            public const string GetFormSubmissionSummary = "Get one form submission";

            /// <summary>Description of GetFormSubmission.</summary>
            public const string GetFormSubmissionDescription = "Returns one submission of an Online Form of the parish with the submitter, the family, the review and the answers.";

            /// <summary>Summary of ReviewFormSubmission.</summary>
            public const string ReviewFormSubmissionSummary = "Mark a form submission as reviewed";

            /// <summary>Description of ReviewFormSubmission.</summary>
            public const string ReviewFormSubmissionDescription = "Marks a submission as reviewed by the signed-in user; a reviewed submission stays as it is.";

            /// <summary>Summary of ExportFormSubmissions.</summary>
            public const string ExportFormSubmissionsSummary = "Export the submissions of an online form";

            /// <summary>Description of ExportFormSubmissions.</summary>
            public const string ExportFormSubmissionsDescription = "Returns the submissions of an Online Form, with the same filters and sort as the list, as an Excel workbook: one row per submission, one column per field. 422 when there are too many rows.";
        }

        /// <summary>
        /// Swagger text of DocumentCenterController.
        /// </summary>
        public static class DocumentCenter
        {
            /// <summary>Text shown under the controller on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Documents Center of the parish (menu Documents Center under My Family): the published, live documents of the signed-in user's parish, their preview and their download, the user's saved documents and the user's downloads of the last 90 days.";

            /// <summary>Summary of GetDocumentCenterSummary.</summary>
            public const string GetDocumentCenterSummarySummary = "Get the Documents Center overview";

            /// <summary>Description of GetDocumentCenterSummary.</summary>
            public const string GetDocumentCenterSummaryDescription = "Returns the active categories with the number of live documents in each and up to 4 featured documents, with only the details each document shows.";

            /// <summary>Summary of GetCenterDocuments.</summary>
            public const string GetCenterDocumentsSummary = "Get the Documents Center documents";

            /// <summary>Description of GetCenterDocuments.</summary>
            public const string GetCenterDocumentsDescription = "Returns one page of the live documents of the parish (search the title, a shown description and the keywords; sort relevant, newest, title; optional category, language, file type pdf, word, excel, image and savedOnly); hidden details are null; each row says whether the user saved it. An empty page is a success whose message is the empty state (with the parish office phone when the parish has one).";

            /// <summary>Summary of PreviewDocument.</summary>
            public const string PreviewDocumentSummary = "Preview a document";

            /// <summary>Description of PreviewDocument.</summary>
            public const string PreviewDocumentDescription = "Returns the file of a live document inline, without its file name, in the given language or the default one, and records the preview; never cached. A Link document has no file (422).";

            /// <summary>Summary of DownloadDocument.</summary>
            public const string DownloadDocumentSummary = "Download a document";

            /// <summary>Description of DownloadDocument.</summary>
            public const string DownloadDocumentDescription = "Returns the file of a live View And Download document as an attachment under its original name and records the download; never cached. A View Only document is refused (403), a Link document has no file (422).";

            /// <summary>Summary of GetMyDownloads.</summary>
            public const string GetMyDownloadsSummary = "Get my downloads";

            /// <summary>Description of GetMyDownloads.</summary>
            public const string GetMyDownloadsDescription = "Returns one page of the signed-in user's document downloads of the last 90 days in the parish, each saying whether the document can still be downloaded. Search the title; sort newest (default), title.";

            /// <summary>Summary of SaveCenterDocument.</summary>
            public const string SaveCenterDocumentSummary = "Save a document";

            /// <summary>Description of SaveCenterDocument.</summary>
            public const string SaveCenterDocumentDescription = "Adds a live document of the parish to the signed-in user's saved list (the star); saving it again is not an error. Read Only on the feature is enough.";

            /// <summary>Summary of UnsaveCenterDocument.</summary>
            public const string UnsaveCenterDocumentSummary = "Remove a saved document";

            /// <summary>Description of UnsaveCenterDocument.</summary>
            public const string UnsaveCenterDocumentDescription = "Removes a document from the signed-in user's saved list; removing one that is not saved is not an error. Read Only on the feature is enough.";

            /// <summary>Summary of GetCenterForm.</summary>
            public const string GetCenterFormSummary = "Get an online form to fill in";

            /// <summary>Description of GetCenterForm.</summary>
            public const string GetCenterFormDescription = "Returns a live Online Form of the parish that the signed-in user may see, with its active fields (label, type, required, options, help text).";

            /// <summary>Summary of SubmitCenterForm.</summary>
            public const string SubmitCenterFormSummary = "Submit an online form";

            /// <summary>Description of SubmitCenterForm.</summary>
            public const string SubmitCenterFormDescription = "Submits the signed-in user's answers to a live Online Form; every answer is checked against its field on the server (the message names the field). The Parish Admin and Pastor users are notified. Read Only on the feature is enough.";

            /// <summary>Summary of GetMyFormSubmissions.</summary>
            public const string GetMyFormSubmissionsSummary = "Get my form submissions";

            /// <summary>Description of GetMyFormSubmissions.</summary>
            public const string GetMyFormSubmissionsDescription = "Returns one page of the signed-in user's form submissions in the parish. Search the form title; sort newest (default), title.";
        }
    }
}
