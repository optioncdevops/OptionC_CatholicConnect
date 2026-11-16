namespace CatholicConnect.Diocese.API.Tests.Controllers.ReligiousPerson
{
    /// <summary>
    /// Tests for <see cref="ReligiousMenController"/>: the class is protected by the token and the ReligiousMen feature, the save and update read a JSON body and the photo upload
    /// a form, each action calls its shared service method once with the type Men and the request values, and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ReligiousMenControllerTests
    {
        private readonly FakeReligiousPersonService _service = new();

        private ReligiousMenController Controller()
        {
            return new ReligiousMenController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            Assert.NotNull(typeof(ReligiousMenController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMen, typeof(ReligiousMenController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(15, (int)DioceseFeature.ReligiousMen);
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndNoActionLevelFeature()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.GetPeople)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.GetPerson)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.GetPersonOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.GetPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.SavePerson)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.UploadPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.UpdatePerson)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.RemovePhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ReligiousMenController), nameof(ReligiousMenController.DeletePerson)));
            foreach (var method in typeof(ReligiousMenController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [InlineData(nameof(ReligiousMenController.SavePerson))]
        [InlineData(nameof(ReligiousMenController.UpdatePerson))]
        public void SaveAndUpdate_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(ReligiousMenController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public void UploadPhoto_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(ReligiousMenController).GetMethod(nameof(ReligiousMenController.UploadPhoto))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetPeople_ServiceSucceeds_ReturnsOkAndPassesTheTypeAndQuery()
        {
            var query = new ReligiousPersonQueryDTO();

            var result = await Controller().GetPeople(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReligiousPersonService.GetListAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetPerson_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPerson(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReligiousPersonService.GetByIdAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task GetPersonOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetPersonOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReligiousPersonService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
        }

        [Fact]
        public async Task GetPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetPhoto(3);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IReligiousPersonService.GetPhotoAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
        }

        [Fact]
        public async Task GetPhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPhoto(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SavePerson_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var input = new ReligiousPersonDTO { FirstName = "Ann" };

            var result = await Controller().SavePerson(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReligiousPersonService.AddAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SavePerson_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.ReligiousEmailExists };

            var result = await Controller().SavePerson(new ReligiousPersonDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdatePerson_ServiceRefuses_Returns422WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.GridInvalid };
            var input = new ReligiousPersonUpdateDTO { Id = 8 };

            var result = await Controller().UpdatePerson(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<UnprocessableEntityObjectResult>(result).Value);
            Assert.Equal([nameof(IReligiousPersonService.UpdateAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UploadPhoto_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new ReligiousPersonPhotoDTO { Id = 8 };

            var result = await Controller().UploadPhoto(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReligiousPersonService.UploadPhotoAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RemovePhoto_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RemovePhoto(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReligiousPersonService.RemovePhotoAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task DeletePerson_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeletePerson(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReligiousPersonService.DeleteAsync)], _service.Calls);
            Assert.Equal(ReligiousPersonType.Men, _service.LastType);
            Assert.Equal(8, _service.LastArgument);
        }
    }
}
