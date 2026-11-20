namespace CatholicConnect.Diocese.API.Tests.Validators.Ministry
{
    /// <summary>
    /// Tests for <see cref="MinistryOverviewQueryDTOValidator"/>: no kind or one of the four kinds passes, any other kind is refused, the shared
    /// paging rules apply.
    /// </summary>
    public class MinistryOverviewValidatorTests
    {
        private static string[] Messages(MinistryOverviewQueryDTO query)
        {
            return [.. new MinistryOverviewQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(null)]
        [InlineData((byte)1)]
        [InlineData((byte)2)]
        [InlineData((byte)3)]
        [InlineData((byte)4)]
        public void Kind_NoneOrOneOfTheFour_Passes(byte? kind)
        {
            Assert.Empty(Messages(new MinistryOverviewQueryDTO { Kind = kind }));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)5)]
        public void Kind_Other_IsRefused(byte kind)
        {
            Assert.Equal([DioceseMessages.MinistryKindInvalid], Messages(new MinistryOverviewQueryDTO { Kind = kind }));
        }

        [Fact]
        public void Paging_OutOfRange_IsRefused()
        {
            Assert.NotEmpty(Messages(new MinistryOverviewQueryDTO { PageNumber = 0 }));
        }
    }
}
