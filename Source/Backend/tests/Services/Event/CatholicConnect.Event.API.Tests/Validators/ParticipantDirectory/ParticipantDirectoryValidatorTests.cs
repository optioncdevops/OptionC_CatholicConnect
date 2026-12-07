namespace CatholicConnect.Event.API.Tests.Validators.ParticipantDirectory
{
    /// <summary>
    /// Tests for <see cref="ParticipantDirectoryQueryDTOValidator"/>: the shared paging, search and sort rules.
    /// </summary>
    public class ParticipantDirectoryValidatorTests
    {
        [Fact]
        public void Query_DefaultPaging_IsValid()
        {
            Assert.True(new ParticipantDirectoryQueryDTOValidator().Validate(new ParticipantDirectoryQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageZero_IsNotValid()
        {
            Assert.False(new ParticipantDirectoryQueryDTOValidator().Validate(new ParticipantDirectoryQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
