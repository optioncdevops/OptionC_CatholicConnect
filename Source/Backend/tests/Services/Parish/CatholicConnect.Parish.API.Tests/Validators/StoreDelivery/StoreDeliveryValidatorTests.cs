namespace CatholicConnect.Parish.API.Tests.Validators.StoreDelivery
{
    /// <summary>
    /// Tests for the delivery validators of the Virtual Store: the zone identifier, the zones query (paging, the sort whitelist), the zone save (name, 1 to 40 ZIP prefixes of 3 to 10 letters,
    /// digits or hyphens, fee, free-above), the delivery queue query (the sort whitelist, a status 1 to 11, the zone and the day range), the steps (note, carrier, tracking number, reason, damaged
    /// items and the note they need), the hand-over, the delivery address (every field within its column, the phone and ZIP formats) and the ZIP code of the fee query. Every message is the catalog
    /// text.
    /// </summary>
    public class StoreDeliveryValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid zone.</summary>
        /// <returns>The form.</returns>
        private static StoreDeliveryZoneSaveDTO Zone()
        {
            return new StoreDeliveryZoneSaveDTO { Name = "Local", ZipPrefixes = "770, 771-A", Fee = 5m, FreeAbove = 50m };
        }

        /// <summary>A valid delivery address.</summary>
        /// <returns>The address.</returns>
        private static StoreDeliveryAddressDTO Address()
        {
            return new StoreDeliveryAddressDTO { RecipientName = "Test Recipient", Phone = "+1 (555) 010-0100", AddressLine1 = "1 Test Street", AddressLine2 = "Unit 2", City = "Houston", State = "TX", Zip = "77001-1234", Instructions = "Leave At The Door" };
        }

        /// <summary>The zone identifier must be above 0.</summary>
        /// <param name="zoneId">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void ZoneId_NotPositive_IsRefused(int zoneId)
        {
            Assert.Equal([ParishMessages.StoreZoneInvalid], Messages(new StoreDeliveryZoneIdDTOValidator().Validate(new StoreDeliveryZoneIdDTO { ZoneId = zoneId })));
            Assert.True(new StoreDeliveryZoneIdDTOValidator().Validate(new StoreDeliveryZoneIdDTO { ZoneId = 1 }).IsValid);
        }

        /// <summary>The zones query accepts the name and fee sorts and refuses another.</summary>
        [Fact]
        public void ZoneQuery_SortWhitelist()
        {
            var validator = new StoreDeliveryZoneQueryDTOValidator();

            Assert.True(validator.Validate(new StoreDeliveryZoneQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryZoneQueryDTO { SortBy = StoreLimits.SortByName, IsActive = true }).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryZoneQueryDTO { SortBy = StoreLimits.SortByFee }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreDeliveryZoneQueryDTO { SortBy = "zip" })));
        }

        /// <summary>A valid zone passes, with and without the free-above amount and with the limits themselves.</summary>
        [Fact]
        public void Zone_ValidForm_Passes()
        {
            var validator = new StoreDeliveryZoneSaveDTOValidator();
            var form = Zone();

            Assert.True(validator.Validate(form).IsValid);
            form.FreeAbove = null;
            form.Fee = 0m;
            Assert.True(validator.Validate(form).IsValid);
            form.Fee = StoreLimits.ZoneAmountMax;
            form.ZoneId = 3;
            form.Name = new string('n', StoreLimits.ZoneNameMaxLength);
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>The name is required and within its column, and a zone being changed needs an identifier above 0.</summary>
        [Fact]
        public void Zone_NameAndId_AreChecked()
        {
            var validator = new StoreDeliveryZoneSaveDTOValidator();
            var form = Zone();

            form.Name = " ";
            Assert.Equal([ParishMessages.StoreZoneNameRequired], Messages(validator.Validate(form)));
            form.Name = new string('n', StoreLimits.ZoneNameMaxLength + 1);
            Assert.Equal([ParishMessages.StoreZoneNameTooLong], Messages(validator.Validate(form)));

            form = Zone();
            form.ZoneId = 0;
            Assert.Equal([ParishMessages.StoreZoneInvalid], Messages(validator.Validate(form)));
        }

        /// <summary>The ZIP prefixes need 1 to 40 prefixes of 3 to 10 letters, digits or hyphens and at most 200 characters.</summary>
        /// <param name="prefixes">The prefixes.</param>
        [Theory]
        [InlineData("")]
        [InlineData("77")]
        [InlineData("770,")]
        [InlineData("770,,771")]
        [InlineData("77 0")]
        [InlineData("770#")]
        [InlineData("12345678901")]
        public void Zone_BadPrefixes_AreRefused(string prefixes)
        {
            var form = Zone();
            form.ZipPrefixes = prefixes;

            Assert.Equal([ParishMessages.StoreZipPrefixesInvalid], Messages(new StoreDeliveryZoneSaveDTOValidator().Validate(form)));
        }

        /// <summary>More than 40 prefixes, or a list longer than the 200-character column, is refused.</summary>
        [Fact]
        public void Zone_TooManyOrTooLongPrefixes_AreRefused()
        {
            var form = Zone();
            form.ZipPrefixes = string.Join(',', Enumerable.Range(100, StoreLimits.ZipPrefixesMax + 1));
            Assert.Equal([ParishMessages.StoreZipPrefixesInvalid], Messages(new StoreDeliveryZoneSaveDTOValidator().Validate(form)));

            form.ZipPrefixes = string.Join(',', Enumerable.Range(100, StoreLimits.ZipPrefixesMax));
            Assert.True(new StoreDeliveryZoneSaveDTOValidator().Validate(form).IsValid);

            form.ZipPrefixes = new string('7', StoreLimits.ZipPrefixesMaxLength + 1);
            Assert.Equal([ParishMessages.StoreZipPrefixesTooLong], Messages(new StoreDeliveryZoneSaveDTOValidator().Validate(form)));
        }

        /// <summary>The fee and the free-above amount must be from 0 to 99,999,999.99.</summary>
        [Fact]
        public void Zone_FeeAndFreeAbove_AreChecked()
        {
            var validator = new StoreDeliveryZoneSaveDTOValidator();
            var form = Zone();

            form.Fee = -0.01m;
            Assert.Equal([ParishMessages.StoreZoneFeeInvalid], Messages(validator.Validate(form)));
            form.Fee = StoreLimits.ZoneAmountMax + 0.01m;
            Assert.Equal([ParishMessages.StoreZoneFeeInvalid], Messages(validator.Validate(form)));

            form = Zone();
            form.FreeAbove = 0m;
            Assert.Equal([ParishMessages.StoreZoneFreeAboveInvalid], Messages(validator.Validate(form)));
            form.FreeAbove = -1m;
            Assert.Equal([ParishMessages.StoreZoneFreeAboveInvalid], Messages(validator.Validate(form)));
            form.FreeAbove = StoreLimits.ZoneAmountMax + 0.01m;
            Assert.Equal([ParishMessages.StoreZoneFreeAboveInvalid], Messages(validator.Validate(form)));
        }

        /// <summary>A queue query with every filter and a known sort passes.</summary>
        [Fact]
        public void Queue_ValidFilters_Pass()
        {
            var validator = new StoreDeliveryQueryDTOValidator();
            var query = new StoreDeliveryQueryDTO { SortBy = StoreLimits.SortByStatus, OrderStatus = StoreLimits.OrderStatusDeliveryFailed, ZoneId = 3, DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30) };

            Assert.True(validator.Validate(query).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryQueryDTO { SortBy = StoreLimits.SortByNumber }).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryQueryDTO { SortBy = StoreLimits.SortByDate, OrderStatus = StoreLimits.OrderStatusReturnedToParish }).IsValid);
        }

        /// <summary>The sort must be one of the whitelist, the status must be 1 to 11, the zone above 0 and the day range in order.</summary>
        [Fact]
        public void Queue_BadValues_AreRefused()
        {
            var validator = new StoreDeliveryQueryDTOValidator();

            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreDeliveryQueryDTO { SortBy = "city" })));
            Assert.Equal([ParishMessages.StoreOrderStatusInvalid], Messages(validator.Validate(new StoreDeliveryQueryDTO { OrderStatus = 0 })));
            Assert.Equal([ParishMessages.StoreOrderStatusInvalid], Messages(validator.Validate(new StoreDeliveryQueryDTO { OrderStatus = 13 })));
            Assert.Equal([ParishMessages.StoreZoneInvalid], Messages(validator.Validate(new StoreDeliveryQueryDTO { ZoneId = 0 })));
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(validator.Validate(new StoreDeliveryQueryDTO { DateFrom = new DateTime(2026, 11, 30), DateTo = new DateTime(2026, 11, 1) })));
        }

        /// <summary>A step needs a positive order and a note within its column.</summary>
        [Fact]
        public void Step_OrderAndNote_AreChecked()
        {
            var validator = new StoreDeliveryStepDTOValidator();

            Assert.True(validator.Validate(new StoreDeliveryStepDTO { OrderId = 7, Note = "Boxed" }).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryStepDTO { OrderId = 7 }).IsValid);
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(new StoreDeliveryStepDTO { OrderId = 0 })));
            Assert.Equal([ParishMessages.StoreDeliveryNoteTooLong], Messages(validator.Validate(new StoreDeliveryStepDTO { OrderId = 7, Note = new string('n', StoreLimits.DeliveryNoteMaxLength + 1) })));
        }

        /// <summary>The shipping needs a carrier within its column and a tracking number within its column.</summary>
        [Fact]
        public void Ship_CarrierAndTracking_AreChecked()
        {
            var validator = new StoreDeliveryShipDTOValidator();

            Assert.True(validator.Validate(new StoreDeliveryShipDTO { OrderId = 7, Carrier = "Test Carrier", TrackingNumber = "TRK-1" }).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryShipDTO { OrderId = 7, Carrier = "Test Carrier" }).IsValid);
            Assert.Equal([ParishMessages.StoreCarrierRequired], Messages(validator.Validate(new StoreDeliveryShipDTO { OrderId = 7, Carrier = " " })));
            Assert.Equal([ParishMessages.StoreCarrierTooLong], Messages(validator.Validate(new StoreDeliveryShipDTO { OrderId = 7, Carrier = new string('c', StoreLimits.CarrierMaxLength + 1) })));
            Assert.Equal([ParishMessages.StoreTrackingNumberTooLong], Messages(validator.Validate(new StoreDeliveryShipDTO { OrderId = 7, Carrier = "Test Carrier", TrackingNumber = new string('t', StoreLimits.TrackingNumberMaxLength + 1) })));
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(new StoreDeliveryShipDTO { OrderId = 0, Carrier = "Test Carrier" })));
        }

        /// <summary>The hand-over needs the submission key and the payments of the completion of an order, and a note within the 300-character column.</summary>
        [Fact]
        public void Delivered_KeyPaymentsAndNote_AreChecked()
        {
            var validator = new StoreDeliveryDeliveredDTOValidator();
            var form = new StoreDeliveryDeliveredDTO { OrderId = 7, IdempotencyKey = "6f1c2b0e-0a52-4c0b-9d7e-1f9b3d3a7c11", Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 30m }] };

            Assert.True(validator.Validate(form).IsValid);
            form.Notes = new string('n', StoreLimits.DeliveryNoteMaxLength);
            Assert.True(validator.Validate(form).IsValid);
            form.Notes = new string('n', StoreLimits.DeliveryNoteMaxLength + 1);
            Assert.Equal([ParishMessages.StoreDeliveryNoteTooLong], Messages(validator.Validate(form)));

            form = new StoreDeliveryDeliveredDTO { OrderId = 0, IdempotencyKey = "k1" };
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(form)));
            form = new StoreDeliveryDeliveredDTO { OrderId = 7, IdempotencyKey = "has space" };
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(form)));
            form = new StoreDeliveryDeliveredDTO { OrderId = 7, IdempotencyKey = "k1", Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 1m }, new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 2m }] };
            Assert.Equal([ParishMessages.StorePaymentsInvalid], Messages(validator.Validate(form)));
        }

        /// <summary>A failed delivery needs a positive order and a reason that is required and within its column.</summary>
        [Fact]
        public void Failed_OrderAndReason_AreChecked()
        {
            var validator = new StoreDeliveryFailedDTOValidator();

            Assert.True(validator.Validate(new StoreDeliveryFailedDTO { OrderId = 7, Reason = "Nobody Home" }).IsValid);
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(new StoreDeliveryFailedDTO { OrderId = 0, Reason = "x" })));
            Assert.Equal([ParishMessages.StoreOrderReasonRequired], Messages(validator.Validate(new StoreDeliveryFailedDTO { OrderId = 7, Reason = " " })));
            Assert.Equal([ParishMessages.StoreDeliveryReasonTooLong], Messages(validator.Validate(new StoreDeliveryFailedDTO { OrderId = 7, Reason = new string('r', StoreLimits.DeliveryNoteMaxLength + 1) })));
        }

        /// <summary>The return needs a note when an item is damaged, damaged items above 0 and not repeated, and at most 100 of them.</summary>
        [Fact]
        public void Return_DamagedItemsAndNote_AreChecked()
        {
            var validator = new StoreDeliveryReturnDTOValidator();

            Assert.True(validator.Validate(new StoreDeliveryReturnDTO { OrderId = 7 }).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryReturnDTO { OrderId = 7, DamagedItemIds = [5, 6], Note = "Crushed Box" }).IsValid);
            Assert.Equal([ParishMessages.StoreDamagedNoteRequired], Messages(validator.Validate(new StoreDeliveryReturnDTO { OrderId = 7, DamagedItemIds = [5] })));
            Assert.Equal([ParishMessages.StoreDamagedItemsInvalid], Messages(validator.Validate(new StoreDeliveryReturnDTO { OrderId = 7, DamagedItemIds = [5, 5], Note = "x" })));
            Assert.Equal([ParishMessages.StoreDamagedItemsInvalid], Messages(validator.Validate(new StoreDeliveryReturnDTO { OrderId = 7, DamagedItemIds = [0], Note = "x" })));
            Assert.Equal([ParishMessages.StoreDamagedItemsInvalid], Messages(validator.Validate(new StoreDeliveryReturnDTO { OrderId = 7, DamagedItemIds = [.. Enumerable.Range(1, StoreLimits.DamagedItemsMax + 1)], Note = "x" })));
            Assert.Equal([ParishMessages.StoreDeliveryNoteTooLong], Messages(validator.Validate(new StoreDeliveryReturnDTO { OrderId = 7, Note = new string('n', StoreLimits.DeliveryNoteMaxLength + 1) })));
        }

        /// <summary>A valid address passes, with the lowest limits and without the optional fields.</summary>
        [Fact]
        public void Address_ValidForm_Passes()
        {
            var validator = new StoreDeliveryAddressDTOValidator();
            var form = Address();

            Assert.True(validator.Validate(form).IsValid);
            form.AddressLine2 = null;
            form.Instructions = null;
            form.Phone = "55501";
            form.Zip = "770";
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>Each required field of the address is refused when empty, and each field when longer than its column.</summary>
        [Fact]
        public void Address_RequiredAndLength_AreChecked()
        {
            var validator = new StoreDeliveryAddressDTOValidator();
            var form = Address();

            form.RecipientName = " ";
            Assert.Equal([ParishMessages.StoreRecipientNameRequired], Messages(validator.Validate(form)));
            form.RecipientName = new string('r', StoreLimits.RecipientNameMaxLength + 1);
            Assert.Equal([ParishMessages.StoreRecipientNameTooLong], Messages(validator.Validate(form)));

            form = Address();
            form.AddressLine1 = "";
            Assert.Equal([ParishMessages.StoreAddressLine1Required], Messages(validator.Validate(form)));
            form.AddressLine1 = new string('a', StoreLimits.AddressLineMaxLength + 1);
            Assert.Equal([ParishMessages.StoreAddressLineTooLong], Messages(validator.Validate(form)));

            form = Address();
            form.AddressLine2 = new string('a', StoreLimits.AddressLineMaxLength + 1);
            Assert.Equal([ParishMessages.StoreAddressLineTooLong], Messages(validator.Validate(form)));

            form = Address();
            form.City = " ";
            Assert.Equal([ParishMessages.StoreDeliveryCityRequired], Messages(validator.Validate(form)));
            form.City = new string('c', StoreLimits.DeliveryCityMaxLength + 1);
            Assert.Equal([ParishMessages.StoreDeliveryCityTooLong], Messages(validator.Validate(form)));

            form = Address();
            form.State = "";
            Assert.Equal([ParishMessages.StoreDeliveryStateRequired], Messages(validator.Validate(form)));
            form.State = new string('s', StoreLimits.DeliveryStateMaxLength + 1);
            Assert.Equal([ParishMessages.StoreDeliveryStateTooLong], Messages(validator.Validate(form)));

            form = Address();
            form.Instructions = new string('i', StoreLimits.DeliveryInstructionsMaxLength + 1);
            Assert.Equal([ParishMessages.StoreDeliveryInstructionsTooLong], Messages(validator.Validate(form)));
        }

        /// <summary>The phone number needs 5 to 30 characters of digits and + ( ) . / - and spaces.</summary>
        /// <param name="phone">The phone number.</param>
        [Theory]
        [InlineData("")]
        [InlineData("1234")]
        [InlineData("555-0100 ext 5")]
        [InlineData("555_0100")]
        public void Address_BadPhone_IsRefused(string phone)
        {
            var form = Address();
            form.Phone = phone;

            Assert.Equal([ParishMessages.StoreDeliveryPhoneInvalid], Messages(new StoreDeliveryAddressDTOValidator().Validate(form)));
        }

        /// <summary>A phone number longer than 30 characters is refused.</summary>
        [Fact]
        public void Address_LongPhone_IsRefused()
        {
            var form = Address();
            form.Phone = new string('5', StoreLimits.PhoneMaxLength + 1);

            Assert.Equal([ParishMessages.StoreDeliveryPhoneInvalid], Messages(new StoreDeliveryAddressDTOValidator().Validate(form)));
        }

        /// <summary>The ZIP code needs 3 to 10 letters, digits, spaces or hyphens.</summary>
        /// <param name="zip">The ZIP code.</param>
        [Theory]
        [InlineData("")]
        [InlineData("77")]
        [InlineData("12345678901")]
        [InlineData("770#1")]
        public void ZipCode_Bad_IsRefused(string zip)
        {
            var form = Address();
            form.Zip = zip;
            Assert.Equal([ParishMessages.StoreZipInvalid], Messages(new StoreDeliveryAddressDTOValidator().Validate(form)));
            Assert.Equal([ParishMessages.StoreZipInvalid], Messages(new StoreDeliveryFeeQueryDTOValidator().Validate(new StoreDeliveryFeeQueryDTO { Zip = zip })));
        }

        /// <summary>A valid ZIP code passes the fee query, with letters, digits, spaces and hyphens.</summary>
        /// <param name="zip">The ZIP code.</param>
        [Theory]
        [InlineData("77001")]
        [InlineData("77001-1234")]
        [InlineData("SW1A 1AA")]
        public void ZipCode_Valid_Passes(string zip)
        {
            Assert.True(new StoreDeliveryFeeQueryDTOValidator().Validate(new StoreDeliveryFeeQueryDTO { Zip = zip }).IsValid);
        }

        /// <summary>The delivery report days are optional, and the last day must not be before the first, with the catalog text.</summary>
        [Fact]
        public void ReportQuery_DayRange_IsChecked()
        {
            var validator = new StoreDeliveryReportQueryDTOValidator();

            Assert.True(validator.Validate(new StoreDeliveryReportQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryReportQueryDTO { DateFrom = new DateTime(2026, 11, 1) }).IsValid);
            Assert.True(validator.Validate(new StoreDeliveryReportQueryDTO { DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 1) }).IsValid);

            var reversed = validator.Validate(new StoreDeliveryReportQueryDTO { DateFrom = new DateTime(2026, 11, 20), DateTo = new DateTime(2026, 11, 1) });

            Assert.False(reversed.IsValid);
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(reversed));
        }
    }
}
