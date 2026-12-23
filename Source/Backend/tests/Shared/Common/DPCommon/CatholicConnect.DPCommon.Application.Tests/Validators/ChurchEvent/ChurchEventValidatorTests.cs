namespace CatholicConnect.DPCommon.Application.Tests.Validators.ChurchEvent
{
    /// <summary>
    /// Tests for the Events validators (<see cref="ChurchEventDTOValidator"/>, <see cref="ChurchEventUpdateDTOValidator"/>, <see cref="ChurchEventBannerUploadDTOValidator"/>,
    /// <see cref="ChurchEventFileUploadDTOValidator"/>): a valid form passes; each rule refuses its value with the message of its own field (the texts the frontend shows);
    /// the values a choice switches off are not checked; the parishes are required without All Parishes for a Diocese portal user only; the uploads are checked on the bytes,
    /// the size and the kind (a flyer may be a PNG, a JPEG or a PDF of at most 10 MB).
    /// </summary>
    public class ChurchEventValidatorTests
    {
        private static readonly UserContextData _diocese = new() { UserId = 5, DioceseId = 1, ParishId = 0, RoleId = 1 };

        private static readonly UserContextData _parish = new() { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = 1 };

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private static readonly Dictionary<string, Action<ChurchEventDTO>> _changes = new()
        {
            ["category"] = input => input.CategoryId = 0,
            ["title"] = input => input.Title = " ",
            ["startDate"] = input => input.StartDate = "05/12/2026",
            ["endDate"] = input => input.EndDate = string.Empty,
            ["endBeforeStart"] = input => input.EndDate = "2026-12-04",
            ["tooLong"] = input => input.EndDate = "2027-01-06",
            ["timeFrom"] = input => input.TimeFrom = "25:00",
            ["timeTo"] = input => input.TimeTo = "9pm",
            ["timeOrder"] = input => input.TimeTo = "17:00",
            ["scheduleNote"] = input => input.ScheduleNote = new string('x', 201),
            ["venueName"] = input => input.VenueName = new string('x', 201),
            ["address"] = input => input.Address = new string('x', 501),
            ["mapUrl"] = input => input.MapUrl = "javascript:alert(1)",
            ["onlineUrl"] = input => input.OnlineMeetingUrl = "ftp://meet.example",
            ["recurrence"] = input => input.Recurrence = 4,
            ["untilMissing"] = input => input.RecurrenceUntil = null,
            ["untilInvalid"] = input => input.RecurrenceUntil = "soon",
            ["untilBeforeStart"] = input => input.RecurrenceUntil = "2026-12-05",
            ["untilTooFar"] = input => input.RecurrenceUntil = "2027-12-06",
            ["registrationUrl"] = input => input.RegistrationUrl = "register",
            ["deadlineInvalid"] = input => input.RegistrationDeadline = "tomorrow",
            ["deadlineAfterStart"] = input => input.RegistrationDeadline = "2026-12-06",
            ["cost"] = input => input.CostInfo = new string('x', 501),
            ["contactName"] = input => input.ContactName = new string('x', 151),
            ["contactEmail"] = input => input.ContactEmail = "not-an-email",
            ["contactPhone"] = input => input.ContactPhone = new string('1', 31),
            ["shortDescription"] = input => input.ShortDescription = string.Empty,
            ["status"] = input => input.Status = 4,
            ["publishAt"] = input => input.PublishAt = null,
            ["expiresAt"] = input => input.ExpiresAt = input.PublishAt!.Value.AddMinutes(-1),
            ["roles"] = input => input.RoleIds = [7, 7],
            ["parishes"] = input => input.ParishIds = []
        };
        private static ChurchEventDTO Valid()
        {
            var now = DateTimeOffset.UtcNow;
            return new ChurchEventDTO
            {
                CategoryId = 1,
                Title = "Advent Retreat",
                StartDate = "2026-12-05",
                EndDate = "2026-12-05",
                IsAllDay = false,
                TimeFrom = "18:00",
                TimeTo = "21:00",
                ScheduleNote = "Doors 5:45 / Dinner 6:45",
                VenueName = "Parish Hall",
                Address = "1 Church Street",
                MapUrl = "https://maps.example/1",
                OnlineMeetingUrl = "https://meet.example/1",
                Recurrence = 1,
                RecurrenceUntil = "2027-03-01",
                ShortDescription = "Short",
                Description = "<p>Body</p>",
                IsRegistrationRequired = true,
                RegistrationUrl = "https://register.example",
                RegistrationDeadline = "2026-12-01",
                CostInfo = "Free",
                ContactName = "Fr A",
                ContactEmail = "office@parish.example",
                ContactPhone = "555-0100",
                Status = 2,
                PublishAt = now,
                ExpiresAt = now.AddDays(30),
                IsFeatured = true,
                AllParishes = false,
                ParishIds = [3, 4],
                RoleIds = [7]
            };
        }

        private static List<string> Errors(ChurchEventDTO input, UserContextData? user = null)
        {
            return [.. new ChurchEventDTOValidator(user ?? _diocese).Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static ChurchEventDTO With(Action<ChurchEventDTO> change)
        {
            var input = Valid();
            change(input);
            return input;
        }

        private static FormFile File(byte[] content, string name, long? length = null)
        {
            return new FormFile(new MemoryStream(content), 0, length ?? content.Length, "file", name);
        }

        [Fact]
        public void Form_Valid_Passes()
        {
            Assert.Empty(Errors(Valid()));
        }

        [Fact]
        public void Form_OneOffAllDayWithoutRegistration_Passes()
        {
            Assert.Empty(Errors(With(input =>
            {
                input.IsAllDay = true;
                input.TimeFrom = "bad";
                input.TimeTo = "bad";
                input.Recurrence = 0;
                input.RecurrenceUntil = "bad";
                input.IsRegistrationRequired = false;
                input.RegistrationUrl = "javascript:alert(1)";
                input.RegistrationDeadline = "bad";
                input.EndDate = "2026-12-07";
            })));
        }

        public static TheoryData<string, string> FieldErrors { get; } = new()
        {
            { "category", "Category Is Required." },
            { "title", "Title Is Required." },
            { "startDate", "Start Date Is Required And Must Be A Valid Date." },
            { "endDate", "End Date Is Required And Must Be A Valid Date." },
            { "endBeforeStart", "End Date Must Be On Or After Start Date." },
            { "tooLong", "An Event Can Last At Most 31 Days." },
            { "timeFrom", "Time From Must Be A Valid Time." },
            { "timeTo", "Time To Must Be A Valid Time." },
            { "timeOrder", "Time To Must Be After Time From." },
            { "scheduleNote", "Schedule Note Must Be 200 Characters Or Fewer." },
            { "venueName", "Venue Name Must Be 200 Characters Or Fewer." },
            { "address", "Address Must Be 500 Characters Or Fewer." },
            { "mapUrl", "Map URL Must Be A Valid Http Or Https Link Of At Most 500 Characters." },
            { "onlineUrl", "Online Meeting URL Must Be A Valid Http Or Https Link Of At Most 500 Characters." },
            { "recurrence", "Recurrence Is Not Valid." },
            { "untilMissing", "Repeat Until Is Required For A Repeating Event." },
            { "untilInvalid", "Repeat Until Must Be A Valid Date." },
            { "untilBeforeStart", "Repeat Until Must Be After Start Date And At Most One Year After It." },
            { "untilTooFar", "Repeat Until Must Be After Start Date And At Most One Year After It." },
            { "registrationUrl", "Registration URL Must Be A Valid Http Or Https Link Of At Most 500 Characters." },
            { "deadlineInvalid", "Registration Deadline Must Be A Valid Date." },
            { "deadlineAfterStart", "Registration Deadline Must Not Be After Start Date." },
            { "cost", "Cost Must Be 500 Characters Or Fewer." },
            { "contactName", "Contact Name Must Be 150 Characters Or Fewer." },
            { "contactEmail", "Contact Email Must Be A Valid Email Address Of At Most 256 Characters." },
            { "contactPhone", "Contact Phone Must Be 30 Characters Or Fewer." },
            { "shortDescription", "Short Description Is Required." },
            { "status", "Status Is Not Valid." },
            { "publishAt", "Publish At Is Required." },
            { "expiresAt", "Expires At Must Be After Publish At." },
            { "roles", "Each Role Must Be A Valid Selection Chosen Once." },
            { "parishes", "Select All Parishes Or At Least One Parish." }
        };

        [Theory]
        [MemberData(nameof(FieldErrors))]
        public void Form_OneWrongValue_IsRefusedWithTheMessageOfItsField(string field, string message)
        {
            var input = With(_changes[field]);
            Assert.Equal([message], Errors(input));
        }

        [Fact]
        public void Form_TimesOnAMultiDayEvent_NeedNoOrder()
        {
            Assert.Empty(Errors(With(input =>
            {
                input.EndDate = "2026-12-06";
                input.TimeTo = "09:00";
            })));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Form_EveryRecurrence_Passes(int recurrence)
        {
            Assert.Empty(Errors(With(input => input.Recurrence = recurrence)));
        }

        [Fact]
        public void Form_RepeatEndExactlyOneYearAfterTheStart_Passes()
        {
            Assert.Empty(Errors(With(input => input.RecurrenceUntil = "2027-12-05")));
        }

        [Fact]
        public void Form_ParishPortalWithoutParishes_Passes()
        {
            Assert.Empty(Errors(With(input => input.ParishIds = []), _parish));
        }

        [Fact]
        public void Update_NoIdentifier_IsRefusedWithTheEventMessage()
        {
            var input = new ChurchEventUpdateDTO { Id = 0, CategoryId = 1, Title = "T", StartDate = "2026-12-05", EndDate = "2026-12-05", ShortDescription = "S", Status = 1, PublishAt = DateTimeOffset.UtcNow, AllParishes = true };

            var errors = new ChurchEventUpdateDTOValidator(_diocese).Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal(["The Selected Event Is Not Valid."], errors);
        }

        [Fact]
        public async Task Banner_PngPasses_PdfOrNoFileIsRefused()
        {
            var validator = new ChurchEventBannerUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new ChurchEventBannerUploadDTO { EventId = 4, File = File(_png, "b.png") })).IsValid);
            Assert.Equal([DPCommonMessages.NewsImageInvalidType], (await validator.ValidateAsync(new ChurchEventBannerUploadDTO { EventId = 4, File = File(_pdf, "b.png") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFileRequired], (await validator.ValidateAsync(new ChurchEventBannerUploadDTO { EventId = 4 })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.ChurchEventInvalid], (await validator.ValidateAsync(new ChurchEventBannerUploadDTO { EventId = 0, File = File(_png, "b.png") })).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public async Task File_GalleryImage_IsAPngOrJpegOfAtMost5Mb()
        {
            var validator = new ChurchEventFileUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_png, "g.png") })).IsValid);
            Assert.Equal([DPCommonMessages.NewsImageInvalidType], (await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_pdf, "g.png") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsImageTooLarge], (await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_png, "g.png", NewsLimits.MaxImageBytes + 1L) })).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public async Task File_Flyer_IsAPngJpegOrPdfOfAtMost10Mb()
        {
            var validator = new ChurchEventFileUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File(_pdf, "f.pdf") })).IsValid);
            Assert.True((await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File(_png, "f.png", NewsLimits.MaxImageBytes + 1L) })).IsValid);
            Assert.Equal(["Flyer Must Be A PNG Or JPEG Image Or A PDF File."], (await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File([1, 2, 3, 4], "f.pdf") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal(["Flyer Must Be 10 MB Or Smaller."], (await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File(_pdf, "f.pdf", ChurchEventLimits.MaxFlyerBytes + 1L) })).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public async Task File_UnknownKindOrNoFile_IsRefused()
        {
            var validator = new ChurchEventFileUploadDTOValidator();

            Assert.Equal([DPCommonMessages.NewsFileKindInvalid], (await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 3, File = File(_png, "g.png") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFileRequired], (await validator.ValidateAsync(new ChurchEventFileUploadDTO { EventId = 4, Kind = 2 })).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Form_DescriptionTextOverTheLimit_IsRefused()
        {
            var input = Valid();
            input.Description = "<p>" + new string('d', NewsLimits.DescriptionTextMaxLength + 1) + "</p>";

            Assert.Equal([DPCommonMessages.NewsDescriptionTextTooLong], Errors(input));
        }

        [Fact]
        public void Form_StartDateInYear9999_IsRefused()
        {
            var input = Valid();
            input.StartDate = "9999-12-05";

            Assert.Contains(DPCommonMessages.ChurchEventStartDateInvalid, Errors(input));
        }
    }
}
