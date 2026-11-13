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
        /// Swagger text of ParishSettingController.
        /// </summary>
        public static class ParishSetting
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The General Settings of the signed-in user's parish: the id and register prefixes, the public registration switch and the banner images.";

            /// <summary>Summary of GetSetting.</summary>
            public const string GetSettingSummary = "Get the settings";

            /// <summary>Description of GetSetting.</summary>
            public const string GetSettingDescription = "Returns the code format switch, the nine prefixes, the registration switch and the banner images of the parish; a parish without saved settings has automatic ids and no prefix.";

            /// <summary>Summary of SaveSetting.</summary>
            public const string SaveSettingSummary = "Save the settings";

            /// <summary>Description of SaveSetting.</summary>
            public const string SaveSettingDescription = "Saves the code format switch, the prefixes (kept only for automatic ids) and the registration switch of the parish in one transaction.";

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

            /// <summary>Summary of RemovePhoto.</summary>
            public const string RemovePhotoSummary = "Remove my photo";

            /// <summary>Description of RemovePhoto.</summary>
            public const string RemovePhotoDescription = "Removes the photo of the signed-in user and its file.";
        }

        /// <summary>
        /// Swagger text of ChurchProfileController.
        /// </summary>
        public static class ChurchProfile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The diocese and the vicariate of the signed-in user's parish, read only.";

            /// <summary>Summary of GetDiocese.</summary>
            public const string GetDioceseSummary = "Get the diocese";

            /// <summary>Description of GetDiocese.</summary>
            public const string GetDioceseDescription = "Returns the diocese of the parish with its bishop and the number of parishes, mission parishes and vicariates.";

            /// <summary>Summary of GetVicariate.</summary>
            public const string GetVicariateSummary = "Get the vicariate";

            /// <summary>Description of GetVicariate.</summary>
            public const string GetVicariateDescription = "Returns the vicariate of the parish with its vicar and counts; 404 when the parish has no vicariate.";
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
            public const string GetProfileDescription = "Returns the parish with the names of its diocese, vicariate, pastor, state and country, its clergy, its mission parishes and whether a logo is stored.";

            /// <summary>Summary of GetOptions.</summary>
            public const string GetOptionsSummary = "Get the profile form lists";

            /// <summary>Description of GetOptions.</summary>
            public const string GetOptionsDescription = "Returns the vicariates of the diocese, the pastor candidates, the clergy candidates, the countries and the states for the edit form.";

            /// <summary>Summary of GetLogo.</summary>
            public const string GetLogoSummary = "Get the parish logo";

            /// <summary>Description of GetLogo.</summary>
            public const string GetLogoDescription = "Returns the logo of the parish as an image file (image/png or image/jpeg).";

            /// <summary>Summary of GetPastors.</summary>
            public const string GetPastorsSummary = "Get the pastors";

            /// <summary>Description of GetPastors.</summary>
            public const string GetPastorsDescription = "Returns the current pastor, associate pastors and assistant pastors of the parish with their role and e-mail.";

            /// <summary>Summary of UpdateParish.</summary>
            public const string UpdateParishSummary = "Save the parish profile";

            /// <summary>Description of UpdateParish.</summary>
            public const string UpdateParishDescription = "Saves the details, vicariate, pastor and clergy of the parish in one transaction, with a new logo (PNG or JPEG, at most 1 MB) or the current one removed; the code and the diocese never change.";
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
            public const string DeleteMissionParishDescription = "Deletes (soft delete) a mission parish of the parish; refused while users are attached to it.";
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

            /// <summary>Summary of SaveFamily.</summary>
            public const string SaveFamilySummary = "Add a family";

            /// <summary>Description of SaveFamily.</summary>
            public const string SaveFamilyDescription = "Adds a family with its first members in one transaction; the codes are generated from the parish counters or typed when the parish types its ids; a member given sign-in access gets an account.";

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
        /// Swagger text of FamilyTransferController.
        /// </summary>
        public static class FamilyTransfer
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Moves a family of the signed-in user's parish to another parish of the diocese and shows the transfer history.";

            /// <summary>Summary of GetTransferOptions.</summary>
            public const string GetTransferOptionsSummary = "Get transfer targets";

            /// <summary>Description of GetTransferOptions.</summary>
            public const string GetTransferOptionsDescription = "Returns the main parishes of the diocese (the own one excluded) and their mission parishes.";

            /// <summary>Summary of GetFamilyHistory.</summary>
            public const string GetFamilyHistorySummary = "Get family history";

            /// <summary>Description of GetFamilyHistory.</summary>
            public const string GetFamilyHistoryDescription = "Returns the transfers of a family of the parish, latest first.";

            /// <summary>Summary of TransferFamily.</summary>
            public const string TransferFamilySummary = "Transfer a family";

            /// <summary>Description of TransferFamily.</summary>
            public const string TransferFamilyDescription = "Moves a family, its members and their sign-in rows to another parish of the diocese in one transaction and records the transfer with the pastor's feedback.";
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
    }
}
