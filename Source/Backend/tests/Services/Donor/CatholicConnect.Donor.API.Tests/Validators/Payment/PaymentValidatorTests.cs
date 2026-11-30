namespace CatholicConnect.Donor.API.Tests.Validators.Payment
{
    /// <summary>
    /// Tests of the payment validators (contract v3, MattMoney's own rules plus a Luhn check): the Payment Settings, a card (type, length,
    /// prefix of the type, check digit, expiry, CVV), a bank account (holder type, routing and account numbers), the holder names, the keys and
    /// the choice of Make Donation (exactly one of a saved method and a new one).
    /// </summary>
    public class PaymentValidatorTests
    {
        /// <summary>A valid Visa card of organisation 1040.</summary>
        /// <returns>The card.</returns>
        private static PaymentMethodAddDTO Card()
        {
            return new PaymentMethodAddDTO { OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, HolderFirstName = "Mary-Jane", HolderLastName = "O'Neil", CardType = PaymentLimits.CardVisa, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = DateTime.UtcNow.Year + 1, Cvv = "123" };
        }

        /// <summary>A valid bank account of organisation 1040.</summary>
        /// <returns>The account.</returns>
        private static PaymentMethodAddDTO Bank()
        {
            return new PaymentMethodAddDTO { OrganizationId = 1040, MethodType = PaymentLimits.MethodECheck, HolderFirstName = "Jane", HolderLastName = "Doe", AchHolderType = PaymentLimits.AchHolderPersonal, RoutingNumber = "011000015", AccountNumber = "000123456789" };
        }

        /// <summary>The messages of a validation.</summary>
        /// <param name="input">The method.</param>
        /// <returns>The messages.</returns>
        private static List<string> Errors(PaymentMethodAddDTO input)
        {
            return [.. new PaymentMethodAddDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>Payment Settings: MattMoney's id above 0, a key at most 200 characters (empty allowed).</summary>
        [Fact]
        public void Settings_Rules()
        {
            var validator = new PaymentSettingsDTOValidator();

            Assert.True(validator.Validate(new PaymentSettingsDTO { ProviderOrganizationId = 10283 }).IsValid);
            Assert.Equal(DonorMessages.ProviderOrganizationRequired, Assert.Single(validator.Validate(new PaymentSettingsDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.OrgKeyTooLong, Assert.Single(validator.Validate(new PaymentSettingsDTO { ProviderOrganizationId = 1, OrgKey = new string('k', PaymentLimits.OrgKeyMaxLength + 1) }).Errors).ErrorMessage);
        }

        /// <summary>A valid card and a valid bank account pass; the test cards of the four brands pass.</summary>
        /// <param name="cardType">The card type.</param>
        /// <param name="number">The number.</param>
        [Theory]
        [InlineData(PaymentLimits.CardVisa, "4111111111111111")]
        [InlineData(PaymentLimits.CardMasterCard, "5555555555554444")]
        [InlineData(PaymentLimits.CardMasterCard, "2223003122003222")]
        [InlineData(PaymentLimits.CardDiscover, "6011111111111117")]
        [InlineData(PaymentLimits.CardAmex, "378282246310005")]
        public void Card_ValidNumbers_Pass(int cardType, string number)
        {
            var card = Card();
            card.CardType = cardType;
            card.CardNumber = number;
            card.Cvv = cardType == PaymentLimits.CardAmex ? "1234" : "123";

            Assert.Empty(Errors(card));
            Assert.Empty(Errors(Bank()));
        }

        /// <summary>A wrong length, a letter, a wrong check digit and a number of another brand are refused.</summary>
        /// <param name="cardType">The card type.</param>
        /// <param name="number">The number.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(PaymentLimits.CardVisa, "411111111111111", DonorMessages.CardNumberInvalid)]
        [InlineData(PaymentLimits.CardVisa, "41111111111111a1", DonorMessages.CardNumberInvalid)]
        [InlineData(PaymentLimits.CardVisa, "4111111111111112", DonorMessages.CardNumberInvalid)]
        [InlineData(PaymentLimits.CardVisa, "5555555555554444", DonorMessages.CardNumberTypeMismatch)]
        [InlineData(PaymentLimits.CardAmex, "4111111111111111", DonorMessages.CardNumberInvalid)]
        [InlineData(PaymentLimits.CardDiscover, "4111111111111111", DonorMessages.CardNumberTypeMismatch)]
        public void Card_BadNumbers_AreRefused(int cardType, string number, string message)
        {
            var card = Card();
            card.CardType = cardType;
            card.CardNumber = number;

            Assert.Equal([message], Errors(card));
        }

        /// <summary>An expired card, a bad month, a bad CVV and a missing card type are refused.</summary>
        [Fact]
        public void Card_ExpiryCvvAndType_AreChecked()
        {
            var expired = Card();
            expired.ExpirationYear = DateTime.UtcNow.Year - 1;
            var month = Card();
            month.ExpirationMonth = 13;
            var cvv = Card();
            cvv.Cvv = "12a";
            var type = Card();
            type.CardType = 9;

            Assert.Equal([DonorMessages.CardExpired], Errors(expired));
            Assert.Equal([DonorMessages.CardExpiryInvalid], Errors(month));
            Assert.Equal([DonorMessages.CvvInvalid], Errors(cvv));
            Assert.Contains(DonorMessages.CardTypeInvalid, Errors(type));
        }

        /// <summary>A bank account: holder type, routing 9 digits, account 7 to 17 digits.</summary>
        [Fact]
        public void Bank_Rules()
        {
            var holder = Bank();
            holder.AchHolderType = 2;
            var routing = Bank();
            routing.RoutingNumber = "01100001";
            var account = Bank();
            account.AccountNumber = "123456";

            Assert.Equal([DonorMessages.AchHolderTypeInvalid], Errors(holder));
            Assert.Equal([DonorMessages.RoutingNumberInvalid], Errors(routing));
            Assert.Equal([DonorMessages.BankAccountNumberInvalid], Errors(account));
        }

        /// <summary>The type, the organisation and the holder names are checked; a name with digits or over 32 characters is refused.</summary>
        [Fact]
        public void TypeOrganizationAndHolder_AreChecked()
        {
            var type = Card();
            type.MethodType = 3;
            var organization = Card();
            organization.OrganizationId = 0;
            var digits = Card();
            digits.HolderFirstName = "Jane2";
            var longName = Card();
            longName.HolderLastName = new string('a', PaymentLimits.HolderNameMaxLength + 1);
            var empty = Card();
            empty.HolderFirstName = string.Empty;

            Assert.Contains(DonorMessages.PaymentMethodTypeInvalid, Errors(type));
            Assert.Equal([DonorMessages.OrganizationRequired], Errors(organization));
            Assert.Equal([DonorMessages.HolderNameInvalid], Errors(digits));
            Assert.Equal([DonorMessages.HolderNameInvalid], Errors(longName));
            Assert.Equal([DonorMessages.HolderFirstNameRequired], Errors(empty));
        }

        /// <summary>The keys: a method and a donation above 0; the list needs an organisation.</summary>
        [Fact]
        public void Keys_AreAboveZero()
        {
            Assert.Equal(DonorMessages.PaymentMethodIdRequired, Assert.Single(new PaymentMethodKeyDTOValidator().Validate(new PaymentMethodKeyDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReversalDonationRequired, Assert.Single(new PaymentReversalKeyDTOValidator().Validate(new PaymentReversalKeyDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(new PaymentMethodQueryDTOValidator().Validate(new PaymentMethodQueryDTO()).Errors).ErrorMessage);
            Assert.True(new PaymentReversalKeyDTOValidator().Validate(new PaymentReversalKeyDTO { DonationId = 501 }).IsValid);
        }

        /// <summary>The choice of Make Donation: exactly one of a saved method and a new one; a new one is validated without its organisation.</summary>
        [Fact]
        public void Choice_ExactlyOne()
        {
            var validator = new PaymentChoiceDTOValidator();
            var card = Card();
            card.OrganizationId = 0;
            var bad = Card();
            bad.CardNumber = "4111111111111112";

            Assert.True(validator.Validate(new PaymentChoiceDTO { PaymentMethodId = 31 }).IsValid);
            Assert.True(validator.Validate(new PaymentChoiceDTO { NewPaymentMethod = card }).IsValid);
            Assert.Equal(DonorMessages.PaymentMethodChoiceRequired, Assert.Single(validator.Validate(new PaymentChoiceDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentMethodChoiceRequired, Assert.Single(validator.Validate(new PaymentChoiceDTO { PaymentMethodId = 31, NewPaymentMethod = card }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.CardNumberInvalid, Assert.Single(validator.Validate(new PaymentChoiceDTO { NewPaymentMethod = bad }).Errors).ErrorMessage);
        }
    }
}
