namespace CatholicConnect.Event.Application.Tests.Services.Contact
{
    /// <summary>
    /// Tests for <see cref="ContactService"/>: every outcome of every method to its exact status code and message, the not-found answer of the form, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class ContactServiceTests
    {
        private readonly FakeContactRepository _repository = new();

        private ContactService Service(UserContextData? user = null)
        {
            return new ContactService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ContactService>.Instance);
        }

        private static ContactDTO Contact()
        {
            return new ContactDTO { FirstName = "Ann", CategoryId = 5, Company = "Acme", JobTitle = "Chef", Email = "ann@example.com", Phone = "9876543210" };
        }

        [Fact]
        public async Task GetContactListAsync_Always_ReturnsThePage()
        {
            var query = new ContactQueryDTO { Search = "an" };

            var result = await Service().GetContactListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Contacts, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetContactListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetContactListAsync(new ContactQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetContactListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetContactListAsync(new ContactQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishUserListAsync_Always_ReturnsThePage()
        {
            var query = new ContactQueryDTO();

            var result = await Service().GetParishUserListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Users, result.ResultData);
            Assert.Equal([nameof(IContactRepository.GetParishUserListAsync)], _repository.CallNames);
        }

        [Fact]
        public async Task GetParishUserListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishUserListAsync(new ContactQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetParishUserListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishUserListAsync(new ContactQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetContactByIdAsync_BlankForm_ReturnsTheCategories()
        {
            _repository.Form = new ContactFormResult { Categories = [new EventLookupResult { Id = 5 }] };

            var result = await Service().GetContactByIdAsync(0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
        }

        [Fact]
        public async Task GetContactByIdAsync_ContactOfTheParish_ReturnsTheForm()
        {
            _repository.Form = new ContactFormResult { Contact = new ContactDetailResult { Id = 4 } };

            var result = await Service().GetContactByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(4, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetContactByIdAsync_ContactNotOfTheParish_ReturnsNotFound()
        {
            var result = await Service().GetContactByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetContactByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetContactByIdAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddContactAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 30 };
            var input = Contact();

            var result = await Service().AddContactAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(30, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.ContactEmailExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddContactAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddContactAsync(Contact());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddContactAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddContactAsync(Contact());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddContactAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddContactAsync(Contact());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.ContactEmailExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid)]
        [InlineData(-6, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateContactAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateContactAsync(4, Contact());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedId);
        }

        [Fact]
        public async Task UpdateContactAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateContactAsync(4, Contact());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SetContactFavouriteAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().SetContactFavouriteAsync(4, true);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(true, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SetContactFavouriteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetContactFavouriteAsync(4, true);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SetUserFavouriteAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().SetUserFavouriteAsync(8, false);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedId);
        }

        [Fact]
        public async Task SetUserFavouriteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetUserFavouriteAsync(8, false);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-4, ErrorCodes.Conflict, EventMessages.ContactInUse)]
        public async Task DeleteContactAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeleteContactAsync(4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteContactAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteContactAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteContactAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteContactAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetEventContactListAsync_Always_ReturnsTheContactsOfTheEvent()
        {
            _repository.EventContacts = [new EventContactResult { Id = 3, FirstName = "Ann" }];

            var result = await Service().GetEventContactListAsync(12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.EventContacts, result.ResultData);
            Assert.Equal(12, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetEventContactListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEventContactListAsync(12);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetEventContactListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventContactListAsync(12);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(-3, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, EventMessages.ContactPickInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.ContactPickTooMany)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveEventContactsAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };
            var input = new EventContactsDTO { EventId = 12, ContactIds = [1, 2] };

            var result = await Service().SaveEventContactsAsync(input);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SaveEventContactsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SaveEventContactsAsync(new EventContactsDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task SaveEventContactsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveEventContactsAsync(new EventContactsDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
