namespace CatholicConnect.Event.Application.Tests.Services.Checklist
{
    /// <summary>
    /// Tests for <see cref="ChecklistService"/>: every outcome of every method to its exact status code and message, the not-found answers of the list and the form,
    /// the unauthenticated refusal and the exception path.
    /// </summary>
    public class ChecklistServiceTests
    {
        private readonly FakeChecklistRepository _repository = new();

        private ChecklistService Service(UserContextData? user = null)
        {
            return new ChecklistService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ChecklistService>.Instance);
        }

        private static ChecklistTaskDTO Task1()
        {
            return new ChecklistTaskDTO { Title = "Book the hall", DueDate = "2026-12-01", CategoryId = 9, AssignedContactId = 2 };
        }

        [Fact]
        public async Task GetTaskListAsync_EventOfTheParish_ReturnsTheList()
        {
            _repository.List = new ChecklistListResult { EventName = "Retreat", PendingCount = 1, Items = [new ChecklistTaskResult { Id = 4 }] };

            var result = await Service().GetTaskListAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.List, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetTaskListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.List = null;

            var result = await Service().GetTaskListAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetTaskListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetTaskListAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetTaskListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTaskListAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetTaskByIdAsync_BlankForm_ReturnsTheForm()
        {
            _repository.Form = new ChecklistFormResult { Contacts = [new EventLookupResult { Id = 2 }] };

            var result = await Service().GetTaskByIdAsync(3, 0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
        }

        [Fact]
        public async Task GetTaskByIdAsync_TaskOfTheEvent_ReturnsTheForm()
        {
            _repository.Form = new ChecklistFormResult { Task = new ChecklistTaskResult { Id = 4 } };

            var result = await Service().GetTaskByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetTaskByIdAsync_TaskNotOfTheEvent_ReturnsNotFound()
        {
            _repository.Form = new ChecklistFormResult();

            var result = await Service().GetTaskByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetTaskByIdAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetTaskByIdAsync(3, 0);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetTaskByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTaskByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddTaskAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 15 };
            var input = Task1();

            var result = await Service().AddTaskAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(15, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.TaskTitleExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, EventMessages.TaskAssigneeInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.TaskDueDateOutOfRange)]
        [InlineData(-8, ErrorCodes.Conflict, EventMessages.TaskLimit)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.ChecklistDisabled)]
        [InlineData(-27, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddTaskAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddTaskAsync(3, Task1());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddTaskAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddTaskAsync(3, Task1());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddTaskAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddTaskAsync(3, Task1());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.TaskTitleExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, EventMessages.TaskAssigneeInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.TaskDueDateOutOfRange)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.ChecklistDisabled)]
        public async Task UpdateTaskAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateTaskAsync(3, 4, Task1());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateTaskAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateTaskAsync(3, 4, Task1());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.ChecklistDisabled)]
        public async Task SetTaskCompletedAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().SetTaskCompletedAsync(3, 4, true);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(true, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SetTaskCompletedAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetTaskCompletedAsync(3, 4, false);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.ChecklistDisabled)]
        public async Task SetTaskImportantAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().SetTaskImportantAsync(3, 4, true);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SetTaskImportantAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetTaskImportantAsync(3, 4, true);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.ChecklistDisabled)]
        public async Task SetTaskStatusAsync_Outcome_ReturnsTheMappedAnswerAndPassesTheStatus(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().SetTaskStatusAsync(3, 4, new ChecklistStatusDTO { TaskStatus = 2 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(2, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SetTaskStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetTaskStatusAsync(3, 4, new ChecklistStatusDTO { TaskStatus = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.TaskOrderMismatch)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.ChecklistDisabled)]
        public async Task SaveTaskOrderAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };
            var input = new ChecklistOrderDTO { Ids = [5, 4] };

            var result = await Service().SaveTaskOrderAsync(3, input);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SaveTaskOrderAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveTaskOrderAsync(3, new ChecklistOrderDTO { Ids = [4] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.ChecklistDisabled)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteTaskAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeleteTaskAsync(3, 4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteTaskAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteTaskAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
