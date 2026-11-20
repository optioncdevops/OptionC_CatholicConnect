namespace CatholicConnect.Donor.API.Tests.Controllers.Wishlist
{
    /// <summary>
    /// Tests of WishlistController: Donor only, the verbs (the add and the payment are POSTs, the remove a DELETE; legacy AddWishList and
    /// update-wishlist were GETs, defect 5), no user, donor, organisation, provider id or payment status in the inputs (legacy defect 4), the
    /// service call and the status mapping.
    /// </summary>
    public class WishlistControllerTests
    {
        private readonly FakeWishlistService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private WishlistController Controller()
        {
            return new WishlistController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Donor role, and no action is anonymous.</summary>
        [Fact]
        public void Class_NeedsATokenAndTheDonorRole()
        {
            Assert.NotNull(typeof(WishlistController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(WishlistController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(WishlistController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.DoesNotContain(typeof(WishlistController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        /// <summary>No input names a user, a donor, an organisation, a provider id, a payment status or a return address.</summary>
        [Fact]
        public void Inputs_CarryNoUserDonorProviderOrStatus()
        {
            Type[] inputs = [typeof(WishlistAddDTO), typeof(WishlistKeyDTO), typeof(WishlistQueryDTO), typeof(WishlistPayDTO), typeof(WishlistPayLineDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "DonatedBy" or "OrgId" or "OrganizationId" or "CreatedBy" or "PaymentStatusId" or "ProviderReference" or "ProviderOrganizationId" or "ProviderUserId" or "MMOrgId" or "MMUserId" or "RedirectUrl" or "FuzeId");
        }

        /// <summary>Each action has its verb.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(WishlistController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(WishlistController.GetCount), typeof(HttpGetAttribute))]
        [InlineData(nameof(WishlistController.Add), typeof(HttpPostAttribute))]
        [InlineData(nameof(WishlistController.Pay), typeof(HttpPostAttribute))]
        [InlineData(nameof(WishlistController.Remove), typeof(HttpDeleteAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(WishlistController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>The status of GetList is the service status, and the query reaches the service.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetList_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var query = new WishlistQueryDTO { PageNumber = 2, Search = "Retreat" };

            var result = await Controller().GetList(query);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IWishlistService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArguments[0]);
        }

        /// <summary>The status of GetCount is the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetCount_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetCount();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IWishlistService.GetCountAsync)], _service.Calls);
            Assert.Empty(_service.LastArguments);
        }

        /// <summary>The status of Add is the service status: 201 added, 200 already added, 404 not the caller's event, 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Add_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new WishlistAddDTO { EventId = 27 };

            var result = await Controller().Add(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IWishlistService.AddAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>The status of Pay is the service status: 201 paid (or partly), 404, 422 (not available, every row rejected), 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Pay_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new WishlistPayDTO { Lines = [new WishlistPayLineDTO { EventId = 27, Amount = 100m }] };

            var result = await Controller().Pay(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IWishlistService.PayAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>The status of Remove is the service status: 200 removed, 404 not the caller's row, 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Remove_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var key = new WishlistKeyDTO { WishlistId = 88 };

            var result = await Controller().Remove(key);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IWishlistService.RemoveAsync)], _service.Calls);
            Assert.Same(key, _service.LastArguments[0]);
        }
    }
}
