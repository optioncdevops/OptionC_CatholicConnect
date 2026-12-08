namespace CatholicConnect.JobPortal.Application.Services.Notice
{
    /// <summary>
    /// The in-app notices of the signed-in account, for both roles (phase JP5, PHASE.md F6, D5-11, D5-12).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the notice list, the badge and the read marks; builds each sentence from the catalog at read time (no text is stored), from the
    ///   kind, the job title, the hiring name, the applicant's name, the status and the coalesced count. A notice is reached only by its recipient.
    /// </summary>
    public class NoticeService(INoticeRepository repository, UserContextData userContext, ILogger<NoticeService> logger): INoticeService
    {
        #region GET Methods

        /// <summary>
        /// Builds the sentence of one notice from the catalog (no text is stored, D5-11, D6-7).
        /// </summary>
        /// <remarks>
        /// Purpose: The text of a notice on the Notices page and in the notice digest mail (BackgroundJobService, D6-13), so both say the same.
        /// Business Logic: 1 "A new application for {job}." or "{n} new applications for {job}.", 2 the withdrawal, 3 "Your application for {job} is now
        /// {status}.", 4 a new message (from the employer for the seeker, from the applicant for a poster; "{n} new messages ..." when coalesced), 5 to 8 the
        /// interview events, 9 "1 new job matches your alert "{name}"." or "{n} new jobs match your alert "{name}"." (JP6), 10 "{hiringName} invited you to apply for {job}." (JP7); another kind "An update about {job}.".
        /// An empty applicant name (a minor applicant in the notice digest, script 737) reads "An applicant" at the start of a sentence and "an applicant"
        /// inside one (JobPortalMessages.NoticeApplicantFallback, NoticeApplicantFallbackInSentence).
        /// Public and static because two services build the same sentence and a service project has no private helper (rule 0.17; a recorded deviation,
        /// known-deviations.md).
        /// </remarks>
        /// <param name="notice">The notice with its kind, count, status and names.</param>
        /// <returns>The sentence.</returns>
        public static string NoticeText(NoticeResult notice)
        {
            ArgumentNullException.ThrowIfNull(notice);
            bool unnamed = string.IsNullOrWhiteSpace(notice.ApplicantName);
            string applicant = unnamed ? JobPortalMessages.NoticeApplicantFallback : notice.ApplicantName;
            string applicantInSentence = unnamed ? JobPortalMessages.NoticeApplicantFallbackInSentence : notice.ApplicantName;
            return (NoticeKind)notice.Kind switch
            {
                NoticeKind.NewApplication => notice.Count > 1 ? string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeNewApplications, notice.Count, notice.JobTitle)
                    : string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeNewApplication, notice.JobTitle),
                NoticeKind.ApplicationWithdrawn => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeApplicationWithdrawn, applicant, notice.JobTitle),
                NoticeKind.StatusChanged => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeStatusChanged, notice.JobTitle, (ApplicationStatus?)notice.Status switch
                {
                    ApplicationStatus.Applied => JobPortalMessages.StatusNameApplied,
                    ApplicationStatus.Shortlisted => JobPortalMessages.StatusNameShortlisted,
                    ApplicationStatus.Selected => JobPortalMessages.StatusNameSelected,
                    ApplicationStatus.NotSelected => JobPortalMessages.StatusNameNotSelected,
                    ApplicationStatus.Withdrawn => JobPortalMessages.StatusNameWithdrawn,
                    _ => string.Empty
                }),
                NoticeKind.NewMessage => notice.Count > 1
                    ? string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeNewMessages, notice.Count, notice.IsApplicantSide ? notice.HiringName : applicantInSentence, notice.JobTitle)
                    : string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeNewMessage, notice.IsApplicantSide ? notice.HiringName : applicantInSentence, notice.JobTitle),
                NoticeKind.InterviewProposed => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeInterviewProposed, notice.HiringName, notice.JobTitle),
                NoticeKind.InterviewAccepted => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeInterviewAccepted, applicant, notice.JobTitle),
                NoticeKind.AnotherTimeAsked => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeAnotherTimeAsked, applicant, notice.JobTitle),
                NoticeKind.InterviewCancelled => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeInterviewCancelled, notice.HiringName, notice.JobTitle),
                NoticeKind.NewAlertJobs => notice.Count > 1 ? string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeNewAlertJobs, notice.Count, notice.AlertName)
                    : string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeNewAlertJob, notice.AlertName),
                NoticeKind.InvitationToApply => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeInvitation, notice.HiringName, notice.JobTitle),
                _ => string.Format(CultureInfo.InvariantCulture, JobPortalMessages.NoticeOther, notice.JobTitle)
            };
        }

        /// <summary>
        /// Returns one page of the notices, newest first, each with its sentence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notices page (D5-11).
        /// Request Flow: NoticeController.GetNotices() -> NoticeService.GetNoticesAsync() -> INoticeRepository.GetNoticesAsync().
        /// Validation Details: NoticeQueryDTOValidator ran before the action (page size at most 50).
        /// Business Logic: The sentence of each kind comes from NoticeText (the catalog). The targets (job, application or job alert id) are answered for the page
        /// to open.
        /// Response Details: Success with "Data retrieved successfully." and the page; Unauthorized with "Your Job Portal session has ended. Open Job Portal from
        /// CFR again." when the account is no longer current; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The unread filter and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of NoticeResult, or the refusal.</returns>
        public async Task<ResultArgs> GetNoticesAsync(NoticeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetNoticesAsync(query);
                if (page.Result != (int)HiringStatus.Done)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded);
                    return result;
                }

                page.Page.Items.ForEach(notice => notice.Text = NoticeText(notice));
                (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = page.Page;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.NoticeFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the number of unread notices of the account.
        /// </summary>
        /// <remarks>
        /// Purpose: The notice bell in the header (D5-11), polled by the page.
        /// Request Flow: NoticeController.GetUnreadNoticeCount() -> NoticeService.GetUnreadNoticeCountAsync() -> INoticeRepository.GetUnreadNoticeCountAsync().
        /// Business Logic: Counts rows, not their coalesced counts (one line per job or thread).
        /// Response Details: Success with "Data retrieved successfully." and { count }; Unauthorized when the account is no longer current; InternalServerError
        /// (logged).
        /// </remarks>
        /// <returns>ResultArgs with a NoticeCountResult, or the refusal.</returns>
        public async Task<ResultArgs> GetUnreadNoticeCountAsync()
        {
            var result = new ResultArgs();
            try
            {
                var count = await repository.GetUnreadNoticeCountAsync();
                (result.StatusCode, result.StatusMessage) = count.Result == (int)HiringStatus.Done ? (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully) : (ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded);
                result.ResultData = count.Result == (int)HiringStatus.Done ? count : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.NoticeFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notice of the account read.
        /// </summary>
        /// <remarks>
        /// Purpose: A notice opened from the list (D5-11).
        /// Request Flow: NoticeController.MarkNoticeRead() -> NoticeService.MarkNoticeReadAsync() -> INoticeRepository.MarkNoticeReadAsync().
        /// Business Logic: Another account's notice answers NotFound like an unknown id; a notice read already answers Success.
        /// Response Details: Success with "Marked as read."; NotFound with "Notice not found."; Unauthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The notice id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkNoticeReadAsync(long id)
        {
            var result = new ResultArgs();
            try
            {
                var marked = await repository.MarkNoticeReadAsync(id);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)marked.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, JobPortalMessages.NoticeMarkedRead),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.NoticeNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded),
                    HiringStatus.Invalid or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.InterviewClosed
                        or HiringStatus.TooManyMessages or HiringStatus.WaitForReply or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.NoticeFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks every unread notice of the account read.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark All As Read on the Notices page (D5-11).
        /// Request Flow: NoticeController.MarkAllNoticesRead() -> NoticeService.MarkAllNoticesReadAsync() -> INoticeRepository.MarkAllNoticesReadAsync().
        /// Business Logic: Only the account's own notices.
        /// Response Details: Success with "All notices marked as read."; Unauthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkAllNoticesReadAsync()
        {
            var result = new ResultArgs();
            try
            {
                var marked = await repository.MarkAllNoticesReadAsync();
                (result.StatusCode, result.StatusMessage) = (HiringStatus)marked.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, JobPortalMessages.AllNoticesMarkedRead),
                    HiringStatus.NotAllowed => (ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded),
                    HiringStatus.NotFound or HiringStatus.Invalid or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed
                        or HiringStatus.InterviewClosed or HiringStatus.TooManyMessages or HiringStatus.WaitForReply or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.NoticeFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
