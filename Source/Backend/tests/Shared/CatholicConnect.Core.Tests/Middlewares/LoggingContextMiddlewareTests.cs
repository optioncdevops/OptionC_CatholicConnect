namespace CatholicConnect.Core.Tests.Middlewares
{
    /// <summary>
    /// Tests for <see cref="LoggingContextMiddleware"/>: log events written during a request carry the user and the request path.
    /// </summary>
    [Collection(SerilogGlobalState.Name)]
    public sealed class LoggingContextMiddlewareTests
    {
        /// <summary>
        /// Runs the middleware once and returns the event that a later middleware wrote while the request was in flight.
        /// </summary>
        private static async Task<LogEvent> RunAsync(ClaimsPrincipal user, string path)
        {
            var sink = new ListSink();
            var previous = Log.Logger;
            Log.Logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
            try
            {
                var middleware = new LoggingContextMiddleware(_ =>
                {
                    Log.Information("inside the request");
                    return Task.CompletedTask;
                });
                var context = new DefaultHttpContext { User = user };
                context.Request.Path = path;

                await middleware.InvokeAsync(context);
            }
            finally
            {
                await Log.CloseAndFlushAsync();
                Log.Logger = previous;
            }

            return Assert.Single(sink.Events);
        }

        [Fact]
        public async Task InvokeAsync_AuthenticatedUserWithUserIdClaim_AddsTheClaimValueAsUserId()
        {
            var identity = new ClaimsIdentity([new Claim(SessionField.UserId, "17"), new Claim(ClaimTypes.Name, "alice")], "test");

            var logEvent = await RunAsync(new ClaimsPrincipal(identity), "/api/v1/Grant/GetGrants");

            Assert.Equal("17", ListSink.Property(logEvent, "UserId"));
        }

        [Fact]
        public async Task InvokeAsync_AuthenticatedUserWithoutUserIdClaim_FallsBackToTheIdentityName()
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "alice")], "test");

            var logEvent = await RunAsync(new ClaimsPrincipal(identity), "/api/v1/Grant/GetGrants");

            Assert.Equal("alice", ListSink.Property(logEvent, "UserId"));
        }

        [Fact]
        public async Task InvokeAsync_AuthenticatedUserWithoutClaimOrName_UsesAnonymous()
        {
            var identity = new ClaimsIdentity([new Claim(SessionField.Email, "alice@example.org")], "test");

            var logEvent = await RunAsync(new ClaimsPrincipal(identity), "/api/v1/Grant/GetGrants");

            Assert.Equal("Anonymous", ListSink.Property(logEvent, "UserId"));
        }

        [Fact]
        public async Task InvokeAsync_UnauthenticatedUser_UsesAnonymousEvenWhenAClaimExists()
        {
            var identity = new ClaimsIdentity([new Claim(SessionField.UserId, "17")]);

            var logEvent = await RunAsync(new ClaimsPrincipal(identity), "/api/v1/Grant/GetGrants");

            Assert.Equal("Anonymous", ListSink.Property(logEvent, "UserId"));
        }

        [Fact]
        public async Task InvokeAsync_Request_AddsTheRequestPathAsActionName()
        {
            var logEvent = await RunAsync(new ClaimsPrincipal(new ClaimsIdentity()), "/api/v1/Grant/GetGrants");

            Assert.Equal("/api/v1/Grant/GetGrants", ListSink.Property(logEvent, "ActionName"));
        }

        [Fact]
        public async Task InvokeAsync_AfterTheRequest_DoesNotLeakThePropertiesIntoLaterEvents()
        {
            var sink = new ListSink();
            var previous = Log.Logger;
            Log.Logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
            try
            {
                var middleware = new LoggingContextMiddleware(_ => Task.CompletedTask);
                var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SessionField.UserId, "17")], "test")) };

                await middleware.InvokeAsync(context);
                Log.Information("after the request");
            }
            finally
            {
                await Log.CloseAndFlushAsync();
                Log.Logger = previous;
            }

            var logEvent = Assert.Single(sink.Events);
            Assert.Null(ListSink.Property(logEvent, "UserId"));
            Assert.Null(ListSink.Property(logEvent, "ActionName"));
        }

        [Fact]
        public async Task InvokeAsync_Request_CallsTheNextMiddlewareOnce()
        {
            int calls = 0;
            var middleware = new LoggingContextMiddleware(_ =>
            {
                calls++;
                return Task.CompletedTask;
            });

            await middleware.InvokeAsync(new DefaultHttpContext());

            Assert.Equal(1, calls);
        }

        [Fact]
        public async Task InvokeAsync_NullContext_ThrowsArgumentNullException()
        {
            var middleware = new LoggingContextMiddleware(_ => Task.CompletedTask);

            await Assert.ThrowsAsync<ArgumentNullException>(() => middleware.InvokeAsync(null!));
        }
    }
}
