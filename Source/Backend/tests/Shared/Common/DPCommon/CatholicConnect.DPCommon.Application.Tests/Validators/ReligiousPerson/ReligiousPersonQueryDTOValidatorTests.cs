namespace CatholicConnect.DPCommon.Application.Tests.Validators.ReligiousPerson
{
    /// <summary>
    /// Tests for <see cref="ReligiousPersonQueryDTOValidator"/>: the shared paging rules of the religious people lists (the form validators are tested in
    /// DPCommon.Application.Tests).
    /// </summary>
    public class ReligiousPersonQueryDTOValidatorTests
    {
        [Fact]
        public void Query_Defaults_IsValid()
        {
            Assert.True(new ReligiousPersonQueryDTOValidator().Validate(new ReligiousPersonQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new ReligiousPersonQueryDTOValidator().Validate(new ReligiousPersonQueryDTO { PageSize = 1_000 }).IsValid);
        }

        [Fact]
        public void Query_PageNumberBelowOne_IsRefused()
        {
            Assert.False(new ReligiousPersonQueryDTOValidator().Validate(new ReligiousPersonQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
