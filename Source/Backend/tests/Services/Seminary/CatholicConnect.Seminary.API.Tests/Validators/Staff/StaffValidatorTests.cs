namespace CatholicConnect.Seminary.API.Tests.Validators.Staff
{
    /// <summary>
    /// Tests for the Staff And Rights validators: a valid form passes and each failing rule (role, groups, dates, password, User Rights ticks) answers its message.
    /// </summary>
    public class StaffValidatorTests
    {
        private static StaffDTO Staff()
        {
            return new StaffDTO { FirstName = "Ann", LastName = "Lee", Email = "ann@stmary.org", RoleIds = [2], CountryId = 1, StateId = 5, StartDate = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc) };
        }

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void Staff_ValidForm_Passes()
        {
            Assert.True(new StaffDTOValidator().Validate(Staff()).IsValid);
        }

        [Fact]
        public void Staff_NoRole_IsRefused()
        {
            var input = Staff();
            input.RoleIds = [];

            Assert.Contains(SeminaryMessages.RoleRequired, Messages(new StaffDTOValidator(), input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(-1)]
        public void Staff_RoleNumberOutsideTheList_IsRefused(int role)
        {
            var input = Staff();
            input.RoleIds = [role];

            Assert.Contains(SeminaryMessages.RoleRequired, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_SameRoleTwice_IsRefused()
        {
            var input = Staff();
            input.RoleIds = [2, 2];

            Assert.Contains(SeminaryMessages.RoleRequired, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_SeveralRoles_Pass()
        {
            var input = Staff();
            input.RoleIds = [2, 3];

            Assert.True(new StaffDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Staff_AdminWithGroups_Passes()
        {
            var input = Staff();
            input.RoleIds = [1];
            input.HasAdministration = true;

            Assert.True(new StaffDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Staff_AllDetails_Pass()
        {
            var input = Staff();
            input.PrefixId = 1;
            input.MiddleName = "Q";
            input.Gender = 1;
            input.DateOfBirth = new DateTime(1980, 5, 6, 0, 0, 0, DateTimeKind.Utc);
            input.ContactEmail = "contact@stmary.org";
            input.AddressLine1 = "1 Main Street";
            input.City = "Town";
            input.CountryId = 1;
            input.StateId = 5;
            input.ZipCode = "12345-6789";
            input.MailingSameAsAddress = false;
            input.MailingCountryId = 1;
            input.MailingStateId = 6;
            input.MailingZipCode = "54321";
            input.Notes = "Teaches Latin.";

            Assert.True(new StaffDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Staff_NoCountry_IsRefused()
        {
            var input = Staff();
            input.CountryId = null;

            Assert.Contains(SeminaryMessages.CountryRequired, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_NoState_IsRefused()
        {
            var input = Staff();
            input.StateId = null;

            Assert.Contains(SeminaryMessages.StateRequired, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_SeparateMailingAddressWithoutCountryAndState_IsRefused()
        {
            var input = Staff();
            input.MailingSameAsAddress = false;

            var messages = Messages(new StaffDTOValidator(), input).ToList();

            Assert.Contains(SeminaryMessages.CountryRequired, messages);
            Assert.Contains(SeminaryMessages.StateRequired, messages);
        }

        [Fact]
        public void Staff_FutureBirthDate_IsRefused()
        {
            var input = Staff();
            input.DateOfBirth = DateTime.UtcNow.Date.AddDays(2);

            Assert.Contains(SeminaryMessages.DateOfBirthInFuture, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_GenderOutsideTheList_IsRefused()
        {
            var input = Staff();
            input.Gender = 2;

            Assert.Contains(SeminaryMessages.GenderInvalid, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_BadContactEmail_IsRefused()
        {
            var input = Staff();
            input.ContactEmail = "not-an-email";

            Assert.Contains(SeminaryMessages.EmailInvalid, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_UnitedStatesZipThatIsNotFiveDigits_IsRefused()
        {
            var input = Staff();
            input.CountryId = SetupLimits.UnitedStatesCountryId;
            input.ZipCode = "123";

            Assert.Contains(SeminaryMessages.ZipInvalidUnitedStates, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_MailingZipIsIgnoredWhileTheMailingAddressIsTheAddress()
        {
            var input = Staff();
            input.MailingSameAsAddress = true;
            input.MailingCountryId = SetupLimits.UnitedStatesCountryId;
            input.MailingZipCode = "123";

            Assert.True(new StaffDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Staff_NotesTooLong_AreRefused()
        {
            var input = Staff();
            input.Notes = new string('n', SetupLimits.StaffNotesMaxLength + 1);

            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void StaffUpdate_NoEmail_IsRefused()
        {
            var input = new StaffUpdateDTO { Id = 5, FirstName = "Ann", LastName = "Lee", RoleIds = [2], CountryId = 1, StateId = 5, StartDate = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc) };

            Assert.Contains(SeminaryMessages.EmailRequired, Messages(new StaffUpdateDTOValidator(), input));
        }

        [Fact]
        public void StaffUpdate_ChangedEmail_Passes()
        {
            var input = new StaffUpdateDTO { Id = 5, FirstName = "Ann", LastName = "Lee", Email = "ann.new@stmary.org", RoleIds = [2], CountryId = 1, StateId = 5, StartDate = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc) };

            Assert.True(new StaffUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void StaffActive_NoStaffMember_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new StaffActiveDTOValidator(), new StaffActiveDTO()));
        }

        [Fact]
        public void StaffActive_StaffMemberNamed_Passes()
        {
            Assert.True(new StaffActiveDTOValidator().Validate(new StaffActiveDTO { Id = 5, IsActive = false }).IsValid);
        }

        [Fact]
        public void StaffPhoto_NoFile_IsRefused()
        {
            Assert.Contains(SeminaryMessages.PhotoRequired, Messages(new StaffPhotoDTOValidator(), new StaffPhotoDTO { Id = 5 }));
        }

        [Fact]
        public void StaffPhoto_LargerThanOneMegabyte_IsRefused()
        {
            var file = new FormFile(new MemoryStream(new byte[SetupLimits.StaffPhotoMaxBytes + 1]), 0, SetupLimits.StaffPhotoMaxBytes + 1, "file", "p.png");

            Assert.Contains(SeminaryMessages.PhotoTooLarge, Messages(new StaffPhotoDTOValidator(), new StaffPhotoDTO { Id = 5, File = file }));
        }

        [Fact]
        public void StaffPhoto_SmallImage_Passes()
        {
            var file = new FormFile(new MemoryStream(new byte[10]), 0, 10, "file", "p.png");

            Assert.True(new StaffPhotoDTOValidator().Validate(new StaffPhotoDTO { Id = 5, File = file }).IsValid);
        }

        [Fact]
        public void Staff_GroupWithoutAdmin_IsRefused()
        {
            var input = Staff();
            input.HasFormationDecisions = true;

            Assert.Contains(SeminaryMessages.GroupsAdminOnly, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_EndBeforeStart_IsRefused()
        {
            var input = Staff();
            input.EndDate = input.StartDate.AddDays(-1);

            Assert.Contains(SeminaryMessages.EndBeforeStart, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void Staff_WeakPassword_IsRefused()
        {
            var input = Staff();
            input.Password = "weak";

            Assert.Contains(SeminaryMessages.PasswordInvalid, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void StaffPassword_WeakPassword_IsRefused()
        {
            Assert.Contains(SeminaryMessages.PasswordInvalid, Messages(new StaffPasswordDTOValidator(), new StaffPasswordDTO { Id = 1, Password = "password" }));
        }

        [Fact]
        public void StaffUpdate_NoStaffMember_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new StaffUpdateDTOValidator(), new StaffUpdateDTO { FirstName = "Ann", LastName = "Lee", RoleIds = [3] }));
        }

        [Fact]
        public void UserRights_AdministrationMenuTicked_IsRefused()
        {
            var input = new UserRightsDTO { Rows = [new UserRightRowDTO { StaffId = 1, FeatureIds = [1, 12] }] };

            Assert.Contains(SeminaryMessages.RightsInvalid, Messages(new UserRightsDTOValidator(), input));
        }

        [Fact]
        public void UserRights_ReadOnlyMenuNotTicked_IsRefused()
        {
            var input = new UserRightsDTO { Rows = [new UserRightRowDTO { StaffId = 1, FeatureIds = [1], ReadOnlyFeatureIds = [3] }] };

            Assert.Contains(SeminaryMessages.RightsInvalid, Messages(new UserRightsDTOValidator(), input));
        }

        [Fact]
        public void UserRights_ValidMatrix_Passes()
        {
            var input = new UserRightsDTO { Rows = [new UserRightRowDTO { StaffId = 1, FeatureIds = [1, 3, 5], ReadOnlyFeatureIds = [3] }] };

            Assert.True(new UserRightsDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void StaffQuery_PageSizeTooLarge_IsRefused()
        {
            Assert.NotEmpty(Messages(new StaffQueryDTOValidator(), new StaffQueryDTO { PageSize = 1000 }));
        }
    }
}
