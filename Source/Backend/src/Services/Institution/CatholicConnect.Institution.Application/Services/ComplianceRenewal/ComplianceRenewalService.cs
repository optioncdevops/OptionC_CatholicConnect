namespace CatholicConnect.Institution.Application.Services.ComplianceRenewal
{
    /// <summary>
    /// Business-logic implementation of IComplianceRenewalService for the Institution microservice (Compliance Renewals, Institutions phase IN5).
    /// Service Responsibility:
    /// - Reads the items to renew and the dashboard counts of the token's institution and owns every ResultArgs.
    /// </summary>
    public class ComplianceRenewalService(IComplianceRenewalRepository repository, UserContextData userContext, ILogger<ComplianceRenewalService> logger): IComplianceRenewalService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the items to renew.
        /// </summary>
        /// <remarks>
        /// Purpose: The Compliance Renewals list (server-side paging, search, sort, window and kind filters).
        /// Request Flow: ComplianceRenewalController.GetComplianceRenewals() -> ComplianceRenewalService.GetListAsync() -> IComplianceRenewalRepository.GetListAsync().
        /// Validation Details: ComplianceRenewalQueryDTOValidator ran before the action; FeatureAccessFilter checked the Compliance Renewals right; the token must carry an
        /// account and an institution.
        /// Business Logic: The query is passed on as given.
        /// Repository Interaction: Calls IComplianceRenewalRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The window, the kind, paging, search and sort.</param>
        /// <returns>ResultArgs containing a PagedResult of ComplianceRenewalResult.</returns>
        public async Task<ResultArgs> GetListAsync(ComplianceRenewalQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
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
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetComplianceFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the counts of the dashboard card.
        /// </summary>
        /// <remarks>
        /// Purpose: The Compliance Renewals card of the Dashboard.
        /// Request Flow: ComplianceRenewalController.GetComplianceSummary() -> ComplianceRenewalService.GetSummaryAsync() -> IComplianceRenewalRepository.GetSummaryAsync().
        /// Validation Details: FeatureAccessFilter checked the Compliance Renewals right; the token must carry an account and an institution.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IComplianceRenewalRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a ComplianceSummaryResult.</returns>
        public async Task<ResultArgs> GetSummaryAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetComplianceFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }

    /// <summary>
    /// Business-logic implementation of IComplianceReminderService for the Institution microservice (the daily reminder job, Institutions phase IN5, decision T9).
    /// Service Responsibility:
    /// - Reads the items due now across institutions, mails each institution's Admins and the persons with access one digest (only the items each may see), records the
    ///   thresholds of the items that went out in at least one mail, logs the counts and never throws.
    /// </summary>
    public class ComplianceReminderService(IComplianceReminderRepository repository, ISmtpMailService mailService, IOptions<InstitutionPortalSetting> portalOptions, ILogger<ComplianceReminderService> logger): IComplianceReminderService
    {
        #region POST Methods

        /// <summary>
        /// Sends the reminders due now and records them; never throws.
        /// </summary>
        /// <remarks>
        /// Purpose: The reminder e-mails of Compliance Renewals at 90, 60 and 30 days and on the day (section 9 item 3).
        /// Request Flow: ComplianceReminderJob -> ComplianceReminderService.SendRemindersAsync() -> IComplianceReminderRepository.GetDueItemsAsync(), GetRecipientsAsync(),
        /// ISmtpMailService.SendMailAsync() per recipient, IComplianceReminderRepository.RecordSentAsync().
        /// Validation Details: None; no signed-in user (a hosted job).
        /// Business Logic: The procedure answers each item once per threshold. Per institution, every recipient gets one mail with the items they may see (an Admin or a
        /// person with Compliance Renewals: all; Safe Environment: the safe-environment items; Licences And Certifications: the credentials). An item is recorded only when at
        /// least one mail that holds it was sent (SendMailFlag 0 sends nothing, so nothing is recorded and the reminder is not lost). The Sign In link is
        /// InstitutionPortal:SignInUrl (a missing value is logged and the mail goes without a link). Cancellation stops between two mails; the recorded part stays.
        /// Repository Interaction: Calls IComplianceReminderRepository.GetDueItemsAsync() (ActionId 1), GetRecipientsAsync() (2), RecordSentAsync() (3).
        /// Response Details: Success "Success" with the number of mails sent, or InternalServerError (logged).
        /// </remarks>
        /// <param name="cancellationToken">Stops the run between two mails.</param>
        /// <returns>ResultArgs with the number of mails sent.</returns>
        public async Task<ResultArgs> SendRemindersAsync(CancellationToken cancellationToken = default)
        {
            var result = new ResultArgs();
            int mails = 0;
            int failed = 0;
            int recorded = 0;
            int itemCount = 0;
            try
            {
                var items = await repository.GetDueItemsAsync();
                itemCount = items.Count;
                if (items.Count > 0)
                {
                    string signInUrl = portalOptions.Value.SignInUrl;
                    if (string.IsNullOrEmpty(signInUrl))
                    {
                        AppLogger.LogWarning(logger, null, StaffTrackingLogMessages.ReminderSignInUrlMissing);
                    }

                    var recipients = await repository.GetRecipientsAsync([.. items.Select(item => item.InstitutionId).Distinct()]);
                    var sentItems = new HashSet<(byte LogKind, int ItemId)>();
                    foreach (var institution in items.GroupBy(item => item.InstitutionId))
                    {
                        string institutionName = institution.First().InstitutionName;
                        foreach (var recipient in recipients.Where(recipient => recipient.InstitutionId == institution.Key))
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                break;
                            }

                            var visible = institution.Where(item => (item.LogKind == (byte)ComplianceLogKind.SafeEnvironment && recipient.SeesSafeEnvironment) || (item.LogKind == (byte)ComplianceLogKind.Credential && recipient.SeesCredentials)).ToList();
                            if (visible.Count == 0)
                            {
                                continue;
                            }

                            var lines = visible.Select(item => new ComplianceReminderMailLine { PersonName = $"{item.FirstName} {item.LastName}".Trim(), ItemName = item.ItemName, DueOn = ConversionHelper.FormatDateWithMonth(item.DueOn), DaysLeft = item.DaysLeft }).ToList();
                            bool sent = await mailService.SendMailAsync(MailContents.InstitutionComplianceReminderSubject, MailContents.InstitutionComplianceReminder(recipient.FirstName, institutionName, lines, signInUrl), recipient.Email, cancellationToken: cancellationToken);
                            if (sent)
                            {
                                mails++;
                                sentItems.UnionWith(visible.Select(item => (item.LogKind, item.ItemId)));
                            }
                            else
                            {
                                failed++;
                            }
                        }
                    }

                    var toRecord = items.Where(item => sentItems.Contains((item.LogKind, item.ItemId))).Select(item => new ComplianceReminderSentDTO { InstitutionId = item.InstitutionId, LogKind = item.LogKind, ItemId = item.ItemId, DueOn = item.DueOn, Threshold = item.Threshold }).ToList();
                    if (toRecord.Count > 0)
                    {
                        recorded = await repository.RecordSentAsync(toRecord);
                    }
                }

                AppLogger.LogInformation(logger, null, StaffTrackingLogMessages.ReminderRunDone, itemCount, mails, failed, recorded);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
                result.ResultData = mails;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.ReminderRunFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
