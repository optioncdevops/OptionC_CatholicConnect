namespace CatholicConnect.Donor.API.Tests.Validators.EventDonor
{
    /// <summary>
    /// Tests of the donor event validators: the cards' paging and shown status (1 to 3, Suspended never), the event of a details read and the
    /// event and image of an image read.
    /// </summary>
    public class EventDonorValidatorTests
    {
        /// <summary>The cards take no status or a status of 1 to 3; 0 and 4 are refused with the catalogue text.</summary>
        /// <param name="status">The status.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(null, true)]
        [InlineData(1, true)]
        [InlineData(3, true)]
        [InlineData(0, false)]
        [InlineData(4, false)]
        public void Query_Status_IsChecked(int? status, bool valid)
        {
            var result = new EventDonorQueryDTOValidator().Validate(new EventDonorQueryDTO { StatusId = status });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.StatusInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>The cards keep the paging rules (page 0 is refused).</summary>
        [Fact]
        public void Query_Paging_IsChecked()
        {
            Assert.False(new EventDonorQueryDTOValidator().Validate(new EventDonorQueryDTO { PageNumber = 0 }).IsValid);
        }

        /// <summary>A details read needs a positive event.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(27, true)]
        [InlineData(0, false)]
        [InlineData(-3, false)]
        public void Key_Event_IsRequired(int eventId, bool valid)
        {
            var result = new EventDonorKeyDTOValidator().Validate(new EventDonorKeyDTO { EventId = eventId });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.EventSelectRequired, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>An image read needs a positive event and image, each with its own message.</summary>
        [Fact]
        public void Image_EventAndImage_AreRequired()
        {
            var validator = new EventDonorImageDTOValidator();

            Assert.True(validator.Validate(new EventDonorImageDTO { EventId = 27, ImageId = 4 }).IsValid);
            Assert.Equal(DonorMessages.EventSelectRequired, Assert.Single(validator.Validate(new EventDonorImageDTO { EventId = 0, ImageId = 4 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventImageSelectRequired, Assert.Single(validator.Validate(new EventDonorImageDTO { EventId = 27, ImageId = 0 }).Errors).ErrorMessage);
        }
    }
}
