namespace CatholicConnect.Event.API.Tests.Validators.Contact
{
    /// <summary>
    /// Tests for the contact and contact query validators (decision P7-9): each rule with a valid value and each failing value with its message.
    /// </summary>
    public class ContactValidatorTests
    {
        private static ContactDTO Valid()
        {
            return new ContactDTO { FirstName = "Ann-Marie", LastName = "O'Brien Jr.", CategoryId = 5, EventId = 12, Company = "Acme", JobTitle = "Chef", Email = "ann@example.com", Phone = "+91 (98765) 432-10", Notes = "Caterer" };
        }

        private static string[] Messages(ContactDTO input)
        {
            return [.. new ContactDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Contact_Valid_HasNoError()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Contact_NoLastName_IsValid()
        {
            var input = Valid();
            input.LastName = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Contact_FirstNameMissing_FailsWithFirstNameRequired()
        {
            var input = Valid();
            input.FirstName = string.Empty;

            Assert.Equal([EventMessages.ContactFirstNameRequired], Messages(input));
        }

        [Fact]
        public void Contact_FirstNameWithDigits_FailsWithNameInvalid()
        {
            var input = Valid();
            input.FirstName = "Ann2";

            Assert.Equal([EventMessages.ContactNameInvalid], Messages(input));
        }

        [Fact]
        public void Contact_LastNameOf51_FailsWithLastNameTooLong()
        {
            var input = Valid();
            input.LastName = new string('b', ContactLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.ContactLastNameTooLong], Messages(input));
        }

        [Fact]
        public void Contact_NoCategory_FailsWithCategoryRequired()
        {
            var input = Valid();
            input.CategoryId = 0;

            Assert.Equal([EventMessages.OperationsCategoryRequired], Messages(input));
        }

        [Fact]
        public void Contact_CompanyMissing_FailsWithCompanyRequired()
        {
            var input = Valid();
            input.Company = string.Empty;

            Assert.Equal([EventMessages.ContactCompanyRequired], Messages(input));
        }

        [Fact]
        public void Contact_JobTitleOf51_FailsWithJobTitleRequired()
        {
            var input = Valid();
            input.JobTitle = new string('j', ContactLimits.JobTitleMaxLength + 1);

            Assert.Equal([EventMessages.ContactJobTitleRequired], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        public void Contact_EmailMissingOrInvalid_FailsWithEmailInvalid(string email)
        {
            var input = Valid();
            input.Email = email;

            Assert.Equal([EventMessages.ContactEmailInvalid], Messages(input));
        }

        [Theory]
        [InlineData("98765")]
        [InlineData("1234567890123456")]
        [InlineData("98765x43210")]
        [InlineData("")]
        public void Contact_PhoneWithoutTenToFifteenDigits_FailsWithPhoneInvalid(string phone)
        {
            var input = Valid();
            input.Phone = phone;

            Assert.Equal([EventMessages.ContactPhoneInvalid], Messages(input));
        }

        [Fact]
        public void Contact_NotesOf501_FailsWithNotesTooLong()
        {
            var input = Valid();
            input.Notes = new string('n', ContactLimits.NotesMaxLength + 1);

            Assert.Equal([EventMessages.OperationsNotesTooLong], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Contact_EventMissingOrNotPositive_FailsWithEventRequired(int eventId)
        {
            var input = Valid();
            input.EventId = eventId;

            Assert.Equal([EventMessages.EventIdRequired], Messages(input));
        }

        [Fact]
        public void Query_WithEventFilter_IsValid()
        {
            Assert.True(new ContactQueryDTOValidator().Validate(new ContactQueryDTO { EventId = 12 }).IsValid);
        }

        [Fact]
        public void Query_DefaultPaging_IsValid()
        {
            Assert.True(new ContactQueryDTOValidator().Validate(new ContactQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageZero_IsNotValid()
        {
            Assert.False(new ContactQueryDTOValidator().Validate(new ContactQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
