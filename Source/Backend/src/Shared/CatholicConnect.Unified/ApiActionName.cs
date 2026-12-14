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

            /// <summary>Returns a page of Acutis users (UserController); a page of the portal accounts of a congregation (CongregationUserController).</summary>
            public const string GetUsers = nameof(GetUsers);

            /// <summary>Returns one Acutis user (UserController).</summary>
            public const string GetUser = nameof(GetUser);

            /// <summary>Adds an Acutis user (UserController); adds the Provincial of a congregation or province (CongregationUserController).</summary>
            public const string SaveUser = nameof(SaveUser);

            /// <summary>Updates an Acutis user (UserController); updates a portal account of a congregation (CongregationUserController).</summary>
            public const string UpdateUser = nameof(UpdateUser);

            /// <summary>Deactivates a portal account of a congregation (CongregationUserController).</summary>
            public const string DeactivateUser = nameof(DeactivateUser);

            /// <summary>Activates or deactivates an Acutis user (UserController).</summary>
            public const string UpdateUserStatus = nameof(UpdateUserStatus);

            /// <summary>Sets a new password of an Acutis user (UserController); of a portal account of a congregation (CongregationUserController).</summary>
            public const string ResetUserPassword = nameof(ResetUserPassword);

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

            /// <summary>Returns the dashboard counts of the dioceses and the parishes by Customers Type (DashboardController).</summary>
            public const string GetDashboardSummary = nameof(GetDashboardSummary);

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

            /// <summary>Returns one page of the Acutis roles (RoleController).</summary>
            public const string GetRoleList = nameof(GetRoleList);

            /// <summary>Returns one Acutis role (RoleController).</summary>
            public const string GetRoleById = nameof(GetRoleById);

            /// <summary>Adds an Acutis role (RoleController).</summary>
            public const string SaveRole = nameof(SaveRole);

            /// <summary>Renames an Acutis role (RoleController).</summary>
            public const string UpdateRole = nameof(UpdateRole);

            /// <summary>Deletes an Acutis role (RoleController).</summary>
            public const string DeleteRole = nameof(DeleteRole);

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
            /// <summary>Lists the congregation master, paged (CongregationController).</summary>
            public const string GetCongregations = nameof(GetCongregations);
            /// <summary>Gets one congregation of the master (CongregationController).</summary>
            public const string GetCongregation = nameof(GetCongregation);
            /// <summary>Gets the matching active congregations and the dioceses (CongregationController).</summary>
            public const string GetCongregationOptions = nameof(GetCongregationOptions);
            /// <summary>Adds a congregation to the master (CongregationController).</summary>
            public const string SaveCongregation = nameof(SaveCongregation);
            /// <summary>Updates a congregation of the master (CongregationController).</summary>
            public const string UpdateCongregation = nameof(UpdateCongregation);
            /// <summary>Deletes a congregation of the master (CongregationController).</summary>
            public const string DeleteCongregation = nameof(DeleteCongregation);
            /// <summary>Returns the logo of a congregation as a file (CongregationController).</summary>
            public const string GetCongregationLogo = nameof(GetCongregationLogo);
            /// <summary>Uploads the logo of a congregation (CongregationController).</summary>
            public const string SaveCongregationLogo = nameof(SaveCongregationLogo);
            /// <summary>Removes the logo of a congregation (CongregationController).</summary>
            public const string DeleteCongregationLogo = nameof(DeleteCongregationLogo);
            /// <summary>Lists the provinces of a congregation, paged (CongregationProvinceController).</summary>
            public const string GetProvinces = nameof(GetProvinces);
            /// <summary>Gets one province (CongregationProvinceController).</summary>
            public const string GetProvince = nameof(GetProvince);
            /// <summary>Adds a province to a congregation (CongregationProvinceController).</summary>
            public const string SaveProvince = nameof(SaveProvince);
            /// <summary>Updates a province (CongregationProvinceController).</summary>
            public const string UpdateProvince = nameof(UpdateProvince);
            /// <summary>Deletes a province (CongregationProvinceController).</summary>
            public const string DeleteProvince = nameof(DeleteProvince);
            /// <summary>Lists the dioceses' congregation requests, paged (CongregationRequestController).</summary>
            public const string GetRequests = nameof(GetRequests);
            /// <summary>Gets one congregation request with the similar congregations (CongregationRequestController).</summary>
            public const string GetRequest = nameof(GetRequest);
            /// <summary>Approves a congregation request as new or linked (CongregationRequestController).</summary>
            public const string ApproveRequest = nameof(ApproveRequest);
            /// <summary>Rejects a congregation request with a note (CongregationRequestController).</summary>
            public const string RejectRequest = nameof(RejectRequest);

            /// <summary>Returns the CFR sync overview: whether CFR is configured and the counts per entity type (CfrSyncController).</summary>
            public const string GetCfrSyncStatus = nameof(GetCfrSyncStatus);
            /// <summary>Returns one page of the dioceses, parishes, missions and administrators with the status of their latest CFR push (CfrSyncController).</summary>
            public const string GetCfrSyncList = nameof(GetCfrSyncList);
            /// <summary>Returns the audit history of one entity of the CFR sync (CfrSyncController).</summary>
            public const string GetCfrSyncAudit = nameof(GetCfrSyncAudit);
            /// <summary>Pushes one bounded batch of dioceses, parishes and administrators to CFR, or previews it (CfrSyncController).</summary>
            public const string RunCfrSync = nameof(RunCfrSync);
            /// <summary>Pushes one entity to CFR again (CfrSyncController).</summary>
            public const string RetryCfrSyncRow = nameof(RetryCfrSyncRow);
            /// <summary>Returns one page of the parishes waiting for, or given up by, the automatic CFR sync (CfrSyncQueueController).</summary>
            public const string GetCfrSyncQueue = nameof(GetCfrSyncQueue);
            /// <summary>Queues one parish for the automatic CFR sync (CfrSyncQueueController).</summary>
            public const string QueueCfrSyncParish = nameof(QueueCfrSyncParish);
            /// <summary>Queues every live parish that was never synced to CFR (CfrSyncQueueController).</summary>
            public const string QueueCfrSyncPending = nameof(QueueCfrSyncPending);
            /// <summary>Queues a given-up row again (CfrSyncQueueController).</summary>
            public const string RetryCfrSyncQueueItem = nameof(RetryCfrSyncQueueItem);
            /// <summary>Turns Enable CFR on or off for a Donor and Event organisation (OrganizationCfrSyncController).</summary>
            public const string UpdateCfrEnabled = nameof(UpdateCfrEnabled);
            /// <summary>Lists the Donor and Event organisations of optionccom_ed, paged (OrganizationController).</summary>
            public const string GetOrganizations = nameof(GetOrganizations);
            /// <summary>Gets one Donor and Event organisation (OrganizationController).</summary>
            public const string GetOrganization = nameof(GetOrganization);
            /// <summary>Gets the states and countries of the organisation form (OrganizationController).</summary>
            public const string GetOrganizationOptions = nameof(GetOrganizationOptions);
            /// <summary>Adds a Donor and Event organisation with its first Admin account (OrganizationController).</summary>
            public const string SaveOrganization = nameof(SaveOrganization);
            /// <summary>Updates a Donor and Event organisation (OrganizationController).</summary>
            public const string UpdateOrganization = nameof(UpdateOrganization);
            /// <summary>Lists the organisations whose Donor licence has not ended, with their Donor and Event access, paged (OrganizationAccessRightController).</summary>
            public const string GetOrganizationAccessRights = nameof(GetOrganizationAccessRights);
            /// <summary>Saves the Donor and Event access of a page of organisations (OrganizationAccessRightController).</summary>
            public const string SaveOrganizationAccessRights = nameof(SaveOrganizationAccessRights);
            /// <summary>Gets an organisation's logo for the organisation form (OrganizationController).</summary>
            public const string GetOrganizationLogo = nameof(GetOrganizationLogo);
            /// <summary>Uploads an organisation's logo (OrganizationController).</summary>
            public const string SaveOrganizationLogo = nameof(SaveOrganizationLogo);
            /// <summary>Removes an organisation's logo (OrganizationController).</summary>
            public const string DeleteOrganizationLogo = nameof(DeleteOrganizationLogo);
            /// <summary>Gets an organisation's logo without a sign-in, for Donor's server (OrganizationLogoController).</summary>
            public const string GetOrganizationLogoImage = nameof(GetOrganizationLogoImage);
            /// <summary>Lists the institutions of every diocese, paged, read only (InstitutionController, Institutions phase IN4).</summary>
            public const string GetInstitutions = nameof(GetInstitutions);
            /// <summary>Gets one institution with its supporting parishes, read only (InstitutionController).</summary>
            public const string GetInstitution = nameof(GetInstitution);
            /// <summary>Gets the dioceses, institution types and owner kinds of the institution list filters (InstitutionController).</summary>
            public const string GetInstitutionOptions = nameof(GetInstitutionOptions);
            /// <summary>Gets the dashboard figures of the institution register of every diocese (InstitutionController).</summary>
            public const string GetInstitutionSummary = nameof(GetInstitutionSummary);

            /// <summary>Returns one page of the seminaries of every owner (SeminaryController).</summary>
            public const string GetSeminaries = nameof(GetSeminaries);

            /// <summary>Returns one seminary with its stages and ownership transfers (SeminaryController).</summary>
            public const string GetSeminary = nameof(GetSeminary);

            /// <summary>Returns the lists of the Add, Edit and Transfer Ownership forms (SeminaryController).</summary>
            public const string GetSeminaryOptions = nameof(GetSeminaryOptions);

            /// <summary>Adds a seminary for a diocese or a congregation with its first Administrator (SeminaryController).</summary>
            public const string SaveSeminary = nameof(SaveSeminary);

            /// <summary>Changes the details and stages of a seminary (SeminaryController).</summary>
            public const string UpdateSeminary = nameof(UpdateSeminary);

            /// <summary>Activates or deactivates a seminary (SeminaryController).</summary>
            public const string SetSeminaryStatus = nameof(SetSeminaryStatus);

            /// <summary>Moves a seminary to another owner and records the transfer (SeminaryController).</summary>
            public const string TransferSeminaryOwnership = nameof(TransferSeminaryOwnership);

            /// <summary>Gets the MattMoney payment settings of an organisation, never a key (OrganizationPaymentController).</summary>
            public const string GetOrganizationPayment = nameof(GetOrganizationPayment);
            /// <summary>Saves the MattMoney payment settings of an organisation (OrganizationPaymentController).</summary>
            public const string SaveOrganizationPayment = nameof(SaveOrganizationPayment);
        }

        /// <summary>
        /// Action names of the AIAssistant service.
        /// </summary>
        public static class AIAssistant
        {
            /// <summary>Action name of GetAICustomerList.</summary>
            public const string GetAICustomerList = nameof(GetAICustomerList);

            /// <summary>Action name of GetAICustomerById.</summary>
            public const string GetAICustomerById = nameof(GetAICustomerById);

            /// <summary>Action name of SaveAICustomer.</summary>
            public const string SaveAICustomer = nameof(SaveAICustomer);

            /// <summary>Action name of UpdateAICustomer.</summary>
            public const string UpdateAICustomer = nameof(UpdateAICustomer);

            /// <summary>Action name of GetAICustomerUserList.</summary>
            public const string GetAICustomerUserList = nameof(GetAICustomerUserList);

            /// <summary>Action name of SaveAICustomerUsers.</summary>
            public const string SaveAICustomerUsers = nameof(SaveAICustomerUsers);

            /// <summary>Action name of UpdateAICustomerUser.</summary>
            public const string UpdateAICustomerUser = nameof(UpdateAICustomerUser);

            /// <summary>Action name of GetAIProviderList.</summary>
            public const string GetAIProviderList = nameof(GetAIProviderList);

            /// <summary>Action name of GetAIPlatformKeyList.</summary>
            public const string GetAIPlatformKeyList = nameof(GetAIPlatformKeyList);

            /// <summary>Action name of SaveAICustomerKey.</summary>
            public const string SaveAICustomerKey = nameof(SaveAICustomerKey);

            /// <summary>Action name of GetAIAssistantStatus.</summary>
            public const string GetAIAssistantStatus = nameof(GetAIAssistantStatus);

            /// <summary>Action name of GetAIKeyList.</summary>
            public const string GetAIKeyList = nameof(GetAIKeyList);

            /// <summary>Action name of UpdateAIKeyStatus.</summary>
            public const string UpdateAIKeyStatus = nameof(UpdateAIKeyStatus);

            /// <summary>Action name of UpdateAIKey.</summary>
            public const string UpdateAIKey = nameof(UpdateAIKey);

            /// <summary>Action name of GetAIUsageList.</summary>
            public const string GetAIUsageList = nameof(GetAIUsageList);

            /// <summary>Action name of GetAIUsageSummary.</summary>
            public const string GetAIUsageSummary = nameof(GetAIUsageSummary);

            /// <summary>Action name of GetAIProviderCatalogList.</summary>
            public const string GetAIProviderCatalogList = nameof(GetAIProviderCatalogList);

            /// <summary>Action name of UpdateAIProvider.</summary>
            public const string UpdateAIProvider = nameof(UpdateAIProvider);

            /// <summary>Action name of GetAIModelList.</summary>
            public const string GetAIModelList = nameof(GetAIModelList);

            /// <summary>Action name of SaveAIModel.</summary>
            public const string SaveAIModel = nameof(SaveAIModel);

            /// <summary>Action name of UpdateAIModel.</summary>
            public const string UpdateAIModel = nameof(UpdateAIModel);

            /// <summary>Action name of GetAITokenWeightList.</summary>
            public const string GetAITokenWeightList = nameof(GetAITokenWeightList);

            /// <summary>Action name of UpdateAITokenWeight.</summary>
            public const string UpdateAITokenWeight = nameof(UpdateAITokenWeight);

            /// <summary>Action name of TestAIKey (staff connection test of one key).</summary>
            public const string TestAIKey = nameof(TestAIKey);

            /// <summary>Action name of SendAICustomerTestMessage (staff test message for one AI customer).</summary>
            public const string SendAICustomerTestMessage = nameof(SendAICustomerTestMessage);

            /// <summary>Action name of SendAIChatMessage (portal chat).</summary>
            public const string SendAIChatMessage = nameof(SendAIChatMessage);

            /// <summary>Action name of ApproveAIChatAction (the Approve button of an approval card: sends the prepared change to the portal API).</summary>
            public const string ApproveAIChatAction = nameof(ApproveAIChatAction);

            /// <summary>Action name of RejectAIChatAction (the Reject button of an approval card).</summary>
            public const string RejectAIChatAction = nameof(RejectAIChatAction);

            /// <summary>Action name of GetAIChatActionFormList (the in-chat forms the user's role may fill in, and the ones it may not).</summary>
            public const string GetAIChatActionFormList = nameof(GetAIChatActionFormList);

            /// <summary>Action name of PrepareAIChatAction (the Prepare button of an in-chat form: checks the values and stores an approval card).</summary>
            public const string PrepareAIChatAction = nameof(PrepareAIChatAction);

            /// <summary>Action name of StartAIChatConversation (portal chat).</summary>
            public const string StartAIChatConversation = nameof(StartAIChatConversation);

            /// <summary>Action name of GetAIChatModelList (the models the chat user can pick).</summary>
            public const string GetAIChatModelList = nameof(GetAIChatModelList);

            /// <summary>Action name of GetAIAccountModelOptionList (the active models staff can pick for an AI customer).</summary>
            public const string GetAIAccountModelOptionList = nameof(GetAIAccountModelOptionList);

            /// <summary>Action name of GetAIAccountKeyList (the keys of one AI customer: own client keys and linked platform keys).</summary>
            public const string GetAIAccountKeyList = nameof(GetAIAccountKeyList);

            /// <summary>Action name of AddAIAccountPlatformKey (link a platform key to an AI customer).</summary>
            public const string AddAIAccountPlatformKey = nameof(AddAIAccountPlatformKey);

            /// <summary>Action name of UpdateAIAccountPlatformKey (switch the link of a platform key on or off).</summary>
            public const string UpdateAIAccountPlatformKey = nameof(UpdateAIAccountPlatformKey);

            /// <summary>Action name of AddAIPlatformKey (staff adds a platform key stored encrypted).</summary>
            public const string AddAIPlatformKey = nameof(AddAIPlatformKey);

            /// <summary>Action name of AddAIProvider (staff adds an OpenAI compatible provider).</summary>
            public const string AddAIProvider = nameof(AddAIProvider);

            /// <summary>Action name of GetAIChatConversationList (portal chat).</summary>
            public const string GetAIChatConversationList = nameof(GetAIChatConversationList);

            /// <summary>Action name of GetAIChatConversationById (portal chat).</summary>
            public const string GetAIChatConversationById = nameof(GetAIChatConversationById);

            /// <summary>Action name of GetAIKnowledgeVersionList (AI Knowledge page).</summary>
            public const string GetAIKnowledgeVersionList = nameof(GetAIKnowledgeVersionList);

            /// <summary>Action name of GetAIKnowledgePageList (AI Knowledge page).</summary>
            public const string GetAIKnowledgePageList = nameof(GetAIKnowledgePageList);

            /// <summary>Action name of GetAIKnowledgePageById (AI Knowledge page).</summary>
            public const string GetAIKnowledgePageById = nameof(GetAIKnowledgePageById);

            /// <summary>Action name of GetAIKnowledgeDiff (AI Knowledge page).</summary>
            public const string GetAIKnowledgeDiff = nameof(GetAIKnowledgeDiff);

            /// <summary>Action name of GetAIKnowledgePageChangedLines (AI Knowledge page).</summary>
            public const string GetAIKnowledgePageChangedLines = nameof(GetAIKnowledgePageChangedLines);

            /// <summary>Action name of GetAIKnowledgeGlossaryList (AI Knowledge page).</summary>
            public const string GetAIKnowledgeGlossaryList = nameof(GetAIKnowledgeGlossaryList);

            /// <summary>Action name of CreateAIKnowledgeDraft (AI Knowledge page).</summary>
            public const string CreateAIKnowledgeDraft = nameof(CreateAIKnowledgeDraft);

            /// <summary>Action name of SaveAIKnowledgeTerm (AI Knowledge page).</summary>
            public const string SaveAIKnowledgeTerm = nameof(SaveAIKnowledgeTerm);

            /// <summary>Action name of PublishAIKnowledgeVersion (AI Knowledge page).</summary>
            public const string PublishAIKnowledgeVersion = nameof(PublishAIKnowledgeVersion);

            /// <summary>Action name of DiscardAIKnowledgeDraft (AI Knowledge page).</summary>
            public const string DiscardAIKnowledgeDraft = nameof(DiscardAIKnowledgeDraft);

            /// <summary>Action name of UpdateAIKnowledgePage (AI Knowledge page).</summary>
            public const string UpdateAIKnowledgePage = nameof(UpdateAIKnowledgePage);

            /// <summary>Action name of UpdateAIKnowledgeFieldSensitivity (AI Knowledge page).</summary>
            public const string UpdateAIKnowledgeFieldSensitivity = nameof(UpdateAIKnowledgeFieldSensitivity);

            /// <summary>Action name of GetAIKnowledgeFreshness (AI Knowledge page).</summary>
            public const string GetAIKnowledgeFreshness = nameof(GetAIKnowledgeFreshness);

            /// <summary>Action name of GetAIKnowledgeFreshnessList (AI Knowledge page).</summary>
            public const string GetAIKnowledgeFreshnessList = nameof(GetAIKnowledgeFreshnessList);

            /// <summary>Action name of GetAIRuleList (AI Rules page).</summary>
            public const string GetAIRuleList = nameof(GetAIRuleList);

            /// <summary>Action name of GetAIRuleById (AI Rules page).</summary>
            public const string GetAIRuleById = nameof(GetAIRuleById);

            /// <summary>Action name of GetAIRuleHistoryList (AI Rules page).</summary>
            public const string GetAIRuleHistoryList = nameof(GetAIRuleHistoryList);

            /// <summary>Action name of GetAIRulesPack (AI Rules page).</summary>
            public const string GetAIRulesPack = nameof(GetAIRulesPack);

            /// <summary>Action name of SaveAIRule (AI Rules page).</summary>
            public const string SaveAIRule = nameof(SaveAIRule);

            /// <summary>Action name of UpdateAIRule (AI Rules page).</summary>
            public const string UpdateAIRule = nameof(UpdateAIRule);

            /// <summary>Action name of UpdateAIRuleStatus (AI Rules page).</summary>
            public const string UpdateAIRuleStatus = nameof(UpdateAIRuleStatus);

            /// <summary>Action name of GetAIFaqList (AI FAQ page).</summary>
            public const string GetAIFaqList = nameof(GetAIFaqList);

            /// <summary>Action name of GetAIFaqById (AI FAQ page).</summary>
            public const string GetAIFaqById = nameof(GetAIFaqById);

            /// <summary>Action name of AddAIFaq (AI FAQ page).</summary>
            public const string AddAIFaq = nameof(AddAIFaq);

            /// <summary>Action name of UpdateAIFaq (AI FAQ page).</summary>
            public const string UpdateAIFaq = nameof(UpdateAIFaq);

            /// <summary>Action name of UpdateAIFaqStatus (AI FAQ page).</summary>
            public const string UpdateAIFaqStatus = nameof(UpdateAIFaqStatus);

            /// <summary>Action name of GetAIQuestionList (AI FAQ page, top questions).</summary>
            public const string GetAIQuestionList = nameof(GetAIQuestionList);

            /// <summary>Action name of GetAIQuestionById (AI FAQ page, top questions).</summary>
            public const string GetAIQuestionById = nameof(GetAIQuestionById);

            /// <summary>Action name of PromoteAIQuestion (AI FAQ page, top questions).</summary>
            public const string PromoteAIQuestion = nameof(PromoteAIQuestion);

            /// <summary>Action name of DismissAIQuestion (AI FAQ page, top questions).</summary>
            public const string DismissAIQuestion = nameof(DismissAIQuestion);

            /// <summary>Action name of GetAISettingList (AI Settings page).</summary>
            public const string GetAISettingList = nameof(GetAISettingList);

            /// <summary>Action name of UpdateAISettings (AI Settings page).</summary>
            public const string UpdateAISettings = nameof(UpdateAISettings);

            /// <summary>Action name of ResetAISetting (AI Settings page).</summary>
            public const string ResetAISetting = nameof(ResetAISetting);

            /// <summary>Action name of ResetAISettingList (AI Settings page).</summary>
            public const string ResetAISettingList = nameof(ResetAISettingList);
        }

        /// <summary>
        /// Action names of the Seminary service (the Seminary Portal).
        /// </summary>
        public static class Seminary
        {
            /// <summary>Signs a Seminary Portal account in and issues the token (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Enters or switches to one of the signed-in person's seminaries (AuthenticationController).</summary>
            public const string ChooseSeminary = nameof(ChooseSeminary);

            /// <summary>Returns the session of the signed-in person: user, menu and seminaries (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Lists the seminaries the signed-in person may enter (AuthenticationController).</summary>
            public const string GetMySeminaries = nameof(GetMySeminaries);

            /// <summary>Returns the entered seminary with its stages and its current academic year (SeminaryProfileController).</summary>
            public const string GetProfile = nameof(GetProfile);

            /// <summary>Changes the details, stages, address, contact and academic year of the entered seminary (Administration group) (SeminaryProfileController).</summary>
            public const string UpdateProfile = nameof(UpdateProfile);

            /// <summary>Returns one page of the staff of the entered seminary, searched and sorted on the server (StaffController).</summary>
            public const string GetStaffList = nameof(GetStaffList);

            /// <summary>Returns one staff member with every field of the Edit Staff form (StaffController).</summary>
            public const string GetStaff = nameof(GetStaff);

            /// <summary>Returns the User Rights matrix: every staff member whose access has not ended with the ticked menus (StaffController).</summary>
            public const string GetUserRights = nameof(GetUserRights);

            /// <summary>Returns the lists of Add Staff and Edit Staff: the roles the stored procedure defines, the prefixes, the countries and the states (StaffController).</summary>
            public const string GetStaffOptions = nameof(GetStaffOptions);

            /// <summary>Returns the photo of a staff member as an image (StaffController).</summary>
            public const string GetStaffPhoto = nameof(GetStaffPhoto);

            /// <summary>Saves the photo of a staff member, a PNG or JPEG image of at most 1 MB (StaffController).</summary>
            public const string SaveStaffPhoto = nameof(SaveStaffPhoto);

            /// <summary>Removes the photo of a staff member (StaffController).</summary>
            public const string DeleteStaffPhoto = nameof(DeleteStaffPhoto);

            /// <summary>Makes the sign-in account of a staff member active or inactive, the Active switch of the staff list (StaffController).</summary>
            public const string SetStaffActive = nameof(SetStaffActive);

            /// <summary>Adds a staff member; a person without a Seminary Portal account gets one with the password the Admin types (StaffController).</summary>
            public const string SaveStaff = nameof(SaveStaff);

            /// <summary>Changes the roles, permission groups, rights and dates of a staff member; a change of roles resets the User Rights to the defaults (StaffController).</summary>
            public const string UpdateStaff = nameof(UpdateStaff);

            /// <summary>Ends the access of a staff member today (not the Administrator, not oneself) (StaffController).</summary>
            public const string EndStaffAccess = nameof(EndStaffAccess);

            /// <summary>Saves the User Rights matrix; the changes apply at the next sign-in (StaffController).</summary>
            public const string SaveUserRights = nameof(SaveUserRights);

            /// <summary>Replaces the password of a staff member with the one the Admin types (StaffController).</summary>
            public const string SetStaffPassword = nameof(SetStaffPassword);

            /// <summary>Returns every list of the Settings page of the entered seminary (SettingsController).</summary>
            public const string GetSettings = nameof(GetSettings);

            /// <summary>Adds (id 0) or changes a year level (SettingsController).</summary>
            public const string SaveYearLevel = nameof(SaveYearLevel);

            /// <summary>Adds (id 0) or changes a grade of the grade scale (SettingsController).</summary>
            public const string SaveGrade = nameof(SaveGrade);

            /// <summary>Adds (id 0) or changes a value of a master list (SettingsController).</summary>
            public const string SaveMasterValue = nameof(SaveMasterValue);

            /// <summary>Moves a year level one place up or down (SettingsController).</summary>
            public const string MoveYearLevel = nameof(MoveYearLevel);

            /// <summary>Saves the theology prerequisite minimums and the retention of closed records (SettingsController).</summary>
            public const string SaveSettingValues = nameof(SaveSettingValues);

            /// <summary>Deletes a year level that is not in use (SettingsController).</summary>
            public const string DeleteYearLevel = nameof(DeleteYearLevel);

            /// <summary>Deletes a grade that is not in use (SettingsController).</summary>
            public const string DeleteGrade = nameof(DeleteGrade);

            /// <summary>Deletes a master list value that is not in use (SettingsController).</summary>
            public const string DeleteMasterValue = nameof(DeleteMasterValue);

            /// <summary>Returns one page of the applications of the entered seminary (ApplicationController).</summary>
            public const string GetApplications = nameof(GetApplications);

            /// <summary>Returns the number of applications of the entered seminary, in all and by status (ApplicationController).</summary>
            public const string GetApplicationCounts = nameof(GetApplicationCounts);

            /// <summary>Returns one application with its checklist and activity (ApplicationController).</summary>
            public const string GetApplication = nameof(GetApplication);

            /// <summary>Returns the lists of the Admissions forms (ApplicationController).</summary>
            public const string GetApplicationLookups = nameof(GetApplicationLookups);

            /// <summary>Returns the seminarians and applications that may be the same person (ApplicationController).</summary>
            public const string GetApplicationDuplicates = nameof(GetApplicationDuplicates);

            /// <summary>Downloads one paper of the entered seminary (ApplicationController).</summary>
            public const string GetApplicationDocument = nameof(GetApplicationDocument);

            /// <summary>Gives a signed, short-lived link to one paper of the entered seminary (ApplicationController).</summary>
            public const string GetApplicationDocumentLink = nameof(GetApplicationDocumentLink);

            /// <summary>Adds a paper application (ApplicationController).</summary>
            public const string SaveApplication = nameof(SaveApplication);

            /// <summary>Attaches a paper to one checklist row (ApplicationController).</summary>
            public const string SaveApplicationDocument = nameof(SaveApplicationDocument);

            /// <summary>Sets the status, note and expiry of one checklist row (ApplicationController).</summary>
            public const string UpdateChecklistItem = nameof(UpdateChecklistItem);

            /// <summary>Accepts a Ready application (ApplicationController).</summary>
            public const string AcceptApplication = nameof(AcceptApplication);

            /// <summary>Returns an open application to the sponsor (ApplicationController).</summary>
            public const string ReturnApplication = nameof(ReturnApplication);

            /// <summary>Returns one page of the seminarians the caller may see (SeminarianController).</summary>
            public const string GetSeminarians = nameof(GetSeminarians);

            /// <summary>Returns the profile of one seminarian (SeminarianController).</summary>
            public const string GetSeminarian = nameof(GetSeminarian);

            /// <summary>Returns the lists of the Seminarians pages (SeminarianController).</summary>
            public const string GetSeminarianLookups = nameof(GetSeminarianLookups);

            /// <summary>Downloads one paper of a seminarian (SeminarianController).</summary>
            public const string GetSeminarianDocument = nameof(GetSeminarianDocument);

            /// <summary>Records a change of status of a seminarian (SeminarianController).</summary>
            public const string ChangeSeminarianStatus = nameof(ChangeSeminarianStatus);

            /// <summary>Returns one page of the formation grid (FormationController).</summary>
            public const string GetFormation = nameof(GetFormation);

            /// <summary>Returns one page of the pending stage proposals (FormationController).</summary>
            public const string GetFormationProposals = nameof(GetFormationProposals);

            /// <summary>Returns the lists of the Formation page (FormationController).</summary>
            public const string GetFormationLookups = nameof(GetFormationLookups);

            /// <summary>Returns the checks of a move to a stage (FormationController).</summary>
            public const string GetProposalChecks = nameof(GetProposalChecks);

            /// <summary>Proposes the next stage of a seminarian (FormationController).</summary>
            public const string ProposeStage = nameof(ProposeStage);

            /// <summary>Approves a pending stage proposal (FormationController).</summary>
            public const string ApproveProposal = nameof(ApproveProposal);

            /// <summary>Rejects a pending stage proposal (FormationController).</summary>
            public const string RejectProposal = nameof(RejectProposal);

            /// <summary>Assigns a Formator to seminarians (FormationController).</summary>
            public const string AssignFormator = nameof(AssignFormator);

            /// <summary>Records a spiritual director (FormationController).</summary>
            public const string SaveSpiritualDirector = nameof(SaveSpiritualDirector);

            /// <summary>Saves year level changes (FormationController).</summary>
            public const string SaveYearLevels = nameof(SaveYearLevels);

            /// <summary>Records an out-of-order stage change (FormationController).</summary>
            public const string SkipStage = nameof(SkipStage);

            /// <summary>Records the sponsor's decision on a leave (FormationController).</summary>
            public const string DecideLeave = nameof(DecideLeave);

            /// <summary>Returns one page of the evaluations (EvaluationController).</summary>
            public const string GetEvaluations = nameof(GetEvaluations);

            /// <summary>Returns one evaluation (EvaluationController).</summary>
            public const string GetEvaluation = nameof(GetEvaluation);

            /// <summary>Returns the lists of the Evaluations pages (EvaluationController).</summary>
            public const string GetEvaluationLookups = nameof(GetEvaluationLookups);

            /// <summary>Opens an evaluation cycle (EvaluationController).</summary>
            public const string OpenEvaluationCycle = nameof(OpenEvaluationCycle);

            /// <summary>Starts a correction of a released evaluation (EvaluationController).</summary>
            public const string CreateEvaluationCorrection = nameof(CreateEvaluationCorrection);

            /// <summary>Saves the Formator's draft (EvaluationController).</summary>
            public const string SaveEvaluationDraft = nameof(SaveEvaluationDraft);

            /// <summary>Submits the draft for faculty review (EvaluationController).</summary>
            public const string SubmitEvaluation = nameof(SubmitEvaluation);

            /// <summary>Waives the self-evaluation (EvaluationController).</summary>
            public const string WaiveSelfEvaluation = nameof(WaiveSelfEvaluation);

            /// <summary>Records the caller's faculty vote (EvaluationController).</summary>
            public const string VoteOnEvaluation = nameof(VoteOnEvaluation);

            /// <summary>Closes the faculty review (EvaluationController).</summary>
            public const string CloseEvaluationReview = nameof(CloseEvaluationReview);

            /// <summary>Sends an evaluation back to the Formator (EvaluationController).</summary>
            public const string SendEvaluationBack = nameof(SendEvaluationBack);

            /// <summary>Records the Admin's recommendation and signature (EvaluationController).</summary>
            public const string SignEvaluation = nameof(SignEvaluation);

            /// <summary>Releases an evaluation to the sponsor (EvaluationController).</summary>
            public const string ReleaseEvaluation = nameof(ReleaseEvaluation);

            /// <summary>Returns the lists of the Academics pages (AcademicsController).</summary>
            public const string GetAcademicLookups = nameof(GetAcademicLookups);

            /// <summary>Returns one page of the courses of a semester (AcademicsController).</summary>
            public const string GetCourses = nameof(GetCourses);

            /// <summary>Returns one course with its grades (AcademicsController).</summary>
            public const string GetCourse = nameof(GetCourse);

            /// <summary>Returns the courses of a semester with missing grades (AcademicsController).</summary>
            public const string GetLockPreview = nameof(GetLockPreview);

            /// <summary>Returns one page of the transcripts (AcademicsController).</summary>
            public const string GetTranscripts = nameof(GetTranscripts);

            /// <summary>Returns the transcript of one seminarian (AcademicsController).</summary>
            public const string GetTranscript = nameof(GetTranscript);

            /// <summary>Sets up a semester (AcademicsController).</summary>
            public const string AddSemester = nameof(AddSemester);

            /// <summary>Adds a course (AcademicsController).</summary>
            public const string AddCourse = nameof(AddCourse);

            /// <summary>Enrolls seminarians in a course (AcademicsController).</summary>
            public const string EnrollSeminarians = nameof(EnrollSeminarians);

            /// <summary>Releases a transcript to the sponsor (AcademicsController).</summary>
            public const string ReleaseTranscript = nameof(ReleaseTranscript);

            /// <summary>Changes a course (AcademicsController).</summary>
            public const string UpdateCourse = nameof(UpdateCourse);

            /// <summary>Saves or submits the grades of a course (AcademicsController).</summary>
            public const string SaveGrades = nameof(SaveGrades);

            /// <summary>Locks a semester (AcademicsController).</summary>
            public const string LockSemester = nameof(LockSemester);

            /// <summary>Removes a seminarian from a course (AcademicsController).</summary>
            public const string RemoveEnrollment = nameof(RemoveEnrollment);

            /// <summary>Returns the lists of the Internships pages (InternshipController).</summary>
            public const string GetInternshipLookups = nameof(GetInternshipLookups);

            /// <summary>Returns one page of the internship sites (InternshipController).</summary>
            public const string GetSites = nameof(GetSites);

            /// <summary>Returns one page of the placements (InternshipController).</summary>
            public const string GetPlacements = nameof(GetPlacements);

            /// <summary>Returns one placement (InternshipController).</summary>
            public const string GetPlacement = nameof(GetPlacement);

            /// <summary>Adds an internship site (InternshipController).</summary>
            public const string AddSite = nameof(AddSite);

            /// <summary>Proposes a placement (InternshipController).</summary>
            public const string AddPlacement = nameof(AddPlacement);

            /// <summary>Changes an internship site (InternshipController).</summary>
            public const string UpdateSite = nameof(UpdateSite);

            /// <summary>Changes a proposed placement (InternshipController).</summary>
            public const string UpdatePlacement = nameof(UpdatePlacement);

            /// <summary>Records the sponsor's approval of a site (InternshipController).</summary>
            public const string RecordSiteApproval = nameof(RecordSiteApproval);

            /// <summary>Starts a placement (InternshipController).</summary>
            public const string StartPlacement = nameof(StartPlacement);

            /// <summary>Confirms a week for the supervisor (InternshipController).</summary>
            public const string ConfirmWeek = nameof(ConfirmWeek);

            /// <summary>Records a supervisor evaluation received outside the portal (InternshipController).</summary>
            public const string RecordSupervisorEvaluation = nameof(RecordSupervisorEvaluation);

            /// <summary>Marks a placement's final evaluation reviewed (InternshipController).</summary>
            public const string ReviewPlacement = nameof(ReviewPlacement);

            /// <summary>Returns the lists of the Milestones pages (MilestoneController).</summary>
            public const string GetMilestoneLookups = nameof(GetMilestoneLookups);

            /// <summary>Returns one page of the petitions (MilestoneController).</summary>
            public const string GetPetitions = nameof(GetPetitions);

            /// <summary>Returns one petition with its canonical checks (MilestoneController).</summary>
            public const string GetPetition = nameof(GetPetition);

            /// <summary>Enters a paper petition (MilestoneController).</summary>
            public const string AddPetition = nameof(AddPetition);

            /// <summary>Saves the facts of a petition's checks (MilestoneController).</summary>
            public const string SavePetitionDetails = nameof(SavePetitionDetails);

            /// <summary>Opens the vote on a petition (MilestoneController).</summary>
            public const string OpenPetitionVoting = nameof(OpenPetitionVoting);

            /// <summary>Records the caller's vote on a petition (MilestoneController).</summary>
            public const string VoteOnPetition = nameof(VoteOnPetition);

            /// <summary>Sends a petition to the sponsor (MilestoneController).</summary>
            public const string SendPetitionToSponsor = nameof(SendPetitionToSponsor);

            /// <summary>Records the sponsor's decision on a petition (MilestoneController).</summary>
            public const string RecordPetitionDecision = nameof(RecordPetitionDecision);

            /// <summary>Records the ceremony of a petition (MilestoneController).</summary>
            public const string RecordCeremony = nameof(RecordCeremony);

            /// <summary>Returns the Dashboard of the entered seminary (DashboardController).</summary>
            public const string GetDashboard = nameof(GetDashboard);
        }

        /// <summary>
        /// Action names of the JobPortal service.
        /// </summary>
        public static class JobPortal
        {
            /// <summary>Signs a person in to Job Portal from the CFR app hub with a one-time launch code; anonymous (AuthenticationController).</summary>
            public const string AuthenticateLaunch = nameof(AuthenticateLaunch);

            /// <summary>Returns the signed-in account, re-read from the database (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Returns the accounts of the signed-in person's e-mail, for Choose Your Account (AuthenticationController).</summary>
            public const string GetAccounts = nameof(GetAccounts);

            /// <summary>Issues a token for another account of the signed-in person's e-mail (AuthenticationController).</summary>
            public const string ChooseAccount = nameof(ChooseAccount);

            /// <summary>Signs a person in with the e-mail and the password of the parish site; anonymous (AuthenticationController, phase JP0b).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Starts a password reset: mails a one-time link; anonymous, always the same answer (AuthenticationController, phase JP0b).</summary>
            public const string ForgotPassword = nameof(ForgotPassword);

            /// <summary>Sets a new password with the token of the reset link; anonymous (AuthenticationController, phase JP0b).</summary>
            public const string ResetPassword = nameof(ResetPassword);

            /// <summary>Returns the options of the job form: the hiring units and the lookups (JobController).</summary>
            public const string GetJobOptions = nameof(GetJobOptions);

            /// <summary>Returns one page of the jobs of the poster's unit (JobController).</summary>
            public const string GetMyJobs = nameof(GetMyJobs);

            /// <summary>Returns one job of the poster's unit (JobController).</summary>
            public const string GetJob = nameof(GetJob);

            /// <summary>Returns the cover photo of a job (JobController).</summary>
            public const string GetJobCover = nameof(GetJobCover);

            /// <summary>Returns the job-description file of a job (JobController).</summary>
            public const string GetJobFile = nameof(GetJobFile);

            /// <summary>Saves a new job as a Draft (JobController).</summary>
            public const string SaveJob = nameof(SaveJob);

            /// <summary>Changes a Draft, Scheduled or Open job (JobController).</summary>
            public const string UpdateJob = nameof(UpdateJob);

            /// <summary>Publishes a job now or schedules it (JobController).</summary>
            public const string PublishJob = nameof(PublishJob);

            /// <summary>Closes a Scheduled or Open job (JobController).</summary>
            public const string CloseJob = nameof(CloseJob);

            /// <summary>Reopens a Closed job with a new closing date (JobController).</summary>
            public const string ReopenJob = nameof(ReopenJob);

            /// <summary>Duplicates a job as a new Draft (JobController).</summary>
            public const string DuplicateJob = nameof(DuplicateJob);

            /// <summary>Stores the cover photo of a job (JobController).</summary>
            public const string SaveJobCover = nameof(SaveJobCover);

            /// <summary>Stores the job-description file of a job (JobController).</summary>
            public const string SaveJobFile = nameof(SaveJobFile);

            /// <summary>Deletes a Draft and its files (JobController).</summary>
            public const string DeleteJob = nameof(DeleteJob);

            /// <summary>Removes the cover photo of a job (JobController).</summary>
            public const string DeleteJobCover = nameof(DeleteJobCover);

            /// <summary>Removes the job-description file of a job (JobController).</summary>
            public const string DeleteJobFile = nameof(DeleteJobFile);

            /// <summary>Returns the application form of a job: its questions and options and whether it is locked (JobController).</summary>
            public const string GetJobForm = nameof(GetJobForm);

            /// <summary>Saves the application form of a job, replacing its questions (JobController).</summary>
            public const string SaveJobForm = nameof(SaveJobForm);

            /// <summary>Returns the audience of a job: who can see it and whether it is also open to movers (JobController).</summary>
            public const string GetJobAudience = nameof(GetJobAudience);

            /// <summary>Saves the audience of a job, replacing its places (JobController).</summary>
            public const string SaveJobAudience = nameof(SaveJobAudience);

            /// <summary>Returns one page of the places a poster may choose for an audience (JobController).</summary>
            public const string GetAudiencePlaces = nameof(GetAudiencePlaces);

            /// <summary>Returns one page of the form templates of the poster's unit (FormTemplateController).</summary>
            public const string GetFormTemplates = nameof(GetFormTemplates);

            /// <summary>Returns one form template of the poster's unit with its questions (FormTemplateController).</summary>
            public const string GetFormTemplate = nameof(GetFormTemplate);

            /// <summary>Saves a new form template of the poster's unit (FormTemplateController).</summary>
            public const string SaveFormTemplate = nameof(SaveFormTemplate);

            /// <summary>Changes a form template of the poster's unit (FormTemplateController).</summary>
            public const string UpdateFormTemplate = nameof(UpdateFormTemplate);

            /// <summary>Deletes a form template of the poster's unit (FormTemplateController).</summary>
            public const string DeleteFormTemplate = nameof(DeleteFormTemplate);

            /// <summary>Returns the employer profile of the poster's unit (EmployerController).</summary>
            public const string GetEmployer = nameof(GetEmployer);

            /// <summary>Returns the logo of the poster's unit (EmployerController).</summary>
            public const string GetEmployerLogo = nameof(GetEmployerLogo);

            /// <summary>Saves the about text and website of the poster's unit (EmployerController).</summary>
            public const string SaveEmployer = nameof(SaveEmployer);

            /// <summary>Stores the logo of the poster's unit (EmployerController).</summary>
            public const string SaveEmployerLogo = nameof(SaveEmployerLogo);

            /// <summary>Removes the logo of the poster's unit (EmployerController).</summary>
            public const string DeleteEmployerLogo = nameof(DeleteEmployerLogo);

            /// <summary>Returns the profile of the signed-in Job Seeker with its badges and completeness (ProfileController).</summary>
            public const string GetMyProfile = nameof(GetMyProfile);

            /// <summary>Returns the skills, education levels and language levels of the profile forms (ProfileController).</summary>
            public const string GetProfileOptions = nameof(GetProfileOptions);

            /// <summary>Saves the headline and about text of the profile (ProfileController).</summary>
            public const string SaveProfileSummary = nameof(SaveProfileSummary);

            /// <summary>Replaces the experience list of the profile (ProfileController).</summary>
            public const string SaveExperiences = nameof(SaveExperiences);

            /// <summary>Replaces the education list of the profile (ProfileController).</summary>
            public const string SaveEducation = nameof(SaveEducation);

            /// <summary>Replaces the certification list of the profile (ProfileController).</summary>
            public const string SaveCertifications = nameof(SaveCertifications);

            /// <summary>Replaces the skills of the profile (ProfileController).</summary>
            public const string SaveSkills = nameof(SaveSkills);

            /// <summary>Replaces the languages of the profile (ProfileController).</summary>
            public const string SaveLanguages = nameof(SaveLanguages);

            /// <summary>Saves which verified badges the profile shows (ProfileController).</summary>
            public const string SaveBadges = nameof(SaveBadges);

            /// <summary>Returns the résumés of the signed-in Job Seeker (ResumeController).</summary>
            public const string GetResumes = nameof(GetResumes);

            /// <summary>Returns one résumé file of the signed-in Job Seeker (ResumeController).</summary>
            public const string GetResumeFile = nameof(GetResumeFile);

            /// <summary>Stores a new résumé (ResumeController).</summary>
            public const string UploadResume = nameof(UploadResume);

            /// <summary>Changes the display name of a résumé (ResumeController).</summary>
            public const string RenameResume = nameof(RenameResume);

            /// <summary>Makes a résumé the default one (ResumeController).</summary>
            public const string SetDefaultResume = nameof(SetDefaultResume);

            /// <summary>Deletes a résumé (ResumeController).</summary>
            public const string DeleteResume = nameof(DeleteResume);

            /// <summary>Returns the job preferences of the signed-in Job Seeker with the options (PreferenceController).</summary>
            public const string GetPreferences = nameof(GetPreferences);

            /// <summary>Returns one page of the places a Job Seeker may choose (PreferenceController).</summary>
            public const string GetPreferencePlaces = nameof(GetPreferencePlaces);

            /// <summary>Replaces the job preferences (PreferenceController).</summary>
            public const string SavePreferences = nameof(SavePreferences);

            /// <summary>Returns the lists of the Find Jobs filters (JobSearchController).</summary>
            public const string GetJobFilters = nameof(GetJobFilters);

            /// <summary>Returns one page of the jobs a Job Seeker may see, searched and filtered (JobSearchController).</summary>
            public const string FindJobs = nameof(FindJobs);

            /// <summary>Returns the job page of a job a Job Seeker may see and records Recently Viewed (JobSearchController).</summary>
            public const string GetJobDetail = nameof(GetJobDetail);

            /// <summary>Returns the job-description PDF of a job a Job Seeker may see (JobSearchController).</summary>
            public const string GetJobDescriptionFile = nameof(GetJobDescriptionFile);

            /// <summary>Returns one page of the jobs of an employer a Job Seeker may see (JobSearchController).</summary>
            public const string GetEmployerJobs = nameof(GetEmployerJobs);

            /// <summary>Removes a job from the Saved Jobs of the signed-in Job Seeker (SavedJobController).</summary>
            public const string UnsaveJob = nameof(UnsaveJob);

            /// <summary>Returns one page of the Saved Jobs of the signed-in Job Seeker (SavedJobController).</summary>
            public const string GetSavedJobs = nameof(GetSavedJobs);

            /// <summary>Returns one page of the Recently Viewed jobs of the signed-in Job Seeker (SavedJobController).</summary>
            public const string GetRecentlyViewed = nameof(GetRecentlyViewed);

            /// <summary>Returns the application form of a job for the signed-in Job Seeker (ApplicationController).</summary>
            public const string GetApplyForm = nameof(GetApplyForm);

            /// <summary>Sends an application to a job in Job Portal (ApplicationController).</summary>
            public const string Apply = nameof(Apply);

            /// <summary>Records a click on the employer's link of a job and returns the link (ApplicationController).</summary>
            public const string OpenExternalLink = nameof(OpenExternalLink);

            /// <summary>Sets or clears "I applied" on a job of the employer's website (ApplicationController).</summary>
            public const string MarkExternalApplied = nameof(MarkExternalApplied);

            /// <summary>Returns one page of My Applications (ApplicationController).</summary>
            public const string GetMyApplications = nameof(GetMyApplications);

            /// <summary>Returns one application of the signed-in Job Seeker (ApplicationController).</summary>
            public const string GetMyApplication = nameof(GetMyApplication);

            /// <summary>Withdraws an application of the signed-in Job Seeker (ApplicationController).</summary>
            public const string WithdrawApplication = nameof(WithdrawApplication);
        }

        /// <summary>
        /// Action names of the Diocese service.
        /// </summary>
        public static class Diocese
        {
            /// <summary>Lists the seminaries of the signed-in owner (SeminaryController).</summary>
            public const string GetSeminaries = nameof(GetSeminaries);

            /// <summary>Returns one seminary of the signed-in owner (SeminaryController).</summary>
            public const string GetSeminary = nameof(GetSeminary);

            /// <summary>Returns the lists of the Add and Edit Seminary form (SeminaryController).</summary>
            public const string GetSeminaryOptions = nameof(GetSeminaryOptions);

            /// <summary>Adds a seminary with its first Administrator (SeminaryController).</summary>
            public const string SaveSeminary = nameof(SaveSeminary);

            /// <summary>Changes a seminary of the signed-in owner (SeminaryController).</summary>
            public const string UpdateSeminary = nameof(UpdateSeminary);

            /// <summary>Activates or deactivates a seminary of the signed-in owner (SeminaryController).</summary>
            public const string SetSeminaryStatus = nameof(SetSeminaryStatus);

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

            /// <summary>Signs in with the one-time code of a CFR app hub launch (AuthenticationController); anonymous.</summary>
            public const string AuthenticateLaunch = nameof(AuthenticateLaunch);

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

            /// <summary>Returns the parishes that can be added to a vicariate (VicariateController).</summary>
            public const string GetVicariateParishOptions = nameof(GetVicariateParishOptions);

            /// <summary>Adds parishes to a vicariate (VicariateController).</summary>
            public const string AddParishesToVicariate = nameof(AddParishesToVicariate);

            /// <summary>Returns a page of parishes (ParishController); one page of the parish links of a congregation (MenCongregationParish and WomenCongregationParish controllers).</summary>
            public const string GetParishes = nameof(GetParishes);

            /// <summary>Returns one parish with its mission parishes, administrator and clergy (ParishController).</summary>
            public const string GetParish = nameof(GetParish);

            /// <summary>Returns the lists of the parish form (ParishController); the parishes of the diocese matching a prefix (MenCongregationParish and WomenCongregationParish controllers).</summary>
            public const string GetParishOptions = nameof(GetParishOptions);

            /// <summary>Adds a parish (ParishController); links a congregation to a parish (MenCongregationParish and WomenCongregationParish controllers).</summary>
            public const string SaveParish = nameof(SaveParish);

            /// <summary>Updates a parish (ParishController); updates a congregation parish link (MenCongregationParish and WomenCongregationParish controllers).</summary>
            public const string UpdateParish = nameof(UpdateParish);

            /// <summary>Deletes a parish (ParishController); deletes a congregation parish link (MenCongregationParish and WomenCongregationParish controllers).</summary>
            public const string DeleteParish = nameof(DeleteParish);

            /// <summary>Gets the logo image of a parish of the diocese (ParishController).</summary>
            public const string GetParishLogo = nameof(GetParishLogo);

            /// <summary>Uploads the logo image of a parish of the diocese (ParishController).</summary>
            public const string SaveParishLogo = nameof(SaveParishLogo);

            /// <summary>Removes the logo image of a parish of the diocese (ParishController).</summary>
            public const string DeleteParishLogo = nameof(DeleteParishLogo);

            /// <summary>Returns a page of clusters (ClusterController).</summary>
            public const string GetClusters = nameof(GetClusters);

            /// <summary>Returns one cluster (ClusterController).</summary>
            public const string GetCluster = nameof(GetCluster);

            /// <summary>Returns the lists of the cluster form (ClusterController).</summary>
            public const string GetClusterOptions = nameof(GetClusterOptions);

            /// <summary>Adds a cluster (ClusterController).</summary>
            public const string SaveCluster = nameof(SaveCluster);

            /// <summary>Updates a cluster (ClusterController).</summary>
            public const string UpdateCluster = nameof(UpdateCluster);

            /// <summary>Deletes a cluster (ClusterController).</summary>
            public const string DeleteCluster = nameof(DeleteCluster);

            /// <summary>Returns the General Settings and the banners of the diocese (DioceseSettingController).</summary>
            public const string GetSetting = nameof(GetSetting);

            /// <summary>Saves the General Settings of the diocese (DioceseSettingController).</summary>
            public const string SaveSetting = nameof(SaveSetting);

            /// <summary>Returns the time zone of the diocese (DioceseSettingController).</summary>
            public const string GetTimeZone = nameof(GetTimeZone);

            /// <summary>Saves the time zone of the diocese (DioceseSettingController).</summary>
            public const string SaveTimeZone = nameof(SaveTimeZone);

            /// <summary>Returns one banner image of the diocese (DioceseSettingController), or the banner of a news item (NewsController) or an event (ChurchEventController).</summary>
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

            /// <summary>Returns the clusters a person may be posted to (PastorTransferController).</summary>
            public const string GetTransferClusters = nameof(GetTransferClusters);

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

            /// <summary>Makes the sign-in account of a staff member active or inactive, the Active switch of the staff list (StaffController).</summary>
            public const string SetStaffActive = nameof(SetStaffActive);

            /// <summary>Gets the signature image of a staff member (StaffController).</summary>
            public const string GetStaffSignature = nameof(GetStaffSignature);

            /// <summary>Uploads the signature image of a staff member (StaffController).</summary>
            public const string SaveStaffSignature = nameof(SaveStaffSignature);

            /// <summary>Removes the signature image of a staff member (StaffController).</summary>
            public const string DeleteStaffSignature = nameof(DeleteStaffSignature);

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

            /// <summary>Returns the photo of the signed-in user (ProfileController) or of a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Uploads the photo of the signed-in user (ProfileController) or of a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string UploadPhoto = nameof(UploadPhoto);

            /// <summary>Saves the contact details of the signed-in user (ProfileController).</summary>
            public const string UpdateContact = nameof(UpdateContact);

            /// <summary>Removes the photo of the signed-in user (ProfileController) or of a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string RemovePhoto = nameof(RemovePhoto);

            /// <summary>Gets the signature image of the signed-in user (ProfileController).</summary>
            public const string GetMySignature = nameof(GetMySignature);

            /// <summary>Uploads the signature image of the signed-in user (ProfileController).</summary>
            public const string UploadMySignature = nameof(UploadMySignature);

            /// <summary>Removes the signature image of the signed-in user (ProfileController).</summary>
            public const string RemoveMySignature = nameof(RemoveMySignature);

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

            /// <summary>Returns a page of the version history of the Bishop's message (BishopMessageController).</summary>
            public const string GetMessageHistory = nameof(GetMessageHistory);

            /// <summary>Returns one saved version of the Bishop's message (BishopMessageController).</summary>
            public const string GetMessageVersion = nameof(GetMessageVersion);

            /// <summary>Restores a saved version of the Bishop's message as a new version (BishopMessageController).</summary>
            public const string RestoreMessageVersion = nameof(RestoreMessageVersion);

            /// <summary>Returns the dashboard of the signed-in user's diocese (DashboardController).</summary>
            public const string GetDashboard = nameof(GetDashboard);

            /// <summary>Returns the parishes of the directory (ReportController).</summary>
            public const string GetDirectoryParishes = nameof(GetDirectoryParishes);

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

            /// <summary>Returns one page of the religious men, religious women or seminarians (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPeople = nameof(GetPeople);

            /// <summary>Returns one religious person with the sacraments, education and formation (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string GetPerson = nameof(GetPerson);

            /// <summary>Returns the lists of the religious person form (ReligiousMen, ReligiousWomen and Seminarians controllers), or the persons who can become members
            /// of a congregation (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string GetPersonOptions = nameof(GetPersonOptions);

            /// <summary>Adds a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string SavePerson = nameof(SavePerson);

            /// <summary>Updates a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string UpdatePerson = nameof(UpdatePerson);

            /// <summary>Deletes a religious person (ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string DeletePerson = nameof(DeletePerson);

            /// <summary>Returns one page of the congregations present in the diocese (MenCongregation and WomenCongregation controllers).</summary>
            public const string GetCongregations = nameof(GetCongregations);

            /// <summary>Returns the congregations of the master not yet present in the diocese that match a prefix (MenCongregation and WomenCongregation controllers).</summary>
            public const string GetMasterOptions = nameof(GetMasterOptions);

            /// <summary>Returns the provinces of a congregation of the master (MenCongregation and WomenCongregation controllers).</summary>
            public const string GetProvinceOptions = nameof(GetProvinceOptions);

            /// <summary>Adds a congregation of the master to the diocese (MenCongregation and WomenCongregation controllers).</summary>
            public const string SaveCongregation = nameof(SaveCongregation);

            /// <summary>Removes a congregation from the diocese (MenCongregation and WomenCongregation controllers).</summary>
            public const string DeleteCongregation = nameof(DeleteCongregation);

            /// <summary>Returns one page of the diocese's requests for a new congregation (MenCongregationRequest and WomenCongregationRequest controllers).</summary>
            public const string GetRequests = nameof(GetRequests);

            /// <summary>Sends a request for a new congregation (MenCongregationRequest and WomenCongregationRequest controllers).</summary>
            public const string SaveRequest = nameof(SaveRequest);

            /// <summary>Withdraws a pending request for a new congregation (MenCongregationRequest and WomenCongregationRequest controllers).</summary>
            public const string WithdrawRequest = nameof(WithdrawRequest);

            /// <summary>Returns one congregation present in the diocese with the master card (MenCongregation and WomenCongregation controllers).</summary>
            public const string GetCongregation = nameof(GetCongregation);

            /// <summary>Updates a congregation present in the diocese (MenCongregation and WomenCongregation controllers).</summary>
            public const string UpdateCongregation = nameof(UpdateCongregation);

            /// <summary>Returns the active congregations present in the diocese (MenCongregation and WomenCongregation controllers).</summary>
            public const string GetCongregationOptions = nameof(GetCongregationOptions);

            /// <summary>Returns one page of the houses of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string GetHouses = nameof(GetHouses);

            /// <summary>Returns one house of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string GetHouse = nameof(GetHouse);

            /// <summary>Returns the house types and the houses of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string GetHouseOptions = nameof(GetHouseOptions);

            /// <summary>Adds a house to a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string SaveHouse = nameof(SaveHouse);

            /// <summary>Updates a house of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string UpdateHouse = nameof(UpdateHouse);

            /// <summary>Deletes a house of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string DeleteHouse = nameof(DeleteHouse);

            /// <summary>Ends a congregation parish link (MenCongregationParish and WomenCongregationParish controllers).</summary>
            public const string EndParish = nameof(EndParish);

            /// <summary>Returns one page of the documents of a congregation (MenCongregationDocument and WomenCongregationDocument controllers).</summary>
            public const string GetDocuments = nameof(GetDocuments);

            /// <summary>Returns the congregation document types (MenCongregationDocument and WomenCongregationDocument controllers).</summary>
            public const string GetDocumentTypeOptions = nameof(GetDocumentTypeOptions);

            /// <summary>Returns the file of a congregation document (MenCongregationDocument and WomenCongregationDocument controllers).</summary>
            public const string GetDocumentFile = nameof(GetDocumentFile);

            /// <summary>Uploads a document of a congregation (MenCongregationDocument and WomenCongregationDocument controllers).</summary>
            public const string SaveDocument = nameof(SaveDocument);

            /// <summary>Deletes a document of a congregation and its file (MenCongregationDocument and WomenCongregationDocument controllers).</summary>
            public const string DeleteDocument = nameof(DeleteDocument);

            /// <summary>Returns one page of the members of a congregation (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string GetMembers = nameof(GetMembers);

            /// <summary>Returns one member of a congregation with the person summary (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string GetMember = nameof(GetMember);

            /// <summary>Adds an existing person to a congregation as a member (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string SaveMember = nameof(SaveMember);

            /// <summary>Updates the member fields of a congregation member (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string UpdateMember = nameof(UpdateMember);

            /// <summary>Unlinks a member from a congregation (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string DeleteMember = nameof(DeleteMember);

            /// <summary>Returns one page of the members in formation of a congregation (MenCongregationFormation and WomenCongregationFormation controllers).</summary>
            public const string GetFormation = nameof(GetFormation);

            /// <summary>Returns the formation history of a congregation member (MenCongregationFormation and WomenCongregationFormation controllers).</summary>
            public const string GetMemberFormation = nameof(GetMemberFormation);

            /// <summary>Returns the formation stages of the type (MenCongregationFormation and WomenCongregationFormation controllers).</summary>
            public const string GetFormationStageOptions = nameof(GetFormationStageOptions);

            /// <summary>Returns one page of the assignments of a congregation or a member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string GetAssignments = nameof(GetAssignments);

            /// <summary>Returns one assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string GetAssignment = nameof(GetAssignment);

            /// <summary>Returns the places, roles and countries of an assignment kind (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string GetTargetOptions = nameof(GetTargetOptions);

            /// <summary>Returns the active job roles of an institution for an assignment of kind Institution (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string GetJobRoleOptions = nameof(GetJobRoleOptions);

            /// <summary>Adds an assignment to a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string SaveAssignment = nameof(SaveAssignment);

            /// <summary>Updates an assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string UpdateAssignment = nameof(UpdateAssignment);

            /// <summary>Ends an assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string EndAssignment = nameof(EndAssignment);

            /// <summary>Deletes an assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string DeleteAssignment = nameof(DeleteAssignment);

            /// <summary>Returns one page of the absences of a congregation or a member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string GetAbsences = nameof(GetAbsences);

            /// <summary>Returns one absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string GetAbsence = nameof(GetAbsence);

            /// <summary>Returns the absence purposes, the countries and the diocese country (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string GetAbsenceOptions = nameof(GetAbsenceOptions);

            /// <summary>Records an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string SaveAbsence = nameof(SaveAbsence);

            /// <summary>Updates an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string UpdateAbsence = nameof(UpdateAbsence);

            /// <summary>Records the return of an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string RecordReturn = nameof(RecordReturn);

            /// <summary>Deletes an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string DeleteAbsence = nameof(DeleteAbsence);

            /// <summary>Returns one page of the works (the register institutions of kind 3) of the congregations present in the diocese (CongregationReportController).</summary>
            public const string GetWorks = nameof(GetWorks);

            /// <summary>Get the institutions (InstitutionController).</summary>
            public const string GetInstitutions = nameof(GetInstitutions);

            /// <summary>Returns the counts of the Institutions card of the dashboard in the token's scope (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReportSummary = nameof(GetInstitutionReportSummary);

            /// <summary>Returns the Type and Located In Parish filters of the Institutions report (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReportOptions = nameof(GetInstitutionReportOptions);

            /// <summary>Returns one page of the Safe Environment Compliance report of the caller's institutions (InstitutionComplianceController, IN5).</summary>
            public const string GetInstitutionCompliance = nameof(GetInstitutionCompliance);

            /// <summary>Returns the totals of the Safe Environment Compliance report (InstitutionComplianceController, IN5).</summary>
            public const string GetInstitutionComplianceSummary = nameof(GetInstitutionComplianceSummary);

            /// <summary>Get an institution (InstitutionController).</summary>
            public const string GetInstitution = nameof(GetInstitution);

            /// <summary>Get the institution options (InstitutionController).</summary>
            public const string GetInstitutionOptions = nameof(GetInstitutionOptions);

            /// <summary>Get similar institution names (InstitutionController).</summary>
            public const string GetSimilarInstitutions = nameof(GetSimilarInstitutions);

            /// <summary>Get the administrators of an institution (InstitutionController).</summary>
            public const string GetInstitutionAdministrators = nameof(GetInstitutionAdministrators);

            /// <summary>Add an institution (InstitutionController).</summary>
            public const string SaveInstitution = nameof(SaveInstitution);

            /// <summary>Update an institution (InstitutionController).</summary>
            public const string UpdateInstitution = nameof(UpdateInstitution);

            /// <summary>Close an institution (InstitutionController).</summary>
            public const string CloseInstitution = nameof(CloseInstitution);

            /// <summary>Reopen an institution (InstitutionController).</summary>
            public const string ReopenInstitution = nameof(ReopenInstitution);

            /// <summary>Revoke the Institution portal access of the Admin or of a staff member of an owned institution (InstitutionController, security review IN2).</summary>
            public const string RevokeInstitutionAdministrator = nameof(RevokeInstitutionAdministrator);

            /// <summary>Name a new Admin of an owned institution: the current one loses the access, the new one is invited (InstitutionController, security review IN2).</summary>
            public const string ReplaceInstitutionAdministrator = nameof(ReplaceInstitutionAdministrator);

            /// <summary>Delete an institution (InstitutionController).</summary>
            public const string DeleteInstitution = nameof(DeleteInstitution);

            /// <summary>Get the supporting parishes (InstitutionParishController).</summary>
            public const string GetSupportingParishes = nameof(GetSupportingParishes);

            /// <summary>Add a supporting parish (InstitutionParishController).</summary>
            public const string SaveSupportingParish = nameof(SaveSupportingParish);

            /// <summary>End a supporting parish (InstitutionParishController).</summary>
            public const string EndSupportingParish = nameof(EndSupportingParish);

            /// <summary>Delete a supporting parish (InstitutionParishController).</summary>
            public const string DeleteSupportingParish = nameof(DeleteSupportingParish);

            /// <summary>Download the import template (InstitutionImportController).</summary>
            public const string GetInstitutionTemplate = nameof(GetInstitutionTemplate);

            /// <summary>Check an import file (InstitutionImportController).</summary>
            public const string ValidateInstitutionImport = nameof(ValidateInstitutionImport);

            /// <summary>Import the valid rows (InstitutionImportController).</summary>
            public const string CommitInstitutionImport = nameof(CommitInstitutionImport);

            /// <summary>Returns one page of the congregation summary report (CongregationReportController; PortalReportController, Congregation portal).</summary>
            public const string GetSummary = nameof(GetSummary);

            /// <summary>Returns one page of the members away now and overdue (CongregationReportController; PortalReportController, Congregation portal).</summary>
            public const string GetAwayMembers = nameof(GetAwayMembers);

            /// <summary>Returns one page of the temporary assignments ending soon or overdue (CongregationReportController; PortalReportController, Congregation portal).</summary>
            public const string GetAssignmentsEnding = nameof(GetAssignmentsEnding);

            /// <summary>Returns one page of the Approvals inbox ({Men|Women}CongregationApprovalController).</summary>
            public const string GetApprovals = nameof(GetApprovals);

            /// <summary>Returns one item of the Approvals inbox ({Men|Women}CongregationApprovalController).</summary>
            public const string GetApproval = nameof(GetApproval);

            /// <summary>Returns the pending approval counts per congregation ({Men|Women}CongregationApprovalController).</summary>
            public const string GetPendingCounts = nameof(GetPendingCounts);

            /// <summary>Returns the read-only switch of a congregation ({Men|Women}CongregationApprovalController).</summary>
            public const string GetPortalManaged = nameof(GetPortalManaged);

            /// <summary>Approves a pending item ({Men|Women}CongregationApprovalController).</summary>
            public const string ApproveItem = nameof(ApproveItem);

            /// <summary>Declines a pending item with a note ({Men|Women}CongregationApprovalController).</summary>
            public const string DeclineItem = nameof(DeclineItem);

            /// <summary>Returns one page of every ministry body of the diocese, all kinds or one (MinistryOverviewController).</summary>
            public const string GetMinistryOverview = nameof(GetMinistryOverview);

            /// <summary>Forwards a GET call to the legacy OptionC Diocese API (LegacyDioceseController).</summary>
            public const string ForwardLegacyGet = nameof(ForwardLegacyGet);

            /// <summary>Forwards a POST call to the legacy OptionC Diocese API (LegacyDioceseController).</summary>
            public const string ForwardLegacyPost = nameof(ForwardLegacyPost);

            /// <summary>Forwards a PUT call to the legacy OptionC Diocese API (LegacyDioceseController).</summary>
            public const string ForwardLegacyPut = nameof(ForwardLegacyPut);

            /// <summary>Forwards a DELETE call to the legacy OptionC Diocese API (LegacyDioceseController).</summary>
            public const string ForwardLegacyDelete = nameof(ForwardLegacyDelete);

            /// <summary>Returns one page of the notifications the diocese sent to parishes (ParishNotificationController).</summary>
            public const string GetParishNotifications = nameof(GetParishNotifications);

            /// <summary>Returns one notification sent to parishes, with its text and its parishes (ParishNotificationController).</summary>
            public const string GetParishNotification = nameof(GetParishNotification);

            /// <summary>Returns the vicariates and the parishes of the notification form (ParishNotificationController).</summary>
            public const string GetParishNotificationOptions = nameof(GetParishNotificationOptions);

            /// <summary>Sends a notification to parishes (ParishNotificationController).</summary>
            public const string SaveParishNotification = nameof(SaveParishNotification);

            /// <summary>Cancels a notification sent to parishes (ParishNotificationController).</summary>
            public const string CancelParishNotification = nameof(CancelParishNotification);
            /// <summary>Returns one page of the news items the caller may see (NewsController).</summary>
            public const string GetNewsList = nameof(GetNewsList);

            /// <summary>Returns one news item with its parishes, roles, tags and files (NewsController).</summary>
            public const string GetNewsById = nameof(GetNewsById);

            /// <summary>Returns the categories, roles and parishes of the news form (NewsController).</summary>
            public const string GetNewsOptions = nameof(GetNewsOptions);

            /// <summary>Adds a news item (NewsController).</summary>
            public const string SaveNews = nameof(SaveNews);

            /// <summary>Updates a news item (NewsController).</summary>
            public const string UpdateNews = nameof(UpdateNews);

            /// <summary>Deletes a news item (NewsController).</summary>
            public const string DeleteNews = nameof(DeleteNews);

            /// <summary>Uploads the banner of a news item (NewsController) or an event (ChurchEventController); GetBanner serves it.</summary>
            public const string UploadBanner = nameof(UploadBanner);

            /// <summary>Removes the banner of a news item (NewsController) or an event (ChurchEventController).</summary>
            public const string RemoveBanner = nameof(RemoveBanner);

            /// <summary>Uploads a gallery image or attachment of a news item (NewsController), or a gallery image or the flyer of an event (ChurchEventController).</summary>
            public const string UploadFile = nameof(UploadFile);

            /// <summary>Converts a finished, published event into a draft news item (NewsController).</summary>
            public const string ConvertEventToNews = nameof(ConvertEventToNews);

            /// <summary>Removes a gallery image or attachment of a news item (NewsController), or a gallery image or the flyer of an event (ChurchEventController).</summary>
            public const string DeleteFile = nameof(DeleteFile);

            /// <summary>Returns a gallery image or attachment of a news item (NewsController), or a gallery image or the flyer of an event (ChurchEventController).</summary>
            public const string GetFile = nameof(GetFile);

            /// <summary>Returns one page of the events the caller may see (ChurchEventController).</summary>
            public const string GetEventList = nameof(GetEventList);

            /// <summary>Returns one event with its parishes, roles, files and related events (ChurchEventController).</summary>
            public const string GetEventById = nameof(GetEventById);

            /// <summary>Returns the categories, roles and parishes of the event form (ChurchEventController).</summary>
            public const string GetEventOptions = nameof(GetEventOptions);

            /// <summary>Returns the occurrences of the visible events in a date range (ChurchEventController).</summary>
            public const string GetEventCalendar = nameof(GetEventCalendar);

            /// <summary>Adds an event (ChurchEventController).</summary>
            public const string SaveEvent = nameof(SaveEvent);

            /// <summary>Updates an event (ChurchEventController).</summary>
            public const string UpdateEvent = nameof(UpdateEvent);

            /// <summary>Deletes an event (ChurchEventController).</summary>
            public const string DeleteEvent = nameof(DeleteEvent);

            /// <summary>Returns one page of the newsletters the caller may see (NewsletterController).</summary>
            public const string GetNewsletterList = nameof(GetNewsletterList);

            /// <summary>Returns one newsletter with its parishes, roles and issue file (NewsletterController).</summary>
            public const string GetNewsletterById = nameof(GetNewsletterById);

            /// <summary>Returns the publications, roles and parishes of the newsletter form (NewsletterController).</summary>
            public const string GetNewsletterOptions = nameof(GetNewsletterOptions);

            /// <summary>Adds a newsletter (NewsletterController).</summary>
            public const string SaveNewsletter = nameof(SaveNewsletter);

            /// <summary>Updates a newsletter (NewsletterController).</summary>
            public const string UpdateNewsletter = nameof(UpdateNewsletter);

            /// <summary>Deletes a newsletter (NewsletterController).</summary>
            public const string DeleteNewsletter = nameof(DeleteNewsletter);

            /// <summary>Makes a newsletter the current issue of its publication, or not current (NewsletterController).</summary>
            public const string SetCurrentNewsletter = nameof(SetCurrentNewsletter);

            /// <summary>Uploads the cover of a newsletter (NewsletterController); GetCover serves it.</summary>
            public const string UploadCover = nameof(UploadCover);

            /// <summary>Removes the cover of a newsletter (NewsletterController).</summary>
            public const string RemoveCover = nameof(RemoveCover);

            /// <summary>Returns the cover of a newsletter (NewsletterController).</summary>
            public const string GetCover = nameof(GetCover);

            /// <summary>Uploads the issue file of a newsletter, replacing the previous one (NewsletterController).</summary>
            public const string UploadIssueFile = nameof(UploadIssueFile);

            /// <summary>Removes the issue file of a newsletter (NewsletterController).</summary>
            public const string DeleteIssueFile = nameof(DeleteIssueFile);

            /// <summary>Returns the issue file of a newsletter (NewsletterController).</summary>
            public const string GetIssueFile = nameof(GetIssueFile);

            /// <summary>Returns one page of the circulars the caller may see (CircularController).</summary>
            public const string GetCircularList = nameof(GetCircularList);

            /// <summary>Returns one circular with its parishes, roles, files and acknowledgment (CircularController).</summary>
            public const string GetCircularById = nameof(GetCircularById);

            /// <summary>Returns the categories, issuers, languages, roles and parishes of the circular form (CircularController).</summary>
            public const string GetCircularOptions = nameof(GetCircularOptions);

            /// <summary>Returns the circulars a circular can supersede (CircularController).</summary>
            public const string GetSupersedeOptions = nameof(GetSupersedeOptions);

            /// <summary>Adds a circular (CircularController).</summary>
            public const string SaveCircular = nameof(SaveCircular);

            /// <summary>Updates a circular (CircularController).</summary>
            public const string UpdateCircular = nameof(UpdateCircular);

            /// <summary>Deletes a circular (CircularController).</summary>
            public const string DeleteCircular = nameof(DeleteCircular);

            /// <summary>Withdraws or republishes a circular (CircularController).</summary>
            public const string SetCircularStatus = nameof(SetCircularStatus);

            /// <summary>Uploads the circular file, replacing the previous one (CircularController).</summary>
            public const string UploadCircularFile = nameof(UploadCircularFile);

            /// <summary>Removes the circular file (CircularController).</summary>
            public const string DeleteCircularFile = nameof(DeleteCircularFile);

            /// <summary>Returns the circular file (CircularController).</summary>
            public const string GetCircularFile = nameof(GetCircularFile);

            /// <summary>Uploads an attachment of a circular (CircularController).</summary>
            public const string UploadAttachment = nameof(UploadAttachment);

            /// <summary>Removes an attachment of a circular (CircularController).</summary>
            public const string DeleteAttachment = nameof(DeleteAttachment);

            /// <summary>Returns an attachment of a circular (CircularController).</summary>
            public const string GetAttachment = nameof(GetAttachment);

            /// <summary>Returns the acknowledgment report of a diocese circular (CircularController).</summary>
            public const string GetAcknowledgmentReport = nameof(GetAcknowledgmentReport);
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

            /// <summary>Issues a new token for another parish of the signed-in user's cluster (AuthenticationController).</summary>
            public const string SwitchParish = nameof(SwitchParish);

            /// <summary>Returns the cumulative dashboard of the parishes of the cluster (ClusterDashboardController).</summary>
            public const string GetClusterDashboard = nameof(GetClusterDashboard);

            /// <summary>Returns the signed-in user, roles and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Signs in with the one-time transfer made by an Acutis administrator (AuthenticationController); anonymous.</summary>
            public const string ConsumeLoginTransfer = nameof(ConsumeLoginTransfer);

            /// <summary>Signs in with the one-time code of a CFR app hub launch (AuthenticationController); anonymous.</summary>
            public const string AuthenticateLaunch = nameof(AuthenticateLaunch);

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

            /// <summary>Lists the certificate templates of the parish with its choice (CertificateTemplateController, Report Settings).</summary>
            public const string GetCertificateTemplates = nameof(GetCertificateTemplates);

            /// <summary>Returns the templates a certificate can be printed with and the parish's default (CertificateTemplateController, the certificate pages).</summary>
            public const string GetCertificateTemplateOptions = nameof(GetCertificateTemplateOptions);

            /// <summary>Creates a parish certificate template, blank or as a copy (CertificateTemplateController, Report Settings).</summary>
            public const string CreateCertificateTemplate = nameof(CreateCertificateTemplate);

            /// <summary>Saves the certificate template of one sacrament (CertificateTemplateController, Report Settings).</summary>
            public const string SaveCertificateTemplate = nameof(SaveCertificateTemplate);

            /// <summary>Renames a parish certificate template (CertificateTemplateController, Report Settings).</summary>
            public const string UpdateCertificateTemplate = nameof(UpdateCertificateTemplate);

            /// <summary>Deletes a parish certificate template (CertificateTemplateController, Report Settings).</summary>
            public const string DeleteCertificateTemplate = nameof(DeleteCertificateTemplate);

            /// <summary>Returns the banner image of a parish certificate template (CertificateTemplateController, Report Settings).</summary>
            public const string GetCertificateTemplateBanner = nameof(GetCertificateTemplateBanner);

            /// <summary>Uploads the banner image of a parish certificate template (CertificateTemplateController, Report Settings).</summary>
            public const string UploadCertificateTemplateBanner = nameof(UploadCertificateTemplateBanner);

            /// <summary>Removes the banner image of a parish certificate template (CertificateTemplateController, Report Settings).</summary>
            public const string RemoveCertificateTemplateBanner = nameof(RemoveCertificateTemplateBanner);

            /// <summary>Returns one banner image of the parish (ParishSettingController), or the banner of a news item (NewsController) or an event (ChurchEventController).</summary>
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

            /// <summary>Changes the sign-in e-mail of the signed-in user, with the current password (ProfileController).</summary>
            public const string ChangeEmail = nameof(ChangeEmail);

            /// <summary>Saves only the mobile number of the signed-in user (ProfileController).</summary>
            public const string UpdateMobile = nameof(UpdateMobile);

            /// <summary>Removes the photo of the signed-in user or of a religious person (ProfileController; ReligiousMen, ReligiousWomen and Seminarians controllers).</summary>
            public const string RemovePhoto = nameof(RemovePhoto);

            /// <summary>Gets the signature image of the signed-in user (ProfileController).</summary>
            public const string GetMySignature = nameof(GetMySignature);

            /// <summary>Uploads the signature image of the signed-in user (ProfileController).</summary>
            public const string UploadMySignature = nameof(UploadMySignature);

            /// <summary>Removes the signature image of the signed-in user (ProfileController).</summary>
            public const string RemoveMySignature = nameof(RemoveMySignature);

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

            /// <summary>Returns the cluster of the parish (ParishProfileController).</summary>
            public const string GetParishCluster = nameof(GetParishCluster);

            /// <summary>Returns one page of the pastor history of the parish (ParishProfileController).</summary>
            public const string GetPastorHistory = nameof(GetPastorHistory);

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

            /// <summary>Returns one page of the active households for the Household select of the Add Family form (FamilyController).</summary>
            public const string GetFamilyHouseholds = nameof(GetFamilyHouseholds);

            /// <summary>Adds a family with its first members (FamilyController).</summary>
            public const string SaveFamily = nameof(SaveFamily);

            /// <summary>Updates a family (FamilyController).</summary>
            public const string UpdateFamily = nameof(UpdateFamily);

            /// <summary>Deletes a family that has no live member (FamilyController).</summary>
            public const string DeleteFamily = nameof(DeleteFamily);

            /// <summary>Changes the filled fields of several families (FamilyController).</summary>
            public const string BulkUpdateFamilies = nameof(BulkUpdateFamilies);

            /// <summary>Returns the members of a family who may become its head (FamilyHeadController).</summary>
            public const string GetFamilyHeadCandidates = nameof(GetFamilyHeadCandidates);

            /// <summary>Returns the head changes of a family (FamilyHeadController).</summary>
            public const string GetFamilyHeadHistory = nameof(GetFamilyHeadHistory);

            /// <summary>Returns the families whose head is not valid (FamilyHeadController).</summary>
            public const string GetFamilyHeadIssues = nameof(GetFamilyHeadIssues);

            /// <summary>Makes an eligible member the head of a family (FamilyHeadController).</summary>
            public const string ChangeFamilyHead = nameof(ChangeFamilyHead);

            /// <summary>Returns one page of the households of the parish (HouseholdController).</summary>
            public const string GetHouseholds = nameof(GetHouseholds);

            /// <summary>Returns a household with its families, members and history (HouseholdController).</summary>
            public const string GetHousehold = nameof(GetHousehold);

            /// <summary>Returns the lists of the household form (HouseholdController).</summary>
            public const string GetHouseholdOptions = nameof(GetHouseholdOptions);

            /// <summary>Returns one page of the families that may join a household (HouseholdController).</summary>
            public const string GetHouseholdFamilyChoices = nameof(GetHouseholdFamilyChoices);

            /// <summary>Returns the members who may become Head of Household (HouseholdController).</summary>
            public const string GetHouseholdHeadCandidates = nameof(GetHouseholdHeadCandidates);

            /// <summary>Adds a household with its families and head (HouseholdController).</summary>
            public const string SaveHousehold = nameof(SaveHousehold);

            /// <summary>Changes the name and the address of a household (HouseholdController).</summary>
            public const string UpdateHousehold = nameof(UpdateHousehold);

            /// <summary>Deletes a household without families (HouseholdController).</summary>
            public const string DeleteHousehold = nameof(DeleteHousehold);
            /// <summary>Returns the register entries the signed-in member may ask a certificate for (CertificateRequestController).</summary>
            public const string GetCertificateEntries = nameof(GetCertificateEntries);

            /// <summary>Returns one page of the certificates of the signed-in user's requests (CertificateRequestController).</summary>
            public const string GetMyCertificateRequests = nameof(GetMyCertificateRequests);

            /// <summary>Returns the history of a certificate of the signed-in user's request (CertificateRequestController).</summary>
            public const string GetMyCertificateRequestHistory = nameof(GetMyCertificateRequestHistory);

            /// <summary>Adds a certificate request of the signed-in member (CertificateRequestController).</summary>
            public const string SaveCertificateRequest = nameof(SaveCertificateRequest);

            /// <summary>Issues a single-use view ticket for an approved certificate of the signed-in user's request (CertificateRequestController).</summary>
            public const string IssueCertificateTicket = nameof(IssueCertificateTicket);

            /// <summary>Cancels a pending certificate of the signed-in user's request (CertificateRequestController).</summary>
            public const string CancelCertificateRequestItem = nameof(CancelCertificateRequestItem);

            /// <summary>Returns one page of the certificates the parish issues (CertificateApprovalController).</summary>
            public const string GetCertificateApprovals = nameof(GetCertificateApprovals);

            /// <summary>Returns the history of a certificate the parish issues (CertificateApprovalController).</summary>
            public const string GetCertificateApprovalHistory = nameof(GetCertificateApprovalHistory);

            /// <summary>Approves a pending certificate the parish issues (CertificateApprovalController).</summary>
            public const string ApproveCertificateRequestItem = nameof(ApproveCertificateRequestItem);

            /// <summary>Rejects a pending certificate the parish issues (CertificateApprovalController).</summary>
            public const string RejectCertificateRequestItem = nameof(RejectCertificateRequestItem);

            /// <summary>Returns a pending certificate for correction (CertificateApprovalController, script 859).</summary>
            public const string ReturnCertificateRequestItem = nameof(ReturnCertificateRequestItem);

            /// <summary>Resubmits a certificate returned for correction (CertificateRequestController, script 859).</summary>
            public const string ResubmitCertificateRequestItem = nameof(ResubmitCertificateRequestItem);

            /// <summary>Reissues a viewed certificate the parish issues (CertificateApprovalController).</summary>
            public const string ReissueCertificateRequestItem = nameof(ReissueCertificateRequestItem);
            /// <summary>Returns the transfer requests of the signed-in member's family (MyFamilyTransferController).</summary>
            public const string GetMyFamilyTransfers = nameof(GetMyFamilyTransfers);

            /// <summary>Returns a transfer request of the signed-in member's family (MyFamilyTransferController).</summary>
            public const string GetMyFamilyTransfer = nameof(GetMyFamilyTransfer);

            /// <summary>Returns one page of the parishes the family may move to (MyFamilyTransferController).</summary>
            public const string GetMyFamilyTransferDestinations = nameof(GetMyFamilyTransferDestinations);

            /// <summary>Adds a transfer request of the Head of Family for the own family (MyFamilyTransferController).</summary>
            public const string SaveMyFamilyTransfer = nameof(SaveMyFamilyTransfer);

            /// <summary>Corrects and resubmits a returned request of the member (MyFamilyTransferController).</summary>
            public const string UpdateMyFamilyTransfer = nameof(UpdateMyFamilyTransfer);

            /// <summary>Cancels a request of the member that is pending at the source or returned (MyFamilyTransferController).</summary>
            public const string CancelMyFamilyTransfer = nameof(CancelMyFamilyTransfer);

            /// <summary>Returns one page of the requests the parish sends or receives (FamilyTransferController).</summary>
            public const string GetFamilyTransfers = nameof(GetFamilyTransfers);

            /// <summary>Returns a transfer request with the members it moves and its history (FamilyTransferController).</summary>
            public const string GetFamilyTransfer = nameof(GetFamilyTransfer);

            /// <summary>Returns one page of the parishes a family may move to (FamilyTransferController).</summary>
            public const string GetFamilyTransferDestinations = nameof(GetFamilyTransferDestinations);

            /// <summary>Adds a transfer request for a family of the parish (FamilyTransferController).</summary>
            public const string SaveFamilyTransfer = nameof(SaveFamilyTransfer);

            /// <summary>Corrects and resubmits a returned request of the parish (FamilyTransferController).</summary>
            public const string UpdateFamilyTransfer = nameof(UpdateFamilyTransfer);

            /// <summary>Cancels a request of the parish that is pending at the source or returned (FamilyTransferController).</summary>
            public const string CancelFamilyTransfer = nameof(CancelFamilyTransfer);

            /// <summary>Approves a request for the source parish (FamilyTransferController).</summary>
            public const string ApproveFamilyTransfer = nameof(ApproveFamilyTransfer);

            /// <summary>Returns a request for correction (FamilyTransferController).</summary>
            public const string ReturnFamilyTransfer = nameof(ReturnFamilyTransfer);

            /// <summary>Rejects a request (FamilyTransferController).</summary>
            public const string RejectFamilyTransfer = nameof(RejectFamilyTransfer);

            /// <summary>Accepts a request for the destination parish: the family moves (FamilyTransferController).</summary>
            public const string AcceptFamilyTransfer = nameof(AcceptFamilyTransfer);

            /// <summary>Returns the Transfer History of a family of the parish (FamilyTransferHistoryController).</summary>
            public const string GetFamilyTransferHistory = nameof(GetFamilyTransferHistory);
            /// <summary>Returns one page of the family formation requests awaiting the parish or involving it (FamilyFormationController).</summary>
            public const string GetFamilyFormations = nameof(GetFamilyFormations);

            /// <summary>Returns a family formation request with its members and history (FamilyFormationController).</summary>
            public const string GetFamilyFormation = nameof(GetFamilyFormation);

            /// <summary>Returns one page of the members of the parish who may form a family (FamilyFormationController).</summary>
            public const string GetFamilyFormationCandidates = nameof(GetFamilyFormationCandidates);

            /// <summary>Returns one page of the members of the partner parish who may form a family (FamilyFormationController).</summary>
            public const string FindFamilyFormationPartnerCandidates = nameof(FindFamilyFormationPartnerCandidates);

            /// <summary>Returns one page of the parishes of the partner picker (FamilyFormationController).</summary>
            public const string GetFamilyFormationParishes = nameof(GetFamilyFormationParishes);

            /// <summary>Returns one page of the active households of the parish (FamilyFormationController).</summary>
            public const string GetFamilyFormationHouseholds = nameof(GetFamilyFormationHouseholds);

            /// <summary>Returns the lists of the family formation request form (FamilyFormationController).</summary>
            public const string GetFamilyFormationOptions = nameof(GetFamilyFormationOptions);

            /// <summary>Adds a family formation request (FamilyFormationController).</summary>
            public const string SaveFamilyFormation = nameof(SaveFamilyFormation);

            /// <summary>Cancels a pending family formation request (FamilyFormationController).</summary>
            public const string CancelFamilyFormation = nameof(CancelFamilyFormation);

            /// <summary>Approves a family formation request; the destination's approval completes it (FamilyFormationController).</summary>
            public const string ApproveFamilyFormation = nameof(ApproveFamilyFormation);

            /// <summary>Rejects a family formation request (FamilyFormationController).</summary>
            public const string RejectFamilyFormation = nameof(RejectFamilyFormation);

            /// <summary>Returns the family formations of a family of the parish (FamilyFormationHistoryController).</summary>
            public const string GetFamilyFormationHistory = nameof(GetFamilyFormationHistory);

            /// <summary>Adds a family to a household (HouseholdController).</summary>
            public const string AssociateHouseholdFamily = nameof(AssociateHouseholdFamily);

            /// <summary>Removes a family from a household (HouseholdController).</summary>
            public const string RemoveHouseholdFamily = nameof(RemoveHouseholdFamily);

            /// <summary>Changes the Head of Household (HouseholdController).</summary>
            public const string ChangeHouseholdHead = nameof(ChangeHouseholdHead);

            /// <summary>Activates or deactivates a household (HouseholdController).</summary>
            public const string SetHouseholdStatus = nameof(SetHouseholdStatus);

            /// <summary>Returns the signed-in member's own family (FamilyProfileController).</summary>
            public const string GetMyFamilyProfile = nameof(GetMyFamilyProfile);

            /// <summary>Saves the phone, e-mail and addresses of the signed-in member's family, Head of Family only (FamilyProfileController).</summary>
            public const string UpdateMyFamily = nameof(UpdateMyFamily);

            /// <summary>Returns the member linked to the signed-in account and the family's members (MemberProfileController).</summary>
            public const string GetMyMemberProfile = nameof(GetMyMemberProfile);

            /// <summary>Returns the photo of the signed-in member or of a member of the family (MemberProfileController).</summary>
            public const string GetMyMemberPhoto = nameof(GetMyMemberPhoto);

            /// <summary>Uploads the signed-in member's own photo (MemberProfileController).</summary>
            public const string UploadMyMemberPhoto = nameof(UploadMyMemberPhoto);

            /// <summary>Saves the signed-in member's own mobile and e-mail (MemberProfileController).</summary>
            public const string UpdateMyMemberContact = nameof(UpdateMyMemberContact);

            /// <summary>Removes the signed-in member's own photo (MemberProfileController).</summary>
            public const string RemoveMyMemberPhoto = nameof(RemoveMyMemberPhoto);

            /// <summary>Returns the members whose sacramental records the signed-in member may see (SacramentalRecordController).</summary>
            public const string GetMySacramentalRecordMembers = nameof(GetMySacramentalRecordMembers);

            /// <summary>Returns the sacramental records the signed-in member may see (SacramentalRecordController).</summary>
            public const string GetMySacramentalRecords = nameof(GetMySacramentalRecords);

            /// <summary>Returns whether each viewable member received Baptism, First Communion, Confirmation and Marriage (SacramentalRecordController).</summary>
            public const string GetMySacramentStatus = nameof(GetMySacramentStatus);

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

            /// <summary>Gets the signature image of a staff member (StaffController).</summary>
            public const string GetStaffSignature = nameof(GetStaffSignature);

            /// <summary>Uploads the signature image of a staff member (StaffController).</summary>
            public const string SaveStaffSignature = nameof(SaveStaffSignature);

            /// <summary>Removes the signature image of a staff member (StaffController).</summary>
            public const string DeleteStaffSignature = nameof(DeleteStaffSignature);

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

            /// <summary>Returns one page of the institutions the parish reads in the register: owned, located in or supported (InstitutionController).</summary>
            public const string GetInstitutions = nameof(GetInstitutions);

            /// <summary>Returns one page of the Institutions report in the token's scope (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReport = nameof(GetInstitutionReport);

            /// <summary>Returns the counts of the Institutions card of the dashboard in the token's scope (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReportSummary = nameof(GetInstitutionReportSummary);

            /// <summary>Returns the Type and Located In Parish filters of the Institutions report (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReportOptions = nameof(GetInstitutionReportOptions);

            /// <summary>Returns one page of the Safe Environment Compliance report of the caller's institutions (InstitutionComplianceController, IN5).</summary>
            public const string GetInstitutionCompliance = nameof(GetInstitutionCompliance);

            /// <summary>Returns the totals of the Safe Environment Compliance report (InstitutionComplianceController, IN5).</summary>
            public const string GetInstitutionComplianceSummary = nameof(GetInstitutionComplianceSummary);

            /// <summary>Returns one institution the parish reads with its owner, parish, address and counts (InstitutionController).</summary>
            public const string GetInstitution = nameof(GetInstitution);

            /// <summary>Returns the institution types, the parishes of the diocese, the job role categories, the document types and the owners the parish may choose (InstitutionController).</summary>
            public const string GetInstitutionOptions = nameof(GetInstitutionOptions);

            /// <summary>Returns similar institution names of the diocese (InstitutionController).</summary>
            public const string GetSimilarInstitutions = nameof(GetSimilarInstitutions);

            /// <summary>Returns the administrators of an institution (InstitutionController).</summary>
            public const string GetInstitutionAdministrators = nameof(GetInstitutionAdministrators);

            /// <summary>Adds an institution owned by the parish or one of its missions (InstitutionController).</summary>
            public const string SaveInstitution = nameof(SaveInstitution);

            /// <summary>Updates an institution the parish owns (InstitutionController).</summary>
            public const string UpdateInstitution = nameof(UpdateInstitution);

            /// <summary>Closes an institution the parish owns (InstitutionController).</summary>
            public const string CloseInstitution = nameof(CloseInstitution);

            /// <summary>Reopens an institution the parish owns (InstitutionController).</summary>
            public const string ReopenInstitution = nameof(ReopenInstitution);

            /// <summary>Revoke the Institution portal access of the Admin or of a staff member of an owned institution (InstitutionController, security review IN2).</summary>
            public const string RevokeInstitutionAdministrator = nameof(RevokeInstitutionAdministrator);

            /// <summary>Name a new Admin of an owned institution: the current one loses the access, the new one is invited (InstitutionController, security review IN2).</summary>
            public const string ReplaceInstitutionAdministrator = nameof(ReplaceInstitutionAdministrator);

            /// <summary>Deletes an institution the parish owns (InstitutionController).</summary>
            public const string DeleteInstitution = nameof(DeleteInstitution);

            /// <summary>Returns the supporting parishes of an institution (InstitutionParishController).</summary>
            public const string GetSupportingParishes = nameof(GetSupportingParishes);

            /// <summary>Adds a supporting parish to an institution the parish owns (InstitutionParishController).</summary>
            public const string SaveSupportingParish = nameof(SaveSupportingParish);

            /// <summary>Ends a supporting parish of an institution the parish owns (InstitutionParishController).</summary>
            public const string EndSupportingParish = nameof(EndSupportingParish);

            /// <summary>Deletes a supporting parish of an institution the parish owns (InstitutionParishController).</summary>
            public const string DeleteSupportingParish = nameof(DeleteSupportingParish);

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

            /// <summary>Returns the alert preferences and news category switches of the signed-in user (CommunicationCenterController).</summary>
            public const string GetCommunicationPreferences = nameof(GetCommunicationPreferences);

            /// <summary>Saves the alert preferences and news category switches of the signed-in user (CommunicationCenterController).</summary>
            public const string SaveCommunicationPreferences = nameof(SaveCommunicationPreferences);

            /// <summary>Returns one page of the live prayer wall of the parish (CommunicationCenterController).</summary>
            public const string GetPrayerWall = nameof(GetPrayerWall);

            /// <summary>Returns one page of the signed-in user's prayer requests (CommunicationCenterController).</summary>
            public const string GetMyPrayerRequests = nameof(GetMyPrayerRequests);

            /// <summary>Returns one page of the prayer requests the clergy see (CommunicationCenterController).</summary>
            public const string GetClergyPrayerRequests = nameof(GetClergyPrayerRequests);

            /// <summary>Submits a prayer request (CommunicationCenterController).</summary>
            public const string SavePrayerRequest = nameof(SavePrayerRequest);

            /// <summary>Turns "I prayed" on or off for a wall request (CommunicationCenterController).</summary>
            public const string TogglePrayerRequestPrayed = nameof(TogglePrayerRequestPrayed);

            /// <summary>Returns one page of the conversations of the signed-in user (CommunicationCenterController).</summary>
            public const string GetConversations = nameof(GetConversations);

            /// <summary>Returns the pastor and associate pastors a new message can go to (CommunicationCenterController).</summary>
            public const string GetMessageRecipients = nameof(GetMessageRecipients);

            /// <summary>Returns one page of the messages of a conversation (CommunicationCenterController).</summary>
            public const string GetConversationMessages = nameof(GetConversationMessages);

            /// <summary>Starts a conversation with the parish office (CommunicationCenterController).</summary>
            public const string StartConversation = nameof(StartConversation);

            /// <summary>Adds a message to a conversation (CommunicationCenterController).</summary>
            public const string ReplyConversation = nameof(ReplyConversation);

            /// <summary>Attaches a file to the caller's own message (CommunicationCenterController).</summary>
            public const string SaveConversationAttachment = nameof(SaveConversationAttachment);

            /// <summary>Returns one file attached to a message of a conversation (CommunicationCenterController).</summary>
            public const string GetConversationAttachment = nameof(GetConversationAttachment);

            /// <summary>Returns one page of the pastor letters or parish bulletins (CommunicationCenterController).</summary>
            public const string GetPastorPosts = nameof(GetPastorPosts);

            /// <summary>Returns the count of new pastor posts and whether the caller may publish (CommunicationCenterController).</summary>
            public const string GetPastorPostSummary = nameof(GetPastorPostSummary);

            /// <summary>Publishes a pastor letter or a parish bulletin (CommunicationCenterController).</summary>
            public const string SavePastorPost = nameof(SavePastorPost);

            /// <summary>Removes a pastor letter or a parish bulletin (CommunicationCenterController).</summary>
            public const string DeletePastorPost = nameof(DeletePastorPost);

            /// <summary>Marks the messages of a conversation read (CommunicationCenterController).</summary>
            public const string MarkConversationRead = nameof(MarkConversationRead);

            /// <summary>Returns the newsletter publications with the signed-in user's subscriptions (CommunicationCenterController).</summary>
            public const string GetNewsletterSubscriptions = nameof(GetNewsletterSubscriptions);

            /// <summary>Saves one newsletter subscription of the signed-in user (CommunicationCenterController).</summary>
            public const string SaveNewsletterSubscription = nameof(SaveNewsletterSubscription);

            /// <summary>Turns every newsletter subscription of the signed-in user off (CommunicationCenterController).</summary>
            public const string UnsubscribeAllNewsletters = nameof(UnsubscribeAllNewsletters);

            /// <summary>Returns one page of the register requests of the parish (SacramentRequestController).</summary>
            public const string GetSacramentRequests = nameof(GetSacramentRequests);

            /// <summary>Returns one page of the signed-in user's own register requests with the decision and the corrected entry (MySacramentRequestController).</summary>
            public const string GetMySacramentRequests = nameof(GetMySacramentRequests);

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

            /// <summary>Returns one page of the sacrament applications of the parish (SacramentApplicationController).</summary>
            public const string GetSacramentApplications = nameof(GetSacramentApplications);

            /// <summary>Approves a sacrament application (SacramentApplicationController).</summary>
            public const string ApproveSacramentApplication = nameof(ApproveSacramentApplication);

            /// <summary>Rejects a sacrament application (SacramentApplicationController).</summary>
            public const string RejectSacramentApplication = nameof(RejectSacramentApplication);

            /// <summary>Returns one page of the signed-in member's sacrament applications (MySacramentApplicationController).</summary>
            public const string GetMySacramentApplications = nameof(GetMySacramentApplications);

            /// <summary>Returns whether the signed-in member heads the family and the members the head may apply for (MySacramentApplicationController).</summary>
            public const string GetMySacramentApplicationOptions = nameof(GetMySacramentApplicationOptions);

            /// <summary>Saves an application of the Head of Family for a sacrament of a family member (MySacramentApplicationController).</summary>
            public const string AddMySacramentApplication = nameof(AddMySacramentApplication);

            /// <summary>Returns the household of the signed-in member's family (MyHouseholdController, Family Profile right).</summary>
            public const string GetMyHousehold = nameof(GetMyHousehold);

            /// <summary>Returns the families of the household and their members, for the Head of Household (MyHouseholdController).</summary>
            public const string GetMyHouseholdFamilies = nameof(GetMyHouseholdFamilies);

            /// <summary>Returns the requests of the Head of Family for new family members (FamilyMemberRequestController, Family Profile right).</summary>
            public const string GetMyFamilyMemberRequests = nameof(GetMyFamilyMemberRequests);

            /// <summary>Returns the lists of the Add Family Member dialog of the member portal (FamilyMemberRequestController).</summary>
            public const string GetFamilyMemberRequestOptions = nameof(GetFamilyMemberRequestOptions);

            /// <summary>Saves a request of the Head of Family for a new family member; it goes to New Registrations (FamilyMemberRequestController).</summary>
            public const string AddMyFamilyMemberRequest = nameof(AddMyFamilyMemberRequest);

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

            /// <summary>Turns the public registration link of the parish on or off (RegistrationController).</summary>
            public const string SetRegistrationLink = nameof(SetRegistrationLink);

            /// <summary>Returns one page of the ministries of the controller's kind (CouncilController, AssociationController, CommunityController); in ParishReportController, one page of the parish ministries report.</summary>
            public const string GetMinistries = nameof(GetMinistries);

            /// <summary>Returns one ministry of the controller's kind.</summary>
            public const string GetMinistry = nameof(GetMinistry);

            /// <summary>Returns the lists of the member dialog of a ministry; in ParishReportController, the ministries of a kind for the ministry members report.</summary>
            public const string GetMinistryOptions = nameof(GetMinistryOptions);

            /// <summary>Adds a ministry of the controller's kind.</summary>
            public const string SaveMinistry = nameof(SaveMinistry);

            /// <summary>Updates a ministry of the controller's kind.</summary>
            public const string UpdateMinistry = nameof(UpdateMinistry);

            /// <summary>Deletes a ministry of the controller's kind with its members.</summary>
            public const string DeleteMinistry = nameof(DeleteMinistry);

            /// <summary>Returns the members of a ministry; in ParishReportController, one page of the ministry members report.</summary>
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

            /// <summary>Reads one of the signed-in office bearer's ministries for the edit form of Groups.</summary>
            public const string GetMyMinistryForEdit = nameof(GetMyMinistryForEdit);

            /// <summary>Returns the lists of the member dialog of Groups.</summary>
            public const string GetMyMinistryOptions = nameof(GetMyMinistryOptions);

            /// <summary>Lists the members of one of the signed-in office bearer's ministries.</summary>
            public const string GetMyMinistryMembers = nameof(GetMyMinistryMembers);

            /// <summary>Reads one member row of one of the signed-in office bearer's ministries.</summary>
            public const string GetMyMinistryMember = nameof(GetMyMinistryMember);

            /// <summary>Searches the people an office bearer may add to the ministry (paged).</summary>
            public const string SearchMyMinistryPeople = nameof(SearchMyMinistryPeople);

            /// <summary>Updates one of the signed-in office bearer's ministries.</summary>
            public const string UpdateMyMinistry = nameof(UpdateMyMinistry);

            /// <summary>Adds a member to one of the signed-in office bearer's ministries.</summary>
            public const string SaveMyMinistryMember = nameof(SaveMyMinistryMember);

            /// <summary>Updates a member row of one of the signed-in office bearer's ministries.</summary>
            public const string UpdateMyMinistryMember = nameof(UpdateMyMinistryMember);

            /// <summary>Removes a member row of one of the signed-in office bearer's ministries.</summary>
            public const string DeleteMyMinistryMember = nameof(DeleteMyMinistryMember);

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

            /// <summary>Lists the parish and its mission parishes with their mass schedule counts.</summary>
            public const string GetMassChurches = nameof(GetMassChurches);

            /// <summary>Lists the mass schedule of one church, one row per time.</summary>
            public const string GetMassSchedule = nameof(GetMassSchedule);

            /// <summary>Reads one mass schedule with its days and times.</summary>
            public const string GetMassScheduleEntry = nameof(GetMassScheduleEntry);

            /// <summary>Reads the lists of the mass schedule form.</summary>
            public const string GetMassScheduleOptions = nameof(GetMassScheduleOptions);

            /// <summary>Lists the places of the mass schedule.</summary>
            public const string GetMassPlaces = nameof(GetMassPlaces);

            /// <summary>Adds a mass schedule.</summary>
            public const string SaveMassSchedule = nameof(SaveMassSchedule);

            /// <summary>Adds or renames a place of the mass schedule.</summary>
            public const string SaveMassPlace = nameof(SaveMassPlace);

            /// <summary>Updates a mass schedule.</summary>
            public const string UpdateMassSchedule = nameof(UpdateMassSchedule);

            /// <summary>Deletes a mass schedule.</summary>
            public const string DeleteMassSchedule = nameof(DeleteMassSchedule);

            /// <summary>Deletes a place of the mass schedule.</summary>
            public const string DeleteMassPlace = nameof(DeleteMassPlace);

            /// <summary>Lists one page of the mass requests (a parishioner of role 10: the own requests only).</summary>
            public const string GetMassRequests = nameof(GetMassRequests);

            /// <summary>Reads one mass request.</summary>
            public const string GetMassRequest = nameof(GetMassRequest);

            /// <summary>Reads the lists of the mass request form (the churches, and the own member of a parishioner).</summary>
            public const string GetMassRequestOptions = nameof(GetMassRequestOptions);

            /// <summary>Searches the members a mass request can be made for (staff only).</summary>
            public const string SearchMassRequestMembers = nameof(SearchMassRequestMembers);

            /// <summary>Adds a mass request.</summary>
            public const string SaveMassRequest = nameof(SaveMassRequest);

            /// <summary>Updates a mass request while it is Requested.</summary>
            public const string UpdateMassRequest = nameof(UpdateMassRequest);

            /// <summary>Deletes a mass request while it is Requested.</summary>
            public const string DeleteMassRequest = nameof(DeleteMassRequest);

            /// <summary>Gets the figures above the prayer wall.</summary>
            public const string GetPrayerWallSummary = nameof(GetPrayerWallSummary);

            /// <summary>Records that the caller prayed for an intention.</summary>
            public const string PrayForRequest = nameof(PrayForRequest);

            /// <summary>Closes an active prayer request of the caller.</summary>
            public const string CloseMyPrayerRequest = nameof(CloseMyPrayerRequest);

            /// <summary>Deletes a prayer request of the caller.</summary>
            public const string DeleteMyPrayerRequest = nameof(DeleteMyPrayerRequest);

            /// <summary>Gets the mysteries and the prayers of the Rosary.</summary>
            public const string GetRosary = nameof(GetRosary);

            /// <summary>Gets one page of the novenas with the caller's progress.</summary>
            public const string GetNovenas = nameof(GetNovenas);

            /// <summary>Joins a novena.</summary>
            public const string JoinNovena = nameof(JoinNovena);

            /// <summary>Changes the reminder time and the intention of a joined novena.</summary>
            public const string UpdateNovenaJoin = nameof(UpdateNovenaJoin);

            /// <summary>Leaves a novena.</summary>
            public const string LeaveNovena = nameof(LeaveNovena);

            /// <summary>Checks a day of a joined novena off, or takes the check away again.</summary>
            public const string CheckNovenaDay = nameof(CheckNovenaDay);

            /// <summary>Gets the Mass readings of today.</summary>
            public const string GetTodayReadings = nameof(GetTodayReadings);

            /// <summary>Gets the Mass readings of a date.</summary>
            public const string GetReadings = nameof(GetReadings);

            /// <summary>Gets the reading plan of today with the caller's progress.</summary>
            public const string GetReadingPlan = nameof(GetReadingPlan);

            /// <summary>Marks a passage of the reading plan read, or takes the mark away again.</summary>
            public const string CheckPlanItem = nameof(CheckPlanItem);

            /// <summary>Gets the Today tab of the Prayer page.</summary>
            public const string GetToday = nameof(GetToday);

            /// <summary>Lights a votive candle.</summary>
            public const string LightCandle = nameof(LightCandle);

            /// <summary>Gets one page of the caller's prayer journal.</summary>
            public const string GetJournalEntries = nameof(GetJournalEntries);

            /// <summary>Saves an entry of the caller's prayer journal.</summary>
            public const string SaveJournalEntry = nameof(SaveJournalEntry);

            /// <summary>Deletes an entry of the caller's prayer journal.</summary>
            public const string DeleteJournalEntry = nameof(DeleteJournalEntry);

            /// <summary>Gets the Catholic resources.</summary>
            public const string GetResources = nameof(GetResources);

            /// <summary>Action name of ResourceController.GetResourceFile (the uploaded file of a resource, served inline).</summary>
            public const string GetResourceFile = nameof(GetResourceFile);

            /// <summary>Action name of LivestreamController.GetLivestream.</summary>
            public const string GetLivestream = nameof(GetLivestream);

            /// <summary>Action name of VideoController.SaveVideoProgress.</summary>
            public const string SaveVideoProgress = nameof(SaveVideoProgress);

            /// <summary>Action name of AdorationController.GetAdoration.</summary>
            public const string GetAdoration = nameof(GetAdoration);

            /// <summary>Action name of AdorationController.SignUpAdoration.</summary>
            public const string SignUpAdoration = nameof(SignUpAdoration);

            /// <summary>Action name of AdorationController.CancelAdoration.</summary>
            public const string CancelAdoration = nameof(CancelAdoration);

            /// <summary>Action name of LivestreamEventController.GetLivestreamEvents.</summary>
            public const string GetLivestreamEvents = nameof(GetLivestreamEvents);

            /// <summary>Action name of LivestreamEventController.SaveLivestreamEvent.</summary>
            public const string SaveLivestreamEvent = nameof(SaveLivestreamEvent);

            /// <summary>Action name of LivestreamEventController.DeleteLivestreamEvent.</summary>
            public const string DeleteLivestreamEvent = nameof(DeleteLivestreamEvent);

            /// <summary>Action name of ParishVideoController.GetParishVideos.</summary>
            public const string GetParishVideos = nameof(GetParishVideos);

            /// <summary>Action name of ParishVideoController.SaveParishVideo.</summary>
            public const string SaveParishVideo = nameof(SaveParishVideo);

            /// <summary>Action name of ParishVideoController.DeleteParishVideo.</summary>
            public const string DeleteParishVideo = nameof(DeleteParishVideo);

            /// <summary>Action name of AdorationHourController.GetAdorationHours.</summary>
            public const string GetAdorationHours = nameof(GetAdorationHours);

            /// <summary>Action name of AdorationHourController.SaveAdorationHour.</summary>
            public const string SaveAdorationHour = nameof(SaveAdorationHour);

            /// <summary>Action name of AdorationHourController.DeleteAdorationHour.</summary>
            public const string DeleteAdorationHour = nameof(DeleteAdorationHour);

            /// <summary>Action name of ParishDailyReadingController.GetParishDailyReadings.</summary>
            public const string GetParishDailyReadings = nameof(GetParishDailyReadings);

            /// <summary>Action name of ParishDailyReadingController.SaveParishDailyReading.</summary>
            public const string SaveParishDailyReading = nameof(SaveParishDailyReading);

            /// <summary>Action name of ParishDailyReadingController.DeleteParishDailyReading.</summary>
            public const string DeleteParishDailyReading = nameof(DeleteParishDailyReading);

            /// <summary>Action name of ParishReadingPlanController.GetParishReadingPlans.</summary>
            public const string GetParishReadingPlans = nameof(GetParishReadingPlans);

            /// <summary>Action name of ParishReadingPlanController.SaveParishReadingPlan.</summary>
            public const string SaveParishReadingPlan = nameof(SaveParishReadingPlan);

            /// <summary>Action name of ParishReadingPlanController.DeleteParishReadingPlan.</summary>
            public const string DeleteParishReadingPlan = nameof(DeleteParishReadingPlan);

            /// <summary>Action name of ParishReadingPlanController.GetParishReadingPlan.</summary>
            public const string GetParishReadingPlan = nameof(GetParishReadingPlan);

            /// <summary>Action name of ParishNovenaController.GetParishNovenas.</summary>
            public const string GetParishNovenas = nameof(GetParishNovenas);

            /// <summary>Action name of ParishNovenaController.SaveParishNovena.</summary>
            public const string SaveParishNovena = nameof(SaveParishNovena);

            /// <summary>Action name of ParishNovenaController.DeleteParishNovena.</summary>
            public const string DeleteParishNovena = nameof(DeleteParishNovena);

            /// <summary>Action name of LiturgicalDayController.GetLiturgicalDays.</summary>
            public const string GetLiturgicalDays = nameof(GetLiturgicalDays);

            /// <summary>Action name of LiturgicalDayController.SaveLiturgicalDay.</summary>
            public const string SaveLiturgicalDay = nameof(SaveLiturgicalDay);

            /// <summary>Action name of LiturgicalDayController.DeleteLiturgicalDay.</summary>
            public const string DeleteLiturgicalDay = nameof(DeleteLiturgicalDay);

            /// <summary>Action name of CatholicResourceController.GetCatholicResources.</summary>
            public const string GetCatholicResources = nameof(GetCatholicResources);

            /// <summary>Action name of CatholicResourceController.SaveCatholicResource.</summary>
            public const string SaveCatholicResource = nameof(SaveCatholicResource);

            /// <summary>Action name of CatholicResourceController.DeleteCatholicResource.</summary>
            public const string DeleteCatholicResource = nameof(DeleteCatholicResource);

            /// <summary>Action name of CatholicResourceController.UploadCatholicResourceFile.</summary>
            public const string UploadCatholicResourceFile = nameof(UploadCatholicResourceFile);

            /// <summary>Action name of CatholicResourceController.DeleteCatholicResourceFile.</summary>
            public const string DeleteCatholicResourceFile = nameof(DeleteCatholicResourceFile);

            /// <summary>Action name of ParishRosaryGatheringController.GetParishRosaryGatherings.</summary>
            public const string GetParishRosaryGatherings = nameof(GetParishRosaryGatherings);

            /// <summary>Action name of ParishRosaryGatheringController.SaveParishRosaryGathering.</summary>
            public const string SaveParishRosaryGathering = nameof(SaveParishRosaryGathering);

            /// <summary>Action name of ParishRosaryGatheringController.DeleteParishRosaryGathering.</summary>
            public const string DeleteParishRosaryGathering = nameof(DeleteParishRosaryGathering);

            /// <summary>Action name of RosaryGatheringController.GetRosaryGatherings.</summary>
            public const string GetRosaryGatherings = nameof(GetRosaryGatherings);

            /// <summary>Action name of LivestreamReminderController.GetLivestreamReminder.</summary>
            public const string GetLivestreamReminder = nameof(GetLivestreamReminder);

            /// <summary>Action name of LivestreamReminderController.SaveLivestreamReminder.</summary>
            public const string SaveLivestreamReminder = nameof(SaveLivestreamReminder);

            /// <summary>Action name of LivestreamGoLiveController.GoLiveLivestream.</summary>
            public const string GoLiveLivestream = nameof(GoLiveLivestream);

            /// <summary>Action name of NovenaMemberController.GetNovenaMembers.</summary>
            public const string GetNovenaMembers = nameof(GetNovenaMembers);

            /// <summary>Action name of AdorationAdorerController.GetAdorationAdorers.</summary>
            public const string GetAdorationAdorers = nameof(GetAdorationAdorers);

            /// <summary>Gets one page of the prayer requests of the parish (staff).</summary>
            public const string GetPrayerRequests = nameof(GetPrayerRequests);

            /// <summary>Gets one prayer request of the parish (staff).</summary>
            public const string GetPrayerRequest = nameof(GetPrayerRequest);

            /// <summary>Sets the status of a prayer request (staff).</summary>
            public const string UpdatePrayerRequestStatus = nameof(UpdatePrayerRequestStatus);

            /// <summary>Sets whether a prayer request is included in the Mass intentions (staff).</summary>
            public const string SetPrayerRequestMassIntention = nameof(SetPrayerRequestMassIntention);

            /// <summary>Deletes a prayer request (staff).</summary>
            public const string DeletePrayerRequest = nameof(DeletePrayerRequest);

            /// <summary>Gets one page of the prayer chain members (staff).</summary>
            public const string GetPrayerChainMembers = nameof(GetPrayerChainMembers);

            /// <summary>Adds a member to the prayer chain (staff).</summary>
            public const string SavePrayerChainMember = nameof(SavePrayerChainMember);

            /// <summary>Removes a member from the prayer chain (staff).</summary>
            public const string DeletePrayerChainMember = nameof(DeletePrayerChainMember);

            /// <summary>Approves a mass request with the amount (staff only).</summary>
            public const string ApproveMassRequest = nameof(ApproveMassRequest);

            /// <summary>Rejects a mass request with the reason (staff only).</summary>
            public const string RejectMassRequest = nameof(RejectMassRequest);

            /// <summary>Lists one page of the mass request report (feature 75).</summary>
            public const string GetMassRequestReport = nameof(GetMassRequestReport);

            /// <summary>Reads every row of the mass request report for printing.</summary>
            public const string PrintMassRequestReport = nameof(PrintMassRequestReport);

            /// <summary>Exports the mass request report to Excel.</summary>
            public const string ExportMassRequestReport = nameof(ExportMassRequestReport);

            /// <summary>Lists the liturgy readings of a date range.</summary>
            public const string GetLiturgyCalendar = nameof(GetLiturgyCalendar);

            /// <summary>Lists every entry of the Parish Calendar in a date range.</summary>
            public const string GetParishCalendar = nameof(GetParishCalendar);

            /// <summary>Reads the active categories of the Parish Calendar.</summary>
            public const string GetParishCalendarOptions = nameof(GetParishCalendarOptions);

            /// <summary>Reads one item of the Parish Calendar.</summary>
            public const string GetCalendarItem = nameof(GetCalendarItem);

            /// <summary>Adds an item to the Parish Calendar.</summary>
            public const string SaveCalendarItem = nameof(SaveCalendarItem);

            /// <summary>Updates an item of the Parish Calendar.</summary>
            public const string UpdateCalendarItem = nameof(UpdateCalendarItem);

            /// <summary>Deletes an item of the Parish Calendar.</summary>
            public const string DeleteCalendarItem = nameof(DeleteCalendarItem);

            /// <summary>Lists one page of the worship services.</summary>
            public const string GetWorshipServices = nameof(GetWorshipServices);

            /// <summary>Reads one worship service.</summary>
            public const string GetWorshipService = nameof(GetWorshipService);

            /// <summary>Reads the default times that prefill a new worship service.</summary>
            public const string GetWorshipServiceOptions = nameof(GetWorshipServiceOptions);

            /// <summary>Adds a worship service.</summary>
            public const string SaveWorshipService = nameof(SaveWorshipService);

            /// <summary>Updates a worship service and its template flag.</summary>
            public const string UpdateWorshipService = nameof(UpdateWorshipService);

            /// <summary>Clones a worship service with its teams, items and rehearsals.</summary>
            public const string CloneWorshipService = nameof(CloneWorshipService);

            /// <summary>Deletes a worship service.</summary>
            public const string DeleteWorshipService = nameof(DeleteWorshipService);

            /// <summary>Lists one page of the worship templates.</summary>
            public const string GetWorshipTemplates = nameof(GetWorshipTemplates);

            /// <summary>Removes the template flag of a worship template.</summary>
            public const string RemoveWorshipTemplate = nameof(RemoveWorshipTemplate);

            /// <summary>Reads the worship settings (default times).</summary>
            public const string GetWorshipSetting = nameof(GetWorshipSetting);

            /// <summary>Saves the worship settings (default times).</summary>
            public const string SaveWorshipSetting = nameof(SaveWorshipSetting);

            /// <summary>Lists the schedule items of a worship service.</summary>
            public const string GetWorshipServiceItems = nameof(GetWorshipServiceItems);

            /// <summary>Reads one schedule item with its songs.</summary>
            public const string GetWorshipServiceItem = nameof(GetWorshipServiceItem);

            /// <summary>Reads the lists of the schedule item form.</summary>
            public const string GetWorshipServiceItemOptions = nameof(GetWorshipServiceItemOptions);

            /// <summary>Adds a schedule item.</summary>
            public const string SaveWorshipServiceItem = nameof(SaveWorshipServiceItem);

            /// <summary>Updates a schedule item.</summary>
            public const string UpdateWorshipServiceItem = nameof(UpdateWorshipServiceItem);

            /// <summary>Deletes a schedule item.</summary>
            public const string DeleteWorshipServiceItem = nameof(DeleteWorshipServiceItem);

            /// <summary>Lists the rehearsals of a worship service.</summary>
            public const string GetRehearsals = nameof(GetRehearsals);

            /// <summary>Reads one rehearsal.</summary>
            public const string GetRehearsal = nameof(GetRehearsal);

            /// <summary>Reads the schedule items of the rehearsal form.</summary>
            public const string GetRehearsalOptions = nameof(GetRehearsalOptions);

            /// <summary>Adds a rehearsal.</summary>
            public const string SaveRehearsal = nameof(SaveRehearsal);

            /// <summary>Updates a rehearsal.</summary>
            public const string UpdateRehearsal = nameof(UpdateRehearsal);

            /// <summary>Deletes a rehearsal.</summary>
            public const string DeleteRehearsal = nameof(DeleteRehearsal);

            /// <summary>Lists the worship teams of a scope (WorshipTeamController and WorshipServiceTeamController).</summary>
            public const string GetWorshipTeams = nameof(GetWorshipTeams);

            /// <summary>Reads one worship team with its members.</summary>
            public const string GetWorshipTeam = nameof(GetWorshipTeam);

            /// <summary>Reads the lists of the team form.</summary>
            public const string GetWorshipTeamOptions = nameof(GetWorshipTeamOptions);

            /// <summary>Lists the active users of the parish for a team member row.</summary>
            public const string GetWorshipTeamUsers = nameof(GetWorshipTeamUsers);

            /// <summary>Adds a worship team.</summary>
            public const string SaveWorshipTeam = nameof(SaveWorshipTeam);

            /// <summary>Updates a worship team.</summary>
            public const string UpdateWorshipTeam = nameof(UpdateWorshipTeam);

            /// <summary>Deletes a worship team.</summary>
            public const string DeleteWorshipTeam = nameof(DeleteWorshipTeam);

            /// <summary>Lists the worship roles.</summary>
            public const string GetWorshipRoles = nameof(GetWorshipRoles);

            /// <summary>Adds or renames a worship role.</summary>
            public const string SaveWorshipRole = nameof(SaveWorshipRole);

            /// <summary>Deletes a worship role.</summary>
            public const string DeleteWorshipRole = nameof(DeleteWorshipRole);

            /// <summary>Reads the pastor message of the parish.</summary>
            public const string GetPastorMessage = nameof(GetPastorMessage);

            /// <summary>Saves the pastor message of the parish.</summary>
            public const string SavePastorMessage = nameof(SavePastorMessage);

            /// <summary>Lists the announcements the caller may see.</summary>
            public const string GetAnnouncements = nameof(GetAnnouncements);

            /// <summary>Reads one announcement with its audience.</summary>
            public const string GetAnnouncement = nameof(GetAnnouncement);

            /// <summary>Reads the audiences a parish announcement may address.</summary>
            public const string GetAnnouncementOptions = nameof(GetAnnouncementOptions);

            /// <summary>Adds an announcement of the parish.</summary>
            public const string SaveAnnouncement = nameof(SaveAnnouncement);

            /// <summary>Updates an announcement of the parish.</summary>
            public const string UpdateAnnouncement = nameof(UpdateAnnouncement);

            /// <summary>Deletes an announcement of the parish.</summary>
            public const string DeleteAnnouncement = nameof(DeleteAnnouncement);

            /// <summary>Lists the connect cards the caller may see.</summary>
            public const string GetConnectCards = nameof(GetConnectCards);

            /// <summary>Reads one connect card with its audience and gallery images.</summary>
            public const string GetConnectCard = nameof(GetConnectCard);

            /// <summary>Reads the card types and the roles a connect card may be shown to.</summary>
            public const string GetConnectCardOptions = nameof(GetConnectCardOptions);

            /// <summary>Reads the background image of one connect card.</summary>
            public const string GetConnectCardBackground = nameof(GetConnectCardBackground);

            /// <summary>Reads one image of a Gallery Card.</summary>
            public const string GetConnectCardImage = nameof(GetConnectCardImage);

            /// <summary>Adds a connect card of the parish with its background.</summary>
            public const string SaveConnectCard = nameof(SaveConnectCard);

            /// <summary>Updates a connect card of the parish, optionally with a new background.</summary>
            public const string UpdateConnectCard = nameof(UpdateConnectCard);

            /// <summary>Deletes a connect card of the parish.</summary>
            public const string DeleteConnectCard = nameof(DeleteConnectCard);

            /// <summary>Adds an image to a Gallery Card.</summary>
            public const string SaveConnectCardImage = nameof(SaveConnectCardImage);

            /// <summary>Removes an image of a Gallery Card.</summary>
            public const string DeleteConnectCardImage = nameof(DeleteConnectCardImage);

            /// <summary>Reads one page of the Virtual Store categories of the parish (StoreCategoryController).</summary>
            public const string GetStoreCategories = nameof(GetStoreCategories);

            /// <summary>Reads one Virtual Store category with the number of its items (StoreCategoryController).</summary>
            public const string GetStoreCategory = nameof(GetStoreCategory);

            /// <summary>Reads the Virtual Store categories in use (StoreCategoryController).</summary>
            public const string GetStoreCategoryOptions = nameof(GetStoreCategoryOptions);

            /// <summary>Adds a Virtual Store category (StoreCategoryController).</summary>
            public const string SaveStoreCategory = nameof(SaveStoreCategory);

            /// <summary>Updates a Virtual Store category (StoreCategoryController).</summary>
            public const string UpdateStoreCategory = nameof(UpdateStoreCategory);

            /// <summary>Deletes a Virtual Store category that holds no item (StoreCategoryController).</summary>
            public const string DeleteStoreCategory = nameof(DeleteStoreCategory);

            /// <summary>Reads one page of the Virtual Store units of the parish (StoreUnitController).</summary>
            public const string GetStoreUnits = nameof(GetStoreUnits);

            /// <summary>Reads one Virtual Store unit with the number of its items (StoreUnitController).</summary>
            public const string GetStoreUnit = nameof(GetStoreUnit);

            /// <summary>Adds a Virtual Store unit (StoreUnitController).</summary>
            public const string SaveStoreUnit = nameof(SaveStoreUnit);

            /// <summary>Updates a Virtual Store unit (StoreUnitController).</summary>
            public const string UpdateStoreUnit = nameof(UpdateStoreUnit);

            /// <summary>Deletes a Virtual Store unit that no item uses (StoreUnitController).</summary>
            public const string DeleteStoreUnit = nameof(DeleteStoreUnit);

            /// <summary>Reads one page of the Virtual Store items for the staff (StoreItemController).</summary>
            public const string GetStoreItems = nameof(GetStoreItems);

            /// <summary>Reads one Virtual Store item with its photos for the staff (StoreItemController).</summary>
            public const string GetStoreItem = nameof(GetStoreItem);

            /// <summary>Reads the lists of the Virtual Store item form and filters (StoreItemController).</summary>
            public const string GetStoreItemOptions = nameof(GetStoreItemOptions);

            /// <summary>Reads one photo of a Virtual Store item for the staff (StoreItemController).</summary>
            public const string GetStoreItemImage = nameof(GetStoreItemImage);

            /// <summary>Reads the last 20 changes of a Virtual Store item (StoreItemController).</summary>
            public const string GetStoreItemHistory = nameof(GetStoreItemHistory);

            /// <summary>Reads the figures of the Virtual Store dashboard for the staff (StoreItemController).</summary>
            public const string GetStoreItemOverview = nameof(GetStoreItemOverview);

            /// <summary>Reads the text and the photo for an announcement about a Virtual Store item (StoreItemController).</summary>
            public const string GetStoreItemAnnouncement = nameof(GetStoreItemAnnouncement);

            /// <summary>Reads the Virtual Store items ready to print (StoreItemController).</summary>
            public const string PrintStoreItems = nameof(PrintStoreItems);

            /// <summary>Exports the Virtual Store items to Excel (StoreItemController).</summary>
            public const string ExportStoreItems = nameof(ExportStoreItems);

            /// <summary>Adds a Virtual Store item (StoreItemController).</summary>
            public const string SaveStoreItem = nameof(SaveStoreItem);

            /// <summary>Adds a photo to a Virtual Store item (StoreItemController).</summary>
            public const string SaveStoreItemImage = nameof(SaveStoreItemImage);

            /// <summary>Updates a Virtual Store item (StoreItemController).</summary>
            public const string UpdateStoreItem = nameof(UpdateStoreItem);

            /// <summary>Publishes, unpublishes, archives, restores, features or unfeatures one or many Virtual Store items (StoreItemController).</summary>
            public const string UpdateStoreItemStatus = nameof(UpdateStoreItemStatus);

            /// <summary>Sets or adjusts the quantity of a Virtual Store item (StoreItemController).</summary>
            public const string UpdateStoreItemQuantity = nameof(UpdateStoreItemQuantity);

            /// <summary>Sets the quantity of many Virtual Store items at once (StoreItemController).</summary>
            public const string UpdateStoreItemQuantities = nameof(UpdateStoreItemQuantities);

            /// <summary>Makes a photo the main photo of a Virtual Store item (StoreItemController).</summary>
            public const string UpdateStoreItemMainImage = nameof(UpdateStoreItemMainImage);

            /// <summary>Deletes a Virtual Store item that is a Draft never published (StoreItemController).</summary>
            public const string DeleteStoreItem = nameof(DeleteStoreItem);

            /// <summary>Removes a photo of a Virtual Store item (StoreItemController).</summary>
            public const string DeleteStoreItemImage = nameof(DeleteStoreItemImage);

            /// <summary>Reads one page of the stock balance of the Virtual Store (StoreInventoryController).</summary>
            public const string GetStockBalance = nameof(GetStockBalance);

            /// <summary>Reads the three cards of the stock balance of the Virtual Store (StoreInventoryController).</summary>
            public const string GetStockSummary = nameof(GetStockSummary);

            /// <summary>Reads one page of the stock history of the Virtual Store (StoreInventoryController).</summary>
            public const string GetStockMovements = nameof(GetStockMovements);

            /// <summary>Reads the movement report of a period of the Virtual Store (StoreInventoryController).</summary>
            public const string GetMovementReport = nameof(GetMovementReport);

            /// <summary>Reads one page of the low stock list of the Virtual Store (StoreInventoryController).</summary>
            public const string GetLowStock = nameof(GetLowStock);

            /// <summary>Reads the item options of the stock forms of the Virtual Store (StoreInventoryController).</summary>
            public const string GetStockItemOptions = nameof(GetStockItemOptions);

            /// <summary>Reads the stock balance ready to print (StoreInventoryController).</summary>
            public const string PrintStockBalance = nameof(PrintStockBalance);

            /// <summary>Exports the stock balance to Excel (StoreInventoryController).</summary>
            public const string ExportStockBalance = nameof(ExportStockBalance);

            /// <summary>Reads the stock history ready to print (StoreInventoryController).</summary>
            public const string PrintStockMovements = nameof(PrintStockMovements);

            /// <summary>Exports the stock history to Excel (StoreInventoryController).</summary>
            public const string ExportStockMovements = nameof(ExportStockMovements);

            /// <summary>Reads the low stock list ready to print (StoreInventoryController).</summary>
            public const string PrintLowStock = nameof(PrintLowStock);

            /// <summary>Exports the low stock list to Excel (StoreInventoryController).</summary>
            public const string ExportLowStock = nameof(ExportLowStock);

            /// <summary>Posts a Stock In of the Virtual Store (StoreInventoryController).</summary>
            public const string SaveStockIn = nameof(SaveStockIn);

            /// <summary>Posts a Stock Out of the Virtual Store (StoreInventoryController).</summary>
            public const string SaveStockOut = nameof(SaveStockOut);

            /// <summary>Posts an Adjustment (a counted quantity) of the Virtual Store (StoreInventoryController).</summary>
            public const string SaveAdjustment = nameof(SaveAdjustment);

            /// <summary>Posts a Stock In of many items of the Virtual Store at once (StoreInventoryController).</summary>
            public const string SaveBulkStockIn = nameof(SaveBulkStockIn);

            /// <summary>Posts the adjustments of many items of the Virtual Store at once (StoreInventoryController).</summary>
            public const string SaveBulkAdjustment = nameof(SaveBulkAdjustment);

            /// <summary>Reverses a movement of the Virtual Store stock (StoreInventoryController).</summary>
            public const string ReverseMovement = nameof(ReverseMovement);

            /// <summary>Reads one page of the sales history of the Virtual Store (StoreSaleController).</summary>
            public const string GetSales = nameof(GetSales);

            /// <summary>Reads one sale of the Virtual Store with its lines, payments and returns (StoreSaleController).</summary>
            public const string GetSale = nameof(GetSale);

            /// <summary>Reads the summary cards of the sales of the Virtual Store (StoreSaleController).</summary>
            public const string GetSalesSummary = nameof(GetSalesSummary);

            /// <summary>Reads the sale options of the caller: tax, currency, discount limit (StoreSaleController).</summary>
            public const string GetSaleOptions = nameof(GetSaleOptions);

            /// <summary>Searches the items offered by the New Sale form (StoreSaleController).</summary>
            public const string SearchSaleItems = nameof(SearchSaleItems);

            /// <summary>Searches the members offered by the New Sale form (StoreSaleController).</summary>
            public const string SearchSaleMembers = nameof(SearchSaleMembers);

            /// <summary>Exports the sales history of the Virtual Store to Excel (StoreSaleController).</summary>
            public const string ExportSales = nameof(ExportSales);

            /// <summary>Saves a sale of the Virtual Store (StoreSaleController).</summary>
            public const string SaveSale = nameof(SaveSale);

            /// <summary>Reads the sales settings of the Virtual Store (StoreSaleSettingController).</summary>
            public const string GetSalesSettings = nameof(GetSalesSettings);

            /// <summary>Saves the sales settings of the Virtual Store (StoreSaleSettingController).</summary>
            public const string SaveSalesSettings = nameof(SaveSalesSettings);

            /// <summary>Reads one page of the returns of the Virtual Store (StoreReturnController).</summary>
            public const string GetReturns = nameof(GetReturns);

            /// <summary>Reads one return of the Virtual Store with its lines (StoreReturnController).</summary>
            public const string GetReturn = nameof(GetReturn);

            /// <summary>Reads the sale a return starts from (StoreReturnController).</summary>
            public const string GetSaleForReturn = nameof(GetSaleForReturn);

            /// <summary>Exports the returns of the Virtual Store to Excel (StoreReturnController).</summary>
            public const string ExportReturns = nameof(ExportReturns);

            /// <summary>Saves a return and its refund (StoreReturnController).</summary>
            public const string SaveReturn = nameof(SaveReturn);

            /// <summary>Reads the daily sales report of the Virtual Store (StoreSalesReportController).</summary>
            public const string GetDailySales = nameof(GetDailySales);

            /// <summary>Reads the item sales report of the Virtual Store (StoreSalesReportController).</summary>
            public const string GetItemSales = nameof(GetItemSales);

            /// <summary>Reads the payment summary of the Virtual Store (StoreSalesReportController).</summary>
            public const string GetPaymentSummary = nameof(GetPaymentSummary);

            /// <summary>Exports the daily sales report to Excel (StoreSalesReportController).</summary>
            public const string ExportDailySales = nameof(ExportDailySales);

            /// <summary>Exports the item sales report to Excel (StoreSalesReportController).</summary>
            public const string ExportItemSales = nameof(ExportItemSales);

            /// <summary>Exports the payment summary to Excel (StoreSalesReportController).</summary>
            public const string ExportPaymentSummary = nameof(ExportPaymentSummary);

            /// <summary>Reads the shop options of the signed-in member: ordering on or off, hold time, limits (StoreShopController).</summary>
            public const string GetShopOptions = nameof(GetShopOptions);

            /// <summary>Reads the cart of the signed-in member (StoreShopController).</summary>
            public const string GetCart = nameof(GetCart);

            /// <summary>Adds, changes or removes one cart line of the signed-in member (StoreShopController).</summary>
            public const string SaveCartLine = nameof(SaveCartLine);

            /// <summary>Empties the cart of the signed-in member (StoreShopController).</summary>
            public const string ClearCart = nameof(ClearCart);

            /// <summary>Places an order from the cart and reserves the stock (StoreShopController).</summary>
            public const string PlaceOrder = nameof(PlaceOrder);

            /// <summary>Reads one page of the orders of the signed-in member (StoreShopController).</summary>
            public const string GetMyOrders = nameof(GetMyOrders);

            /// <summary>Reads one order of the signed-in member with its lines and status history (StoreShopController).</summary>
            public const string GetMyOrder = nameof(GetMyOrder);

            /// <summary>Cancels an order of the signed-in member that is not yet packed (StoreShopController).</summary>
            public const string CancelMyOrder = nameof(CancelMyOrder);

            /// <summary>Reads one page of the receipts of the signed-in member (StoreShopController).</summary>
            public const string GetMyReceipts = nameof(GetMyReceipts);

            /// <summary>Reads one receipt of the signed-in member (StoreShopController).</summary>
            public const string GetMyReceipt = nameof(GetMyReceipt);

            /// <summary>Reads one page of the returns of the sales of the signed-in member (StoreShopController).</summary>
            public const string GetMyReturns = nameof(GetMyReturns);

            /// <summary>Reads one page of the order queue of the parish office (StoreOrderController).</summary>
            public const string GetOrders = nameof(GetOrders);

            /// <summary>Reads one order with its member, lines and status history (StoreOrderController).</summary>
            public const string GetOrder = nameof(GetOrder);

            /// <summary>Reads the cards of the order queue (StoreOrderController).</summary>
            public const string GetOrderSummary = nameof(GetOrderSummary);

            /// <summary>Exports the order queue to Excel (StoreOrderController).</summary>
            public const string ExportOrders = nameof(ExportOrders);

            /// <summary>Moves an order to Confirmed, Packed or Ready For Pickup (StoreOrderController).</summary>
            public const string ChangeOrderStatus = nameof(ChangeOrderStatus);

            /// <summary>Completes an order at pickup: payment, receipt and stock (StoreOrderController).</summary>
            public const string CompleteOrder = nameof(CompleteOrder);

            /// <summary>Cancels an order of the queue and releases its reservation (StoreOrderController).</summary>
            public const string CancelOrder = nameof(CancelOrder);

            /// <summary>Extends the hold of an open order (StoreOrderController).</summary>
            public const string ExtendOrder = nameof(ExtendOrder);

            /// <summary>Reads the order settings of the Virtual Store (StoreOrderSettingController).</summary>
            public const string GetOrderSettings = nameof(GetOrderSettings);

            /// <summary>Saves the order settings of the Virtual Store (StoreOrderSettingController).</summary>
            public const string SaveOrderSettings = nameof(SaveOrderSettings);

            /// <summary>Reads the delivery fee of the cart of the signed-in member for a ZIP code (StoreShopController).</summary>
            public const string GetDeliveryFee = nameof(GetDeliveryFee);

            /// <summary>Reads the delivery zones the signed-in member can order to (StoreShopController).</summary>
            public const string GetMyDeliveryZones = nameof(GetMyDeliveryZones);

            /// <summary>Reads one page of the delivery zones of the parish (StoreDeliveryController).</summary>
            public const string GetDeliveryZones = nameof(GetDeliveryZones);

            /// <summary>Reads the delivery report: totals, by zone and by carrier (StoreDeliveryController).</summary>
            public const string GetDeliveryReport = nameof(GetDeliveryReport);

            /// <summary>Reads one delivery zone (StoreDeliveryController).</summary>
            public const string GetDeliveryZone = nameof(GetDeliveryZone);

            /// <summary>Adds or changes a delivery zone (StoreDeliveryController).</summary>
            public const string SaveDeliveryZone = nameof(SaveDeliveryZone);

            /// <summary>Deletes a delivery zone (StoreDeliveryController).</summary>
            public const string DeleteDeliveryZone = nameof(DeleteDeliveryZone);

            /// <summary>Reads one page of the delivery queue with its cards (StoreDeliveryController).</summary>
            public const string GetDeliveries = nameof(GetDeliveries);

            /// <summary>Reads one delivery order with its address, lines and history (StoreDeliveryController).</summary>
            public const string GetDelivery = nameof(GetDelivery);

            /// <summary>Moves a delivery order to Packed (StoreDeliveryController).</summary>
            public const string PackDelivery = nameof(PackDelivery);

            /// <summary>Ships a delivery order with its carrier and tracking number and deducts the stock (StoreDeliveryController).</summary>
            public const string ShipDelivery = nameof(ShipDelivery);

            /// <summary>Moves a delivery order to Out For Delivery (StoreDeliveryController).</summary>
            public const string MarkOutForDelivery = nameof(MarkOutForDelivery);

            /// <summary>Records the hand-over of a delivery order, the payment and the receipt (StoreDeliveryController).</summary>
            public const string MarkDelivered = nameof(MarkDelivered);

            /// <summary>Records that a delivery failed (StoreDeliveryController).</summary>
            public const string MarkDeliveryFailed = nameof(MarkDeliveryFailed);

            /// <summary>Returns a delivery order to the parish and puts the stock back (StoreDeliveryController).</summary>
            public const string ReturnDeliveryToParish = nameof(ReturnDeliveryToParish);

            /// <summary>Reads the payment settings and the merchant account status of the Virtual Store (StorePaymentOfficeController).</summary>
            public const string GetPaymentSettings = nameof(GetPaymentSettings);

            /// <summary>Saves the payment settings of the Virtual Store (StorePaymentOfficeController).</summary>
            public const string SavePaymentSettings = nameof(SavePaymentSettings);

            /// <summary>Saves the merchant account of the Virtual Store; the key is write-only (StorePaymentOfficeController).</summary>
            public const string SavePaymentAccount = nameof(SavePaymentAccount);

            /// <summary>Reads the MattMoney settings of the parish; never a key (StorePaymentOfficeController).</summary>
            public const string GetPaymentAccount = nameof(GetPaymentAccount);

            /// <summary>Reads one page of the online payments queue with its cards (StorePaymentOfficeController).</summary>
            public const string GetPayments = nameof(GetPayments);

            /// <summary>Reads one online payment with its events, refunds and history (StorePaymentOfficeController).</summary>
            public const string GetPayment = nameof(GetPayment);

            /// <summary>Reads the online payments report by day (StorePaymentOfficeController).</summary>
            public const string GetPaymentReport = nameof(GetPaymentReport);

            /// <summary>Exports the online payments that match the filters to Excel (StorePaymentOfficeController).</summary>
            public const string ExportPayments = nameof(ExportPayments);

            /// <summary>Requests a refund of a cancelled paid order or of a return (StorePaymentOfficeController).</summary>
            public const string RequestRefund = nameof(RequestRefund);

            /// <summary>Sends a failed or manual pending refund to the gateway again (StorePaymentOfficeController).</summary>
            public const string RetryRefund = nameof(RetryRefund);

            /// <summary>Closes a refund the office made by hand in the provider admin (StorePaymentOfficeController).</summary>
            public const string MarkRefundDone = nameof(MarkRefundDone);

            /// <summary>Starts the online payment of an order and answers the hosted page address (StoreShopController).</summary>
            public const string StartPayment = nameof(StartPayment);

            /// <summary>Takes the payment of an order with the card or bank account typed on the checkout page (StoreShopController).</summary>
            public const string PayOrder = nameof(PayOrder);

            /// <summary>Reads the payment status of an order of the signed-in member (StoreShopController).</summary>
            public const string GetPaymentStatus = nameof(GetPaymentStatus);

            /// <summary>Reads the signed return of the hosted page as a hint and answers the payment status (StoreShopController).</summary>
            public const string ConfirmReturn = nameof(ConfirmReturn);

            /// <summary>Receives the signed callback of the payment provider (StorePaymentCallbackController, anonymous).</summary>
            public const string Callback = nameof(Callback);

            /// <summary>Receives the unsigned MattMoney webhook of a store payment (StorePaymentWebhookController, anonymous, a secret path key).</summary>
            public const string Webhook = nameof(Webhook);
            /// <summary>Reads the banner of the Virtual Store as the members see it (StoreCatalogController).</summary>
            public const string GetCatalogBanner = nameof(GetCatalogBanner);

            /// <summary>Reads one page of the published Virtual Store items (StoreCatalogController).</summary>
            public const string GetCatalogItems = nameof(GetCatalogItems);

            /// <summary>Reads one published Virtual Store item with its photos (StoreCatalogController).</summary>
            public const string GetCatalogItem = nameof(GetCatalogItem);

            /// <summary>Reads the featured Virtual Store items and the new arrivals (StoreCatalogController).</summary>
            public const string GetCatalogHighlights = nameof(GetCatalogHighlights);

            /// <summary>Reads the categories of the Virtual Store catalogue (StoreCatalogController).</summary>
            public const string GetCatalogOptions = nameof(GetCatalogOptions);

            /// <summary>Reads one photo of a published Virtual Store item (StoreCatalogController).</summary>
            public const string GetCatalogImage = nameof(GetCatalogImage);

            /// <summary>Reads the Virtual Store settings of the parish (StoreSettingController).</summary>
            public const string GetStoreSetting = nameof(GetStoreSetting);

            /// <summary>Saves the Virtual Store settings of the parish (StoreSettingController).</summary>
            public const string SaveStoreSetting = nameof(SaveStoreSetting);

            /// <summary>Reads one page of the blog or forum posts of the parish.</summary>
            public const string GetPosts = nameof(GetPosts);

            /// <summary>Reads one blog or forum post with its tags and comments.</summary>
            public const string GetPost = nameof(GetPost);

            /// <summary>Reads the categories and the tags of the parish with their post counts.</summary>
            public const string GetPostOptions = nameof(GetPostOptions);

            /// <summary>Reads the image of a blog post.</summary>
            public const string GetPostImage = nameof(GetPostImage);

            /// <summary>Adds a blog or forum post of the parish.</summary>
            public const string SavePost = nameof(SavePost);

            /// <summary>Updates a blog or forum post of the parish.</summary>
            public const string UpdatePost = nameof(UpdatePost);

            /// <summary>Deletes a blog or forum post of the parish.</summary>
            public const string DeletePost = nameof(DeletePost);

            /// <summary>Adds a comment to a blog or forum post.</summary>
            public const string SavePostComment = nameof(SavePostComment);

            /// <summary>Changes a comment of a blog or forum post.</summary>
            public const string UpdatePostComment = nameof(UpdatePostComment);

            /// <summary>Deletes a comment of a blog or forum post.</summary>
            public const string DeletePostComment = nameof(DeletePostComment);

            /// <summary>Sets the caller's like or dislike of a blog or forum post.</summary>
            public const string SavePostReaction = nameof(SavePostReaction);

            /// <summary>Removes the caller's like or dislike of a blog or forum post.</summary>
            public const string DeletePostReaction = nameof(DeletePostReaction);

            /// <summary>Returns one page of the surveys of the parish.</summary>
            public const string GetSurveys = nameof(GetSurveys);

            /// <summary>Returns one survey.</summary>
            public const string GetSurvey = nameof(GetSurvey);

            /// <summary>Adds a survey.</summary>
            public const string SaveSurvey = nameof(SaveSurvey);

            /// <summary>Updates a survey.</summary>
            public const string UpdateSurvey = nameof(UpdateSurvey);

            /// <summary>Deletes a survey with its questions.</summary>
            public const string DeleteSurvey = nameof(DeleteSurvey);

            /// <summary>Returns the questions of one survey.</summary>
            public const string GetSurveyQuestions = nameof(GetSurveyQuestions);

            /// <summary>Returns one survey question with its options.</summary>
            public const string GetSurveyQuestion = nameof(GetSurveyQuestion);

            /// <summary>Adds a question to a survey.</summary>
            public const string SaveSurveyQuestion = nameof(SaveSurveyQuestion);

            /// <summary>Updates a survey question and its options.</summary>
            public const string UpdateSurveyQuestion = nameof(UpdateSurveyQuestion);

            /// <summary>Deletes a survey question.</summary>
            public const string DeleteSurveyQuestion = nameof(DeleteSurveyQuestion);

            /// <summary>Returns the results of a survey.</summary>
            public const string GetSurveyResults = nameof(GetSurveyResults);

            /// <summary>Returns one page of the text answers of a survey question.</summary>
            public const string GetSurveyTextAnswers = nameof(GetSurveyTextAnswers);

            /// <summary>Returns one page of the open surveys of the Survey Form.</summary>
            public const string GetOpenSurveys = nameof(GetOpenSurveys);

            /// <summary>Returns the form of one open survey.</summary>
            public const string GetSurveyForm = nameof(GetSurveyForm);

            /// <summary>Saves the caller's answers to a survey.</summary>
            public const string SaveSurveyResponse = nameof(SaveSurveyResponse);

            /// <summary>Returns the audit report of the parish per year.</summary>
            public const string GetAuditReport = nameof(GetAuditReport);

            /// <summary>Returns the dashboard of the parish.</summary>
            public const string GetDashboard = nameof(GetDashboard);

            /// <summary>Returns one banner image of the parish for the dashboard.</summary>
            public const string GetDashboardBanner = nameof(GetDashboardBanner);

            /// <summary>Returns the Parish 360 View of the parish.</summary>
            public const string GetParish360 = nameof(GetParish360);

            /// <summary>Returns one page of the birthday report.</summary>
            public const string GetBirthdays = nameof(GetBirthdays);

            /// <summary>Returns the birthday report for printing, with the parish letterhead.</summary>
            public const string PrintBirthdays = nameof(PrintBirthdays);

            /// <summary>Returns the birthday report as an Excel workbook.</summary>
            public const string ExportBirthdays = nameof(ExportBirthdays);

            /// <summary>Returns one page of the members registered in a period (Member Statistics).</summary>
            public const string GetRegisteredMembers = nameof(GetRegisteredMembers);

            /// <summary>Returns the registered members for printing, with the parish letterhead.</summary>
            public const string PrintRegisteredMembers = nameof(PrintRegisteredMembers);

            /// <summary>Returns the registered members as an Excel workbook.</summary>
            public const string ExportRegisteredMembers = nameof(ExportRegisteredMembers);

            /// <summary>Returns one page of the parish member report.</summary>
            public const string GetParishMembers = nameof(GetParishMembers);

            /// <summary>Returns the parish member report for printing, with the parish letterhead.</summary>
            public const string PrintParishMembers = nameof(PrintParishMembers);

            /// <summary>Returns the parish member report as an Excel workbook.</summary>
            public const string ExportParishMembers = nameof(ExportParishMembers);

            /// <summary>Returns one page of the member notes report.</summary>
            public const string GetMemberNotes = nameof(GetMemberNotes);

            /// <summary>Returns the member notes report for printing, with the parish letterhead.</summary>
            public const string PrintMemberNotes = nameof(PrintMemberNotes);

            /// <summary>Returns the member notes report as an Excel workbook.</summary>
            public const string ExportMemberNotes = nameof(ExportMemberNotes);

            /// <summary>Returns one page of a member directory type.</summary>
            public const string GetDirectory = nameof(GetDirectory);

            /// <summary>Returns a member directory type for printing, with the parish letterhead.</summary>
            public const string PrintDirectory = nameof(PrintDirectory);

            /// <summary>Returns a member directory type as an Excel workbook.</summary>
            public const string ExportDirectory = nameof(ExportDirectory);

            /// <summary>Returns a family of the parish with its members (the drill-down of the family directory).</summary>
            public const string GetDirectoryFamily = nameof(GetDirectoryFamily);

            /// <summary>Returns the lists of the family statistics filters (the years and the parish with its mission parishes).</summary>
            public const string GetFamilyStatisticsOptions = nameof(GetFamilyStatisticsOptions);

            /// <summary>Returns the family statistics of a year, one row per month.</summary>
            public const string GetFamilyStatistics = nameof(GetFamilyStatistics);

            /// <summary>Returns the family statistics of a year for printing, with the parish letterhead.</summary>
            public const string PrintFamilyStatistics = nameof(PrintFamilyStatistics);

            /// <summary>Returns the family statistics of a year as an Excel workbook.</summary>
            public const string ExportFamilyStatistics = nameof(ExportFamilyStatistics);

            /// <summary>Returns the ministry members report for printing, with the parish letterhead.</summary>
            public const string PrintMinistryMembers = nameof(PrintMinistryMembers);

            /// <summary>Returns the ministry members report as an Excel workbook.</summary>
            public const string ExportMinistryMembers = nameof(ExportMinistryMembers);

            /// <summary>Returns the parish ministries report for printing, with the parish letterhead.</summary>
            public const string PrintMinistries = nameof(PrintMinistries);

            /// <summary>Returns the parish ministries report as an Excel workbook.</summary>
            public const string ExportMinistries = nameof(ExportMinistries);

            /// <summary>Returns one page of the baptism report (SacramentReportController).</summary>
            public const string GetBaptismReport = nameof(GetBaptismReport);

            /// <summary>Returns the baptism report for printing, with the parish letterhead.</summary>
            public const string PrintBaptismReport = nameof(PrintBaptismReport);

            /// <summary>Returns the baptism report as an Excel workbook.</summary>
            public const string ExportBaptismReport = nameof(ExportBaptismReport);

            /// <summary>Returns one page of the holy eucharist report (SacramentReportController).</summary>
            public const string GetEucharistReport = nameof(GetEucharistReport);

            /// <summary>Returns the holy eucharist report for printing, with the parish letterhead.</summary>
            public const string PrintEucharistReport = nameof(PrintEucharistReport);

            /// <summary>Returns the holy eucharist report as an Excel workbook.</summary>
            public const string ExportEucharistReport = nameof(ExportEucharistReport);

            /// <summary>Returns one page of the confirmation report (SacramentReportController).</summary>
            public const string GetConfirmationReport = nameof(GetConfirmationReport);

            /// <summary>Returns the confirmation report for printing, with the parish letterhead.</summary>
            public const string PrintConfirmationReport = nameof(PrintConfirmationReport);

            /// <summary>Returns the confirmation report as an Excel workbook.</summary>
            public const string ExportConfirmationReport = nameof(ExportConfirmationReport);

            /// <summary>Returns one page of the matrimony report (SacramentReportController).</summary>
            public const string GetMatrimonyReport = nameof(GetMatrimonyReport);

            /// <summary>Returns the matrimony report for printing, with the parish letterhead.</summary>
            public const string PrintMatrimonyReport = nameof(PrintMatrimonyReport);

            /// <summary>Returns the matrimony report as an Excel workbook.</summary>
            public const string ExportMatrimonyReport = nameof(ExportMatrimonyReport);

            /// <summary>Returns one page of the bereavement and funeral report (SacramentReportController).</summary>
            public const string GetFuneralReport = nameof(GetFuneralReport);

            /// <summary>Returns the bereavement and funeral report for printing, with the parish letterhead.</summary>
            public const string PrintFuneralReport = nameof(PrintFuneralReport);

            /// <summary>Returns the bereavement and funeral report as an Excel workbook.</summary>
            public const string ExportFuneralReport = nameof(ExportFuneralReport);

            /// <summary>Returns the mailing labels of a target in a format (MailingLabelController).</summary>
            public const string GetMailingLabels = nameof(GetMailingLabels);

            /// <summary>Returns the catalogue columns of a report type (CustomReportController).</summary>
            public const string GetCustomReportColumns = nameof(GetCustomReportColumns);

            /// <summary>Returns one page of the custom reports of the parish (CustomReportController).</summary>
            public const string GetCustomReports = nameof(GetCustomReports);

            /// <summary>Returns one custom report with its columns (CustomReportController).</summary>
            public const string GetCustomReport = nameof(GetCustomReport);

            /// <summary>Returns one page of a report that is not saved yet (CustomReportController).</summary>
            public const string PreviewCustomReport = nameof(PreviewCustomReport);

            /// <summary>Returns one page of a saved report (CustomReportController).</summary>
            public const string RunCustomReport = nameof(RunCustomReport);

            /// <summary>Returns a saved report ready to print (CustomReportController).</summary>
            public const string PrintCustomReport = nameof(PrintCustomReport);

            /// <summary>Returns a saved report as an Excel workbook (CustomReportController).</summary>
            public const string ExportCustomReport = nameof(ExportCustomReport);

            /// <summary>Saves a new custom report (CustomReportController).</summary>
            public const string SaveCustomReport = nameof(SaveCustomReport);

            /// <summary>Updates a custom report (CustomReportController).</summary>
            public const string UpdateCustomReport = nameof(UpdateCustomReport);

            /// <summary>Deletes a custom report (CustomReportController).</summary>
            public const string DeleteCustomReport = nameof(DeleteCustomReport);

            /// <summary>Returns one page of the congregations related to the parish (ParishCongregationController).</summary>
            public const string GetCongregations = nameof(GetCongregations);

            /// <summary>Returns one page of the religious serving in the parish (ParishCongregationController).</summary>
            public const string GetReligiousServing = nameof(GetReligiousServing);

            /// <summary>Returns one congregation related to the parish with its houses and works there (ParishCongregationController).</summary>
            public const string GetCongregation = nameof(GetCongregation);

            /// <summary>Returns one page of the news items the caller may see (NewsController).</summary>
            public const string GetNewsList = nameof(GetNewsList);

            /// <summary>Returns one news item with its parishes, roles, tags and files (NewsController).</summary>
            public const string GetNewsById = nameof(GetNewsById);

            /// <summary>Returns the categories, roles and parishes of the news form (NewsController).</summary>
            public const string GetNewsOptions = nameof(GetNewsOptions);

            /// <summary>Adds a news item (NewsController).</summary>
            public const string SaveNews = nameof(SaveNews);

            /// <summary>Updates a news item (NewsController).</summary>
            public const string UpdateNews = nameof(UpdateNews);

            /// <summary>Deletes a news item (NewsController).</summary>
            public const string DeleteNews = nameof(DeleteNews);

            /// <summary>Uploads the banner of a news item (NewsController) or an event (ChurchEventController); GetBanner serves it.</summary>
            public const string UploadBanner = nameof(UploadBanner);

            /// <summary>Removes the banner of a news item (NewsController) or an event (ChurchEventController).</summary>
            public const string RemoveBanner = nameof(RemoveBanner);

            /// <summary>Uploads a gallery image or attachment of a news item (NewsController), or a gallery image or the flyer of an event (ChurchEventController).</summary>
            public const string UploadFile = nameof(UploadFile);

            /// <summary>Converts a finished, published event into a draft news item (NewsController).</summary>
            public const string ConvertEventToNews = nameof(ConvertEventToNews);

            /// <summary>Removes a gallery image or attachment of a news item (NewsController), or a gallery image or the flyer of an event (ChurchEventController).</summary>
            public const string DeleteFile = nameof(DeleteFile);

            /// <summary>Returns a gallery image or attachment of a news item (NewsController), or a gallery image or the flyer of an event (ChurchEventController).</summary>
            public const string GetFile = nameof(GetFile);

            /// <summary>Returns one page of the events the caller may see (ChurchEventController).</summary>
            public const string GetEventList = nameof(GetEventList);

            /// <summary>Returns one event with its parishes, roles, files and related events (ChurchEventController).</summary>
            public const string GetEventById = nameof(GetEventById);

            /// <summary>Returns the categories, roles and parishes of the event form (ChurchEventController).</summary>
            public const string GetEventOptions = nameof(GetEventOptions);

            /// <summary>Returns the occurrences of the visible events in a date range (ChurchEventController).</summary>
            public const string GetEventCalendar = nameof(GetEventCalendar);

            /// <summary>Adds an event (ChurchEventController).</summary>
            public const string SaveEvent = nameof(SaveEvent);

            /// <summary>Updates an event (ChurchEventController).</summary>
            public const string UpdateEvent = nameof(UpdateEvent);

            /// <summary>Deletes an event (ChurchEventController).</summary>
            public const string DeleteEvent = nameof(DeleteEvent);

            /// <summary>Returns one page of the newsletters the caller may see (NewsletterController).</summary>
            public const string GetNewsletterList = nameof(GetNewsletterList);

            /// <summary>Returns one newsletter with its parishes, roles and issue file (NewsletterController).</summary>
            public const string GetNewsletterById = nameof(GetNewsletterById);

            /// <summary>Returns the publications, roles and parishes of the newsletter form (NewsletterController).</summary>
            public const string GetNewsletterOptions = nameof(GetNewsletterOptions);

            /// <summary>Adds a newsletter (NewsletterController).</summary>
            public const string SaveNewsletter = nameof(SaveNewsletter);

            /// <summary>Updates a newsletter (NewsletterController).</summary>
            public const string UpdateNewsletter = nameof(UpdateNewsletter);

            /// <summary>Deletes a newsletter (NewsletterController).</summary>
            public const string DeleteNewsletter = nameof(DeleteNewsletter);

            /// <summary>Makes a newsletter the current issue of its publication, or not current (NewsletterController).</summary>
            public const string SetCurrentNewsletter = nameof(SetCurrentNewsletter);

            /// <summary>Uploads the cover of a newsletter (NewsletterController); GetCover serves it.</summary>
            public const string UploadCover = nameof(UploadCover);

            /// <summary>Removes the cover of a newsletter (NewsletterController).</summary>
            public const string RemoveCover = nameof(RemoveCover);

            /// <summary>Returns the cover of a newsletter (NewsletterController).</summary>
            public const string GetCover = nameof(GetCover);

            /// <summary>Uploads the issue file of a newsletter, replacing the previous one (NewsletterController).</summary>
            public const string UploadIssueFile = nameof(UploadIssueFile);

            /// <summary>Removes the issue file of a newsletter (NewsletterController).</summary>
            public const string DeleteIssueFile = nameof(DeleteIssueFile);

            /// <summary>Returns the issue file of a newsletter (NewsletterController).</summary>
            public const string GetIssueFile = nameof(GetIssueFile);

            /// <summary>Returns one page of the circulars the caller may see (CircularController).</summary>
            public const string GetCircularList = nameof(GetCircularList);

            /// <summary>Returns one circular with its parishes, roles, files and acknowledgment (CircularController).</summary>
            public const string GetCircularById = nameof(GetCircularById);

            /// <summary>Returns the categories, issuers, languages, roles and parishes of the circular form (CircularController).</summary>
            public const string GetCircularOptions = nameof(GetCircularOptions);

            /// <summary>Returns the circulars a circular can supersede (CircularController).</summary>
            public const string GetSupersedeOptions = nameof(GetSupersedeOptions);

            /// <summary>Adds a circular (CircularController).</summary>
            public const string SaveCircular = nameof(SaveCircular);

            /// <summary>Updates a circular (CircularController).</summary>
            public const string UpdateCircular = nameof(UpdateCircular);

            /// <summary>Deletes a circular (CircularController).</summary>
            public const string DeleteCircular = nameof(DeleteCircular);

            /// <summary>Withdraws or republishes a circular (CircularController).</summary>
            public const string SetCircularStatus = nameof(SetCircularStatus);

            /// <summary>Uploads the circular file, replacing the previous one (CircularController).</summary>
            public const string UploadCircularFile = nameof(UploadCircularFile);

            /// <summary>Removes the circular file (CircularController).</summary>
            public const string DeleteCircularFile = nameof(DeleteCircularFile);

            /// <summary>Returns the circular file (CircularController).</summary>
            public const string GetCircularFile = nameof(GetCircularFile);

            /// <summary>Uploads an attachment of a circular (CircularController).</summary>
            public const string UploadAttachment = nameof(UploadAttachment);

            /// <summary>Removes an attachment of a circular (CircularController).</summary>
            public const string DeleteAttachment = nameof(DeleteAttachment);

            /// <summary>Returns an attachment of a circular (CircularController).</summary>
            public const string GetAttachment = nameof(GetAttachment);

            /// <summary>Acknowledges a diocese circular for the caller's parish (CircularController).</summary>
            public const string AcknowledgeCircular = nameof(AcknowledgeCircular);

            /// <summary>Returns the counts of the Community Directory of the caller's parish (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectorySummary = nameof(GetCommunityDirectorySummary);

            /// <summary>Returns one page of the families of the Community Directory (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectoryFamilies = nameof(GetCommunityDirectoryFamilies);

            /// <summary>Returns one page of the staff of the Community Directory (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectoryStaff = nameof(GetCommunityDirectoryStaff);

            /// <summary>Returns one page of the associations, councils or communities of the Community Directory (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectoryMinistries = nameof(GetCommunityDirectoryMinistries);

            /// <summary>Returns the Parish tab of the Community Directory: the parish, its clergy and its Mass times (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectoryParish = nameof(GetCommunityDirectoryParish);

            /// <summary>Returns the councils of the Community Directory with their members (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectoryCouncils = nameof(GetCommunityDirectoryCouncils);

            /// <summary>Returns the next and the last council meetings of the Community Directory (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectoryMeetings = nameof(GetCommunityDirectoryMeetings);

            /// <summary>Returns the schools of the Community Directory with their staff (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectorySchools = nameof(GetCommunityDirectorySchools);

            /// <summary>Searches the Community Directory by name (CommunityDirectoryController).</summary>
            public const string SearchCommunityDirectory = nameof(SearchCommunityDirectory);

            /// <summary>Returns the first letters of the family names of the Community Directory (CommunityDirectoryController).</summary>
            public const string GetCommunityDirectoryLetters = nameof(GetCommunityDirectoryLetters);

            /// <summary>Returns the directory listing choices of the caller's household (CommunityDirectoryController).</summary>
            public const string GetMyDirectoryListing = nameof(GetMyDirectoryListing);

            /// <summary>Saves the directory listing choices of the caller's household (CommunityDirectoryController).</summary>
            public const string SaveMyDirectoryListing = nameof(SaveMyDirectoryListing);

            /// <summary>Returns the "Who to contact for..." list of the caller's parish (CommunityDirectoryController).</summary>
            public const string GetDirectoryContacts = nameof(GetDirectoryContacts);

            /// <summary>Returns one "Who to contact for..." topic of the caller's parish (CommunityDirectoryController).</summary>
            public const string GetDirectoryContactById = nameof(GetDirectoryContactById);

            /// <summary>Returns the priests and staff a "Who to contact for..." topic may write to (CommunityDirectoryController).</summary>
            public const string GetDirectoryContactOptions = nameof(GetDirectoryContactOptions);

            /// <summary>Adds a "Who to contact for..." topic (CommunityDirectoryController).</summary>
            public const string SaveDirectoryContact = nameof(SaveDirectoryContact);

            /// <summary>Updates a "Who to contact for..." topic (CommunityDirectoryController).</summary>
            public const string UpdateDirectoryContact = nameof(UpdateDirectoryContact);

            /// <summary>Deletes a "Who to contact for..." topic (CommunityDirectoryController).</summary>
            public const string DeleteDirectoryContact = nameof(DeleteDirectoryContact);

            /// <summary>Lists the document categories of the parish (DocumentLibraryController).</summary>
            public const string GetDocumentCategories = nameof(GetDocumentCategories);

            /// <summary>Reads one document category of the parish (DocumentLibraryController).</summary>
            public const string GetDocumentCategory = nameof(GetDocumentCategory);

            /// <summary>Returns the active categories, the languages, the access modes and the statuses of the document form (DocumentLibraryController).</summary>
            public const string GetDocumentCategoryOptions = nameof(GetDocumentCategoryOptions);

            /// <summary>Adds a document category (DocumentLibraryController).</summary>
            public const string SaveDocumentCategory = nameof(SaveDocumentCategory);

            /// <summary>Updates a document category (DocumentLibraryController).</summary>
            public const string UpdateDocumentCategory = nameof(UpdateDocumentCategory);

            /// <summary>Deletes a document category without documents (DocumentLibraryController).</summary>
            public const string DeleteDocumentCategory = nameof(DeleteDocumentCategory);

            /// <summary>Lists the documents of the parish's Document Library (DocumentLibraryController).</summary>
            public const string GetLibraryDocuments = nameof(GetLibraryDocuments);

            /// <summary>Reads one document of the library with its current files and counts (DocumentLibraryController).</summary>
            public const string GetLibraryDocument = nameof(GetLibraryDocument);

            /// <summary>Returns one file of a library document inline, for the staff preview (DocumentLibraryController).</summary>
            public const string GetLibraryDocumentFile = nameof(GetLibraryDocumentFile);

            /// <summary>Adds a document with its first file (DocumentLibraryController).</summary>
            public const string SaveDocument = nameof(SaveDocument);

            /// <summary>Updates a document, and adds or replaces the file of one language (DocumentLibraryController).</summary>
            public const string UpdateDocument = nameof(UpdateDocument);

            /// <summary>Publishes or unpublishes a document (DocumentLibraryController).</summary>
            public const string SetDocumentStatus = nameof(SetDocumentStatus);

            /// <summary>Removes the current file of one language of a document (DocumentLibraryController).</summary>
            public const string RemoveDocumentFile = nameof(RemoveDocumentFile);

            /// <summary>Deletes a document (DocumentLibraryController).</summary>
            public const string DeleteDocument = nameof(DeleteDocument);

            /// <summary>Returns the categories with their document counts and the featured documents of the Documents Center (DocumentCenterController).</summary>
            public const string GetDocumentCenterSummary = nameof(GetDocumentCenterSummary);

            /// <summary>Lists the live documents of the parish for the Documents Center (DocumentCenterController).</summary>
            public const string GetCenterDocuments = nameof(GetCenterDocuments);

            /// <summary>Returns a live document's file inline for the preview (DocumentCenterController).</summary>
            public const string PreviewDocument = nameof(PreviewDocument);

            /// <summary>Returns a live View And Download document's file as a download (DocumentCenterController).</summary>
            public const string DownloadDocument = nameof(DownloadDocument);

            /// <summary>Lists the signed-in user's document downloads of the last 90 days (DocumentCenterController).</summary>
            public const string GetMyDownloads = nameof(GetMyDownloads);

            /// <summary>Adds a live document to the signed-in user's saved list (DocumentCenterController).</summary>
            public const string SaveCenterDocument = nameof(SaveCenterDocument);

            /// <summary>Removes a document from the signed-in user's saved list (DocumentCenterController).</summary>
            public const string UnsaveCenterDocument = nameof(UnsaveCenterDocument);

            /// <summary>Lists who previewed or downloaded a library document (DocumentLibraryController).</summary>
            public const string GetDocumentActivity = nameof(GetDocumentActivity);

            /// <summary>Returns the portal pages a Link document may open (DocumentLibraryController).</summary>
            public const string GetDocumentPortalPages = nameof(GetDocumentPortalPages);

            /// <summary>Returns the document activity report of a period (DocumentLibraryController).</summary>
            public const string GetDocumentActivityReport = nameof(GetDocumentActivityReport);

            /// <summary>Lists the published documents that expire in the next 30 days (DocumentLibraryController).</summary>
            public const string GetExpiringDocuments = nameof(GetExpiringDocuments);

            /// <summary>Lists the families of the parish for the audience picker of a document (DocumentLibraryController).</summary>
            public const string GetDocumentFamilies = nameof(GetDocumentFamilies);

            /// <summary>Returns the form fields of a PDF file of a document (DocumentLibraryController).</summary>
            public const string GetDocumentFormFields = nameof(GetDocumentFormFields);

            /// <summary>Returns the data keys a personalised PDF field can be mapped to (DocumentLibraryController).</summary>
            public const string GetPersonalisationKeys = nameof(GetPersonalisationKeys);

            /// <summary>Saves the field map of a PDF file of a personalised document (DocumentLibraryController).</summary>
            public const string SaveDocumentFieldMap = nameof(SaveDocumentFieldMap);

            /// <summary>Reads the fields of an Online Form document for the field editor (DocumentFormController).</summary>
            public const string GetDocumentForm = nameof(GetDocumentForm);

            /// <summary>Saves the fields of an Online Form document (DocumentFormController).</summary>
            public const string SaveDocumentForm = nameof(SaveDocumentForm);

            /// <summary>Lists the submissions of an Online Form document (DocumentFormController).</summary>
            public const string GetFormSubmissions = nameof(GetFormSubmissions);

            /// <summary>Reads one submission of an Online Form with its answers (DocumentFormController).</summary>
            public const string GetFormSubmission = nameof(GetFormSubmission);

            /// <summary>Marks a form submission as reviewed (DocumentFormController).</summary>
            public const string ReviewFormSubmission = nameof(ReviewFormSubmission);

            /// <summary>Exports the submissions of an Online Form as an Excel workbook (DocumentFormController).</summary>
            public const string ExportFormSubmissions = nameof(ExportFormSubmissions);

            /// <summary>Reads a live Online Form for the signed-in user to fill in (DocumentCenterController).</summary>
            public const string GetCenterForm = nameof(GetCenterForm);

            /// <summary>Submits the signed-in user's answers to a live Online Form (DocumentCenterController).</summary>
            public const string SubmitCenterForm = nameof(SubmitCenterForm);

            /// <summary>Lists the signed-in user's form submissions (DocumentCenterController).</summary>
            public const string GetMyFormSubmissions = nameof(GetMyFormSubmissions);
        }

        /// <summary>
        /// Action names of the Event service.
        /// </summary>
        public static class Event
        {
            /// <summary>Ends the session of the current token by putting it on the deny list (SessionController); for Event portal users and participants.</summary>
            public const string SignOut = nameof(SignOut);

            /// <summary>Signs an Event portal user in and issues the access token (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Signs an Event portal user in from the CFR app hub with a one-time launch code; anonymous (AuthenticationController).</summary>
            public const string AuthenticateLaunch = nameof(AuthenticateLaunch);

            /// <summary>Issues a new token for another role the signed-in user holds (AuthenticationController).</summary>
            public const string SwitchRole = nameof(SwitchRole);

            /// <summary>Returns the signed-in user, roles and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Sends a one-time password reset link to an account's e-mail; anonymous (AuthenticationController).</summary>
            public const string ForgotPassword = nameof(ForgotPassword);

            /// <summary>Sets a new password with the token of a reset link; anonymous (AuthenticationController).</summary>
            public const string ResetPassword = nameof(ResetPassword);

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

            /// <summary>Copies an event with its setup into a new upcoming event (EventController).</summary>
            public const string CopyEvent = nameof(CopyEvent);

            /// <summary>Archives an event: it leaves the lists and is read only until restored (EventController).</summary>
            public const string ArchiveEvent = nameof(ArchiveEvent);

            /// <summary>Restores an archived event (EventController).</summary>
            public const string RestoreEvent = nameof(RestoreEvent);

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

            /// <summary>Returns one page of the roles of the organisation (RoleController).</summary>
            public const string GetRoles = nameof(GetRoles);

            /// <summary>Returns one role of the organisation (RoleController).</summary>
            public const string GetRoleById = nameof(GetRoleById);

            /// <summary>Returns every role of the organisation for a pick list (RoleController).</summary>
            public const string GetRoleOptions = nameof(GetRoleOptions);

            /// <summary>Adds a role (RoleController).</summary>
            public const string SaveRole = nameof(SaveRole);

            /// <summary>Renames a role (RoleController).</summary>
            public const string UpdateRole = nameof(UpdateRole);

            /// <summary>Deletes a role (RoleController).</summary>
            public const string DeleteRole = nameof(DeleteRole);

            /// <summary>Returns the roles whose page rights can be edited (RoleRightController).</summary>
            public const string GetRoleRightRoles = nameof(GetRoleRightRoles);

            /// <summary>Returns the effective page rights of a role (RoleRightController).</summary>
            public const string GetRoleRights = nameof(GetRoleRights);

            /// <summary>Saves the page rights of a role (RoleRightController).</summary>
            public const string UpdateRoleRights = nameof(UpdateRoleRights);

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

            /// <summary>Returns the Sponsorship Type list of the organisation for the sponsor form (SponsorController).</summary>
            public const string GetSponsorshipTypes = nameof(GetSponsorshipTypes);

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

            /// <summary>Returns one page of the participant accounts that booked an event of the organization (ParticipantDirectoryController).</summary>
            public const string GetParticipants = nameof(GetParticipants);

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

            /// <summary>Turns the encrypted link of a public event back into its event identifier (PublicEventController).</summary>
            public const string ResolveLink = nameof(ResolveLink);

            /// <summary>Returns a public image of an event (PublicEventController).</summary>
            public const string GetEventFile = nameof(GetEventFile);

            /// <summary>Creates a participant account and signs it in (ParticipantAccountController).</summary>
            public const string SignUp = nameof(SignUp);

            /// <summary>Makes a new image captcha for the sign-up form (ParticipantAccountController).</summary>
            public const string GetCaptcha = nameof(GetCaptcha);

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

            /// <summary>Pays a booking that waits for payment with a card (ParticipantBookingController).</summary>
            public const string PayBooking = nameof(PayBooking);

            /// <summary>Returns one page of the notifications of the signed-in participant (ParticipantNotificationController).</summary>
            public const string GetNotifications = nameof(GetNotifications);

            /// <summary>Returns the unread count and the latest notifications (ParticipantNotificationController).</summary>
            public const string GetNotificationSummary = nameof(GetNotificationSummary);

            /// <summary>Marks a notification of the participant read (ParticipantNotificationController).</summary>
            public const string MarkNotificationRead = nameof(MarkNotificationRead);

            /// <summary>Returns one page of the orders (bookings) of an event (OrderController).</summary>
            public const string GetOrders = nameof(GetOrders);

            /// <summary>Cancels a booking of an event from the Orders page (OrderController).</summary>
            public const string CancelOrder = nameof(CancelOrder);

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

            /// <summary>Returns the figures of the staff dashboard of the parish (DashboardController).</summary>
            public const string GetDashboard = nameof(GetDashboard);

            /// <summary>Returns the events of the parish that overlap a window of dates for the calendar (DashboardController).</summary>
            public const string GetCalendar = nameof(GetCalendar);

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

            /// <summary>Sets the status of a checklist task: Not Started, In Progress or On Hold (ChecklistController).</summary>
            public const string SetTaskStatus = nameof(SetTaskStatus);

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

            /// <summary>Returns the people in charge of a public event (PublicEventController).</summary>
            public const string GetEventContacts = nameof(GetEventContacts);

            /// <summary>Returns the contacts picked for an event, for the event form (ContactController).</summary>
            public const string GetEventContactList = nameof(GetEventContactList);

            /// <summary>Replaces the contacts picked for an event (ContactController).</summary>
            public const string SaveEventContacts = nameof(SaveEventContacts);

            /// <summary>Returns one page of the staff users of the organisation (UserController).</summary>
            public const string GetUsers = nameof(GetUsers);

            /// <summary>Returns one staff user of the organisation (UserController).</summary>
            public const string GetUserById = nameof(GetUserById);

            /// <summary>Adds a staff user (UserController).</summary>
            public const string SaveUser = nameof(SaveUser);

            /// <summary>Updates the name and the phone of a staff user (UserController).</summary>
            public const string UpdateUser = nameof(UpdateUser);

            /// <summary>Sets the password of a staff user (UserController).</summary>
            public const string SetUserPassword = nameof(SetUserPassword);

            /// <summary>Deletes a staff user (UserController).</summary>
            public const string DeleteUser = nameof(DeleteUser);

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

            /// <summary>Returns one page of the donations of an event (DonationController of the Event service).</summary>
            public const string GetDonations = nameof(GetDonations);

            /// <summary>Returns one donation, or the blank form (DonationController of the Event service).</summary>
            public const string GetDonationById = nameof(GetDonationById);

            /// <summary>Returns one page of the pledges visitors made to an event (DonationController of the Event service).</summary>
            public const string GetPledges = nameof(GetPledges);

            /// <summary>Deletes a pledge a visitor made (DonationController of the Event service).</summary>
            public const string DeletePledge = nameof(DeletePledge);

            /// <summary>Records a pledge from the public event page, Donate Now (PublicEventController of the Event service).</summary>
            public const string Donate = nameof(Donate);

            /// <summary>Adds a donation to an event (DonationController of the Event service).</summary>
            public const string SaveDonation = nameof(SaveDonation);

            /// <summary>Updates a donation (DonationController of the Event service).</summary>
            public const string UpdateDonation = nameof(UpdateDonation);

            /// <summary>Deletes a donation (DonationController of the Event service).</summary>
            public const string DeleteDonation = nameof(DeleteDonation);

            /// <summary>Returns the in-kind items of an event (InKindItemController).</summary>
            public const string GetInKindItems = nameof(GetInKindItems);

            /// <summary>Returns one in-kind item (InKindItemController).</summary>
            public const string GetInKindItemById = nameof(GetInKindItemById);

            /// <summary>Adds an in-kind item to an event (InKindItemController).</summary>
            public const string SaveInKindItem = nameof(SaveInKindItem);

            /// <summary>Updates an in-kind item (InKindItemController).</summary>
            public const string UpdateInKindItem = nameof(UpdateInKindItem);

            /// <summary>Deletes an in-kind item without gifts (InKindItemController).</summary>
            public const string DeleteInKindItem = nameof(DeleteInKindItem);

            /// <summary>Activates or deactivates an in-kind item (InKindItemController).</summary>
            public const string SetInKindItemActive = nameof(SetInKindItemActive);

            /// <summary>Returns one page of the donor gifts of an in-kind item (InKindItemController).</summary>
            public const string GetInKindGifts = nameof(GetInKindGifts);

            /// <summary>Returns one donor gift (InKindItemController).</summary>
            public const string GetInKindGiftById = nameof(GetInKindGiftById);

            /// <summary>Adds a donor gift to an in-kind item (InKindItemController).</summary>
            public const string SaveInKindGift = nameof(SaveInKindGift);

            /// <summary>Updates a donor gift (InKindItemController).</summary>
            public const string UpdateInKindGift = nameof(UpdateInKindGift);

            /// <summary>Deletes a donor gift (InKindItemController).</summary>
            public const string DeleteInKindGift = nameof(DeleteInKindGift);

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

            /// <summary>Returns one page of the attendees who were sent a survey and have not answered it (SurveyController).</summary>
            public const string GetSurveyPending = nameof(GetSurveyPending);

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

            /// <summary>Deletes one question of a survey (SurveyController).</summary>
            public const string DeleteSurveyQuestion = nameof(DeleteSurveyQuestion);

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
            /// <summary>Signs a donor-app user in and issues the access token, or a token limited to choosing an organisation (AuthenticationController); anonymous.</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Signs a donor-app user in from the CFR app hub with a one-time launch code; anonymous (AuthenticationController).</summary>
            public const string AuthenticateLaunch = nameof(AuthenticateLaunch);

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

            /// <summary>Activates or deactivates a donor of the organisation (DonorController) or a donation category (CategoryController).</summary>
            public const string ChangeStatus = nameof(ChangeStatus);

            /// <summary>Stores a photo (DonorController, ProfileController).</summary>
            public const string UploadPhoto = nameof(UploadPhoto);

            /// <summary>Returns a photo as a file (DonorController, ProfileController).</summary>
            public const string GetPhoto = nameof(GetPhoto);

            /// <summary>Returns one page of the groups of the organisation (DonorController).</summary>
            public const string GetGroups = nameof(GetGroups);

            /// <summary>Returns the members of a group of the organisation (DonorController, InHandController).</summary>
            public const string GetGroupMembers = nameof(GetGroupMembers);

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

            /// <summary>Returns the default date range of a list's date filter (EventController, DonorController).</summary>
            public const string GetDateRange = nameof(GetDateRange);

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

            /// <summary>Returns the Make Donation form of an event or an organisation (GivingController).</summary>
            public const string GetDonationForm = nameof(GetDonationForm);

            /// <summary>Saves a one-time donation (and starts its payment) or a schedule with its instalments (GivingController).</summary>
            public const string SaveDonation = nameof(SaveDonation);

            /// <summary>Returns a schedule or money pledge of the caller for edit (GivingController).</summary>
            public const string GetSchedule = nameof(GetSchedule);

            /// <summary>Updates a schedule or money pledge of the caller in place (GivingController).</summary>
            public const string UpdateSchedule = nameof(UpdateSchedule);

            /// <summary>Stops a schedule of the caller from a date (GivingController).</summary>
            public const string StopSchedule = nameof(StopSchedule);

            /// <summary>Returns My Giving, Single Transaction (GivingController).</summary>
            public const string GetSingleGiving = nameof(GetSingleGiving);

            /// <summary>Returns My Giving, Recurring Transaction (GivingController).</summary>
            public const string GetRecurringGiving = nameof(GetRecurringGiving);

            /// <summary>Returns the caller's failed online donations or rejected cheques (GivingController).</summary>
            public const string GetFailedDonations = nameof(GetFailedDonations);

            /// <summary>Lists the caller's saved payment methods of an organisation (PaymentMethodController).</summary>
            public const string List = nameof(List);

            /// <summary>Makes one of the caller's saved payment methods the Primary one (PaymentMethodController).</summary>
            public const string SetPrimary = nameof(SetPrimary);

            /// <summary>Tells whether a donation of the Admin's organisation can be voided or refunded (PaymentController, Admin).</summary>
            public const string GetReversal = nameof(GetReversal);

            /// <summary>Voids a payment of the Admin's organisation before settlement (PaymentController, Admin).</summary>
            public const string Void = nameof(Void);

            /// <summary>Refunds a settled payment of the Admin's organisation in full (PaymentController, Admin).</summary>
            public const string Refund = nameof(Refund);

            /// <summary>Receives a MattMoney status update on the secret webhook path (PaymentController, anonymous).</summary>
            public const string Webhook = nameof(Webhook);

            /// <summary>Adds an event to the caller's wishlist (WishlistController).</summary>
            public const string Add = nameof(Add);

            /// <summary>Removes a row of the caller's wishlist (WishlistController).</summary>
            public const string Remove = nameof(Remove);

            /// <summary>Returns the number of rows of the caller's wishlist (WishlistController).</summary>
            public const string GetCount = nameof(GetCount);

            /// <summary>Pays rows of the caller's wishlist, each as a one-time donation charged through the payment gateway (WishlistController).</summary>
            public const string Pay = nameof(Pay);

            /// <summary>Returns one page of the event cards of the signed-in donor's organisations (EventDonorController).</summary>
            public const string GetEvents = nameof(GetEvents);

            /// <summary>Returns the details of an event the caller may see, with its images (EventDonorController).</summary>
            public const string GetEventDetails = nameof(GetEventDetails);

            /// <summary>Returns one page of the upcoming fund-raising events of the Admin's organisation (EventSettingController).</summary>
            public const string GetUpcoming = nameof(GetUpcoming);

            /// <summary>Returns one page of the Event Settings switches of the Admin's organisation (EventSettingController).</summary>
            public const string GetSettings = nameof(GetSettings);

            /// <summary>Saves the Event Settings switches of events of the Admin's organisation (EventSettingController).</summary>
            public const string SaveSettings = nameof(SaveSettings);

            /// <summary>Creates a share link of an event for Facebook or Twitter (EventShareController).</summary>
            public const string CreateLink = nameof(CreateLink);

            /// <summary>Shares an event by e-mail, one link per address; mail is off (EventShareController).</summary>
            public const string ShareByEmail = nameof(ShareByEmail);

            /// <summary>Shares an event to groups the caller has joined (EventShareController).</summary>
            public const string ShareToGroups = nameof(ShareToGroups);

            /// <summary>Returns one page of the events shared in the caller's joined groups (EventShareController).</summary>
            public const string GetGroupSharedEvents = nameof(GetGroupSharedEvents);

            /// <summary>Resolves a share link to the event and organisation names; anonymous (EventShareController).</summary>
            public const string Resolve = nameof(Resolve);

            /// <summary>Accepts a share link: records the referral and joins the event's organisation (EventShareController).</summary>
            public const string Accept = nameof(Accept);

            /// <summary>Returns the events of the signed-in donor's Invited Tree picker (EventTreeController).</summary>
            public const string GetInvitedEvents = nameof(GetInvitedEvents);

            /// <summary>Returns the Invited Tree of an event for the signed-in donor (EventTreeController).</summary>
            public const string GetInvitedTree = nameof(GetInvitedTree);

            /// <summary>Returns the events of the Giving Tree picker of the Admin's organisation (EventTreeController).</summary>
            public const string GetGivingTreeEvents = nameof(GetGivingTreeEvents);

            /// <summary>Returns the Giving Tree of an event of the Admin's organisation (EventTreeController).</summary>
            public const string GetGivingTree = nameof(GetGivingTree);

            /// <summary>Returns the signed-in donor's organisations with his feedback counts (FeedbackController).</summary>
            public const string GetMyOrganizations = nameof(GetMyOrganizations);

            /// <summary>Saves a record (FeedbackController: a donor's feedback; SurveyAnswerController: a donor's answers; SurveySettingController: the survey settings).</summary>
            public const string Save = nameof(Save);

            /// <summary>Returns one page of the donors with feedback to the Admin's organisation, with their counts (FeedbackController).</summary>
            public const string GetDonorSummary = nameof(GetDonorSummary);

            /// <summary>Returns a donor picker (FeedbackController: the donors who posted feedback; SurveyShareController: the donors a survey can be sent to).</summary>
            public const string GetDonors = nameof(GetDonors);

            /// <summary>Replies to a donor's feedback (FeedbackController).</summary>
            public const string Reply = nameof(Reply);

            /// <summary>Returns one page of the Admin organisation's events with answers to the default survey (SurveyController).</summary>
            public const string GetDefaultSurveyEvents = nameof(GetDefaultSurveyEvents);

            /// <summary>Returns the id of the default survey for the SuperAdmin (SurveyController).</summary>
            public const string GetDefault = nameof(GetDefault);

            /// <summary>Returns the survey offered to the signed-in donor for an event (SurveyAnswerController).</summary>
            public const string GetForEvent = nameof(GetForEvent);

            /// <summary>Returns the signed-in donor's answers of one survey and event (SurveyAnswerController).</summary>
            public const string GetMyAnswers = nameof(GetMyAnswers);

            /// <summary>Returns the surveys of the report picker (SurveyReportController).</summary>
            public const string GetSurveys = nameof(GetSurveys);

            /// <summary>Returns the summary of a survey: its questions with the answered counts and option percentages (SurveyReportController).</summary>
            public const string GetSummary = nameof(GetSummary);

            /// <summary>Returns one page of the respondents of a survey with their answers (SurveyReportController).</summary>
            public const string GetRespondents = nameof(GetRespondents);

            /// <summary>Returns the survey report as an Excel workbook (SurveyReportController).</summary>
            public const string Export = nameof(Export);

            /// <summary>Shares a survey with donors and groups (SurveyShareController).</summary>
            public const string Share = nameof(Share);

            /// <summary>Opens a survey share link for its recipient (SurveyShareController).</summary>
            public const string Open = nameof(Open);

            /// <summary>Returns the bounds of the Donor List range filters (DonorReportController).</summary>
            public const string GetFilters = nameof(GetFilters);

            /// <summary>Returns one page of the Top Donor List (DonorReportController).</summary>
            public const string GetTopDonors = nameof(GetTopDonors);

            /// <summary>Returns the Top Donor List as an Excel workbook (DonorReportController).</summary>
            public const string ExportTopDonors = nameof(ExportTopDonors);

            /// <summary>Returns one page of the Event Based Donation report (DonationReportController).</summary>
            public const string GetEventBased = nameof(GetEventBased);

            /// <summary>Returns the Event Based Donation report as an Excel workbook (DonationReportController).</summary>
            public const string ExportEventBased = nameof(ExportEventBased);

            /// <summary>Returns one page of the Organization Based Donation report (DonationReportController).</summary>
            public const string GetOrganizationBased = nameof(GetOrganizationBased);

            /// <summary>Returns the Organization Based Donation report as an Excel workbook (DonationReportController).</summary>
            public const string ExportOrganizationBased = nameof(ExportOrganizationBased);

            /// <summary>Returns one page of Donation By Family (DonationReportController).</summary>
            public const string GetFamily = nameof(GetFamily);

            /// <summary>Returns Donation By Family as an Excel workbook (DonationReportController).</summary>
            public const string ExportFamily = nameof(ExportFamily);

            /// <summary>Returns one page of Donation By Individuals (DonationReportController).</summary>
            public const string GetIndividual = nameof(GetIndividual);

            /// <summary>Returns Donation By Individuals as an Excel workbook (DonationReportController).</summary>
            public const string ExportIndividual = nameof(ExportIndividual);

            /// <summary>Returns the CFR sync status of an organisation (CfrSyncController).</summary>
            public const string GetCfrSyncStatus = nameof(GetCfrSyncStatus);

            /// <summary>Returns one page of the organisation and its users with their CFR status (CfrSyncController).</summary>
            public const string GetCfrSyncList = nameof(GetCfrSyncList);

            /// <summary>Turns Enable CFR on or off for an organisation (CfrSyncController).</summary>
            public const string UpdateCfrEnabled = nameof(UpdateCfrEnabled);

            /// <summary>Sends an organisation and its users to CFR (CfrSyncController).</summary>
            public const string RunCfrSync = nameof(RunCfrSync);

            /// <summary>Returns the Donor dashboard of the signed-in donor (DashboardController).</summary>
            public const string GetDonorDashboard = nameof(GetDonorDashboard);

            /// <summary>Returns the Admin dashboard of the token's organisation (DashboardController).</summary>
            public const string GetAdminDashboard = nameof(GetAdminDashboard);

            /// <summary>Returns the signed-in donor's unread group invitations of the notification bell (DashboardController).</summary>
            public const string GetNotifications = nameof(GetNotifications);
        }

        /// <summary>
        /// Action names of the Congregation microservice (the Congregation portal, RC10).
        /// </summary>
        public static class Congregation
        {
            /// <summary>Lists the seminaries of the signed-in owner (SeminaryController).</summary>
            public const string GetSeminaries = nameof(GetSeminaries);

            /// <summary>Returns one seminary of the signed-in owner (SeminaryController).</summary>
            public const string GetSeminary = nameof(GetSeminary);

            /// <summary>Returns the lists of the Add and Edit Seminary form (SeminaryController).</summary>
            public const string GetSeminaryOptions = nameof(GetSeminaryOptions);

            /// <summary>Adds a seminary with its first Administrator (SeminaryController).</summary>
            public const string SaveSeminary = nameof(SaveSeminary);

            /// <summary>Changes a seminary of the signed-in owner (SeminaryController).</summary>
            public const string UpdateSeminary = nameof(UpdateSeminary);

            /// <summary>Activates or deactivates a seminary of the signed-in owner (SeminaryController).</summary>
            public const string SetSeminaryStatus = nameof(SetSeminaryStatus);

            /// <summary>Changes the signed-in user's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Deactivates a Local Superior (UserController).</summary>
            public const string DeactivateUser = nameof(DeactivateUser);

            /// <summary>Deletes an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string DeleteAbsence = nameof(DeleteAbsence);

            /// <summary>Deletes an assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string DeleteAssignment = nameof(DeleteAssignment);

            /// <summary>Deletes a house of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string DeleteHouse = nameof(DeleteHouse);

            /// <summary>Unlinks a member from a congregation (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string DeleteMember = nameof(DeleteMember);

            /// <summary>Deletes a formation row of a member (FormationController).</summary>
            public const string DeleteMemberFormation = nameof(DeleteMemberFormation);

            /// <summary>Ends an assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string EndAssignment = nameof(EndAssignment);

            /// <summary>Starts the forgot-password flow for an e-mail; anonymous, always the same neutral answer (AuthenticationController).</summary>
            public const string ForgotPassword = nameof(ForgotPassword);

            /// <summary>Returns one absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string GetAbsence = nameof(GetAbsence);

            /// <summary>Returns the absence purposes, the countries and the diocese country (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string GetAbsenceOptions = nameof(GetAbsenceOptions);

            /// <summary>Returns one page of the absences of a congregation or a member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string GetAbsences = nameof(GetAbsences);

            /// <summary>Returns one assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string GetAssignment = nameof(GetAssignment);

            /// <summary>Returns one page of the assignments of a congregation or a member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string GetAssignments = nameof(GetAssignments);

            /// <summary>Returns one page of the temporary assignments ending soon or overdue (CongregationReportController; ReportController).</summary>
            public const string GetAssignmentsEnding = nameof(GetAssignmentsEnding);

            /// <summary>Returns one page of the members away now and overdue (CongregationReportController; ReportController).</summary>
            public const string GetAwayMembers = nameof(GetAwayMembers);

            /// <summary>Returns the dashboard of the signed-in user's diocese (DashboardController).</summary>
            public const string GetDashboard = nameof(GetDashboard);

            /// <summary>Returns one page of the members in formation of a congregation (MenCongregationFormation and WomenCongregationFormation controllers).</summary>
            public const string GetFormation = nameof(GetFormation);

            /// <summary>Returns the formation stages of the type (MenCongregationFormation and WomenCongregationFormation controllers).</summary>
            public const string GetFormationStageOptions = nameof(GetFormationStageOptions);

            /// <summary>Returns one house of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string GetHouse = nameof(GetHouse);

            /// <summary>Returns the house types and the houses of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string GetHouseOptions = nameof(GetHouseOptions);

            /// <summary>Returns one page of the houses of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string GetHouses = nameof(GetHouses);

            /// <summary>Returns one member of a congregation with the person summary (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string GetMember = nameof(GetMember);

            /// <summary>Returns the formation history of a congregation member (MenCongregationFormation and WomenCongregationFormation controllers).</summary>
            public const string GetMemberFormation = nameof(GetMemberFormation);

            /// <summary>Returns one page of the members of a congregation (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string GetMembers = nameof(GetMembers);

            /// <summary>Returns a page of parishes (ParishController); one page of the parish links of a congregation (MenCongregationParish and WomenCongregationParish controllers).</summary>
            public const string GetParishes = nameof(GetParishes);

            /// <summary>Returns one presence of the signed-in account's congregation (PresenceController).</summary>
            public const string GetPresence = nameof(GetPresence);

            /// <summary>Returns one page of the dioceses where the signed-in account's congregation is present (PresenceController).</summary>
            public const string GetPresences = nameof(GetPresences);

            /// <summary>Reads the profile of the signed-in user (ProfileController).</summary>
            public const string GetProfile = nameof(GetProfile);

            /// <summary>Returns the signed-in user, roles and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Returns one page of the congregation summary report (CongregationReportController; ReportController).</summary>
            public const string GetSummary = nameof(GetSummary);

            /// <summary>Returns the places, roles and countries of an assignment kind (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string GetTargetOptions = nameof(GetTargetOptions);

            /// <summary>Returns the active job roles of an institution for an assignment of kind Institution (AssignmentController).</summary>
            public const string GetJobRoleOptions = nameof(GetJobRoleOptions);

            /// <summary>Returns the moves of a member between dioceses (MemberController).</summary>
            public const string GetTransferHistory = nameof(GetTransferHistory);

            /// <summary>Returns one account a Provincial manages (UserController).</summary>
            public const string GetUser = nameof(GetUser);

            /// <summary>Returns one page of the accounts a Provincial manages (UserController).</summary>
            public const string GetUsers = nameof(GetUsers);

            /// <summary>Proposes a parish link, Pending until the diocese approves it (ParishController, Congregation portal, RC19).</summary>
            public const string ProposeParish = nameof(ProposeParish);

            /// <summary>Records the return of an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string RecordReturn = nameof(RecordReturn);

            /// <summary>Sets a new password with a reset-password token; anonymous (AuthenticationController).</summary>
            public const string ResetPassword = nameof(ResetPassword);

            /// <summary>Mails a new password reset link to a Local Superior (UserController).</summary>
            public const string ResetUserPassword = nameof(ResetUserPassword);

            /// <summary>Records an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string SaveAbsence = nameof(SaveAbsence);

            /// <summary>Adds an assignment to a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string SaveAssignment = nameof(SaveAssignment);

            /// <summary>Adds a house to a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string SaveHouse = nameof(SaveHouse);

            /// <summary>Adds an existing person to a congregation as a member (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string SaveMember = nameof(SaveMember);

            /// <summary>Adds or changes a formation row of a member (FormationController).</summary>
            public const string SaveMemberFormation = nameof(SaveMemberFormation);

            /// <summary>Invites a Local Superior of a house (UserController).</summary>
            public const string SaveUser = nameof(SaveUser);

            /// <summary>Signs a diocese user in and issues the access token (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Moves a member to the congregation's presence in another diocese (MemberController, Congregation portal, RC18).</summary>
            public const string TransferMember = nameof(TransferMember);

            /// <summary>Updates an absence of a congregation member (MenCongregationAbsence and WomenCongregationAbsence controllers).</summary>
            public const string UpdateAbsence = nameof(UpdateAbsence);

            /// <summary>Updates an assignment of a congregation member (MenCongregationAssignment and WomenCongregationAssignment controllers).</summary>
            public const string UpdateAssignment = nameof(UpdateAssignment);

            /// <summary>Updates a house of a congregation (MenCongregationHouse and WomenCongregationHouse controllers).</summary>
            public const string UpdateHouse = nameof(UpdateHouse);

            /// <summary>Updates the member fields of a congregation member (MenCongregationMember and WomenCongregationMember controllers).</summary>
            public const string UpdateMember = nameof(UpdateMember);

            /// <summary>Updates a Local Superior (UserController).</summary>
            public const string UpdateUser = nameof(UpdateUser);

            /// <summary>Get the institutions of the congregation (InstitutionController).</summary>
            public const string GetInstitutions = nameof(GetInstitutions);

            /// <summary>Returns one page of the Institutions report in the token's scope (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReport = nameof(GetInstitutionReport);

            /// <summary>Returns the counts of the Institutions card of the dashboard in the token's scope (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReportSummary = nameof(GetInstitutionReportSummary);

            /// <summary>Returns the Type and Located In Parish filters of the Institutions report (InstitutionReportController, Institutions phase IN4).</summary>
            public const string GetInstitutionReportOptions = nameof(GetInstitutionReportOptions);

            /// <summary>Returns one page of the Safe Environment Compliance report of the caller's institutions (InstitutionComplianceController, IN5).</summary>
            public const string GetInstitutionCompliance = nameof(GetInstitutionCompliance);

            /// <summary>Returns the totals of the Safe Environment Compliance report (InstitutionComplianceController, IN5).</summary>
            public const string GetInstitutionComplianceSummary = nameof(GetInstitutionComplianceSummary);

            /// <summary>Get an institution of the congregation (InstitutionController).</summary>
            public const string GetInstitution = nameof(GetInstitution);

            /// <summary>Get the institution options: types, parishes, owners (InstitutionController).</summary>
            public const string GetInstitutionOptions = nameof(GetInstitutionOptions);

            /// <summary>Get similar institution names in the diocese of a presence (InstitutionController).</summary>
            public const string GetSimilarInstitutions = nameof(GetSimilarInstitutions);

            /// <summary>Get the administrators of an institution (InstitutionController).</summary>
            public const string GetInstitutionAdministrators = nameof(GetInstitutionAdministrators);

            /// <summary>Add an institution owned by a presence (InstitutionController).</summary>
            public const string SaveInstitution = nameof(SaveInstitution);

            /// <summary>Update an institution (InstitutionController).</summary>
            public const string UpdateInstitution = nameof(UpdateInstitution);

            /// <summary>Close an institution (InstitutionController).</summary>
            public const string CloseInstitution = nameof(CloseInstitution);

            /// <summary>Reopen an institution (InstitutionController).</summary>
            public const string ReopenInstitution = nameof(ReopenInstitution);

            /// <summary>Revoke the Institution portal access of the Admin or of a staff member of an owned institution (InstitutionController, security review IN2).</summary>
            public const string RevokeInstitutionAdministrator = nameof(RevokeInstitutionAdministrator);

            /// <summary>Name a new Admin of an owned institution: the current one loses the access, the new one is invited (InstitutionController, security review IN2).</summary>
            public const string ReplaceInstitutionAdministrator = nameof(ReplaceInstitutionAdministrator);

            /// <summary>Delete an institution (InstitutionController).</summary>
            public const string DeleteInstitution = nameof(DeleteInstitution);

            /// <summary>Get the supporting parishes of an institution (InstitutionParishController).</summary>
            public const string GetSupportingParishes = nameof(GetSupportingParishes);

            /// <summary>Add a supporting parish (InstitutionParishController).</summary>
            public const string SaveSupportingParish = nameof(SaveSupportingParish);

            /// <summary>End a supporting parish (InstitutionParishController).</summary>
            public const string EndSupportingParish = nameof(EndSupportingParish);

            /// <summary>Delete a supporting parish (InstitutionParishController).</summary>
            public const string DeleteSupportingParish = nameof(DeleteSupportingParish);
        }

        /// <summary>
        /// Action names of the Report service.
        /// </summary>
        public static class Report
        {
        }

        /// <summary>
        /// Action names of the Institution service (the Institution portal, Institutions phase IN2).
        /// </summary>
        public static class Institution
        {
            /// <summary>Signs a CFR app hub launch in to the Institution portal; anonymous (AuthenticationController).</summary>
            public const string AuthenticateLaunch = nameof(AuthenticateLaunch);

            /// <summary>Changes the signed-in account's password (AuthenticationController).</summary>
            public const string ChangePassword = nameof(ChangePassword);

            /// <summary>Starts the forgot-password flow for an e-mail; anonymous, always the same neutral answer (AuthenticationController).</summary>
            public const string ForgotPassword = nameof(ForgotPassword);

            /// <summary>Returns the institutions the signed-in account may open: Choose Your Institution (AuthenticationController).</summary>
            public const string GetInstitutions = nameof(GetInstitutions);

            /// <summary>Returns the menu of the signed-in account in its institution (MenuController).</summary>
            public const string GetMenu = nameof(GetMenu);

            /// <summary>Returns the signed-in account's profile in its institution (ProfileController).</summary>
            public const string GetProfile = nameof(GetProfile);

            /// <summary>Returns the session of the signed-in account: user, role and menu (AuthenticationController).</summary>
            public const string GetSession = nameof(GetSession);

            /// <summary>Issues the token of the institution chosen on Choose Your Institution (AuthenticationController).</summary>
            public const string SelectInstitution = nameof(SelectInstitution);

            /// <summary>Sets a password with an invitation or forgot-password token; anonymous (AuthenticationController).</summary>
            public const string SetPassword = nameof(SetPassword);

            /// <summary>Signs an account in with e-mail and password; anonymous (AuthenticationController).</summary>
            public const string SignIn = nameof(SignIn);

            /// <summary>Updates the signed-in account's names (ProfileController).</summary>
            public const string UpdateProfile = nameof(UpdateProfile);

            /// <summary>Returns the institution of the token with its owner fields and supporting parishes (InstitutionController).</summary>
            public const string GetInstitutionProfile = nameof(GetInstitutionProfile);

            /// <summary>Returns the countries and states of the Institution Profile form (InstitutionController).</summary>
            public const string GetInstitutionOptions = nameof(GetInstitutionOptions);

            /// <summary>Returns the logo of the institution as an image (InstitutionController).</summary>
            public const string GetInstitutionLogo = nameof(GetInstitutionLogo);

            /// <summary>Saves the institution's own fields and logo (InstitutionController).</summary>
            public const string UpdateInstitutionProfile = nameof(UpdateInstitutionProfile);

            /// <summary>Returns one page of the institution's job roles (JobRoleController).</summary>
            public const string GetJobRoles = nameof(GetJobRoles);

            /// <summary>Returns one job role of the institution (JobRoleController).</summary>
            public const string GetJobRoleById = nameof(GetJobRoleById);

            /// <summary>Returns the institution's active job roles for the staff form (JobRoleController).</summary>
            public const string GetJobRoleOptions = nameof(GetJobRoleOptions);

            /// <summary>Returns the job role categories (JobRoleController).</summary>
            public const string GetJobRoleCategories = nameof(GetJobRoleCategories);

            /// <summary>Adds a job role to the institution (JobRoleController).</summary>
            public const string SaveJobRole = nameof(SaveJobRole);

            /// <summary>Changes a job role of the institution (JobRoleController).</summary>
            public const string UpdateJobRole = nameof(UpdateJobRole);

            /// <summary>Deletes a job role no current staff row holds (JobRoleController).</summary>
            public const string DeleteJobRole = nameof(DeleteJobRole);

            /// <summary>Returns one page of the institution's documents (InstitutionDocumentController).</summary>
            public const string GetDocuments = nameof(GetDocuments);

            /// <summary>Returns one document of the institution (InstitutionDocumentController).</summary>
            public const string GetDocumentById = nameof(GetDocumentById);

            /// <summary>Returns the document types (InstitutionDocumentController).</summary>
            public const string GetDocumentTypes = nameof(GetDocumentTypes);

            /// <summary>Returns the file of one document (InstitutionDocumentController).</summary>
            public const string GetDocumentFile = nameof(GetDocumentFile);

            /// <summary>Uploads a document of the institution (InstitutionDocumentController).</summary>
            public const string SaveDocument = nameof(SaveDocument);

            /// <summary>Changes the details of a document (InstitutionDocumentController).</summary>
            public const string UpdateDocument = nameof(UpdateDocument);

            /// <summary>Deletes a document and its file (InstitutionDocumentController).</summary>
            public const string DeleteDocument = nameof(DeleteDocument);

            /// <summary>Returns one page of the institution's staff (StaffController).</summary>
            public const string GetStaffList = nameof(GetStaffList);

            /// <summary>Returns one staff row and the person's role history (StaffController).</summary>
            public const string GetStaff = nameof(GetStaff);

            /// <summary>Searches the members, pastors or religious of the institution's diocese for the staff form (StaffController).</summary>
            public const string GetStaffPeople = nameof(GetStaffPeople);

            /// <summary>Adds a staff row (StaffController).</summary>
            public const string SaveStaff = nameof(SaveStaff);

            /// <summary>Updates a current staff row; a role change keeps the history (StaffController).</summary>
            public const string UpdateStaff = nameof(UpdateStaff);

            /// <summary>Ends a current staff row (StaffController).</summary>
            public const string EndStaff = nameof(EndStaff);

            /// <summary>Switches Can Sign In of a staff row on or off; Admin only (StaffController).</summary>
            public const string SetStaffSignIn = nameof(SetStaffSignIn);

            /// <summary>Marks or unmarks a staff row as Admin; Admin only (StaffController).</summary>
            public const string SetStaffAdmin = nameof(SetStaffAdmin);

            /// <summary>Deletes a staff row entered by mistake (StaffController).</summary>
            public const string DeleteStaff = nameof(DeleteStaff);

            /// <summary>Returns the Import Staff Excel template (StaffImportController).</summary>
            public const string GetStaffTemplate = nameof(GetStaffTemplate);

            /// <summary>Checks an Import Staff workbook without saving (StaffImportController).</summary>
            public const string ValidateStaffImport = nameof(ValidateStaffImport);

            /// <summary>Saves the valid rows of an Import Staff workbook and invites the Can Sign In rows (StaffImportController).</summary>
            public const string CommitStaffImport = nameof(CommitStaffImport);

            /// <summary>Returns the Access tab of a staff person; Admin only (StaffAccessController).</summary>
            public const string GetStaffAccess = nameof(GetStaffAccess);

            /// <summary>Saves the Access tab of a staff person; Admin only (StaffAccessController).</summary>
            public const string SaveStaffAccess = nameof(SaveStaffAccess);

            /// <summary>Returns the counts of the Institution portal dashboard (DashboardController).</summary>
            public const string GetDashboard = nameof(GetDashboard);

            /// <summary>Returns the safe-environment record and status of a staff person (SafeEnvironmentController, IN5).</summary>
            public const string GetSafeEnvironment = nameof(GetSafeEnvironment);

            /// <summary>Returns the copy of a safe-environment record (SafeEnvironmentController, IN5).</summary>
            public const string GetSafeEnvironmentFile = nameof(GetSafeEnvironmentFile);

            /// <summary>Adds the safe-environment record of a staff person (SafeEnvironmentController, IN5).</summary>
            public const string SaveSafeEnvironment = nameof(SaveSafeEnvironment);

            /// <summary>Changes a safe-environment record (SafeEnvironmentController, IN5).</summary>
            public const string UpdateSafeEnvironment = nameof(UpdateSafeEnvironment);

            /// <summary>Deletes a safe-environment record (SafeEnvironmentController, IN5).</summary>
            public const string DeleteSafeEnvironment = nameof(DeleteSafeEnvironment);

            /// <summary>Returns one page of the licences and certifications of a staff person (StaffCredentialController, IN5).</summary>
            public const string GetStaffCredentials = nameof(GetStaffCredentials);

            /// <summary>Returns one licence or certification (StaffCredentialController, IN5).</summary>
            public const string GetStaffCredentialById = nameof(GetStaffCredentialById);

            /// <summary>Returns the active credential types of a kind (StaffCredentialController, IN5).</summary>
            public const string GetCredentialTypes = nameof(GetCredentialTypes);

            /// <summary>Returns the copy of a licence or certification (StaffCredentialController, IN5).</summary>
            public const string GetStaffCredentialFile = nameof(GetStaffCredentialFile);

            /// <summary>Adds a licence or certification (StaffCredentialController, IN5).</summary>
            public const string SaveStaffCredential = nameof(SaveStaffCredential);

            /// <summary>Changes a licence or certification (StaffCredentialController, IN5).</summary>
            public const string UpdateStaffCredential = nameof(UpdateStaffCredential);

            /// <summary>Deletes a licence or certification (StaffCredentialController, IN5).</summary>
            public const string DeleteStaffCredential = nameof(DeleteStaffCredential);

            /// <summary>Returns the role history, years of service and milestone suggestions of a staff person (StaffRecognitionController, IN5).</summary>
            public const string GetServiceRecord = nameof(GetServiceRecord);

            /// <summary>Returns one page of the recognitions of a staff person (StaffRecognitionController, IN5).</summary>
            public const string GetStaffRecognitions = nameof(GetStaffRecognitions);

            /// <summary>Returns one recognition (StaffRecognitionController, IN5).</summary>
            public const string GetStaffRecognitionById = nameof(GetStaffRecognitionById);

            /// <summary>Adds a recognition (StaffRecognitionController, IN5).</summary>
            public const string SaveStaffRecognition = nameof(SaveStaffRecognition);

            /// <summary>Changes a recognition (StaffRecognitionController, IN5).</summary>
            public const string UpdateStaffRecognition = nameof(UpdateStaffRecognition);

            /// <summary>Deletes a recognition (StaffRecognitionController, IN5).</summary>
            public const string DeleteStaffRecognition = nameof(DeleteStaffRecognition);

            /// <summary>Returns the newest exit of a staff person and the person's current state (StaffExitController, IN5).</summary>
            public const string GetStaffExit = nameof(GetStaffExit);

            /// <summary>Returns the active exit reasons (StaffExitController, IN5).</summary>
            public const string GetExitReasons = nameof(GetExitReasons);

            /// <summary>Records an exit: ends the person's current staff rows and the login (StaffExitController, IN5).</summary>
            public const string SaveStaffExit = nameof(SaveStaffExit);

            /// <summary>Changes the reason, the rehire flag and the note of an exit (StaffExitController, IN5).</summary>
            public const string UpdateStaffExit = nameof(UpdateStaffExit);

            /// <summary>Returns one page of the Compliance Renewals list (ComplianceRenewalController, IN5).</summary>
            public const string GetComplianceRenewals = nameof(GetComplianceRenewals);

            /// <summary>Returns the counts of the Compliance Renewals dashboard card (ComplianceRenewalController, IN5).</summary>
            public const string GetComplianceSummary = nameof(GetComplianceSummary);
        }
    }
}
