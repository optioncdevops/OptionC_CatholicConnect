namespace CatholicConnect.Diocese.API.Tests.Legacy
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseReader"/>: the school group list is asked from the legacy list route with the diocese's legacy token and
    /// linked scope, one group or many are read, no group gives an empty list and a legacy failure gives null.
    /// </summary>
    public class LegacyDioceseReaderTests
    {
        private static readonly LegacyForwardResult _target = new() { Endpoint = LegacyDioceseWriteEndpoints.InsertSchoolGroup, Link = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = 900 } };

        private static (LegacyDioceseReader Reader, FakeLegacyHttpHandler Handler, FakeHttpClientFactory Factory) Reader(HttpStatusCode status, string body)
        {
            var options = Options.Create(LegacyTestSettings.Create());
            var handler = new FakeLegacyHttpHandler(status, body);
            var factory = new FakeHttpClientFactory(handler);
            return (new LegacyDioceseReader(factory, new LegacyDioceseTokenGenerator(options), options), handler, factory);
        }

        [Fact]
        public async Task GetSchoolGroupsAsync_ManyGroups_AreRead()
        {
            var (reader, handler, factory) = Reader(HttpStatusCode.OK, "{\"statusCode\":200,\"resultData\":{\"SchoolGroups\":{\"SchoolGroup\":[{\"Name\":\"North\",\"ID\":\"12\",\"SchoolCount\":\"9\"},{\"Name\":\"South\",\"ID\":\"13\"}]}}}");

            var groups = await reader.GetSchoolGroupsAsync(_target, CancellationToken.None);

            Assert.NotNull(groups);
            Assert.Equal([12, 13], groups.Select(group => group.Id));
            Assert.Equal(["North", "South"], groups.Select(group => group.Name));
            Assert.Equal(LegacyDioceseReader.HttpClientName, factory.LastName);
            var request = handler.LastRequest!;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/api/v1/SchoolGroup/GetSchoolGroupListPage", request.RequestUri!.AbsolutePath);
            Assert.Equal("?dioceseId=6&siteLoginId=900", request.RequestUri.Query);
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.False(string.IsNullOrEmpty(request.Headers.Authorization.Parameter));
        }

        [Fact]
        public async Task GetSchoolGroupsAsync_OneGroup_IsRead()
        {
            var (reader, _, _) = Reader(HttpStatusCode.OK, "{\"resultData\":{\"SchoolGroups\":{\"SchoolGroup\":{\"Name\":\"North\",\"ID\":\"12\"}}}}");

            var groups = await reader.GetSchoolGroupsAsync(_target, CancellationToken.None);

            var group = Assert.Single(groups!);
            Assert.Equal(12, group.Id);
            Assert.Equal("North", group.Name);
        }

        [Theory]
        [InlineData("{\"resultData\":null}")]
        [InlineData("{\"resultData\":[]}")]
        [InlineData("{\"ResultData\":{}}")]
        public async Task GetSchoolGroupsAsync_NoGroup_IsAnEmptyList(string body)
        {
            var (reader, _, _) = Reader(HttpStatusCode.OK, body);

            Assert.Empty((await reader.GetSchoolGroupsAsync(_target, CancellationToken.None))!);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.InternalServerError)]
        public async Task GetSchoolGroupsAsync_LegacyFailure_IsNull(HttpStatusCode status)
        {
            var (reader, _, _) = Reader(status, "{}");

            Assert.Null(await reader.GetSchoolGroupsAsync(_target, CancellationToken.None));
        }
    }
}
