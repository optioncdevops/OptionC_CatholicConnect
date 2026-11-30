namespace CatholicConnect.Report.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IReportRepository for the Report microservice.
    /// Infrastructure Responsibility:
    /// - Runs the existing procedures of the services that own the data (StoredProcedure) through IDapperHandler with the names of Params; the
    ///   Report service adds no procedure of its own. The signed-in user comes from UserContextData.
    /// </summary>
    /// <param name="dapperHandler">The Dapper handler on ConnectionStrings:ConnString.</param>
    /// <param name="userContext">The signed-in user of the request, built from the validated token.</param>
    public class ReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user's role on a feature of the Parish Acutis menu.
        /// </summary>
        /// <remarks>
        /// Purpose: The access check of a report built on Parish Acutis data.
        /// Request Flow: IReportService -> IReportRepository.GetAcutisAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the signed-in user and role (UserContextData, never the request) and the feature.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess (ParishAcutis.usp_ModuleRight_GetAccess, no ActionId) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 0 none (also for an inactive, locked or unknown user), 1 Read/Write, 2 Read Only.
        /// </remarks>
        /// <param name="featureId">The feature (an AcutisFeature constant).</param>
        /// <returns>0 none, 1 Read/Write, 2 Read Only.</returns>
        public async Task<int> GetAcutisAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Report.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads an Acutis account by e-mail and checks the typed password in SQL Server.
        /// </summary>
        /// <remarks>
        /// Purpose: The credential check of the Report Portal sign-in.
        /// Request Flow: IReportService.SignInPortalAsync() -> IReportRepository.GetPortalAccountAsync() -> SQL Server.
        /// Validation Details: None; the service refuses empty or over-long values before calling.
        /// Business Logic: The procedure finds a not-deleted Acutis account and compares the password with the encrypted one (dbo.fn_PasswordMatches);
        /// the password never comes back.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser (ParishAcutis.usp_Authentication_GetUser) with @Email and @Password through
        /// IDapperHandler.QueryMultipleAsync and reads only the first result set (the account); the menu set is left unread.
        /// Response Details: The account with PasswordMatches, IsActive and IsLocked, or null when no Acutis account has that e-mail.
        /// </remarks>
        /// <param name="input">The e-mail and password typed.</param>
        /// <returns>The account and the outcome of the password check, or null.</returns>
        public async Task<ReportPortalCredentialResult?> GetPortalAccountAsync(ReportPortalSignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.ReportPortal.Email, input.Email, DbType.String, size: ReportLimits.PortalEmailMaxLength);
            parameters.Add(Params.ReportPortal.Password, input.Password, DbType.String, size: ReportLimits.PortalPasswordMaxLength);
            var account = await dapperHandler.QueryMultipleAsync(StoredProcedure.AuthenticationGetUser, parameters, async grid => await grid.ReadFirstOrDefaultAsync<ReportPortalCredentialResult>(), CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads the rows of the Diocese List report.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the printed Diocese List: the same rows, filters and sort as the Parish Acutis "Diocese Details" list.
        /// Request Flow: IReportService.GetDioceseListReportAsync() -> IReportRepository.GetDioceseListReportAsync() -> SQL Server.
        /// Validation Details: None; DioceseListReportQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Asks for page 1 of ReportLimits.MaxRows rows with the filters as given; reads the rows and the total in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage (ParishAcutis.usp_Diocese_Manage) with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DioceseListReportDataResult (the columns the report does not show are not mapped).
        /// </remarks>
        /// <param name="query">The search, status and sort of the report.</param>
        /// <returns>The rows (at most ReportLimits.MaxRows) and the number of all matching rows.</returns>
        public async Task<DioceseListReportDataResult> GetDioceseListReportAsync(DioceseListReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, Constant.Paging.DefaultPageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, ReportLimits.MaxRows, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            parameters.Add(Params.Report.IsClosed, query.IsClosed, DbType.Boolean);
            var data = await dapperHandler.QueryMultipleAsync(StoredProcedure.DioceseManage, parameters, async grid => new DioceseListReportDataResult
            {
                Rows = [.. await grid.ReadAsync<DioceseListReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>()
            }, CommandType.StoredProcedure);
            return data;
        }

        /// <summary>
        /// Reads the right of the signed-in user's role on a feature of the Parish menu, in the user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The access check of a report built on Parish data.
        /// Request Flow: IReportService -> IReportRepository.GetParishAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the signed-in user's parish, user and role (UserContextData, never the request) and the feature; the procedure
        /// answers 0 for a user who is inactive, locked, of another parish or without the role.
        /// Repository Interaction: Runs StoredProcedure.ParishModuleRightGetAccess (Parish.usp_ModuleRight_GetAccess, no ActionId) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 0 none, 1 Read/Write, 2 Read Only.
        /// </remarks>
        /// <param name="featureId">The feature (a ParishFeature constant).</param>
        /// <returns>0 none, 1 Read/Write, 2 Read Only.</returns>
        public async Task<int> GetParishAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Report.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ParishModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads one baptism entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Baptism Certificate report.
        /// Request Flow: IReportService.GetBaptismCertificateReportAsync() -> IReportRepository.GetBaptismCertificateAsync() -> SQL Server.
        /// Validation Details: None; BaptismCertificateReportQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Passes the parish, user and role from UserContextData (never the request); the procedure reads the entry only in that parish,
        /// and only in the own family for a parishioner (role 10). The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row, so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.BaptismManage (Parish.usp_Baptism_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="id">The identifier of the baptism entry.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<BaptismCertificateReportResult?> GetBaptismCertificateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, id, DbType.Int32);
            var certificate = await dapperHandler.QueryMultipleAsync(StoredProcedure.BaptismManage, parameters, async grid =>
            {
                var entry = await grid.ReadFirstOrDefaultAsync<BaptismCertificateReportResult>();
                var parish = await grid.ReadFirstOrDefaultAsync<CertificateBaseResult>();
                if (entry is not null && parish is not null)
                {
                    entry.ParishName = parish.ParishName;
                    entry.AddressLine1 = parish.AddressLine1;
                    entry.AddressLine2 = parish.AddressLine2;
                    entry.City = parish.City;
                    entry.ZipCode = parish.ZipCode;
                    entry.DioceseName = parish.DioceseName;
                    entry.PastorName = parish.PastorName;
                }

                return entry;
            }, CommandType.StoredProcedure);
            return certificate;
        }

        /// <summary>
        /// Reads one confirmation entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Confirmation Certificate report.
        /// Request Flow: IReportService.GetConfirmationCertificateReportAsync() -> IReportRepository.GetConfirmationCertificateAsync() -> SQL Server.
        /// Validation Details: None; CertificateReportQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Passes the parish, user and role from UserContextData (never the request); the procedure reads the entry only in that parish,
        /// and only in the own family for a parishioner (role 10). The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row, so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.ConfirmationManage (Parish.usp_Confirmation_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="id">The identifier of the confirmation entry.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<ConfirmationCertificateReportResult?> GetConfirmationCertificateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, id, DbType.Int32);
            var certificate = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConfirmationManage, parameters, async grid =>
            {
                var entry = await grid.ReadFirstOrDefaultAsync<ConfirmationCertificateReportResult>();
                var parish = await grid.ReadFirstOrDefaultAsync<CertificateBaseResult>();
                if (entry is not null && parish is not null)
                {
                    entry.ParishName = parish.ParishName;
                    entry.AddressLine1 = parish.AddressLine1;
                    entry.AddressLine2 = parish.AddressLine2;
                    entry.City = parish.City;
                    entry.ZipCode = parish.ZipCode;
                    entry.DioceseName = parish.DioceseName;
                    entry.PastorName = parish.PastorName;
                }

                return entry;
            }, CommandType.StoredProcedure);
            return certificate;
        }

        /// <summary>
        /// Reads one first holy communion entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the First Holy Communion Certificate report.
        /// Request Flow: IReportService.GetEucharistCertificateReportAsync() -> IReportRepository.GetEucharistCertificateAsync() -> SQL Server.
        /// Validation Details: None; CertificateReportQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Passes the parish, user and role from UserContextData (never the request); the procedure reads the entry only in that parish,
        /// and only in the own family for a parishioner (role 10). The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row, so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.EucharistManage (Parish.usp_Eucharist_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="id">The identifier of the first holy communion entry.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<EucharistCertificateReportResult?> GetEucharistCertificateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, id, DbType.Int32);
            var certificate = await dapperHandler.QueryMultipleAsync(StoredProcedure.EucharistManage, parameters, async grid =>
            {
                var entry = await grid.ReadFirstOrDefaultAsync<EucharistCertificateReportResult>();
                var parish = await grid.ReadFirstOrDefaultAsync<CertificateBaseResult>();
                if (entry is not null && parish is not null)
                {
                    entry.ParishName = parish.ParishName;
                    entry.AddressLine1 = parish.AddressLine1;
                    entry.AddressLine2 = parish.AddressLine2;
                    entry.City = parish.City;
                    entry.ZipCode = parish.ZipCode;
                    entry.DioceseName = parish.DioceseName;
                    entry.PastorName = parish.PastorName;
                }

                return entry;
            }, CommandType.StoredProcedure);
            return certificate;
        }

        /// <summary>
        /// Reads one matrimony entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Holy Matrimony Certificate report.
        /// Request Flow: IReportService.GetMatrimonyCertificateReportAsync() -> IReportRepository.GetMatrimonyCertificateAsync() -> SQL Server.
        /// Validation Details: None; CertificateReportQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Passes the parish, user and role from UserContextData (never the request); the procedure reads the entry only in that parish,
        /// and for a parishioner (role 10) only when the groom or the bride is of the own family. The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row, so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.MatrimonyManage (Parish.usp_Matrimony_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="id">The identifier of the matrimony entry.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<MatrimonyCertificateReportResult?> GetMatrimonyCertificateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, id, DbType.Int32);
            var certificate = await dapperHandler.QueryMultipleAsync(StoredProcedure.MatrimonyManage, parameters, async grid =>
            {
                var entry = await grid.ReadFirstOrDefaultAsync<MatrimonyCertificateReportResult>();
                var parish = await grid.ReadFirstOrDefaultAsync<CertificateBaseResult>();
                if (entry is not null && parish is not null)
                {
                    entry.ParishName = parish.ParishName;
                    entry.AddressLine1 = parish.AddressLine1;
                    entry.AddressLine2 = parish.AddressLine2;
                    entry.City = parish.City;
                    entry.ZipCode = parish.ZipCode;
                    entry.DioceseName = parish.DioceseName;
                    entry.PastorName = parish.PastorName;
                }

                return entry;
            }, CommandType.StoredProcedure);
            return certificate;
        }

        #endregion GET Methods
    }
}
