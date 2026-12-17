namespace CatholicConnect.Parish.Application.Tests.Models
{
    /// <summary>
    /// Tests for the parish code of the Parish portal's results: a code the migration generated is left out, any other code is kept.
    /// </summary>
    public class ParishCodeResultTests
    {
        /// <summary>Every result that carries a parish code applies the same rule.</summary>
        /// <param name="stored">The stored code.</param>
        /// <param name="shown">The code the API returns.</param>
        [Theory]
        [InlineData("MIG-000123", "")]
        [InlineData("STM-01", "STM-01")]
        [InlineData("SMIG-01", "SMIG-01")]
        [InlineData("", "")]
        public void Code_OfAParish_LeavesOutAMigrationCode(string stored, string shown)
        {
            Assert.Equal(shown, new ParishProfileResult { Code = stored }.Code);
            Assert.Equal(shown, new MissionParishLinkResult { Code = stored }.Code);
            Assert.Equal(shown, new MissionParishBaseResult { Code = stored }.Code);
            Assert.Equal(shown, new ParishSettingResult { ParishCode = stored }.ParishCode);
        }
    }
}
