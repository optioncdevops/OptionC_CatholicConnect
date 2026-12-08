namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayServiceCatalog"/>: binding of <c>Gateway:Services</c> and the YARP routes and clusters built from it.
    /// </summary>
    public class GatewayServiceCatalogTests
    {
        #region Load

        [Fact]
        public void Load_NullConfiguration_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => GatewayServiceCatalog.Load(null!));
        }

        [Fact]
        public void Load_NoGatewaySection_ReturnsEmptyList()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>());

            Assert.Empty(GatewayServiceCatalog.Load(configuration));
        }

        [Fact]
        public void Load_EntryWithOnlyUpstreamOrigin_UsesDefaults()
        {
            var configuration = GatewayTestConfig.ForServices(("grant", "http://localhost:5103"));

            var service = Assert.Single(GatewayServiceCatalog.Load(configuration));

            Assert.Equal("grant", service.Name);
            Assert.Equal("grant", service.Label);
            Assert.Equal("/grant", service.PathPrefix);
            Assert.Equal("http://localhost:5103", service.UpstreamOrigin);
            Assert.False(service.DangerousAcceptAnyServerCertificate);
        }

        [Fact]
        public void Load_EntryWithAllValues_BindsEveryValue()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:external-api:Enabled"] = "true",
                ["Gateway:Services:external-api:Label"] = "  External API  ",
                ["Gateway:Services:external-api:PathPrefix"] = "ext/",
                ["Gateway:Services:external-api:UpstreamOrigin"] = "https://localhost:5107",
                ["Gateway:Services:external-api:DangerousAcceptAnyServerCertificate"] = "true"
            });

            var service = Assert.Single(GatewayServiceCatalog.Load(configuration));

            Assert.Equal("external-api", service.Name);
            Assert.Equal("External API", service.Label);
            Assert.Equal("/ext", service.PathPrefix);
            Assert.Equal("https://localhost:5107", service.UpstreamOrigin);
            Assert.True(service.DangerousAcceptAnyServerCertificate);
        }

        [Fact]
        public void Load_EnabledFalse_SkipsTheEntryEvenWithoutUpstreamOrigin()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:auth:Enabled"] = "false",
                ["Gateway:Services:grant:UpstreamOrigin"] = "http://localhost:5103"
            });

            var service = Assert.Single(GatewayServiceCatalog.Load(configuration));

            Assert.Equal("grant", service.Name);
        }

        [Fact]
        public void Load_EnabledAbsent_TreatsTheEntryAsEnabled()
        {
            var configuration = GatewayTestConfig.ForServices(("auth", "http://localhost:5101"));

            Assert.Single(GatewayServiceCatalog.Load(configuration));
        }

        [Fact]
        public void Load_UppercaseKey_LowercasesTheName()
        {
            var configuration = GatewayTestConfig.ForServices(("Audit-Report", "http://localhost:5109"));

            var service = Assert.Single(GatewayServiceCatalog.Load(configuration));

            Assert.Equal("audit-report", service.Name);
            Assert.Equal("/audit-report", service.PathPrefix);
        }

        [Fact]
        public void Load_UpstreamOriginWithTrailingSlashAndSpaces_IsTrimmed()
        {
            var configuration = GatewayTestConfig.ForServices(("grant", "  http://localhost:5103/  "));

            var service = Assert.Single(GatewayServiceCatalog.Load(configuration));

            Assert.Equal("http://localhost:5103", service.UpstreamOrigin);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Load_BlankLabel_FallsBackToTheName(string label)
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:grant:Label"] = label,
                ["Gateway:Services:grant:UpstreamOrigin"] = "http://localhost:5103"
            });

            var service = Assert.Single(GatewayServiceCatalog.Load(configuration));

            Assert.Equal("grant", service.Label);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Load_MissingUpstreamOrigin_ThrowsWithTheServiceKey(string? origin)
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:Grant:UpstreamOrigin"] = origin,
                ["Gateway:Services:Grant:Label"] = "Grant"
            });

            var exception = Assert.Throws<InvalidOperationException>(() => GatewayServiceCatalog.Load(configuration));

            Assert.Equal(GatewayMessages.ServiceMissingUpstreamOrigin.Replace("{0}", "grant", StringComparison.Ordinal), exception.Message);
            Assert.Contains("'grant'", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Load_SeveralEntries_ReturnsThemSortedByKey()
        {
            var configuration = GatewayTestConfig.ForServices(
                ("user", "http://localhost:5102"),
                ("auth", "http://localhost:5101"),
                ("grant", "http://localhost:5103"));

            var services = GatewayServiceCatalog.Load(configuration);

            Assert.Equal(["auth", "grant", "user"], services.Select(service => service.Name));
        }

        [Fact]
        public void Load_NoUploadRoutes_GivesAnEmptyList()
        {
            var configuration = GatewayTestConfig.ForServices(("grant", "http://localhost:5103"));

            Assert.Empty(Assert.Single(GatewayServiceCatalog.Load(configuration)).UploadRoutes);
        }

        [Fact]
        public void Load_UploadRoutes_BindsEveryPathAndLimitWithALeadingSlash()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:job-portal:UpstreamOrigin"] = "http://localhost:5090",
                ["Gateway:Services:job-portal:UploadRoutes:0:Path"] = "/api/v1/Application/Apply",
                ["Gateway:Services:job-portal:UploadRoutes:0:MaxRequestBodySize"] = "52428800",
                ["Gateway:Services:job-portal:UploadRoutes:1:Path"] = "  api/v1/Resume/Upload/  ",
                ["Gateway:Services:job-portal:UploadRoutes:1:MaxRequestBodySize"] = "6291456"
            });

            var service = Assert.Single(GatewayServiceCatalog.Load(configuration));

            Assert.Equal([new GatewayUploadRoute("/api/v1/Application/Apply", 52_428_800), new GatewayUploadRoute("/api/v1/Resume/Upload", 6_291_456)], service.UploadRoutes);
        }

        [Theory]
        [InlineData(null, "52428800")]
        [InlineData("   ", "52428800")]
        [InlineData("/api/v1/Application/Apply", null)]
        [InlineData("/api/v1/Application/Apply", "0")]
        [InlineData("/api/v1/Application/Apply", "-1")]
        public void Load_UploadRouteWithoutPathOrPositiveLimit_ThrowsWithTheServiceKey(string? path, string? limit)
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:job-portal:UpstreamOrigin"] = "http://localhost:5090",
                ["Gateway:Services:job-portal:UploadRoutes:0:Path"] = path,
                ["Gateway:Services:job-portal:UploadRoutes:0:MaxRequestBodySize"] = limit,
                ["Gateway:Services:job-portal:UploadRoutes:0:Note"] = "keeps the entry present when both values are null"
            });

            var exception = Assert.Throws<InvalidOperationException>(() => GatewayServiceCatalog.Load(configuration));

            Assert.Equal(GatewayMessages.UploadRouteInvalid.Replace("{0}", "job-portal", StringComparison.Ordinal), exception.Message);
        }

        #endregion Load

        #region BuildProxy

        [Fact]
        public void BuildProxy_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => GatewayServiceCatalog.BuildProxy(null!));
        }

        [Fact]
        public void BuildProxy_NoServices_ThrowsWithTheNoEnabledServicesMessage()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => GatewayServiceCatalog.BuildProxy([]));

            Assert.Equal(GatewayMessages.NoEnabledServices, exception.Message);
        }

        [Fact]
        public void BuildProxy_OneService_BuildsACatchAllRouteThatStripsThePrefix()
        {
            var service = new GatewayServiceDefinition("grant", "Grant", "/grant", "http://localhost:5103", false, []);

            (var routes, _) = GatewayServiceCatalog.BuildProxy([service]);

            var route = Assert.Single(routes);
            Assert.Equal("grant-route", route.RouteId);
            Assert.Equal("grant-cluster", route.ClusterId);
            Assert.Equal("/grant/{**catch-all}", route.Match.Path);
            var transform = Assert.Single(route.Transforms!);
            var entry = Assert.Single(transform);
            Assert.Equal("PathRemovePrefix", entry.Key);
            Assert.Equal("/grant", entry.Value);
        }

        [Fact]
        public void BuildProxy_OneService_BuildsAClusterWithTheUpstreamOriginAsItsOnlyDestination()
        {
            var service = new GatewayServiceDefinition("grant", "Grant", "/grant", "http://localhost:5103", false, []);

            (_, var clusters) = GatewayServiceCatalog.BuildProxy([service]);

            var cluster = Assert.Single(clusters);
            Assert.Equal("grant-cluster", cluster.ClusterId);
            var destination = Assert.Single(cluster.Destinations!);
            Assert.Equal("grant-api", destination.Key);
            Assert.Equal("http://localhost:5103", destination.Value.Address);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void BuildProxy_CertificateFlag_IsCarriedToTheClusterHttpClient(bool acceptAny)
        {
            var service = new GatewayServiceDefinition("grant", "Grant", "/grant", "https://localhost:5103", acceptAny, []);

            (_, var clusters) = GatewayServiceCatalog.BuildProxy([service]);

            Assert.Equal(acceptAny, Assert.Single(clusters).HttpClient!.DangerousAcceptAnyServerCertificate);
        }

        [Fact]
        public void BuildProxy_SeveralServices_BuildsOneRouteAndOneClusterEachInOrder()
        {
            GatewayServiceDefinition[] services =
            [
                new("auth", "Auth", "/auth", "http://localhost:5101", false, []),
                new("external-api", "External API", "/external-api", "http://localhost:5107", false, [])
            ];

            (var routes, var clusters) = GatewayServiceCatalog.BuildProxy(services);

            Assert.Equal(["auth-route", "external-api-route"], routes.Select(route => route.RouteId));
            Assert.Equal(["auth-cluster", "external-api-cluster"], clusters.Select(cluster => cluster.ClusterId));
            Assert.Equal("/external-api/{**catch-all}", routes[1].Match.Path);
            Assert.Equal(routes.Select(route => route.ClusterId), clusters.Select(cluster => cluster.ClusterId));
        }

        [Fact]
        public void BuildProxy_ServicesLoadedFromConfiguration_RouteEveryPrefixToItsOwnOrigin()
        {
            var configuration = GatewayTestConfig.ForServices(
                ("auth", "http://localhost:5101"),
                ("audit-report", "http://localhost:5109"));

            (var routes, var clusters) = GatewayServiceCatalog.BuildProxy(GatewayServiceCatalog.Load(configuration));

            Assert.Equal(["/audit-report/{**catch-all}", "/auth/{**catch-all}"], routes.Select(route => route.Match.Path));
            Assert.Equal(["http://localhost:5109", "http://localhost:5101"], clusters.Select(cluster => cluster.Destinations!.Single().Value.Address));
        }

        [Fact]
        public void BuildProxy_NoUploadRoutes_BuildsOnlyTheCatchAllRoute()
        {
            var service = new GatewayServiceDefinition("grant", "Grant", "/grant", "http://localhost:5103", false, []);

            (var routes, _) = GatewayServiceCatalog.BuildProxy([service]);

            var route = Assert.Single(routes);
            Assert.Null(route.Order);
            Assert.Null(route.Metadata);
        }

        [Fact]
        public void BuildProxy_UploadRoute_AddsAnExactPathRouteOnTheSameClusterWithItsLimitInTheMetadata()
        {
            var service = new GatewayServiceDefinition("job-portal", "Job Portal", "/job-portal", "http://localhost:5090", false, [new GatewayUploadRoute("/api/v1/Application/Apply", 52_428_800)]);

            (var routes, var clusters) = GatewayServiceCatalog.BuildProxy([service]);

            Assert.Equal(2, routes.Count);
            Assert.Single(clusters);
            var catchAll = routes[0];
            var upload = routes[1];
            Assert.Equal("job-portal-route", catchAll.RouteId);
            Assert.Equal("job-portal-upload-route-1", upload.RouteId);
            Assert.Equal("job-portal-cluster", upload.ClusterId);
            Assert.Equal("/job-portal/api/v1/Application/Apply", upload.Match.Path);
            Assert.Equal(GatewayUploadLimits.RouteOrder, upload.Order);
            Assert.True(upload.Order < (catchAll.Order ?? 0));
            var entry = Assert.Single(Assert.Single(upload.Transforms!));
            Assert.Equal("PathRemovePrefix", entry.Key);
            Assert.Equal("/job-portal", entry.Value);
            var metadata = Assert.Single(upload.Metadata!);
            Assert.Equal(GatewayUploadLimits.MaxRequestBodySizeKey, metadata.Key);
            Assert.Equal("52428800", metadata.Value);
        }

        #endregion BuildProxy
    }
}
