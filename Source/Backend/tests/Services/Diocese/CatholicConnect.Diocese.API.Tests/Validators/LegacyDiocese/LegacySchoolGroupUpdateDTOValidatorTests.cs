namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacySchoolGroupUpdateDTOValidator"/>: the save rules apply and the group id must be above zero.
    /// </summary>
    public class LegacySchoolGroupUpdateDTOValidatorTests
    {
        private static string[] Messages(LegacySchoolGroupUpdateDTO input)
        {
            return [.. new LegacySchoolGroupUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(new LegacySchoolGroupUpdateDTO { SchoolGroupId = 12, Name = "North Deanery", Schools = ["11"], Members = [] }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void NoGroupId_IsRequired(int id)
        {
            Assert.Equal([LegacyDioceseMessages.SchoolGroupIdRequired], Messages(new LegacySchoolGroupUpdateDTO { SchoolGroupId = id, Name = "North Deanery", Schools = ["11"] }));
        }

        [Fact]
        public void SaveRules_AreIncluded()
        {
            Assert.Equal([LegacyDioceseMessages.SchoolGroupNameRequired, LegacyDioceseMessages.SchoolGroupSchoolsRequired], Messages(new LegacySchoolGroupUpdateDTO { SchoolGroupId = 12 }));
        }
    }
}
