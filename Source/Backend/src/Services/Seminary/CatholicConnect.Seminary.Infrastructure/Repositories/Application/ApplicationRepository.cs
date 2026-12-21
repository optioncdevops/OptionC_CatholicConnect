namespace CatholicConnect.Seminary.Infrastructure.Repositories.Application
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IApplicationRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Application_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class ApplicationRepository(IDapperHandler dapperHandler, UserContextData userContext): IApplicationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the applications of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admissions list.
        /// Request Flow: ApplicationService.GetListAsync() -> ApplicationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: ApplicationQueryDTOValidator ran before the action.
        /// Business Logic: The page values and the status filter are passed as given; filtering, paging, search and sort run in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<ApplicationListResult>> GetListAsync(ApplicationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicationManage, parameters, async grid => new PagedResult<ApplicationListResult> { Items = [.. await grid.ReadAsync<ApplicationListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the number of applications of the entered seminary, in all and by status.
        /// </summary>
        /// <remarks>
        /// Purpose: The counts beside the tabs of the Admissions list.
        /// Request Flow: ApplicationService.GetCountsAsync() -> ApplicationRepository.GetCountsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary of the token; the counting runs in SQL Server, deleted applications left out.
        /// Repository Interaction: Runs StoredProcedure.ApplicationCounts (one action, no ActionId) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: One row of counts; an empty row of zeros when the procedure returns none.
        /// </remarks>
        /// <returns>The counts.</returns>
        public async Task<ApplicationCountsResult> GetCountsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ApplicationCountsResult>(StoredProcedure.ApplicationCounts, parameters, CommandType.StoredProcedure) ?? new ApplicationCountsResult();
        }

        /// <summary>
        /// Reads one application of the entered seminary with its checklist and activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The application page.
        /// Request Flow: ApplicationService.GetByIdAsync() -> ApplicationRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary scope in SQL Server; CanDecide and CanSeeRestricted are worked out for the caller; the education JSON is read into rows (CommonMethods.DeserializeObject).
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (three result sets).
        /// Response Details: The application, or null.
        /// </remarks>
        /// <param name="id">The application.</param>
        /// <returns>The application, or null.</returns>
        public async Task<ApplicationDetailResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicationManage, parameters, async grid => await grid.ReadFirstOrDefaultAsync<ApplicationResult>() is { } application ? new ApplicationDetailResult { Application = application, Items = [.. await grid.ReadAsync<ApplicationItemResult>()], Activity = [.. await grid.ReadAsync<ApplicationActivityResult>()] } : null, CommandType.StoredProcedure);
            detail?.Application.Education = CommonMethods.DeserializeObject<List<EducationRowDTO>>(detail.Application.EducationJson) ?? [];
            return detail;
        }

        /// <summary>
        /// Reads the lists of the Admissions forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The sponsor, Formator and year level choices.
        /// Request Flow: ApplicationService.GetLookupsAsync() -> ApplicationRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Dioceses and men's congregations for every seminary, the owner of the entered seminary flagged IsOwner and each with its default Contact (script 646); the Formators and year levels of the entered seminary.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (six result sets since script 645: the countries and the states follow the academic year).
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<ApplicationLookupsResult> GetLookupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicationManage, parameters, async grid => new ApplicationLookupsResult { Sponsors = [.. await grid.ReadAsync<SponsorOptionResult>()], Formators = [.. await grid.ReadAsync<AdmissionOptionResult>()], YearLevels = [.. await grid.ReadAsync<YearLevelOptionResult>()], CurrentAcademicYear = await grid.ReadFirstOrDefaultAsync<string>(), Countries = [.. await grid.ReadAsync<AdmissionOptionResult>()], States = [.. await grid.ReadAsync<AdmissionStateOptionResult>()], Ethnicities = [.. await grid.ReadAsync<AdmissionOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the seminarians and applications of any seminary that may be the same person.
        /// </summary>
        /// <remarks>
        /// Purpose: The duplicate check of the Add Paper Application form.
        /// Request Flow: ApplicationService.GetDuplicatesAsync() -> ApplicationRepository.GetDuplicatesAsync() -> SQL Server.
        /// Validation Details: DuplicateQueryDTOValidator ran before the action.
        /// Business Logic: The names and the e-mail are trimmed; an empty e-mail is not compared.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Five through IDapperHandler.QueryAsync.
        /// Response Details: The rows.
        /// </remarks>
        /// <param name="query">The name, date of birth and e-mail.</param>
        /// <returns>The rows.</returns>
        public async Task<List<DuplicateResult>> GetDuplicatesAsync(DuplicateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.FirstName, query.FirstName.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, query.LastName.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.DateOfBirth, query.DateOfBirth, DbType.Date);
            parameters.Add(Params.Common.Email, string.IsNullOrWhiteSpace(query.Email) ? null : query.Email.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            return [.. await dapperHandler.QueryAsync<DuplicateResult>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the stored file of a document of the entered seminary, after the access check.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download.
        /// Request Flow: ApplicationService.GetDocumentAsync() -> ApplicationRepository.GetDocumentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller (for the Confidential Documents right and the audit row) and the seminary come from the token.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file names and the outcome (a missing row answers -6).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>The file names and the outcome.</returns>
        public async Task<DocumentFileResult> GetDocumentAsync(int documentId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.DocumentId, documentId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<DocumentFileResult>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure) ?? new DocumentFileResult { Result = AdmissionLimits.ResultNotFound };
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a paper application with its checklist.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Paper Application.
        /// Request Flow: ApplicationService.AddAsync() -> ApplicationRepository.AddAsync() -> SQL Server.
        /// Validation Details: ApplicationDTOValidator ran before the action.
        /// Business Logic: The seminary and CreatedBy come from the token; the texts are trimmed; the education rows travel as JSON (CommonMethods.SerializeObject).
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id.
        /// </remarks>
        /// <param name="input">The application.</param>
        /// <returns>The new id.</returns>
        public async Task<int> AddAsync(ApplicationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.MiddleName, input.MiddleName?.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Common.Email, input.Email?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.AddressLine, input.AddressLine?.Trim(), DbType.String, size: AdmissionLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City?.Trim(), DbType.String, size: AdmissionLimits.CityMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode.Trim(), DbType.String, size: AdmissionLimits.ZipCodeMaxLength);
            parameters.Add(Params.Application.HomeParish, input.HomeParish?.Trim(), DbType.String, size: AdmissionLimits.AddressMaxLength);
            parameters.Add(Params.Application.SponsorType, input.SponsorType, DbType.Byte);
            parameters.Add(Params.Application.SponsorId, input.SponsorId, DbType.Int32);
            parameters.Add(Params.Application.SponsorContact, input.SponsorContact?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.Path, input.Path, DbType.Byte);
            parameters.Add(Params.Application.StartYear, input.StartYear.Trim(), DbType.String, size: AdmissionLimits.StartYearMaxLength);
            parameters.Add(Params.Common.StageId, input.StageId, DbType.Byte);
            parameters.Add(Params.Application.StartStageReason, input.StartStageReason?.Trim(), DbType.String, size: AdmissionLimits.ReasonMaxLength);
            parameters.Add(Params.Application.PriorFormation, input.PriorFormation?.Trim(), DbType.String, size: AdmissionLimits.LongTextMaxLength);
            parameters.Add(Params.Application.EducationJson, input.Education.Count == 0 ? null : CommonMethods.SerializeObject(input.Education), DbType.String);
            parameters.Add(Params.Application.GuardianName, input.GuardianName?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.GuardianEmail, input.GuardianEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Application.GuardianPhone, input.GuardianPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.ParishCity, input.ParishCity?.Trim(), DbType.String, size: AdmissionLimits.CityMaxLength);
            parameters.Add(Params.Application.ParishPastor, input.ParishPastor?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.ParishPhone, input.ParishPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.FatherName, input.FatherName?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.FatherOccupation, input.FatherOccupation?.Trim(), DbType.String, size: AdmissionLimits.OccupationMaxLength);
            parameters.Add(Params.Application.FatherPhone, input.FatherPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.FatherEmail, input.FatherEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Application.MotherName, input.MotherName?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.MotherOccupation, input.MotherOccupation?.Trim(), DbType.String, size: AdmissionLimits.OccupationMaxLength);
            parameters.Add(Params.Application.MotherPhone, input.MotherPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.MotherEmail, input.MotherEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Application.IsUsCitizen, input.IsUsCitizen, DbType.Boolean);
            parameters.Add(Params.Application.OriginCountryId, input.OriginCountryId, DbType.Int32);
            parameters.Add(Params.Application.Ethnicity, input.Ethnicity?.Trim(), DbType.String, size: AdmissionLimits.OccupationMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a stored paper for one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: Attach a paper.
        /// Request Flow: ApplicationService.AttachDocumentAsync() -> ApplicationRepository.AttachDocumentAsync() -> SQL Server.
        /// Validation Details: ApplicationDocumentDTOValidator ran before the action; the service saved the file and found its type.
        /// Business Logic: The seminary, the caller (Confidential Documents right) and CreatedBy come from the token.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new document id, or a negative result code.
        /// </remarks>
        /// <param name="record">The row and the stored file.</param>
        /// <returns>The new document id, or a negative result code.</returns>
        public async Task<int> AttachDocumentAsync(ApplicationDocumentRecordDTO record)
        {
            ArgumentNullException.ThrowIfNull(record);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Application.ItemId, record.ItemId, DbType.Int32);
            parameters.Add(Params.Application.ExpiresOn, record.ExpiresOn, DbType.Date);
            parameters.Add(Params.Application.StoredFileName, record.StoredFileName, DbType.String, size: AdmissionLimits.FileNameMaxLength);
            parameters.Add(Params.Application.OriginalFileName, record.OriginalFileName, DbType.String, size: AdmissionLimits.FileNameMaxLength);
            parameters.Add(Params.Application.ContentType, record.ContentType, DbType.String, size: AdmissionLimits.ContentTypeMaxLength);
            parameters.Add(Params.Application.FileSize, record.FileSize, DbType.Int64);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of an open application of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Application.
        /// Request Flow: ApplicationService.UpdateAsync() -> ApplicationRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: ApplicationUpdateDTOValidator ran before the action.
        /// Business Logic: The seminary and UpdatedBy come from the token; the texts are trimmed; the education rows travel as JSON (CommonMethods.SerializeObject); the checklist, status and number are not changed.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Eleven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code (-6 not found, -10 closed, -12 state not of the country).
        /// </remarks>
        /// <param name="input">The application and its new details.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> UpdateAsync(ApplicationUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.MiddleName, input.MiddleName?.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName.Trim(), DbType.String, size: AdmissionLimits.NameMaxLength);
            parameters.Add(Params.Common.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Common.Email, input.Email?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.AddressLine, input.AddressLine?.Trim(), DbType.String, size: AdmissionLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City?.Trim(), DbType.String, size: AdmissionLimits.CityMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode.Trim(), DbType.String, size: AdmissionLimits.ZipCodeMaxLength);
            parameters.Add(Params.Application.HomeParish, input.HomeParish?.Trim(), DbType.String, size: AdmissionLimits.AddressMaxLength);
            parameters.Add(Params.Application.SponsorType, input.SponsorType, DbType.Byte);
            parameters.Add(Params.Application.SponsorId, input.SponsorId, DbType.Int32);
            parameters.Add(Params.Application.SponsorContact, input.SponsorContact?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.Path, input.Path, DbType.Byte);
            parameters.Add(Params.Application.StartYear, input.StartYear.Trim(), DbType.String, size: AdmissionLimits.StartYearMaxLength);
            parameters.Add(Params.Common.StageId, input.StageId, DbType.Byte);
            parameters.Add(Params.Application.StartStageReason, input.StartStageReason?.Trim(), DbType.String, size: AdmissionLimits.ReasonMaxLength);
            parameters.Add(Params.Application.PriorFormation, input.PriorFormation?.Trim(), DbType.String, size: AdmissionLimits.LongTextMaxLength);
            parameters.Add(Params.Application.EducationJson, input.Education.Count == 0 ? null : CommonMethods.SerializeObject(input.Education), DbType.String);
            parameters.Add(Params.Application.GuardianName, input.GuardianName?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.GuardianEmail, input.GuardianEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Application.GuardianPhone, input.GuardianPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.ParishCity, input.ParishCity?.Trim(), DbType.String, size: AdmissionLimits.CityMaxLength);
            parameters.Add(Params.Application.ParishPastor, input.ParishPastor?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.ParishPhone, input.ParishPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.FatherName, input.FatherName?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.FatherOccupation, input.FatherOccupation?.Trim(), DbType.String, size: AdmissionLimits.OccupationMaxLength);
            parameters.Add(Params.Application.FatherPhone, input.FatherPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.FatherEmail, input.FatherEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Application.MotherName, input.MotherName?.Trim(), DbType.String, size: AdmissionLimits.ContactMaxLength);
            parameters.Add(Params.Application.MotherOccupation, input.MotherOccupation?.Trim(), DbType.String, size: AdmissionLimits.OccupationMaxLength);
            parameters.Add(Params.Application.MotherPhone, input.MotherPhone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Application.MotherEmail, input.MotherEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Application.IsUsCitizen, input.IsUsCitizen, DbType.Boolean);
            parameters.Add(Params.Application.OriginCountryId, input.OriginCountryId, DbType.Int32);
            parameters.Add(Params.Application.Ethnicity, input.Ethnicity?.Trim(), DbType.String, size: AdmissionLimits.OccupationMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets the status, note and expiry of one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: The checklist.
        /// Request Flow: ApplicationService.UpdateItemAsync() -> ApplicationRepository.UpdateItemAsync() -> SQL Server.
        /// Validation Details: ChecklistItemDTOValidator ran before the action.
        /// Business Logic: The seminary, the caller (Confidential Documents right) and UpdatedBy come from the token.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Six through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new application status, or a negative result code.
        /// </remarks>
        /// <param name="input">The row and its values.</param>
        /// <returns>The new application status, or a negative result code.</returns>
        public async Task<int> UpdateItemAsync(ChecklistItemDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Application.ItemId, input.ItemId, DbType.Int32);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.Note, string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), DbType.String, size: AdmissionLimits.ReasonMaxLength);
            parameters.Add(Params.Application.ExpiresOn, input.ExpiresOn, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Accepts a Ready application: the seminarian record is created.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept.
        /// Request Flow: ApplicationService.AcceptAsync() -> ApplicationRepository.AcceptAsync() -> SQL Server.
        /// Validation Details: AcceptApplicationDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Nine through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new seminarian id, or a negative result code.
        /// </remarks>
        /// <param name="input">The application and the start.</param>
        /// <returns>The new seminarian id, or a negative result code.</returns>
        public async Task<int> AcceptAsync(AcceptApplicationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Common.StageId, input.StageId, DbType.Byte);
            parameters.Add(Params.Common.YearLevelId, input.YearLevelId, DbType.Int32);
            parameters.Add(Params.Common.FormatorStaffId, input.FormatorStaffId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Returns an open application to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Return.
        /// Request Flow: ApplicationService.ReturnAsync() -> ApplicationRepository.ReturnAsync() -> SQL Server.
        /// Validation Details: ReturnApplicationDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token; the reason is trimmed.
        /// Repository Interaction: Runs StoredProcedure.ApplicationManage with ActionId DefaultNumber.Ten through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The application and the reason.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> ReturnAsync(ReturnApplicationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Reason, input.Reason.Trim(), DbType.String, size: AdmissionLimits.LongTextMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
