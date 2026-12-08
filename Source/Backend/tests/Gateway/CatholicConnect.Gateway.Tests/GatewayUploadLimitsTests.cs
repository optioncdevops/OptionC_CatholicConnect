namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayUploadLimits.ApplyAsync"/>: the proxy step raises the body limit only on a route that carries one.
    /// </summary>
    public class GatewayUploadLimitsTests
    {
        [Fact]
        public void DefaultMaxRequestBodySize_Is10Megabytes()
        {
            Assert.Equal(10L * 1024 * 1024, GatewayUploadLimits.DefaultMaxRequestBodySize);
        }

        [Fact]
        public async Task ApplyAsync_RouteWithALimit_SetsItAndRunsTheNextStep()
        {
            var bodySize = new FakeBodySizeFeature { MaxRequestBodySize = GatewayUploadLimits.DefaultMaxRequestBodySize };
            var context = CreateContext(new Dictionary<string, string> { [GatewayUploadLimits.MaxRequestBodySizeKey] = "52428800" }, bodySize);
            bool nextRan = false;

            await GatewayUploadLimits.ApplyAsync(context, _ =>
            {
                nextRan = true;
                return Task.CompletedTask;
            });

            Assert.True(nextRan);
            Assert.Equal(52_428_800, bodySize.MaxRequestBodySize);
        }

        [Fact]
        public async Task ApplyAsync_RouteWithoutMetadata_KeepsTheDefaultLimit()
        {
            var bodySize = new FakeBodySizeFeature { MaxRequestBodySize = GatewayUploadLimits.DefaultMaxRequestBodySize };
            var context = CreateContext(null, bodySize);

            await GatewayUploadLimits.ApplyAsync(context, _ => Task.CompletedTask);

            Assert.Equal(GatewayUploadLimits.DefaultMaxRequestBodySize, bodySize.MaxRequestBodySize);
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("-5")]
        public async Task ApplyAsync_LimitThatIsNotANumber_KeepsTheDefaultLimit(string value)
        {
            var bodySize = new FakeBodySizeFeature { MaxRequestBodySize = GatewayUploadLimits.DefaultMaxRequestBodySize };
            var context = CreateContext(new Dictionary<string, string> { [GatewayUploadLimits.MaxRequestBodySizeKey] = value }, bodySize);

            await GatewayUploadLimits.ApplyAsync(context, _ => Task.CompletedTask);

            Assert.Equal(GatewayUploadLimits.DefaultMaxRequestBodySize, bodySize.MaxRequestBodySize);
        }

        [Fact]
        public async Task ApplyAsync_BodyAlreadyBeingRead_LeavesTheLimitAndStillRunsTheNextStep()
        {
            var bodySize = new FakeBodySizeFeature { MaxRequestBodySize = GatewayUploadLimits.DefaultMaxRequestBodySize, IsReadOnly = true };
            var context = CreateContext(new Dictionary<string, string> { [GatewayUploadLimits.MaxRequestBodySizeKey] = "52428800" }, bodySize);
            bool nextRan = false;

            await GatewayUploadLimits.ApplyAsync(context, _ =>
            {
                nextRan = true;
                return Task.CompletedTask;
            });

            Assert.True(nextRan);
            Assert.Equal(GatewayUploadLimits.DefaultMaxRequestBodySize, bodySize.MaxRequestBodySize);
        }

        [Fact]
        public async Task ApplyAsync_NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => GatewayUploadLimits.ApplyAsync(null!, _ => Task.CompletedTask));
            await Assert.ThrowsAsync<ArgumentNullException>(() => GatewayUploadLimits.ApplyAsync(new DefaultHttpContext(), null!));
        }

        /// <summary>
        /// Builds a request whose matched proxy route carries the given metadata and whose server exposes the given body size feature.
        /// </summary>
        /// <param name="metadata">The route metadata, or null for none.</param>
        /// <param name="bodySize">The body size feature of the request.</param>
        /// <returns>The request context.</returns>
        public static HttpContext CreateContext(IReadOnlyDictionary<string, string>? metadata, IHttpMaxRequestBodySizeFeature bodySize)
        {
            var context = new DefaultHttpContext();
            var route = new RouteModel(new RouteConfig { RouteId = "job-portal-upload-route-1", ClusterId = "job-portal-cluster", Metadata = metadata }, null, HttpTransformer.Empty);
            context.Features.Set<IReverseProxyFeature>(new FakeProxyFeature(route));
            context.Features.Set(bodySize);
            return context;
        }

        /// <summary>
        /// A body size feature whose read-only state the test chooses.
        /// </summary>
        public sealed class FakeBodySizeFeature: IHttpMaxRequestBodySizeFeature
        {
            /// <summary>Gets or sets a value indicating whether the body has started to be read, so the limit can no longer change.</summary>
            public bool IsReadOnly { get; set; }

            /// <summary>Gets or sets the body limit of the request, in bytes.</summary>
            public long? MaxRequestBodySize { get; set; }
        }

        /// <summary>
        /// A proxy feature that only carries the matched route.
        /// </summary>
        /// <param name="route">The matched route.</param>
        public sealed class FakeProxyFeature(RouteModel route): IReverseProxyFeature
        {
            /// <summary>Gets the matched route.</summary>
            public RouteModel Route { get; } = route;

            /// <summary>Gets the cluster of the route: none in these tests.</summary>
            public ClusterModel Cluster => null!;

            /// <summary>Gets every destination of the cluster: none in these tests.</summary>
            public IReadOnlyList<DestinationState> AllDestinations => [];

            /// <summary>Gets or sets the destinations still available: none in these tests.</summary>
            public IReadOnlyList<DestinationState> AvailableDestinations { get; set; } = [];

            /// <summary>Gets or sets the destination the request was sent to: none in these tests.</summary>
            public DestinationState? ProxiedDestination { get; set; }
        }
    }
}
