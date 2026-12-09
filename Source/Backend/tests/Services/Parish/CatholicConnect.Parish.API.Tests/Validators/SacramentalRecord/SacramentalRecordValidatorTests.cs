namespace CatholicConnect.Parish.API.Tests.Validators.SacramentalRecord
{
    /// <summary>
    /// Tests for <see cref="SacramentalRecordQueryDTOValidator"/>: no filter and a positive member pass; zero and a negative member give the catalog message.
    /// </summary>
    public class SacramentalRecordValidatorTests
    {
        private static string[] Messages(SacramentalRecordQueryDTO input)
        {
            return [.. new SacramentalRecordQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_NoFilter_IsValid()
        {
            Assert.Empty(Messages(new SacramentalRecordQueryDTO()));
        }

        [Fact]
        public void Query_PositiveMember_IsValid()
        {
            Assert.Empty(Messages(new SacramentalRecordQueryDTO { MemberId = 4 }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Query_MemberNotPositive_FailsWithMemberInvalid(int memberId)
        {
            Assert.Equal([ParishMessages.MemberInvalid], Messages(new SacramentalRecordQueryDTO { MemberId = memberId }));
        }
    }
}
