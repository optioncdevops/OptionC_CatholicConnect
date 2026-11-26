namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for <see cref="CongregationDTOValidator"/>, <see cref="CongregationUpdateDTOValidator"/>, <see cref="CongregationQueryDTOValidator"/>,
    /// <see cref="CongregationOptionQueryDTOValidator"/> and <see cref="CongregationLogoDTOValidator"/>: a valid form passes and each failing rule gives its catalog
    /// message (phase RC0 case T5: Clerical or Lay for women, diocesan right without a home diocese; case T7: the logo).
    /// </summary>
    public class CongregationValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static CongregationDTO Valid()
        {
            return new CongregationDTO { CongregationType = (byte)CongregationType.Men, Name = "Society Of Jesus", Abbreviation = "SJ", CanonicalRight = (byte)CongregationCanonicalRight.Pontifical, InstituteForm = (byte)CongregationInstituteForm.ReligiousInstitute, IsClerical = true, FoundedYear = 1540, Website = "https://www.jesuits.org" };
        }

        private static string[] Messages(CongregationDTO input)
        {
            return [.. new CongregationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        [Fact]
        public void Add_ValidMenForm_IsValid()
        {
            Assert.True(new CongregationDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_ValidWomenFormOfDiocesanRight_IsValid()
        {
            var input = Valid();
            input.CongregationType = (byte)CongregationType.Women;
            input.IsClerical = null;
            input.CanonicalRight = (byte)CongregationCanonicalRight.Diocesan;
            input.HomeDioceseId = 12;

            Assert.True(new CongregationDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Add_TypeNotMenOrWomen_GivesTypeRequired(byte type)
        {
            var input = Valid();
            input.CongregationType = type;

            Assert.Contains(ParishAcutisMessages.CongregationTypeRequired, Messages(input));
        }

        [Fact]
        public void Add_NameMissingOrTooLong_GivesTheNameMessages()
        {
            var input = Valid();
            input.Name = "";
            Assert.Contains(ParishAcutisMessages.CongregationNameRequired, Messages(input));

            input.Name = new string('a', CongregationLimits.NameMaxLength + 1);
            Assert.Contains(ParishAcutisMessages.CongregationNameTooLong, Messages(input));
        }

        [Fact]
        public void Add_AbbreviationTooLong_GivesAbbreviationTooLong()
        {
            var input = Valid();
            input.Abbreviation = new string('a', CongregationLimits.AbbreviationMaxLength + 1);

            Assert.Contains(ParishAcutisMessages.AbbreviationTooLong, Messages(input));
        }

        [Fact]
        public void Add_RightAndFormMissing_GiveTheirMessages()
        {
            var input = Valid();
            input.CanonicalRight = 0;
            input.InstituteForm = 9;

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.CanonicalRightRequired, messages);
            Assert.Contains(ParishAcutisMessages.InstituteFormRequired, messages);
        }

        [Fact]
        public void Add_MenWithoutClericalOrLay_GivesIsClericalRequired()
        {
            var input = Valid();
            input.IsClerical = null;

            Assert.Contains(ParishAcutisMessages.IsClericalRequired, Messages(input));
        }

        [Fact]
        public void Add_WomenWithClericalOrLay_GivesIsClericalNotForWomen()
        {
            var input = Valid();
            input.CongregationType = (byte)CongregationType.Women;
            input.IsClerical = true;

            Assert.Contains(ParishAcutisMessages.IsClericalNotForWomen, Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public void Add_DiocesanRightWithoutHomeDiocese_GivesHomeDioceseRequired(int? homeDioceseId)
        {
            var input = Valid();
            input.CanonicalRight = (byte)CongregationCanonicalRight.Diocesan;
            input.HomeDioceseId = homeDioceseId;

            Assert.Contains(ParishAcutisMessages.HomeDioceseRequired, Messages(input));
        }

        [Fact]
        public void Add_PontificalRightWithoutHomeDiocese_IsValid()
        {
            var input = Valid();
            input.HomeDioceseId = null;

            Assert.True(new CongregationDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(999)]
        [InlineData(3000)]
        public void Add_FoundedYearOutOfRange_GivesFoundedYearInvalid(short year)
        {
            var input = Valid();
            input.FoundedYear = year;

            Assert.Contains(ParishAcutisMessages.FoundedYearInvalid, Messages(input));
        }

        [Fact]
        public void Add_TextFieldsTooLong_GiveTheirMessages()
        {
            var input = Valid();
            input.Founder = new string('a', CongregationLimits.FounderMaxLength + 1);
            input.FoundedPlace = new string('a', CongregationLimits.FounderMaxLength + 1);
            input.Charism = new string('a', CongregationLimits.CharismMaxLength + 1);
            input.FeastDay = new string('a', CongregationLimits.FeastDayMaxLength + 1);
            input.GeneralateAddress = new string('a', CongregationLimits.AddressMaxLength + 1);
            input.GeneralateCity = new string('a', CongregationLimits.CityMaxLength + 1);
            input.GeneralateCountryId = 0;

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.FounderTooLong, messages);
            Assert.Contains(ParishAcutisMessages.FoundedPlaceTooLong, messages);
            Assert.Contains(ParishAcutisMessages.CharismTooLong, messages);
            Assert.Contains(ParishAcutisMessages.FeastDayTooLong, messages);
            Assert.Contains(ParishAcutisMessages.GeneralateAddressTooLong, messages);
            Assert.Contains(ParishAcutisMessages.GeneralateCityTooLong, messages);
            Assert.Contains(ParishAcutisMessages.CountryInvalidValue, messages);
        }

        [Theory]
        [InlineData("www.example.org")]
        [InlineData("ftp://example.org")]
        public void Add_WebsiteNotHttp_GivesWebsiteInvalid(string website)
        {
            var input = Valid();
            input.Website = website;

            Assert.Contains(ParishAcutisMessages.WebsiteInvalid, Messages(input));
        }

        [Fact]
        public void Update_WithoutId_GivesCongregationIdRequired()
        {
            var input = Valid();
            var update = new CongregationUpdateDTO { Id = 0, CongregationType = input.CongregationType, Name = input.Name, CanonicalRight = input.CanonicalRight, InstituteForm = input.InstituteForm, IsClerical = input.IsClerical };

            Assert.Contains(ParishAcutisMessages.CongregationIdRequired, new CongregationUpdateDTOValidator().Validate(update).Errors.Select(error => error.ErrorMessage));
            update.Id = 3;
            Assert.True(new CongregationUpdateDTOValidator().Validate(update).IsValid);
        }

        [Fact]
        public void Query_ValidFilters_IsValid()
        {
            Assert.True(new CongregationQueryDTOValidator().Validate(new CongregationQueryDTO { CongregationType = 2, CanonicalRight = 1, IsActive = true, SortBy = "dioceses" }).IsValid);
        }

        [Fact]
        public void Query_InvalidFiltersAndPageSize_GiveTheirMessages()
        {
            string[] messages = [.. new CongregationQueryDTOValidator().Validate(new CongregationQueryDTO { CongregationType = 5, CanonicalRight = 7, PageSize = 0 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(ParishAcutisMessages.CongregationTypeInvalid, messages);
            Assert.Contains(ParishAcutisMessages.CanonicalRightInvalid, messages);
            Assert.Equal(3, messages.Length);
        }

        [Fact]
        public void OptionQuery_InvalidTypeOrTooManyRows_IsInvalid()
        {
            Assert.True(new CongregationOptionQueryDTOValidator().Validate(new CongregationOptionQueryDTO { CongregationType = 1, Search = "So", PageSize = 20 }).IsValid);
            Assert.Contains(ParishAcutisMessages.CongregationTypeInvalid, new CongregationOptionQueryDTOValidator().Validate(new CongregationOptionQueryDTO { CongregationType = 4 }).Errors.Select(error => error.ErrorMessage));
            Assert.False(new CongregationOptionQueryDTOValidator().Validate(new CongregationOptionQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Theory]
        [InlineData("crest.png", true)]
        [InlineData("crest.jpg", false)]
        public void Logo_PngOrJpeg_IsValid(string name, bool png)
        {
            var input = new CongregationLogoDTO { Id = 3, Image = File(png ? _png : _jpeg, name) };

            Assert.True(new CongregationLogoDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Logo_Missing_GivesLogoRequired()
        {
            Assert.Contains(ParishAcutisMessages.LogoRequired, new CongregationLogoDTOValidator().Validate(new CongregationLogoDTO { Id = 3 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Logo_WrongTypeOrExtension_GivesLogoInvalidType()
        {
            Assert.Contains(ParishAcutisMessages.LogoInvalidType, new CongregationLogoDTOValidator().Validate(new CongregationLogoDTO { Id = 3, Image = File(_png, "crest.gif") }).Errors.Select(error => error.ErrorMessage));
            Assert.Contains(ParishAcutisMessages.LogoInvalidType, new CongregationLogoDTOValidator().Validate(new CongregationLogoDTO { Id = 3, Image = File([1, 2, 3, 4], "crest.png") }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Logo_TooLarge_GivesLogoTooLarge()
        {
            byte[] large = new byte[CongregationLimits.LogoMaxBytes + 1];
            _png.CopyTo(large, 0);

            Assert.Contains(ParishAcutisMessages.LogoTooLarge, new CongregationLogoDTOValidator().Validate(new CongregationLogoDTO { Id = 3, Image = File(large, "crest.png") }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Logo_WithoutId_GivesCongregationIdRequired()
        {
            Assert.Contains(ParishAcutisMessages.CongregationIdRequired, new CongregationLogoDTOValidator().Validate(new CongregationLogoDTO { Image = File(_png, "crest.png") }).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(nameof(CongregationDTO.Name), CongregationLimits.NameMaxLength, ParishAcutisMessages.CongregationNameTooLong)]
        [InlineData(nameof(CongregationDTO.Abbreviation), CongregationLimits.AbbreviationMaxLength, ParishAcutisMessages.AbbreviationTooLong)]
        [InlineData(nameof(CongregationDTO.Founder), CongregationLimits.FounderMaxLength, ParishAcutisMessages.FounderTooLong)]
        [InlineData(nameof(CongregationDTO.FoundedPlace), CongregationLimits.FoundedPlaceMaxLength, ParishAcutisMessages.FoundedPlaceTooLong)]
        [InlineData(nameof(CongregationDTO.Charism), CongregationLimits.CharismMaxLength, ParishAcutisMessages.CharismTooLong)]
        [InlineData(nameof(CongregationDTO.FeastDay), CongregationLimits.FeastDayMaxLength, ParishAcutisMessages.FeastDayTooLong)]
        [InlineData(nameof(CongregationDTO.GeneralateAddress), CongregationLimits.AddressMaxLength, ParishAcutisMessages.GeneralateAddressTooLong)]
        [InlineData(nameof(CongregationDTO.GeneralateCity), CongregationLimits.CityMaxLength, ParishAcutisMessages.GeneralateCityTooLong)]
        public void Add_EachTextFieldAtTheLimitPassesAndOneOverFailsAlone(string property, int limit, string message)
        {
            var input = Valid();
            var setter = typeof(CongregationDTO).GetProperty(property)!;

            setter.SetValue(input, new string('a', limit));
            Assert.Empty(Messages(input));

            setter.SetValue(input, new string('a', limit + 1));
            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Add_GeneralateCountryNotPositive_GivesCountryInvalidValue(int countryId)
        {
            var input = Valid();
            input.GeneralateCountryId = countryId;

            Assert.Equal([ParishAcutisMessages.CountryInvalidValue], Messages(input));
        }

        [Fact]
        public void Add_GeneralateCountryPositiveOrMissing_IsValid()
        {
            var input = Valid();
            input.GeneralateCountryId = 1;
            Assert.Empty(Messages(input));

            input.GeneralateCountryId = null;
            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_FormWithAnId_IsValidAndANegativeIdFails()
        {
            var input = Valid();
            var update = new CongregationUpdateDTO { Id = 3, CongregationType = input.CongregationType, Name = input.Name, CanonicalRight = input.CanonicalRight, InstituteForm = input.InstituteForm, IsClerical = input.IsClerical, FoundedYear = input.FoundedYear, Website = input.Website };
            Assert.True(new CongregationUpdateDTOValidator().Validate(update).IsValid);

            update.Id = -1;
            Assert.Equal([ParishAcutisMessages.CongregationIdRequired], new CongregationUpdateDTOValidator().Validate(update).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(1, Constant.Paging.MinPageSize, true)]
        [InlineData(1, 0, false)]
        [InlineData(1, Constant.Paging.MaxPageSize, true)]
        [InlineData(1, Constant.Paging.MaxPageSize + 1, false)]
        [InlineData(0, 10, false)]
        [InlineData(1, 10, true)]
        public void Query_PagingBoundaries(int pageNumber, int pageSize, bool valid)
        {
            Assert.Equal(valid, new CongregationQueryDTOValidator().Validate(new CongregationQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Theory]
        [InlineData(1, Constant.Paging.MinPageSize, true)]
        [InlineData(1, 0, false)]
        [InlineData(1, Constant.Paging.MaxPageSize, true)]
        [InlineData(1, Constant.Paging.MaxPageSize + 1, false)]
        [InlineData(0, 10, false)]
        public void OptionQuery_PagingBoundaries(int pageNumber, int pageSize, bool valid)
        {
            Assert.Equal(valid, new CongregationOptionQueryDTOValidator().Validate(new CongregationOptionQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Theory]
        [InlineData(Constant.Paging.MaxSearchLength, true)]
        [InlineData(Constant.Paging.MaxSearchLength + 1, false)]
        public void Query_SearchLengthBoundary(int length, bool valid)
        {
            string search = new('a', length);

            Assert.Equal(valid, new CongregationQueryDTOValidator().Validate(new CongregationQueryDTO { Search = search }).IsValid);
            Assert.Equal(valid, new CongregationOptionQueryDTOValidator().Validate(new CongregationOptionQueryDTO { Search = search }).IsValid);
        }
    }
}
