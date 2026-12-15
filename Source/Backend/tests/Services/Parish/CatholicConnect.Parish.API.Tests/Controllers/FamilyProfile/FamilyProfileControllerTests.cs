namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyProfile
{
    /// <summary>
    /// Tests for <see cref="FamilyProfileController"/>: the class is protected by the token and the Family Profile feature, the read is a GET and the Head of
    /// Family's update a PUT that read right is enough for; each calls its service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyProfileControllerTests
    {
        private readonly FakeFamilyProfileService _service = new();

        private FamilyProfileController Controller()
        {
            return new FamilyProfileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamilyProfileFeature()
        {
            Assert.NotNull(typeof(FamilyProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.FamilyProfile, typeof(FamilyProfileController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void GetMyFamilyProfile_IsAGet()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyProfileController), nameof(FamilyProfileController.GetMyFamilyProfile)));
        }

        [Fact]
        public async Task GetMyFamilyProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyFamilyProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyProfileService.GetOwnFamilyAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyFamilyProfile_NoMember_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.MemberPortalNotAMember };

            var result = await Controller().GetMyFamilyProfile();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        /// <summary>The update is a PUT on the Family Profile feature for which the read right is enough, and it carries no family identifier.</summary>
        [Fact]
        public void UpdateMyFamily_IsAPutThatReadRightIsEnoughFor()
        {
            var method = typeof(FamilyProfileController).GetMethod(nameof(FamilyProfileController.UpdateMyFamily))!;
            var access = method.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyProfileController), nameof(FamilyProfileController.UpdateMyFamily)));
            Assert.Equal(ParishFeature.FamilyProfile, access.Feature);
            Assert.True(access.ReadIsEnough);
            Assert.NotNull(method.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.DoesNotContain(typeof(FamilyProfileUpdateDTO).GetProperties(), property => property.Name is "Id" or "FamilyId" or "UserId" or "UpdatedBy");
        }

        /// <summary>A saved update answers 200 and passes the body to the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateMyFamily_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new FamilyProfileUpdateDTO { HomePhone = "5551234567" };

            var result = await Controller().UpdateMyFamily(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyProfileService.UpdateOwnFamilyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>A refused update keeps the status of the service.</summary>
        /// <param name="code">The status code of the service.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UpdateMyFamily_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateMyFamily(new FamilyProfileUpdateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
