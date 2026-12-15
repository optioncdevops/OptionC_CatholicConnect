namespace CatholicConnect.Report.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IReportService for the Report microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the report data: the signed-in user, the right (read from the database by the procedure, never from
    ///   the token or the request), the row limit and the logging.
    /// </summary>
    /// <param name="repository">The report data repository.</param>
    /// <param name="certificateImages">Reads the parish logo and the parish priest's signature of a certificate row from the shared folder.</param>
    /// <param name="userContext">The signed-in user of the request, built from the validated token.</param>
    /// <param name="logger">The logger of this service.</param>
    public class ReportService(IReportRepository repository, ICertificateImageService certificateImages, UserContextData userContext, ILogger<ReportService> logger): IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the row of the Baptism Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Baptism Certificate, opened from a row of the Parish "Baptism Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetBaptismCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetBaptismCertificateAsync().
        /// Validation Details: BaptismCertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Baptism Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the
        /// token's parish (and the own family for a parishioner), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.BaptismReport), then IReportRepository.GetBaptismCertificateAsync(), then ICertificateImageService.AttachImagesAsync() (the parish logo and the parish priest's signature; a missing picture is logged and left out, never an error).
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one BaptismCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetBaptismCertificateReportAsync(BaptismCertificateReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.BaptismReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.BaptismCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetBaptismCertificateAsync(new CertificateEntryDTO { Id = query.Id, ParishId = userContext.ParishId, RoleId = userContext.RoleId });
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        await certificateImages.AttachImagesAsync(certificate);
                        result.ResultData = new List<BaptismCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetBaptismCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the row of the Confirmation Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Confirmation Certificate, opened from a row of the Parish "Confirmation Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetConfirmationCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetConfirmationCertificateAsync().
        /// Validation Details: CertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Confirmation Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the token's parish (and the own family for a parishioner), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.ConfirmationReport), then IReportRepository.GetConfirmationCertificateAsync(), then ICertificateImageService.AttachImagesAsync() (the parish logo and the parish priest's signature; a missing picture is logged and left out, never an error).
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one ConfirmationCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetConfirmationCertificateReportAsync(CertificateReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.ConfirmationReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.ConfirmationCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetConfirmationCertificateAsync(new CertificateEntryDTO { Id = query.Id, ParishId = userContext.ParishId, RoleId = userContext.RoleId });
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        await certificateImages.AttachImagesAsync(certificate);
                        result.ResultData = new List<ConfirmationCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetConfirmationCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the row of the First Holy Communion Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the First Holy Communion Certificate, opened from a row of the Parish "Holy Eucharist Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetHolyCommunionCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetHolyCommunionCertificateAsync().
        /// Validation Details: CertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Holy Eucharist Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the token's parish (and the own family for a parishioner), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.EucharistReport), then IReportRepository.GetHolyCommunionCertificateAsync(), then ICertificateImageService.AttachImagesAsync() (the parish logo and the parish priest's signature; a missing picture is logged and left out, never an error).
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one HolyCommunionCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetHolyCommunionCertificateReportAsync(CertificateReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.EucharistReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.HolyCommunionCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetHolyCommunionCertificateAsync(new CertificateEntryDTO { Id = query.Id, ParishId = userContext.ParishId, RoleId = userContext.RoleId });
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        await certificateImages.AttachImagesAsync(certificate);
                        result.ResultData = new List<HolyCommunionCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetHolyCommunionCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the row of the Holy Matrimony Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Holy Matrimony Certificate, opened from a row of the Parish "Matrimony Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetMatrimonyCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetMatrimonyCertificateAsync().
        /// Validation Details: CertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Matrimony Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the token's parish (and, for a parishioner, only when the groom or the bride is of the own family), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.MatrimonyReport), then IReportRepository.GetMatrimonyCertificateAsync(), then ICertificateImageService.AttachImagesAsync() (the parish logo and the parish priest's signature; a missing picture is logged and left out, never an error).
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one MatrimonyCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetMatrimonyCertificateReportAsync(CertificateReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.MatrimonyReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.MatrimonyCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetMatrimonyCertificateAsync(new CertificateEntryDTO { Id = query.Id, ParishId = userContext.ParishId, RoleId = userContext.RoleId });
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        await certificateImages.AttachImagesAsync(certificate);
                        result.ResultData = new List<MatrimonyCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetMatrimonyCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the stored state of a certificate template of the signed-in user's parish or diocese (its saved layout, or where an unsaved template starts from).
        /// </summary>
        /// <remarks>
        /// Purpose: The layout of a parish or diocese certificate template, which the report storage gives the viewer (a certificate printed in that template) and the designer.
        /// Request Flow: ViewerLayoutStore.GetDataAsync() or CertificateDesignerController.GetDesignerModel() -> ReportService.GetCertificateTemplateLayoutAsync() ->
        /// IReportRepository.GetCertificateTemplateLayoutAsync() (a parish token) or GetDioceseCertificateTemplateLayoutAsync() (a diocese token, no parish).
        /// Validation Details: LayoutFactory built the query from the report URL; the request must carry a user of a parish or a diocese.
        /// Business Logic: A parish token reads the template of its parish or of its parish's diocese (script 925: a parish prints with a diocese template); a
        /// diocese token (no parish) reads only a template of its diocese. A code of another parish or diocese, a built-in code or a deleted template answers NotFound.
        /// The layout holds no personal data; the certificate's entry is still checked by the certificate's own right when the viewer fills it.
        /// Repository Interaction: Calls IReportRepository.GetCertificateTemplateLayoutAsync() or GetDioceseCertificateTemplateLayoutAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the CertificateTemplateLayoutResult; UnAuthorized; Forbidden (no parish and no diocese, logged);
        /// NotFound with ReportMessages.CertificateTemplateNotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The sacrament and the template code of the report URL.</param>
        /// <returns>ResultArgs holding a CertificateTemplateLayoutResult on success.</returns>
        public async Task<ResultArgs> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.ParishId <= 0 && userContext.DioceseId <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.CertificateTemplateLayoutDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var template = userContext.ParishId > 0 ? await repository.GetCertificateTemplateLayoutAsync(query) : await repository.GetDioceseCertificateTemplateLayoutAsync(query);
                    if (template is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ReportMessages.CertificateTemplateNotFound;
                    }
                    else
                    {
                        result.ResultData = template;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetCertificateTemplateLayoutFailed, query.Code, query.SacramentType, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks that the signed-in user may design the certificate templates of the parish or of the diocese (Read/Write on Report Settings).
        /// </summary>
        /// <remarks>
        /// Purpose: The gate of the certificate designer: CertificateDesignerController builds the designer only after this answers Success.
        /// Request Flow: CertificateDesignerController.GetDesignerModel() -> ReportService.GetCertificateDesignerAccessAsync() -> IReportRepository.GetParishAccessRightAsync()
        /// (a parish token) or IReportRepository.GetDioceseAccessRightAsync() (a diocese token, no parish).
        /// Validation Details: The request must carry a user of a parish or a diocese.
        /// Business Logic: A parish token: the role's right on the Parish "Report Settings" feature (127); a diocese token: the role's right on the Diocese "Report
        /// Settings" feature (76, script 925). The right is read fresh from the database (never the token); only Read/Write may design, the same right the Report
        /// Settings page needs to create a template.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.ReportSettings) or GetDioceseAccessRightAsync(DioceseFeature.ReportSettings).
        /// Response Details: Success with "Success"; UnAuthorized; Forbidden (no parish and no diocese, or not Read/Write, logged); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> GetCertificateDesignerAccessAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.ParishId > 0 ? await repository.GetParishAccessRightAsync(ParishFeature.ReportSettings) != ParishAccessRight.ReadWrite : userContext.DioceseId <= 0 || await repository.GetDioceseAccessRightAsync(DioceseFeature.ReportSettings) != DioceseAccessRight.ReadWrite)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.CertificateDesignerDenied, userContext.UserId, userContext.RoleId, userContext.ParishId, userContext.DioceseId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetCertificateDesignerAccessFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the certificate a member views once through a single-use ticket (phase 16 step C, F9).
        /// </summary>
        /// <remarks>
        /// Purpose: The data of a certificate opened from View Certificate of the member's Certificate Requests page (report URL with "ticket=").
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetTicketCertificateReportAsync() -> IReportRepository.ClaimCertificateTicketAsync(),
        /// the certificate read of the kind, and IReportRepository.ReleaseCertificateTicketAsync() when the read fails.
        /// Validation Details: CertificateTicketQueryDTOValidator ran in the report storage; the request must carry a user. No Parish report right is checked: the
        /// claimed ticket is the authorisation, for this user and this one certificate.
        /// Business Logic: Claims the ticket for the kind of the report URL (the certificate goes from Approved to Viewed; a ticket of another kind is refused by the
        /// procedure). The entry is read for its issuing parish with no role, so the header, logo and signature are the issuing parish's. A failure after a FIRST
        /// claim releases it, so a failed render does not use up the member's one view; a refill of an open viewer is never released (no second view).
        /// Repository Interaction: Calls IReportRepository.ClaimCertificateTicketAsync(), GetBaptismCertificateAsync() / GetHolyCommunionCertificateAsync() /
        /// GetConfirmationCertificateAsync() / GetMatrimonyCertificateAsync(), and ReleaseCertificateTicketAsync().
        /// Response Details: Success with the one-row list of the kind; UnAuthorized; Forbidden (the ticket is refused); NotFound (released); InternalServerError (logged, released).
        /// </remarks>
        /// <param name="query">The ticket and the kind of the report URL.</param>
        /// <returns>ResultArgs containing a one-row list of the certificate of the kind.</returns>
        public async Task<ResultArgs> GetTicketCertificateReportAsync(CertificateTicketQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            bool claimed = false;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var claim = await repository.ClaimCertificateTicketAsync(query);
                    if (claim.Result <= 0 || claim.EntryId is null || claim.IssuingParishId is null)
                    {
                        AppLogger.LogWarning(logger, null, ReportLogMessages.CertificateTicketRefused, userContext.UserId, userContext.ParishId);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ReportMessages.CertificateTicketInvalid;
                    }
                    else
                    {
                        claimed = claim.IsFirstClaim;
                        var selection = new CertificateEntryDTO { Id = claim.EntryId.Value, ParishId = claim.IssuingParishId.Value };
                        CertificateBaseResult? certificate = claim.Kind != query.Kind ? null : query.Kind switch
                        {
                            CertificateKind.Baptism => await repository.GetBaptismCertificateAsync(selection),
                            CertificateKind.HolyCommunion => await repository.GetHolyCommunionCertificateAsync(selection),
                            CertificateKind.Confirmation => await repository.GetConfirmationCertificateAsync(selection),
                            CertificateKind.Matrimony => await repository.GetMatrimonyCertificateAsync(selection),
                            _ => null
                        };
                        if (certificate is null)
                        {
                            if (claimed)
                            {
                                await repository.ReleaseCertificateTicketAsync(query.TicketId);
                            }

                            claimed = false;
                            result.StatusCode = ErrorCodes.NotFound;
                            result.StatusMessage = ErrorMessages.NoRecordFound;
                        }
                        else
                        {
                            await certificateImages.AttachImagesAsync(certificate);
                            result.ResultData = certificate switch
                            {
                                BaptismCertificateReportResult baptism => new List<BaptismCertificateReportResult> { baptism },
                                HolyCommunionCertificateReportResult holyCommunion => new List<HolyCommunionCertificateReportResult> { holyCommunion },
                                ConfirmationCertificateReportResult confirmation => new List<ConfirmationCertificateReportResult> { confirmation },
                                MatrimonyCertificateReportResult matrimony => new List<MatrimonyCertificateReportResult> { matrimony },
                                _ => null
                            };
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetTicketCertificateReportFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                if (claimed)
                {
                    try
                    {
                        await repository.ReleaseCertificateTicketAsync(query.TicketId);
                    }
                    catch (Exception releaseEx)
                    {
                        AppLogger.LogError(logger, releaseEx, ReportLogMessages.ReleaseCertificateTicketFailed, userContext.UserId);
                    }
                }
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the layout of a certificate template of the signed-in user's parish or diocese (the designer's Save).
        /// </summary>
        /// <remarks>
        /// Purpose: Store the design a user saved in the certificate designer.
        /// Request Flow: ViewerLayoutStore.SetDataAsync() -> ReportService.SaveCertificateTemplateLayoutAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.SaveCertificateTemplateLayoutAsync().
        /// Validation Details: CertificateLayoutDraftValidator accepted the design in the report storage (controls, data, scripts, links, fields, size); the request
        /// must carry a user of a parish.
        /// Business Logic: Only Read/Write on the "Report Settings" feature (Parish 127 for a parish token, Diocese 76 for a diocese token; read fresh from the
        /// database) may save, checked before anything is written; only an active template of the token's own parish or diocese is changed (a parish never saves
        /// a diocese template it prints with), so a deleted template or a code of another parish or diocese answers NotFound. UpdatedBy is the signed-in user.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.ReportSettings) then SaveCertificateTemplateLayoutAsync(), or
        /// GetDioceseAccessRightAsync(DioceseFeature.ReportSettings) then SaveDioceseCertificateTemplateLayoutAsync().
        /// Response Details: Success "Updated Successfully."; UnAuthorized; Forbidden (logged); NotFound with ReportMessages.CertificateTemplateNotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sacrament, the template code and the validated layout.</param>
        /// <returns>ResultArgs with the API's message.</returns>
        public async Task<ResultArgs> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.ParishId > 0 ? await repository.GetParishAccessRightAsync(ParishFeature.ReportSettings) != ParishAccessRight.ReadWrite : userContext.DioceseId <= 0 || await repository.GetDioceseAccessRightAsync(DioceseFeature.ReportSettings) != DioceseAccessRight.ReadWrite)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.CertificateDesignerDenied, userContext.UserId, userContext.RoleId, userContext.ParishId, userContext.DioceseId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else if ((userContext.ParishId > 0 ? await repository.SaveCertificateTemplateLayoutAsync(input) : await repository.SaveDioceseCertificateTemplateLayoutAsync(input)) <= 0)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ReportMessages.CertificateTemplateNotFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.SaveCertificateTemplateLayoutFailed, input.Code, input.SacramentType, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
