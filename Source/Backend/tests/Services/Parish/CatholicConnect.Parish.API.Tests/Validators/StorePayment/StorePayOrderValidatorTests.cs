namespace CatholicConnect.Parish.API.Tests.Validators.StorePayment
{
    /// <summary>
    /// Tests for StorePayOrderDTOValidator (the card or bank account typed on the checkout page): a valid card and a valid bank account pass; a bad order, key, method, holder, card number (digits,
    /// length, type prefix, Luhn), expiry, security code, routing or account number is refused with the catalog text.
    /// </summary>
    public class StorePayOrderValidatorTests
    {
        private static StorePayOrderDTO Card()
        {
            return new StorePayOrderDTO { OrderId = 7, IdempotencyKey = "key-1", MethodType = StorePaymentLimits.MethodCard, HolderFirstName = "Mary", HolderLastName = "O'Smith-Jones", CardType = StorePaymentLimits.CardVisa, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = DateTime.UtcNow.Year + 2, Cvv = "123" };
        }

        private static StorePayOrderDTO Bank()
        {
            return new StorePayOrderDTO { OrderId = 7, IdempotencyKey = "key-1", MethodType = StorePaymentLimits.MethodECheck, HolderFirstName = "Mary", HolderLastName = "Smith", AchHolderType = StorePaymentLimits.AchHolderPersonal, RoutingNumber = "021000021", AccountNumber = "123456789" };
        }

        private static string[] Messages(StorePayOrderDTO input)
        {
            return [.. new StorePayOrderDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid card and a valid bank account pass.</summary>
        [Fact]
        public void ValidCardAndBank_Pass()
        {
            Assert.Empty(Messages(Card()));
            Assert.Empty(Messages(Bank()));
        }

        /// <summary>The order, the key and the method are checked.</summary>
        [Fact]
        public void OrderKeyAndMethod_AreChecked()
        {
            var card = Card();
            card.OrderId = 0;
            var noKey = Card();
            noKey.IdempotencyKey = string.Empty;
            var method = Card();
            method.MethodType = 9;

            Assert.Equal(ParishMessages.StoreOrderInvalid, Assert.Single(Messages(card)));
            Assert.Equal(StorePaymentMessages.KeyRequired, Assert.Single(Messages(noKey)));
            Assert.Equal(StorePaymentMessages.MethodInvalid, Assert.Single(Messages(method)));
        }

        /// <summary>A card number must be digits of the right length for its type, start as its type does and pass the Luhn check.</summary>
        /// <param name="type">The card type.</param>
        /// <param name="number">The number.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(StorePaymentLimits.CardVisa, "4111 1111 1111 1111", StorePaymentMessages.CardNumberInvalid)]
        [InlineData(StorePaymentLimits.CardVisa, "411111111111111", StorePaymentMessages.CardNumberInvalid)]
        [InlineData(StorePaymentLimits.CardVisa, "4111111111111112", StorePaymentMessages.CardNumberInvalid)]
        [InlineData(StorePaymentLimits.CardMasterCard, "4111111111111111", StorePaymentMessages.CardNumberTypeMismatch)]
        [InlineData(StorePaymentLimits.CardAmex, "4111111111111111", StorePaymentMessages.CardNumberInvalid)]
        public void CardNumber_IsRefused(int type, string number, string message)
        {
            var input = Card();
            input.CardType = type;
            input.CardNumber = number;

            Assert.Equal(message, Messages(input)[0]);
        }

        /// <summary>An expired card, a bad month and a bad security code are refused.</summary>
        [Fact]
        public void ExpiryAndCvv_AreChecked()
        {
            var expired = Card();
            expired.ExpirationYear = DateTime.UtcNow.Year - 1;
            var month = Card();
            month.ExpirationMonth = 13;
            var cvv = Card();
            cvv.Cvv = "12a";

            Assert.Equal(StorePaymentMessages.CardExpired, Assert.Single(Messages(expired)));
            Assert.Equal(StorePaymentMessages.CardExpiryInvalid, Assert.Single(Messages(month)));
            Assert.Equal(StorePaymentMessages.CvvInvalid, Assert.Single(Messages(cvv)));
        }

        /// <summary>The holder name takes letters, spaces, apostrophes and hyphens only, within 32.</summary>
        [Fact]
        public void HolderName_IsChecked()
        {
            var digits = Card();
            digits.HolderFirstName = "Mary2";
            var longName = Card();
            longName.HolderLastName = new string('a', StorePaymentLimits.HolderNameMaxLength + 1);
            var empty = Card();
            empty.HolderFirstName = string.Empty;

            Assert.Equal(StorePaymentMessages.HolderNameInvalid, Assert.Single(Messages(digits)));
            Assert.Equal(StorePaymentMessages.HolderNameInvalid, Assert.Single(Messages(longName)));
            Assert.Equal(StorePaymentMessages.HolderFirstNameRequired, Assert.Single(Messages(empty)));
        }

        /// <summary>The routing number has 9 digits, the account number 7 to 17, and the holder type is Personal or Business.</summary>
        [Fact]
        public void BankAccount_IsChecked()
        {
            var routing = Bank();
            routing.RoutingNumber = "12345";
            var account = Bank();
            account.AccountNumber = "12345";
            var holder = Bank();
            holder.AchHolderType = 5;

            Assert.Equal(StorePaymentMessages.RoutingNumberInvalid, Assert.Single(Messages(routing)));
            Assert.Equal(StorePaymentMessages.BankAccountNumberInvalid, Assert.Single(Messages(account)));
            Assert.Equal(StorePaymentMessages.AchHolderTypeInvalid, Assert.Single(Messages(holder)));
        }
    }
}
