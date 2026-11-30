namespace CatholicConnect.Parish.API.Tests.Validators.StoreOrderSetting
{
    /// <summary>
    /// Tests for the order settings validator of the Virtual Store: a hold time of 1 to 720 hours, 1 to 50 open orders per member, 1 to 100 lines per order and pickup instructions
    /// within their column. Every message is the catalog text.
    /// </summary>
    public class StoreOrderSettingValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The defaults of a new parish: ordering off, 48 hours, 5 open orders, 30 lines.</summary>
        /// <returns>The form.</returns>
        private static StoreOrderSettingDTO Settings()
        {
            return new StoreOrderSettingDTO { OrderingEnabled = false, ReservationHours = 48, MaxOpenOrdersPerMember = 5, MaxLinesPerOrder = 30 };
        }

        /// <summary>The default settings and the limits themselves pass.</summary>
        [Fact]
        public void Settings_ValidForm_Passes()
        {
            var validator = new StoreOrderSettingDTOValidator();
            var form = Settings();

            Assert.True(validator.Validate(form).IsValid);
            form.OrderingEnabled = true;
            form.ReservationHours = StoreLimits.ReservationHoursMax;
            form.MaxOpenOrdersPerMember = StoreLimits.OpenOrdersMax;
            form.MaxLinesPerOrder = StoreLimits.OrderLinesMax;
            form.PickupInstructions = "Collect At The Parish Office After Sunday Mass.";
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>Each value is refused outside its range.</summary>
        [Fact]
        public void Settings_OutOfRange_IsRefused()
        {
            var validator = new StoreOrderSettingDTOValidator();
            var form = Settings();

            form.ReservationHours = 0;
            Assert.Equal([ParishMessages.StoreReservationHoursInvalid], Messages(validator.Validate(form)));
            form.ReservationHours = StoreLimits.ReservationHoursMax + 1;
            Assert.Equal([ParishMessages.StoreReservationHoursInvalid], Messages(validator.Validate(form)));

            form = Settings();
            form.MaxOpenOrdersPerMember = 0;
            Assert.Equal([ParishMessages.StoreMaxOpenOrdersInvalid], Messages(validator.Validate(form)));
            form.MaxOpenOrdersPerMember = StoreLimits.OpenOrdersMax + 1;
            Assert.Equal([ParishMessages.StoreMaxOpenOrdersInvalid], Messages(validator.Validate(form)));

            form = Settings();
            form.MaxLinesPerOrder = 0;
            Assert.Equal([ParishMessages.StoreMaxLinesInvalid], Messages(validator.Validate(form)));
            form.MaxLinesPerOrder = StoreLimits.OrderLinesMax + 1;
            Assert.Equal([ParishMessages.StoreMaxLinesInvalid], Messages(validator.Validate(form)));
        }

        /// <summary>The pickup instructions are refused when longer than their column.</summary>
        [Fact]
        public void Settings_LongPickupInstructions_AreRefused()
        {
            var form = Settings();
            form.PickupInstructions = new string('p', StoreLimits.PickupInstructionsMaxLength + 1);

            Assert.Equal([ParishMessages.StorePickupInstructionsTooLong], Messages(new StoreOrderSettingDTOValidator().Validate(form)));
        }

        /// <summary>The delivery setting passes when it is given with the choice about payment on delivery, with a note within its column, and when it is left out.</summary>
        [Fact]
        public void Settings_DeliverySetting_Passes()
        {
            var validator = new StoreOrderSettingDTOValidator();
            var form = Settings();

            form.DeliveryEnabled = true;
            form.AllowCashOnDelivery = false;
            form.DeliveryNote = new string('d', StoreLimits.DeliverySettingNoteMaxLength);
            Assert.True(validator.Validate(form).IsValid);
            form.DeliveryEnabled = false;
            form.AllowCashOnDelivery = true;
            form.DeliveryNote = null;
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>A delivery setting without the choice about payment on delivery is refused, and so is a delivery note longer than its column.</summary>
        [Fact]
        public void Settings_DeliverySetting_IsChecked()
        {
            var validator = new StoreOrderSettingDTOValidator();
            var form = Settings();

            form.DeliveryEnabled = true;
            Assert.Equal([ParishMessages.StoreCashOnDeliveryRequired], Messages(validator.Validate(form)));

            form = Settings();
            form.DeliveryNote = new string('d', StoreLimits.DeliverySettingNoteMaxLength + 1);
            Assert.Equal([ParishMessages.StoreDeliverySettingNoteTooLong], Messages(validator.Validate(form)));
        }
    }
}
