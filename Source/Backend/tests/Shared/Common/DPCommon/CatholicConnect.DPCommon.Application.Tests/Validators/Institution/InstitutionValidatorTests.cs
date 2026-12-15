namespace CatholicConnect.DPCommon.Application.Tests.Validators.Institution
{
    /// <summary>
    /// Tests for the institution form validators (<see cref="InstitutionDTOValidator"/>, <see cref="InstitutionUpdateDTOValidator"/>, <see cref="InstitutionSimilarQueryDTOValidator"/>,
    /// <see cref="InstitutionCloseDTOValidator"/>, <see cref="InstitutionParishDTOValidator"/>, <see cref="InstitutionParishEndDTOValidator"/>, <see cref="InstitutionImportDTOValidator"/>):
    /// a valid form passes and each rule refuses with its catalog message.
    /// </summary>
    public class InstitutionValidatorTests
    {
        private static InstitutionDTO ValidAdd()
        {
            return new InstitutionDTO { Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = (byte)InstitutionSponsorKind.Diocese };
        }

        [Fact]
        public void Add_Valid_Passes()
        {
            Assert.True(new InstitutionDTOValidator().Validate(ValidAdd()).IsValid);
            var withAdmin = ValidAdd();
            withAdmin.AdminFirstName = "Anna";
            withAdmin.AdminLastName = "Joseph";
            withAdmin.AdminEmail = "anna@example.org";
            Assert.True(new InstitutionDTOValidator().Validate(withAdmin).IsValid);
        }

        [Fact]
        public void Add_EmptyName_FailsWithRequired()
        {
            var input = ValidAdd();
            input.Name = " ";

            Assert.Equal(DPCommonMessages.InstitutionNameRequired, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Add_LongNameAndCode_Fail()
        {
            var input = ValidAdd();
            input.Name = new string('a', InstitutionRegisterLimits.NameMaxLength + 1);
            input.Code = new string('a', InstitutionRegisterLimits.CodeMaxLength + 1);

            var messages = new InstitutionDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DPCommonMessages.InstitutionNameTooLong, messages);
            Assert.Contains(DPCommonMessages.InstitutionCodeTooLong, messages);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Add_OwnerKindUnknown_Fails(byte kind)
        {
            var input = ValidAdd();
            input.SponsorKind = kind;

            Assert.Equal(DPCommonMessages.InstitutionOwnerInvalid, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void Add_ParishOrCongregationKindWithoutOwner_Fails(byte kind)
        {
            var input = ValidAdd();
            input.SponsorKind = kind;

            Assert.Equal(DPCommonMessages.InstitutionOwnerInvalid, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Add_ParishKindWithOwnerParish_Passes()
        {
            var input = ValidAdd();
            input.SponsorKind = (byte)InstitutionSponsorKind.Parish;
            input.SponsorParishId = 12;

            Assert.True(new InstitutionDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_CongregationKindWithOwnerPresence_Passes()
        {
            var input = ValidAdd();
            input.SponsorKind = (byte)InstitutionSponsorKind.Congregation;
            input.SponsorPresenceId = 4;

            Assert.True(new InstitutionDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_NoType_Fails()
        {
            var input = ValidAdd();
            input.InstitutionTypeId = 0;

            Assert.Equal(DPCommonMessages.InstitutionTypeRequired, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Add_IndependentWithoutRecognition_Fails()
        {
            var input = ValidAdd();
            input.SponsorKind = (byte)InstitutionSponsorKind.IndependentCatholic;

            Assert.Equal(DPCommonMessages.InstitutionRecognitionRequired, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Add_FutureEstablishedOn_Fails()
        {
            var input = ValidAdd();
            input.EstablishedOn = DateTime.UtcNow.AddDays(30);

            Assert.Equal(DPCommonMessages.InstitutionEstablishedOnInFuture, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Add_AdminEmailWithoutNames_Fails()
        {
            var input = ValidAdd();
            input.AdminEmail = "anna@example.org";

            var messages = new InstitutionDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Equal(2, messages.Count);
            Assert.All(messages, message => Assert.Equal(DPCommonMessages.InstitutionAdminNameRequired, message));
        }

        /// <summary>An Admin name without the Admin's e-mail is refused, so the first Admin is never dropped without a word.</summary>
        /// <param name="firstName">The first name sent.</param>
        /// <param name="lastName">The last name sent.</param>
        [Theory]
        [InlineData("Anna", null)]
        [InlineData(null, "Lee")]
        [InlineData("Anna", "Lee")]
        public void Add_AdminNameWithoutEmail_Fails(string? firstName, string? lastName)
        {
            var input = ValidAdd();
            input.AdminFirstName = firstName;
            input.AdminLastName = lastName;
            input.AdminEmail = null;

            Assert.Equal(DPCommonMessages.InstitutionAdminEmailRequired, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Add_InvalidAdminEmail_Fails()
        {
            var input = ValidAdd();
            input.AdminFirstName = "Anna";
            input.AdminLastName = "Joseph";
            input.AdminEmail = "anna";

            Assert.Equal(DPCommonMessages.EmailInvalid, Assert.Single(new InstitutionDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_NoId_Fails()
        {
            var input = new InstitutionUpdateDTO { Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = (byte)InstitutionSponsorKind.Diocese };

            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(new InstitutionUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
            input.Id = 4;
            Assert.True(new InstitutionUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Similar_EmptyName_Fails()
        {
            Assert.Equal(DPCommonMessages.InstitutionSimilarNameRequired, Assert.Single(new InstitutionSimilarQueryDTOValidator().Validate(new InstitutionSimilarQueryDTO()).Errors).ErrorMessage);
            Assert.True(new InstitutionSimilarQueryDTOValidator().Validate(new InstitutionSimilarQueryDTO { Name = "St Mary" }).IsValid);
        }

        [Fact]
        public void Close_Rules()
        {
            var validator = new InstitutionCloseDTOValidator();

            Assert.True(validator.Validate(new InstitutionCloseDTO { Id = 4, ClosedOn = DateTime.UtcNow.Date }).IsValid);
            Assert.Equal(DPCommonMessages.InstitutionClosedOnRequired, Assert.Single(validator.Validate(new InstitutionCloseDTO { Id = 4 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.InstitutionClosedOnInFuture, Assert.Single(validator.Validate(new InstitutionCloseDTO { Id = 4, ClosedOn = DateTime.UtcNow.AddDays(30) }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.InstitutionClosedReasonTooLong, Assert.Single(validator.Validate(new InstitutionCloseDTO { Id = 4, ClosedOn = DateTime.UtcNow.Date, ClosedReason = new string('a', InstitutionRegisterLimits.ClosedReasonMaxLength + 1) }).Errors).ErrorMessage);
        }

        [Fact]
        public void SupportingParish_Rules()
        {
            var validator = new InstitutionParishDTOValidator();

            Assert.True(validator.Validate(new InstitutionParishDTO { InstitutionId = 4, ParishId = 7, StartedOn = DateTime.UtcNow.Date }).IsValid);
            Assert.Equal(DPCommonMessages.ParishRequired, Assert.Single(validator.Validate(new InstitutionParishDTO { InstitutionId = 4, StartedOn = DateTime.UtcNow.Date }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.SupportStartedOnRequired, Assert.Single(validator.Validate(new InstitutionParishDTO { InstitutionId = 4, ParishId = 7 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.SupportNotesTooLong, Assert.Single(validator.Validate(new InstitutionParishDTO { InstitutionId = 4, ParishId = 7, StartedOn = DateTime.UtcNow.Date, Notes = new string('a', InstitutionRegisterLimits.NotesMaxLength + 1) }).Errors).ErrorMessage);
        }

        [Fact]
        public void EndSupport_Rules()
        {
            var validator = new InstitutionParishEndDTOValidator();

            Assert.True(validator.Validate(new InstitutionParishEndDTO { Id = 9, EndedOn = DateTime.UtcNow.Date }).IsValid);
            Assert.Equal(DPCommonMessages.SupportEndedOnRequired, Assert.Single(validator.Validate(new InstitutionParishEndDTO { Id = 9 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.SupportEndedOnInFuture, Assert.Single(validator.Validate(new InstitutionParishEndDTO { Id = 9, EndedOn = DateTime.UtcNow.AddDays(30) }).Errors).ErrorMessage);
        }

        [Fact]
        public void Import_NoFile_Fails()
        {
            Assert.Equal(DPCommonMessages.ImportFileRequired, Assert.Single(new InstitutionImportDTOValidator().Validate(new InstitutionImportDTO()).Errors).ErrorMessage);
        }
    }
}
