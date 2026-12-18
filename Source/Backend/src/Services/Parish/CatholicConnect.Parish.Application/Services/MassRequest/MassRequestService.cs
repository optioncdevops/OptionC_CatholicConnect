namespace CatholicConnect.Parish.Application.Services.MassRequest
{
    /// <summary>
    /// Business-logic implementation of IMassRequestService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the mass requests and of report 75, maps the typed procedure outcomes to catalog messages and explicit status codes,
    ///   refuses the decisions and the member lookup to a parishioner of role 10, sends the decision mail through the shared mail service (off until
    ///   SMTPMailConfig:SendMailFlag is 1) and logs failures; the parish, the caller and the role are the token's, never values of the request (the legacy chose
    ///   the admin or member view in the browser, MR-1).
    /// </summary>
    public class MassRequestService(IMassRequestRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, ISmtpMailService mailService, UserContextData userContext, ILogger<MassRequestService> logger): IMassRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass Requests list (staff: the parish's requests; role 10: the own requests).
        /// Request Flow: MassRequestController.GetMassRequests() -> MassRequestService.GetMassRequestsAsync() -> IMassRequestRepository.GetListAsync().
        /// Validation Details: MassRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure narrows a caller of role 10 to the own member's requests.
        /// Repository Interaction: Calls IMassRequestRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMassRequestsAsync(MassRequestQueryDTO query)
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
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassRequestsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the view of a request.
        /// Request Flow: MassRequestController.GetMassRequest() -> MassRequestService.GetMassRequestAsync() -> IMassRequestRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user; an id of 0 or less is not found.
        /// Business Logic: A request of another parish, a deleted one, or for role 10 another member's request is not found.
        /// Repository Interaction: Calls IMassRequestRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the request; NotFound with "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>ResultArgs containing the request.</returns>
        public async Task<ResultArgs> GetMassRequestAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var row = id > 0 ? await repository.GetByIdAsync(id) : null;
                    (result.StatusCode, result.StatusMessage) = row is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassRequestsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the form.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the mass request form and the choice of the member view.
        /// Request Flow: MassRequestController.GetMassRequestOptions() -> MassRequestService.GetOptionsAsync() -> IMassRequestRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: IsMemberView is true when the active role of the token is 10 (Member): the frontend shows the own requests and the simpler form; the
        /// server applies the same rule on every action, so the flag is a convenience, not a permission.
        /// Repository Interaction: Calls IMassRequestRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var options = await repository.GetOptionsAsync();
                    options.IsMemberView = userContext.RoleId == ParishRoleIds.Member;
                    result.ResultData = options;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassRequestsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members a request can be made for.
        /// </summary>
        /// <remarks>
        /// Purpose: The member picker of the staff form.
        /// Request Flow: MassRequestController.SearchMassRequestMembers() -> MassRequestService.SearchMembersAsync() -> IMassRequestRepository.SearchMembersAsync().
        /// Validation Details: MassRequestMemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A caller of role 10 is refused (Forbidden): a parishioner asks for the own member only and may not search the parish's members.
        /// Repository Interaction: Calls IMassRequestRepository.SearchMembersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> SearchMembersAsync(MassRequestMemberQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.SearchMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassRequestsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the mass request report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass Request Report page (feature 75); the legacy procedure ignored the parish and listed every parish's requests.
        /// Request Flow: MassRequestReportController.GetMassRequestReport() -> MassRequestService.GetReportAsync() -> IMassRequestRepository.GetListAsync().
        /// Validation Details: MassRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The rows of the list action, scoped to the parish (and, should a role 10 caller hold the right, to the own requests).
        /// Repository Interaction: Calls IMassRequestRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReportAsync(MassRequestQueryDTO query)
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
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MassRequestReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns every row of the mass request report with the parish letterhead.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Mass Request Report page.
        /// Request Flow: MassRequestReportController.PrintMassRequestReport() -> MassRequestService.PrintReportAsync() -> IMassRequestRepository.GetListAsync(),
        /// IReportRepository.GetHeaderAsync().
        /// Validation Details: MassRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads page 1 of ReportLimits.PrintRowsMax rows; more rows than that are refused (UnprocessableEntity) so the browser never prints a
        /// truncated report; the filter lines name the request date range, the status, the church and the search; the parish logo is attached when its file exists.
        /// Repository Interaction: Calls IMassRequestRepository.GetListAsync() and IReportRepository.GetHeaderAsync(); IFileHandlerService.AttachLogoAsync().
        /// Response Details: Success with the ReportPrintResult; UnprocessableEntity "Too Many Rows To Print. Narrow The Filters Or Export To Excel."; NotFound
        /// (no parish letterhead); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the print payload.</returns>
        public async Task<ResultArgs> PrintReportAsync(MassRequestQueryDTO query)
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
                else
                {
                    query.PageNumber = Constant.Paging.DefaultPageNumber;
                    query.PageSize = ReportLimits.PrintRowsMax;
                    var page = await repository.GetListAsync(query);
                    var header = page.TotalCount > ReportLimits.PrintRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.PrintRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToPrint;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        if (!await fileHandler.AttachLogoAsync(header))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        result.ResultData = new ReportPrintResult<MassRequestListResult>
                        {
                            Header = header,
                            Title = ReportTexts.MassRequestReportTitle,
                            FilterLines = [.. new[]
                            {
                                ReportTexts.RangeLine(ReportTexts.RequestDateHeader, query.FromDate, query.ToDate),
                                ReportTexts.ChoiceLine(ReportTexts.StatusHeader, ReportTexts.MassRequestStatusText((int?)query.Status)),
                                ReportTexts.ChoiceLine(ReportTexts.ChurchLabel, query.ChurchId is null ? null : page.Items.FirstOrDefault()?.ChurchName),
                                ReportTexts.SearchLine(query.Search)
                            }.OfType<string>()],
                            Rows = page.Items,
                            TotalCount = page.TotalCount,
                            PrintedOn = DateTime.UtcNow
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MassRequestReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the mass request report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Excel button of the Mass Request Report page (the legacy columns: Family Name, Member Name, Dedicated To, Email, Mobile Number, Mass
        /// Intention, First Choice Date, Second Choice Date, plus the church, the status, the amount recorded with an approval and the request date).
        /// Request Flow: MassRequestReportController.ExportMassRequestReport() -> MassRequestService.ExportReportAsync() -> IMassRequestRepository.GetListAsync(),
        /// IReportRepository.GetHeaderAsync().
        /// Validation Details: MassRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads page 1 of ReportLimits.ExportRowsMax rows; more rows are refused (UnprocessableEntity); the workbook is built by the shared
        /// ExcelListWriter with the parish letterhead lines, the filter lines of the print (request date range, status, church, search) and the footer; the
        /// amount is a number cell.
        /// Repository Interaction: Calls IMassRequestRepository.GetListAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with the FileDownloadResult; UnprocessableEntity "Too Many Rows To Export. Narrow The Filters."; NotFound (no parish
        /// letterhead); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportReportAsync(MassRequestQueryDTO query)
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
                else
                {
                    query.PageNumber = Constant.Paging.DefaultPageNumber;
                    query.PageSize = ReportLimits.ExportRowsMax;
                    var page = await repository.GetListAsync(query);
                    var header = page.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.ExportRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToExport;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var definition = new ExcelListDefinition
                        {
                            SheetName = ReportTexts.MassRequestReportTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.MassRequestReportTitle,
                            [
                                ReportTexts.RangeLine(ReportTexts.RequestDateHeader, query.FromDate, query.ToDate),
                                ReportTexts.ChoiceLine(ReportTexts.StatusHeader, ReportTexts.MassRequestStatusText((int?)query.Status)),
                                ReportTexts.ChoiceLine(ReportTexts.ChurchLabel, query.ChurchId is null ? null : page.Items.FirstOrDefault()?.ChurchName),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.MemberNameHeader },
                                new ExcelListColumn { Header = ReportTexts.DedicatedToHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.MassIntentionHeader },
                                new ExcelListColumn { Header = ReportTexts.ChurchHeader },
                                new ExcelListColumn { Header = ReportTexts.FirstChoiceDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.SecondChoiceDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader },
                                new ExcelListColumn { Header = ReportTexts.AmountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.RequestDateHeader, Kind = ExcelListValueKind.DateTime }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.FamilyName, row.RequesterName, row.DedicatedTo, row.Email, row.Mobile, row.Intention, row.ChurchName, row.FirstChoiceDate, row.SecondChoiceDate, ReportTexts.MassRequestStatusText(row.Status), row.PaymentAmount, row.RequestedAt])],
                            FooterLine = ReportTexts.FooterLine(DateTime.UtcNow, header.PrintedBy)
                        };
                        result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MassRequestReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new request.
        /// </summary>
        /// <remarks>
        /// Purpose: The add form (staff for a family, member or visitor; a parishioner for himself or herself).
        /// Request Flow: MassRequestController.SaveMassRequest() -> MassRequestService.AddMassRequestAsync() -> IMassRequestRepository.AddAsync().
        /// Validation Details: MassRequestDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id; for role 10 the requester is the own member whatever the body says (Forbidden with
        /// "Your Account Is Not Linked To A Member Of The Parish." when the account has no member); Conflict for a duplicate (the legacy -99); NotFound for a
        /// church or member outside the parish; UnprocessableEntity for a requester that does not fit the kind, a second date not after the first, or no
        /// e-mail and mobile.
        /// Repository Interaction: Calls IMassRequestRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; the refusals of MapRefusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMassRequestAsync(MassRequestDTO input)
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
                else
                {
                    var saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((MassRequestSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMassRequestFailed, 0, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a request while it is Requested.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: MassRequestController.UpdateMassRequest() -> MassRequestService.UpdateMassRequestAsync() -> IMassRequestRepository.UpdateAsync().
        /// Validation Details: MassRequestUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success; Conflict "This Mass Request Was Already Approved Or Rejected." once decided (the legacy disabled
        /// the button only); NotFound for a request of another parish or, for role 10, another member's request; the add refusals otherwise. A first choice date in the past is kept when it is the stored one and refused when it is a new one.
        /// Repository Interaction: Calls IMassRequestRepository.UpdateAsync(), and GetByIdAsync() first when the first choice date is in the past.
        /// Response Details: Success with "Updated Successfully."; the refusals of MapRefusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and its identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMassRequestAsync(MassRequestUpdateDTO input)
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
                else
                {
                    if (input.FirstChoiceDate < DateTime.UtcNow.AddHours(-ParishPlaceLimits.EarliestUtcOffsetHours).Date)
                    {
                        var stored = await repository.GetByIdAsync(input.Id);
                        if (stored is not null && stored.FirstChoiceDate.Date != input.FirstChoiceDate.Value.Date)
                        {
                            result.StatusCode = ErrorCodes.UnprocessableEntity;
                            result.StatusMessage = ParishMessages.MassRequestFirstChoiceDatePast;
                            return result;
                        }
                    }

                    var saved = await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (MassRequestSaveStatus)saved.Result == MassRequestSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((MassRequestSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMassRequestFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Approves a request with the amount and sends the decision mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve dialog of the Mass Requests list (the legacy "Pay And Approve" of New Registrations).
        /// Request Flow: MassRequestController.ApproveMassRequest() -> MassRequestService.ApproveMassRequestAsync() -> IMassRequestRepository.DecideAsync(),
        /// ISmtpMailService.SendMailAsync().
        /// Validation Details: MassRequestApproveDTOValidator ran before the action (the amount is required); the request must carry a user.
        /// Business Logic: A caller of role 10 is refused (Forbidden) before any data is read, even with Read/Write on the feature; the procedure refuses it
        /// again. NotFound for a request of another parish; Conflict once decided. On success the mail (subject and body of ParishMailContents, every typed value
        /// HTML-encoded) goes to the request's e-mail through the shared mail service, which sends nothing while SMTPMailConfig:SendMailFlag is 0; a mail that is
        /// not sent is logged by request id only (the legacy logged the address and the body, MR-4) and does not change the answer.
        /// Repository Interaction: Calls IMassRequestRepository.DecideAsync() with MassRequestStatus.Approved.
        /// Response Details: Success with "Mass Request Approved Successfully."; Forbidden; NotFound; Conflict; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the amount.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveMassRequestAsync(MassRequestApproveDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var decided = await repository.DecideAsync(input, MassRequestStatus.Approved);
                    if ((MassRequestSaveStatus)decided.Result == MassRequestSaveStatus.Done)
                    {
                        string church = WebUtility.HtmlEncode(decided.ChurchName ?? string.Empty);
                        string subject = string.Format(CultureInfo.InvariantCulture, ParishMailContents.MassRequestApprovedSubject, church);
                        string body = string.Format(CultureInfo.InvariantCulture, ParishMailContents.MassRequestApprovedBody, WebUtility.HtmlEncode($"{decided.FirstName} {decided.LastName}".Trim()), WebUtility.HtmlEncode(decided.Intention ?? string.Empty), ConversionHelper.FormatDate(decided.FirstChoiceDate), church, (decided.PaymentAmount ?? 0m).ToString("0.00", CultureInfo.InvariantCulture));
                        if (string.IsNullOrWhiteSpace(decided.Email) || !await mailService.SendMailAsync(subject, body, decided.Email))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.MassRequestMailNotSent, input.Id);
                        }

                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ParishMessages.MassRequestApproved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((MassRequestSaveStatus)decided.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideMassRequestFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a request with the reason and sends the decision mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject dialog of the Mass Requests list (the legacy "Reason For Rejection" of New Registrations).
        /// Request Flow: MassRequestController.RejectMassRequest() -> MassRequestService.RejectMassRequestAsync() -> IMassRequestRepository.DecideAsync(),
        /// ISmtpMailService.SendMailAsync().
        /// Validation Details: MassRequestRejectDTOValidator ran before the action (the reason is required); the request must carry a user.
        /// Business Logic: As for an approval: role 10 refused, NotFound, Conflict; no amount and no paid date are written (the legacy set PaidDate on a
        /// rejection too, MR-3); the mail carries the reason.
        /// Repository Interaction: Calls IMassRequestRepository.DecideAsync() with MassRequestStatus.Rejected.
        /// Response Details: Success with "Mass Request Rejected Successfully."; Forbidden; NotFound; Conflict; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectMassRequestAsync(MassRequestRejectDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var decided = await repository.DecideAsync(input, MassRequestStatus.Rejected);
                    if ((MassRequestSaveStatus)decided.Result == MassRequestSaveStatus.Done)
                    {
                        string church = WebUtility.HtmlEncode(decided.ChurchName ?? string.Empty);
                        string subject = string.Format(CultureInfo.InvariantCulture, ParishMailContents.MassRequestRejectedSubject, church);
                        string body = string.Format(CultureInfo.InvariantCulture, ParishMailContents.MassRequestRejectedBody, WebUtility.HtmlEncode($"{decided.FirstName} {decided.LastName}".Trim()), WebUtility.HtmlEncode(decided.Intention ?? string.Empty), ConversionHelper.FormatDate(decided.FirstChoiceDate), church, WebUtility.HtmlEncode(decided.DecisionReason ?? string.Empty));
                        if (string.IsNullOrWhiteSpace(decided.Email) || !await mailService.SendMailAsync(subject, body, decided.Email))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.MassRequestMailNotSent, input.Id);
                        }

                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ParishMessages.MassRequestRejected;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((MassRequestSaveStatus)decided.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideMassRequestFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a request while it is Requested.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the list.
        /// Request Flow: MassRequestController.DeleteMassRequest() -> MassRequestService.DeleteMassRequestAsync() -> IMassRequestRepository.DeleteAsync().
        /// Validation Details: The request must carry a user; an id of 0 or less is not found.
        /// Business Logic: Maps the procedure outcome: Success; Conflict once decided (checked on the server, the legacy did not); NotFound for a request of
        /// another parish, a deleted one, or for role 10 another member's request.
        /// Repository Interaction: Calls IMassRequestRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; NotFound; Conflict; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMassRequestAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = id > 0 ? (MassRequestSaveStatus)(await repository.DeleteAsync(id)).Result : MassRequestSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == MassRequestSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMassRequestFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_MassRequest_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(MassRequestSaveStatus status)
        {
            return status switch
            {
                MassRequestSaveStatus.Duplicate => (ErrorCodes.Conflict, ParishMessages.MassRequestDuplicate),
                MassRequestSaveStatus.AlreadyDecided => (ErrorCodes.Conflict, ParishMessages.MassRequestAlreadyDecided),
                MassRequestSaveStatus.ContactMissing => (ErrorCodes.UnprocessableEntity, ParishMessages.MassRequestContactRequired),
                MassRequestSaveStatus.NotAMember => (ErrorCodes.Forbidden, ParishMessages.MassRequestNotAMember),
                MassRequestSaveStatus.RequesterInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MassRequestRequesterInvalid),
                MassRequestSaveStatus.DecisionForbidden => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                MassRequestSaveStatus.SecondDateInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MassRequestSecondChoiceDateInvalid),
                MassRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MassRequestSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
