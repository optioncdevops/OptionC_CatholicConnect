namespace CatholicConnect.Parish.API.Tests.Validators.StoreSetting
{
    /// <summary>
    /// Tests for the Virtual Store settings validator: the store name required and every text within its column, the map link an absolute https address, the contact e-mail an
    /// e-mail address, the notice not ending before it starts, the currency a three-letter code and required to show prices, Stale After Days 1 to 365, and the opening hours (a
    /// weekday 1 to 7 once, an open day with an opening and a later closing time). Every message is the catalog text.
    /// </summary>
    public class StoreSettingValidatorTests
    {
        /// <summary>A valid settings form.</summary>
        /// <returns>The form.</returns>
        private static StoreSettingDTO Form()
        {
            return new StoreSettingDTO
            {
                IsEnabled = true,
                StoreName = "Parish Store",
                About = "Religious articles.",
                Location = "Parish Office",
                MapLink = "https://maps.example.com/parish",
                ContactPhone = "555-0100",
                ContactEmail = "office@parish.example.com",
                HoursNote = "Closed On Holy Days",
                NoticeText = "Closed 24-26 Dec",
                NoticeFrom = new DateTime(2026, 12, 20),
                NoticeTo = new DateTime(2026, 12, 26),
                ShowPrices = true,
                Currency = "USD",
                ShowQuantity = true,
                StaleAfterDays = 30,
                Hours = [new StoreHourDTO { DayOfWeek = 1, IsOpen = true, OpenTime = new TimeSpan(9, 0, 0), CloseTime = new TimeSpan(13, 0, 0) }, new StoreHourDTO { DayOfWeek = 7, IsOpen = false }]
            };
        }

        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid form passes, and a form with only a name passes.</summary>
        [Fact]
        public void Save_ValidForm_Passes()
        {
            var validator = new StoreSettingDTOValidator();

            Assert.True(validator.Validate(Form()).IsValid);
            Assert.True(validator.Validate(new StoreSettingDTO { StoreName = "Parish Store" }).IsValid);
        }

        /// <summary>The store name is required and within 100 characters.</summary>
        [Fact]
        public void Save_StoreName_IsRequiredAndBounded()
        {
            var validator = new StoreSettingDTOValidator();
            var form = Form();
            form.StoreName = " ";
            Assert.Equal([ParishMessages.StoreNameRequired], Messages(validator.Validate(form)));
            form.StoreName = new string('n', StoreLimits.StoreNameMaxLength + 1);
            Assert.Equal([ParishMessages.StoreNameTooLong], Messages(validator.Validate(form)));
            form.StoreName = new string('n', StoreLimits.StoreNameMaxLength);
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>Every text may be as long as its column and no longer.</summary>
        [Fact]
        public void Save_LengthLimits_AreTheColumns()
        {
            var validator = new StoreSettingDTOValidator();
            var form = Form();
            form.About = new string('a', StoreLimits.AboutMaxLength + 1);
            Assert.Equal([ParishMessages.StoreAboutTooLong], Messages(validator.Validate(form)));
            form = Form();
            form.Location = new string('l', StoreLimits.LocationMaxLength + 1);
            Assert.Equal([ParishMessages.StoreLocationTooLong], Messages(validator.Validate(form)));
            form = Form();
            form.ContactPhone = new string('1', StoreLimits.ContactPhoneMaxLength + 1);
            Assert.Equal([ParishMessages.StorePhoneTooLong], Messages(validator.Validate(form)));
            form = Form();
            form.HoursNote = new string('h', StoreLimits.HoursNoteMaxLength + 1);
            Assert.Equal([ParishMessages.StoreHoursNoteTooLong], Messages(validator.Validate(form)));
            form = Form();
            form.NoticeText = new string('t', StoreLimits.NoticeTextMaxLength + 1);
            Assert.Equal([ParishMessages.StoreNoticeTooLong], Messages(validator.Validate(form)));
        }

        /// <summary>The map link must be an absolute https address.</summary>
        /// <param name="link">The link.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("https://maps.example.com/a", true)]
        [InlineData("", true)]
        [InlineData("http://maps.example.com/a", false)]
        [InlineData("javascript:alert(1)", false)]
        [InlineData("maps.example.com", false)]
        public void Save_MapLink_MustBeHttps(string link, bool valid)
        {
            var form = Form();
            form.MapLink = link;

            var result = new StoreSettingDTOValidator().Validate(form);

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid, !Messages(result).Contains(ParishMessages.StoreMapLinkInvalid));
        }

        /// <summary>The contact e-mail must be an e-mail address and within its column.</summary>
        [Fact]
        public void Save_ContactEmail_IsChecked()
        {
            var validator = new StoreSettingDTOValidator();
            var form = Form();
            form.ContactEmail = "not an email";
            Assert.Equal([ParishMessages.StoreEmailInvalid], Messages(validator.Validate(form)));
            form.ContactEmail = new string('e', StoreLimits.ContactEmailMaxLength) + "@x.example.com";
            Assert.Contains(ParishMessages.StoreEmailTooLong, Messages(validator.Validate(form)));
            form.ContactEmail = null;
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>The notice may not end before it starts.</summary>
        [Fact]
        public void Save_NoticeDays_AreInOrder()
        {
            var validator = new StoreSettingDTOValidator();
            var form = Form();
            form.NoticeTo = new DateTime(2026, 12, 19);
            Assert.Equal([ParishMessages.StoreNoticeToBeforeFrom], Messages(validator.Validate(form)));
            form.NoticeTo = form.NoticeFrom;
            Assert.True(validator.Validate(form).IsValid);
            form.NoticeFrom = null;
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>Prices need a currency, and a currency is three letters.</summary>
        [Fact]
        public void Save_Currency_IsRequiredForPricesAndThreeLetters()
        {
            var validator = new StoreSettingDTOValidator();
            var form = Form();
            form.Currency = null;
            Assert.Equal([ParishMessages.StoreCurrencyRequired], Messages(validator.Validate(form)));
            form.ShowPrices = false;
            Assert.True(validator.Validate(form).IsValid);
            foreach (string currency in new[] { "US", "USDD", "U5D", "$$$" })
            {
                form.Currency = currency;
                Assert.Equal([ParishMessages.StoreCurrencyInvalid], Messages(validator.Validate(form)).Distinct());
            }

            form.Currency = "eur";
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>Stale After Days is 1 to 365.</summary>
        /// <param name="days">The days.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(1, true)]
        [InlineData(365, true)]
        [InlineData(0, false)]
        [InlineData(366, false)]
        public void Save_StaleAfterDays_IsOneToThreeHundredSixtyFive(short days, bool valid)
        {
            var form = Form();
            form.StaleAfterDays = days;

            var result = new StoreSettingDTOValidator().Validate(form);

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid, !Messages(result).Contains(ParishMessages.StoreStaleAfterDaysInvalid));
        }

        /// <summary>The default low stock level is optional, and when given it is 0 to 99,998.</summary>
        /// <param name="level">The level, or null for none.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(null, true)]
        [InlineData(0, true)]
        [InlineData(5, true)]
        [InlineData(99998, true)]
        [InlineData(-1, false)]
        [InlineData(99999, false)]
        public void Save_DefaultLowStock_IsOptionalAndZeroToNinetyNineThousandNineHundredNinetyEight(int? level, bool valid)
        {
            var form = Form();
            form.DefaultLowStock = level;

            var result = new StoreSettingDTOValidator().Validate(form);

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid, !Messages(result).Contains(ParishMessages.StoreLowStockLevelInvalid));
        }

        /// <summary>The weekdays are 1 to 7, each once, and at most seven are sent.</summary>
        [Fact]
        public void Save_Hours_WeekdaysAreOneToSevenOnce()
        {
            var validator = new StoreSettingDTOValidator();
            var form = Form();
            form.Hours = [new StoreHourDTO { DayOfWeek = 0 }];
            Assert.Contains(ParishMessages.StoreHoursDayInvalid, Messages(validator.Validate(form)));
            form.Hours = [new StoreHourDTO { DayOfWeek = 8 }];
            Assert.Contains(ParishMessages.StoreHoursDayInvalid, Messages(validator.Validate(form)));
            form.Hours = [new StoreHourDTO { DayOfWeek = 2 }, new StoreHourDTO { DayOfWeek = 2 }];
            Assert.Contains(ParishMessages.StoreHoursDayInvalid, Messages(validator.Validate(form)));
            form.Hours = [.. Enumerable.Range(1, 7).Select(day => new StoreHourDTO { DayOfWeek = (byte)day })];
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>An open day needs an opening and a closing time, the closing time after the opening time; a closed day needs none.</summary>
        [Fact]
        public void Save_Hours_OpenDayNeedsTimesInOrder()
        {
            var validator = new StoreSettingDTOValidator();
            var form = Form();
            form.Hours = [new StoreHourDTO { DayOfWeek = 1, IsOpen = true }];
            Assert.Contains(ParishMessages.StoreHoursTimeRequired, Messages(validator.Validate(form)));
            form.Hours = [new StoreHourDTO { DayOfWeek = 1, IsOpen = true, OpenTime = new TimeSpan(9, 0, 0) }];
            Assert.Contains(ParishMessages.StoreHoursTimeRequired, Messages(validator.Validate(form)));
            form.Hours = [new StoreHourDTO { DayOfWeek = 1, IsOpen = true, OpenTime = new TimeSpan(13, 0, 0), CloseTime = new TimeSpan(9, 0, 0) }];
            Assert.Equal([ParishMessages.StoreHoursTimeOrder], Messages(validator.Validate(form)));
            form.Hours = [new StoreHourDTO { DayOfWeek = 1, IsOpen = true, OpenTime = new TimeSpan(9, 0, 0), CloseTime = new TimeSpan(9, 0, 0) }];
            Assert.Equal([ParishMessages.StoreHoursTimeOrder], Messages(validator.Validate(form)));
            form.Hours = [new StoreHourDTO { DayOfWeek = 1, IsOpen = false }];
            Assert.True(validator.Validate(form).IsValid);
        }
    }
}
