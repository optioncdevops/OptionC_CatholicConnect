namespace CatholicConnect.Diocese.Application.Tests.Services.AssociationProcess
{
    /// <summary>
    /// Tests for <see cref="AssociationProcessService"/>: a signed-in user is required, each code of the procedure becomes the right status and message, and an exception is logged and
    /// answered as 500.
    /// </summary>
    public class AssociationProcessServiceTests
    {
        private readonly FakeAssociationProcessRepository _repository = new();

        private AssociationProcessService Service(UserContextData? user = null)
        {
            return new AssociationProcessService(_repository, user ?? TestUsers.SignedIn(), NullLogger<AssociationProcessService>.Instance);
        }

        [Fact]
        public async Task GetProcessesAsync_SignedIn_ReturnsTheList()
        {
            var result = await Service().GetProcessesAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<List<AssociationProcessResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetProcessesAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetProcessesAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetProcessesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetProcessesAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddProcessAsync_NewId_ReturnsCreated()
        {
            _repository.Code = 9;

            var result = await Service().AddProcessAsync(new AssociationProcessDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
        }

        [Theory]
        [InlineData((int)AssociationProcessSaveStatus.TitleExists, ErrorCodes.Conflict)]
        [InlineData((int)AssociationProcessSaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData((int)AssociationProcessSaveStatus.ProcessActive, ErrorCodes.InternalServerError)]
        [InlineData(-77, ErrorCodes.InternalServerError)]
        public async Task AddProcessAsync_Refusal_MapsTheCode(int code, int status)
        {
            _repository.Code = code;

            var result = await Service().AddProcessAsync(new AssociationProcessDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddProcessAsync_TitleExists_NamesTheTitleMessage()
        {
            _repository.Code = (int)AssociationProcessSaveStatus.TitleExists;

            var result = await Service().AddProcessAsync(new AssociationProcessDTO());

            Assert.Equal(DioceseMessages.ProcessTitleExists, result.StatusMessage);
        }

        [Fact]
        public async Task AddProcessAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddProcessAsync(new AssociationProcessDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddProcessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddProcessAsync(new AssociationProcessDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData((int)AssociationProcessSaveStatus.Done, ErrorCodes.Success)]
        [InlineData((int)AssociationProcessSaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData((int)AssociationProcessSaveStatus.TitleExists, ErrorCodes.Conflict)]
        [InlineData((int)AssociationProcessSaveStatus.ProcessActive, ErrorCodes.InternalServerError)]
        [InlineData(-77, ErrorCodes.InternalServerError)]
        public async Task UpdateProcessAsync_MapsTheCode(int code, int status)
        {
            _repository.Code = code;

            var result = await Service().UpdateProcessAsync(new AssociationProcessUpdateDTO { Id = 2 });

            Assert.Equal(status, result.StatusCode);
        }

        [Fact]
        public async Task UpdateProcessAsync_Done_SaysUpdatedSuccessfully()
        {
            var result = await Service().UpdateProcessAsync(new AssociationProcessUpdateDTO { Id = 2 });

            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateProcessAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateProcessAsync(new AssociationProcessUpdateDTO())).StatusCode);
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateProcessAsync(new AssociationProcessUpdateDTO { Id = 2 })).StatusCode);
        }

        [Theory]
        [InlineData((int)AssociationProcessSaveStatus.Done, ErrorCodes.Success)]
        [InlineData((int)AssociationProcessSaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData((int)AssociationProcessSaveStatus.TitleExists, ErrorCodes.InternalServerError)]
        [InlineData((int)AssociationProcessSaveStatus.ProcessActive, ErrorCodes.InternalServerError)]
        [InlineData(-77, ErrorCodes.InternalServerError)]
        public async Task ActivateProcessAsync_MapsTheCode(int code, int status)
        {
            _repository.Code = code;

            var result = await Service().ActivateProcessAsync(new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 });

            Assert.Equal(status, result.StatusCode);
            Assert.True(_repository.LastActive);
        }

        [Fact]
        public async Task ActivateProcessAsync_Done_SaysActivated()
        {
            var result = await Service().ActivateProcessAsync(new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 });

            Assert.Equal(DioceseMessages.ProcessActivated, result.StatusMessage);
        }

        [Theory]
        [InlineData((int)AssociationProcessSaveStatus.Done, ErrorCodes.Success)]
        [InlineData((int)AssociationProcessSaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData((int)AssociationProcessSaveStatus.TitleExists, ErrorCodes.InternalServerError)]
        [InlineData((int)AssociationProcessSaveStatus.ProcessActive, ErrorCodes.InternalServerError)]
        [InlineData(-77, ErrorCodes.InternalServerError)]
        public async Task DeactivateProcessAsync_MapsTheCode(int code, int status)
        {
            _repository.Code = code;

            var result = await Service().DeactivateProcessAsync(new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 });

            Assert.Equal(status, result.StatusCode);
            Assert.False(_repository.LastActive);
        }

        [Fact]
        public async Task DeactivateProcessAsync_Done_SaysDeactivated()
        {
            var result = await Service().DeactivateProcessAsync(new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 });

            Assert.Equal(DioceseMessages.ProcessDeactivated, result.StatusMessage);
        }

        [Fact]
        public async Task SwitchProcess_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).ActivateProcessAsync(new AssociationProcessSwitchDTO())).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeactivateProcessAsync(new AssociationProcessSwitchDTO())).StatusCode);
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().ActivateProcessAsync(new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 })).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeactivateProcessAsync(new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 })).StatusCode);
        }

        [Theory]
        [InlineData((int)AssociationProcessSaveStatus.Done, ErrorCodes.Success)]
        [InlineData((int)AssociationProcessSaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData((int)AssociationProcessSaveStatus.ProcessActive, ErrorCodes.UnprocessableEntity)]
        [InlineData((int)AssociationProcessSaveStatus.TitleExists, ErrorCodes.InternalServerError)]
        [InlineData(-77, ErrorCodes.InternalServerError)]
        public async Task DeleteProcessAsync_MapsTheCode(int code, int status)
        {
            _repository.Code = code;

            var result = await Service().DeleteProcessAsync(1, 2);

            Assert.Equal(status, result.StatusCode);
        }

        [Fact]
        public async Task DeleteProcessAsync_Done_SaysDeletedSuccessfully()
        {
            var result = await Service().DeleteProcessAsync(1, 2);

            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteProcessAsync_ActiveProcess_SaysItCannotBeDeleted()
        {
            _repository.Code = (int)AssociationProcessSaveStatus.ProcessActive;

            var result = await Service().DeleteProcessAsync(1, 2);

            Assert.Equal(DioceseMessages.ProcessActiveCannotDelete, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteProcessAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteProcessAsync(1, 2)).StatusCode);
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteProcessAsync(1, 2)).StatusCode);
        }
    }
}
