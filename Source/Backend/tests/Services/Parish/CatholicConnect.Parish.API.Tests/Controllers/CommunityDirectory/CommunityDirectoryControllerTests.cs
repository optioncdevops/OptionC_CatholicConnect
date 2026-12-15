namespace CatholicConnect.Parish.API.Tests.Controllers.CommunityDirectory
{
    /// <summary>
    /// Tests for <see cref="CommunityDirectoryController"/>: the class is protected by the token and the Community Directory right, every action is a GET with its catalog name
    /// (the page is read only), calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CommunityDirectoryControllerTests
    {
        private static readonly string[] _actions = [nameof(CommunityDirectoryController.GetCommunityDirectorySummary), nameof(CommunityDirectoryController.GetCommunityDirectoryFamilies), nameof(CommunityDirectoryController.GetCommunityDirectoryStaff), nameof(CommunityDirectoryController.GetCommunityDirectoryMinistries), nameof(CommunityDirectoryController.GetCommunityDirectoryParish), nameof(CommunityDirectoryController.GetCommunityDirectoryCouncils), nameof(CommunityDirectoryController.GetCommunityDirectoryMeetings), nameof(CommunityDirectoryController.GetCommunityDirectorySchools), nameof(CommunityDirectoryController.SearchCommunityDirectory), nameof(CommunityDirectoryController.GetCommunityDirectoryLetters), nameof(CommunityDirectoryController.GetMyDirectoryListing), nameof(CommunityDirectoryController.GetDirectoryContacts), nameof(CommunityDirectoryController.GetDirectoryContactById), nameof(CommunityDirectoryController.GetDirectoryContactOptions)];

        private readonly FakeCommunityDirectoryService _service = new();

        private CommunityDirectoryController Controller()
        {
            return new CommunityDirectoryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCommunityDirectoryRight()
        {
            Assert.NotNull(typeof(CommunityDirectoryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.CommunityDirectory, typeof(CommunityDirectoryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_AreGetsWithTheirCatalogNames()
        {
            var type = typeof(CommunityDirectoryController);
            foreach (string action in _actions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, action));
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetCommunityDirectorySummary_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetCommunityDirectorySummary();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetSummaryAsync)], _service.Calls);
            Assert.Null(_service.LastArgument);
        }

        [Fact]
        public async Task GetCommunityDirectoryFamilies_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryFamilyQueryDTO { Letter = "J" };

            var result = await Controller().GetCommunityDirectoryFamilies(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetFamilyListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCommunityDirectoryStaff_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryQueryDTO();

            var result = await Controller().GetCommunityDirectoryStaff(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetStaffListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCommunityDirectoryMinistries_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryMinistryQueryDTO { Kind = MinistryKind.Association };

            var result = await Controller().GetCommunityDirectoryMinistries(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetMinistryListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task TabActions_ServiceSucceeds_ReturnOkAndCallTheirServiceMethods()
        {
            var controller = Controller();

            IActionResult[] results = [await controller.GetCommunityDirectoryParish(), await controller.GetCommunityDirectoryCouncils(), await controller.GetCommunityDirectoryMeetings(), await controller.GetCommunityDirectorySchools(), await controller.GetCommunityDirectoryLetters()];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(ICommunityDirectoryService.GetParishAsync), nameof(ICommunityDirectoryService.GetCouncilsAsync), nameof(ICommunityDirectoryService.GetMeetingsAsync), nameof(ICommunityDirectoryService.GetSchoolsAsync), nameof(ICommunityDirectoryService.GetLettersAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchCommunityDirectory_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryQueryDTO { Search = "john" };

            var result = await Controller().SearchCommunityDirectory(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.SearchAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMyDirectoryListing_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyDirectoryListing();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetMyListingAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveMyDirectoryListing_ServiceSucceeds_ReturnsOkAndPassesTheSwitches()
        {
            var input = new CommunityDirectoryListingDTO { IsListed = true };

            var result = await Controller().SaveMyDirectoryListing(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.SaveMyListingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveMyDirectoryListing_NoFamily_ReturnsForbidden()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ParishMessages.CommunityDirectoryListingNoFamily };

            var result = await Controller().SaveMyDirectoryListing(new CommunityDirectoryListingDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ContactReads_ServiceSucceeds_ReturnOkAndPassTheKey()
        {
            var key = new DirectoryContactKeyDTO { Id = 3 };

            IActionResult[] results = [await Controller().GetDirectoryContacts(), await Controller().GetDirectoryContactById(key), await Controller().GetDirectoryContactOptions()];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(ICommunityDirectoryService.GetContactListAsync), nameof(ICommunityDirectoryService.GetContactByIdAsync), nameof(ICommunityDirectoryService.GetContactOptionListAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetDirectoryContactById_NotFound_ReturnsNotFound()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetDirectoryContactById(new DirectoryContactKeyDTO { Id = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveDirectoryContact_Created_ReturnsCreatedAndPassesTheTopic()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 7 };
            var input = new DirectoryContactDTO { Topic = "Baptism", ContactName = "Office" };

            var result = await Controller().SaveDirectoryContact(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.AddContactAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveDirectoryContact_TopicExists_ReturnsConflict()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.DirectoryContactTopicExists };

            var result = await Controller().SaveDirectoryContact(new DirectoryContactDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ExpressMinistryInterest_Created_ReturnsCreatedAndPassesTheMinistry()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.MinistryInterestSent, ResultData = 5 };
            var input = new MinistryInterestDTO { Kind = MinistryKind.Association, MinistryId = 12, Note = "Weekday mornings" };

            var result = await Controller().ExpressMinistryInterest(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.ExpressInterestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ExpressMinistryInterest_AlreadySent_ReturnsConflict()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.MinistryInterestExists };

            var result = await Controller().ExpressMinistryInterest(new MinistryInterestDTO { Kind = MinistryKind.Community, MinistryId = 3 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ExpressMinistryInterest_NoSuchMinistry_ReturnsNotFound()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().ExpressMinistryInterest(new MinistryInterestDTO { Kind = MinistryKind.Association, MinistryId = 99 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public void ExpressMinistryInterest_AcceptsReadOnlyRight()
        {
            var attribute = typeof(CommunityDirectoryController).GetMethod(nameof(CommunityDirectoryController.ExpressMinistryInterest))!.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.Equal(ParishFeature.CommunityDirectory, attribute.Feature);
            Assert.True(attribute.ReadIsEnough);
        }

        [Fact]
        public async Task UpdateDirectoryContact_ServiceSucceeds_ReturnsOkAndPassesTheTopic()
        {
            var input = new DirectoryContactUpdateDTO { Id = 3, Topic = "Baptism", ContactName = "Office" };

            var result = await Controller().UpdateDirectoryContact(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.UpdateContactAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateDirectoryContact_PersonNotAllowed_ReturnsUnprocessableEntity()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.DirectoryContactMessageUserInvalid };

            var result = await Controller().UpdateDirectoryContact(new DirectoryContactUpdateDTO { Id = 3 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteDirectoryContact_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = new DirectoryContactKeyDTO { Id = 3 };

            var result = await Controller().DeleteDirectoryContact(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.DeleteContactAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
        }

        [Fact]
        public void ContactWrites_UseTheirVerbsAndNeedReadWrite()
        {
            var type = typeof(CommunityDirectoryController);
            Assert.NotNull(type.GetMethod(nameof(CommunityDirectoryController.SaveDirectoryContact))!.GetCustomAttribute<HttpPostAttribute>());
            Assert.NotNull(type.GetMethod(nameof(CommunityDirectoryController.UpdateDirectoryContact))!.GetCustomAttribute<HttpPutAttribute>());
            Assert.NotNull(type.GetMethod(nameof(CommunityDirectoryController.DeleteDirectoryContact))!.GetCustomAttribute<HttpDeleteAttribute>());
            Assert.Null(type.GetMethod(nameof(CommunityDirectoryController.SaveDirectoryContact))!.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(type.GetMethod(nameof(CommunityDirectoryController.UpdateDirectoryContact))!.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(type.GetMethod(nameof(CommunityDirectoryController.DeleteDirectoryContact))!.GetCustomAttribute<FeatureAccessAttribute>());
        }
    }
}
