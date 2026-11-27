namespace CatholicConnect.Donor.API.Tests.Validators.EventShare
{
    /// <summary>
    /// Tests of the event share validators: the event of every share; the channel 1 or 2 of a social link; 1 to 10 distinct valid addresses and
    /// content of 1 to 100 characters of an e-mail share (the legacy checked addresses only in the browser); 1 to 50 distinct groups and a
    /// description of at most 500 characters of a group share; a token not empty and at most 64 characters, refused with the generic link text.
    /// </summary>
    public class EventShareValidatorTests
    {
        /// <summary>A valid e-mail share of the given addresses.</summary>
        /// <param name="emails">The addresses.</param>
        /// <returns>The share.</returns>
        private static ShareEmailDTO Email(params string[] emails)
        {
            return new ShareEmailDTO { EventId = 27, Emails = [.. emails], Content = "Join us at the retreat" };
        }

        /// <summary>The only error message of an e-mail share.</summary>
        /// <param name="input">The share.</param>
        /// <returns>The message.</returns>
        private static string Error(ShareEmailDTO input)
        {
            return Assert.Single(new ShareEmailDTOValidator().Validate(input).Errors).ErrorMessage;
        }

        /// <summary>The group picker needs a positive event.</summary>
        [Fact]
        public void Key_Event_IsRequired()
        {
            Assert.True(new EventShareKeyDTOValidator().Validate(new EventShareKeyDTO { EventId = 27 }).IsValid);
            Assert.Equal(DonorMessages.EventSelectRequired, Assert.Single(new EventShareKeyDTOValidator().Validate(new EventShareKeyDTO()).Errors).ErrorMessage);
        }

        /// <summary>A social link takes channel 1 or 2 only; e-mail (3), group (4) and 0 are refused.</summary>
        /// <param name="channel">The channel.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(1, true)]
        [InlineData(2, true)]
        [InlineData(0, false)]
        [InlineData(3, false)]
        [InlineData(4, false)]
        public void Link_Channel_IsChecked(int channel, bool valid)
        {
            var result = new ShareLinkDTOValidator().Validate(new ShareLinkDTO { EventId = 27, Channel = channel });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.ShareChannelInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>An e-mail share of one to 10 distinct valid addresses is valid.</summary>
        [Fact]
        public void Email_OneTo10Addresses_IsValid()
        {
            Assert.True(new ShareEmailDTOValidator().Validate(Email("a@e2e.catholicconnect.local")).IsValid);
            Assert.True(new ShareEmailDTOValidator().Validate(Email([.. Enumerable.Range(1, 10).Select(index => $"a{index}@e2e.catholicconnect.local")])).IsValid);
        }

        /// <summary>No address, 11 addresses, the same address twice (any case), an invalid or too long address are refused with their texts.</summary>
        [Fact]
        public void Email_AddressRefusals_HaveTheirMessages()
        {
            Assert.Equal(DonorMessages.ShareEmailsRange, Error(Email()));
            Assert.Equal(DonorMessages.ShareEmailsRange, Error(Email([.. Enumerable.Range(1, 11).Select(index => $"a{index}@e2e.catholicconnect.local")])));
            Assert.Equal(DonorMessages.ShareEmailsDuplicate, Error(Email("a@e2e.catholicconnect.local", "A@E2E.catholicconnect.local")));
            Assert.Equal(DonorMessages.EmailInvalid, Error(Email("not-an-address")));
            Assert.Equal(DonorMessages.EmailInvalid, Error(Email("a@e2e")));
            Assert.Equal(DonorMessages.EmailTooLong, Error(Email(new string('a', 40) + "@e2e.catholicconnect.local")));
        }

        /// <summary>The content is required and at most 100 characters; the event is required.</summary>
        [Fact]
        public void Email_ContentAndEvent_AreChecked()
        {
            var empty = Email("a@e2e.catholicconnect.local");
            empty.Content = string.Empty;
            var tooLong = Email("a@e2e.catholicconnect.local");
            tooLong.Content = new string('x', 101);
            var noEvent = Email("a@e2e.catholicconnect.local");
            noEvent.EventId = 0;

            Assert.Equal(DonorMessages.ShareContentRequired, Error(empty));
            Assert.Equal(DonorMessages.ShareContentTooLong, Error(tooLong));
            Assert.Equal(DonorMessages.EventSelectRequired, Error(noEvent));
        }

        /// <summary>A group share takes 1 to 50 distinct positive groups and a description of at most 500 characters.</summary>
        [Fact]
        public void Groups_AreChecked()
        {
            var validator = new ShareGroupsDTOValidator();

            Assert.True(validator.Validate(new ShareGroupsDTO { EventId = 27, GroupIds = [17, 18], Description = new string('d', 500) }).IsValid);
            Assert.Equal(DonorMessages.ShareGroupsRange, Assert.Single(validator.Validate(new ShareGroupsDTO { EventId = 27 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ShareGroupsRange, Assert.Single(validator.Validate(new ShareGroupsDTO { EventId = 27, GroupIds = [.. Enumerable.Range(1, 51)] }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ShareGroupsDuplicate, Assert.Single(validator.Validate(new ShareGroupsDTO { EventId = 27, GroupIds = [17, 17] }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ShareGroupsRange, Assert.Single(validator.Validate(new ShareGroupsDTO { EventId = 27, GroupIds = [0] }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ShareDescriptionTooLong, Assert.Single(validator.Validate(new ShareGroupsDTO { EventId = 27, GroupIds = [17], Description = new string('d', 501) }).Errors).ErrorMessage);
        }

        /// <summary>An empty or too long token is refused with the generic link text; a token of 43 characters is valid.</summary>
        /// <param name="length">The token length.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(43, true)]
        [InlineData(0, false)]
        [InlineData(65, false)]
        public void Token_IsChecked(int length, bool valid)
        {
            var result = new ShareTokenDTOValidator().Validate(new ShareTokenDTO { Token = new string('A', length) });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.ShareLinkInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>Shared Events keeps the paging rules and takes a positive group when given.</summary>
        [Fact]
        public void SharedEvents_Query_IsChecked()
        {
            var validator = new GroupSharedEventQueryDTOValidator();

            Assert.True(validator.Validate(new GroupSharedEventQueryDTO()).IsValid);
            Assert.True(validator.Validate(new GroupSharedEventQueryDTO { GroupId = 17 }).IsValid);
            Assert.False(validator.Validate(new GroupSharedEventQueryDTO { GroupId = 0 }).IsValid);
            Assert.False(validator.Validate(new GroupSharedEventQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
