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

            /// <summary>Returns the General Settings and the banners of the diocese (DioceseSettingController).</summary>
            public const string GetSetting = nameof(GetSetting);

            /// <summary>Saves the General Settings of the diocese (DioceseSettingController).</summary>
            public const string SaveSetting = nameof(SaveSetting);

            /// <summary>Returns one banner image of the diocese (DioceseSettingController).</summary>
            public const string GetBanner = nameof(GetBanner);

            /// <summary>Uploads a banner image of the diocese (DioceseSettingController).</summary>
            public const string SaveBanner = nameof(SaveBanner);

            /// <summary>Deletes a banner image of the diocese (DioceseSettingController).</summary>
            public const string DeleteBanner = nameof(DeleteBanner);

            /// <summary>Returns the logo of the diocese (DioceseSettingController).</summary>
            public const string GetLogo = nameof(GetLogo);

            /// <summary>Uploads the logo of the diocese (DioceseSettingController).</summary>
            public const string SaveLogo = nameof(SaveLogo);

            /// <summary>Returns the digital signature of the diocese (DioceseSettingController).</summary>
            public const string GetSignature = nameof(GetSignature);

            /// <summary>Uploads the digital signature of the diocese (DioceseSettingController).</summary>
            public const string SaveSignature = nameof(SaveSignature);

            /// <summary>Downloads the Import Vicariate template (VicariateImportController).</summary>
            public const string GetVicariateTemplate = nameof(GetVicariateTemplate);

            /// <summary>Validates an Import Vicariate workbook (VicariateImportController).</summary>
            public const string ValidateVicariateImport = nameof(ValidateVicariateImport);

            /// <summary>Saves an Import Vicariate workbook (VicariateImportController).</summary>
            public const string CommitVicariateImport = nameof(CommitVicariateImport);

            /// <summary>Downloads the Import Parish template (ParishImportController).</summary>
            public const string GetParishTemplate = nameof(GetParishTemplate);

            /// <summary>Validates an Import Parish workbook (ParishImportController).</summary>
            public const string ValidateParishImport = nameof(ValidateParishImport);

            /// <summary>Saves an Import Parish workbook (ParishImportController).</summary>
            public const string CommitParishImport = nameof(CommitParishImport);

            /// <summary>Downloads the Import Staff template (StaffImportController).</summary>
            public const string GetStaffTemplate = nameof(GetStaffTemplate);

            /// <summary>Validates an Import Staff workbook (StaffImportController).</summary>
            public const string ValidateStaffImport = nameof(ValidateStaffImport);

            /// <summary>Saves an Import Staff workbook (StaffImportController).</summary>
            public const string CommitStaffImport = nameof(CommitStaffImport);

            /// <summary>Deletes a mission parish (MissionParishController).</summary>
            public const string DeleteMissionParish = nameof(DeleteMissionParish);

            /// <summary>Returns a page of institutes (InstituteController).</summary>
            public const string GetInstitutes = nameof(GetInstitutes);

            /// <summary>Returns one institute (InstituteController).</summary>
            public const string GetInstitute = nameof(GetInstitute);

            /// <summary>Adds an institute (InstituteController).</summary>
            public const string SaveInstitute = nameof(SaveInstitute);

            /// <summary>Updates an institute (InstituteController).</summary>
            public const string UpdateInstitute = nameof(UpdateInstitute);

            /// <summary>Deletes an institute (InstituteController).</summary>
            public const string DeleteInstitute = nameof(DeleteInstitute);

            /// <summary>Returns a page of pastors (PriestController).</summary>
            public const string GetPriests = nameof(GetPriests);

            /// <summary>Returns one pastor with the five detail sets (PriestController).</summary>
            public const string GetPriest = nameof(GetPriest);

            /// <summary>Returns the form lists of the pastor form (PriestController).</summary>
            public const string GetPriestOptions = nameof(GetPriestOptions);

            /// <summary>Adds a pastor (PriestController).</summary>
            public const string SavePriest = nameof(SavePriest);

            /// <summary>Updates a pastor (PriestController).</summary>
            public const string UpdatePriest = nameof(UpdatePriest);

            /// <summary>Deletes a pastor (PriestController).</summary>
            public const string DeletePriest = nameof(DeletePriest);

            /// <summary>Returns the photo of a pastor (PriestController).</summary>
            public const string GetPriestPhoto = nameof(GetPriestPhoto);

            /// <summary>Stores the photo of a pastor (PriestController).</summary>
            public const string SavePriestPhoto = nameof(SavePriestPhoto);

            /// <summary>Removes the photo of a pastor (PriestController).</summary>
            public const string DeletePriestPhoto = nameof(DeletePriestPhoto);

            /// <summary>Returns the signature of a pastor (PriestController).</summary>
            public const string GetPriestSignature = nameof(GetPriestSignature);

            /// <summary>Stores the signature of a pastor (PriestController).</summary>
            public const string SavePriestSignature = nameof(SavePriestSignature);

            /// <summary>Removes the signature of a pastor (PriestController).</summary>
            public const string DeletePriestSignature = nameof(DeletePriestSignature);

            /// <summary>Returns one page of the pastors with the parish each serves (PastorTransferController).</summary>
            public const string GetTransferPastors = nameof(GetTransferPastors);

            /// <summary>Returns the parishes a person may be transferred to (PastorTransferController).</summary>
            public const string GetTransferParishes = nameof(GetTransferParishes);

            /// <summary>Transfers people between parishes (PastorTransferController).</summary>
            public const string TransferPastors = nameof(TransferPastors);

            /// <summary>Returns one page of the staff of the diocese (StaffController).</summary>
            public const string GetStaffMembers = nameof(GetStaffMembers);

            /// <summary>Returns one staff member with the role ids (StaffController).</summary>
            public const string GetStaff = nameof(GetStaff);

            /// <summary>Returns the lists of the staff form (StaffController).</summary>
            public const string GetStaffOptions = nameof(GetStaffOptions);

            /// <summary>Returns the photo of a staff member (StaffController).</summary>
            public const string GetStaffPhoto = nameof(GetStaffPhoto);

            /// <summary>Adds a staff member (StaffController).</summary>
            public const string SaveStaff = nameof(SaveStaff);

            /// <summary>Updates a staff member (StaffController).</summary>
            public const string UpdateStaff = nameof(UpdateStaff);

            /// <summary>Stores the photo of a staff member (StaffController).</summary>
            public const string SaveStaffPhoto = nameof(SaveStaffPhoto);

            /// <summary>Deletes a staff member (StaffController).</summary>
            public const string DeleteStaff = nameof(DeleteStaff);

            /// <summary>Removes the photo of a staff member (StaffController).</summary>
            public const string DeleteStaffPhoto = nameof(DeleteStaffPhoto);

            /// <summary>Returns one page of the council bodies of the diocese (CouncilController).</summary>
            public const string GetCouncils = nameof(GetCouncils);

            /// <summary>Returns one council with its members (CouncilController).</summary>
            public const string GetCouncil = nameof(GetCouncil);

            /// <summary>Returns the roles and the people a member of a council may be chosen from (CouncilController).</summary>
            public const string GetCouncilOptions = nameof(GetCouncilOptions);

            /// <summary>Adds a council with its members (CouncilController).</summary>
            public const string SaveCouncil = nameof(SaveCouncil);

            /// <summary>Updates a council and its members (CouncilController).</summary>
            public const string UpdateCouncil = nameof(UpdateCouncil);

            /// <summary>Deletes a council with its members (CouncilController).</summary>
            public const string DeleteCouncil = nameof(DeleteCouncil);

            /// <summary>Returns one page of the commission bodies of the diocese (CommissionController).</summary>
            public const string GetCommissions = nameof(GetCommissions);

            /// <summary>Returns one commission with its members (CommissionController).</summary>
            public const string GetCommission = nameof(GetCommission);

            /// <summary>Returns the roles and the people a member of a commission may be chosen from (CommissionController).</summary>
            public const string GetCommissionOptions = nameof(GetCommissionOptions);

            /// <summary>Adds a commission with its members (CommissionController).</summary>
            public const string SaveCommission = nameof(SaveCommission);

            /// <summary>Updates a commission and its members (CommissionController).</summary>
            public const string UpdateCommission = nameof(UpdateCommission);

            /// <summary>Deletes a commission with its members (CommissionController).</summary>
            public const string DeleteCommission = nameof(DeleteCommission);

            /// <summary>Returns one page of the association bodies of the diocese (AssociationController).</summary>
            public const string GetAssociations = nameof(GetAssociations);

            /// <summary>Returns one association with its members (AssociationController).</summary>
            public const string GetAssociation = nameof(GetAssociation);

            /// <summary>Returns the roles and the people a member of a association may be chosen from (AssociationController).</summary>
            public const string GetAssociationOptions = nameof(GetAssociationOptions);

            /// <summary>Adds a association with its members (AssociationController).</summary>
            public const string SaveAssociation = nameof(SaveAssociation);

            /// <summary>Updates a association and its members (AssociationController).</summary>
            public const string UpdateAssociation = nameof(UpdateAssociation);

            /// <summary>Deletes a association with its members (AssociationController).</summary>
            public const string DeleteAssociation = nameof(DeleteAssociation);

            /// <summary>Returns one page of the community bodies of the diocese (CommunityController).</summary>
            public const string GetCommunities = nameof(GetCommunities);

            /// <summary>Returns one community with its members (CommunityController).</summary>
            public const string GetCommunity = nameof(GetCommunity);

            /// <summary>Returns the roles and the people a member of a community may be chosen from (CommunityController).</summary>
            public const string GetCommunityOptions = nameof(GetCommunityOptions);

            /// <summary>Adds a community with its members (CommunityController).</summary>
            public const string SaveCommunity = nameof(SaveCommunity);

            /// <summary>Updates a community and its members (CommunityController).</summary>
            public const string UpdateCommunity = nameof(UpdateCommunity);

            /// <summary>Deletes a community with its members (CommunityController).</summary>
            public const string DeleteCommunity = nameof(DeleteCommunity);

            /// <summary>Returns the processes of an association (AssociationProcessController).</summary>
            public const string GetAssociationProcesses = nameof(GetAssociationProcesses);

            /// <summary>Adds a process to an association (AssociationProcessController).</summary>
            public const string SaveAssociationProcess = nameof(SaveAssociationProcess);

            /// <summary>Updates a process of an association (AssociationProcessController).</summary>
            public const string UpdateAssociationProcess = nameof(UpdateAssociationProcess);

            /// <summary>Makes a process the active one of its association (AssociationProcessController).</summary>
            public const string ActivateAssociationProcess = nameof(ActivateAssociationProcess);

            /// <summary>Switches a process of an association off (AssociationProcessController).</summary>
            public const string DeactivateAssociationProcess = nameof(DeactivateAssociationProcess);

            /// <summary>Deletes a process of an association (AssociationProcessController).</summary>
            public const string DeleteAssociationProcess = nameof(DeleteAssociationProcess);

            /// <summary>Returns a page of programs (ProgramController).</summary>
            public const string GetPrograms = nameof(GetPrograms);

            /// <summary>Returns one program (ProgramController).</summary>
            public const string GetProgram = nameof(GetProgram);

            /// <summary>Adds a program (ProgramController).</summary>
            public const string SaveProgram = nameof(SaveProgram);

            /// <summary>Updates a program (ProgramController).</summary>
            public const string UpdateProgram = nameof(UpdateProgram);

            /// <summary>Deletes a program (ProgramController).</summary>
            public const string DeleteProgram = nameof(DeleteProgram);

            /// <summary>Returns a page of the activities of one owner (the activity controllers).</summary>
            public const string GetActivities = nameof(GetActivities);

            /// <summary>Returns one activity (the activity controllers).</summary>
            public const string GetActivity = nameof(GetActivity);

            /// <summary>Returns the owner and the Headed By choices of the activity form (the activity controllers).</summary>
            public const string GetActivityOptions = nameof(GetActivityOptions);

            /// <summary>Adds an activity (the activity controllers).</summary>
            public const string SaveActivity = nameof(SaveActivity);

            /// <summary>Updates an activity (the activity controllers).</summary>
            public const string UpdateActivity = nameof(UpdateActivity);

            /// <summary>Deletes an activity (the activity controllers).</summary>
            public const string DeleteActivity = nameof(DeleteActivity);

            /// <summary>Returns a page of the meetings of one ministry (the meeting controllers).</summary>
            public const string GetMeetings = nameof(GetMeetings);

            /// <summary>Returns one meeting (the meeting controllers).</summary>
            public const string GetMeeting = nameof(GetMeeting);

            /// <summary>Returns the ministry and the Responsible Person choices of the meeting form (the meeting controllers).</summary>
            public const string GetMeetingOptions = nameof(GetMeetingOptions);

            /// <summary>Adds a meeting (the meeting controllers).</summary>
            public const string SaveMeeting = nameof(SaveMeeting);

            /// <summary>Updates a meeting (the meeting controllers).</summary>
            public const string UpdateMeeting = nameof(UpdateMeeting);

            /// <summary>Deletes a meeting (the meeting controllers).</summary>
            public const string DeleteMeeting = nameof(DeleteMeeting);

            /// <summary>Downloads one attachment of a meeting (the meeting controllers).</summary>
            public const string GetMeetingAttachment = nameof(GetMeetingAttachment);

            /// <summary>Uploads one PDF attachment to a meeting (the meeting controllers).</summary>
            public const string SaveMeetingAttachment = nameof(SaveMeetingAttachment);

            /// <summary>Removes one attachment of a meeting (the meeting controllers).</summary>
            public const string DeleteMeetingAttachment = nameof(DeleteMeetingAttachment);

            /// <summary>Returns a page of the ministries the signed-in user belongs to (MinistryGroupController).</summary>
            public const string GetMyGroups = nameof(GetMyGroups);

            /// <summary>Returns the header of one group (MinistryGroupController).</summary>
            public const string GetGroup = nameof(GetGroup);

            /// <summary>Returns a page of the members of a group (MinistryGroupController).</summary>
            public const string GetGroupMembers = nameof(GetGroupMembers);

            /// <summary>Returns a page of the activities of a group (MinistryGroupController).</summary>
            public const string GetGroupActivities = nameof(GetGroupActivities);

            /// <summary>Returns a page of the meetings of a group (MinistryGroupController).</summary>
            public const string GetGroupMeetings = nameof(GetGroupMeetings);

            /// <summary>Starts the forgot-password flow for an e-mail; anonymous, always the same neutral answer (AuthenticationController).</summary>
            public const string ForgotPassword = nameof(ForgotPassword);

            /// <summary>Sets a new password with a reset-password token; anonymous (AuthenticationController).</summary>
            public const string ResetPassword = nameof(ResetPassword);

            /// <summary>Lists the roles whose rights the signed-in diocese can edit (UserRightController).</summary>
            public const string GetRightRoles = nameof(GetRightRoles);

            /// <summary>Reads the feature tree with the access of one role in the signed-in diocese (UserRightController).</summary>
            public const string GetRights = nameof(GetRights);

            /// <summary>Saves the rights of one role in the signed-in diocese (UserRightController).</summary>
            public const string SaveRights = nameof(SaveRights);

            /// <summary>Lists one page of a Data Acquisition list (SupportDataController).</summary>
            public const string GetSupportData = nameof(GetSupportData);

            /// <summary>Reads one row of a Data Acquisition list (SupportDataController).</summary>
            public const string GetSupportDataById = nameof(GetSupportDataById);

            /// <summary>Adds a role of the signed-in diocese (SupportDataController).</summary>
            public const string SaveSupportData = nameof(SaveSupportData);

            /// <summary>Renames a role of the signed-in diocese (SupportDataController).</summary>
            public const string UpdateSupportData = nameof(UpdateSupportData);

            /// <summary>Deletes a role of the signed-in diocese (SupportDataController).</summary>
            public const string DeleteSupportData = nameof(DeleteSupportData);

            /// <summary>Reads the profile of the signed-in user (ProfileController).</summary>
            public const string GetProfile = nameof(GetProfile);

            /// <summary>Reads the countries and states of the Contact Details dialog (ProfileController).</summary>
            public const string GetProfileOptions = nameof(GetProfileOptions);

            /// <summary>Returns the photo of the signed-in user (ProfileController).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Uploads the photo of the signed-in user (ProfileController).</summary>
            public const string UploadPhoto = nameof(UploadPhoto);

            /// <summary>Saves the contact details of the signed-in user (ProfileController).</summary>
            public const string UpdateContact = nameof(UpdateContact);

            /// <summary>Removes the photo of the signed-in user (ProfileController).</summary>
            public const string RemovePhoto = nameof(RemovePhoto);

            /// <summary>Returns a page of the announcements the user may see (AnnouncementController).</summary>
            public const string GetAnnouncements = nameof(GetAnnouncements);

            /// <summary>Returns one announcement with its audience (AnnouncementController).</summary>
            public const string GetAnnouncement = nameof(GetAnnouncement);

            /// <summary>Returns the audiences the diocese can address (AnnouncementController).</summary>
            public const string GetAnnouncementOptions = nameof(GetAnnouncementOptions);

            /// <summary>Adds an announcement (AnnouncementController).</summary>
            public const string SaveAnnouncement = nameof(SaveAnnouncement);

            /// <summary>Updates an announcement (AnnouncementController).</summary>
            public const string UpdateAnnouncement = nameof(UpdateAnnouncement);

            /// <summary>Deletes an announcement (AnnouncementController).</summary>
            public const string DeleteAnnouncement = nameof(DeleteAnnouncement);

            /// <summary>Returns the Bishop's message (BishopMessageController).</summary>
            public const string GetMessage = nameof(GetMessage);

            /// <summary>Saves the Bishop's message (BishopMessageController).</summary>
            public const string SaveMessage = nameof(SaveMessage);

            /// <summary>Returns the dashboard of the signed-in user's diocese (DashboardController).</summary>
            public const string GetDashboard = nameof(GetDashboard);

            /// <summary>Returns the parishes of the directory (ReportController).</summary>
            public const string GetDirectoryParishes = nameof(GetDirectoryParishes);

            /// <summary>Returns the mission parishes of the directory (ReportController).</summary>
            public const string GetDirectoryMissionParishes = nameof(GetDirectoryMissionParishes);

            /// <summary>Returns the active associations of the directory (ReportController).</summary>
            public const string GetDirectoryAssociations = nameof(GetDirectoryAssociations);

            /// <summary>Returns the active communities of the directory (ReportController).</summary>
            public const string GetDirectoryCommunities = nameof(GetDirectoryCommunities);

            /// <summary>Returns the institutes of the report (ReportController).</summary>
            public const string GetInstituteReport = nameof(GetInstituteReport);

            /// <summary>Returns the institute members of the report (ReportController).</summary>
            public const string GetInstituteMemberReport = nameof(GetInstituteMemberReport);

            /// <summary>Returns the institutions of the report (ReportController).</summary>
            public const string GetInstitutionReport = nameof(GetInstitutionReport);

            /// <summary>Returns the postings of the pastor transfer report (ReportController).</summary>
            public const string GetPastorTransferReport = nameof(GetPastorTransferReport);

            /// <summary>Returns the parishes of the Parish filter of the pastor transfer report (ReportController).</summary>
            public const string GetPastorTransferReportOptions = nameof(GetPastorTransferReportOptions);

            /// <summary>Returns a page of the custom reports of the diocese (CustomReportController).</summary>
            public const string GetCustomReports = nameof(GetCustomReports);

            /// <summary>Returns one custom report with its column ids (CustomReportController).</summary>
            public const string GetCustomReport = nameof(GetCustomReport);

            /// <summary>Returns the column catalogue of a custom report type (CustomReportController).</summary>
            public const string GetCustomReportColumns = nameof(GetCustomReportColumns);

            /// <summary>Adds a custom report (CustomReportController).</summary>
            public const string SaveCustomReport = nameof(SaveCustomReport);

            /// <summary>Updates a custom report (CustomReportController).</summary>
            public const string UpdateCustomReport = nameof(UpdateCustomReport);

            /// <summary>Deletes a custom report (CustomReportController).</summary>
            public const string DeleteCustomReport = nameof(DeleteCustomReport);

            /// <summary>Runs a custom report, saved or as a builder preview (CustomReportController).</summary>
            public const string RunCustomReport = nameof(RunCustomReport);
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
        }
    }
}
