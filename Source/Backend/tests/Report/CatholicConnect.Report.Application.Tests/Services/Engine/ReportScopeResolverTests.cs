namespace CatholicConnect.Report.Application.Tests.Services.Engine
{
    /// <summary>
    /// Tests for <see cref="ReportScopeResolver"/>: each scope reads its own claim, and a parish-level token never resolves a Diocese scope.
    /// </summary>
    public sealed class ReportScopeResolverTests
    {
        [Theory]
        [InlineData(ReportScope.Parish, 15)]
        [InlineData(ReportScope.Organization, 1047)]
        [InlineData((ReportScope)99, 0)]
        public void GetScopeId_TokenWithTheClaim_ReturnsTheClaimOfTheScope(ReportScope scope, int expected)
        {
            Assert.Equal(expected, ReportScopeResolver.GetScopeId(scope, TestUsers.SignedIn(4, 15, 1047)));
        }

        [Fact]
        public void GetScopeId_DioceseTokenWithoutParish_ReturnsTheDiocese()
        {
            Assert.Equal(4, ReportScopeResolver.GetScopeId(ReportScope.Diocese, TestUsers.SignedIn(4, 0, 0)));
        }

        [Fact]
        public void GetScopeId_ParishTokenAsksForDiocese_ReturnsZero()
        {
            Assert.Equal(0, ReportScopeResolver.GetScopeId(ReportScope.Diocese, TestUsers.SignedIn(4, 15, 0)));
        }

        [Fact]
        public void GetScopeId_ClaimAbsent_ReturnsZero()
        {
            Assert.Equal(0, ReportScopeResolver.GetScopeId(ReportScope.Parish, TestUsers.SignedIn(4, 0, 0)));
        }
    }
}
