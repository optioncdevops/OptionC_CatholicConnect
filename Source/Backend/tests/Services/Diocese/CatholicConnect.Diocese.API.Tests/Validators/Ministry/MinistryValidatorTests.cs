namespace CatholicConnect.Diocese.API.Tests.Validators.Ministry
{
    /// <summary>
    /// Tests for the ministry validators: the body, the member list, the update identifier, the list query and the person search.
    /// </summary>
    public class MinistryValidatorTests
    {
        private static readonly DateTime _today = DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date;

        private static MinistryMemberDTO Member(int user = 1, int role = 1)
        {
            return new MinistryMemberDTO { UserId = user, ManagementRoleId = role, DateFrom = new DateTime(2005, 1, 1), Status = MinistryLimits.MemberActive };
        }

        private static MinistryDTO Valid()
        {
            return new MinistryDTO { Name = "Pastoral Council", EstablishedOn = new DateTime(2000, 1, 1), Members = [Member(1, 1), Member(2, 8)] };
        }

        [Fact]
        public void Add_CompleteBody_IsValid()
        {
            Assert.True(new MinistryDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_WithoutMembers_IsValid()
        {
            var input = Valid();
            input.Members = null;

            Assert.True(new MinistryDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_EmptyBody_ListsTheRequiredFields()
        {
            var errors = new MinistryDTOValidator().Validate(new MinistryDTO()).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(MinistryDTO.Name) && error.ErrorMessage == DioceseMessages.MinistryNameRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(MinistryDTO.EstablishedOn) && error.ErrorMessage == DioceseMessages.MinistryEstablishedRequired);
        }

        [Fact]
        public void Add_NameLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Name = new string('N', MinistryLimits.NameMaxLength + 1);

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryNameTooLong);
        }

        [Fact]
        public void Add_NameOfExactlyTheColumnLength_IsValid()
        {
            var input = Valid();
            input.Name = new string('N', MinistryLimits.NameMaxLength);

            Assert.True(new MinistryDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_EstablishedInTheFuture_Fails()
        {
            var input = Valid();
            input.EstablishedOn = _today.AddDays(2);

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryEstablishedInFuture);
        }

        [Theory]
        [InlineData("Vision")]
        [InlineData("Mission")]
        [InlineData("Description")]
        public void Add_TextLongerThanTheColumn_Fails(string field)
        {
            var input = Valid();
            string text = new('T', MinistryLimits.TextMaxLength + 1);
            switch (field)
            {
                case "Vision":
                    input.Vision = text;
                    break;
                case "Mission":
                    input.Mission = text;
                    break;
                default:
                    input.Description = text;
                    break;
            }

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.PropertyName == field);
        }

        [Fact]
        public void Add_TooManyMembers_Fails()
        {
            var input = Valid();
            input.Members = [.. Enumerable.Range(1, MinistryLimits.MaxMembers + 1).Select(user => Member(user))];

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMembersTooMany);
        }

        [Fact]
        public void Add_MemberWithoutPersonOrRole_ListsBoth()
        {
            var input = Valid();
            input.Members = [new MinistryMemberDTO { DateFrom = new DateTime(2005, 1, 1) }];

            var errors = new MinistryDTOValidator().Validate(input).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberPersonRequired);
            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberRoleRequired);
            Assert.Equal(2, errors.Count);
        }

        [Fact]
        public void Add_MemberWithoutRole_Fails()
        {
            var input = Valid();
            input.Members = [new MinistryMemberDTO { UserId = 1, DateFrom = new DateTime(2005, 1, 1) }];

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberRoleRequired);
        }

        [Fact]
        public void Add_MemberWithoutJoiningDate_Fails()
        {
            var input = Valid();
            input.Members = [new MinistryMemberDTO { UserId = 1, ManagementRoleId = 1 }];

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberJoinedRequired);
        }

        [Fact]
        public void Add_MemberJoiningInTheFuture_Fails()
        {
            var input = Valid();
            input.EstablishedOn = new DateTime(2000, 1, 1);
            input.Members = [new MinistryMemberDTO { UserId = 1, ManagementRoleId = 1, DateFrom = _today.AddDays(2) }];

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberJoinedInFuture);
        }

        [Fact]
        public void Add_MemberJoiningBeforeTheEstablishmentDate_Fails()
        {
            var input = Valid();
            input.EstablishedOn = new DateTime(2010, 1, 1);

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberJoinedBeforeEstablishedForm);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Add_MemberStatusOutsideOneToThree_Fails(int status)
        {
            var input = Valid();
            input.Members![0].Status = status;

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberStatusInvalid);
        }

        [Fact]
        public void Add_ExitStatusWithoutExitDate_Fails()
        {
            var input = Valid();
            input.Members![0].Status = MinistryLimits.MemberExit;

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberExitMismatch);
        }

        [Fact]
        public void Add_ExitDateWithoutExitStatus_Fails()
        {
            var input = Valid();
            input.Members![0].DateTo = new DateTime(2006, 1, 1);

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberExitMismatch);
        }

        [Fact]
        public void Add_ExitBeforeJoining_Fails()
        {
            var input = Valid();
            input.Members![0].Status = MinistryLimits.MemberExit;
            input.Members[0].DateTo = new DateTime(2004, 1, 1);

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberExitBeforeJoiningForm);
        }

        [Fact]
        public void Add_ExitInTheFuture_Fails()
        {
            var input = Valid();
            input.Members![0].Status = MinistryLimits.MemberExit;
            input.Members[0].DateTo = _today.AddDays(5);

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberExitInFuture);
        }

        [Fact]
        public void Add_ValidExit_IsValid()
        {
            var input = Valid();
            input.Members![0].Status = MinistryLimits.MemberExit;
            input.Members[0].DateTo = new DateTime(2006, 1, 1);

            Assert.True(new MinistryDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_SamePersonInTheSameRoleTwice_Fails()
        {
            var input = Valid();
            input.Members = [Member(1, 1), Member(1, 1)];

            Assert.Contains(new MinistryDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MinistryMemberDuplicateForm);
        }

        [Fact]
        public void Add_SamePersonInTwoRoles_IsValid()
        {
            var input = Valid();
            input.Members = [Member(1, 1), Member(1, 2)];

            Assert.True(new MinistryDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_WithoutId_Fails()
        {
            var input = new MinistryUpdateDTO { Name = "Council", EstablishedOn = new DateTime(2000, 1, 1) };

            Assert.Contains(new MinistryUpdateDTOValidator().Validate(input).Errors, error => error.PropertyName == nameof(MinistryUpdateDTO.Id) && error.ErrorMessage == DioceseMessages.MinistryIdRequired);
        }

        [Fact]
        public void Update_CompleteBody_IsValid()
        {
            var input = new MinistryUpdateDTO { Id = 3, Name = "Council", EstablishedOn = new DateTime(2000, 1, 1), Members = [Member()] };

            Assert.True(new MinistryUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Query_DefaultValues_AreValid()
        {
            Assert.True(new MinistryQueryDTOValidator().Validate(new MinistryQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageSizeAboveTheLimit_Fails()
        {
            Assert.False(new MinistryQueryDTOValidator().Validate(new MinistryQueryDTO { PageSize = 101 }).IsValid);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(MinistryLimits.MaxPersonRows)]
        public void PersonQuery_RowsWithinTheLimits_IsValid(int rows)
        {
            Assert.True(new MinistryPersonQueryDTOValidator().Validate(new MinistryPersonQueryDTO { PageSize = rows }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(MinistryLimits.MaxPersonRows + 1)]
        public void PersonQuery_RowsOutsideTheLimits_Fails(int rows)
        {
            Assert.Contains(new MinistryPersonQueryDTOValidator().Validate(new MinistryPersonQueryDTO { PageSize = rows }).Errors, error => error.ErrorMessage == DioceseMessages.MinistryPersonRowsInvalid);
        }

        [Fact]
        public void PersonQuery_SearchTooLong_Fails()
        {
            var query = new MinistryPersonQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) };

            Assert.False(new MinistryPersonQueryDTOValidator().Validate(query).IsValid);
        }

        /// <summary>
        /// Every plain-text field of a ministry refuses an HTML tag with its own message.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithHtmlTag_EachFailsWithTheHtmlMessage()
        {
            var input = Valid();
            input.Name = "<b>x</b>";
            input.Vision = "<b>x</b>";
            input.Mission = "<b>x</b>";
            input.Description = "<b>x</b>";

            string[] messages = [.. new MinistryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal(["Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.", "Vision Must Not Contain HTML Tags.", "Mission Must Not Contain HTML Tags.", "Description Must Not Contain HTML Tags."], messages);
        }

        /// <summary>
        /// Plain text with punctuation passes the HTML check.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithPunctuation_Pass()
        {
            var input = Valid();
            input.Name = "St. Mary's Sons-Guild";
            input.Vision = "Under 5 < 6 people";
            input.Mission = "Serve";
            input.Description = "Faith & Light";

            Assert.True(new MinistryDTOValidator().Validate(input).IsValid);
        }
    }
}
