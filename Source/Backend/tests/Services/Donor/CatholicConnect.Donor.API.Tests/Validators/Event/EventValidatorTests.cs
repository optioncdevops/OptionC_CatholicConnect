namespace CatholicConnect.Donor.API.Tests.Validators.Event
{
    /// <summary>
    /// Tests for the event validators (<see cref="EventCreateDTOValidator"/>, <see cref="EventUpdateDTOValidator"/>,
    /// <see cref="EventItemDTOValidator"/>, <see cref="EventQueryDTOValidator"/>, <see cref="EventImageDTOValidator"/>): a valid input passes and
    /// each failing rule gives its catalog message.
    /// </summary>
    public class EventValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1];
        private static readonly byte[] _gif = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 1];

        private static EventCreateDTO Form()
        {
            return new EventCreateDTO
            {
                EventName = "Parish Feast",
                Description = "Annual feast",
                StartDate = DateTime.Today.AddDays(1),
                StartTime = new TimeSpan(9, 0, 0),
                EndDate = DateTime.Today.AddDays(1),
                EndTime = new TimeSpan(17, 0, 0),
                Location = "Hall",
                IsFundRaising = true,
                TargetAmount = 1000.50m,
                StatusId = 1,
                Items = [new EventItemDTO { ItemName = "Chairs", RequiredQuantity = 10 }]
            };
        }

        private static EventUpdateDTO UpdateForm()
        {
            var form = Form();
            return new EventUpdateDTO
            {
                EventId = 66,
                EventName = form.EventName,
                Description = form.Description,
                StartDate = DateTime.Today.AddYears(-2),
                StartTime = form.StartTime,
                EndDate = DateTime.Today.AddYears(-2),
                EndTime = form.EndTime,
                Location = form.Location,
                IsFundRaising = form.IsFundRaising,
                TargetAmount = form.TargetAmount,
                StatusId = 3,
                Items = [new EventItemDTO { ItemId = 5, ItemName = "Chairs", RequiredQuantity = 10 }]
            };
        }

        private static string[] Messages(EventCreateDTO input)
        {
            return [.. new EventCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(string name, byte[] content)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        [Fact]
        public void Create_ValidInput_IsValid()
        {
            Assert.True(new EventCreateDTOValidator().Validate(Form()).IsValid);
        }

        [Fact]
        public void Create_MissingFields_FailWithTheirMessages()
        {
            string[] messages = Messages(new EventCreateDTO { StatusId = 1 });

            Assert.Contains(DonorMessages.EventNameRequired, messages);
            Assert.Contains(DonorMessages.DescriptionRequired, messages);
            Assert.Contains(DonorMessages.StartDateRequired, messages);
            Assert.Contains(DonorMessages.StartTimeRequired, messages);
            Assert.Contains(DonorMessages.EndDateRequired, messages);
            Assert.Contains(DonorMessages.EndTimeRequired, messages);
            Assert.Contains(DonorMessages.LocationRequired, messages);
        }

        [Fact]
        public void Create_TooLong_FailsWithTheColumnLimits()
        {
            var input = Form();
            input.EventName = new string('a', EventLimits.NameMaxLength + 1);
            input.Description = new string('b', EventLimits.DescriptionMaxLength + 1);
            input.Location = new string('c', EventLimits.LocationMaxLength + 1);

            Assert.Equal([DonorMessages.EventNameTooLong, DonorMessages.DescriptionTooLong, DonorMessages.LocationTooLong], Messages(input));
        }

        [Fact]
        public void Create_StartInThePast_FailsWithStartDateInPast()
        {
            var input = Form();
            input.StartDate = DateTime.Today.AddDays(-1);

            Assert.Equal([DonorMessages.StartDateInPast], Messages(input));
        }

        [Fact]
        public void Create_EndBeforeStart_FailsWithEndDateBeforeStartDate()
        {
            var input = Form();
            input.EndDate = input.StartDate!.Value.AddDays(-1);

            Assert.Contains(DonorMessages.EndDateBeforeStartDate, Messages(input));
        }

        [Fact]
        public void Create_SameDayEndTimeNotAfterStart_FailsWithEndTimeBeforeStartTime()
        {
            var input = Form();
            input.EndTime = input.StartTime;

            Assert.Equal([DonorMessages.EndTimeBeforeStartTime], Messages(input));
        }

        [Fact]
        public void Create_LaterDayEarlierEndTime_IsValid()
        {
            var input = Form();
            input.EndDate = input.StartDate!.Value.AddDays(1);
            input.EndTime = new TimeSpan(8, 0, 0);

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Create_StatusOutOfRange_FailsWithStatusInvalid(int status)
        {
            var input = Form();
            input.StatusId = status;

            Assert.Equal([DonorMessages.StatusInvalid], Messages(input));
        }

        [Fact]
        public void Create_TargetChecks_FailWithTheirMessages()
        {
            var tooHigh = Form();
            tooHigh.TargetAmount = EventLimits.TargetMax + 1;
            var decimals = Form();
            decimals.TargetAmount = 10.555m;
            var zero = Form();
            zero.TargetAmount = 0;

            Assert.Equal([DonorMessages.TargetAmountRange], Messages(tooHigh));
            Assert.Equal([DonorMessages.TargetAmountDecimals], Messages(decimals));
            Assert.Equal([DonorMessages.TargetAmountRequired], Messages(zero));
        }

        [Fact]
        public void Create_NotFundRaisingWithZeroTarget_IsValid()
        {
            var input = Form();
            input.IsFundRaising = false;
            input.TargetAmount = 0;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Create_ItemWithId_FailsWithItemInvalid()
        {
            var input = Form();
            input.Items[0].ItemId = 5;

            Assert.Equal([DonorMessages.ItemInvalid], Messages(input));
        }

        [Fact]
        public void Create_DuplicateItemNames_FailWithEventItemsDuplicate()
        {
            var input = Form();
            input.Items.Add(new EventItemDTO { ItemName = " chairs ", RequiredQuantity = 2 });

            Assert.Equal([DonorMessages.EventItemsDuplicate], Messages(input));
        }

        [Fact]
        public void Create_TooManyItems_FailsWithEventItemsTooMany()
        {
            var input = Form();
            input.Items = [.. Enumerable.Range(1, EventLimits.ItemsMax + 1).Select(i => new EventItemDTO { ItemName = $"Item {i}", RequiredQuantity = 1 })];

            Assert.Equal([DonorMessages.EventItemsTooMany], Messages(input));
        }

        [Fact]
        public void Item_Rules_FailWithTheirMessages()
        {
            var validator = new EventItemDTOValidator();

            Assert.Equal(DonorMessages.ItemNameRequired, Assert.Single(validator.Validate(new EventItemDTO { ItemName = " ", RequiredQuantity = 1 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ItemNameTooLong, Assert.Single(validator.Validate(new EventItemDTO { ItemName = new string('a', EventLimits.ItemNameMaxLength + 1), RequiredQuantity = 1 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.RequiredQuantityInvalid, Assert.Single(validator.Validate(new EventItemDTO { ItemName = "A", RequiredQuantity = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.RequiredQuantityInvalid, Assert.Single(validator.Validate(new EventItemDTO { ItemName = "A", RequiredQuantity = EventLimits.QuantityMax + 1 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ItemPurposeTooLong, Assert.Single(validator.Validate(new EventItemDTO { ItemName = "A", RequiredQuantity = 1, Purpose = new string('p', EventLimits.PurposeMaxLength + 1) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ItemDateRangeInvalid, Assert.Single(validator.Validate(new EventItemDTO { ItemName = "A", RequiredQuantity = 1, DateFrom = DateTime.Today, DateTo = DateTime.Today.AddDays(-1) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ItemInvalid, Assert.Single(validator.Validate(new EventItemDTO { ItemId = 0, ItemName = "A", RequiredQuantity = 1 }).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_PastStartAndItemIds_IsValid()
        {
            Assert.True(new EventUpdateDTOValidator().Validate(UpdateForm()).IsValid);
        }

        [Fact]
        public void Update_MissingEvent_FailsWithEventRequired()
        {
            var input = UpdateForm();
            input.EventId = 0;

            Assert.Equal(DonorMessages.EventRequired, Assert.Single(new EventUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_Rules_FailWithTheirMessages()
        {
            var validator = new EventQueryDTOValidator();

            Assert.True(validator.Validate(new EventQueryDTO { StatusId = 2, DateFrom = DateTime.Today, DateTo = DateTime.Today }).IsValid);
            Assert.Equal(DonorMessages.StatusInvalid, Assert.Single(validator.Validate(new EventQueryDTO { StatusId = 7 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DateRangeInvalid, Assert.Single(validator.Validate(new EventQueryDTO { DateFrom = DateTime.Today, DateTo = DateTime.Today.AddDays(-1) }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("cover.png", true)]
        [InlineData("cover.JPG", false)]
        [InlineData("cover.jpeg", false)]
        public void Image_PngOrJpeg_IsValid(string name, bool png)
        {
            Assert.True(new EventImageDTOValidator().Validate(new EventImageDTO { EventId = 66, File = File(name, png ? _png : _jpeg) }).IsValid);
        }

        [Fact]
        public void Image_Gif_FailsWithEventImageInvalidType()
        {
            Assert.Equal(DonorMessages.EventImageInvalidType, Assert.Single(new EventImageDTOValidator().Validate(new EventImageDTO { EventId = 66, File = File("cover.gif", _gif) }).Errors).ErrorMessage);
        }

        [Fact]
        public void Image_RenamedFile_FailsWithEventImageInvalidType()
        {
            Assert.Equal(DonorMessages.EventImageInvalidType, Assert.Single(new EventImageDTOValidator().Validate(new EventImageDTO { EventId = 66, File = File("cover.png", _jpeg) }).Errors).ErrorMessage);
        }

        [Fact]
        public void Image_MissingOrTooLargeOrNoEvent_FailWithTheirMessages()
        {
            var validator = new EventImageDTOValidator();

            Assert.Equal(DonorMessages.ImageRequired, Assert.Single(validator.Validate(new EventImageDTO { EventId = 66 }).Errors).ErrorMessage);
            byte[] big = new byte[ImageUploadLimits.MaxBytes + 1];
            _png.CopyTo(big, 0);
            Assert.Equal(DonorMessages.ImageTooLarge, Assert.Single(validator.Validate(new EventImageDTO { EventId = 66, File = File("big.png", big) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventRequired, Assert.Single(validator.Validate(new EventImageDTO { EventId = 0, File = File("cover.png", _png) }).Errors).ErrorMessage);
        }
    }
}
