namespace CatholicConnect.ParishAcutis.API.Tests.Validators.CongregationUser
{
    /// <summary>
    /// Tests for the validators of the Users tab of the congregation form: the add form (names, e-mail, province, password rules typed twice), the edit form, the key, the
    /// password reset and the list query.
    /// </summary>
    public class CongregationUserValidatorTests
    {
        private static CongregationUserDTO ValidAdd()
        {
            return new CongregationUserDTO { CongregationId = 3, FirstName = "Maria", LastName = "Lopez", Email = "maria@example.org", ProvinceId = 5, Password = "Start!Pass1", ConfirmPassword = "Start!Pass1" };
        }

        [Fact]
        public void Add_Valid_Passes()
        {
            Assert.True(new CongregationUserDTOValidator().Validate(ValidAdd()).IsValid);
        }

        [Fact]
        public void Add_WithoutProvince_Passes()
        {
            var input = ValidAdd();
            input.ProvinceId = null;

            Assert.True(new CongregationUserDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("short1!", CongregationUserMessages.PasswordTooShort)]
        [InlineData("alllowercase1!", CongregationUserMessages.PasswordWeak)]
        public void Add_WeakPassword_Fails(string password, string message)
        {
            var input = ValidAdd();
            input.Password = password;
            input.ConfirmPassword = password;

            var result = new CongregationUserDTOValidator().Validate(input);

            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void Add_PasswordsDiffer_Fails()
        {
            var input = ValidAdd();
            input.ConfirmPassword = "Other!Pass1";

            Assert.Contains(new CongregationUserDTOValidator().Validate(input).Errors, error => error.ErrorMessage == CongregationUserMessages.PasswordsDoNotMatch);
        }

        [Fact]
        public void Add_MissingFields_FailWithTheirMessages()
        {
            var result = new CongregationUserDTOValidator().Validate(new CongregationUserDTO { ProvinceId = 0, Email = "bad" });

            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationUserMessages.CongregationRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishAcutisMessages.FirstNameRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishAcutisMessages.LastNameRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishAcutisMessages.EmailInvalid);
            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationUserMessages.ProvinceIdInvalid);
        }

        [Theory]
        [InlineData(" maria@example.org")]
        [InlineData("maria@example.org ")]
        public void Add_EmailWithLeadingOrTrailingSpace_FailsSoTheAccountCanSignIn(string email)
        {
            var input = ValidAdd();
            input.Email = email;

            Assert.Contains(new CongregationUserDTOValidator().Validate(input).Errors, error => error.ErrorMessage == ParishAcutisMessages.EmailInvalid);
        }

        [Theory]
        [InlineData("   ")]
        [InlineData("")]
        public void Add_BlankNamesAndEmail_FailAsRequired(string blank)
        {
            var input = ValidAdd();
            input.FirstName = blank;
            input.LastName = blank;
            input.Email = blank;

            var result = new CongregationUserDTOValidator().Validate(input);

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishAcutisMessages.FirstNameRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishAcutisMessages.LastNameRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishAcutisMessages.EmailRequired);
        }

        [Fact]
        public void Update_EmailWithTrailingSpace_Fails()
        {
            var result = new CongregationUserUpdateDTOValidator().Validate(new CongregationUserUpdateDTO { Id = 7, CongregationId = 3, FirstName = "Maria", LastName = "Lopez", Email = "maria@example.org " });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishAcutisMessages.EmailInvalid);
        }

        [Fact]
        public void Update_WithoutId_Fails()
        {
            var result = new CongregationUserUpdateDTOValidator().Validate(new CongregationUserUpdateDTO { CongregationId = 3, FirstName = "Maria", LastName = "Lopez", Email = "maria@example.org" });

            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationUserMessages.UserIdRequired);
        }

        [Fact]
        public void Update_Valid_Passes()
        {
            Assert.True(new CongregationUserUpdateDTOValidator().Validate(new CongregationUserUpdateDTO { Id = 7, CongregationId = 3, FirstName = "Maria", LastName = "Lopez", Email = "maria@example.org" }).IsValid);
        }

        [Fact]
        public void Update_StatusOmitted_IsValidAndStaysUnknownSoNothingIsReactivated()
        {
            var input = new CongregationUserUpdateDTO { Id = 7, CongregationId = 3, FirstName = "Maria", LastName = "Lopez", Email = "maria@example.org" };

            Assert.Null(input.IsActive);
            Assert.True(new CongregationUserUpdateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0, 3, false)]
        [InlineData(7, 0, false)]
        [InlineData(7, 3, true)]
        public void Key_NeedsAnAccountAndACongregation(int id, int congregationId, bool valid)
        {
            Assert.Equal(valid, new CongregationUserKeyDTOValidator().Validate(new CongregationUserKeyDTO { Id = id, CongregationId = congregationId }).IsValid);
        }

        [Theory]
        [InlineData("N3w!Password", "N3w!Password", true)]
        [InlineData("N3w!Password", "Other!Pass1", false)]
        [InlineData("weak", "weak", false)]
        public void Reset_PasswordRules(string password, string confirm, bool valid)
        {
            Assert.Equal(valid, new CongregationUserPasswordDTOValidator().Validate(new CongregationUserPasswordDTO { Id = 7, CongregationId = 3, NewPassword = password, ConfirmPassword = confirm }).IsValid);
        }

        [Theory]
        [InlineData(3, null, true)]
        [InlineData(3, (byte)2, true)]
        [InlineData(3, (byte)9, false)]
        [InlineData(0, null, false)]
        public void Query_CongregationAndRole(int congregationId, byte? role, bool valid)
        {
            Assert.Equal(valid, new CongregationUserQueryDTOValidator().Validate(new CongregationUserQueryDTO { CongregationId = congregationId, Role = role }).IsValid);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)3)]
        [InlineData((byte)255)]
        public void Query_RoleOutOfRange_GivesRoleInvalid(byte role)
        {
            var result = new CongregationUserQueryDTOValidator().Validate(new CongregationUserQueryDTO { CongregationId = 3, Role = role });

            Assert.Equal([CongregationUserMessages.RoleInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(1, Constant.Paging.MinPageSize, true)]
        [InlineData(1, 0, false)]
        [InlineData(1, Constant.Paging.MaxPageSize, true)]
        [InlineData(1, Constant.Paging.MaxPageSize + 1, false)]
        [InlineData(0, 10, false)]
        public void Query_PagingBoundaries(int pageNumber, int pageSize, bool valid)
        {
            Assert.Equal(valid, new CongregationUserQueryDTOValidator().Validate(new CongregationUserQueryDTO { CongregationId = 3, PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Add_ProvinceNotPositive_GivesProvinceIdInvalid(int provinceId)
        {
            var input = ValidAdd();
            input.ProvinceId = provinceId;

            Assert.Equal([CongregationUserMessages.ProvinceIdInvalid], new CongregationUserDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Add_NamesAtTheLimitPassAndOneOverFailsWithTheirMessages()
        {
            var input = ValidAdd();
            input.FirstName = new string('a', CongregationUserLimits.NameMaxLength);
            input.LastName = new string('b', CongregationUserLimits.NameMaxLength);
            Assert.True(new CongregationUserDTOValidator().Validate(input).IsValid);

            input.FirstName = new string('a', CongregationUserLimits.NameMaxLength + 1);
            input.LastName = new string('b', CongregationUserLimits.NameMaxLength + 1);
            string[] messages = [.. new CongregationUserDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(ParishAcutisMessages.FirstNameTooLong, messages);
            Assert.Contains(ParishAcutisMessages.LastNameTooLong, messages);
        }

        [Fact]
        public void Add_EmailAtTheLimitPassesAndOneOverFailsWithEmailTooLong()
        {
            const string domain = "@example.org";
            var input = ValidAdd();
            input.Email = new string('a', AuthenticationLimits.EmailMaxLength - domain.Length) + domain;
            Assert.True(new CongregationUserDTOValidator().Validate(input).IsValid);

            input.Email = new string('a', AuthenticationLimits.EmailMaxLength - domain.Length + 1) + domain;
            Assert.Equal([ParishAcutisMessages.EmailTooLong], new CongregationUserDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, 3)]
        [InlineData(7, 0)]
        [InlineData(-1, 3)]
        [InlineData(7, -1)]
        public void Key_ZeroOrNegativeValues_GiveTheirMessages(int id, int congregationId)
        {
            string[] messages = [.. new CongregationUserKeyDTOValidator().Validate(new CongregationUserKeyDTO { Id = id, CongregationId = congregationId }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([id <= 0 ? CongregationUserMessages.UserIdRequired : CongregationUserMessages.CongregationRequired], messages);
        }

        [Fact]
        public void Update_NamesAtTheLimitPassAndOneOverFails()
        {
            var update = new CongregationUserUpdateDTO { Id = 7, CongregationId = 3, FirstName = new string('a', CongregationUserLimits.NameMaxLength), LastName = "Lopez", Email = "maria@example.org" };
            Assert.True(new CongregationUserUpdateDTOValidator().Validate(update).IsValid);

            update.FirstName = new string('a', CongregationUserLimits.NameMaxLength + 1);
            Assert.Equal([ParishAcutisMessages.FirstNameTooLong], new CongregationUserUpdateDTOValidator().Validate(update).Errors.Select(error => error.ErrorMessage));

            update.FirstName = "Maria";
            update.LastName = new string('b', CongregationUserLimits.NameMaxLength + 1);
            Assert.Equal([ParishAcutisMessages.LastNameTooLong], new CongregationUserUpdateDTOValidator().Validate(update).Errors.Select(error => error.ErrorMessage));
        }
    }
}
