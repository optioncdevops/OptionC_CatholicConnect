namespace CatholicConnect.Unified
{
    /// <summary>
    /// Action names of the API endpoints, grouped by service. Use them in the ActionName attribute of a controller action
    /// (<c>[ActionName(ApiActionName.Parish.GetParishes)]</c>) so the route segment and the Swagger operation name stay in one place.
    /// Add a constant as <c>public const string GetParishes = nameof(GetParishes);</c> when an endpoint is built.
    /// </summary>
    public static class ApiActionName
    {
        /// <summary>
        /// Action names of the ParishAcutis service.
        /// </summary>
        public static class ParishAcutis
        {
            /// <summary>Signs an Acutis user in and issues the access token (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Returns the signed-in user, the roles and the menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Returns the profile of the signed-in user (AuthenticationController).</summary>
            public const string GetProfile = nameof(GetProfile);

            /// <summary>Returns the photo of the signed-in user as a file (AuthenticationController).</summary>
            public const string GetMyPhoto = nameof(GetMyPhoto);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Starts the forgot-password flow for an e-mail; anonymous, always the same neutral answer (AuthenticationController).</summary>
            public const string ForgotPassword = nameof(ForgotPassword);

            /// <summary>Checks that a reset-password link is still valid; anonymous (AuthenticationController).</summary>
            public const string ValidateResetToken = nameof(ValidateResetToken);

            /// <summary>Sets a new password with a reset-password token; anonymous (AuthenticationController).</summary>
            public const string ResetPassword = nameof(ResetPassword);

            /// <summary>Creates the one-time transfer that signs an Acutis administrator in as the administrator of a diocese or a parish (DioceseController, ParishController).</summary>
            public const string CreateLoginTransfer = nameof(CreateLoginTransfer);

            /// <summary>Returns a page of Acutis users (UserController).</summary>
            public const string GetUsers = nameof(GetUsers);

            /// <summary>Returns one Acutis user (UserController).</summary>
            public const string GetUser = nameof(GetUser);

            /// <summary>Adds an Acutis user (UserController).</summary>
            public const string SaveUser = nameof(SaveUser);

            /// <summary>Updates an Acutis user (UserController).</summary>
            public const string UpdateUser = nameof(UpdateUser);

            /// <summary>Deletes an Acutis user (UserController).</summary>
            public const string DeleteUser = nameof(DeleteUser);

            /// <summary>Returns the roles an Acutis user can have (UserController).</summary>
            public const string GetRoles = nameof(GetRoles);

            /// <summary>Returns the photo of an Acutis user (UserController).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Returns the countries (LookupController).</summary>
            public const string GetCountries = nameof(GetCountries);

            /// <summary>Returns the states of a country (LookupController).</summary>
            public const string GetStates = nameof(GetStates);

            /// <summary>Returns one page of a Data Acquisition list: Diocese Role, Parish Role, Country or State (SupportDataController).</summary>
            public const string GetSupportData = nameof(GetSupportData);

            /// <summary>Returns one row of a Data Acquisition list (SupportDataController).</summary>
            public const string GetSupportDataById = nameof(GetSupportDataById);

            /// <summary>Returns the countries of the State modal select (SupportDataController).</summary>
            public const string GetCountryOptions = nameof(GetCountryOptions);

            /// <summary>Adds a row to a Data Acquisition list (SupportDataController).</summary>
            public const string SaveSupportData = nameof(SaveSupportData);

            /// <summary>Renames a row of a Data Acquisition list (SupportDataController).</summary>
            public const string UpdateSupportData = nameof(UpdateSupportData);

            /// <summary>Deletes a row of a Data Acquisition list (SupportDataController).</summary>
            public const string DeleteSupportData = nameof(DeleteSupportData);

            /// <summary>Returns one page of the dioceses (DioceseController).</summary>
            public const string GetDioceses = nameof(GetDioceses);

            /// <summary>Returns one diocese with its administrator (DioceseController).</summary>
            public const string GetDiocese = nameof(GetDiocese);

            /// <summary>Returns the country and state lists of the diocese form (DioceseController).</summary>
            public const string GetDioceseOptions = nameof(GetDioceseOptions);

            /// <summary>Adds a diocese with its administrator (DioceseController).</summary>
            public const string SaveDiocese = nameof(SaveDiocese);

            /// <summary>Updates a diocese and its administrator (DioceseController).</summary>
            public const string UpdateDiocese = nameof(UpdateDiocese);

            /// <summary>Deletes a diocese and its administrator (DioceseController).</summary>
            public const string DeleteDiocese = nameof(DeleteDiocese);

            /// <summary>Returns one page of the portal users of a diocese (DioceseController).</summary>
            public const string GetDioceseUsers = nameof(GetDioceseUsers);

            /// <summary>Returns the logo of a diocese or of a parish as an image file (DioceseController, ParishController).</summary>
            public const string GetLogo = nameof(GetLogo);

            /// <summary>Returns one page of the parishes of every diocese (ParishController).</summary>
            public const string GetParishes = nameof(GetParishes);

            /// <summary>Returns one parish with its administrator (ParishController).</summary>
            public const string GetParish = nameof(GetParish);

            /// <summary>Returns the lists of the parish form (ParishController).</summary>
            public const string GetParishOptions = nameof(GetParishOptions);

            /// <summary>Returns one page of the users of a parish (ParishController).</summary>
            public const string GetParishUsers = nameof(GetParishUsers);

            /// <summary>Adds a parish with its administrator (ParishController).</summary>
            public const string SaveParish = nameof(SaveParish);

            /// <summary>Updates a parish and its administrator (ParishController).</summary>
            public const string UpdateParish = nameof(UpdateParish);

            /// <summary>Deletes a parish and its administrator (ParishController).</summary>
            public const string DeleteParish = nameof(DeleteParish);

            /// <summary>Returns the roles of a portal the User Rights screen can edit (UserRightController).</summary>
            public const string GetRightRoles = nameof(GetRightRoles);

            /// <summary>Returns one page of the dioceses for the diocese selector of the User Rights screen (UserRightController).</summary>
            public const string GetRightDioceses = nameof(GetRightDioceses);

            /// <summary>Returns one page of the parishes for the parish selector of the User Rights screen (UserRightController).</summary>
            public const string GetRightParishes = nameof(GetRightParishes);

            /// <summary>Returns the feature tree of a portal with the access of one role (UserRightController).</summary>
            public const string GetRights = nameof(GetRights);

            /// <summary>Saves the access of one role to the features of a portal (UserRightController).</summary>
            public const string SaveRights = nameof(SaveRights);
            /// <summary>Returns one page of the liturgy readings for the grid (LiturgyReadingController).</summary>
            public const string GetReadings = nameof(GetReadings);
            /// <summary>Returns the readings of a window of dates for the calendar view (LiturgyReadingController).</summary>
            public const string GetCalendar = nameof(GetCalendar);
            /// <summary>Returns one liturgy reading with its nine content columns (LiturgyReadingController).</summary>
            public const string GetReading = nameof(GetReading);
            /// <summary>Adds a liturgy reading (LiturgyReadingController).</summary>
            public const string SaveReading = nameof(SaveReading);
            /// <summary>Updates a liturgy reading (LiturgyReadingController).</summary>
            public const string UpdateReading = nameof(UpdateReading);
            /// <summary>Deletes a liturgy reading (LiturgyReadingController).</summary>
            public const string DeleteReading = nameof(DeleteReading);
            /// <summary>Returns the Excel template of the liturgy reading import (LiturgyReadingController).</summary>
            public const string GetTemplate = nameof(GetTemplate);
            /// <summary>Checks an uploaded Excel workbook of liturgy readings without saving it (LiturgyReadingController).</summary>
            public const string ImportValidate = nameof(ImportValidate);
            /// <summary>Saves the readings of an uploaded Excel workbook, all or none (LiturgyReadingController).</summary>
            public const string ImportCommit = nameof(ImportCommit);
        }

        /// <summary>
        /// Action names of the EventAcutis service.
        /// </summary>
        public static class EventAcutis
        {
        }

        /// <summary>
        /// Action names of the Diocese service.
        /// </summary>
        public static class Diocese
        {
            /// <summary>Signs a diocese user in and issues the access token (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Issues a new token for another role the signed-in user holds (AuthenticationController).</summary>
            public const string SwitchRole = nameof(SwitchRole);

            /// <summary>Returns the signed-in user, roles and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Signs in with the one-time transfer made by an Acutis administrator (AuthenticationController); anonymous.</summary>
            public const string ConsumeLoginTransfer = nameof(ConsumeLoginTransfer);

            /// <summary>Returns the signed-in user's diocese (DioceseController).</summary>
            public const string GetDiocese = nameof(GetDiocese);

            /// <summary>Returns the lists of the diocese form (DioceseController).</summary>
            public const string GetDioceseOptions = nameof(GetDioceseOptions);

            /// <summary>Updates the signed-in user's diocese (DioceseController).</summary>
            public const string UpdateDiocese = nameof(UpdateDiocese);

            /// <summary>Returns a page of vicariates (VicariateController).</summary>
            public const string GetVicariates = nameof(GetVicariates);

            /// <summary>Returns one vicariate (VicariateController).</summary>
            public const string GetVicariate = nameof(GetVicariate);

            /// <summary>Returns the lists of the vicariate form (VicariateController).</summary>
            public const string GetVicariateOptions = nameof(GetVicariateOptions);

            /// <summary>Adds a vicariate (VicariateController).</summary>
            public const string SaveVicariate = nameof(SaveVicariate);

            /// <summary>Updates a vicariate (VicariateController).</summary>
            public const string UpdateVicariate = nameof(UpdateVicariate);

            /// <summary>Deletes a vicariate (VicariateController).</summary>
            public const string DeleteVicariate = nameof(DeleteVicariate);

            /// <summary>Returns a page of parishes (ParishController).</summary>
            public const string GetParishes = nameof(GetParishes);

            /// <summary>Returns one parish with its mission parishes, administrator and clergy (ParishController).</summary>
            public const string GetParish = nameof(GetParish);

            /// <summary>Returns the lists of the parish form (ParishController).</summary>
            public const string GetParishOptions = nameof(GetParishOptions);

            /// <summary>Adds a parish (ParishController).</summary>
            public const string SaveParish = nameof(SaveParish);

            /// <summary>Updates a parish (ParishController).</summary>
            public const string UpdateParish = nameof(UpdateParish);

            /// <summary>Deletes a parish (ParishController).</summary>
            public const string DeleteParish = nameof(DeleteParish);

            /// <summary>Returns a page of mission parishes (MissionParishController).</summary>
            public const string GetMissionParishes = nameof(GetMissionParishes);

            /// <summary>Returns one mission parish (MissionParishController).</summary>
            public const string GetMissionParish = nameof(GetMissionParish);

            /// <summary>Returns the lists of the mission parish form (MissionParishController).</summary>
            public const string GetMissionParishOptions = nameof(GetMissionParishOptions);

            /// <summary>Adds a mission parish (MissionParishController).</summary>
            public const string SaveMissionParish = nameof(SaveMissionParish);

            /// <summary>Updates a mission parish (MissionParishController).</summary>
            public const string UpdateMissionParish = nameof(UpdateMissionParish);

            /// <summary>Deletes a mission parish (MissionParishController).</summary>
            public const string DeleteMissionParish = nameof(DeleteMissionParish);
        }

        /// <summary>
        /// Action names of the Parish service.
        /// </summary>
        public static class Parish
        {
            /// <summary>Signs a parish user in and issues the access token (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Issues a new token for another role the signed-in user holds (AuthenticationController).</summary>
            public const string SwitchRole = nameof(SwitchRole);

            /// <summary>Returns the signed-in user, roles and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Signs in with the one-time transfer made by an Acutis administrator (AuthenticationController); anonymous.</summary>
            public const string ConsumeLoginTransfer = nameof(ConsumeLoginTransfer);

            /// <summary>Returns the roles the signed-in user's parish can grant rights to (UserRightController).</summary>
            public const string GetRightRoles = nameof(GetRightRoles);

            /// <summary>Returns the Parish menu with the effective access of one role (UserRightController).</summary>
            public const string GetRights = nameof(GetRights);

            /// <summary>Saves the rights of one role in the signed-in user's parish (UserRightController).</summary>
            public const string SaveRights = nameof(SaveRights);

            /// <summary>Returns one page of a Data Acquisition list of the parish (SupportDataController).</summary>
            public const string GetSupportData = nameof(GetSupportData);

            /// <summary>Returns one row of a Data Acquisition list (SupportDataController).</summary>
            public const string GetSupportDataById = nameof(GetSupportDataById);

            /// <summary>Returns the study levels of the parish for the Program form (SupportDataController).</summary>
            public const string GetStudyLevelOptions = nameof(GetStudyLevelOptions);

            /// <summary>Adds a row to a Data Acquisition list (SupportDataController).</summary>
            public const string SaveSupportData = nameof(SaveSupportData);

            /// <summary>Renames a row of a Data Acquisition list (SupportDataController).</summary>
            public const string UpdateSupportData = nameof(UpdateSupportData);

            /// <summary>Deletes a row of a Data Acquisition list (SupportDataController).</summary>
            public const string DeleteSupportData = nameof(DeleteSupportData);

            /// <summary>Returns the General Settings and the banners of the parish (ParishSettingController).</summary>
            public const string GetSetting = nameof(GetSetting);

            /// <summary>Saves the General Settings of the parish (ParishSettingController).</summary>
            public const string SaveSetting = nameof(SaveSetting);

            /// <summary>Returns one banner image of the parish (ParishSettingController).</summary>
            public const string GetBanner = nameof(GetBanner);

            /// <summary>Uploads a banner image of the parish (ParishSettingController).</summary>
            public const string SaveBanner = nameof(SaveBanner);

            /// <summary>Deletes a banner image of the parish (ParishSettingController).</summary>
            public const string DeleteBanner = nameof(DeleteBanner);

            /// <summary>Returns the profile of the signed-in user (ProfileController).</summary>
            public const string GetProfile = nameof(GetProfile);

            /// <summary>Returns the countries and states of the Contact Details dialog (ProfileController).</summary>
            public const string GetProfileOptions = nameof(GetProfileOptions);

            /// <summary>Returns the photo of the signed-in user (ProfileController).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Uploads the photo of the signed-in user (ProfileController).</summary>
            public const string UploadPhoto = nameof(UploadPhoto);

            /// <summary>Saves the contact details of the signed-in user (ProfileController).</summary>
            public const string UpdateContact = nameof(UpdateContact);

            /// <summary>Removes the photo of the signed-in user (ProfileController).</summary>
            public const string RemovePhoto = nameof(RemovePhoto);

            /// <summary>Returns the diocese of the parish (ChurchProfileController).</summary>
            public const string GetDiocese = nameof(GetDiocese);

            /// <summary>Returns the vicariate of the parish (ChurchProfileController).</summary>
            public const string GetVicariate = nameof(GetVicariate);

            /// <summary>Returns the parish profile with its clergy and mission parishes (ParishProfileController).</summary>
            public const string GetParishProfile = nameof(GetParishProfile);

            /// <summary>Returns the lists of the parish profile edit form (ParishProfileController).</summary>
            public const string GetParishOptions = nameof(GetParishOptions);

            /// <summary>Returns the logo of the parish (ParishProfileController).</summary>
            public const string GetParishLogo = nameof(GetParishLogo);

            /// <summary>Returns the current pastors of the parish (ParishProfileController).</summary>
            public const string GetPastors = nameof(GetPastors);

            /// <summary>Saves the parish profile (ParishProfileController).</summary>
            public const string UpdateParishProfile = nameof(UpdateParishProfile);

            /// <summary>Returns one page of the mission parishes of the parish (MissionParishController).</summary>
            public const string GetMissionParishes = nameof(GetMissionParishes);

            /// <summary>Returns one mission parish (MissionParishController).</summary>
            public const string GetMissionParish = nameof(GetMissionParish);

            /// <summary>Returns the lists of the mission parish form (MissionParishController).</summary>
            public const string GetMissionParishOptions = nameof(GetMissionParishOptions);

            /// <summary>Adds a mission parish (MissionParishController).</summary>
            public const string SaveMissionParish = nameof(SaveMissionParish);

            /// <summary>Updates a mission parish (MissionParishController).</summary>
            public const string UpdateMissionParish = nameof(UpdateMissionParish);

            /// <summary>Deletes a mission parish (MissionParishController).</summary>
            public const string DeleteMissionParish = nameof(DeleteMissionParish);

            /// <summary>Returns one page of the families of the parish (FamilyController).</summary>
            public const string GetFamilies = nameof(GetFamilies);

            /// <summary>Returns one family with its members (FamilyController).</summary>
            public const string GetFamily = nameof(GetFamily);

            /// <summary>Returns the lists of the family form (FamilyController).</summary>
            public const string GetFamilyOptions = nameof(GetFamilyOptions);

            /// <summary>Adds a family with its first members (FamilyController).</summary>
            public const string SaveFamily = nameof(SaveFamily);

            /// <summary>Updates a family (FamilyController).</summary>
            public const string UpdateFamily = nameof(UpdateFamily);

            /// <summary>Deletes a family that has no live member (FamilyController).</summary>
            public const string DeleteFamily = nameof(DeleteFamily);

            /// <summary>Changes the filled fields of several families (FamilyController).</summary>
            public const string BulkUpdateFamilies = nameof(BulkUpdateFamilies);

            /// <summary>Returns the parishes of the diocese a family can move to (FamilyTransferController).</summary>
            public const string GetTransferOptions = nameof(GetTransferOptions);

            /// <summary>Returns the transfers of a family (FamilyTransferController).</summary>
            public const string GetFamilyHistory = nameof(GetFamilyHistory);

            /// <summary>Moves a family to another parish of the diocese (FamilyTransferController).</summary>
            public const string TransferFamily = nameof(TransferFamily);

            /// <summary>Returns one page of the members of the parish (MemberController).</summary>
            public const string GetMembers = nameof(GetMembers);

            /// <summary>Returns one member with its sacrament summary (MemberController).</summary>
            public const string GetMember = nameof(GetMember);

            /// <summary>Returns the lists of the member form (MemberController).</summary>
            public const string GetMemberOptions = nameof(GetMemberOptions);

            /// <summary>Returns the photo of a member (MemberController).</summary>
            public const string GetMemberPhoto = nameof(GetMemberPhoto);

            /// <summary>Adds a member (MemberController).</summary>
            public const string SaveMember = nameof(SaveMember);

            /// <summary>Updates a member (MemberController).</summary>
            public const string UpdateMember = nameof(UpdateMember);

            /// <summary>Deletes a member who is not the head of a family (MemberController).</summary>
            public const string DeleteMember = nameof(DeleteMember);

            /// <summary>Archives a member who is not the head of a family (MemberController).</summary>
            public const string ArchiveMember = nameof(ArchiveMember);

            /// <summary>Restores an archived member (MemberController).</summary>
            public const string RestoreMember = nameof(RestoreMember);

            /// <summary>Returns one page of the archived members of the parish (MemberController).</summary>
            public const string GetArchivedMembers = nameof(GetArchivedMembers);

            /// <summary>Returns the notes of a member (MemberNoteController).</summary>
            public const string GetNotes = nameof(GetNotes);

            /// <summary>Returns one note of a member (MemberNoteController).</summary>
            public const string GetNote = nameof(GetNote);

            /// <summary>Adds a note on a member (MemberNoteController).</summary>
            public const string SaveNote = nameof(SaveNote);

            /// <summary>Updates a note of a member (MemberNoteController).</summary>
            public const string UpdateNote = nameof(UpdateNote);

            /// <summary>Deletes a note of a member (MemberNoteController).</summary>
            public const string DeleteNote = nameof(DeleteNote);
        }

        /// <summary>
        /// Action names of the Event service.
        /// </summary>
        public static class Event
        {
        }

        /// <summary>
        /// Action names of the Donor service.
        /// </summary>
        public static class Donor
        {
            /// <summary>Signs a donor-app user in and issues the access token, or a token limited to choosing an organisation (AuthenticationController); anonymous.</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Issues a new token for the organisation an Admin chooses (AuthenticationController).</summary>
            public const string SelectOrganization = nameof(SelectOrganization);

            /// <summary>Issues a new token for another role the signed-in user holds (AuthenticationController).</summary>
            public const string SwitchRole = nameof(SwitchRole);

            /// <summary>Returns the signed-in user, roles and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Starts the forgot-password flow for an e-mail; anonymous, always the same neutral answer (AuthenticationController).</summary>
            public const string ForgotPassword = nameof(ForgotPassword);

            /// <summary>Sets a new password with a reset-password token; anonymous (AuthenticationController).</summary>
            public const string ResetPassword = nameof(ResetPassword);

            /// <summary>Returns the organisations open for public sign-up; anonymous (RegistrationController).</summary>
            public const string GetOrganizations = nameof(GetOrganizations);

            /// <summary>Tells whether an e-mail is new, an existing account or already a member of an organisation; anonymous (RegistrationController).</summary>
            public const string CheckEmail = nameof(CheckEmail);

            /// <summary>Signs a donor up to an organisation, with the role Donor; anonymous (RegistrationController).</summary>
            public const string SignUp = nameof(SignUp);

            /// <summary>Returns the states of the look-up lists (LookupController).</summary>
            public const string GetStates = nameof(GetStates);

            /// <summary>Returns the countries of the look-up lists (LookupController).</summary>
            public const string GetCountries = nameof(GetCountries);

            /// <summary>Returns the relation types of family groups (LookupController).</summary>
            public const string GetRelationTypes = nameof(GetRelationTypes);

            /// <summary>Returns one page of a list (OrganizationController, DonorController).</summary>
            public const string GetList = nameof(GetList);

            /// <summary>Returns one record by its id (OrganizationController, DonorController).</summary>
            public const string GetById = nameof(GetById);

            /// <summary>Creates a record (OrganizationController, DonorController).</summary>
            public const string Create = nameof(Create);

            /// <summary>Updates a record (OrganizationController, DonorController, ProfileController).</summary>
            public const string Update = nameof(Update);

            /// <summary>Deletes a record (DonorController).</summary>
            public const string Delete = nameof(Delete);

            /// <summary>Stores the logo of an organisation (OrganizationController).</summary>
            public const string UploadLogo = nameof(UploadLogo);

            /// <summary>Returns the logo of an organisation as a file (OrganizationController).</summary>
            public const string GetLogo = nameof(GetLogo);

            /// <summary>Returns one page of the organisation access rights (OrganizationController).</summary>
            public const string GetAccessRights = nameof(GetAccessRights);

            /// <summary>Saves the organisation access rights (OrganizationController).</summary>
            public const string SaveAccessRights = nameof(SaveAccessRights);

            /// <summary>Sets the password of a donor (DonorController).</summary>
            public const string SetPassword = nameof(SetPassword);

            /// <summary>Promotes a donor to Admin or demotes an Admin to donor (DonorController).</summary>
            public const string ChangeRole = nameof(ChangeRole);

            /// <summary>Stores a photo (DonorController, ProfileController).</summary>
            public const string UploadPhoto = nameof(UploadPhoto);

            /// <summary>Returns a photo as a file (DonorController, ProfileController).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Returns one page of the groups of the organisation (DonorController).</summary>
            public const string GetGroups = nameof(GetGroups);

            /// <summary>Returns the members of a group of the organisation (DonorController, InHandController).</summary>
            public const string GetGroupMembers = nameof(GetGroupMembers);

            /// <summary>Returns one page of the donor access rights (DonorController).</summary>
            public const string GetRights = nameof(GetRights);

            /// <summary>Saves the donor access rights (DonorController).</summary>
            public const string SaveRights = nameof(SaveRights);

            /// <summary>Returns the signed-in user's own profile (ProfileController).</summary>
            public const string Get = nameof(Get);

            /// <summary>Returns one page of the groups the signed-in donor created (GroupController).</summary>
            public const string GetCreated = nameof(GetCreated);

            /// <summary>Returns one page of the signed-in donor's invitations and joined groups (GroupController).</summary>
            public const string GetReferred = nameof(GetReferred);

            /// <summary>Invites e-mails to a group (GroupController).</summary>
            public const string Invite = nameof(Invite);

            /// <summary>Saves the admin flag and relation type of group members (GroupController).</summary>
            public const string UpdateMembers = nameof(UpdateMembers);

            /// <summary>Answers the signed-in donor's own invitation (GroupController, MembershipController).</summary>
            public const string Respond = nameof(Respond);

            /// <summary>Leaves a group (GroupController).</summary>
            public const string Exit = nameof(Exit);

            /// <summary>Marks the signed-in donor's own group invitation as read (GroupController).</summary>
            public const string MarkRead = nameof(MarkRead);

            /// <summary>Removes a member from a group (GroupController).</summary>
            public const string RemoveMember = nameof(RemoveMember);

            /// <summary>Returns the pending invitations of e-mails without an account (GroupController).</summary>
            public const string GetPendingInvitations = nameof(GetPendingInvitations);

            /// <summary>Deletes a pending invitation (GroupController).</summary>
            public const string DeletePendingInvitation = nameof(DeletePendingInvitation);

            /// <summary>Returns the history of one of the signed-in donor's organisations (SubscriptionController).</summary>
            public const string GetOrganizationHistory = nameof(GetOrganizationHistory);

            /// <summary>Returns the history of one of the signed-in donor's groups (SubscriptionController).</summary>
            public const string GetGroupHistory = nameof(GetGroupHistory);

            /// <summary>Sets the subscription to an organisation (SubscriptionController).</summary>
            public const string SetOrganization = nameof(SetOrganization);

            /// <summary>Sets the subscription to a group (SubscriptionController).</summary>
            public const string SetGroup = nameof(SetGroup);

            /// <summary>Returns the Import Donors template as a workbook (DonorImportController).</summary>
            public const string GetTemplate = nameof(GetTemplate);

            /// <summary>Reads an uploaded workbook and answers the checked rows; nothing is saved (DonorImportController).</summary>
            public const string Validate = nameof(Validate);

            /// <summary>Checks the edited rows again and imports them (DonorImportController).</summary>
            public const string Commit = nameof(Commit);

            /// <summary>Returns one page of the users of the last import (DonorImportController).</summary>
            public const string GetRevertList = nameof(GetRevertList);

            /// <summary>Reverts the last import (DonorImportController).</summary>
            public const string Revert = nameof(Revert);

            /// <summary>Stores an image of an event (EventController).</summary>
            public const string UploadImage = nameof(UploadImage);

            /// <summary>Deletes an image of an event (EventController).</summary>
            public const string DeleteImage = nameof(DeleteImage);

            /// <summary>Returns an image of an event as a file (EventController).</summary>
            public const string GetImage = nameof(GetImage);

            /// <summary>Returns a bounded picker list (EventController, CategoryController).</summary>
            public const string GetPicker = nameof(GetPicker);

            /// <summary>Returns the lists of the in-hand form: donors, groups, events and categories (InHandController).</summary>
            public const string GetFormData = nameof(GetFormData);

            /// <summary>Returns the offered items of an event (InHandController).</summary>
            public const string GetEventItems = nameof(GetEventItems);

            /// <summary>Returns one page of the paid online donations (DonationController).</summary>
            public const string GetOnline = nameof(GetOnline);

            /// <summary>Returns the online donations of one row of the online list (DonationController).</summary>
            public const string GetOnlineHistory = nameof(GetOnlineHistory);

            /// <summary>Returns one page of the in-hand donations (DonationController).</summary>
            public const string GetInHand = nameof(GetInHand);

            /// <summary>Returns one page of the cheques (DonationController).</summary>
            public const string GetCheques = nameof(GetCheques);

            /// <summary>Approves or rejects a Submitted cheque (DonationController).</summary>
            public const string SetChequeStatus = nameof(SetChequeStatus);

            /// <summary>Returns the donations of one donor of the organisation (DonationController).</summary>
            public const string GetDonorDonations = nameof(GetDonorDonations);

            /// <summary>Returns the donations made for one group of the organisation (DonationController).</summary>
            public const string GetGroupDonations = nameof(GetGroupDonations);

            /// <summary>Returns one page of the signed-in donor's open pledges (CommitmentController).</summary>
            public const string GetMine = nameof(GetMine);

            /// <summary>Returns the events the signed-in donor can pledge to (CommitmentController).</summary>
            public const string GetEventPicker = nameof(GetEventPicker);

            /// <summary>Returns the pledge form of one event (CommitmentController).</summary>
            public const string GetPledgeForm = nameof(GetPledgeForm);

            /// <summary>Saves the signed-in donor's pledges of one event (CommitmentController).</summary>
            public const string SavePledges = nameof(SavePledges);

            /// <summary>Deletes one of the signed-in donor's own pledges (CommitmentController).</summary>
            public const string DeleteMine = nameof(DeleteMine);

            /// <summary>Returns one page of the pledge status per item (PledgeController).</summary>
            public const string GetStatus = nameof(GetStatus);

            /// <summary>Returns the Confirm Donation page of one donor and event (PledgeController).</summary>
            public const string GetConfirmation = nameof(GetConfirmation);

            /// <summary>Records the received quantities of pledges (PledgeController).</summary>
            public const string Confirm = nameof(Confirm);
        }
    }
}
