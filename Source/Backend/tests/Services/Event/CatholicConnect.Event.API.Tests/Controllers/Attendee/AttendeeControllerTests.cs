namespace CatholicConnect.Event.API.Tests.Controllers.Attendee
{
    /// <summary>
    /// Tests for <see cref="AttendeeController"/>: the class needs a token and the Attendees right, each action has its verb, calls its service method once with the
    /// bound arguments, maps the status of the ResultArgs to the HTTP answer and serves the template file only when the service returns one; no DTO carries the parish,
    /// an audit field, the source or the attendee code.
    /// </summary>
    public class AttendeeControllerTests
    {
        private readonly FakeAttendeeService _service = new();

        private AttendeeController Controller()
        {
            return new AttendeeController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheAttendeesRight()
        {
            Assert.NotNull(typeof(AttendeeController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(AttendeeController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Attendees, typeof(AttendeeController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AttendeeController), nameof(AttendeeController.GetAttendees)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AttendeeController), nameof(AttendeeController.GetAttendeeById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AttendeeController), nameof(AttendeeController.GetImportTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AttendeeController), nameof(AttendeeController.SaveAttendee)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AttendeeController), nameof(AttendeeController.ImportAttendees)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AttendeeController), nameof(AttendeeController.UpdateAttendee)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(AttendeeController), nameof(AttendeeController.DeleteAttendee)));
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldNoSourceAndNoCode()
        {
            foreach (var type in new[] { typeof(AttendeeDTO), typeof(AttendeeBaseDTO), typeof(AttendeeQueryDTO), typeof(AttendeeImportDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("CheckedInBy", names);
                Assert.DoesNotContain("Source", names);
                Assert.DoesNotContain("AttendeeCode", names);
                Assert.DoesNotContain("TicketNumber", names);
            }
        }

        [Fact]
        public async Task GetAttendees_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new AttendeeQueryDTO { EventId = 3, TicketId = 7, IsPaid = true, CheckedIn = false };

            var result = await Controller().GetAttendees(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAttendeeService.GetAttendeeListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetAttendees_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetAttendees(new AttendeeQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetAttendeeById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetAttendeeById(3, 0);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAttendeeService.GetAttendeeByIdAsync)], _service.Calls);
            Assert.Equal((3, 0), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetImportTemplate_ServiceReturnsAFile_ReturnsTheFileWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [0x50, 0x4B], ContentType = AttendeeLimits.XlsxContentType, FileName = AttendeeLimits.ImportTemplateFileName } };

            var result = await Controller().GetImportTemplate(3);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(AttendeeLimits.XlsxContentType, file.ContentType);
            Assert.Equal(AttendeeLimits.ImportTemplateFileName, file.FileDownloadName);
            Assert.Equal([nameof(IAttendeeService.GetImportTemplateAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetImportTemplate_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetImportTemplate(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveAttendee_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 41 };
            var input = new AttendeeDTO { TicketId = 7, FirstName = "Mary", LastName = "Jones" };

            var result = await Controller().SaveAttendee(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAttendeeService.AddAttendeeAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task SaveAttendee_ServiceRefuses_ReturnsItsStatus(long code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().SaveAttendee(3, new AttendeeDTO());

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ImportAttendees_ServiceCreates_Returns201AndPassesTheUpload()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = EventMessages.AttendeeImported };
            var input = new AttendeeImportDTO();

            var result = await Controller().ImportAttendees(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAttendeeService.ImportAttendeesAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ImportAttendees_RowErrors_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.ImportRowErrors };

            var result = await Controller().ImportAttendees(3, new AttendeeImportDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateAttendee_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new AttendeeBaseDTO { FirstName = "Mary", LastName = "Jones" };

            var result = await Controller().UpdateAttendee(3, 41, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAttendeeService.UpdateAttendeeAsync)], _service.Calls);
            Assert.Equal((3, 41), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteAttendee_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteAttendee(3, 41);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAttendeeService.DeleteAttendeeAsync)], _service.Calls);
            Assert.Equal((3, 41), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteAttendee_ParticipantBooking_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.AttendeeParticipantBooking };

            var result = await Controller().DeleteAttendee(3, 41);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
