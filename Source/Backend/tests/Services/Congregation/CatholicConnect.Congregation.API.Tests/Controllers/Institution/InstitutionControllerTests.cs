namespace CatholicConnect.Congregation.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionController"/> of the Congregation portal (Institutions phase IN1): the class is protected by the token and the Institutions feature (8,
    /// formerly Works) for a Provincial only, the actions carry their verbs and body sources, and each action calls its service method once with its argument and maps the
    /// status of the ResultArgs.
    /// </summary>
    public class InstitutionControllerTests
    {
        private readonly FakeInstitutionService _service = new();
        private readonly FakeInstitutionInvitationService _invitation = new();

        private InstitutionController Controller()
        {
            return new InstitutionController(_service, _invitation) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInstitutionsFeatureForAProvincial()
        {
            var controller = typeof(InstitutionController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AuthorizeAttribute>()!.AuthenticationSchemes);
            Assert.Equal(CongregationFeature.Institutions, access.Feature);
            Assert.True(access.ProvincialOnly);
            foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Equal(method.Name, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            }
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndBodies()
        {
            var type = typeof(InstitutionController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutionOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetSimilarInstitutions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutionAdministrators)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(InstitutionController.SaveInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.UpdateInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.CloseInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.ReopenInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.RevokeInstitutionAdministrator)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.ReplaceInstitutionAdministrator)));
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.RevokeInstitutionAdministrator))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.ReplaceInstitutionAdministrator))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(InstitutionController.DeleteInstitution)));
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.SaveInstitution))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.UpdateInstitution))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.CloseInstitution))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.GetInstitutions))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.GetSimilarInstitutions))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        [Fact]
        public async Task InstitutionActions_CallTheirServiceMethodsWithTheirArguments()
        {
            var query = new InstitutionQueryDTO { Search = "St" };
            var similar = new InstitutionSimilarQueryDTO { Name = "St Mary", SponsorPresenceId = 12 };
            var add = new InstitutionDTO { Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = 3, SponsorPresenceId = 12 };
            var update = new InstitutionUpdateDTO { Id = 4, Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = 3, SponsorPresenceId = 12 };
            var close = new InstitutionCloseDTO { Id = 4, ClosedOn = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc) };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitutions(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitution(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitutionOptions()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetSimilarInstitutions(similar)));
            Assert.Same(similar, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitutionAdministrators(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().SaveInstitution(add)));
            Assert.Same(add, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().UpdateInstitution(update)));
            Assert.Same(update, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().CloseInstitution(close)));
            Assert.Same(close, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().ReopenInstitution(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().DeleteInstitution(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal([nameof(IInstitutionService.GetListAsync), nameof(IInstitutionService.GetByIdAsync), nameof(IInstitutionService.GetOptionsAsync), nameof(IInstitutionService.GetSimilarAsync), nameof(IInstitutionService.GetAdministratorsAsync), nameof(IInstitutionService.AddAsync), nameof(IInstitutionService.UpdateAsync), nameof(IInstitutionService.CloseAsync), nameof(IInstitutionService.ReopenAsync), nameof(IInstitutionService.DeleteAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveInstitution_ServiceCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };

            var result = await Controller().SaveInstitution(new InstitutionDTO());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveInstitution_CongregationNotPresent_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.InstitutionCongregationNotPresent };

            var result = await Controller().SaveInstitution(new InstitutionDTO { SponsorKind = 3, SponsorPresenceId = 99 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveInstitution_ServiceConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.InstitutionNameExists };

            var result = await Controller().SaveInstitution(new InstitutionDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateInstitution_ServiceForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DPCommonMessages.InstitutionNotOwned };

            var result = await Controller().UpdateInstitution(new InstitutionUpdateDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetInstitution_ServiceNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetInstitution(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task AdministratorActions_CallTheInvitationServiceWithTheirBodies()
        {
            var revoke = new InstitutionAdministratorRevokeDTO { InstitutionId = 4, StaffId = 9 };
            var replace = new InstitutionAdministratorReplaceDTO { InstitutionId = 4, AdminFirstName = "Cy", AdminLastName = "New", AdminEmail = "cy@example.org" };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().RevokeInstitutionAdministrator(revoke)));
            Assert.Same(revoke, _invitation.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().ReplaceInstitutionAdministrator(replace)));
            Assert.Same(replace, _invitation.LastArgument);
            Assert.Equal([nameof(IInstitutionInvitationService.RevokeAdminAsync), nameof(IInstitutionInvitationService.ReplaceAdminAsync)], _invitation.Calls);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task RevokeInstitutionAdministrator_NotOwned_Returns403()
        {
            _invitation.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DPCommonMessages.InstitutionNotOwned };

            var result = await Controller().RevokeInstitutionAdministrator(new InstitutionAdministratorRevokeDTO { InstitutionId = 4 });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ReplaceInstitutionAdministrator_ServiceConflict_Returns409()
        {
            _invitation.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.InstitutionAdminInstitutionClosed };

            var result = await Controller().ReplaceInstitutionAdministrator(new InstitutionAdministratorReplaceDTO { InstitutionId = 4 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
