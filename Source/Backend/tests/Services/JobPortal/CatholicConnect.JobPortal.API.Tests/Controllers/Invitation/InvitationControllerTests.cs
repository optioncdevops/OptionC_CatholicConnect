namespace CatholicConnect.JobPortal.API.Tests.Controllers.Invitation
{
    /// <summary>
    /// Hand-written fake of IInvitationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeInvitationService: IInvitationService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetMyInvitationsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyInvitationsAsync(MyInvitationQueryDTO query)
        {
            return Record(nameof(GetMyInvitationsAsync), query);
        }

        /// <summary>Records GetBlockedEmployersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBlockedEmployersAsync(BlockedEmployerQueryDTO query)
        {
            return Record(nameof(GetBlockedEmployersAsync), query);
        }

        /// <summary>Records DeclineInvitationAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeclineInvitationAsync(InvitationDeclineDTO input)
        {
            return Record(nameof(DeclineInvitationAsync), input);
        }

        /// <summary>Records UnblockEmployerAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UnblockEmployerAsync(EmployerBlockDTO input)
        {
            return Record(nameof(UnblockEmployerAsync), input);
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
    /// Tests for <see cref="InvitationController"/> (PHASE.md section 3): the class needs a token and a current Job Seeker; each action has its verb and catalog
    /// name; the two writes are limited to 16 KB; each action calls the service once with its argument and the service status becomes the HTTP answer.
    /// </summary>
    public class InvitationControllerTests
    {
        private readonly FakeInvitationService _service = new();

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(InvitationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(InvitationController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.Null(typeof(InvitationController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.DoesNotContain(typeof(InvitationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(InvitationController.GetMyInvitations), TalentActionName.GetMyInvitations, "GET")]
        [InlineData(nameof(InvitationController.GetBlockedEmployers), TalentActionName.GetBlockedEmployers, "GET")]
        [InlineData(nameof(InvitationController.DeclineInvitation), TalentActionName.DeclineInvitation, "PUT")]
        [InlineData(nameof(InvitationController.UnblockEmployer), TalentActionName.UnblockEmployer, "PUT")]
        public void Action_HasItsVerbAndName(string action, string name, string verb)
        {
            Assert.Equal(verb, Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(InvitationController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(InvitationController), action)).Name);
        }

        [Theory]
        [InlineData(nameof(InvitationController.DeclineInvitation))]
        [InlineData(nameof(InvitationController.UnblockEmployer))]
        public void Writes_LimitTheBodyTo16Kb(string action)
        {
            Assert.Equal(InvitationLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(InvitationController), action))).MaxRequestBodySize);
        }

        [Fact]
        public async Task Actions_ServiceSucceeds_Return200AndPassTheArgument()
        {
            var controller = new InvitationController(_service);
            var mine = new MyInvitationQueryDTO { PendingOnly = false };
            var blocks = new BlockedEmployerQueryDTO();
            var decline = new InvitationDeclineDTO { Id = 4, BlockEmployer = true };
            var unblock = new EmployerBlockDTO { EmployerKind = 3, EmployerId = 99 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetMyInvitations(mine)));
            Assert.Same(mine, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetBlockedEmployers(blocks)));
            Assert.Same(blocks, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.DeclineInvitation(decline)));
            Assert.Same(decline, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.UnblockEmployer(unblock)));
            Assert.Same(unblock, _service.LastArgument);
            Assert.Equal(4, _service.Calls.Count);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Writes_ServiceRefuses_ReturnTheMatchingStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.InvitationNotFound };
            var controller = new InvitationController(_service);

            Assert.Equal(status, ActionResults.StatusOf(await controller.DeclineInvitation(new InvitationDeclineDTO())));
            Assert.Equal(status, ActionResults.StatusOf(await controller.UnblockEmployer(new EmployerBlockDTO())));
        }
    }
}
