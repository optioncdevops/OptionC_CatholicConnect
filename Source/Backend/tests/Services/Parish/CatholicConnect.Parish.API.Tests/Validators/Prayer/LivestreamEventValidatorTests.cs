namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the livestream event validators: the title, the texts and addresses, the two times and the sort whitelist.
    /// </summary>
    public class LivestreamEventValidatorTests
    {
        /// <summary>Creates a valid event.</summary>
        /// <returns>The event.</returns>
        private static LivestreamEventDTO Valid()
        {
            return new LivestreamEventDTO { Title = "Sunday Mass", StartsAt = new DateTime(2026, 12, 13, 15, 30, 0), EndsAt = new DateTime(2026, 12, 13, 16, 30, 0) };
        }

        /// <summary>A complete event passes, with an identifier of zero or above.</summary>
        [Fact]
        public void ACompleteEvent_Passes()
        {
            var validator = new LivestreamEventDTOValidator();

            Assert.True(validator.Validate(Valid()).IsValid);
            var changed = Valid();
            changed.Id = 7;
            Assert.True(validator.Validate(changed).IsValid);
        }

        /// <summary>A negative identifier is refused with the not-found message.</summary>
        [Fact]
        public void ANegativeId_IsRefused()
        {
            var input = Valid();
            input.Id = -1;

            Assert.Equal([ParishMessages.LivestreamEventNotFound], new LivestreamEventDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The title is required and bounded.</summary>
        [Fact]
        public void Title_IsRequiredAndBounded()
        {
            var validator = new LivestreamEventDTOValidator();
            var empty = Valid();
            empty.Title = " ";
            var tooLong = Valid();
            tooLong.Title = new string('a', PrayerContentLimits.TitleMaxLength + 1);
            var atLimit = Valid();
            atLimit.Title = new string('a', PrayerContentLimits.TitleMaxLength);

            Assert.Equal([ParishMessages.ContentTitleRequired], validator.Validate(empty).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentTitleTooLong], validator.Validate(tooLong).Errors.Select(error => error.ErrorMessage));
            Assert.True(validator.Validate(atLimit).IsValid);
        }

        /// <summary>Each text and address is bounded by its column.</summary>
        [Fact]
        public void TextsAndAddresses_AreBoundedByTheirColumns()
        {
            var validator = new LivestreamEventDTOValidator();
            var input = Valid();
            input.Presider = new string('a', PrayerContentLimits.PresiderMaxLength + 1);
            input.WhenText = new string('a', PrayerContentLimits.WhenTextMaxLength + 1);
            input.Tag = new string('a', PrayerContentLimits.TagMaxLength + 1);
            input.StreamUrl = new string('a', PrayerContentLimits.UrlMaxLength + 1);
            input.ReplayUrl = new string('a', PrayerContentLimits.UrlMaxLength + 1);

            Assert.Equal([ParishMessages.ContentPresiderTooLong, ParishMessages.ContentWhenTextTooLong, ParishMessages.ContentTagTooLong, ParishMessages.ContentUrlTooLong, ParishMessages.ContentUrlTooLong],
                validator.Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>Both times are required and the end is after the start; an equal end is refused too.</summary>
        [Fact]
        public void Times_AreRequiredAndOrdered()
        {
            var validator = new LivestreamEventDTOValidator();
            var noStart = Valid();
            noStart.StartsAt = null;
            var noEnd = Valid();
            noEnd.EndsAt = null;
            var backwards = Valid();
            backwards.EndsAt = backwards.StartsAt!.Value.AddMinutes(-1);
            var equal = Valid();
            equal.EndsAt = equal.StartsAt;

            Assert.Equal([ParishMessages.LivestreamStartRequired], validator.Validate(noStart).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.LivestreamEndRequired], validator.Validate(noEnd).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.LivestreamEndNotAfterStart], validator.Validate(backwards).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.LivestreamEndNotAfterStart], validator.Validate(equal).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The stream and replay addresses must be http or https web addresses.</summary>
        [Fact]
        public void StreamAndReplayAddresses_AcceptWebAddressesOnly()
        {
            var validator = new LivestreamEventDTOValidator();
            var script = Valid();
            script.StreamUrl = "javascript:alert(1)";
            script.ReplayUrl = "data:text/html,x";
            var web = Valid();
            web.StreamUrl = "https://youtu.be/abc";
            web.ReplayUrl = "http://example.org/replay";

            Assert.Equal([ParishMessages.StreamLinkInvalid, ParishMessages.ReplayLinkInvalid], validator.Validate(script).Errors.Select(error => error.ErrorMessage));
            Assert.True(validator.Validate(web).IsValid);
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new LivestreamEventQueryDTOValidator();

            Assert.True(validator.Validate(new LivestreamEventQueryDTO()).IsValid);
            Assert.True(validator.Validate(new LivestreamEventQueryDTO { SortBy = PrayerContentLimits.SortByStartsAt }).IsValid);
            Assert.True(validator.Validate(new LivestreamEventQueryDTO { SortBy = PrayerContentLimits.SortByTitle }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new LivestreamEventQueryDTO { SortBy = "Presider" }).Errors.Select(error => error.ErrorMessage));
            Assert.False(validator.Validate(new LivestreamEventQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
