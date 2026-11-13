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

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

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

            /// <summary>Returns one page of the religious men, religious women or seminarians (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPeople = nameof(GetPeople);

            /// <summary>Returns one religious person with the sacraments, education and formation (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPerson = nameof(GetPerson);

            /// <summary>Returns the lists of the religious person form (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPersonOptions = nameof(GetPersonOptions);

            /// <summary>Adds a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string SavePerson = nameof(SavePerson);

            /// <summary>Updates a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string UpdatePerson = nameof(UpdatePerson);

            /// <summary>Deletes a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string DeletePerson = nameof(DeletePerson);

            /// <summary>Returns the photo of a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Uploads the photo of a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string UploadPhoto = nameof(UploadPhoto);

            /// <summary>Removes the photo of a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string RemovePhoto = nameof(RemovePhoto);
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

            /// <summary>Returns the photo of the signed-in user or of a religious person (ProfileController; ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Uploads the photo of the signed-in user or of a religious person (ProfileController; ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string UploadPhoto = nameof(UploadPhoto);

            /// <summary>Saves the contact details of the signed-in user (ProfileController).</summary>
            public const string UpdateContact = nameof(UpdateContact);

            /// <summary>Removes the photo of the signed-in user or of a religious person (ProfileController; ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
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

            /// <summary>Returns the notes of a member or a staff member (MemberNoteController, StaffNoteController).</summary>
            public const string GetNotes = nameof(GetNotes);

            /// <summary>Returns one note of a member or a staff member (MemberNoteController, StaffNoteController).</summary>
            public const string GetNote = nameof(GetNote);

            /// <summary>Adds a note on a member or a staff member (MemberNoteController, StaffNoteController).</summary>
            public const string SaveNote = nameof(SaveNote);

            /// <summary>Updates a note of a member or a staff member (MemberNoteController, StaffNoteController).</summary>
            public const string UpdateNote = nameof(UpdateNote);

            /// <summary>Deletes a note of a member or a staff member (MemberNoteController, StaffNoteController).</summary>
            public const string DeleteNote = nameof(DeleteNote);

            /// <summary>Returns one page of the staff of the parish (StaffController).</summary>
            public const string GetStaffList = nameof(GetStaffList);

            /// <summary>Returns one staff member with the roles held (StaffController).</summary>
            public const string GetStaff = nameof(GetStaff);

            /// <summary>Returns the lists of the staff form (StaffController).</summary>
            public const string GetStaffOptions = nameof(GetStaffOptions);

            /// <summary>Returns the photo of a staff member as an image file (StaffController).</summary>
            public const string GetStaffPhoto = nameof(GetStaffPhoto);

            /// <summary>Returns one page of the archived staff of the parish (StaffController).</summary>
            public const string GetArchivedStaff = nameof(GetArchivedStaff);

            /// <summary>Adds a staff member (StaffController, multipart).</summary>
            public const string SaveStaff = nameof(SaveStaff);

            /// <summary>Updates a staff member (StaffController, multipart).</summary>
            public const string UpdateStaff = nameof(UpdateStaff);

            /// <summary>Archives a staff member (StaffController).</summary>
            public const string ArchiveStaff = nameof(ArchiveStaff);

            /// <summary>Restores an archived staff member (StaffController).</summary>
            public const string RestoreStaff = nameof(RestoreStaff);

            /// <summary>Deletes a staff member (StaffController).</summary>
            public const string DeleteStaff = nameof(DeleteStaff);

            /// <summary>Returns one page of the religious men, religious women or seminarians (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPeople = nameof(GetPeople);

            /// <summary>Returns one religious person with the sacraments, education and formation (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPerson = nameof(GetPerson);

            /// <summary>Returns the lists of the religious person form (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPersonOptions = nameof(GetPersonOptions);

            /// <summary>Adds a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string SavePerson = nameof(SavePerson);

            /// <summary>Updates a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string UpdatePerson = nameof(UpdatePerson);

            /// <summary>Deletes a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string DeletePerson = nameof(DeletePerson);

            /// <summary>Returns one page of the institutions of the parish (server-side paging, search by the prefix of the name or the id, sort by code, name, managedBy, establishedOn or city) (InstitutionController).</summary>
            public const string GetInstitutions = nameof(GetInstitutions);

            /// <summary>Returns one institution of the parish with the state and country names (InstitutionController).</summary>
            public const string GetInstitution = nameof(GetInstitution);

            /// <summary>Returns the countries, states, management roles, member types and the parish's country and state (InstitutionController).</summary>
            public const string GetInstitutionOptions = nameof(GetInstitutionOptions);

            /// <summary>Adds an institution to the parish; the id and the e-mail must be free among the live institutions of the parish (InstitutionController).</summary>
            public const string SaveInstitution = nameof(SaveInstitution);

            /// <summary>Updates an institution of the parish (InstitutionController).</summary>
            public const string UpdateInstitution = nameof(UpdateInstitution);

            /// <summary>Deletes (soft delete) an institution of the parish with its office bearers (InstitutionController).</summary>
            public const string DeleteInstitution = nameof(DeleteInstitution);

            /// <summary>Returns the office bearers of one institution of the parish (InstitutionMemberController).</summary>
            public const string GetInstitutionMembers = nameof(GetInstitutionMembers);

            /// <summary>Returns one office bearer of an institution of the parish (InstitutionMemberController).</summary>
            public const string GetInstitutionMember = nameof(GetInstitutionMember);

            /// <summary>Returns one page of the members (InstitutionMemberController).</summary>
            public const string SearchPeople = nameof(SearchPeople);

            /// <summary>Adds an office bearer to an institution of the parish (InstitutionMemberController).</summary>
            public const string SaveInstitutionMember = nameof(SaveInstitutionMember);

            /// <summary>Updates an office bearer (InstitutionMemberController).</summary>
            public const string UpdateInstitutionMember = nameof(UpdateInstitutionMember);

            /// <summary>Removes (soft delete) an office bearer (InstitutionMemberController).</summary>
            public const string DeleteInstitutionMember = nameof(DeleteInstitutionMember);

            /// <summary>Returns the staff import template (.xlsx) with the drop-down lists of the parish (StaffImportController).</summary>
            public const string GetStaffTemplate = nameof(GetStaffTemplate);

            /// <summary>Returns the pending staff upload of the parish with its counts, or null (StaffImportController).</summary>
            public const string GetStaffImport = nameof(GetStaffImport);

            /// <summary>Returns one page of the pending staff rows with their errors (filter on errors, search, paging) (StaffImportController).</summary>
            public const string GetStaffImportRows = nameof(GetStaffImportRows);

            /// <summary>Reads an uploaded staff file and replaces the pending upload with its checked rows (StaffImportController).</summary>
            public const string UploadStaffFile = nameof(UploadStaffFile);

            /// <summary>Saves the staff rows without an error of the pending upload (StaffImportController).</summary>
            public const string ConfirmStaffImport = nameof(ConfirmStaffImport);

            /// <summary>Removes the pending staff upload (StaffImportController).</summary>
            public const string DiscardStaffImport = nameof(DiscardStaffImport);

            /// <summary>Returns the families and members import template (.xlsx) with the drop-down lists of the parish (FamilyImportController).</summary>
            public const string GetFamilyTemplate = nameof(GetFamilyTemplate);

            /// <summary>Returns the pending families and members upload of the parish with its counts, or null (FamilyImportController).</summary>
            public const string GetFamilyImport = nameof(GetFamilyImport);

            /// <summary>Returns one page of the pending family rows with their errors (FamilyImportController).</summary>
            public const string GetFamilyImportRows = nameof(GetFamilyImportRows);

            /// <summary>Returns one page of the pending member rows with their errors (FamilyImportController).</summary>
            public const string GetMemberImportRows = nameof(GetMemberImportRows);

            /// <summary>Reads an uploaded families and members file and replaces the pending upload with its checked rows (FamilyImportController).</summary>
            public const string UploadFamilyFile = nameof(UploadFamilyFile);

            /// <summary>Saves the families without an error of the pending upload with their members (FamilyImportController).</summary>
            public const string ConfirmFamilyImport = nameof(ConfirmFamilyImport);

            /// <summary>Removes the pending families and members upload (FamilyImportController).</summary>
            public const string DiscardFamilyImport = nameof(DiscardFamilyImport);

            /// <summary>Returns one page of the baptism register (BaptismController).</summary>
            public const string GetBaptisms = nameof(GetBaptisms);

            /// <summary>Returns one baptism entry (BaptismController).</summary>
            public const string GetBaptism = nameof(GetBaptism);

            /// <summary>Returns the defaults of the baptism form (BaptismController).</summary>
            public const string GetBaptismOptions = nameof(GetBaptismOptions);

            /// <summary>Returns one page of the members of the parish for the baptism form (BaptismController).</summary>
            public const string SearchBaptismMembers = nameof(SearchBaptismMembers);

            /// <summary>Returns one member of the parish to prefill the baptism form (BaptismController).</summary>
            public const string GetBaptismMember = nameof(GetBaptismMember);

            /// <summary>Returns the data of a baptism certificate with the parish header (BaptismController).</summary>
            public const string GetBaptismCertificate = nameof(GetBaptismCertificate);

            /// <summary>Adds a baptism entry (BaptismController).</summary>
            public const string SaveBaptism = nameof(SaveBaptism);

            /// <summary>Updates a baptism entry (BaptismController).</summary>
            public const string UpdateBaptism = nameof(UpdateBaptism);

            /// <summary>Deletes a baptism entry (BaptismController).</summary>
            public const string DeleteBaptism = nameof(DeleteBaptism);

            /// <summary>Returns one page of the holy eucharist register (EucharistController).</summary>
            public const string GetEucharists = nameof(GetEucharists);

            /// <summary>Returns one holy eucharist entry (EucharistController).</summary>
            public const string GetEucharist = nameof(GetEucharist);

            /// <summary>Returns the defaults of the holy eucharist form (EucharistController).</summary>
            public const string GetEucharistOptions = nameof(GetEucharistOptions);

            /// <summary>Returns one page of the members of the parish for the holy eucharist form (EucharistController).</summary>
            public const string SearchEucharistMembers = nameof(SearchEucharistMembers);

            /// <summary>Returns one member of the parish to prefill the holy eucharist form (EucharistController).</summary>
            public const string GetEucharistMember = nameof(GetEucharistMember);

            /// <summary>Returns the data of a holy eucharist certificate with the parish header (EucharistController).</summary>
            public const string GetEucharistCertificate = nameof(GetEucharistCertificate);

            /// <summary>Adds a holy eucharist entry (EucharistController).</summary>
            public const string SaveEucharist = nameof(SaveEucharist);

            /// <summary>Updates a holy eucharist entry (EucharistController).</summary>
            public const string UpdateEucharist = nameof(UpdateEucharist);

            /// <summary>Deletes a holy eucharist entry (EucharistController).</summary>
            public const string DeleteEucharist = nameof(DeleteEucharist);

            /// <summary>Returns one page of the confirmation register (ConfirmationController).</summary>
            public const string GetConfirmations = nameof(GetConfirmations);

            /// <summary>Returns one confirmation entry (ConfirmationController).</summary>
            public const string GetConfirmation = nameof(GetConfirmation);

            /// <summary>Returns the defaults of the confirmation form (ConfirmationController).</summary>
            public const string GetConfirmationOptions = nameof(GetConfirmationOptions);

            /// <summary>Returns one page of the members of the parish for the confirmation form (ConfirmationController).</summary>
            public const string SearchConfirmationMembers = nameof(SearchConfirmationMembers);

            /// <summary>Returns one member of the parish to prefill the confirmation form (ConfirmationController).</summary>
            public const string GetConfirmationMember = nameof(GetConfirmationMember);

            /// <summary>Returns the data of a confirmation certificate with the parish header (ConfirmationController).</summary>
            public const string GetConfirmationCertificate = nameof(GetConfirmationCertificate);

            /// <summary>Adds a confirmation entry (ConfirmationController).</summary>
            public const string SaveConfirmation = nameof(SaveConfirmation);

            /// <summary>Updates a confirmation entry (ConfirmationController).</summary>
            public const string UpdateConfirmation = nameof(UpdateConfirmation);

            /// <summary>Deletes a confirmation entry (ConfirmationController).</summary>
            public const string DeleteConfirmation = nameof(DeleteConfirmation);

            /// <summary>Returns one page of the matrimony register (MatrimonyController).</summary>
            public const string GetMatrimonies = nameof(GetMatrimonies);

            /// <summary>Returns one matrimony entry (MatrimonyController).</summary>
            public const string GetMatrimony = nameof(GetMatrimony);

            /// <summary>Returns the defaults of the matrimony form (MatrimonyController).</summary>
            public const string GetMatrimonyOptions = nameof(GetMatrimonyOptions);

            /// <summary>Returns one page of the members of the parish for the matrimony form (MatrimonyController).</summary>
            public const string SearchMatrimonyMembers = nameof(SearchMatrimonyMembers);

            /// <summary>Returns one member of the parish to prefill a spouse of the matrimony form (MatrimonyController).</summary>
            public const string GetMatrimonyMember = nameof(GetMatrimonyMember);

            /// <summary>Returns the data of a matrimony certificate with the parish header (MatrimonyController).</summary>
            public const string GetMatrimonyCertificate = nameof(GetMatrimonyCertificate);

            /// <summary>Adds a matrimony entry (MatrimonyController).</summary>
            public const string SaveMatrimony = nameof(SaveMatrimony);

            /// <summary>Updates a matrimony entry (MatrimonyController).</summary>
            public const string UpdateMatrimony = nameof(UpdateMatrimony);

            /// <summary>Deletes a matrimony entry (MatrimonyController).</summary>
            public const string DeleteMatrimony = nameof(DeleteMatrimony);

            /// <summary>Returns one page of the anointing of the sick register (AnointingController).</summary>
            public const string GetAnointings = nameof(GetAnointings);

            /// <summary>Returns one anointing of the sick entry (AnointingController).</summary>
            public const string GetAnointing = nameof(GetAnointing);

            /// <summary>Returns the defaults of the anointing of the sick form (AnointingController).</summary>
            public const string GetAnointingOptions = nameof(GetAnointingOptions);

            /// <summary>Returns one page of the members of the parish for the anointing of the sick form (AnointingController).</summary>
            public const string SearchAnointingMembers = nameof(SearchAnointingMembers);

            /// <summary>Returns one member of the parish to prefill the anointing of the sick form (AnointingController).</summary>
            public const string GetAnointingMember = nameof(GetAnointingMember);

            /// <summary>Adds an anointing of the sick entry (AnointingController).</summary>
            public const string SaveAnointing = nameof(SaveAnointing);

            /// <summary>Updates an anointing of the sick entry (AnointingController).</summary>
            public const string UpdateAnointing = nameof(UpdateAnointing);

            /// <summary>Deletes an anointing of the sick entry (AnointingController).</summary>
            public const string DeleteAnointing = nameof(DeleteAnointing);

            /// <summary>Returns one page of the bereavement and funerals register (FuneralController).</summary>
            public const string GetFunerals = nameof(GetFunerals);

            /// <summary>Returns one funeral entry (FuneralController).</summary>
            public const string GetFuneral = nameof(GetFuneral);

            /// <summary>Returns the defaults of the funeral form (FuneralController).</summary>
            public const string GetFuneralOptions = nameof(GetFuneralOptions);

            /// <summary>Returns one page of the members of the parish for the funeral form (FuneralController).</summary>
            public const string SearchFuneralMembers = nameof(SearchFuneralMembers);

            /// <summary>Returns one member of the parish to prefill the funeral form (FuneralController).</summary>
            public const string GetFuneralMember = nameof(GetFuneralMember);

            /// <summary>Returns the data of a death and burial certificate with the parish header (FuneralController).</summary>
            public const string GetFuneralCertificate = nameof(GetFuneralCertificate);

            /// <summary>Adds a funeral entry (FuneralController).</summary>
            public const string SaveFuneral = nameof(SaveFuneral);

            /// <summary>Updates a funeral entry (FuneralController).</summary>
            public const string UpdateFuneral = nameof(UpdateFuneral);

            /// <summary>Deletes a funeral entry (FuneralController).</summary>
            public const string DeleteFuneral = nameof(DeleteFuneral);

            /// <summary>Returns the Excel template of the baptism import (BaptismImportController).</summary>
            public const string GetBaptismTemplate = nameof(GetBaptismTemplate);

            /// <summary>Returns the pending baptism upload (BaptismImportController).</summary>
            public const string GetBaptismImport = nameof(GetBaptismImport);

            /// <summary>Returns one page of the rows of the pending baptism upload (BaptismImportController).</summary>
            public const string GetBaptismImportRows = nameof(GetBaptismImportRows);

            /// <summary>Uploads a baptism workbook and checks its rows (BaptismImportController).</summary>
            public const string UploadBaptismFile = nameof(UploadBaptismFile);

            /// <summary>Saves the rows without an error of the pending baptism upload (BaptismImportController).</summary>
            public const string ConfirmBaptismImport = nameof(ConfirmBaptismImport);

            /// <summary>Deletes the pending baptism upload (BaptismImportController).</summary>
            public const string DiscardBaptismImport = nameof(DiscardBaptismImport);

            /// <summary>Returns the Excel template of the holy eucharist import (EucharistImportController).</summary>
            public const string GetEucharistTemplate = nameof(GetEucharistTemplate);

            /// <summary>Returns the pending holy eucharist upload (EucharistImportController).</summary>
            public const string GetEucharistImport = nameof(GetEucharistImport);

            /// <summary>Returns one page of the rows of the pending holy eucharist upload (EucharistImportController).</summary>
            public const string GetEucharistImportRows = nameof(GetEucharistImportRows);

            /// <summary>Uploads a holy eucharist workbook and checks its rows (EucharistImportController).</summary>
            public const string UploadEucharistFile = nameof(UploadEucharistFile);

            /// <summary>Saves the rows without an error of the pending holy eucharist upload (EucharistImportController).</summary>
            public const string ConfirmEucharistImport = nameof(ConfirmEucharistImport);

            /// <summary>Deletes the pending holy eucharist upload (EucharistImportController).</summary>
            public const string DiscardEucharistImport = nameof(DiscardEucharistImport);

            /// <summary>Returns the Excel template of the confirmation import (ConfirmationImportController).</summary>
            public const string GetConfirmationTemplate = nameof(GetConfirmationTemplate);

            /// <summary>Returns the pending confirmation upload (ConfirmationImportController).</summary>
            public const string GetConfirmationImport = nameof(GetConfirmationImport);

            /// <summary>Returns one page of the rows of the pending confirmation upload (ConfirmationImportController).</summary>
            public const string GetConfirmationImportRows = nameof(GetConfirmationImportRows);

            /// <summary>Uploads a confirmation workbook and checks its rows (ConfirmationImportController).</summary>
            public const string UploadConfirmationFile = nameof(UploadConfirmationFile);

            /// <summary>Saves the rows without an error of the pending confirmation upload (ConfirmationImportController).</summary>
            public const string ConfirmConfirmationImport = nameof(ConfirmConfirmationImport);

            /// <summary>Deletes the pending confirmation upload (ConfirmationImportController).</summary>
            public const string DiscardConfirmationImport = nameof(DiscardConfirmationImport);

            /// <summary>Returns the Excel template of the matrimony import (MatrimonyImportController).</summary>
            public const string GetMatrimonyTemplate = nameof(GetMatrimonyTemplate);

            /// <summary>Returns the pending matrimony upload (MatrimonyImportController).</summary>
            public const string GetMatrimonyImport = nameof(GetMatrimonyImport);

            /// <summary>Returns one page of the rows of the pending matrimony upload (MatrimonyImportController).</summary>
            public const string GetMatrimonyImportRows = nameof(GetMatrimonyImportRows);

            /// <summary>Uploads a matrimony workbook and checks its rows (MatrimonyImportController).</summary>
            public const string UploadMatrimonyFile = nameof(UploadMatrimonyFile);

            /// <summary>Saves the rows without an error of the pending matrimony upload (MatrimonyImportController).</summary>
            public const string ConfirmMatrimonyImport = nameof(ConfirmMatrimonyImport);

            /// <summary>Deletes the pending matrimony upload (MatrimonyImportController).</summary>
            public const string DiscardMatrimonyImport = nameof(DiscardMatrimonyImport);

            /// <summary>Returns one page of the signed-in user's notifications (NotificationController).</summary>
            public const string GetNotifications = nameof(GetNotifications);

            /// <summary>Returns the unread count and the newest unread notifications of the signed-in user (NotificationController).</summary>
            public const string GetNotificationSummary = nameof(GetNotificationSummary);

            /// <summary>Marks one notification of the signed-in user read (NotificationController).</summary>
            public const string MarkNotificationRead = nameof(MarkNotificationRead);

            /// <summary>Marks every notification of the signed-in user read (NotificationController).</summary>
            public const string MarkAllNotificationsRead = nameof(MarkAllNotificationsRead);

            /// <summary>Deletes one notification of the signed-in user (NotificationController).</summary>
            public const string DeleteNotification = nameof(DeleteNotification);

            /// <summary>Returns one page of the register requests of the parish (SacramentRequestController).</summary>
            public const string GetSacramentRequests = nameof(GetSacramentRequests);

            /// <summary>Approves a register request (SacramentRequestController).</summary>
            public const string ApproveSacramentRequest = nameof(ApproveSacramentRequest);

            /// <summary>Rejects a register request (SacramentRequestController).</summary>
            public const string RejectSacramentRequest = nameof(RejectSacramentRequest);

            /// <summary>Asks for a certificate or a correction of a baptism entry (SacramentRequestController).</summary>
            public const string RequestBaptismEntry = nameof(RequestBaptismEntry);

            /// <summary>Asks for a certificate or a correction of a holy eucharist entry (SacramentRequestController).</summary>
            public const string RequestEucharistEntry = nameof(RequestEucharistEntry);

            /// <summary>Asks for a certificate or a correction of a confirmation entry (SacramentRequestController).</summary>
            public const string RequestConfirmationEntry = nameof(RequestConfirmationEntry);

            /// <summary>Asks for a certificate or a correction of a matrimony entry (SacramentRequestController).</summary>
            public const string RequestMatrimonyEntry = nameof(RequestMatrimonyEntry);

            /// <summary>Asks for a certificate or a correction of a funeral entry (SacramentRequestController).</summary>
            public const string RequestFuneralEntry = nameof(RequestFuneralEntry);

            /// <summary>Returns the public registration page of a registration key (PublicRegistrationController, anonymous).</summary>
            public const string GetRegistrationForm = nameof(GetRegistrationForm);

            /// <summary>Saves a public family registration (PublicRegistrationController, anonymous).</summary>
            public const string RegisterFamily = nameof(RegisterFamily);

            /// <summary>Saves a public member registration (PublicRegistrationController, anonymous).</summary>
            public const string RegisterMember = nameof(RegisterMember);

            /// <summary>Returns one page of the online registrations of the parish (RegistrationController).</summary>
            public const string GetRegistrations = nameof(GetRegistrations);

            /// <summary>Returns one registration with its people (RegistrationController).</summary>
            public const string GetRegistration = nameof(GetRegistration);

            /// <summary>Returns the registration key of the parish (RegistrationController).</summary>
            public const string GetRegistrationLink = nameof(GetRegistrationLink);

            /// <summary>Returns one page of the families of the parish for a member registration (RegistrationController).</summary>
            public const string SearchRegistrationFamilies = nameof(SearchRegistrationFamilies);

            /// <summary>Approves a registration (RegistrationController).</summary>
            public const string ApproveRegistration = nameof(ApproveRegistration);

            /// <summary>Rejects a registration (RegistrationController).</summary>
            public const string RejectRegistration = nameof(RejectRegistration);

            /// <summary>Returns one page of the ministries of the controller's kind (CouncilController, AssociationController, CommunityController).</summary>
            public const string GetMinistries = nameof(GetMinistries);

            /// <summary>Returns one ministry of the controller's kind.</summary>
            public const string GetMinistry = nameof(GetMinistry);

            /// <summary>Returns the lists of the member dialog of a ministry.</summary>
            public const string GetMinistryOptions = nameof(GetMinistryOptions);

            /// <summary>Adds a ministry of the controller's kind.</summary>
            public const string SaveMinistry = nameof(SaveMinistry);

            /// <summary>Updates a ministry of the controller's kind.</summary>
            public const string UpdateMinistry = nameof(UpdateMinistry);

            /// <summary>Deletes a ministry of the controller's kind with its members.</summary>
            public const string DeleteMinistry = nameof(DeleteMinistry);

            /// <summary>Returns the members of a ministry.</summary>
            public const string GetMinistryMembers = nameof(GetMinistryMembers);

            /// <summary>Returns one member of a ministry.</summary>
            public const string GetMinistryMember = nameof(GetMinistryMember);

            /// <summary>Returns one page of the people of one type for a ministry member.</summary>
            public const string SearchMinistryPeople = nameof(SearchMinistryPeople);

            /// <summary>Adds a member to a ministry.</summary>
            public const string SaveMinistryMember = nameof(SaveMinistryMember);

            /// <summary>Updates a member of a ministry.</summary>
            public const string UpdateMinistryMember = nameof(UpdateMinistryMember);

            /// <summary>Removes a member of a ministry.</summary>
            public const string DeleteMinistryMember = nameof(DeleteMinistryMember);

            /// <summary>Lists the base communities of the parish (paged).</summary>
            public const string GetBaseCommunities = nameof(GetBaseCommunities);

            /// <summary>Reads one base community.</summary>
            public const string GetBaseCommunity = nameof(GetBaseCommunity);

            /// <summary>Lists the families of a base community.</summary>
            public const string GetBaseCommunityFamilies = nameof(GetBaseCommunityFamilies);

            /// <summary>Lists the members of a base community (paged).</summary>
            public const string GetBaseCommunityMembers = nameof(GetBaseCommunityMembers);

            /// <summary>Lists the heads of the families of a base community (the president choices).</summary>
            public const string GetBaseCommunityPresidents = nameof(GetBaseCommunityPresidents);

            /// <summary>Adds a base community.</summary>
            public const string SaveBaseCommunity = nameof(SaveBaseCommunity);

            /// <summary>Updates a base community.</summary>
            public const string UpdateBaseCommunity = nameof(UpdateBaseCommunity);

            /// <summary>Deletes a base community.</summary>
            public const string DeleteBaseCommunity = nameof(DeleteBaseCommunity);

            /// <summary>Lists the programs of the parish (paged).</summary>
            public const string GetPrograms = nameof(GetPrograms);

            /// <summary>Reads one program.</summary>
            public const string GetProgram = nameof(GetProgram);

            /// <summary>Adds a program.</summary>
            public const string SaveProgram = nameof(SaveProgram);

            /// <summary>Updates a program.</summary>
            public const string UpdateProgram = nameof(UpdateProgram);

            /// <summary>Deletes a program.</summary>
            public const string DeleteProgram = nameof(DeleteProgram);

            /// <summary>Lists the activities of one parent (paged).</summary>
            public const string GetActivities = nameof(GetActivities);

            /// <summary>Reads one activity with its organisers.</summary>
            public const string GetActivity = nameof(GetActivity);

            /// <summary>Reads the parent and the Headed By choices of the activity form.</summary>
            public const string GetActivityOptions = nameof(GetActivityOptions);

            /// <summary>Lists the activities of every kind of a date range (the calendar).</summary>
            public const string GetActivityCalendar = nameof(GetActivityCalendar);

            /// <summary>Adds an activity.</summary>
            public const string SaveActivity = nameof(SaveActivity);

            /// <summary>Updates an activity.</summary>
            public const string UpdateActivity = nameof(UpdateActivity);

            /// <summary>Deletes an activity.</summary>
            public const string DeleteActivity = nameof(DeleteActivity);

            /// <summary>Lists the meetings of one ministry (paged).</summary>
            public const string GetMeetings = nameof(GetMeetings);

            /// <summary>Reads one meeting with its action items and attachments.</summary>
            public const string GetMeeting = nameof(GetMeeting);

            /// <summary>Reads the ministry and the responsible person choices of the meeting form.</summary>
            public const string GetMeetingOptions = nameof(GetMeetingOptions);

            /// <summary>Returns one attachment of a meeting as a PDF file.</summary>
            public const string GetMeetingAttachment = nameof(GetMeetingAttachment);

            /// <summary>Adds a meeting.</summary>
            public const string SaveMeeting = nameof(SaveMeeting);

            /// <summary>Uploads an attachment of a meeting.</summary>
            public const string SaveMeetingAttachment = nameof(SaveMeetingAttachment);

            /// <summary>Updates a meeting.</summary>
            public const string UpdateMeeting = nameof(UpdateMeeting);

            /// <summary>Deletes a meeting.</summary>
            public const string DeleteMeeting = nameof(DeleteMeeting);

            /// <summary>Removes an attachment of a meeting.</summary>
            public const string DeleteMeetingAttachment = nameof(DeleteMeetingAttachment);

            /// <summary>Lists the signed-in user's ministries (the cards).</summary>
            public const string GetMyMinistries = nameof(GetMyMinistries);

            /// <summary>Reads one of the signed-in user's ministries with its members.</summary>
            public const string GetMyMinistry = nameof(GetMyMinistry);

            /// <summary>Lists the activities of one of the signed-in user's ministries (paged).</summary>
            public const string GetMyMinistryActivities = nameof(GetMyMinistryActivities);

            /// <summary>Lists the meetings of one of the signed-in user's ministries (paged).</summary>
            public const string GetMyMinistryMeetings = nameof(GetMyMinistryMeetings);

            /// <summary>Reads one meeting of one of the signed-in user's ministries.</summary>
            public const string GetMyMinistryMeeting = nameof(GetMyMinistryMeeting);

            /// <summary>Returns one attachment of a meeting of one of the signed-in user's ministries as a PDF file.</summary>
            public const string GetMyMinistryAttachment = nameof(GetMyMinistryAttachment);

            /// <summary>Lists the daily readings of the parish (paged).</summary>
            public const string GetDailyReadings = nameof(GetDailyReadings);

            /// <summary>Reads one daily reading.</summary>
            public const string GetDailyReading = nameof(GetDailyReading);

            /// <summary>Adds a daily reading.</summary>
            public const string SaveDailyReading = nameof(SaveDailyReading);

            /// <summary>Updates a daily reading.</summary>
            public const string UpdateDailyReading = nameof(UpdateDailyReading);

            /// <summary>Deletes a daily reading.</summary>
            public const string DeleteDailyReading = nameof(DeleteDailyReading);

            /// <summary>Lists the songs of the parish (paged).</summary>
            public const string GetSongs = nameof(GetSongs);

            /// <summary>Reads one song.</summary>
            public const string GetSong = nameof(GetSong);

            /// <summary>Reads the song categories of the parish.</summary>
            public const string GetSongOptions = nameof(GetSongOptions);

            /// <summary>Adds a song.</summary>
            public const string SaveSong = nameof(SaveSong);

            /// <summary>Adds a song category.</summary>
            public const string SaveSongCategory = nameof(SaveSongCategory);

            /// <summary>Updates a song.</summary>
            public const string UpdateSong = nameof(UpdateSong);

            /// <summary>Deletes a song.</summary>
            public const string DeleteSong = nameof(DeleteSong);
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
        }
    }
}
