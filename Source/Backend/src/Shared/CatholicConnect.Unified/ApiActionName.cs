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
            /// <summary>Signs an Event portal user in and issues the access token (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Issues a new token for another role the signed-in user holds (AuthenticationController).</summary>
            public const string SwitchRole = nameof(SwitchRole);

            /// <summary>Returns the signed-in user, roles and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Returns one page of a support data list (SupportDataController).</summary>
            public const string GetSupportData = nameof(GetSupportData);

            /// <summary>Returns one row of a support data list (SupportDataController).</summary>
            public const string GetSupportDataById = nameof(GetSupportDataById);

            /// <summary>Adds a row to a support data list (SupportDataController).</summary>
            public const string SaveSupportData = nameof(SaveSupportData);

            /// <summary>Renames a row of a support data list (SupportDataController).</summary>
            public const string UpdateSupportData = nameof(UpdateSupportData);

            /// <summary>Deletes a row of a support data list (SupportDataController).</summary>
            public const string DeleteSupportData = nameof(DeleteSupportData);

            /// <summary>Returns one page of the country list (SupportDataController).</summary>
            public const string GetCountries = nameof(GetCountries);

            /// <summary>Returns one page of the state list (SupportDataController).</summary>
            public const string GetStates = nameof(GetStates);

            /// <summary>Returns one page of the events (EventController).</summary>
            public const string GetEvents = nameof(GetEvents);

            /// <summary>Returns one event with its images (EventController).</summary>
            public const string GetEventById = nameof(GetEventById);

            /// <summary>Adds an event (EventController).</summary>
            public const string SaveEvent = nameof(SaveEvent);

            /// <summary>Updates an event (EventController).</summary>
            public const string UpdateEvent = nameof(UpdateEvent);

            /// <summary>Deletes an event (EventController).</summary>
            public const string DeleteEvent = nameof(DeleteEvent);

            /// <summary>Sets the status of an event (EventController).</summary>
            public const string UpdateEventStatus = nameof(UpdateEventStatus);

            /// <summary>Updates the greetings of an event (EventController).</summary>
            public const string UpdateGreetings = nameof(UpdateGreetings);

            /// <summary>Returns the lists of the event form (EventController).</summary>
            public const string GetEventOptions = nameof(GetEventOptions);

            /// <summary>Returns one page of the coordinator candidates (EventController).</summary>
            public const string GetCoordinators = nameof(GetCoordinators);

            /// <summary>Uploads cover images of an event (EventFileController).</summary>
            public const string UploadEventImages = nameof(UploadEventImages);

            /// <summary>Deletes a cover image of an event (EventFileController).</summary>
            public const string DeleteEventImage = nameof(DeleteEventImage);

            /// <summary>Returns a cover image of an event as a file (EventFileController).</summary>
            public const string GetEventImage = nameof(GetEventImage);

            /// <summary>Uploads the organizer logo of an event (EventFileController).</summary>
            public const string UploadOrganizerLogo = nameof(UploadOrganizerLogo);

            /// <summary>Returns the organizer logo of an event as a file (EventFileController).</summary>
            public const string GetOrganizerLogo = nameof(GetOrganizerLogo);

            /// <summary>Returns the module switches of an event (EventSettingController).</summary>
            public const string GetEventSetting = nameof(GetEventSetting);

            /// <summary>Updates the module switches of an event (EventSettingController).</summary>
            public const string UpdateEventSetting = nameof(UpdateEventSetting);

            /// <summary>Returns the organization profile of the parish (OrganizationProfileController).</summary>
            public const string GetOrganizationProfile = nameof(GetOrganizationProfile);

            /// <summary>Returns the countries and states of the profile form (OrganizationProfileController).</summary>
            public const string GetOrganizationProfileOptions = nameof(GetOrganizationProfileOptions);

            /// <summary>Saves the organization profile of the parish (OrganizationProfileController).</summary>
            public const string SaveOrganizationProfile = nameof(SaveOrganizationProfile);

            /// <summary>Returns one page of the speakers of an event (SpeakerController).</summary>
            public const string GetSpeakers = nameof(GetSpeakers);

            /// <summary>Returns one speaker of an event (SpeakerController).</summary>
            public const string GetSpeakerById = nameof(GetSpeakerById);

            /// <summary>Returns one page of the parish users that can be chosen as speakers (SpeakerController).</summary>
            public const string GetExistingUsers = nameof(GetExistingUsers);

            /// <summary>Adds a speaker to an event (SpeakerController).</summary>
            public const string SaveSpeaker = nameof(SaveSpeaker);

            /// <summary>Updates a speaker of an event (SpeakerController).</summary>
            public const string UpdateSpeaker = nameof(UpdateSpeaker);

            /// <summary>Deletes a speaker of an event (SpeakerController).</summary>
            public const string DeleteSpeaker = nameof(DeleteSpeaker);

            /// <summary>Uploads the logo of a speaker (SpeakerController).</summary>
            public const string UploadSpeakerLogo = nameof(UploadSpeakerLogo);

            /// <summary>Returns the logo of a speaker as a file (SpeakerController).</summary>
            public const string GetSpeakerLogo = nameof(GetSpeakerLogo);

            /// <summary>Removes the logo of a speaker (SpeakerController).</summary>
            public const string DeleteSpeakerLogo = nameof(DeleteSpeakerLogo);

            /// <summary>Returns one page of the sponsors of an event (SponsorController).</summary>
            public const string GetSponsors = nameof(GetSponsors);

            /// <summary>Returns one sponsor of an event (SponsorController).</summary>
            public const string GetSponsorById = nameof(GetSponsorById);

            /// <summary>Adds a sponsor to an event (SponsorController).</summary>
            public const string SaveSponsor = nameof(SaveSponsor);

            /// <summary>Updates a sponsor of an event (SponsorController).</summary>
            public const string UpdateSponsor = nameof(UpdateSponsor);

            /// <summary>Deletes a sponsor of an event (SponsorController).</summary>
            public const string DeleteSponsor = nameof(DeleteSponsor);

            /// <summary>Uploads the logo of a sponsor (SponsorController).</summary>
            public const string UploadSponsorLogo = nameof(UploadSponsorLogo);

            /// <summary>Returns the logo of a sponsor as a file (SponsorController).</summary>
            public const string GetSponsorLogo = nameof(GetSponsorLogo);

            /// <summary>Removes the logo of a sponsor (SponsorController).</summary>
            public const string DeleteSponsorLogo = nameof(DeleteSponsorLogo);

            /// <summary>Returns one page of the photos of an event (PhotoGalleryController).</summary>
            public const string GetPhotos = nameof(GetPhotos);

            /// <summary>Returns one photo of an event as a file (PhotoGalleryController).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Uploads photos to the gallery of an event (PhotoGalleryController).</summary>
            public const string UploadPhotos = nameof(UploadPhotos);

            /// <summary>Deletes a photo of an event (PhotoGalleryController).</summary>
            public const string DeletePhoto = nameof(DeletePhoto);

            /// <summary>Returns one page of the tickets of an event (TicketController).</summary>
            public const string GetTickets = nameof(GetTickets);

            /// <summary>Returns one ticket of an event (TicketController).</summary>
            public const string GetTicketById = nameof(GetTicketById);

            /// <summary>Returns the ticket types of the parish for the ticket form (TicketController).</summary>
            public const string GetTicketTypes = nameof(GetTicketTypes);

            /// <summary>Adds a ticket to an event (TicketController).</summary>
            public const string SaveTicket = nameof(SaveTicket);

            /// <summary>Updates a ticket of an event (TicketController).</summary>
            public const string UpdateTicket = nameof(UpdateTicket);

            /// <summary>Deletes a ticket of an event with its discounts (TicketController).</summary>
            public const string DeleteTicket = nameof(DeleteTicket);

            /// <summary>Returns one page of the discounts of an event (DiscountController).</summary>
            public const string GetDiscounts = nameof(GetDiscounts);

            /// <summary>Returns one discount of an event (DiscountController).</summary>
            public const string GetDiscountById = nameof(GetDiscountById);

            /// <summary>Returns the tickets of an event for the discount form (DiscountController).</summary>
            public const string GetDiscountTickets = nameof(GetDiscountTickets);

            /// <summary>Returns the price preview of one order of a ticket (DiscountController).</summary>
            public const string GetPricePreview = nameof(GetPricePreview);

            /// <summary>Adds a discount to a ticket of an event (DiscountController).</summary>
            public const string SaveDiscount = nameof(SaveDiscount);

            /// <summary>Updates a discount of an event (DiscountController).</summary>
            public const string UpdateDiscount = nameof(UpdateDiscount);

            /// <summary>Deletes a discount of an event (DiscountController).</summary>
            public const string DeleteDiscount = nameof(DeleteDiscount);

            /// <summary>Returns the registration settings of an event (RegistrationController).</summary>
            public const string GetRegistrationSettings = nameof(GetRegistrationSettings);

            /// <summary>Saves the registration settings of an event (RegistrationController).</summary>
            public const string SaveRegistrationSettings = nameof(SaveRegistrationSettings);

            /// <summary>Returns the registration form of an event with its questions (RegistrationController).</summary>
            public const string GetRegistrationForm = nameof(GetRegistrationForm);

            /// <summary>Saves the registration form of an event whole (RegistrationController).</summary>
            public const string SaveRegistrationForm = nameof(SaveRegistrationForm);

            /// <summary>Deletes one question of the registration form of an event (RegistrationController).</summary>
            public const string DeleteRegistrationQuestion = nameof(DeleteRegistrationQuestion);

            /// <summary>Returns one page of the invitation recipients of an event (InvitationController).</summary>
            public const string GetInvitations = nameof(GetInvitations);

            /// <summary>Returns the share links of an event (InvitationController).</summary>
            public const string GetShareLinks = nameof(GetShareLinks);

            /// <summary>Saves an invitation of an event and sends its mails when mail sending is on (InvitationController).</summary>
            public const string SendInvitation = nameof(SendInvitation);

            /// <summary>Returns the public page of an event (PublicEventController).</summary>
            public const string GetEvent = nameof(GetEvent);

            /// <summary>Returns a public image of an event (PublicEventController).</summary>
            public const string GetEventFile = nameof(GetEventFile);

            /// <summary>Creates a participant account and signs it in (ParticipantAccountController).</summary>
            public const string SignUp = nameof(SignUp);

            /// <summary>Returns the profile of the signed-in participant (ParticipantAccountController).</summary>
            public const string GetProfile = nameof(GetProfile);

            /// <summary>Mails a new e-mail verification code to the signed-in participant (ParticipantAccountController).</summary>
            public const string SendVerificationCode = nameof(SendVerificationCode);

            /// <summary>Verifies the e-mail address of the signed-in participant with a code (ParticipantAccountController).</summary>
            public const string VerifyEmail = nameof(VerifyEmail);

            /// <summary>Books tickets of an event for the signed-in participant (ParticipantBookingController).</summary>
            public const string SaveBooking = nameof(SaveBooking);

            /// <summary>Returns one page of the bookings of the signed-in participant (ParticipantBookingController).</summary>
            public const string GetMyBookings = nameof(GetMyBookings);

            /// <summary>Returns one booking of the signed-in participant (ParticipantBookingController).</summary>
            public const string GetMyBookingById = nameof(GetMyBookingById);

            /// <summary>Replaces the names and answers of the attendees of a booking (ParticipantBookingController).</summary>
            public const string UpdateAttendees = nameof(UpdateAttendees);

            /// <summary>Starts the payment of a booking that waits for payment (ParticipantBookingController).</summary>
            public const string StartPayment = nameof(StartPayment);

            /// <summary>Returns one page of the notifications of the signed-in participant (ParticipantNotificationController).</summary>
            public const string GetNotifications = nameof(GetNotifications);

            /// <summary>Returns the unread count and the latest notifications (ParticipantNotificationController).</summary>
            public const string GetNotificationSummary = nameof(GetNotificationSummary);

            /// <summary>Marks a notification of the participant read (ParticipantNotificationController).</summary>
            public const string MarkNotificationRead = nameof(MarkNotificationRead);

            /// <summary>Returns one page of the orders (bookings) of an event (OrderController).</summary>
            public const string GetOrders = nameof(GetOrders);

            /// <summary>Returns one page of the attendees of an event (AttendeeController).</summary>
            public const string GetAttendees = nameof(GetAttendees);

            /// <summary>Returns one attendee with the form's questions and tickets, or the blank add form for id 0 (AttendeeController).</summary>
            public const string GetAttendeeById = nameof(GetAttendeeById);

            /// <summary>Returns the attendee import template of an event as an Excel file (AttendeeController).</summary>
            public const string GetImportTemplate = nameof(GetImportTemplate);

            /// <summary>Adds an attendee to an event through a staff booking (AttendeeController).</summary>
            public const string SaveAttendee = nameof(SaveAttendee);

            /// <summary>Imports the attendees of an Excel file, all or none (AttendeeController).</summary>
            public const string ImportAttendees = nameof(ImportAttendees);

            /// <summary>Updates the names, e-mail and answers of an attendee (AttendeeController).</summary>
            public const string UpdateAttendee = nameof(UpdateAttendee);

            /// <summary>Deletes a staff-added or imported attendee (AttendeeController).</summary>
            public const string DeleteAttendee = nameof(DeleteAttendee);

            /// <summary>Returns one page of the attendees of an event for the check-in page (CheckInController).</summary>
            public const string GetCheckIns = nameof(GetCheckIns);

            /// <summary>Checks an attendee in by the attendee code (CheckInController).</summary>
            public const string CheckIn = nameof(CheckIn);

            /// <summary>Checks an attendee in by the row action (CheckInController).</summary>
            public const string CheckInAttendee = nameof(CheckInAttendee);

            /// <summary>Undoes the check-in of an attendee (CheckInController).</summary>
            public const string UndoCheckIn = nameof(UndoCheckIn);

            /// <summary>Returns one page of the people (attendees and speakers) who can get a badge (BadgeController).</summary>
            public const string GetBadgePeople = nameof(GetBadgePeople);

            /// <summary>Returns the badge templates of an event, the system ones first (BadgeController).</summary>
            public const string GetBadgeTemplates = nameof(GetBadgeTemplates);

            /// <summary>Returns one badge template (BadgeController).</summary>
            public const string GetBadgeTemplateById = nameof(GetBadgeTemplateById);

            /// <summary>Returns the background image of a badge template (BadgeController).</summary>
            public const string GetBadgeTemplateImage = nameof(GetBadgeTemplateImage);

            /// <summary>Returns the printable document of one sample badge (BadgeController).</summary>
            public const string PreviewBadge = nameof(PreviewBadge);

            /// <summary>Adds a badge template with an optional background image (BadgeController).</summary>
            public const string SaveBadgeTemplate = nameof(SaveBadgeTemplate);

            /// <summary>Returns the printable document of the badges of the selected people (BadgeController).</summary>
            public const string PrintBadges = nameof(PrintBadges);

            /// <summary>Deletes a badge template of an event (BadgeController).</summary>
            public const string DeleteBadgeTemplate = nameof(DeleteBadgeTemplate);

            /// <summary>Returns one page of the budgets of an event with the summary totals (BudgetController).</summary>
            public const string GetBudgets = nameof(GetBudgets);

            /// <summary>Returns one budget with the form options, or the blank form (BudgetController).</summary>
            public const string GetBudgetById = nameof(GetBudgetById);

            /// <summary>Adds a budget to an event (BudgetController).</summary>
            public const string SaveBudget = nameof(SaveBudget);

            /// <summary>Updates a budget (BudgetController).</summary>
            public const string UpdateBudget = nameof(UpdateBudget);

            /// <summary>Deletes budgets of an event with their expenses (BudgetController).</summary>
            public const string DeleteBudgets = nameof(DeleteBudgets);

            /// <summary>Returns one page of the expenses of a budget (BudgetController).</summary>
            public const string GetExpenses = nameof(GetExpenses);

            /// <summary>Returns one expense (BudgetController).</summary>
            public const string GetExpenseById = nameof(GetExpenseById);

            /// <summary>Adds an expense to a budget (BudgetController).</summary>
            public const string SaveExpense = nameof(SaveExpense);

            /// <summary>Updates an expense (BudgetController).</summary>
            public const string UpdateExpense = nameof(UpdateExpense);

            /// <summary>Deletes an expense with its attachment (BudgetController).</summary>
            public const string DeleteExpense = nameof(DeleteExpense);

            /// <summary>Uploads the attachment of an expense (BudgetController).</summary>
            public const string UploadExpenseAttachment = nameof(UploadExpenseAttachment);

            /// <summary>Removes the attachment of an expense (BudgetController).</summary>
            public const string DeleteExpenseAttachment = nameof(DeleteExpenseAttachment);

            /// <summary>Returns the attachment of an expense as a file (BudgetController).</summary>
            public const string GetExpenseAttachment = nameof(GetExpenseAttachment);

            /// <summary>Returns the whole checklist of an event (ChecklistController).</summary>
            public const string GetTasks = nameof(GetTasks);

            /// <summary>Returns one task with the form options, or the blank form (ChecklistController).</summary>
            public const string GetTaskById = nameof(GetTaskById);

            /// <summary>Adds a task to the checklist (ChecklistController).</summary>
            public const string SaveTask = nameof(SaveTask);

            /// <summary>Updates a task (ChecklistController).</summary>
            public const string UpdateTask = nameof(UpdateTask);

            /// <summary>Deletes a task (ChecklistController).</summary>
            public const string DeleteTask = nameof(DeleteTask);

            /// <summary>Marks a task completed or pending (ChecklistController).</summary>
            public const string SetTaskCompleted = nameof(SetTaskCompleted);

            /// <summary>Marks a task important or not (ChecklistController).</summary>
            public const string SetTaskImportant = nameof(SetTaskImportant);

            /// <summary>Saves the order of the pending tasks (ChecklistController).</summary>
            public const string SaveTaskOrder = nameof(SaveTaskOrder);

            /// <summary>Returns one page of the contacts of the parish (ContactController).</summary>
            public const string GetContacts = nameof(GetContacts);

            /// <summary>Returns one page of the active users of the parish (ContactController).</summary>
            public const string GetParishUsers = nameof(GetParishUsers);

            /// <summary>Returns one contact with the form options, or the options alone (ContactController).</summary>
            public const string GetContactById = nameof(GetContactById);

            /// <summary>Adds a contact (ContactController).</summary>
            public const string SaveContact = nameof(SaveContact);

            /// <summary>Updates a contact (ContactController).</summary>
            public const string UpdateContact = nameof(UpdateContact);

            /// <summary>Deletes a contact (ContactController).</summary>
            public const string DeleteContact = nameof(DeleteContact);

            /// <summary>Sets the favourite flag of a contact (ContactController).</summary>
            public const string SetContactFavourite = nameof(SetContactFavourite);

            /// <summary>Sets the favourite flag of a user of the parish (ContactController).</summary>
            public const string SetUserFavourite = nameof(SetUserFavourite);

            /// <summary>Returns the live streams of an event (LiveStreamController).</summary>
            public const string GetLiveStreams = nameof(GetLiveStreams);

            /// <summary>Returns one live stream (LiveStreamController).</summary>
            public const string GetLiveStreamById = nameof(GetLiveStreamById);

            /// <summary>Adds a live stream to an online event (LiveStreamController).</summary>
            public const string SaveLiveStream = nameof(SaveLiveStream);

            /// <summary>Updates a live stream (LiveStreamController).</summary>
            public const string UpdateLiveStream = nameof(UpdateLiveStream);

            /// <summary>Deletes a live stream (LiveStreamController).</summary>
            public const string DeleteLiveStream = nameof(DeleteLiveStream);

            /// <summary>Returns the live streams of the event of a Confirmed booking of the participant (ParticipantBookingController).</summary>
            public const string GetMyLiveStreams = nameof(GetMyLiveStreams);

            /// <summary>Returns one page of the surveys of a tab (SurveyController).</summary>
            public const string GetSurveys = nameof(GetSurveys);

            /// <summary>Returns one survey with its questions, or the blank form (SurveyController).</summary>
            public const string GetSurveyById = nameof(GetSurveyById);

            /// <summary>Returns the cover image of a survey (SurveyController).</summary>
            public const string GetSurveyImage = nameof(GetSurveyImage);

            /// <summary>Returns the results of a survey (SurveyController).</summary>
            public const string GetSurveyResults = nameof(GetSurveyResults);

            /// <summary>Returns one page of the text answers of a question (SurveyController).</summary>
            public const string GetSurveyTextAnswers = nameof(GetSurveyTextAnswers);

            /// <summary>Returns one page of the respondents of a survey (SurveyController).</summary>
            public const string GetSurveyRespondents = nameof(GetSurveyRespondents);

            /// <summary>Adds a survey (SurveyController).</summary>
            public const string SaveSurvey = nameof(SaveSurvey);

            /// <summary>Uploads the cover image of a survey (SurveyController).</summary>
            public const string UploadSurveyImage = nameof(UploadSurveyImage);

            /// <summary>Shares a survey with attendees of an event (SurveyController).</summary>
            public const string ShareSurvey = nameof(ShareSurvey);

            /// <summary>Updates a survey (SurveyController).</summary>
            public const string UpdateSurvey = nameof(UpdateSurvey);

            /// <summary>Sets the status of a survey (SurveyController).</summary>
            public const string SetSurveyStatus = nameof(SetSurveyStatus);

            /// <summary>Deletes a survey (SurveyController).</summary>
            public const string DeleteSurvey = nameof(DeleteSurvey);

            /// <summary>Removes the cover image of a survey (SurveyController).</summary>
            public const string DeleteSurveyImage = nameof(DeleteSurveyImage);

            /// <summary>Returns one page of the events with their evaluation counts (EvaluationController).</summary>
            public const string GetEvaluations = nameof(GetEvaluations);

            /// <summary>Returns the results of the evaluation of an event (EvaluationController).</summary>
            public const string GetEventEvaluation = nameof(GetEventEvaluation);

            /// <summary>Returns the evaluation form of an event with the user's answers (EvaluationController).</summary>
            public const string GetEvaluationForm = nameof(GetEvaluationForm);

            /// <summary>Saves the user's evaluation of an event (EvaluationController).</summary>
            public const string SaveEvaluation = nameof(SaveEvaluation);

            /// <summary>Returns the surveys of a Confirmed booking of the participant (ParticipantSurveyController).</summary>
            public const string GetMySurveys = nameof(GetMySurveys);

            /// <summary>Returns one survey of a Confirmed booking with the participant's answers (ParticipantSurveyController).</summary>
            public const string GetMySurvey = nameof(GetMySurvey);

            /// <summary>Returns the cover image of a survey of a Confirmed booking (ParticipantSurveyController).</summary>
            public const string GetMySurveyImage = nameof(GetMySurveyImage);

            /// <summary>Saves the participant's answers to a survey (ParticipantSurveyController).</summary>
            public const string SaveMySurvey = nameof(SaveMySurvey);
        }

        /// <summary>
        /// Action names of the Donor service.
        /// </summary>
        public static class Donor
        {
        }
    }
}
