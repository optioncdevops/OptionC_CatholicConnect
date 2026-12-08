namespace CatholicConnect.DPCommon.Application.Tests.Validators.InstitutionInvitation
{
    /// <summary>
    /// Tests for <see cref="InstitutionAdministratorRevokeDTOValidator"/> and <see cref="InstitutionAdministratorReplaceDTOValidator"/> (security review, IN2): a valid body
    /// passes and each rule refuses with its catalog message.
    /// </summary>
    public class InstitutionInvitationValidatorTests
    {
        private static InstitutionAdministratorReplaceDTO ValidReplace()
        {
            return new InstitutionAdministratorReplaceDTO { InstitutionId = 12, AdminFirstName = "Cy", AdminLastName = "New", AdminEmail = "cy@example.org" };
        }

        [Fact]
        public void Revoke_Valid_Passes()
        {
            Assert.True(new InstitutionAdministratorRevokeDTOValidator().Validate(new InstitutionAdministratorRevokeDTO { InstitutionId = 12 }).IsValid);
            Assert.True(new InstitutionAdministratorRevokeDTOValidator().Validate(new InstitutionAdministratorRevokeDTO { InstitutionId = 12, StaffId = 5 }).IsValid);
        }

        [Theory]
        [InlineData(0, null)]
        [InlineData(12, 0)]
        [InlineData(12, -1)]
        public void Revoke_InvalidIds_FailWithSelectionInvalid(int institutionId, int? staffId)
        {
            var result = new InstitutionAdministratorRevokeDTOValidator().Validate(new InstitutionAdministratorRevokeDTO { InstitutionId = institutionId, StaffId = staffId });

            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Replace_Valid_Passes()
        {
            Assert.True(new InstitutionAdministratorReplaceDTOValidator().Validate(ValidReplace()).IsValid);
        }

        [Fact]
        public void Replace_NoInstitution_FailsWithSelectionInvalid()
        {
            var input = ValidReplace();
            input.InstitutionId = 0;

            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(new InstitutionAdministratorReplaceDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(" ", "New", "cy@example.org")]
        [InlineData("Cy", "", "cy@example.org")]
        [InlineData("Cy", "New", " ")]
        public void Replace_MissingField_FailsWithAdminRequired(string firstName, string lastName, string email)
        {
            var input = new InstitutionAdministratorReplaceDTO { InstitutionId = 12, AdminFirstName = firstName, AdminLastName = lastName, AdminEmail = email };

            Assert.Equal(DPCommonMessages.InstitutionAdminRequired, Assert.Single(new InstitutionAdministratorReplaceDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Replace_InvalidEmail_FailsWithEmailInvalid()
        {
            var input = ValidReplace();
            input.AdminEmail = "not-an-email";

            Assert.Equal(DPCommonMessages.EmailInvalid, Assert.Single(new InstitutionAdministratorReplaceDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Replace_NameTooLong_FailsWithTooLong()
        {
            var input = ValidReplace();
            input.AdminLastName = new string('a', InstitutionRegisterLimits.PersonNameMaxLength + 1);

            Assert.Equal(DPCommonMessages.InstitutionAdminNameTooLong, Assert.Single(new InstitutionAdministratorReplaceDTOValidator().Validate(input).Errors).ErrorMessage);
        }
    }
}
