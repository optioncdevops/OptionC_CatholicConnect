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
