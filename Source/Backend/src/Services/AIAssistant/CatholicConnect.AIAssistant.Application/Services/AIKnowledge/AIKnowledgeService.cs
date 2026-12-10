namespace CatholicConnect.AIAssistant.Application.Services.AIKnowledge
{
    /// <summary>
    /// Business-logic implementation of IAIKnowledgeService for the AI Knowledge page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, maps every outcome of AIAssistant.usp_Knowledge_Manage to an explicit status code and a sentence-case message, and logs failures. Only a Draft can be edited,
    ///   published or discarded; a Published or archived version is never changed. The staff user of every change is the signed-in user (in the repository), never a value of the request, and
    ///   publishing records that user as the publisher. The service never reads the developer notes: the catalog is only what the procedure holds.
    /// </summary>
    public class AIKnowledgeService(IAIKnowledgeRepository repository, UserContextData userContext, ILogger<AIKnowledgeService> logger): IAIKnowledgeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the knowledge versions.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the version grid of the AI Knowledge page (server-side paging, sort and filters).
        /// Request Flow: AIKnowledgeController.GetAIKnowledgeVersionList() -> AIKnowledgeService.GetAIKnowledgeVersionListAsync() -> IAIKnowledgeRepository.GetAIKnowledgeVersionListAsync().
        /// Validation Details: AIKnowledgeVersionQueryDTOValidator ran before the action (paging, portal code, status 1 to 4, positive version, sort column); the request must carry a user.
        /// Business Logic: None; no filter lists every portal, newest version first.
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgeVersionListAsync() (AIAssistant.usp_Knowledge_Manage ActionId 10, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The portal, status and version filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgeVersionResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgeVersionListAsync(AIKnowledgeVersionQueryDTO query)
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
                    query.PortalCode = ConversionHelper.LimitText(query.PortalCode, AIKnowledgeLimits.PortalCodeMaxLength);
                    result.ResultData = await repository.GetAIKnowledgeVersionListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetVersionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pages of a version.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the page tree grid of a version on the AI Knowledge page.
        /// Request Flow: AIKnowledgeController.GetAIKnowledgePageList() -> AIKnowledgeService.GetAIKnowledgePageListAsync() -> IAIKnowledgeRepository.GetAIKnowledgePageListAsync().
        /// Validation Details: AIKnowledgePageQueryDTOValidator ran before the action (a positive version, paging, sort column); the request must carry a user.
        /// Business Logic: None; a version with no page, or an unknown version, gives an empty page. No pack text is in a list.
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgePageListAsync() (AIAssistant.usp_Knowledge_Manage ActionId 11).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The version, the parent filter and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgePageResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgePageListAsync(AIKnowledgePageQueryDTO query)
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
                    result.ResultData = await repository.GetAIKnowledgePageListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetPagesFailed, query.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of a version with its fields, actions, file rules and related pages.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the page detail panel of the AI Knowledge page: the texts staff may edit, the pack the model reads and everything under the page.
        /// Request Flow: AIKnowledgeController.GetAIKnowledgePageById() -> AIKnowledgeService.GetAIKnowledgePageByIdAsync() -> IAIKnowledgeRepository.GetAIKnowledgePageByIdAsync().
        /// Validation Details: AIKnowledgePageKeyDTOValidator ran before the action (a positive version and a page code within its column); the request must carry a user.
        /// Business Logic: None; the page of a Draft is rendered by the procedure when it is read, so the pack is current.
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgePageByIdAsync() (AIAssistant.usp_Knowledge_Manage ActionId 16, five result sets in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; NotFound ("The page was not found."); InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The version and the page code.</param>
        /// <returns>ResultArgs containing the AIKnowledgePageFullResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgePageByIdAsync(AIKnowledgePageKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var page = await repository.GetAIKnowledgePageByIdAsync(key);
                    (result.StatusCode, result.StatusMessage) = page is null ? (ErrorCodes.NotFound, AIKnowledgeMessages.PageNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetPageFailed, key.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the differences between a version and the Published version of its portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the review panel of a Draft on the AI Knowledge page: what a publish would add, change and remove.
        /// Request Flow: AIKnowledgeController.GetAIKnowledgeDiff() -> AIKnowledgeService.GetAIKnowledgeDiffAsync() -> IAIKnowledgeRepository.GetAIKnowledgeVersionListAsync() and GetAIKnowledgeDiffAsync().
        /// Validation Details: AIKnowledgeDiffQueryDTOValidator ran before the action (a positive version, paging, sort column); the request must carry a user.
        /// Business Logic: The version is read first so an unknown version answers NotFound instead of an empty diff. A Draft is rendered by the procedure before it is compared; a portal with no Published
        /// version has every page as Added.
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgeVersionListAsync() (ActionId 10, by version id) and GetAIKnowledgeDiffAsync() (ActionId 7, the counts, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the diff; UnAuthorized; NotFound ("The version was not found."); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The version and the paging columns.</param>
        /// <returns>ResultArgs containing the AIKnowledgeDiffResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgeDiffAsync(AIKnowledgeDiffQueryDTO query)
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
                    var known = await repository.GetAIKnowledgeVersionListAsync(new AIKnowledgeVersionQueryDTO { VersionId = query.VersionId, PageSize = 1 });
                    if (known.Items.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = AIKnowledgeMessages.VersionNotFound;
                    }
                    else
                    {
                        result.ResultData = await repository.GetAIKnowledgeDiffAsync(query);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetDiffFailed, query.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lines of the pack of one page that differ from the Published page.
        /// </summary>
        /// <remarks>
        /// Purpose: Show staff exactly which lines of a page the model would read differently after a publish.
        /// Request Flow: AIKnowledgeController.GetAIKnowledgePageChangedLines() -> AIKnowledgeService.GetAIKnowledgePageChangedLinesAsync() -> IAIKnowledgeRepository.GetAIKnowledgePageChangedLinesAsync().
        /// Validation Details: AIKnowledgePageKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None; a page with no difference, or an unknown page, gives an empty list.
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgePageChangedLinesAsync() (AIAssistant.usp_Knowledge_Manage ActionId 14).
        /// Response Details: Success with "Data retrieved successfully." and the lines; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The version and the page code.</param>
        /// <returns>ResultArgs containing the list of AIKnowledgeLineResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgePageChangedLinesAsync(AIKnowledgePageKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    result.ResultData = await repository.GetAIKnowledgePageChangedLinesAsync(key);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetLinesFailed, key.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the glossary of a version, or of the Published version of a portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the glossary grid of the AI Knowledge page.
        /// Request Flow: AIKnowledgeController.GetAIKnowledgeGlossaryList() -> AIKnowledgeService.GetAIKnowledgeGlossaryListAsync() -> IAIKnowledgeRepository.GetAIKnowledgeGlossaryListAsync().
        /// Validation Details: AIKnowledgeGlossaryQueryDTOValidator ran before the action (a version or a portal, paging); the request must carry a user.
        /// Business Logic: None; with a version the glossary of that version (a Draft under review) is read, otherwise the Published glossary of the portal.
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgeGlossaryListAsync() (AIAssistant.usp_Knowledge_Manage ActionId 13).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The version or portal and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgeTermResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgeGlossaryListAsync(AIKnowledgeGlossaryQueryDTO query)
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
                    query.PortalCode = ConversionHelper.LimitText(query.PortalCode, AIKnowledgeLimits.PortalCodeMaxLength);
                    result.ResultData = await repository.GetAIKnowledgeGlossaryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetGlossaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the freshness summary of every active portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the strip at the top of the AI Knowledge page that says per portal how many pages the Published catalog does not cover, how many are orphaned or thin and how many FAQ entries need a review.
        /// Request Flow: AIKnowledgeController.GetAIKnowledgeFreshness() -> AIKnowledgeService.GetAIKnowledgeFreshnessAsync() -> IAIKnowledgeRepository.GetAIKnowledgeFreshnessAsync().
        /// Validation Details: The request has no input; it must carry a user.
        /// Business Logic: None; the procedure compares the live menu with the Published version and writes nothing. A portal with no readable menu or no Published version is reported as it is.
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgeFreshnessAsync() (AIAssistant.usp_Knowledge_Freshness ActionId 1).
        /// Response Details: Success with "Data retrieved successfully." and one row per portal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list of AIKnowledgeFreshnessSummaryResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgeFreshnessAsync()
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
                    result.ResultData = await repository.GetAIKnowledgeFreshnessAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetFreshnessFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pages that are out of date.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Out Of Date Pages table: the menu pages the catalog does not cover, the catalog pages whose menu row changed and the pages with too little text.
        /// Request Flow: AIKnowledgeController.GetAIKnowledgeFreshnessList() -> AIKnowledgeService.GetAIKnowledgeFreshnessListAsync() -> IAIKnowledgeRepository.GetAIKnowledgeFreshnessListAsync().
        /// Validation Details: AIKnowledgeFreshnessQueryDTOValidator ran before the action (paging, portal code, kind 1 to 3, sort column); the request must carry a user.
        /// Business Logic: A blank portal filter is sent as none (every active portal).
        /// Repository Interaction: Calls IAIKnowledgeRepository.GetAIKnowledgeFreshnessListAsync() (AIAssistant.usp_Knowledge_Freshness ActionId 2, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The portal and kind filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgeFreshnessItemResult.</returns>
        public async Task<ResultArgs> GetAIKnowledgeFreshnessListAsync(AIKnowledgeFreshnessQueryDTO query)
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
                    query.PortalCode = ConversionHelper.LimitText(query.PortalCode, AIKnowledgeLimits.PortalCodeMaxLength);
                    result.ResultData = await repository.GetAIKnowledgeFreshnessListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.GetFreshnessListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Draft for a portal, empty or as a copy of the Published version.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Draft button of the AI Knowledge page.
        /// Request Flow: AIKnowledgeController.CreateAIKnowledgeDraft() -> AIKnowledgeService.CreateAIKnowledgeDraftAsync() -> IAIKnowledgeRepository.CreateAIKnowledgeDraftAsync().
        /// Validation Details: AIKnowledgeDraftDTOValidator ran before the action (portal code, build label within its column); the request must carry a user.
        /// Business Logic: The build label is trimmed. A portal has at most one open Draft, so a second one is refused with the id of the open one; "copy the Published version" needs a Published version
        /// (otherwise the staff create an empty Draft for the extractor). The creator is the signed-in staff user.
        /// Repository Interaction: Calls IAIKnowledgeRepository.CreateAIKnowledgeDraftAsync() (AIAssistant.usp_Knowledge_Manage ActionId 15 for a copy, ActionId 1 for an empty Draft).
        /// Response Details: Created with "Saved successfully." and the version (id and number); UnAuthorized; NotFound (portal not found or not active); Conflict (a draft is open, with its id; nothing to copy); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The portal, the build label and whether to copy the Published version.</param>
        /// <returns>ResultArgs with the new version.</returns>
        public async Task<ResultArgs> CreateAIKnowledgeDraftAsync(AIKnowledgeDraftDTO input)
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
                    input.BuildLabel = ConversionHelper.LimitText(input.BuildLabel, AIKnowledgeLimits.BuildLabelMaxLength);
                    var draft = await repository.CreateAIKnowledgeDraftAsync(input);
                    (result.StatusCode, result.StatusMessage) = draft.Id switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AIKnowledgeOutcome.DraftExists => (ErrorCodes.Conflict, AIKnowledgeMessages.DraftExists),
                        AIKnowledgeOutcome.NothingPublished => (ErrorCodes.Conflict, AIKnowledgeMessages.NothingToCopy),
                        _ => (ErrorCodes.NotFound, AIKnowledgeMessages.PortalNotFound)
                    };
                    result.ResultData = draft.Id is > 0 or AIKnowledgeOutcome.DraftExists ? draft : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.CreateDraftFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds or changes one glossary term of a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Term button of the glossary of the AI Knowledge page.
        /// Request Flow: AIKnowledgeController.SaveAIKnowledgeTerm() -> AIKnowledgeService.SaveAIKnowledgeTermAsync() -> IAIKnowledgeRepository.SaveAIKnowledgeTermAsync().
        /// Validation Details: AIKnowledgeTermDTOValidator ran before the action (both terms required and within their columns, the optional texts within theirs); the request must carry a user.
        /// Business Logic: The texts are trimmed; an empty optional text is stored as none. A term is found by its English text inside the version, so saving an existing term changes it. Only a Draft is changed.
        /// Repository Interaction: Calls IAIKnowledgeRepository.SaveAIKnowledgeTermAsync() (AIAssistant.usp_Knowledge_Manage ActionId 5 with a one-term array and nothing replaced).
        /// Response Details: Created with "Saved successfully."; UnAuthorized; Conflict ("Only a draft can be changed.", also for an unknown version); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The Draft and the term.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAIKnowledgeTermAsync(AIKnowledgeTermDTO input)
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
                    input.TermEn = ConversionHelper.LimitText(input.TermEn, AIKnowledgeLimits.TermMaxLength) ?? string.Empty;
                    input.TermEs = ConversionHelper.LimitText(input.TermEs, AIKnowledgeLimits.TermMaxLength) ?? string.Empty;
                    input.MeaningEn = ConversionHelper.LimitText(input.MeaningEn, AIKnowledgeLimits.MeaningMaxLength);
                    input.MeaningEs = ConversionHelper.LimitText(input.MeaningEs, AIKnowledgeLimits.MeaningMaxLength);
                    input.Synonyms = ConversionHelper.LimitText(input.Synonyms, AIKnowledgeLimits.SynonymsMaxLength);
                    var saved = await repository.SaveAIKnowledgeTermAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.RowsAffected > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.SaveTermFailed, input.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Publishes a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Publish button of the AI Knowledge page: the Draft becomes the version the chat reads and the previous Published version is archived.
        /// Request Flow: AIKnowledgeController.PublishAIKnowledgeVersion() -> AIKnowledgeService.PublishAIKnowledgeVersionAsync() -> IAIKnowledgeRepository.PublishAIKnowledgeVersionAsync().
        /// Validation Details: AIKnowledgeVersionIdDTOValidator ran before the action (a positive version); the request must carry a user.
        /// Business Logic: The publisher is the signed-in staff user (UserContextData), never a value of the request. The procedure does it in one transaction and the chat keeps reading the previous version until it
        /// commits. Outcomes: the version is not a Draft or does not exist (Conflict), the Draft has no page (BadRequest), the Draft has problems such as a missing parent, related page or endpoint (BadRequest, with the
        /// list of problems), the Draft is identical to the Published version (Conflict). The publish is logged with the user.
        /// Repository Interaction: Calls IAIKnowledgeRepository.PublishAIKnowledgeVersionAsync() (AIAssistant.usp_Knowledge_Manage ActionId 8).
        /// Response Details: Success with "Published successfully." and the version (number, previous version, page and term counts); UnAuthorized; Conflict; BadRequest; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The Draft.</param>
        /// <returns>ResultArgs with the published version.</returns>
        public async Task<ResultArgs> PublishAIKnowledgeVersionAsync(AIKnowledgeVersionIdDTO input)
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
                    var published = await repository.PublishAIKnowledgeVersionAsync(input);
                    (result.StatusCode, result.StatusMessage) = published.Id switch
                    {
                        > 0 => (ErrorCodes.Success, AIKnowledgeMessages.Published),
                        AIKnowledgeOutcome.NothingToPublish => (ErrorCodes.BadRequest, AIKnowledgeMessages.NothingToPublish),
                        AIKnowledgeOutcome.HasProblems => (ErrorCodes.BadRequest, AIKnowledgeMessages.PublishProblems),
                        AIKnowledgeOutcome.Identical => (ErrorCodes.Conflict, AIKnowledgeMessages.PublishIdentical),
                        _ => (ErrorCodes.Conflict, AIKnowledgeMessages.PublishNotADraft)
                    };
                    result.ResultData = published.Id is > 0 or AIKnowledgeOutcome.HasProblems ? published : null;
                    if (published.Id > 0)
                    {
                        AppLogger.LogInformation(logger, null, AIKnowledgeLogMessages.Published, published.Id, published.VersionNumber, userContext.UserId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.PublishFailed, input.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Discards a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard Draft button of the AI Knowledge page. The rows of the Draft are kept for the record; a Draft that was discarded can no longer be published or edited.
        /// Request Flow: AIKnowledgeController.DiscardAIKnowledgeDraft() -> AIKnowledgeService.DiscardAIKnowledgeDraftAsync() -> IAIKnowledgeRepository.DiscardAIKnowledgeDraftAsync().
        /// Validation Details: AIKnowledgeVersionIdDTOValidator ran before the action (a positive version); the request must carry a user.
        /// Business Logic: Only a Draft can be discarded; a Published or archived version never is. The staff user is the signed-in user.
        /// Repository Interaction: Calls IAIKnowledgeRepository.DiscardAIKnowledgeDraftAsync() (AIAssistant.usp_Knowledge_Manage ActionId 12).
        /// Response Details: Success with "The draft was discarded."; UnAuthorized; Conflict ("Only a draft can be changed.", also for an unknown version); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The Draft.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DiscardAIKnowledgeDraftAsync(AIKnowledgeVersionIdDTO input)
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
                    var discarded = await repository.DiscardAIKnowledgeDraftAsync(input);
                    (result.StatusCode, result.StatusMessage) = discarded.RowsAffected > 0 ? (ErrorCodes.Success, AIKnowledgeMessages.Discarded) : (ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.DiscardFailed, input.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Edits the staff text of one page of a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the page detail of the AI Knowledge page: the Spanish title and the purpose texts.
        /// Request Flow: AIKnowledgeController.UpdateAIKnowledgePage() -> AIKnowledgeService.UpdateAIKnowledgePageAsync() -> IAIKnowledgeRepository.UpdateAIKnowledgePageAsync().
        /// Validation Details: AIKnowledgePageUpdateDTOValidator ran before the action (a version, a page code, a Spanish title, the purposes within their columns, no control characters); the request must carry a user.
        /// Business Logic: The texts are trimmed. Only a Draft is changed; the English title, route, code and structure are not editable. The procedure renders the pack of the page again and audits the change with the
        /// signed-in staff user.
        /// Repository Interaction: Calls IAIKnowledgeRepository.UpdateAIKnowledgePageAsync() (AIAssistant.usp_Knowledge_Manage ActionId 17).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound ("The page was not found."); Conflict ("Only a draft can be changed.", also for an unknown version); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The page and its new texts.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIKnowledgePageAsync(AIKnowledgePageUpdateDTO input)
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
                    input.TitleEs = ConversionHelper.LimitText(input.TitleEs, AIKnowledgeLimits.TitleMaxLength) ?? string.Empty;
                    input.PurposeEn = ConversionHelper.LimitText(input.PurposeEn, AIKnowledgeLimits.PurposeMaxLength);
                    input.PurposeEs = ConversionHelper.LimitText(input.PurposeEs, AIKnowledgeLimits.PurposeMaxLength);
                    var updated = await repository.UpdateAIKnowledgePageAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIKnowledgeOutcome.NotFound => (ErrorCodes.NotFound, AIKnowledgeMessages.PageNotFound),
                        _ => (ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.UpdatePageFailed, input.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the sensitivity of one field of a Draft page.
        /// </summary>
        /// <remarks>
        /// Purpose: The sensitivity picker of a field in the page detail of the AI Knowledge page (0 none, 1 personal, 2 sensitive, 3 restricted).
        /// Request Flow: AIKnowledgeController.UpdateAIKnowledgeFieldSensitivity() -> AIKnowledgeService.UpdateAIKnowledgeFieldSensitivityAsync() -> IAIKnowledgeRepository.UpdateAIKnowledgeFieldSensitivityAsync().
        /// Validation Details: AIKnowledgeFieldSensitivityDTOValidator ran before the action (a version, a page code, a field code, a sensitivity of 0 to 3); the request must carry a user.
        /// Business Logic: Only a Draft is changed. The procedure renders the pack of the page again and audits the change (before and after) with the signed-in staff user. A field already at that value is not written.
        /// Repository Interaction: Calls IAIKnowledgeRepository.UpdateAIKnowledgeFieldSensitivityAsync() (AIAssistant.usp_Knowledge_Manage ActionId 18).
        /// Response Details: Success with "Updated successfully." (or "Nothing was changed." when the field already had the value); UnAuthorized; NotFound; Conflict ("Only a draft can be changed."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The field and its new sensitivity.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIKnowledgeFieldSensitivityAsync(AIKnowledgeFieldSensitivityDTO input)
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
                    var updated = await repository.UpdateAIKnowledgeFieldSensitivityAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIKnowledgeOutcome.Unchanged => (ErrorCodes.Success, AIKnowledgeMessages.NoChange),
                        AIKnowledgeOutcome.NotFound => (ErrorCodes.NotFound, AIKnowledgeMessages.FieldNotFound),
                        AIKnowledgeOutcome.InvalidSensitivity => (ErrorCodes.BadRequest, AIKnowledgeMessages.SensitivityInvalid),
                        _ => (ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIKnowledgeLogMessages.UpdateSensitivityFailed, input.VersionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
