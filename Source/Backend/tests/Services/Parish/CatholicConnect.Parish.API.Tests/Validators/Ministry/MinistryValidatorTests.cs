namespace CatholicConnect.Parish.API.Tests.Validators.Ministry
{
    /// <summary>
    /// Tests for the ministry validators: a valid ministry, update, query and member pass, and each failing rule gives its catalog message (the name, the
    /// establishment date, the texts, the ids, the member type, the person, the role, the joining date, the status and the exit date rules).
    /// </summary>
    public class MinistryValidatorTests
    {
        [Fact]
        public void MemberQuery_AMinistry_IsValid()
        {
            Assert.True(new MinistryMemberQueryDTOValidator().Validate(new MinistryMemberQueryDTO { MinistryId = 3 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void MemberQuery_NoMinistry_GivesTheMinistryMessage(int ministryId)
        {
            var errors = new MinistryMemberQueryDTOValidator().Validate(new MinistryMemberQueryDTO { MinistryId = ministryId }).Errors;

            Assert.Equal(ParishMessages.MinistryInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void MemberQuery_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new MinistryMemberQueryDTOValidator().Validate(new MinistryMemberQueryDTO { MinistryId = 3, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        private static MinistryDTO Ministry()
        {
            return new MinistryDTO { Name = "Pastoral Council", EstablishedOn = new DateTime(2010, 1, 1), IsActive = true };
        }

        private static MinistryMemberDTO Member()
        {
            return new MinistryMemberDTO { MinistryId = 3, PersonType = InstitutionPersonType.Member, PersonId = 8, ManagementRoleId = 1, DateFrom = new DateTime(2011, 1, 1), Status = MinistryMemberStatus.Active };
        }

        private static string[] Messages(MinistryDTO input)
        {
            return [.. new MinistryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(MinistryMemberDTO input)
        {
            return [.. new MinistryMemberDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Ministry_Valid_IsValid()
        {
            Assert.Empty(Messages(Ministry()));
        }

        [Fact]
        public void Ministry_NoNameNoDate_GivesTheirMessages()
        {
            var input = Ministry();
            input.Name = string.Empty;
            input.EstablishedOn = null;

            Assert.Equal([ParishMessages.MinistryNameRequired, ParishMessages.EstablishmentDateRequired], Messages(input));
        }

        [Fact]
        public void Ministry_TooLongAndFuture_GiveTheirMessages()
        {
            var input = Ministry();
            input.Name = new string('a', MinistryLimits.NameMaxLength + 1);
            input.EstablishedOn = DateTime.UtcNow.AddDays(3);
            input.Vision = new string('a', MinistryLimits.TextMaxLength + 1);
            input.Mission = new string('a', MinistryLimits.TextMaxLength + 1);
            input.Description = new string('a', MinistryLimits.TextMaxLength + 1);

            Assert.Equal([ParishMessages.MinistryNameTooLong, ParishMessages.EstablishmentDateInFuture, ParishMessages.VisionTooLong, ParishMessages.MissionTooLong, ParishMessages.DescriptionTooLong], Messages(input));
        }

        [Fact]
        public void Ministry_AtTheColumnSizes_IsValid()
        {
            var input = Ministry();
            input.Name = new string('a', MinistryLimits.NameMaxLength);
            input.Description = new string('a', MinistryLimits.TextMaxLength);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_NoId_GivesTheMinistryMessage()
        {
            var errors = new MinistryUpdateDTOValidator().Validate(new MinistryUpdateDTO { Name = "A", EstablishedOn = new DateTime(2010, 1, 1) }).Errors;

            Assert.Equal(ParishMessages.MinistryInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new MinistryQueryDTOValidator().Validate(new MinistryQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.True(new MinistryQueryDTOValidator().Validate(new MinistryQueryDTO()).IsValid);
        }

        [Fact]
        public void Member_Valid_IsValid()
        {
            Assert.Empty(Messages(Member()));
        }

        [Fact]
        public void Member_ExitWithADate_IsValid()
        {
            var input = Member();
            input.Status = MinistryMemberStatus.Exit;
            input.DateTo = new DateTime(2015, 6, 30);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Member_NoPersonRoleOrDate_GiveTheirMessages()
        {
            var input = Member();
            input.PersonType = 7;
            input.PersonId = 0;
            input.ManagementRoleId = 0;
            input.DateFrom = null;
            input.MinistryId = 0;

            Assert.Equal([ParishMessages.PersonTypeInvalid, ParishMessages.PersonRequired, ParishMessages.ManagementRoleRequired, ParishMessages.JoiningDateRequired, ParishMessages.MinistryInvalid], Messages(input));
        }

        [Fact]
        public void Member_ExitWithoutADate_GivesTheExitDateRequiredMessage()
        {
            var input = Member();
            input.Status = MinistryMemberStatus.Exit;

            Assert.Equal([ParishMessages.ExitDateRequired], Messages(input));
        }

        [Fact]
        public void Member_ADateWithoutExit_GivesTheNotAllowedMessage()
        {
            var input = Member();
            input.DateTo = new DateTime(2015, 6, 30);

            Assert.Equal([ParishMessages.ExitDateNotAllowed], Messages(input));
        }

        [Fact]
        public void Member_ExitDateInTheFuture_GivesTheExitDateInFutureMessage()
        {
            var input = Member();
            input.Status = MinistryMemberStatus.Exit;
            input.DateTo = DateTime.UtcNow.AddDays(3);

            Assert.Equal([ParishMessages.ExitDateInFuture], Messages(input));
        }

        [Fact]
        public void Member_ExitBeforeJoiningAndJoiningInTheFuture_GiveTheirMessages()
        {
            var early = Member();
            early.Status = MinistryMemberStatus.Exit;
            early.DateTo = new DateTime(2010, 12, 31);
            var future = Member();
            future.DateFrom = DateTime.UtcNow.AddDays(3);

            Assert.Equal([ParishMessages.ExitBeforeJoining], Messages(early));
            Assert.Equal([ParishMessages.JoiningDateInFuture], Messages(future));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)4)]
        public void Member_StatusOutOfRange_GivesTheStatusMessage(byte status)
        {
            var input = Member();
            input.Status = status;

            Assert.Equal([ParishMessages.RequestStatusInvalid], Messages(input));
        }

        [Fact]
        public void MemberUpdate_NoId_GivesTheMemberMessage()
        {
            var input = new MinistryMemberUpdateDTO { PersonType = InstitutionPersonType.Pastor, PersonId = 4, ManagementRoleId = 2, DateFrom = new DateTime(2011, 1, 1), Status = MinistryMemberStatus.Inactive };

            Assert.Equal(ParishMessages.MinistryMemberInvalid, Assert.Single(new MinistryMemberUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }
    }
}
