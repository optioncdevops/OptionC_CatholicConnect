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
        /// Reads the right of the signed-in user's role on a feature of the Diocese menu, in the user's diocese (a diocese token).
        /// </summary>
        /// <remarks>
        /// Purpose: The access check of the certificate designer for a diocese template (diocese Report Settings, feature 76).
        /// Request Flow: IReportService -> IReportRepository.GetDioceseAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the signed-in user's diocese, user and role (UserContextData, never the request) and the feature; the procedure answers 0 for a
        /// user who is inactive, locked, of another diocese or without the role.
        /// Repository Interaction: Runs StoredProcedure.DioceseModuleRightGetAccess (Diocese.usp_ModuleRight_GetAccess, no ActionId) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 0 none, 1 Read/Write, 2 Read Only.
        /// </remarks>
        /// <param name="featureId">The feature (a DioceseFeature constant).</param>
        /// <returns>0 none, 1 Read/Write, 2 Read Only.</returns>
        public async Task<int> GetDioceseAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Report.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Report.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.DioceseModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads one baptism entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Baptism Certificate report.
        /// Request Flow: IReportService.GetBaptismCertificateReportAsync() -> IReportRepository.GetBaptismCertificateAsync() -> SQL Server.
        /// Validation Details: None; BaptismCertificateReportQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Passes the parish and role of the entry DTO (the signed-in user's, or the issuing parish and no role for a claimed ticket) and the user of UserContextData; the procedure reads the entry only in that parish,
        /// and only in the own family for a parishioner (role 10). The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row (with the file names of the parish logo and the parish priest's signature, which the service reads), so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.BaptismManage (Parish.usp_Baptism_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="selection">The baptism entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<BaptismCertificateReportResult?> GetBaptismCertificateAsync(CertificateEntryDTO selection)
        {
            ArgumentNullException.ThrowIfNull(selection);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, selection.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, selection.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, selection.Id, DbType.Int32);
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
                    entry.LogoFileName = parish.LogoFileName;
                    entry.PastorSignatureFileName = parish.PastorSignatureFileName;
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
        /// Business Logic: Passes the parish and role of the entry DTO (the signed-in user's, or the issuing parish and no role for a claimed ticket) and the user of UserContextData; the procedure reads the entry only in that parish,
        /// and only in the own family for a parishioner (role 10). The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row (with the file names of the parish logo and the parish priest's signature, which the service reads), so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.ConfirmationManage (Parish.usp_Confirmation_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="selection">The confirmation entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<ConfirmationCertificateReportResult?> GetConfirmationCertificateAsync(CertificateEntryDTO selection)
        {
            ArgumentNullException.ThrowIfNull(selection);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, selection.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, selection.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, selection.Id, DbType.Int32);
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
                    entry.LogoFileName = parish.LogoFileName;
                    entry.PastorSignatureFileName = parish.PastorSignatureFileName;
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
        /// Request Flow: IReportService.GetHolyCommunionCertificateReportAsync() -> IReportRepository.GetHolyCommunionCertificateAsync() -> SQL Server.
        /// Validation Details: None; CertificateReportQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Passes the parish and role of the entry DTO (the signed-in user's, or the issuing parish and no role for a claimed ticket) and the user of UserContextData; the procedure reads the entry only in that parish,
        /// and only in the own family for a parishioner (role 10). The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row (with the file names of the parish logo and the parish priest's signature, which the service reads), so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.EucharistManage (Parish.usp_Eucharist_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="selection">The first holy communion entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<HolyCommunionCertificateReportResult?> GetHolyCommunionCertificateAsync(CertificateEntryDTO selection)
        {
            ArgumentNullException.ThrowIfNull(selection);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, selection.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, selection.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, selection.Id, DbType.Int32);
            var certificate = await dapperHandler.QueryMultipleAsync(StoredProcedure.EucharistManage, parameters, async grid =>
            {
                var entry = await grid.ReadFirstOrDefaultAsync<HolyCommunionCertificateReportResult>();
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
                    entry.LogoFileName = parish.LogoFileName;
                    entry.PastorSignatureFileName = parish.PastorSignatureFileName;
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
        /// Business Logic: Passes the parish and role of the entry DTO (the signed-in user's, or the issuing parish and no role for a claimed ticket) and the user of UserContextData; the procedure reads the entry only in that parish,
        /// and for a parishioner (role 10) only when the groom or the bride is of the own family. The parish header of result set 2 (read as a CertificateBaseResult) is copied onto the entry row (with the file names of the parish logo and the parish priest's signature, which the service reads), so the report binds one flat row.
        /// Repository Interaction: Runs StoredProcedure.MatrimonyManage (Parish.usp_Matrimony_Manage) with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The certificate row, or null when the procedure finds no entry.
        /// </remarks>
        /// <param name="selection">The matrimony entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null.</returns>
        public async Task<MatrimonyCertificateReportResult?> GetMatrimonyCertificateAsync(CertificateEntryDTO selection)
        {
            ArgumentNullException.ThrowIfNull(selection);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, selection.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.RoleId, selection.RoleId, DbType.Int32);
            parameters.Add(Params.Report.Id, selection.Id, DbType.Int32);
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
                    entry.LogoFileName = parish.LogoFileName;
                    entry.PastorSignatureFileName = parish.PastorSignatureFileName;
                }

                return entry;
            }, CommandType.StoredProcedure);
            return certificate;
        }

        /// <summary>
        /// Reads the stored state of an active certificate template of the signed-in user's parish: its saved layout, or where an unsaved template starts from.
        /// </summary>
        /// <remarks>
        /// Purpose: The layout of a parish certificate template, for the viewer (printing) and the designer.
        /// Request Flow: IReportService.GetCertificateTemplateLayoutAsync() -> IReportRepository.GetCertificateTemplateLayoutAsync() -> SQL Server.
        /// Validation Details: None; LayoutFactory built the query from the report URL.
        /// Business Logic: Passes the parish from UserContextData (never the request), so a template of another parish, a built-in template (no parish) or a
        /// deleted one is not found.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage (Parish.usp_CertificateTemplate_Manage) with ActionId DefaultNumber.Five (layout)
        /// through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The template, or null.
        /// </remarks>
        /// <param name="query">The sacrament and the template code.</param>
        /// <returns>The template, or null.</returns>
        public async Task<CertificateTemplateLayoutResult?> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.SacramentType, query.SacramentType, DbType.Byte);
            parameters.Add(Params.Report.Code, query.Code, DbType.AnsiString, size: CertificateLayoutLimits.CodeMaxLength);
            var template = await dapperHandler.QueryFirstOrDefaultAsync<CertificateTemplateLayoutResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return template;
        }

        /// <summary>
        /// Reads the stored state of an active certificate template of the signed-in user's diocese: its saved layout, or where an unsaved template starts from.
        /// </summary>
        /// <remarks>
        /// Purpose: The layout of a diocese certificate template, for the designer of the diocese Report Settings page.
        /// Request Flow: IReportService.GetCertificateTemplateLayoutAsync() -> IReportRepository.GetDioceseCertificateTemplateLayoutAsync() -> SQL Server.
        /// Validation Details: None; LayoutFactory built the query from the report URL.
        /// Business Logic: Passes the diocese from UserContextData (never the request), so a template of another diocese, of a parish, a built-in template or a
        /// deleted one is not found.
        /// Repository Interaction: Runs StoredProcedure.DioceseCertificateTemplateManage (Diocese.usp_CertificateTemplate_Manage) with ActionId DefaultNumber.Three
        /// (layout) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The template, or null.
        /// </remarks>
        /// <param name="query">The sacrament and the template code.</param>
        /// <returns>The template, or null.</returns>
        public async Task<CertificateTemplateLayoutResult?> GetDioceseCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Report.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Report.SacramentType, query.SacramentType, DbType.Byte);
            parameters.Add(Params.Report.Code, query.Code, DbType.AnsiString, size: CertificateLayoutLimits.CodeMaxLength);
            var template = await dapperHandler.QueryFirstOrDefaultAsync<CertificateTemplateLayoutResult>(StoredProcedure.DioceseCertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return template;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the layout of an active certificate template of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the certificate designer.
        /// Request Flow: IReportService.SaveCertificateTemplateLayoutAsync() -> IReportRepository.SaveCertificateTemplateLayoutAsync() -> SQL Server.
        /// Validation Details: None here; CertificateLayoutDraftValidator accepted the design in the report storage before the service was called.
        /// Business Logic: Passes the parish and the updater from UserContextData (never the request); only an active template of the parish is changed.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage (Parish.usp_CertificateTemplate_Manage) with ActionId DefaultNumber.Six (save layout)
        /// through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 saved, 0 no such template.
        /// </remarks>
        /// <param name="input">The sacrament, the template code and the layout.</param>
        /// <returns>1 saved, 0 not found.</returns>
        public async Task<int> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.SacramentType, input.SacramentType, DbType.Byte);
            parameters.Add(Params.Report.Code, input.Code, DbType.AnsiString, size: CertificateLayoutLimits.CodeMaxLength);
            parameters.Add(Params.Report.Layout, input.Layout, DbType.Binary, size: -1);
            parameters.Add(Params.Report.UpdatedBy, userContext.UserId, DbType.Int32);
            int saved = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Saves the layout of an active certificate template of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the certificate designer for a diocese template.
        /// Request Flow: IReportService.SaveCertificateTemplateLayoutAsync() -> IReportRepository.SaveDioceseCertificateTemplateLayoutAsync() -> SQL Server.
        /// Validation Details: None here; CertificateLayoutDraftValidator accepted the design in the report storage before the service was called.
        /// Business Logic: Passes the diocese and the updater from UserContextData (never the request); only an active template of the diocese is changed.
        /// Repository Interaction: Runs StoredProcedure.DioceseCertificateTemplateManage (Diocese.usp_CertificateTemplate_Manage) with ActionId DefaultNumber.Four
        /// (save layout) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 saved, 0 no such template.
        /// </remarks>
        /// <param name="input">The sacrament, the template code and the layout.</param>
        /// <returns>1 saved, 0 not found.</returns>
        public async Task<int> SaveDioceseCertificateTemplateLayoutAsync(CertificateLayoutDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Report.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Report.SacramentType, input.SacramentType, DbType.Byte);
            parameters.Add(Params.Report.Code, input.Code, DbType.AnsiString, size: CertificateLayoutLimits.CodeMaxLength);
            parameters.Add(Params.Report.Layout, input.Layout, DbType.Binary, size: -1);
            parameters.Add(Params.Report.UpdatedBy, userContext.UserId, DbType.Int32);
            int saved = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.DioceseCertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Claims the single-use view ticket of a certificate a member views once (phase 16 step C, F9).
        /// </summary>
        /// <remarks>
        /// Purpose: Authorise one view of an approved certificate in the Report viewer.
        /// Request Flow: IReportService.GetTicketCertificateReportAsync() -> IReportRepository.ClaimCertificateTicketAsync() -> SQL Server.
        /// Validation Details: None; CertificateTicketQueryDTOValidator ran in the report storage before the service was called.
        /// Business Logic: Passes the ticket, the kind and the user of UserContextData; the procedure moves the certificate of that kind from Approved to Viewed
        /// with one conditional UPDATE (concurrent claims: one wins) and lets the same ticket of the same user refill the viewer for 10 minutes (not a first claim).
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Eleven (claim ticket) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome with the kind, the entry and the issuing parish.
        /// </remarks>
        /// <param name="query">The ticket and the kind of the report URL.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateTicketClaimResult> ClaimCertificateTicketAsync(CertificateTicketQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.TicketId, query.TicketId, DbType.Guid);
            parameters.Add(Params.Report.Kind, query.Kind, DbType.Byte);
            var claim = await dapperHandler.QuerySingleAsync<CertificateTicketClaimResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return claim;
        }

        /// <summary>
        /// Releases a claimed ticket after a failed render: the certificate goes back to Approved, so the member can view it again.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep a failed render from using up the member's one view (F9).
        /// Request Flow: IReportService.GetTicketCertificateReportAsync() -> IReportRepository.ReleaseCertificateTicketAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the certificate viewed with this ticket, by this user, within a minute of its first claim (a refill is never released).
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Twelve (release ticket) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 released, 0 nothing to release.
        /// </remarks>
        /// <param name="ticketId">The ticket.</param>
        /// <returns>1 released, 0 nothing to release.</returns>
        public async Task<int> ReleaseCertificateTicketAsync(Guid ticketId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Report.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Report.TicketId, ticketId, DbType.Guid);
            int released = await dapperHandler.QueryFirstOrDefaultAsync<int>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return released;
        }

        #endregion PUT Methods
    }
}
