namespace CatholicConnect.Parish.API.Tests.Validators.InstitutionMember
{
    /// <summary>
    /// Tests for <see cref="InstitutionMemberDTOValidator"/>, <see cref="InstitutionMemberUpdateDTOValidator"/> and <see cref="PersonSearchQueryDTOValidator"/>:
    /// a valid dialog passes and each failing rule gives its catalog message (the member types, the person, the role and the dates).
    /// </summary>
    public class InstitutionMemberValidatorTests
    {
        private static readonly DateTime _past = new(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static InstitutionMemberDTO Member()
        {
            return new InstitutionMemberDTO { InstitutionId = 5, PersonType = InstitutionPersonType.Member, PersonId = 9, ManagementRoleId = 2, DateFrom = _past };
        }

        private static string[] Messages(InstitutionMemberDTO input)
        {
            return [.. new InstitutionMemberDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Member_ValidDialog_IsValid()
        {
            Assert.Empty(Messages(Member()));
        }

        [Theory]
        [InlineData(InstitutionPersonType.Pastor)]
        [InlineData(InstitutionPersonType.ReligiousMan)]
        [InlineData(InstitutionPersonType.ReligiousWoman)]
        [InlineData(InstitutionPersonType.Member)]
        public void Member_EveryPersonTypeOfTheList_IsValid(int personType)
        {
            var input = Member();
            input.PersonType = personType;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(7)]
        [InlineData(35)]
        public void Member_PersonTypeNotOfTheList_FailsWithPersonTypeInvalid(int personType)
        {
            var input = Member();
            input.PersonType = personType;

            Assert.Equal([ParishMessages.PersonTypeInvalid], Messages(input));
        }

        [Fact]
        public void Member_NothingChosen_FailsWithEachRequiredMessage()
        {
            var input = Member();
            input.InstitutionId = 0;
            input.PersonId = 0;
            input.ManagementRoleId = 0;
            input.DateFrom = null;

            Assert.Equal([ParishMessages.PersonRequired, ParishMessages.ManagementRoleRequired, ParishMessages.DateFromRequired, ParishMessages.InstitutionInvalid], Messages(input));
        }

        [Fact]
        public void Member_FutureDates_FailWithTheFutureMessages()
        {
            var input = Member();
            input.DateFrom = DateTime.UtcNow.AddDays(30);

            Assert.Equal([ParishMessages.DateFromInFuture], Messages(input));
        }

        [Fact]
        public void Member_FutureDateTo_FailsWithDateToInFuture()
        {
            var input = Member();
            input.DateTo = DateTime.UtcNow.AddDays(30);

            Assert.Equal([ParishMessages.DateToInFuture], Messages(input));
        }

        [Fact]
        public void Member_DateToBeforeDateFrom_FailsWithDateToBeforeDateFrom()
        {
            var input = Member();
            input.DateTo = _past.AddDays(-1);

            Assert.Equal([ParishMessages.DateToBeforeDateFrom], Messages(input));
        }

        [Fact]
        public void Member_DateToOnOrAfterDateFrom_IsValid()
        {
            var input = Member();
            input.DateTo = _past;
            input.IsActive = false;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_ValidDialog_IsValid()
        {
            var input = new InstitutionMemberUpdateDTO { Id = 3, PersonType = InstitutionPersonType.Pastor, PersonId = 4, ManagementRoleId = 1, DateFrom = _past };

            Assert.True(new InstitutionMemberUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_NoId_FailsWithInstitutionMemberInvalid()
        {
            var input = new InstitutionMemberUpdateDTO { PersonType = InstitutionPersonType.Pastor, PersonId = 4, ManagementRoleId = 1, DateFrom = _past };

            Assert.Equal([ParishMessages.InstitutionMemberInvalid], new InstitutionMemberUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Search_ValidQuery_IsValid()
        {
            Assert.True(new PersonSearchQueryDTOValidator().Validate(new PersonSearchQueryDTO { PersonType = InstitutionPersonType.ReligiousWoman, Search = "Sm" }).IsValid);
        }

        [Fact]
        public void Search_PersonTypeNotOfTheList_FailsWithPersonTypeInvalid()
        {
            Assert.Equal([ParishMessages.PersonTypeInvalid], new PersonSearchQueryDTOValidator().Validate(new PersonSearchQueryDTO { PersonType = 1 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Search_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new PersonSearchQueryDTOValidator().Validate(new PersonSearchQueryDTO { PersonType = InstitutionPersonType.Member, PageSize = 1_000 }).IsValid);
        }
    }
}
