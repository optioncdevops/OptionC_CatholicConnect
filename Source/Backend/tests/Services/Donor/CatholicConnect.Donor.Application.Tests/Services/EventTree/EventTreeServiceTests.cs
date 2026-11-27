namespace CatholicConnect.Donor.Application.Tests.Services.EventTree
{
    /// <summary>
    /// Tests of EventTreeService: the two pickers (200), the two trees (200 with the nodes; 404 for an event the caller may not see) and a 500
    /// for every failure.
    /// </summary>
    public class EventTreeServiceTests
    {
        private readonly FakeEventTreeRepository _repository = new();

        /// <summary>Builds the service as donor 1396.</summary>
        /// <returns>The service.</returns>
        private EventTreeService Service()
        {
            return new EventTreeService(_repository, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3 }, NullLogger<EventTreeService>.Instance);
        }

        /// <summary>Both pickers answer 200 with the events as read.</summary>
        [Fact]
        public async Task Pickers_ReturnTheEvents()
        {
            _repository.Events = [new EventTreeEventResult { EventId = 27, EventName = "Retreat" }];

            var invited = await Service().GetInvitedEventsAsync();
            var giving = await Service().GetGivingTreeEventsAsync();

            Assert.Equal(ErrorCodes.Success, invited.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, invited.StatusMessage);
            Assert.Same(_repository.Events, invited.ResultData);
            Assert.Same(_repository.Events, giving.ResultData);
        }

        /// <summary>Both trees answer 200 with the tree, or 404 when the caller may not see the event.</summary>
        /// <param name="found">Whether the repository finds the event.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Trees_MapFoundAndNotFound(bool found)
        {
            _repository.Tree = found ? new EventTreeResult { EventId = 27, RaisedAmount = 25m, Nodes = [new EventTreeNodeResult { NodeId = 1396, Name = "Ann Lee", Amount = 25m }] } : null;
            var key = new EventTreeKeyDTO { EventId = 27 };

            ResultArgs[] results = [await Service().GetInvitedTreeAsync(key), await Service().GetGivingTreeAsync(key)];

            Assert.All(results, result => Assert.Equal(found ? ErrorCodes.Success : ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(found ? ErrorMessages.DataRetrievedSuccessfully : ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Equal(found, result.ResultData is EventTreeResult));
        }

        /// <summary>Every method answers 500 when the repository fails.</summary>
        [Fact]
        public async Task AllMethods_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;
            var key = new EventTreeKeyDTO { EventId = 27 };

            ResultArgs[] results = [await Service().GetInvitedEventsAsync(), await Service().GetInvitedTreeAsync(key), await Service().GetGivingTreeEventsAsync(), await Service().GetGivingTreeAsync(key)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }
    }
}
