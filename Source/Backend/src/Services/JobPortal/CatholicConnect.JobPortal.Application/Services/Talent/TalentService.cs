namespace CatholicConnect.JobPortal.Application.Services.Talent
{
    /// <summary>
    /// The poster's side of Talent Search and the invitations to apply (phase JP7, PHASE.md T1 to T4, D7-2 to D7-13).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the filters, the search, the profile, the invite form, the invite, Sent Invitations and the withdraw; maps every TalentStatus code
    ///   of the procedures to a catalog message. The procedures re-read the posting unit from the token's account and decide the reach (fn_TalentReach), so every
    ///   person the unit cannot reach answers the same 404 "Profile not found." (D7-8).
    /// - Reads the live profile from the JSON the procedure built (the keys of the application snapshot without the e-mail, D7-5). The logs carry ids only: never a
    ///   name, a search text or a note.
    /// </summary>
    public class TalentService(ITalentRepository repository, UserContextData userContext, ILogger<TalentService> logger): ITalentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the filters of Talent Search.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters of the Talent Search page (T1).
        /// Request Flow: TalentController.GetTalentFilters() -> TalentService.GetTalentFiltersAsync() -> ITalentRepository.GetTalentFiltersAsync().
        /// Business Logic: AnyPlace is false for a Parish Poster, who may filter only on its own diocese and parish (a School Poster: also its school) (OwnPlaces); the others pick any live
        /// place through Job/GetAudiencePlaces.
        /// Response Details: Success with "Data retrieved successfully."; Forbidden when the account is no longer a current Poster; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with a TalentFiltersResult, or the refusal.</returns>
        public async Task<ResultArgs> GetTalentFiltersAsync()
        {
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetTalentFiltersAsync();
                (result.StatusCode, result.StatusMessage) = (TalentStatus)read.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    TalentStatus.NotFound or TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited
                        or TalentStatus.NotChangeable or TalentStatus.TooManyInvitations or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = read.Result == (int)TalentStatus.Done ? read.Data : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.TalentFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Open to Work adults in the unit's reach.
        /// </summary>
        /// <remarks>
        /// Purpose: Talent Search (T1, D7-4).
        /// Request Flow: TalentController.SearchTalent() -> TalentService.SearchTalentAsync() -> ITalentRepository.SearchTalentAsync().
        /// Validation Details: TalentQueryDTOValidator ran before the action (place kind and id together, at most 5 skills, 6 employment and 3 workplace types,
        /// distinct ids above 0, keywords up to 100 characters, page size at most 50, sort "1" to "3").
        /// Business Logic: The reach, the eligibility (adults with Open to Work, the live birth date) and the blocks are decided by the procedure; the totals count
        /// only the people in reach who pass the live rule. A place the poster may not choose or an unknown filter id answers 422; so does a page past the first
        /// 1,000 rows (the scraping guard).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnprocessableEntity "Some filters are not valid. Check them and try again."
        /// or "Only the first 1,000 results can be shown. Add a filter or keywords to narrow the search."; Forbidden; InternalServerError (logged without the search
        /// text).
        /// </remarks>
        /// <param name="query">The keywords, the filters, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of TalentRowResult, or the refusal.</returns>
        public async Task<ResultArgs> SearchTalentAsync(TalentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.SearchTalentAsync(query);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)read.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    TalentStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.TalentFiltersInvalid),
                    TalentStatus.PageTooFar => (ErrorCodes.UnprocessableEntity, JobPortalMessages.TalentSearchTooDeep),
                    TalentStatus.NotFound or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited or TalentStatus.NotChangeable
                        or TalentStatus.TooManyInvitations or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = read.Result == (int)TalentStatus.Done ? read.Data : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.TalentFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the live profile of one person in reach, without contact details; the procedure records the opening.
        /// </summary>
        /// <remarks>
        /// Purpose: The talent profile (T2, D7-5, D7-9).
        /// Request Flow: TalentController.GetTalentProfile() -> TalentService.GetTalentProfileAsync() -> ITalentRepository.GetTalentProfileAsync().
        /// Business Logic: The profile is read from the JSON of the procedure (the snapshot keys without the e-mail; the badges the person shows only); an
        /// unreadable JSON is logged and answered as an empty profile. Every person out of reach answers the same 404; a poster who opened 200 different people
        /// in 24 hours, or a poster whose unit opened 500, answers 429 (re-opening one is free).
        /// Response Details: Success with "Data retrieved successfully."; NotFound "Profile not found."; 429 "You have opened many profiles today. Try again
        /// tomorrow." or "Your employer has reached its daily limit of opened profiles. Try again tomorrow."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The person's account id.</param>
        /// <returns>ResultArgs with a TalentProfileResult, or the refusal.</returns>
        public async Task<ResultArgs> GetTalentProfileAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetTalentProfileAsync(id);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)read.Result switch
                {
                    TalentStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    TalentStatus.Done or TalentStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.TalentProfileNotFound),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    TalentStatus.TooManyProfiles => (JobPortalErrorCodes.TooManyRequests, JobPortalMessages.TalentProfilesTooMany),
                    TalentStatus.TooManyUnitProfiles => (JobPortalErrorCodes.TooManyRequests, JobPortalMessages.TalentUnitProfilesTooMany),
                    TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited or TalentStatus.NotChangeable
                        or TalentStatus.TooManyInvitations or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                if (result.StatusCode != ErrorCodes.Success || read.Data is null)
                {
                    return result;
                }

                read.Data.Profile = CommonMethods.TryDeserializeObject(read.Data.ProfileJson, out SnapshotProfileResult? profile) && profile is not null ? profile : new SnapshotProfileResult();
                if (profile is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.TalentProfileUnreadable, id);
                }

                result.ResultData = read.Data;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.TalentFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the invite form of one person in reach.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite To Apply (T3).
        /// Request Flow: TalentController.GetInviteJobs() -> TalentService.GetInviteJobsAsync() -> ITalentRepository.GetInviteJobsAsync().
        /// Validation Details: TalentInviteJobQueryDTOValidator ran before the action (person id, title search up to 100 characters, page size at most 50).
        /// Business Logic: The unit's Open jobs by title; each says whether it can be chosen (0) or why not: 1 already invited, 2 already applied, 3 the person
        /// cannot see it (the invitation never widens who can see a job), 4 the job is shown only to chosen groups (phase JP8 D8-11: the same answer for every
        /// person, decided from the job alone, so the form never tells whether a person belongs to a group). A person out of reach answers the same 404 as the profile.
        /// Response Details: Success with "Data retrieved successfully."; NotFound "Profile not found."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The person, the title search and the paging.</param>
        /// <returns>ResultArgs with an InviteJobsResult, or the refusal.</returns>
        public async Task<ResultArgs> GetInviteJobsAsync(TalentInviteJobQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetInviteJobsAsync(query);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)read.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    TalentStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.TalentProfileNotFound),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited or TalentStatus.NotChangeable
                        or TalentStatus.TooManyInvitations or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = read.Result == (int)TalentStatus.Done ? read.Data : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.TalentFailed, userContext.UserId, query.SeekerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the unit's invitations.
        /// </summary>
        /// <remarks>
        /// Purpose: Sent Invitations (T4, D7-12).
        /// Request Flow: TalentController.GetSentInvitations() -> TalentService.GetSentInvitationsAsync() -> ITalentRepository.GetSentInvitationsAsync().
        /// Validation Details: TalentSentInvitationQueryDTOValidator ran before the action (job id above 0 or none, status 1 to 5 or none, search up to 100 characters,
        /// page size at most 50, sort "1" to "3").
        /// Business Logic: Every Poster of the unit shares the list; the status is the shown one (Applied and Closed are computed at read time).
        /// Response Details: Success with "Data retrieved successfully." and the page; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The job, the status, the search, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of SentInvitationResult, or the refusal.</returns>
        public async Task<ResultArgs> GetSentInvitationsAsync(TalentSentInvitationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetSentInvitationsAsync(query);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)read.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    TalentStatus.NotFound or TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited
                        or TalentStatus.NotChangeable or TalentStatus.TooManyInvitations or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = read.Result == (int)TalentStatus.Done ? read.Data : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.TalentFailed, userContext.UserId, query.JobId ?? (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a person in reach to apply for an Open job of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite To Apply (T3, D7-6, D7-7, D7-13).
        /// Request Flow: TalentController.InviteToApply() -> TalentService.InviteToApplyAsync() -> ITalentRepository.InviteToApplyAsync().
        /// Validation Details: InvitationDTOValidator ran before the action (person and job ids, the note up to 500 characters without a control character other
        /// than tab, LF, CR); the body is at most 16 KB ([RequestSizeLimit]).
        /// Business Logic: One invitation per job and person, ever; the job must be Open, of the unit, not shown only to chosen groups (phase JP8 D8-11, decided
        /// from the job alone, before the person's visibility, so nothing about the person's groups is told) and seen by the person now; the limits per poster,
        /// unit and person are counted inside the procedure's locks; the person gets an in-app notice (kind 10).
        /// Response Details: Created with "Invitation sent." and { id }; NotFound (profile or job); Conflict (a job shown only to chosen groups, "Jobs shown only to
        /// chosen groups cannot be used for invitations."; cannot see the job, applied, invited, the person
        /// received too many is answered as the rate, 429, so a unit learns nothing about other units' invitations); UnprocessableEntity (the note, 3 per person
        /// per unit); 429 (the invitation rate); Forbidden; InternalServerError (logged, never the note).
        /// </remarks>
        /// <param name="input">The person, the job and the note.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> InviteToApplyAsync(InvitationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.InviteToApplyAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.InvitationSent) : (TalentStatus)saved.Result switch
                {
                    TalentStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.TalentProfileNotFound),
                    TalentStatus.JobNotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    TalentStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.InvitationMessageInvalid),
                    TalentStatus.CannotSeeJob => (ErrorCodes.Conflict, JobPortalMessages.InvitationCannotSeeJob),
                    TalentStatus.GroupLimitedJob => (ErrorCodes.Conflict, JobPortalMessages.InvitationGroupLimitedJob),
                    TalentStatus.AlreadyApplied => (ErrorCodes.Conflict, JobPortalMessages.InvitationAlreadyApplied),
                    TalentStatus.AlreadyInvited => (ErrorCodes.Conflict, JobPortalMessages.InvitationAlreadyInvited),
                    TalentStatus.TooManyInvitations or TalentStatus.PersonLimit => (JobPortalErrorCodes.TooManyRequests, JobPortalMessages.InvitationsTooFast),
                    TalentStatus.PersonUnitLimit => (ErrorCodes.UnprocessableEntity, JobPortalMessages.InvitationPersonUnitLimit),
                    TalentStatus.Done or TalentStatus.NotChangeable or TalentStatus.TooManyProfiles or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result > 0 ? new TalentSavedResult { Id = saved.Result } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.TalentFailed, userContext.UserId, input.SeekerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a Pending invitation of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Withdraw on Sent Invitations (T4, D7-10, D7-13).
        /// Request Flow: TalentController.WithdrawInvitation() -> TalentService.WithdrawInvitationAsync() -> ITalentRepository.WithdrawInvitationAsync().
        /// Business Logic: Only a Pending invitation the person did not apply to; any poster of the unit may withdraw; the person's unread notice of it is removed
        /// and the person no longer sees it.
        /// Response Details: Success with "Invitation withdrawn."; NotFound "Invitation not found."; Conflict "This invitation can no longer be changed.";
        /// Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The invitation id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> WithdrawInvitationAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await repository.WithdrawInvitationAsync(id);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)saved.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, JobPortalMessages.InvitationWithdrawn),
                    TalentStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.InvitationNotFound),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    TalentStatus.NotChangeable => (ErrorCodes.Conflict, JobPortalMessages.InvitationNotChangeable),
                    TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited or TalentStatus.TooManyInvitations
                        or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.TalentFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
