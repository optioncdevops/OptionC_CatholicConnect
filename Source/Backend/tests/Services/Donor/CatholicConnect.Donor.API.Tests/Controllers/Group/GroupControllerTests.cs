namespace CatholicConnect.Donor.API.Tests.Controllers.Group
{
    /// <summary>
    /// Tests for <see cref="GroupController"/>: a token and the Donor role are required, no body or query carries a user id, each action has its
    /// verb, calls its service method once with the bound input and maps the status of the ResultArgs to the HTTP answer (403 a group the
    /// caller does not administer, 404, 409, 422).
    /// </summary>
    public class GroupControllerTests
    {
        private readonly FakeGroupServices _service = new();

        private GroupController Controller()
        {
            return new GroupController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheDonorRole()
        {
            Assert.NotNull(typeof(GroupController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(GroupController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Fact]
        public void Inputs_CarryNoUserOrOrganization()
        {
            Type[] inputs = [typeof(GroupCreateDTO), typeof(GroupUpdateDTO), typeof(GroupInviteDTO), typeof(GroupMembersDTO), typeof(GroupRespondDTO), typeof(GroupIdDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "OrgId" or "OrganizationId" or "CreatedBy" or "InvitedBy");
        }

        [Theory]
        [InlineData(nameof(GroupController.GetCreated), typeof(HttpGetAttribute))]
        [InlineData(nameof(GroupController.GetReferred), typeof(HttpGetAttribute))]
        [InlineData(nameof(GroupController.GetById), typeof(HttpGetAttribute))]
        [InlineData(nameof(GroupController.GetPendingInvitations), typeof(HttpGetAttribute))]
        [InlineData(nameof(GroupController.Create), typeof(HttpPostAttribute))]
        [InlineData(nameof(GroupController.Invite), typeof(HttpPostAttribute))]
        [InlineData(nameof(GroupController.Update), typeof(HttpPutAttribute))]
        [InlineData(nameof(GroupController.UpdateMembers), typeof(HttpPutAttribute))]
        [InlineData(nameof(GroupController.Respond), typeof(HttpPutAttribute))]
        [InlineData(nameof(GroupController.Exit), typeof(HttpPutAttribute))]
        [InlineData(nameof(GroupController.MarkRead), typeof(HttpPutAttribute))]
        [InlineData(nameof(GroupController.Delete), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(GroupController.RemoveMember), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(GroupController.DeletePendingInvitation), typeof(HttpDeleteAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(GroupController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetCreated_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new GroupQueryDTO { Search = "Fam" };

            var result = await Controller().GetCreated(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGroupService.GetCreatedAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetReferred_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetReferred(new GroupQueryDTO());

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGroupService.GetReferredAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetById_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetById(9);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task GetPendingInvitations_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = DonorMessages.NotGroupAdmin };

            var result = await Controller().GetPendingInvitations(9);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task Create_ServiceCreates_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new GroupCreateDTO { GroupName = "Family", Purpose = "Christmas" };

            var result = await Controller().Create(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Invite_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new GroupInviteDTO { GroupId = 9, Emails = ["a@example.org"] };

            var result = await Controller().Invite(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Update_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Update(new GroupUpdateDTO { GroupId = 9 });

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGroupService.UpdateAsync)], _service.Calls);
        }

        [Fact]
        public async Task UpdateMembers_RelationTypeInvalid_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DonorMessages.RelationTypeInvalid };

            var result = await Controller().UpdateMembers(new GroupMembersDTO { GroupId = 9 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task Respond_ServiceSucceeds_ReturnsOk()
        {
            var input = new GroupRespondDTO { GroupId = 9, Accept = true };

            var result = await Controller().Respond(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ExitAndMarkRead_CallTheirServiceMethods()
        {
            await Controller().Exit(new GroupIdDTO { GroupId = 9 });
            await Controller().MarkRead(new GroupIdDTO { GroupId = 9 });

            Assert.Equal([nameof(IGroupService.ExitAsync), nameof(IGroupService.MarkReadAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Delete_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Delete(9);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task RemoveMember_CreatorRefused_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DonorMessages.CreatorNotRemovable };

            var result = await Controller().RemoveMember(9, 4);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task DeletePendingInvitation_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeletePendingInvitation(9, 3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(3, _service.LastArgument);
        }
    }
}
