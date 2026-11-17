namespace CatholicConnect.Donor.API.Tests.Controllers.Giving
{
    /// <summary>
    /// Tests of GivingController: Donor only, the verbs (the save is a POST, legacy defect 5), no user, donor, provider id or return address in
    /// the inputs (legacy defect 4), the service call and the status mapping.
    /// </summary>
    public class GivingControllerTests
    {
        private readonly FakeGivingService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private GivingController Controller()
        {
            return new GivingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Donor role.</summary>
        [Fact]
        public void Class_NeedsATokenAndTheDonorRole()
        {
            Assert.NotNull(typeof(GivingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(GivingController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(GivingController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>No input names a user, a donor, a provider id, a payment status or a return address.</summary>
        [Fact]
        public void Inputs_CarryNoUserDonorProviderOrStatus()
        {
            Type[] inputs = [typeof(DonationTargetDTO), typeof(DonationSaveDTO), typeof(DonationValuesDTO), typeof(ScheduleKeyDTO), typeof(ScheduleStopDTO), typeof(SingleGivingQueryDTO), typeof(RecurringGivingQueryDTO), typeof(FailedDonationQueryDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "DonatedBy" or "OrgId" or "CreatedBy" or "PaymentStatusId" or "ProviderReference" or "MMOrgId" or "MMUserId" or "RedirectUrl" or "FuzeId");
        }

        /// <summary>Each action has its verb.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(GivingController.GetDonationForm), typeof(HttpGetAttribute))]
        [InlineData(nameof(GivingController.SaveDonation), typeof(HttpPostAttribute))]
        [InlineData(nameof(GivingController.GetSchedule), typeof(HttpGetAttribute))]
        [InlineData(nameof(GivingController.GetSingleGiving), typeof(HttpGetAttribute))]
        [InlineData(nameof(GivingController.GetRecurringGiving), typeof(HttpGetAttribute))]
        [InlineData(nameof(GivingController.GetFailedDonations), typeof(HttpGetAttribute))]
        [InlineData(nameof(GivingController.UpdateSchedule), typeof(HttpPutAttribute))]
        [InlineData(nameof(GivingController.StopSchedule), typeof(HttpPutAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(GivingController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>The status of GetDonationForm is the service status (404 for an event or organisation that is not the caller's).</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDonationForm_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var target = new DonationTargetDTO { EventId = 27 };

            var result = await Controller().GetDonationForm(target);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGivingService.GetDonationFormAsync)], _service.Calls);
            Assert.Same(target, _service.LastArguments[0]);
        }

        /// <summary>The status of SaveDonation is the service status: 201 saved or funded, 404, 422 (not available, invalid, rejected), 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveDonation_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new DonationSaveDTO { EventId = 27, Amount = 100m };

            var result = await Controller().SaveDonation(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGivingService.SaveDonationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>The status of GetSchedule is the service status (404 for a record that is not the caller's).</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetSchedule_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var key = new ScheduleKeyDTO { ScheduleId = 77 };

            var result = await Controller().GetSchedule(key);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGivingService.GetScheduleAsync)], _service.Calls);
            Assert.Same(key, _service.LastArguments[0]);
        }

        /// <summary>The status of UpdateSchedule is the service status: 200, 404, 422 (not editable, invalid, rejected), 500; key and body reach the service.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateSchedule_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var key = new ScheduleKeyDTO { DonationId = 501 };
            var input = new DonationValuesDTO { Amount = 40m };

            var result = await Controller().UpdateSchedule(key, input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGivingService.UpdateScheduleAsync)], _service.Calls);
            Assert.Same(key, _service.LastArguments[0]);
            Assert.Same(input, _service.LastArguments[1]);
        }

        /// <summary>The status of StopSchedule is the service status: 200, 404, 422 (already stopped), 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task StopSchedule_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new ScheduleStopDTO { ScheduleId = 77, StopOn = DateTime.Today };

            var result = await Controller().StopSchedule(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IGivingService.StopScheduleAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>The three lists pass their query to the service and answer its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Lists_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var single = new SingleGivingQueryDTO { IsOnline = true };
            var recurring = new RecurringGivingQueryDTO { IsActive = false };
            var failed = new FailedDonationQueryDTO { ListKind = GivingLimits.FailedListCheque };

            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetSingleGiving(single)));
            Assert.Same(single, _service.LastArguments[0]);
            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetRecurringGiving(recurring)));
            Assert.Same(recurring, _service.LastArguments[0]);
            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetFailedDonations(failed)));
            Assert.Same(failed, _service.LastArguments[0]);
            Assert.Equal([nameof(IGivingService.GetSingleGivingAsync), nameof(IGivingService.GetRecurringGivingAsync), nameof(IGivingService.GetFailedDonationsAsync)], _service.Calls);
        }
    }
}
