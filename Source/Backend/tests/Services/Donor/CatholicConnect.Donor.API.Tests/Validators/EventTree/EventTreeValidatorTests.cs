namespace CatholicConnect.Donor.API.Tests.Validators.EventTree
{
    /// <summary>
    /// Tests of the tree validator: a tree read needs a positive event.
    /// </summary>
    public class EventTreeValidatorTests
    {
        /// <summary>A tree read needs a positive event, refused with the catalogue text.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(27, true)]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        public void Key_Event_IsRequired(int eventId, bool valid)
        {
            var result = new EventTreeKeyDTOValidator().Validate(new EventTreeKeyDTO { EventId = eventId });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.EventSelectRequired, Assert.Single(result.Errors).ErrorMessage);
            }
        }
    }
}
