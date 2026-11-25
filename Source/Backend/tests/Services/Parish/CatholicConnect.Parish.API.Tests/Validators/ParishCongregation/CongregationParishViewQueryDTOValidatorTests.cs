namespace CatholicConnect.Parish.API.Tests.Validators.ParishCongregation
{
    /// <summary>
    /// Tests for <see cref="CongregationParishViewQueryDTOValidator"/>: the shared paging rules and the type filter (1 Men, 2 Women) of the two lists of the Religious
    /// Congregations page.
    /// </summary>
    public class CongregationParishViewQueryDTOValidatorTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData((byte)1)]
        [InlineData((byte)2)]
        public void Query_KnownOrNoType_IsValid(byte? type)
        {
            Assert.True(new CongregationParishViewQueryDTOValidator().Validate(new CongregationParishViewQueryDTO { CongregationType = type }).IsValid);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)3)]
        public void Query_UnknownType_IsRefusedWithItsMessage(byte type)
        {
            var error = Assert.Single(new CongregationParishViewQueryDTOValidator().Validate(new CongregationParishViewQueryDTO { CongregationType = type }).Errors);

            Assert.Equal(DPCommonMessages.CongregationTypeInvalid, error.ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new CongregationParishViewQueryDTOValidator().Validate(new CongregationParishViewQueryDTO { PageSize = 1_000 }).IsValid);
        }
    }
}
