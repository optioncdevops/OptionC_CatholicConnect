namespace CatholicConnect.Diocese.Application.Contracts.LegacyDiocese
{
    /// <summary>
    /// Service contract of the calls the Diocese portal makes to the legacy OptionC Diocese API (Doc/Migration/OptionCDioceseApi/03-implementation-plan.md section 2).
    /// Service Responsibility:
    /// - Decides whether a forwarded call may go to the legacy API and as which legacy diocese; the forwarding itself is done by the API project.
    /// </summary>
    public interface ILegacyDioceseService
    {
        #region GET Methods

        /// <summary>
        /// Checks whether the signed-in user may make a call to the legacy API and, when allowed, returns where it goes and as whom.
        /// </summary>
        /// <remarks>
        /// Purpose: Guard every forwarded call to the legacy school system on the server.
        /// Request Flow: LegacyDioceseController.ForwardLegacy{Verb}() -> ILegacyDioceseService.GetForwardAccessAsync() -> IAuthenticationService.CheckFeatureAccessAsync().
        /// Validation Details: LegacyForwardDTOValidator ran before the action.
        /// Business Logic: The endpoint must be in LegacyDioceseEndpoints with the same method; the user needs the right of the endpoint's
        /// feature (read for GET, Read/Write otherwise); the legacy API must be configured and the user's diocese linked to it (dbo.Diocese, owner
        /// decision O15: any account of a linked diocese, whoever it is, acts as the diocese's legacy user).
        /// Service Interaction: Calls IAuthenticationService.CheckFeatureAccessAsync() and ILegacyDioceseRepository.GetLegacyLinkAsync(); reads LegacyDioceseApiSetting.
        /// Response Details: Success with a LegacyForwardResult; UnAuthorized; NotFound for an endpoint that is not allowed; the refusal of the
        /// rights check (401, 403); Conflict when the diocese is not linked; InternalServerError when the legacy API is not configured or on an error.
        /// </remarks>
        /// <param name="input">The legacy controller and action of the call.</param>
        /// <param name="method">The HTTP method the call was made with.</param>
        /// <returns>ResultArgs whose ResultData is a LegacyForwardResult when the call may go ahead.</returns>
        Task<ResultArgs> GetForwardAccessAsync(LegacyForwardDTO input, HttpMethod method);

        #endregion GET Methods
    }
}
