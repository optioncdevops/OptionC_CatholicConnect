namespace CatholicConnect.Parish.API.Tests.Validators.StoreSaleSetting
{
    /// <summary>
    /// Tests for StoreSalesSettingDTOValidator: the tax rate and the staff discount limit from 0 to 100, the receipt prefix of 1 to 10 letters or digits, the receipt footer within its
    /// column and the return period of 0 to 3650 days or none. Every message is the catalog text.
    /// </summary>
    public class StoreSaleSettingValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid form.</summary>
        /// <returns>The form.</returns>
        private static StoreSalesSettingDTO Form()
        {
            return new StoreSalesSettingDTO { TaxRate = 8.25m, ReceiptPrefix = "R", ReceiptFooter = "Thank You", ReturnPeriodDays = 30, StaffMaxDiscountPercent = 10m };
        }

        /// <summary>A valid form passes, with no footer and no return limit, and at the limits.</summary>
        [Fact]
        public void Form_Valid_Passes()
        {
            var validator = new StoreSalesSettingDTOValidator();

            Assert.True(validator.Validate(Form()).IsValid);
            Assert.True(validator.Validate(new StoreSalesSettingDTO { TaxRate = 0m, ReceiptPrefix = "ABC1234567", ReturnPeriodDays = null, StaffMaxDiscountPercent = 100m }).IsValid);
            Assert.True(validator.Validate(new StoreSalesSettingDTO { TaxRate = 100m, ReceiptPrefix = "R", ReturnPeriodDays = StoreLimits.ReturnPeriodDaysMax, StaffMaxDiscountPercent = 0m }).IsValid);
        }

        /// <summary>The tax rate and the staff discount limit must be from 0 to 100.</summary>
        [Fact]
        public void Percents_AreChecked()
        {
            var validator = new StoreSalesSettingDTOValidator();
            var form = Form();

            form.TaxRate = -0.01m;
            Assert.Equal([ParishMessages.StoreTaxRateInvalid], Messages(validator.Validate(form)));
            form.TaxRate = 100.01m;
            Assert.Equal([ParishMessages.StoreTaxRateInvalid], Messages(validator.Validate(form)));
            form = Form();
            form.StaffMaxDiscountPercent = 100.01m;
            Assert.Equal([ParishMessages.StoreStaffDiscountInvalid], Messages(validator.Validate(form)));
        }

        /// <summary>The prefix is 1 to 10 letters or digits.</summary>
        /// <param name="prefix">The prefix.</param>
        [Theory]
        [InlineData("")]
        [InlineData("R-")]
        [InlineData("has space")]
        [InlineData("ABCDEFGHIJK")]
        public void ReceiptPrefix_IsChecked(string prefix)
        {
            var form = Form();
            form.ReceiptPrefix = prefix;

            Assert.Equal([ParishMessages.StoreReceiptPrefixInvalid], Messages(new StoreSalesSettingDTOValidator().Validate(form)));
        }

        /// <summary>The footer is within its column and the return period within its range.</summary>
        [Fact]
        public void FooterAndReturnPeriod_AreChecked()
        {
            var validator = new StoreSalesSettingDTOValidator();
            var form = Form();

            form.ReceiptFooter = new string('f', StoreLimits.ReceiptFooterMaxLength + 1);
            Assert.Equal([ParishMessages.StoreReceiptFooterTooLong], Messages(validator.Validate(form)));
            form = Form();
            form.ReturnPeriodDays = -1;
            Assert.Equal([ParishMessages.StoreReturnPeriodInvalid], Messages(validator.Validate(form)));
            form.ReturnPeriodDays = StoreLimits.ReturnPeriodDaysMax + 1;
            Assert.Equal([ParishMessages.StoreReturnPeriodInvalid], Messages(validator.Validate(form)));
        }
    }
}
