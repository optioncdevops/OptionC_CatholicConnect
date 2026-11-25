namespace CatholicConnect.Donor.API.Tests.Controllers.EventDonor
{
    /// <summary>
    /// Tests of EventDonorController: Donor for the cards, Donor or Admin for the details and the images (the role re-checked by
    /// DonorRoleAccessFilter), every action a GET, no user, donor or organisation id in the inputs (legacy defect 9), the service call and the
    /// status mapping, and the image answered as a file.
    /// </summary>
    public class EventDonorControllerTests
    {
        /// <summary>The JSON options of the API's answers (camelCase names, as ASP.NET Core writes them).</summary>
        private static readonly JsonSerializerOptions _webJson = new(JsonSerializerDefaults.Web);

        private readonly FakeEventDonorService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private EventDonorController Controller()
        {
            return new EventDonorController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Donor role; the details and the image also take the Admin; no action is anonymous.</summary>
        [Fact]
        public void Class_NeedsATokenAndItsRoles()
        {
            var controller = typeof(EventDonorController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.Donor], controller.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Empty(ActionResults.AttributesOf<DonorRoleAccessAttribute>(controller, nameof(EventDonorController.GetEvents)));
            Assert.Equal([DonorRole.Donor, DonorRole.Admin], Assert.Single(ActionResults.AttributesOf<DonorRoleAccessAttribute>(controller, nameof(EventDonorController.GetEventDetails))).Roles);
            Assert.Equal([DonorRole.Donor, DonorRole.Admin], Assert.Single(ActionResults.AttributesOf<DonorRoleAccessAttribute>(controller, nameof(EventDonorController.GetImage))).Roles);
            Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        /// <summary>No input names a user, a donor, an organisation or a role.</summary>
        [Fact]
        public void Inputs_CarryNoUserDonorOrOrganization()
        {
            Type[] inputs = [typeof(EventDonorQueryDTO), typeof(EventDonorKeyDTO), typeof(EventDonorImageDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "OrgId" or "OrganizationId" or "RoleId" or "MMOrgId");
        }

        /// <summary>Each action is a GET.</summary>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(nameof(EventDonorController.GetEvents))]
        [InlineData(nameof(EventDonorController.GetEventDetails))]
        [InlineData(nameof(EventDonorController.GetImage))]
        public void Actions_AreGets(string action)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(EventDonorController), action), attribute => attribute is HttpGetAttribute);
        }

        /// <summary>The status of GetEvents is the service status, and the query reaches the service.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetEvents_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var query = new EventDonorQueryDTO { PageNumber = 2, StatusId = 3, Search = "Retreat" };

            var result = await Controller().GetEvents(query);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventDonorService.GetEventsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArguments[0]);
        }

        /// <summary>The 200 body of GetEvents carries each card's IsInWishlist and WishlistId as the JSON fields isInWishlist and wishlistId (listed: true and the row id; unlisted: false and 0).</summary>
        /// <param name="isInWishlist">The value the service answers.</param>
        /// <param name="wishlistId">The wishlist row id the service answers.</param>
        [Theory]
        [InlineData(true, 97)]
        [InlineData(false, 0)]
        public async Task GetEvents_Body_CarriesIsInWishlist(bool isInWishlist, int wishlistId)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new PagedResult<DonorEventCardResult> { Items = [new DonorEventCardResult { EventId = 44, IsInWishlist = isInWishlist, WishlistId = wishlistId }], TotalCount = 1 } };

            var result = await Controller().GetEvents(new EventDonorQueryDTO());

            string body = JsonSerializer.Serialize(Assert.IsType<ObjectResult>(result, exactMatch: false).Value, _webJson);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Contains($"\"isInWishlist\":{(isInWishlist ? "true" : "false")}", body, StringComparison.Ordinal);
            Assert.Contains($"\"wishlistId\":{wishlistId.ToString(System.Globalization.CultureInfo.InvariantCulture)}", body, StringComparison.Ordinal);
        }

        /// <summary>The status of GetEventDetails is the service status: 200, 404 (not an event the caller may see), 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetEventDetails_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var key = new EventDonorKeyDTO { EventId = 27 };

            var result = await Controller().GetEventDetails(key);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventDonorService.GetEventDetailsAsync)], _service.Calls);
            Assert.Same(key, _service.LastArguments[0]);
        }

        /// <summary>The 200 body of GetEventDetails carries the service's IsInWishlist and WishlistId as the JSON fields isInWishlist and wishlistId (listed: true and the row id; unlisted: false and 0).</summary>
        /// <param name="isInWishlist">The value the service answers.</param>
        /// <param name="wishlistId">The wishlist row id the service answers.</param>
        [Theory]
        [InlineData(true, 97)]
        [InlineData(false, 0)]
        public async Task GetEventDetails_Body_CarriesIsInWishlist(bool isInWishlist, int wishlistId)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new DonorEventDetailResult { EventId = 44, IsInWishlist = isInWishlist, WishlistId = wishlistId } };

            var result = await Controller().GetEventDetails(new EventDonorKeyDTO { EventId = 44 });

            string body = JsonSerializer.Serialize(Assert.IsType<ObjectResult>(result, exactMatch: false).Value, _webJson);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Contains($"\"isInWishlist\":{(isInWishlist ? "true" : "false")}", body, StringComparison.Ordinal);
            Assert.Contains($"\"wishlistId\":{wishlistId.ToString(System.Globalization.CultureInfo.InvariantCulture)}", body, StringComparison.Ordinal);
        }

        /// <summary>A found image is answered as the file with its media type.</summary>
        [Fact]
        public async Task GetImage_File_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/png" } };
            var key = new EventDonorImageDTO { EventId = 27, ImageId = 4 };

            var result = await Controller().GetImage(key);

            Assert.Equal("image/png", Assert.IsType<FileContentResult>(result).ContentType);
            Assert.Same(key, _service.LastArguments[0]);
        }

        /// <summary>An image the caller may not see is a 404.</summary>
        [Fact]
        public async Task GetImage_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetImage(new EventDonorImageDTO { EventId = 27, ImageId = 4 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
