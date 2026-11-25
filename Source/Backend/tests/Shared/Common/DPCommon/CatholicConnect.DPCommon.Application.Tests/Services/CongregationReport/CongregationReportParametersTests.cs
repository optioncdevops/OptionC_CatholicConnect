namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationReport
{
    /// <summary>
    /// Tests for CongregationReportParameters (the repository's parameter builder, Religious Congregations RC9): the scope always comes from the token. A Diocese call passes the
    /// token's diocese and no congregation scope; a portal call passes the token's congregation, province and house and no diocese and no type; the query values pass as given.
    /// </summary>
    public class CongregationReportParametersTests
    {
        [Fact]
        public void ForDiocese_PassesTheTokensDioceseAndTheFiltersButNoCongregationScope()
        {
            var query = new CongregationSummaryQueryDTO { CongregationType = 2, PresenceId = 6, PageNumber = 3, PageSize = 20, Search = "St", SortBy = "members", SortDescending = true };
            var user = new UserContextData { UserId = 7, DioceseId = 12, CongregationId = 99 };

            var parameters = CongregationReportParameters.ForDiocese(query, (int)CatholicConnect.Unified.Enums.DefaultNumber.One, user);

            string[] names = [.. parameters.ParameterNames];
            Assert.Equal(1, parameters.Get<int>("ActionId"));
            Assert.Equal(12, parameters.Get<int>("DioceseId"));
            Assert.Equal((byte)2, parameters.Get<byte?>("CongregationType"));
            Assert.Equal(6, parameters.Get<int?>("PresenceId"));
            Assert.Equal(3, parameters.Get<int>("PageNumber"));
            Assert.Equal("members", parameters.Get<string>("SortBy"));
            Assert.DoesNotContain("CongregationId", names);
            Assert.DoesNotContain("ProvinceId", names);
            Assert.DoesNotContain("HouseId", names);
        }

        [Fact]
        public void ForPortal_PassesTheTokensScopeButNoDioceseAndNoType()
        {
            var query = new CongregationAwayQueryDTO { PresenceId = 4 };
            var user = new UserContextData { UserId = 41, CongregationId = 9, ProvinceId = 5, HouseId = 17, DioceseId = 12 };

            var parameters = CongregationReportParameters.ForPortal(query, (int)CatholicConnect.Unified.Enums.DefaultNumber.Two, user);

            string[] names = [.. parameters.ParameterNames];
            Assert.Equal(2, parameters.Get<int>("ActionId"));
            Assert.Equal(9, parameters.Get<int>("CongregationId"));
            Assert.Equal(5, parameters.Get<int?>("ProvinceId"));
            Assert.Equal(17, parameters.Get<int?>("HouseId"));
            Assert.Equal(4, parameters.Get<int?>("PresenceId"));
            Assert.DoesNotContain("DioceseId", names);
            Assert.DoesNotContain("CongregationType", names);
        }

        [Fact]
        public void ForPortal_ProvincialOfTheWholeCongregation_PassesNullProvinceAndHouse()
        {
            var parameters = CongregationReportParameters.ForPortal(new CongregationSummaryQueryDTO(), (int)CatholicConnect.Unified.Enums.DefaultNumber.One, new UserContextData { UserId = 40, CongregationId = 9 });

            Assert.Null(parameters.Get<int?>("ProvinceId"));
            Assert.Null(parameters.Get<int?>("HouseId"));
        }

        [Fact]
        public void Builders_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => CongregationReportParameters.ForDiocese(null!, 1, new UserContextData()));
            Assert.Throws<ArgumentNullException>(() => CongregationReportParameters.ForPortal(new CongregationSummaryQueryDTO(), 1, null!));
        }
    }
}
