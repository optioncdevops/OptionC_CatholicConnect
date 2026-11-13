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
        /// Swagger text of InstitutionController.
        /// </summary>
        public static class Institution
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The institutions (schools, hospitals and similar bodies) of the signed-in user's parish.";

            /// <summary>Summary of GetInstitutions.</summary>
            public const string GetInstitutionsSummary = "Get the institutions";

            /// <summary>Description of GetInstitutions.</summary>
            public const string GetInstitutionsDescription = "Returns one page of the institutions of the parish (server-side paging, search by the prefix of the name or the id, sort by code, name, managedBy, establishedOn or city).";

            /// <summary>Summary of GetInstitution.</summary>
            public const string GetInstitutionSummary = "Get an institution";

            /// <summary>Description of GetInstitution.</summary>
            public const string GetInstitutionDescription = "Returns one institution of the parish with the state and country names.";

            /// <summary>Summary of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsSummary = "Get the institution form lists";

            /// <summary>Description of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsDescription = "Returns the countries, states, management roles, member types and the parish's country and state.";

            /// <summary>Summary of SaveInstitution.</summary>
            public const string SaveInstitutionSummary = "Add an institution";

            /// <summary>Description of SaveInstitution.</summary>
            public const string SaveInstitutionDescription = "Adds an institution to the parish; the id and the e-mail must be free among the live institutions of the parish.";

            /// <summary>Summary of UpdateInstitution.</summary>
            public const string UpdateInstitutionSummary = "Update an institution";

            /// <summary>Description of UpdateInstitution.</summary>
            public const string UpdateInstitutionDescription = "Updates an institution of the parish.";

            /// <summary>Summary of DeleteInstitution.</summary>
            public const string DeleteInstitutionSummary = "Delete an institution";

            /// <summary>Description of DeleteInstitution.</summary>
            public const string DeleteInstitutionDescription = "Deletes (soft delete) an institution of the parish with its office bearers.";
        }

        /// <summary>
        /// Swagger text of InstitutionMemberController.
        /// </summary>
        public static class InstitutionMember
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The office bearers of the institutions of the signed-in user's parish and their person picker.";

            /// <summary>Summary of GetInstitutionMembers.</summary>
            public const string GetInstitutionMembersSummary = "Get the office bearers";

            /// <summary>Description of GetInstitutionMembers.</summary>
            public const string GetInstitutionMembersDescription = "Returns the office bearers of one institution of the parish, the active first.";

            /// <summary>Summary of GetInstitutionMember.</summary>
            public const string GetInstitutionMemberSummary = "Get an office bearer";

            /// <summary>Description of GetInstitutionMember.</summary>
            public const string GetInstitutionMemberDescription = "Returns one office bearer of an institution of the parish.";

            /// <summary>Summary of SearchPeople.</summary>
            public const string SearchPeopleSummary = "Search the people";

            /// <summary>Description of SearchPeople.</summary>
            public const string SearchPeopleDescription = "Returns one page of the members, religious men or religious women of the parish, or the pastors of the diocese, searched by the prefix of the last or first name.";

            /// <summary>Summary of SaveInstitutionMember.</summary>
            public const string SaveInstitutionMemberSummary = "Add an office bearer";

            /// <summary>Description of SaveInstitutionMember.</summary>
            public const string SaveInstitutionMemberDescription = "Adds an office bearer to an institution of the parish; a person holds an office once.";

            /// <summary>Summary of UpdateInstitutionMember.</summary>
            public const string UpdateInstitutionMemberSummary = "Update an office bearer";

            /// <summary>Description of UpdateInstitutionMember.</summary>
            public const string UpdateInstitutionMemberDescription = "Updates an office bearer; the dates and the status of the same row can change.";

            /// <summary>Summary of DeleteInstitutionMember.</summary>
            public const string DeleteInstitutionMemberSummary = "Remove an office bearer";

            /// <summary>Description of DeleteInstitutionMember.</summary>
            public const string DeleteInstitutionMemberDescription = "Removes (soft delete) an office bearer; the person can be added again.";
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
        /// Swagger text of SacramentRequestController.
        /// </summary>
        public static class SacramentRequest
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The certificate and correction requests about register entries: sent by a parishioner, approved or rejected on New Registrations.";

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
        /// Swagger text of PublicRegistrationController.
        /// </summary>
        public static class PublicRegistration
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The public online registration of a parish (no sign-in, rate limited): the page of a registration key and the family and member submissions.";

            /// <summary>Summary of GetRegistrationForm.</summary>
            public const string GetRegistrationFormSummary = "Get the public registration page";

            /// <summary>Description of GetRegistrationForm.</summary>
            public const string GetRegistrationFormDescription = "Returns the parish card (name, address, pastor name, whether registration is open) and the lists of the registration forms for a registration key.";

            /// <summary>Summary of RegisterFamily.</summary>
            public const string RegisterFamilySummary = "Register a family";

            /// <summary>Description of RegisterFamily.</summary>
            public const string RegisterFamilyDescription = "Sends a family with its members to the parish of the registration key; nothing of it can be read back; the pastor gets a notification.";

            /// <summary>Summary of RegisterMember.</summary>
            public const string RegisterMemberSummary = "Register a member";

            /// <summary>Description of RegisterMember.</summary>
            public const string RegisterMemberDescription = "Sends one person who wants to join a family of the parish of the registration key; the pastor gets a notification.";
        }

        /// <summary>
        /// Swagger text of RegistrationController.
        /// </summary>
        public static class Registration
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The online registrations of the parish on New Registrations: list, view, approve (the family or member is created), reject, the link and the family picker.";

            /// <summary>Summary of GetRegistrations.</summary>
            public const string GetRegistrationsSummary = "Get the registrations";

            /// <summary>Description of GetRegistrations.</summary>
            public const string GetRegistrationsDescription = "Returns one page of the online registrations of the parish (filters type and status; search by the prefix of the name or e-mail; the newest first or by name).";

            /// <summary>Summary of GetRegistration.</summary>
            public const string GetRegistrationSummary = "Get one registration";

            /// <summary>Description of GetRegistration.</summary>
            public const string GetRegistrationDescription = "Returns one registration of the parish with its people.";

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
            public const string ApproveRegistrationDescription = "Approves a waiting registration: a family registration becomes a family with its members, a member registration a member of the chosen family; no sign-in account is created.";

            /// <summary>Summary of RejectRegistration.</summary>
            public const string RejectRegistrationSummary = "Reject a registration";

            /// <summary>Description of RejectRegistration.</summary>
            public const string RejectRegistrationDescription = "Rejects a waiting registration with a reason.";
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
        /// Swagger text of BaseCommunityController.
        /// </summary>
        public static class BaseCommunity
        {
            /// <summary>Text shown under BaseCommunityController on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The base communities of the parish with their families, members and president (menu Base Community).";

            /// <summary>Summary of GetBaseCommunities.</summary>
            public const string GetBaseCommunitiesSummary = "Get the base communities";

            /// <summary>Description of GetBaseCommunities.</summary>
            public const string GetBaseCommunitiesDescription = "Returns one page of the base communities of the parish (search by the prefix of the name; sort name, areaCovered, establishedOn, status) with the president and the family count.";

            /// <summary>Summary of GetBaseCommunity.</summary>
            public const string GetBaseCommunitySummary = "Get one base community";

            /// <summary>Description of GetBaseCommunity.</summary>
            public const string GetBaseCommunityDescription = "Returns one base community of the parish with the president and the family and member counts.";

            /// <summary>Summary of GetBaseCommunityFamilies.</summary>
            public const string GetBaseCommunityFamiliesSummary = "Get the families of a base community";

            /// <summary>Description of GetBaseCommunityFamilies.</summary>
            public const string GetBaseCommunityFamiliesDescription = "Returns the live families of one base community of the parish with their heads and member counts.";

            /// <summary>Summary of GetBaseCommunityMembers.</summary>
            public const string GetBaseCommunityMembersSummary = "Get the members of a base community";

            /// <summary>Description of GetBaseCommunityMembers.</summary>
            public const string GetBaseCommunityMembersDescription = "Returns one page of the members of the families of a base community (search by the prefix of the last or first name; sort name, familyName).";

            /// <summary>Summary of GetBaseCommunityPresidents.</summary>
            public const string GetBaseCommunityPresidentsSummary = "Get the president choices";

            /// <summary>Description of GetBaseCommunityPresidents.</summary>
            public const string GetBaseCommunityPresidentsDescription = "Returns the heads of the live families of a base community, the people who may be its president.";

            /// <summary>Summary of SaveBaseCommunity.</summary>
            public const string SaveBaseCommunitySummary = "Add a base community";

            /// <summary>Description of SaveBaseCommunity.</summary>
            public const string SaveBaseCommunityDescription = "Adds a base community to the parish; the name is unique in the parish and the families join it on the family form.";

            /// <summary>Summary of UpdateBaseCommunity.</summary>
            public const string UpdateBaseCommunitySummary = "Update a base community";

            /// <summary>Description of UpdateBaseCommunity.</summary>
            public const string UpdateBaseCommunityDescription = "Updates a base community of the parish; the president is the head of one of its families.";

            /// <summary>Summary of DeleteBaseCommunity.</summary>
            public const string DeleteBaseCommunitySummary = "Delete a base community";

            /// <summary>Description of DeleteBaseCommunity.</summary>
            public const string DeleteBaseCommunityDescription = "Deletes (soft delete) a base community of the parish; refused while families belong to it.";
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
            public const string ChurchDescription = "The church activities of the parish and the calendar of every activity (menu Activities).";

            /// <summary>Text shown under CouncilActivityController on the Swagger and Scalar pages.</summary>
            public const string CouncilDescription = "The activities of the councils (the Council page's right).";

            /// <summary>Text shown under AssociationActivityController on the Swagger and Scalar pages.</summary>
            public const string AssociationDescription = "The activities of the associations (the Associations page's right).";

            /// <summary>Text shown under CommunityActivityController on the Swagger and Scalar pages.</summary>
            public const string CommunityDescription = "The activities of the communities (the Communities page's right).";

            /// <summary>Text shown under BaseCommunityActivityController on the Swagger and Scalar pages.</summary>
            public const string BaseCommunityDescription = "The activities of the base communities (the Base Community page's right).";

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

            /// <summary>Summary of GetActivityCalendar.</summary>
            public const string GetActivityCalendarSummary = "Get the activity calendar";

            /// <summary>Description of GetActivityCalendar.</summary>
            public const string GetActivityCalendarDescription = "Returns the activities of every kind of the parish starting in a range of at most 62 days, with the parent kind and name.";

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
            public const string ControllerDescription = "The signed-in user's councils, associations and communities, read only (menu Groups).";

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
    }
}
