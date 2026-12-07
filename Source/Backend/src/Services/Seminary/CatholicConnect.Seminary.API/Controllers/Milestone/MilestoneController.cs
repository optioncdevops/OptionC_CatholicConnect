namespace CatholicConnect.Seminary.API.Controllers.Milestone
{
    /// <summary>
    /// API controller of Milestones (feature 8; URD 7.9, 8.7): petitions with their canonical checks and their steps. Every action needs a Seminary Portal token with an entered seminary and
    /// the right on the feature; every step but the vote also needs the Formation Decisions group. Who may vote and the spiritual director's exclusion are checked in the database.
    /// Service Responsibility:
    /// - IMilestoneService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Milestones)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Milestone.ControllerDescription)]
    public class MilestoneController(IMilestoneService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Milestones pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and Add Petition.
        /// Request Flow: Client API GET -> MilestoneController.GetMilestoneLookups() -> IMilestoneService.GetLookupsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Milestones.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.GetLookupsAsync().
        /// Response Details: Standard ResultArgs holding a MilestoneLookupsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetMilestoneLookups)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.GetMilestoneLookupsSummary, Description = SeminarySwaggerOperationDocs.Milestone.GetMilestoneLookupsDescription)]
        public async Task<IActionResult> GetMilestoneLookups()
        {
            return ApiResultArgs(await service.GetLookupsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the petitions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Milestones list (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> MilestoneController.GetPetitions() -> IMilestoneService.GetListAsync() -> Database.
        /// Validation Details: PetitionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Milestones.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PetitionListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetPetitions)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.GetPetitionsSummary, Description = SeminarySwaggerOperationDocs.Milestone.GetPetitionsDescription)]
        public async Task<IActionResult> GetPetitions([FromQuery] PetitionQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one petition.
        /// </summary>
        /// <remarks>
        /// Purpose: The petition page.
        /// Request Flow: Client API GET -> MilestoneController.GetPetition() -> IMilestoneService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Milestones; who sees which petition is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a PetitionDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The petition.</param>
        /// <returns>The petition.</returns>
        /// <response code="200">The petition.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not a petition the caller sees.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetPetition)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.GetPetitionSummary, Description = SeminarySwaggerOperationDocs.Milestone.GetPetitionDescription)]
        public async Task<IActionResult> GetPetition(int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Enters a paper petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Petition.
        /// Request Flow: Client API POST -> MilestoneController.AddPetition() -> IMilestoneService.AddAsync() -> Database.
        /// Validation Details: AddPetitionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Milestones and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The petition was entered.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not an Active seminarian of the seminary.</response>
        /// <response code="409">A petition for the milestone is open or received.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Milestones, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.AddPetition)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.AddPetitionSummary, Description = SeminarySwaggerOperationDocs.Milestone.AddPetitionDescription)]
        public async Task<IActionResult> AddPetition([FromBody] AddPetitionDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the facts of a petition's checks.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Petition Details.
        /// Request Flow: Client API PUT -> MilestoneController.SavePetitionDetails() -> IMilestoneService.SaveFactsAsync() -> Database.
        /// Validation Details: PetitionFactsDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Milestones and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.SaveFactsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The petition and its facts.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The details were saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a petition the caller sees.</response>
        /// <response code="422">The petition is past the vote.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Milestones, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.SavePetitionDetails)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.SavePetitionDetailsSummary, Description = SeminarySwaggerOperationDocs.Milestone.SavePetitionDetailsDescription)]
        public async Task<IActionResult> SavePetitionDetails([FromBody] PetitionFactsDTO input)
        {
            return ApiResultArgs(await service.SaveFactsAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Opens the vote on a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Voting.
        /// Request Flow: Client API PUT -> MilestoneController.OpenPetitionVoting() -> IMilestoneService.OpenVotingAsync() -> Database.
        /// Validation Details: PetitionRefDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Milestones and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.OpenVotingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The vote was opened.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a petition the caller sees.</response>
        /// <response code="422">The petition is not Petitioned.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Milestones, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.OpenPetitionVoting)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.OpenPetitionVotingSummary, Description = SeminarySwaggerOperationDocs.Milestone.OpenPetitionVotingDescription)]
        public async Task<IActionResult> OpenPetitionVoting([FromBody] PetitionRefDTO input)
        {
            return ApiResultArgs(await service.OpenVotingAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the caller's vote on a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote.
        /// Request Flow: Client API PUT -> MilestoneController.VoteOnPetition() -> IMilestoneService.VoteAsync() -> Database.
        /// Validation Details: PetitionVoteDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Milestones; Formator or Faculty is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.VoteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The petition, the vote and the comment.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The vote was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, not a voter, or his spiritual director.</response>
        /// <response code="404">Not a petition the caller sees.</response>
        /// <response code="422">The petition is not in Voting.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.VoteOnPetition)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.VoteOnPetitionSummary, Description = SeminarySwaggerOperationDocs.Milestone.VoteOnPetitionDescription)]
        public async Task<IActionResult> VoteOnPetition([FromBody] PetitionVoteDTO input)
        {
            return ApiResultArgs(await service.VoteAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sends a petition to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Send To Sponsor.
        /// Request Flow: Client API PUT -> MilestoneController.SendPetitionToSponsor() -> IMilestoneService.SendToSponsorAsync() -> Database.
        /// Validation Details: SendToSponsorDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Milestones and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.SendToSponsorAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The petition, the recommendation and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The petition was sent.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a petition the caller sees.</response>
        /// <response code="422">Already sent, or a canonical check fails.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Milestones, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.SendPetitionToSponsor)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.SendPetitionToSponsorSummary, Description = SeminarySwaggerOperationDocs.Milestone.SendPetitionToSponsorDescription)]
        public async Task<IActionResult> SendPetitionToSponsor([FromBody] SendToSponsorDTO input)
        {
            return ApiResultArgs(await service.SendToSponsorAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the sponsor's decision on a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Decision.
        /// Request Flow: Client API PUT -> MilestoneController.RecordPetitionDecision() -> IMilestoneService.RecordDecisionAsync() -> Database.
        /// Validation Details: PetitionDecisionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Milestones and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.RecordDecisionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The petition and the decision.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The decision was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a petition the caller sees.</response>
        /// <response code="422">The petition is not Sent To Sponsor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Milestones, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.RecordPetitionDecision)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.RecordPetitionDecisionSummary, Description = SeminarySwaggerOperationDocs.Milestone.RecordPetitionDecisionDescription)]
        public async Task<IActionResult> RecordPetitionDecision([FromBody] PetitionDecisionDTO input)
        {
            return ApiResultArgs(await service.RecordDecisionAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the ceremony of a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Ceremony.
        /// Request Flow: Client API PUT -> MilestoneController.RecordCeremony() -> IMilestoneService.RecordCeremonyAsync() -> Database.
        /// Validation Details: CeremonyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Milestones and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMilestoneService.RecordCeremonyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The petition and the ceremony.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The ceremony was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a petition the caller sees.</response>
        /// <response code="422">Not Called, or the ordaining bishop or the dimissorial letter is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Milestones, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.RecordCeremony)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Milestone.RecordCeremonySummary, Description = SeminarySwaggerOperationDocs.Milestone.RecordCeremonyDescription)]
        public async Task<IActionResult> RecordCeremony([FromBody] CeremonyDTO input)
        {
            return ApiResultArgs(await service.RecordCeremonyAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
