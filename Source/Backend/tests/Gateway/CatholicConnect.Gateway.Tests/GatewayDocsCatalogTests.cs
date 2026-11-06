namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayDocsCatalog"/>: discovery of Swagger documents from local hosts that stand in for the services.
    /// </summary>
    public class GatewayDocsCatalogTests
    {
        private const string UnreachableOrigin = "http://127.0.0.1:1";

        [Fact]
        public async Task GetDocsAsync_ServiceReportsNames_ReturnsOneDocPerNameWithPrefixAndLabel()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant", "GrantAdmin");
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:grant:Label"] = "Grants",
                ["Gateway:Services:grant:UpstreamOrigin"] = host.Origin
            });
            using var catalog = new GatewayDocsCatalog(configuration, NullLogger<GatewayDocsCatalog>.Instance);

            var docs = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal(
                [new GatewayDiscoveredDoc("/grant", "Grants", "Grant"), new GatewayDiscoveredDoc("/grant", "Grants", "GrantAdmin")],
                docs);
        }

        [Fact]
        public async Task GetDocsAsync_ServiceReportsBlankNames_DropsThem()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant", string.Empty, "   ");
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            var docs = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal("Grant", Assert.Single(docs).Name);
        }

        [Fact]
        public async Task GetDocsAsync_ServiceReportsJsonNull_ReturnsNoDocs()
        {
            await using var host = await FakeDocsHost.StartAsync();
            host.Body = "null";
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task GetDocsAsync_SecondCallWithinTheCacheTime_DoesNotAskTheServiceAgain()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            var first = await catalog.GetDocsAsync(CancellationToken.None);
            var second = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal(1, host.RequestCount);
            Assert.Equal(first, second);
        }

        [Fact]
        public async Task GetDocsAsync_SeveralServices_ReturnsTheirDocsInKeyOrderAndAsksEachOnce()
        {
            await using var auth = await FakeDocsHost.StartAsync("Auth");
            await using var grant = await FakeDocsHost.StartAsync("Grant");
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", grant.Origin), ("auth", auth.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            var docs = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal(["/auth", "/grant"], docs.Select(doc => doc.PathPrefix));
            Assert.Equal(1, auth.RequestCount);
            Assert.Equal(1, grant.RequestCount);
        }

        [Fact]
        public async Task GetDocsAsync_DisabledService_IsNotAsked()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:grant:Enabled"] = "false",
                ["Gateway:Services:grant:UpstreamOrigin"] = host.Origin,
                ["Gateway:Services:auth:UpstreamOrigin"] = UnreachableOrigin
            });
            using var catalog = new GatewayDocsCatalog(configuration, NullLogger<GatewayDocsCatalog>.Instance);

            await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal(0, host.RequestCount);
        }

        [Fact]
        public async Task GetDocsAsync_ServiceAnswersNotFound_ReturnsNoDocsWithoutThrowing()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            host.StatusCode = 404;
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task GetDocsAsync_ServiceAnswersServerError_ReturnsNoDocsWithoutThrowing()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            host.StatusCode = 500;
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task GetDocsAsync_ServiceAnswersInvalidJson_ReturnsNoDocsWithoutThrowing()
        {
            await using var host = await FakeDocsHost.StartAsync();
            host.Body = "this is not json";
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task GetDocsAsync_ServiceAnswersJsonOfTheWrongShape_ReturnsNoDocsWithoutThrowing()
        {
            await using var host = await FakeDocsHost.StartAsync();
            host.Body = /*lang=json,strict*/ "{\"docs\":[\"Grant\"]}";
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task GetDocsAsync_ServiceIsNotRunning_ReturnsNoDocsWithoutThrowing()
        {
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", UnreachableOrigin)), NullLogger<GatewayDocsCatalog>.Instance);

            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task GetDocsAsync_OneServiceIsDown_StillReturnsTheDocsOfTheOthers()
        {
            await using var grant = await FakeDocsHost.StartAsync("Grant");
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("auth", UnreachableOrigin), ("grant", grant.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            var docs = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal("Grant", Assert.Single(docs).Name);
        }

        [Fact]
        public async Task GetDocsAsync_ServiceFailed_DoesNotAskAgainWithinTheShortRetryTime()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            host.StatusCode = 500;
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            await catalog.GetDocsAsync(CancellationToken.None);
            host.StatusCode = 200;
            var second = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal(1, host.RequestCount);
            Assert.Empty(second);
        }

        [Fact]
        public async Task GetDocsAsync_ServiceRecoversAfterTheRetryTime_ReturnsItsDocs()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            host.StatusCode = 503;
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);
            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));

            host.StatusCode = 200;
            await Task.Delay(TimeSpan.FromSeconds(5.3));
            var docs = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal("Grant", Assert.Single(docs).Name);
            Assert.Equal(2, host.RequestCount);
        }

        [Fact]
        public async Task GetDocsAsync_ServiceGoesDownAfterTheCacheExpired_KeepsTheLastKnownDocs()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant", "GrantAdmin");
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);
            var known = await catalog.GetDocsAsync(CancellationToken.None);
            ExpireCache(catalog, "grant");

            host.StatusCode = 500;
            var afterFailure = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal(2, host.RequestCount);
            Assert.Equal(2, known.Count);
            Assert.Equal(known, afterFailure);
        }

        [Fact]
        public async Task GetDocsAsync_ServiceChangesItsDocsAfterTheCacheExpired_ReturnsTheNewDocs()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);
            await catalog.GetDocsAsync(CancellationToken.None);
            ExpireCache(catalog, "grant");

            host.Body = "[\"Grant\",\"GrantReports\"]";
            var docs = await catalog.GetDocsAsync(CancellationToken.None);

            Assert.Equal(["Grant", "GrantReports"], docs.Select(doc => doc.Name));
        }

        [Fact]
        public async Task GetDocsAsync_ServiceAnswersTooSlowly_ReturnsNoDocsAfterTheTimeout()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            host.Delay = TimeSpan.FromSeconds(6);
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var docs = await catalog.GetDocsAsync(CancellationToken.None);
            watch.Stop();

            Assert.Empty(docs);
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5.5), $"The request was not cut off by the timeout (took {watch.Elapsed}).");
        }

        [Fact]
        public async Task GetDocsAsync_CallerCancels_ThrowsOperationCanceled()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => catalog.GetDocsAsync(cancellation.Token));
        }

        [Fact]
        public async Task GetDocsAsync_NoServicesConfigured_ReturnsNoDocs()
        {
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.Build(new Dictionary<string, string?>()), NullLogger<GatewayDocsCatalog>.Instance);

            Assert.Empty(await catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task GetDocsAsync_ServiceWithoutUpstreamOrigin_ThrowsInvalidOperation()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?> { ["Gateway:Services:grant:Label"] = "Grant" });
            using var catalog = new GatewayDocsCatalog(configuration, NullLogger<GatewayDocsCatalog>.Instance);

            await Assert.ThrowsAsync<InvalidOperationException>(() => catalog.GetDocsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task Dispose_AfterUse_CanBeCalledTwice()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("grant", host.Origin)), NullLogger<GatewayDocsCatalog>.Instance);
            await catalog.GetDocsAsync(CancellationToken.None);

            catalog.Dispose();
            catalog.Dispose();
        }

        // The cache lives in a private field and a found answer stays valid for 30 seconds: age one entry by reflection
        // instead of waiting for the real time-to-live.
        private static void ExpireCache(GatewayDocsCatalog catalog, string serviceName)
        {
            var field = typeof(GatewayDocsCatalog).GetField("_cache", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var cache = (System.Collections.IDictionary)field.GetValue(catalog)!;
            object entry = cache[serviceName]!;
            var entryType = entry.GetType();
            object docs = entryType.GetProperty("Docs")!.GetValue(entry)!;
            cache[serviceName] = Activator.CreateInstance(entryType, docs, DateTime.UtcNow.AddMinutes(-1));
        }
    }
}
