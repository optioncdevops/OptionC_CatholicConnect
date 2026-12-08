namespace CatholicConnect.JobPortal.API.Tests.Controllers.Talent
{
    /// <summary>
    /// Hand-written fake of ITalentService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeTalentService: ITalentService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetTalentFiltersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTalentFiltersAsync()
        {
            Calls.Add(nameof(GetTalentFiltersAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records SearchTalentAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchTalentAsync(TalentQueryDTO query)
        {
            return Record(nameof(SearchTalentAsync), query);
        }

        /// <summary>Records GetTalentProfileAsync.</summary>
        /// <param name="id">The person's account id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTalentProfileAsync(int id)
        {
            return Record(nameof(GetTalentProfileAsync), id);
        }

        /// <summary>Records GetInviteJobsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInviteJobsAsync(TalentInviteJobQueryDTO query)
        {
            return Record(nameof(GetInviteJobsAsync), query);
        }

        /// <summary>Records GetSentInvitationsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSentInvitationsAsync(TalentSentInvitationQueryDTO query)
        {
            return Record(nameof(GetSentInvitationsAsync), query);
        }

        /// <summary>Records InviteToApplyAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> InviteToApplyAsync(InvitationDTO input)
        {
            return Record(nameof(InviteToApplyAsync), input);
        }

        /// <summary>Records WithdrawInvitationAsync.</summary>
        /// <param name="id">The invitation id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> WithdrawInvitationAsync(int id)
        {
            return Record(nameof(WithdrawInvitationAsync), id);
        }

        /// <summary>Records one call with its argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object input)
        {
            Calls.Add(name);
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="TalentController"/> (PHASE.md section 3): the class needs a token and a current Poster; each action has its verb and catalog name;
    /// the search, the profile, the invite form and the invite carry the Talent rate policy and the others do not; the invite body is limited to 16 KB; each
    /// action calls the service once with its argument and the service status becomes the HTTP answer (201, 404, 409, 422).
    /// </summary>
    public class TalentControllerTests
    {
        private readonly FakeTalentService _service = new();

        [Fact]
        public void Controller_RequiresATokenAndAPoster()
        {
            Assert.NotNull(typeof(TalentController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(TalentController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.DoesNotContain(typeof(TalentController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(TalentController.GetTalentFilters), TalentActionName.GetTalentFilters, "GET")]
        [InlineData(nameof(TalentController.SearchTalent), TalentActionName.SearchTalent, "GET")]
        [InlineData(nameof(TalentController.GetTalentProfile), TalentActionName.GetTalentProfile, "GET")]
        [InlineData(nameof(TalentController.GetInviteJobs), TalentActionName.GetInviteJobs, "GET")]
        [InlineData(nameof(TalentController.GetSentInvitations), TalentActionName.GetSentInvitations, "GET")]
        [InlineData(nameof(TalentController.InviteToApply), TalentActionName.InviteToApply, "POST")]
        [InlineData(nameof(TalentController.WithdrawInvitation), TalentActionName.WithdrawInvitation, "PUT")]
        public void Action_HasItsVerbAndName(string action, string name, string verb)
        {
            Assert.Equal(verb, Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(TalentController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(TalentController), action)).Name);
        }

        [Theory]
        [InlineData(nameof(TalentController.SearchTalent), true)]
        [InlineData(nameof(TalentController.GetTalentProfile), true)]
        [InlineData(nameof(TalentController.GetInviteJobs), true)]
        [InlineData(nameof(TalentController.InviteToApply), true)]
        [InlineData(nameof(TalentController.GetTalentFilters), false)]
        [InlineData(nameof(TalentController.GetSentInvitations), false)]
        [InlineData(nameof(TalentController.WithdrawInvitation), false)]
        public void Action_CarriesTheTalentRatePolicyWhereTheDesignSaysSo(string action, bool limited)
        {
            var policies = ActionResults.AttributesOf<EnableRateLimitingAttribute>(typeof(TalentController), action);
            Assert.Equal(limited ? [PublicRateLimit.TalentPolicy] : [], policies.Select(policy => policy.PolicyName));
        }

        [Fact]
        public void InviteToApply_LimitsTheBodyTo16Kb()
        {
            Assert.Equal(InvitationLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(TalentController), nameof(TalentController.InviteToApply)))).MaxRequestBodySize);
        }

        [Fact]
        public async Task Actions_ServiceSucceeds_Return200AndPassTheArgument()
        {
            var controller = new TalentController(_service);
            var search = new TalentQueryDTO { SkillIds = [1] };
            var form = new TalentInviteJobQueryDTO { SeekerId = 3 };
            var sent = new TalentSentInvitationQueryDTO { Status = 1 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetTalentFilters()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SearchTalent(search)));
            Assert.Same(search, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetTalentProfile(3)));
            Assert.Equal(3, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetInviteJobs(form)));
            Assert.Same(form, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetSentInvitations(sent)));
            Assert.Same(sent, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.WithdrawInvitation(9)));
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(6, _service.Calls.Count);
        }

        [Fact]
        public async Task InviteToApply_Created_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = JobPortalMessages.InvitationSent };
            var input = new InvitationDTO { SeekerId = 3, JobId = 5 };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await new TalentController(_service).InviteToApply(input)));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Actions_ServiceRefuses_ReturnTheMatchingStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.TalentProfileNotFound };
            var controller = new TalentController(_service);

            Assert.Equal(status, ActionResults.StatusOf(await controller.GetTalentProfile(3)));
            Assert.Equal(status, ActionResults.StatusOf(await controller.InviteToApply(new InvitationDTO())));
            Assert.Equal(status, ActionResults.StatusOf(await controller.WithdrawInvitation(1)));
        }

        [Fact]
        public async Task TooManyRequests_BecomesA429ThroughTheResultFilter()
        {
            _service.Answer = new ResultArgs { StatusCode = JobPortalErrorCodes.TooManyRequests, StatusMessage = JobPortalMessages.InvitationsTooFast };
            var result = await new TalentController(_service).InviteToApply(new InvitationDTO());
            var context = new ResultExecutingContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), [], result, new TalentController(_service));

            new TooManyRequestsResultFilter().OnResultExecuting(context);

            Assert.Equal(StatusCodes.Status429TooManyRequests, ActionResults.StatusOf(result));
        }
    }
}
