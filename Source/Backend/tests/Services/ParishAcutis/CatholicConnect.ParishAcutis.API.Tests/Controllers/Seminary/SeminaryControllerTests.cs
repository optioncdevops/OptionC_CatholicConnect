namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Seminary
{
    /// <summary>
    /// Tests for <see cref="SeminaryController"/>: the class is protected by the token and the Seminaries right, each action has its verb and catalog name, calls its
    /// service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class SeminaryControllerTests
    {
        /// <summary>The fake service the controller calls.</summary>
        private readonly FakeSeminaryService _service = new();

        /// <summary>Builds the controller over the fake service with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SeminaryController Controller()
        {
            return new SeminaryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Seminaries feature (18).</summary>
        [Fact]
        public void Class_RequiresATokenAndTheSeminariesRight()
        {
            Assert.NotNull(typeof(SeminaryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Seminaries, typeof(SeminaryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(18, (int)ParishAcutisFeature.Seminaries);
        }

        /// <summary>Each action has its HTTP verb and its catalog action name.</summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames()
        {
            var type = typeof(SeminaryController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(SeminaryController.GetSeminaries)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(SeminaryController.GetSeminary)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(SeminaryController.GetSeminaryOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(SeminaryController.SaveSeminary)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(SeminaryController.UpdateSeminary)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(SeminaryController.SetSeminaryStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(SeminaryController.TransferSeminaryOwnership)));
            foreach (string action in new[] { nameof(SeminaryController.GetSeminaries), nameof(SeminaryController.GetSeminary), nameof(SeminaryController.GetSeminaryOptions), nameof(SeminaryController.SaveSeminary), nameof(SeminaryController.UpdateSeminary), nameof(SeminaryController.SetSeminaryStatus), nameof(SeminaryController.TransferSeminaryOwnership) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        /// <summary>The bodies of the add, update, status and transfer actions are JSON.</summary>
        [Fact]
        public void Bodies_AreJson()
        {
            foreach (string action in new[] { nameof(SeminaryController.SaveSeminary), nameof(SeminaryController.UpdateSeminary), nameof(SeminaryController.SetSeminaryStatus), nameof(SeminaryController.TransferSeminaryOwnership) })
            {
                Assert.NotNull(typeof(SeminaryController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }
        }

        /// <summary>No input carries an audit column or a user id: the user comes from the token.</summary>
        [Fact]
        public void Inputs_DoNotAcceptAnAuditValueOrAUser()
        {
            foreach (var type in new[] { typeof(AcutisSeminaryDTO), typeof(AcutisSeminaryUpdateDTO), typeof(AcutisSeminaryStatusDTO), typeof(AcutisSeminaryTransferDTO), typeof(AcutisSeminaryQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("UserId", names);
            }
        }

        /// <summary>The list passes the query to the service and answers 200.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaries_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new AcutisSeminaryQueryDTO { OwnerType = 2, IsActive = true, Search = "St" };

            var result = await Controller().GetSeminaries(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISeminaryService.GetSeminaryListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>The read maps the service's status to the HTTP answer and passes the id.</summary>
        /// <param name="code">The status of the service answer.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        public async Task GetSeminary_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSeminary(4);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISeminaryService.GetSeminaryByIdAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        /// <summary>The options call the service once and answer 200.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetSeminaryOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISeminaryService.GetSeminaryOptionsAsync)], _service.Calls);
        }

        /// <summary>The add maps the service's status (201, 409, 422, 500, 401) and passes the form.</summary>
        /// <param name="code">The status of the service answer.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSeminary_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new AcutisSeminaryDTO { Name = "St Joseph" };

            var result = await Controller().SaveSeminary(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISeminaryService.AddSeminaryAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>The update maps the service's status (200, 404, 409, 422) and passes the form.</summary>
        /// <param name="code">The status of the service answer.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UpdateSeminary_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new AcutisSeminaryUpdateDTO { Id = 4, Name = "St Joseph" };

            var result = await Controller().UpdateSeminary(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISeminaryService.UpdateSeminaryAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>The status change maps the service's status (200, 404) and passes the body.</summary>
        /// <param name="code">The status of the service answer.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task SetSeminaryStatus_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new AcutisSeminaryStatusDTO { Id = 4, IsActive = false };

            var result = await Controller().SetSeminaryStatus(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISeminaryService.SetSeminaryStatusAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>The transfer maps the service's status (200, 404, 409, 422) and passes the form.</summary>
        /// <param name="code">The status of the service answer.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task TransferSeminaryOwnership_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new AcutisSeminaryTransferDTO { Id = 4, OwnerType = 1, OwnerDioceseId = 9, Reason = "Handover", EffectiveDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) };

            var result = await Controller().TransferSeminaryOwnership(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISeminaryService.TransferSeminaryOwnershipAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
