namespace CatholicConnect.Parish.Application.Tests.Services.Registration
{
    /// <summary>
    /// Tests for <see cref="RegistrationService"/>: the list, the detail (found, not found, an id 0 without a database call), the link, the family picker, the
    /// approval (the family id answered, also for a member without a family, P61; a registration without an address answered 422 with its message) and the
    /// rejection with every outcome of MapDecisionRefusal, the unauthenticated refusal, the exception paths and the null inputs.
    /// </summary>
    public class RegistrationServiceTests
    {
        private readonly FakeRegistrationRepository _repository = new();

        private RegistrationService Service(UserContextData? user = null)
        {
            return new RegistrationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<RegistrationService>.Instance);
        }

        [Fact]
        public async Task GetRegistrationsAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<RegistrationListResult> { Items = [new RegistrationListResult { Id = 3 }], TotalCount = 1 };
            var query = new RegistrationQueryDTO { Kind = 1 };

            var result = await Service().GetRegistrationsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRegistrationAsync_Found_ReturnsSuccessWithTheDetail()
        {
            var result = await Service().GetRegistrationAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRegistrationAsync_OtherParish_ReturnsNotFound()
        {
            _repository.Detail = null;

            var result = await Service().GetRegistrationAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetRegistrationAsync_IdZero_ReturnsNotFoundWithoutReading()
        {
            var result = await Service().GetRegistrationAsync(0);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetLinkAsync_Found_ReturnsSuccessWithTheKey()
        {
            var result = await Service().GetLinkAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Link, result.ResultData);
        }

        [Fact]
        public async Task GetLinkAsync_ParishGone_ReturnsNotFound()
        {
            _repository.Link = null;

            var result = await Service().GetLinkAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task SearchFamiliesAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new RegistrationFamilyQueryDTO { Search = "Pl" };

            var result = await Service().SearchFamiliesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Families, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task ApproveAsync_Done_ReturnsSuccessWithTheFamilyId()
        {
            _repository.Outcome = new RegistrationSaveResult { Result = 70144 };
            var input = new RegistrationApproveDTO { Id = 3 };

            var result = await Service().ApproveAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.RegistrationApproved, result.StatusMessage);
            Assert.Equal(70144, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(RegistrationSaveStatus.AlreadyDecided, ErrorCodes.Conflict, ParishMessages.RegistrationDecided)]
        [InlineData(RegistrationSaveStatus.FamilyInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyInvalid)]
        public async Task ApproveAsync_Refused_ReturnsTheStatusAndMessage(RegistrationSaveStatus status, int code, string message)
        {
            _repository.Outcome = new RegistrationSaveResult { Result = (int)status };

            var result = await Service().ApproveAsync(new RegistrationApproveDTO { Id = 3, FamilyId = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ApproveAsync_MemberWithoutFamily_ReturnsSuccessWithTheNewFamilyId()
        {
            _repository.Outcome = new RegistrationSaveResult { Result = 70150 };
            var input = new RegistrationApproveDTO { Id = 5 };

            var result = await Service().ApproveAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.RegistrationApproved, result.StatusMessage);
            Assert.Equal(70150, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(input.FamilyId);
        }

        [Fact]
        public async Task ApproveAsync_AddressMissing_ReturnsUnprocessableEntityWithTheAddressMessage()
        {
            _repository.Outcome = new RegistrationSaveResult { Result = (int)RegistrationSaveStatus.AddressMissing };

            var result = await Service().ApproveAsync(new RegistrationApproveDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.RegistrationAddressMissing, result.StatusMessage);
            Assert.Equal("This Registration Has No Address. Choose A Family For The Member.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task RejectAsync_Done_ReturnsSuccess()
        {
            var input = new RegistrationRejectDTO { Id = 3, Reason = "Not of this parish." };

            var result = await Service().RejectAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.RegistrationRejected, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task RejectAsync_AlreadyDecided_ReturnsConflict()
        {
            _repository.Outcome = new RegistrationSaveResult { Result = (int)RegistrationSaveStatus.AlreadyDecided };

            var result = await Service().RejectAsync(new RegistrationRejectDTO { Id = 3, Reason = "No." });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.RegistrationDecided, result.StatusMessage);
        }

        [Fact]
        public async Task SetLinkAsync_Done_ReturnsUpdatedAndPassesTheSwitch()
        {
            var input = new RegistrationLinkDTO { IsOpen = true };

            var result = await Service().SetLinkAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal([nameof(IRegistrationRepository.SetLinkAsync)], _repository.Calls);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SetLinkAsync_ParishGoneOrMission_ReturnsNotFound()
        {
            _repository.Outcome = new RegistrationSaveResult { Result = 0 };

            var result = await Service().SetLinkAsync(new RegistrationLinkDTO { IsOpen = false });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetRegistrationsAsync(new RegistrationQueryDTO()),
                await service.GetRegistrationAsync(3),
                await service.GetLinkAsync(),
                await service.SearchFamiliesAsync(new RegistrationFamilyQueryDTO()),
                await service.ApproveAsync(new RegistrationApproveDTO { Id = 3 }),
                await service.RejectAsync(new RegistrationRejectDTO { Id = 3, Reason = "No." }),
                await service.SetLinkAsync(new RegistrationLinkDTO { IsOpen = true })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetRegistrationsAsync(new RegistrationQueryDTO()),
                await service.GetRegistrationAsync(3),
                await service.GetLinkAsync(),
                await service.SearchFamiliesAsync(new RegistrationFamilyQueryDTO()),
                await service.ApproveAsync(new RegistrationApproveDTO { Id = 3 }),
                await service.RejectAsync(new RegistrationRejectDTO { Id = 3, Reason = "No." }),
                await service.SetLinkAsync(new RegistrationLinkDTO { IsOpen = true })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }

        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRegistrationsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SearchFamiliesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ApproveAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RejectAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SetLinkAsync(null!));
        }

        [Theory]
        [InlineData(RegistrationSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(RegistrationSaveStatus.AlreadyDecided, ErrorCodes.Conflict, ParishMessages.RegistrationDecided)]
        [InlineData(RegistrationSaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.FamilyEmailExists)]
        [InlineData(RegistrationSaveStatus.FamilyCodeExists, ErrorCodes.Conflict, ParishMessages.RegistrationCodeTaken)]
        [InlineData(RegistrationSaveStatus.MemberCodeExists, ErrorCodes.Conflict, ParishMessages.RegistrationCodeTaken)]
        [InlineData(RegistrationSaveStatus.FamilyInactive, ErrorCodes.Conflict, ParishMessages.FamilyInactive)]
        [InlineData(RegistrationSaveStatus.FamilyInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyInvalid)]
        [InlineData(RegistrationSaveStatus.AddressMissing, ErrorCodes.UnprocessableEntity, ParishMessages.RegistrationAddressMissing)]
        [InlineData(RegistrationSaveStatus.Closed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(RegistrationSaveStatus.Done, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((RegistrationSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapDecisionRefusal_EveryOutcome_MapsToItsStatusAndMessage(RegistrationSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = RegistrationService.MapDecisionRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }
    }
}
