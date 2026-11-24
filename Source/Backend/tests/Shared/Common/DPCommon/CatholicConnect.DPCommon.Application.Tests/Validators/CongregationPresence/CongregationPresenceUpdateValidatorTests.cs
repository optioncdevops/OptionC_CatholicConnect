namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationPresence
{
    /// <summary>
    /// Tests for <see cref="CongregationPresenceUpdateDTOValidator"/>: a valid edit form passes (minimal and full) and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationPresenceUpdateValidatorTests
    {
        private readonly CongregationPresenceUpdateDTOValidator _validator = new();

        private static CongregationPresenceUpdateDTO Valid()
        {
            return new CongregationPresenceUpdateDTO { Id = 12, Status = (byte)CongregationPresenceStatus.Active };
        }

        private string Single(CongregationPresenceUpdateDTO input)
        {
            return Assert.Single(_validator.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_Minimal_Passes()
        {
            Assert.True(_validator.Validate(Valid()).IsValid);
        }

        [Fact]
        public void Validate_EveryField_Passes()
        {
            var input = new CongregationPresenceUpdateDTO
            {
                Id = 12,
                ProvinceId = 2,
                ArrivedOn = new DateTime(1990, 5, 1, 0, 0, 0, DateTimeKind.Utc),
                Status = (byte)CongregationPresenceStatus.Withdrawn,
                WithdrawnOn = new DateTime(2020, 5, 1, 0, 0, 0, DateTimeKind.Utc),
                AgreementSignedOn = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                AgreementValidTo = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                ContactName = new string('a', CongregationLimits.ContactNameMaxLength),
                ContactEmail = "office@example.org",
                ContactPhone = new string('1', CongregationLimits.PhoneMaxLength),
                Notes = new string('n', CongregationLimits.PresenceNotesMaxLength)
            };

            Assert.True(_validator.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_NoId_FailsWithRequired()
        {
            var input = Valid();
            input.Id = 0;

            Assert.Equal(DPCommonMessages.CongregationRequired, Single(input));
        }

        [Fact]
        public void Validate_ProvinceNotPositive_FailsWithSelectionInvalid()
        {
            var input = Valid();
            input.ProvinceId = 0;

            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Validate_StatusUnknown_FailsWithStatusInvalid(byte status)
        {
            var input = Valid();
            input.Status = status;

            Assert.Equal(DPCommonMessages.CongregationStatusInvalid, Single(input));
        }

        [Fact]
        public void Validate_WithdrawnWithoutDate_FailsWithRequired()
        {
            var input = Valid();
            input.Status = (byte)CongregationPresenceStatus.Withdrawn;

            Assert.Equal(DPCommonMessages.WithdrawnOnRequired, Single(input));
        }

        [Fact]
        public void Validate_WithdrawnInTheFuture_Fails()
        {
            var input = Valid();
            input.Status = (byte)CongregationPresenceStatus.Withdrawn;
            input.WithdrawnOn = DateTime.UtcNow.AddDays(3);

            Assert.Equal(DPCommonMessages.WithdrawnOnInFuture, Single(input));
        }

        [Fact]
        public void Validate_ActiveWithAFutureWithdrawalDate_IgnoresTheDate()
        {
            var input = Valid();
            input.WithdrawnOn = DateTime.UtcNow.AddDays(3);

            Assert.True(_validator.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_ArrivedInTheFuture_Fails()
        {
            var input = Valid();
            input.ArrivedOn = DateTime.UtcNow.AddDays(3);

            Assert.Equal(DPCommonMessages.ArrivedOnInFuture, Single(input));
        }

        [Fact]
        public void Validate_AgreementEndsBeforeSigning_Fails()
        {
            var input = Valid();
            input.AgreementSignedOn = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            input.AgreementValidTo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal(DPCommonMessages.AgreementDatesInvalid, Single(input));
        }

        [Fact]
        public void Validate_ContactTooLongOrInvalid_FailsWithEachMessage()
        {
            var name = Valid();
            name.ContactName = new string('a', CongregationLimits.ContactNameMaxLength + 1);
            var email = Valid();
            email.ContactEmail = "not-an-email";
            var phone = Valid();
            phone.ContactPhone = new string('1', CongregationLimits.PhoneMaxLength + 1);
            var notes = Valid();
            notes.Notes = new string('n', CongregationLimits.PresenceNotesMaxLength + 1);

            Assert.Equal(DPCommonMessages.ContactNameTooLong, Single(name));
            Assert.Equal(DPCommonMessages.EmailInvalid, Single(email));
            Assert.Equal(DPCommonMessages.PhoneTooLong, Single(phone));
            Assert.Equal(DPCommonMessages.NotesTooLong, Single(notes));
        }

        /// <summary>
        /// A phone with a letter or a character other than digits, spaces, +, (, ), - and dots fails with PhoneInvalid (QA: the phone format was not checked).
        /// </summary>
        /// <param name="value">The phone.</param>
        [Theory]
        [InlineData("555-CALL")]
        [InlineData("555#0100")]
        [InlineData("call me")]
        public void Validate_PhoneWithInvalidCharacters_FailsWithPhoneInvalid(string value)
        {
            var input = Valid();
            input.ContactPhone = value;

            Assert.Equal(DPCommonMessages.PhoneInvalid, Single(input));
        }

        /// <summary>
        /// A formatted phone (digits with spaces, +, (, ), - or dots) passes.
        /// </summary>
        /// <param name="value">The phone.</param>
        [Theory]
        [InlineData("+1 (410) 555-0100")]
        [InlineData("410.555.0100")]
        [InlineData("5550100")]
        public void Validate_FormattedPhone_Passes(string value)
        {
            var input = Valid();
            input.ContactPhone = value;

            Assert.True(_validator.Validate(input).IsValid);
        }
    }
}
