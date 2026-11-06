namespace CatholicConnect.Core.Tests.Middlewares
{
    /// <summary>
    /// Tests for <see cref="GlobalExceptionHandlerMiddleware"/>: an unhandled exception becomes a JSON 500 without the exception text.
    /// </summary>
    public sealed class GlobalExceptionHandlerMiddlewareTests
    {
        /// <summary>
        /// Response feature that reports the response as already started.
        /// </summary>
        private sealed class StartedResponseFeature: HttpResponseFeature
        {
            /// <summary>
            /// Reports that the response has already started, so the middleware cannot write an error body.
            /// </summary>
            public override bool HasStarted => true;
        }

        [Fact]
        public async Task InvokeAsync_NoException_PassesThroughWithoutChangingTheResponse()
        {
            var logger = new CapturingLogger<GlobalExceptionHandlerMiddleware>();
            var middleware = new GlobalExceptionHandlerMiddleware(_ => Task.CompletedTask, logger);
            var context = new DefaultHttpContext();

            await middleware.InvokeAsync(context);

            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
            Assert.Empty(logger.Entries);
        }

        [Fact]
        public async Task InvokeAsync_UnhandledException_WritesAJsonInternalServerErrorWithTheTraceId()
        {
            var logger = new CapturingLogger<GlobalExceptionHandlerMiddleware>();
            var middleware = new GlobalExceptionHandlerMiddleware(_ => throw new InvalidOperationException("secret-detail-do-not-leak"), logger);
            var context = new DefaultHttpContext { TraceIdentifier = "trace-500" };
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);

            Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
            Assert.StartsWith("application/json", context.Response.ContentType, StringComparison.Ordinal);
            context.Response.Body.Position = 0;
            using var json = await JsonDocument.ParseAsync(context.Response.Body);
            Assert.Equal(ErrorCodes.InternalServerError, json.RootElement.GetProperty("statusCode").GetInt32());
            Assert.Equal(ErrorMessages.InternalServerError, json.RootElement.GetProperty("statusMessage").GetString());
            Assert.Equal("trace-500", json.RootElement.GetProperty("traceId").GetString());
        }

        [Fact]
        public async Task InvokeAsync_UnhandledException_DoesNotSendTheExceptionTextToTheClient()
        {
            var middleware = new GlobalExceptionHandlerMiddleware(_ => throw new InvalidOperationException("secret-detail-do-not-leak"), new CapturingLogger<GlobalExceptionHandlerMiddleware>());
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);

            context.Response.Body.Position = 0;
            string body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            Assert.DoesNotContain("secret-detail-do-not-leak", body, StringComparison.Ordinal);
            Assert.DoesNotContain(nameof(InvalidOperationException), body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task InvokeAsync_UnhandledException_LogsTheExceptionAsAnError()
        {
            var exception = new InvalidOperationException("boom");
            var logger = new CapturingLogger<GlobalExceptionHandlerMiddleware>();
            var middleware = new GlobalExceptionHandlerMiddleware(_ => throw exception, logger);
            var context = new DefaultHttpContext { TraceIdentifier = "trace-log" };
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);

            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.Same(exception, entry.Exception);
            Assert.Contains("trace-log", entry.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task InvokeAsync_ResponseAlreadyStarted_RethrowsTheException()
        {
            var logger = new CapturingLogger<GlobalExceptionHandlerMiddleware>();
            var middleware = new GlobalExceptionHandlerMiddleware(_ => throw new InvalidOperationException("late failure"), logger);
            var context = new DefaultHttpContext();
            context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));

            Assert.Equal("late failure", thrown.Message);
            Assert.Single(logger.Entries);
        }

        [Fact]
        public async Task InvokeAsync_NullContext_ThrowsArgumentNullException()
        {
            var middleware = new GlobalExceptionHandlerMiddleware(_ => Task.CompletedTask, new CapturingLogger<GlobalExceptionHandlerMiddleware>());

            await Assert.ThrowsAsync<ArgumentNullException>(() => middleware.InvokeAsync(null!));
        }
    }
}
