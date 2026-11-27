namespace CatholicConnect.Diocese.Application.Tests.Constants
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseEndpoints"/>: the allow-list holds the 91 endpoints in 13 legacy controllers (decisions O2, O8, O11, O13, O14) and nothing
    /// the new portal owns or the owner dropped.
    /// </summary>
    public class LegacyDioceseEndpointsTests
    {
        [Fact]
        public void All_Holds91EndpointsIn13Controllers()
        {
            Assert.Equal(91, LegacyDioceseEndpoints.All.Count);
            Assert.Equal(13, LegacyDioceseEndpoints.All.Keys.Select(key => key.Split('/')[0]).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }

        [Theory]
        [InlineData("Auth/")]
        [InlineData("Menu/")]
        [InlineData("HeaderNotification/")]
        [InlineData("Profile/")]
        [InlineData("UserRight/")]
        [InlineData("Personnel/")]
        [InlineData("DioceseStaffDirectory/")]
        [InlineData("DioceseProfile/")]
        [InlineData("Parish/")]
        [InlineData("ParishClergy/")]
        [InlineData("ReligiousEd")]
        public void All_HasNoEndpointOfAControllerTheNewPortalOwnsOrTheOwnerDropped(string prefix)
        {
            Assert.DoesNotContain(LegacyDioceseEndpoints.All.Keys, key => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void All_HasNoReligiousEdReportAndNoSaintOfTheDay()
        {
            Assert.DoesNotContain(LegacyDioceseEndpoints.All.Keys, key => key.Contains("ReligiousEd", StringComparison.OrdinalIgnoreCase));
            Assert.False(LegacyDioceseEndpoints.All.ContainsKey("Dashboard/Saint"));
            Assert.True(LegacyDioceseEndpoints.All.ContainsKey("Dashboard/GetDetails"));
        }

        [Fact]
        public void All_UsesOnlyTheNewSchoolFeaturesAndTheDashboard()
        {
            DioceseFeature[] expected = [DioceseFeature.Dashboard, DioceseFeature.DioceseDirectory, DioceseFeature.CatholicSchools, DioceseFeature.CatholicSchoolDirectory, DioceseFeature.StudentSearch, DioceseFeature.Notification, DioceseFeature.DataRequest, DioceseFeature.SchoolGroups, DioceseFeature.FileLibrary, DioceseFeature.Training, DioceseFeature.Support, DioceseFeature.SchoolReports];

            Assert.Equal(expected.Order(), LegacyDioceseEndpoints.All.Values.Select(endpoint => endpoint.Feature).Distinct().Order());
        }

        [Fact]
        public void All_Has67ReadsAnd24Changes()
        {
            Assert.Equal(67, LegacyDioceseEndpoints.All.Values.Count(endpoint => endpoint.Method == HttpMethod.Get));
            Assert.Equal(24, LegacyDioceseEndpoints.All.Values.Count(endpoint => endpoint.Method != HttpMethod.Get));
        }
    }
}
