namespace CatholicConnect.Event.API.Tests.Controllers.Contact
{
    /// <summary>
    /// Tests for <see cref="ContactController"/>: the class needs a token and the Contact Directory right, each action has its verb, calls its service method once
    /// with the bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish, an audit field or the favourite flag.
    /// </summary>
    public class ContactControllerTests
    {
        private readonly FakeContactService _service = new();

        private ContactController Controller()
        {
            return new ContactController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheContactDirectoryRight()
        {
            Assert.NotNull(typeof(ContactController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ContactController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.ContactDirectory, typeof(ContactController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ContactController), nameof(ContactController.GetContacts)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ContactController), nameof(ContactController.GetParishUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ContactController), nameof(ContactController.GetContactById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ContactController), nameof(ContactController.SaveContact)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ContactController), nameof(ContactController.UpdateContact)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ContactController), nameof(ContactController.SetContactFavourite)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ContactController), nameof(ContactController.SetUserFavourite)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ContactController), nameof(ContactController.DeleteContact)));
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldAndNoFavouriteFlag()
        {
            foreach (var type in new[] { typeof(ContactDTO), typeof(ContactQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("IsFavourite", names);
            }
        }

        [Fact]
        public async Task GetContacts_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ContactQueryDTO { Search = "an" };

            var result = await Controller().GetContacts(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.GetContactListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishUsers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ContactQueryDTO();

            var result = await Controller().GetParishUsers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.GetParishUserListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetContactById_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetContactById(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.GetContactByIdAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task GetContactById_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetContactById(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveContact_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new ContactDTO { FirstName = "Ann" };

            var result = await Controller().SaveContact(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.AddContactAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveContact_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.ContactEmailExists };

            var result = await Controller().SaveContact(new ContactDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateContact_ServiceSucceeds_ReturnsOkAndPassesTheIdAndBody()
        {
            var input = new ContactDTO { FirstName = "Ann" };

            var result = await Controller().UpdateContact(4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.UpdateContactAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SetContactFavourite_ServiceSucceeds_ReturnsOkAndPassesTheFlag()
        {
            var result = await Controller().SetContactFavourite(4, true);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.SetContactFavouriteAsync)], _service.Calls);
            Assert.Equal(true, _service.LastArgument);
        }

        [Fact]
        public async Task SetUserFavourite_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().SetUserFavourite(8, true);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.SetUserFavouriteAsync)], _service.Calls);
            Assert.Equal(8, _service.LastId);
        }

        [Fact]
        public async Task DeleteContact_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteContact(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.DeleteContactAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task GetEventContactList_ServiceSucceeds_ReturnsOkAndPassesTheEventId()
        {
            var result = await Controller().GetEventContactList(12);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.GetEventContactListAsync)], _service.Calls);
            Assert.Equal(12, _service.LastId);
        }

        [Fact]
        public async Task SaveEventContacts_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new EventContactsDTO { EventId = 12, ContactIds = [1, 2] };

            var result = await Controller().SaveEventContacts(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IContactService.SaveEventContactsAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveEventContacts_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.ContactPickInvalid };

            var result = await Controller().SaveEventContacts(new EventContactsDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public void EventContactsDto_CarriesNoParishAndNoAuditField()
        {
            string[] names = [.. typeof(EventContactsDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["ContactIds", "EventId"], [.. names.Order()]);
        }
    }
}
