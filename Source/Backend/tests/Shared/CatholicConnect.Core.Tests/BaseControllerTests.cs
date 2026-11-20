namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="BaseController"/>: how a service result becomes an HTTP answer, and the audit log helper.
    /// </summary>
    [Collection(SerilogGlobalState.Name)]
    public sealed class BaseControllerTests
    {
        /// <summary>
        /// Gets the ResultArgs status code and the HTTP status it must produce.
        /// </summary>
        public static TheoryData<int, int> StatusCodeMap { get; } = new()
        {
            { ErrorCodes.Success, StatusCodes.Status200OK },
            { ErrorCodes.CustomMessage, StatusCodes.Status200OK },
            { ErrorCodes.Created, StatusCodes.Status201Created },
            { ErrorCodes.Updated, StatusCodes.Status202Accepted },
            { ErrorCodes.NoRecordFound, StatusCodes.Status204NoContent },
            { ErrorCodes.BadRequest, StatusCodes.Status400BadRequest },
            { ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized },
            { ErrorCodes.Forbidden, StatusCodes.Status403Forbidden },
            { ErrorCodes.NotFound, StatusCodes.Status404NotFound },
            { ErrorCodes.RequestTimeOut, StatusCodes.Status408RequestTimeout },
            { ErrorCodes.Conflict, StatusCodes.Status409Conflict },
            { ErrorCodes.PreconditionFailed, StatusCodes.Status412PreconditionFailed },
            { ErrorCodes.UnsupportedMediaType, StatusCodes.Status415UnsupportedMediaType },
            { ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity },
            { ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError },
            { StatusCodes.Status503ServiceUnavailable, StatusCodes.Status503ServiceUnavailable },
            { ErrorCodes.Deleted, StatusCodes.Status200OK },
            { ErrorCodes.Exist, StatusCodes.Status409Conflict },
            { ErrorCodes.AlreadyExist, StatusCodes.Status409Conflict },
            { ErrorCodes.Failed, StatusCodes.Status400BadRequest },
            { ErrorCodes.NotExist, StatusCodes.Status400BadRequest },
            { 999, StatusCodes.Status400BadRequest }
        };

        [Theory]
        [MemberData(nameof(StatusCodeMap))]
        public void ApiResultArgs_StatusCode_ReturnsTheMappedHttpStatus(int statusCode, int expectedHttpStatus)
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = statusCode };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpGet);

            var withStatus = Assert.IsAssignableFrom<IStatusCodeActionResult>(action);
            Assert.Equal(expectedHttpStatus, withStatus.StatusCode);
        }

        [Theory]
        [MemberData(nameof(StatusCodeMap))]
        public void ApiResultArgs_TypedStatusCode_ReturnsTheMappedHttpStatus(int statusCode, int expectedHttpStatus)
        {
            var controller = new TestController();
            var result = new ResultArgs<string> { StatusCode = statusCode };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpGet);

            var withStatus = Assert.IsAssignableFrom<IStatusCodeActionResult>(action);
            Assert.Equal(expectedHttpStatus, withStatus.StatusCode);
        }

        [Fact]
        public void ApiResultArgs_Success_ReturnsOkWithTheEnvelope()
        {
            var controller = new TestController();
            var result = new ResultArgs { ResultData = "payload" };

            var action = controller.ApiResultArgs(result);

            var ok = Assert.IsType<OkObjectResult>(action);
            Assert.Same(result, ok.Value);
        }

        [Fact]
        public void ApiResultArgs_Created_ReturnsCreatedResultWithTheEnvelope()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.Created, ResultData = 12 };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPost);

            var created = Assert.IsType<CreatedResult>(action);
            Assert.Same(result, created.Value);
        }

        [Fact]
        public void ApiResultArgs_Updated_ReturnsAcceptedResultWithTheEnvelope()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.Updated };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPut);

            var accepted = Assert.IsType<AcceptedResult>(action);
            Assert.Same(result, accepted.Value);
        }

        [Fact]
        public void ApiResultArgs_NoRecordFound_ReturnsNoContentWithoutBody()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.NoRecordFound };

            var action = controller.ApiResultArgs(result);

            Assert.IsType<NoContentResult>(action);
        }

        [Fact]
        public void ApiResultArgs_Forbidden_ReturnsStatus403WithTheEnvelopeAsBody()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPost);

            var objectResult = Assert.IsType<ObjectResult>(action);
            Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
            Assert.Same(result, objectResult.Value);
        }

        [Theory]
        [InlineData(ErrorCodes.RequestTimeOut, StatusCodes.Status408RequestTimeout)]
        [InlineData(ErrorCodes.PreconditionFailed, StatusCodes.Status412PreconditionFailed)]
        [InlineData(ErrorCodes.UnsupportedMediaType, StatusCodes.Status415UnsupportedMediaType)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        [InlineData(StatusCodes.Status503ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        public void ApiResultArgs_StatusWithItsOwnHttpCode_ReturnsThatStatusWithTheEnvelopeAsBody(int statusCode, int expectedHttpStatus)
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = statusCode, StatusMessage = "Explained." };

            var action = controller.ApiResultArgs(result);

            var objectResult = Assert.IsType<ObjectResult>(action);
            Assert.Equal(expectedHttpStatus, objectResult.StatusCode);
            Assert.Same(result, objectResult.Value);
        }

        [Theory]
        [InlineData(ErrorCodes.Exist)]
        [InlineData(ErrorCodes.AlreadyExist)]
        [InlineData(ErrorCodes.Conflict)]
        public void ApiResultArgs_DuplicateStatus_ReturnsConflictWithTheEnvelope(int statusCode)
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = statusCode };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPost);

            var conflict = Assert.IsType<ConflictObjectResult>(action);
            Assert.Same(result, conflict.Value);
        }

        [Fact]
        public void ApiResultArgs_UnprocessableEntity_ReturnsUnprocessableEntityWithTheEnvelope()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPut);

            var unprocessable = Assert.IsType<UnprocessableEntityObjectResult>(action);
            Assert.Same(result, unprocessable.Value);
        }

        [Fact]
        public void ApiResultArgs_Unauthorized_ReturnsUnauthorizedWithTheEnvelope()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized };

            var action = controller.ApiResultArgs(result);

            var unauthorized = Assert.IsType<UnauthorizedObjectResult>(action);
            Assert.Same(result, unauthorized.Value);
        }

        [Fact]
        public void ApiResultArgs_StatusWithoutMapping_ReturnsBadRequestWithTheEnvelope()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.Failed, StatusMessage = ErrorMessages.Failed };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPost);

            var badRequest = Assert.IsType<BadRequestObjectResult>(action);
            Assert.Same(result, badRequest.Value);
        }

        [Fact]
        public void ApiResultArgs_NullResult_ReturnsBadRequest()
        {
            var controller = new TestController();

            var action = controller.ApiResultArgs(null!);

            Assert.IsType<BadRequestResult>(action);
        }

        [Fact]
        public void ApiResultArgs_NullTypedResult_ReturnsBadRequest()
        {
            var controller = new TestController();

            var action = controller.ApiResultArgs<string>(null!);

            Assert.IsType<BadRequestResult>(action);
        }

        [Fact]
        public void ApiResultArgs_StatusZeroGetWithoutData_ResolvesToNoContent()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpGet);

            Assert.IsType<NoContentResult>(action);
            Assert.Equal(ErrorCodes.NoRecordFound, result.StatusCode);
        }

        [Fact]
        public void ApiResultArgs_StatusZeroPostWithNewId_ResolvesToCreated()
        {
            var controller = new TestController();
            var result = new ResultArgs { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null, ResultData = 41 };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPost);

            Assert.IsType<CreatedResult>(action);
            Assert.Equal(ErrorCodes.Created, result.StatusCode);
        }

        [Fact]
        public void ApiResultArgs_StatusZeroTypedPutWithoutData_ResolvesToBadRequest()
        {
            var controller = new TestController();
            var result = new ResultArgs<string> { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null };

            var action = controller.ApiResultArgs(result, APIHttpType.HttpPut);

            Assert.IsType<BadRequestObjectResult>(action);
            Assert.Equal(ErrorCodes.Failed, result.StatusCode);
        }

        [Fact]
        public void BadRequestApi_Message_ReturnsBadRequestWithThatMessage()
        {
            var controller = new TestController();

            var action = controller.InvokeBadRequestApi("Nope.");

            var badRequest = Assert.IsType<BadRequestObjectResult>(action);
            var body = Assert.IsType<ResultArgs>(badRequest.Value);
            Assert.Equal(ErrorCodes.BadRequest, body.StatusCode);
            Assert.Equal("Nope.", body.StatusMessage);
        }

        [Fact]
        public void ApiFileResultArgs_SuccessWithFile_ReturnsTheFileWithItsContentTypeAndNoSniff()
        {
            var controller = new TestController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            byte[] content = [1, 2, 3];
            var result = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var action = controller.ApiFileResultArgs(result);

            var file = Assert.IsType<FileContentResult>(action);
            Assert.Equal(content, file.FileContents);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
        }

        [Fact]
        public void ApiFileResultArgs_SuccessWithFileName_ReturnsTheFileWithItsDownloadName()
        {
            var controller = new TestController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            byte[] content = [1, 2, 3];
            var result = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "application/octet-stream", FileName = "Template.xlsx" } };

            var action = controller.ApiFileResultArgs(result);

            var file = Assert.IsType<FileContentResult>(action);
            Assert.Equal(content, file.FileContents);
            Assert.Equal("Template.xlsx", file.FileDownloadName);
        }

        [Fact]
        public void ApiFileResultArgs_NotFound_ReturnsTheEnvelopeWithStatus404()
        {
            var controller = new TestController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var result = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var action = controller.ApiFileResultArgs(result);

            var notFound = Assert.IsType<NotFoundObjectResult>(action);
            Assert.Same(result, notFound.Value);
        }

        [Fact]
        public void ApiFileResultArgs_SuccessWithoutFile_ReturnsTheEnvelope()
        {
            var controller = new TestController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var result = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = "not a file" };

            var action = controller.ApiFileResultArgs(result);

            var ok = Assert.IsType<OkObjectResult>(action);
            Assert.Same(result, ok.Value);
        }

        [Fact]
        public void ApiFileResultArgs_NullResult_ReturnsBadRequest()
        {
            var controller = new TestController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var action = controller.ApiFileResultArgs(null!);

            Assert.IsType<BadRequestResult>(action);
        }

        [Fact]
        public void AuditSeriLog_AllValues_WritesOneEventWithTheAuditProperties()
        {
            var sink = new ListSink();
            var previous = Log.Logger;
            Log.Logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
            try
            {
                var controller = new TestController();

                controller.AuditSeriLog("42", "Province", "SaveProvince", /*lang=json,strict*/ "{\"name\":\"Lombardy\"}", "Province saved");
            }
            finally
            {
                Log.CloseAndFlush();
                Log.Logger = previous;
            }

            var logEvent = Assert.Single(sink.Events);
            Assert.Equal("42", ListSink.Property(logEvent, "UserId"));
            Assert.Equal("Province", ListSink.Property(logEvent, "ControllerName"));
            Assert.Equal("SaveProvince", ListSink.Property(logEvent, "ActionName"));
            Assert.Equal(/*lang=json,strict*/ "{\"name\":\"Lombardy\"}", ListSink.Property(logEvent, "ChangeData"));
            Assert.Equal("Province saved", ListSink.Property(logEvent, "AuditMessage"));
        }

        [Fact]
        public void AuditSeriLog_OnlyUserId_UsesTheDefaultAuditMessageAndEmptyValues()
        {
            var sink = new ListSink();
            var previous = Log.Logger;
            Log.Logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
            try
            {
                var controller = new TestController();

                controller.AuditSeriLog("42");
            }
            finally
            {
                Log.CloseAndFlush();
                Log.Logger = previous;
            }

            var logEvent = Assert.Single(sink.Events);
            Assert.Equal("Audit", ListSink.Property(logEvent, "AuditMessage"));
            Assert.Equal(string.Empty, ListSink.Property(logEvent, "ControllerName"));
            Assert.Equal(string.Empty, ListSink.Property(logEvent, "ChangeData"));
        }
    }
}
