namespace CatholicConnect.Seminary.API.Tests.Validators.Staff
{
    /// <summary>
    /// Tests for the Staff And Rights validators: a valid form passes and each failing rule (role, groups, dates, password, User Rights ticks) answers its message.
    /// </summary>
    public class StaffValidatorTests
    {
        private static StaffDTO Staff()
        {
            return new StaffDTO { FirstName = "Ann", LastName = "Lee", Email = "ann@stmary.org", IsFormator = true, StartDate = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc) };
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
            input.IsFormator = false;

            Assert.Contains(SeminaryMessages.RoleRequired, Messages(new StaffDTOValidator(), input));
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
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new StaffUpdateDTOValidator(), new StaffUpdateDTO { FirstName = "Ann", LastName = "Lee", IsFaculty = true }));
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
