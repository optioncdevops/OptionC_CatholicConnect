namespace CatholicConnect.Parish.API.Tests.Controllers.ConnectCard
{
    /// <summary>
    /// Tests for <see cref="ConnectCardController"/>: the class is protected by the token and the Connect Cards feature (18), no action overrides it or is
    /// anonymous, each action carries its verb and action name, the saves and the image upload read a multipart form and the other actions the query string
    /// (the options read takes nothing), no request carries a parish, a user, a role, an author, an audit value or a stored file name, each action calls its
    /// service method once with the request values and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged (the adds answer 201),
    /// and the background and gallery image reads answer the image itself with nosniff.
    /// </summary>
    public class ConnectCardControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(ConnectCardController.GetConnectCards), nameof(ConnectCardController.GetConnectCard), nameof(ConnectCardController.GetConnectCardOptions),
            nameof(ConnectCardController.GetConnectCardBackground), nameof(ConnectCardController.GetConnectCardImage), nameof(ConnectCardController.SaveConnectCard),
            nameof(ConnectCardController.SaveConnectCardImage), nameof(ConnectCardController.UpdateConnectCard), nameof(ConnectCardController.DeleteConnectCard),
            nameof(ConnectCardController.DeleteConnectCardImage)
        ];

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

        private readonly FakeConnectCardService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets the content types an image is served with.</summary>
        public static TheoryData<string> ContentTypes { get; } = [ParishFilePaths.JpegContentType, ParishFilePaths.PngContentType];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ConnectCardController Create()
        {
            return new ConnectCardController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>An uploaded PNG image.</summary>
        /// <returns>The image.</returns>
        private static FormFile Png()
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "file", "cover.png");
        }

        /// <summary>A valid add form of a Page Card.</summary>
        /// <returns>The form.</returns>
        private static ConnectCardDTO Form()
        {
            return new ConnectCardDTO { TypeId = ConnectCardLimits.PageCardTypeId, Name = "Welcome", DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30), Content = "Welcome home.", RoleIds = [4, 5], Background = Png() };
        }

        /// <summary>The controller requires a token and the Connect Cards feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheConnectCardsFeature()
        {
            var controller = typeof(ConnectCardController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.ConnectCards, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(controller.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.Equal(18, (int)ParishFeature.ConnectCards);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ConnectCardController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ConnectCardController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ConnectCardController), action)).Name);
        }

        /// <summary>The controller declares exactly the ten actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheTenActions()
        {
            string[] actions = [.. typeof(ConnectCardController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConnectCardController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ConnectCardController), nameof(ConnectCardController.SaveConnectCard)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ConnectCardController), nameof(ConnectCardController.SaveConnectCardImage)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ConnectCardController), nameof(ConnectCardController.UpdateConnectCard)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ConnectCardController), nameof(ConnectCardController.DeleteConnectCard)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ConnectCardController), nameof(ConnectCardController.DeleteConnectCardImage)));
            Assert.Equal(5, _actions.Count(name => name.StartsWith("Get", StringComparison.Ordinal)));
        }

        /// <summary>The saves and the image upload read their form, with the image, from a multipart form.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(ConnectCardController.SaveConnectCard))]
        [InlineData(nameof(ConnectCardController.SaveConnectCardImage))]
        [InlineData(nameof(ConnectCardController.UpdateConnectCard))]
        public void Saves_ReadTheirBodiesAsAForm(string action)
        {
            var parameter = typeof(ConnectCardController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
            Assert.Null(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The list, the reads and the deletes read every value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(ConnectCardController.GetConnectCards))]
        [InlineData(nameof(ConnectCardController.GetConnectCard))]
        [InlineData(nameof(ConnectCardController.GetConnectCardBackground))]
        [InlineData(nameof(ConnectCardController.GetConnectCardImage))]
        [InlineData(nameof(ConnectCardController.DeleteConnectCard))]
        [InlineData(nameof(ConnectCardController.DeleteConnectCardImage))]
        public void Others_ReadTheQueryString(string action)
        {
            var parameters = typeof(ConnectCardController).GetMethod(action)!.GetParameters();

            Assert.NotEmpty(parameters);
            Assert.All(parameters, parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>The gallery image read and removal take the card and the image, in that order.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(ConnectCardController.GetConnectCardImage))]
        [InlineData(nameof(ConnectCardController.DeleteConnectCardImage))]
        public void ImageActions_TakeTheCardAndTheImage(string action)
        {
            Assert.Equal(["cardId", "id"], typeof(ConnectCardController).GetMethod(action)!.GetParameters().Select(parameter => parameter.Name!));
        }

        /// <summary>The options read takes no value: the types and roles are the token's parish.</summary>
        [Fact]
        public void GetConnectCardOptions_TakesNoValue()
        {
            Assert.Empty(typeof(ConnectCardController).GetMethod(nameof(ConnectCardController.GetConnectCardOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, a role, an author, an audit value or a server file value, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(ConnectCardBaseDTO), typeof(ConnectCardDTO), typeof(ConnectCardUpdateDTO), typeof(ConnectCardQueryDTO), typeof(ConnectCardImageDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.DoesNotContain("AuthorId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("StoredFileName", names);
            Assert.DoesNotContain("BackgroundStoredName", names);
            Assert.DoesNotContain("SizeBytes", names);
            Assert.DoesNotContain("CanEdit", names);
            Assert.All(
                typeof(ConnectCardController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>The add form adds the type to the shared columns, the edit form the identifier and the background removal; the type is never changed.</summary>
        [Fact]
        public void Forms_CarryTheSharedColumns()
        {
            string[] shared =
            [
                nameof(ConnectCardBaseDTO.Name), nameof(ConnectCardBaseDTO.DateFrom), nameof(ConnectCardBaseDTO.DateTo), nameof(ConnectCardBaseDTO.Link),
                nameof(ConnectCardBaseDTO.Content), nameof(ConnectCardBaseDTO.Footer), nameof(ConnectCardBaseDTO.RoleIds), nameof(ConnectCardBaseDTO.Background)
            ];
            string[] add = [.. shared, nameof(ConnectCardDTO.TypeId)];
            string[] update = [.. shared, nameof(ConnectCardUpdateDTO.Id), nameof(ConnectCardUpdateDTO.RemoveBackground)];

            Assert.Equal(add.Order(), typeof(ConnectCardDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(update.Order(), typeof(ConnectCardUpdateDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal([nameof(ConnectCardImageDTO.CardId), nameof(ConnectCardImageDTO.File)], typeof(ConnectCardImageDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new ConnectCardQueryDTO { Search = "We", TypeId = ConnectCardLimits.GalleryCardTypeId, SortBy = "type" };
            var form = Form();
            var image = new ConnectCardImageDTO { CardId = 5, File = Png() };
            var update = new ConnectCardUpdateDTO { Id = 5, Name = "Welcome", RemoveBackground = true };

            await controller.GetConnectCards(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetConnectCard(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetConnectCardOptions();
            Assert.Null(_service.LastArgument);
            await controller.GetConnectCardBackground(8);
            Assert.Equal(8, _service.LastArgument);
            Assert.Null(_service.LastCardId);
            await controller.GetConnectCardImage(5, 9);
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(5, _service.LastCardId);
            await controller.SaveConnectCard(form);
            Assert.Same(form, _service.LastArgument);
            await controller.SaveConnectCardImage(image);
            Assert.Same(image, _service.LastArgument);
            await controller.UpdateConnectCard(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteConnectCard(5);
            Assert.Equal(5, _service.LastArgument);
            await controller.DeleteConnectCardImage(5, 10);
            Assert.Equal(10, _service.LastArgument);
            Assert.Equal(5, _service.LastCardId);

            Assert.Equal(
                [
                    nameof(IConnectCardService.GetConnectCardsAsync), nameof(IConnectCardService.GetConnectCardAsync), nameof(IConnectCardService.GetOptionsAsync),
                    nameof(IConnectCardService.GetBackgroundAsync), nameof(IConnectCardService.GetImageAsync), nameof(IConnectCardService.AddConnectCardAsync),
                    nameof(IConnectCardService.AddImageAsync), nameof(IConnectCardService.UpdateConnectCardAsync), nameof(IConnectCardService.DeleteConnectCardAsync),
                    nameof(IConnectCardService.RemoveImageAsync)
                ],
                _service.Calls);
        }

        /// <summary>The adds answer 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Adds_Created_Return201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var controller = Create();

            IActionResult[] results = [await controller.SaveConnectCard(Form()), await controller.SaveConnectCardImage(new ConnectCardImageDTO { CardId = 5, File = Png() })];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(result).Value)));
            Assert.Equal(4, _service.Answer.ResultData);
            Assert.Equal("Saved successfully.", _service.Answer.StatusMessage);
        }

        /// <summary>Every action that answers the envelope maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetConnectCards(new ConnectCardQueryDTO()), await controller.GetConnectCard(7), await controller.GetConnectCardOptions(),
                await controller.SaveConnectCard(Form()), await controller.SaveConnectCardImage(new ConnectCardImageDTO { CardId = 5, File = Png() }),
                await controller.UpdateConnectCard(new ConnectCardUpdateDTO { Id = 5 }), await controller.DeleteConnectCard(5), await controller.DeleteConnectCardImage(5, 10)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }

        /// <summary>The background and gallery image reads answer the image itself with its content type and nosniff.</summary>
        /// <param name="contentType">The content type the service answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ContentTypes))]
        public async Task ImageReads_ServiceReturnsAFile_ReturnTheImage(string contentType)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _png, ContentType = contentType } };
            var background = Create();
            var gallery = Create();

            IActionResult[] results = [await background.GetConnectCardBackground(8), await gallery.GetConnectCardImage(5, 9)];

            Assert.All(results, result =>
            {
                var file = Assert.IsType<FileContentResult>(result);
                Assert.Equal(contentType, file.ContentType);
                Assert.Equal(_png, file.FileContents);
            });
            Assert.Equal("nosniff", background.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal("nosniff", gallery.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal(5, _service.LastCardId);
            Assert.Equal(9, _service.LastArgument);
        }

        /// <summary>The image reads answer the envelope with the mapped status when the service refuses, fails or finds nothing.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ImageReads_ServiceRefuses_ReturnTheEnvelope(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetConnectCardBackground(8), await controller.GetConnectCardImage(5, 9)];

            Assert.All(results, Assert.IsNotType<FileContentResult>);
            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }
    }
}
