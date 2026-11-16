namespace CatholicConnect.Event.API.Tests.Controllers.Budget
{
    /// <summary>
    /// Tests for <see cref="BudgetController"/>: the class needs a token and the Budgets right, each action has its verb, calls its service method once with the
    /// bound arguments, maps the status of the ResultArgs to the HTTP answer and serves a file only when the service returns one; no DTO carries the parish, an
    /// audit field or a computed total.
    /// </summary>
    public class BudgetControllerTests
    {
        private readonly FakeBudgetService _service = new();

        private BudgetController Controller()
        {
            return new BudgetController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheBudgetsRight()
        {
            Assert.NotNull(typeof(BudgetController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(BudgetController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Budgets, typeof(BudgetController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            foreach (string action in new[] { nameof(BudgetController.GetBudgets), nameof(BudgetController.GetBudgetById), nameof(BudgetController.GetExpenses), nameof(BudgetController.GetExpenseById), nameof(BudgetController.GetExpenseAttachment) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BudgetController), action));
            }

            foreach (string action in new[] { nameof(BudgetController.SaveBudget), nameof(BudgetController.SaveExpense), nameof(BudgetController.UploadExpenseAttachment) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(BudgetController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(BudgetController), nameof(BudgetController.UpdateBudget)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(BudgetController), nameof(BudgetController.UpdateExpense)));
            foreach (string action in new[] { nameof(BudgetController.DeleteBudgets), nameof(BudgetController.DeleteExpense), nameof(BudgetController.DeleteExpenseAttachment) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(BudgetController), action));
            }
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldAndNoTotal()
        {
            foreach (var type in new[] { typeof(BudgetDTO), typeof(ExpenseDTO), typeof(BudgetIdsDTO), typeof(ExpenseQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("BalanceAmount", names);
                Assert.DoesNotContain("ExpenseTotal", names);
            }
        }

        [Fact]
        public async Task GetBudgets_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetBudgets(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.GetBudgetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetBudgets_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBudgets(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetBudgetById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetBudgetById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.GetBudgetByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetExpenses_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ExpenseQueryDTO { EventId = 3, BudgetId = 4 };

            var result = await Controller().GetExpenses(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.GetExpenseListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetExpenseById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetExpenseById(3, 7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.GetExpenseByIdAsync)], _service.Calls);
            Assert.Equal((3, 7), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetExpenseAttachment_ServiceReturnsAFile_ReturnsTheFileWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "application/pdf", FileName = "Receipt.pdf" } };

            var result = await Controller().GetExpenseAttachment(3, 7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal("Receipt.pdf", file.FileDownloadName);
            Assert.Equal((3, 7), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetExpenseAttachment_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetExpenseAttachment(3, 7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveBudget_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new BudgetDTO { Name = "Food" };

            var result = await Controller().SaveBudget(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.AddBudgetAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveBudget_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.BudgetsDisabled };

            var result = await Controller().SaveBudget(3, new BudgetDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveExpense_ServiceCreates_Returns201AndPassesTheIdsAndBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 20 };
            var input = new ExpenseDTO { Name = "Rice" };

            var result = await Controller().SaveExpense(3, 4, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.AddExpenseAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveExpense_ServiceAnswersOverBalance_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.ExpenseOverBalance };

            var result = await Controller().SaveExpense(3, 4, new ExpenseDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadExpenseAttachment_ServiceSucceeds_ReturnsOkAndPassesTheFile()
        {
            var input = new ExpenseAttachmentDTO();

            var result = await Controller().UploadExpenseAttachment(3, 7, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.UploadExpenseAttachmentAsync)], _service.Calls);
            Assert.Equal((3, 7), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateBudget_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new BudgetDTO { Name = "Food" };

            var result = await Controller().UpdateBudget(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.UpdateBudgetAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateBudget_ServiceAnswersAllottedBelowExpenses_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.BudgetAllottedBelowExpenses };

            var result = await Controller().UpdateBudget(3, 4, new BudgetDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateExpense_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new ExpenseDTO { Name = "Rice" };

            var result = await Controller().UpdateExpense(3, 7, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.UpdateExpenseAsync)], _service.Calls);
            Assert.Equal((3, 7), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteBudgets_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new BudgetIdsDTO { Ids = [4, 5] };

            var result = await Controller().DeleteBudgets(3, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.DeleteBudgetsAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteBudgets_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().DeleteBudgets(3, new BudgetIdsDTO { Ids = [4] });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteExpense_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteExpense(3, 7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.DeleteExpenseAsync)], _service.Calls);
            Assert.Equal((3, 7), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteExpenseAttachment_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteExpenseAttachment(3, 7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBudgetService.DeleteExpenseAttachmentAsync)], _service.Calls);
            Assert.Equal((3, 7), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteExpenseAttachment_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteExpenseAttachment(3, 7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
