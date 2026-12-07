namespace CatholicConnect.DPCommon.Application.Tests.Services.InstitutionReport
{
    /// <summary>
    /// Tests for InstitutionReportRepository.Scope (Institutions phase IN4): the caller's scope of every call comes from the token (UserContextData), never from the query; an
    /// empty value of the token passes as NULL, so the procedure picks the portal (diocese, parish with its missions, congregation) from the token alone.
    /// </summary>
    public class InstitutionReportRepositoryScopeTests
    {
        [Fact]
        public void Scope_ParishUser_PassesTheTokensDioceseAndParishAndNoCongregation()
        {
            var repository = new InstitutionReportRepository(null!, new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12 });

            var parameters = repository.Scope(CatholicConnect.Unified.Enums.DefaultNumber.One);

            Assert.Equal(1, parameters.Get<int>("ActionId"));
            Assert.Equal(1, parameters.Get<int?>("DioceseId"));
            Assert.Equal(12, parameters.Get<int?>("ParishId"));
            Assert.Null(parameters.Get<int?>("CongregationId"));
            Assert.Null(parameters.Get<int?>("ProvinceId"));
            Assert.Null(parameters.Get<int?>("HouseId"));
        }

        [Fact]
        public void Scope_CongregationUser_PassesTheTokensCongregationProvinceAndHouse()
        {
            var repository = new InstitutionReportRepository(null!, new UserContextData { UserId = 41, CongregationId = 9, ProvinceId = 5, HouseId = 17 });

            var parameters = repository.Scope(CatholicConnect.Unified.Enums.DefaultNumber.Two);

            Assert.Equal(2, parameters.Get<int>("ActionId"));
            Assert.Null(parameters.Get<int?>("DioceseId"));
            Assert.Null(parameters.Get<int?>("ParishId"));
            Assert.Equal(9, parameters.Get<int?>("CongregationId"));
            Assert.Equal(5, parameters.Get<int?>("ProvinceId"));
            Assert.Equal(17, parameters.Get<int?>("HouseId"));
        }
    }
}
