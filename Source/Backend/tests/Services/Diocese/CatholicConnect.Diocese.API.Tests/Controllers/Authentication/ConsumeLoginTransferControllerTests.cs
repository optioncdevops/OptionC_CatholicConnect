namespace CatholicConnect.Diocese.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationController.ConsumeLoginTransfer"/>: an anonymous POST (the sign-in-as page has no token yet) that calls the service once with the bound
    /// body and maps its status to the HTTP answer; the body holds only the transfer id.
    /// </summary>
    public class ConsumeLoginTransferControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void ConsumeLoginTransfer_IsAnAnonymousPostWithTheCatalogName()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ConsumeLoginTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ConsumeLoginTransfer)));
            Assert.Equal(ApiActionName.Diocese.ConsumeLoginTransfer, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ConsumeLoginTransfer))).Name);
        }

        [Fact]
        public void Body_HoldsOnlyTheTransferId()
        {
            Assert.Equal(["TransferId"], [.. typeof(ConsumeLoginTransferDTO).GetProperties().Select(property => property.Name)]);
        }

        [Fact]
        public async Task ConsumeLoginTransfer_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ConsumeLoginTransferDTO { TransferId = Guid.NewGuid() };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).ConsumeLoginTransfer(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.ConsumeLoginTransferAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ConsumeLoginTransfer_ServiceRefuses_ReturnsTheMatchingStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).ConsumeLoginTransfer(new ConsumeLoginTransferDTO { TransferId = Guid.NewGuid() });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
