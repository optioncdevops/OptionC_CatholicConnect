namespace CatholicConnect.Donor.API.Tests.Validators.Group
{
    /// <summary>
    /// Tests for the group validators (<see cref="GroupCreateDTOValidator"/>, <see cref="GroupUpdateDTOValidator"/>,
    /// <see cref="GroupQueryDTOValidator"/>, <see cref="GroupIdDTOValidator"/>, <see cref="GroupRespondDTOValidator"/>,
    /// <see cref="GroupInviteDTOValidator"/>, <see cref="GroupMembersDTOValidator"/>): a valid input passes and each failing rule gives its
    /// catalog message.
    /// </summary>
    public class GroupValidatorTests
    {
        [Fact]
        public void Create_ValidInput_IsValid()
        {
            Assert.True(new GroupCreateDTOValidator().Validate(new GroupCreateDTO { GroupName = "Family", Purpose = "Christmas", IsFamilyGroup = true }).IsValid);
        }

        [Theory]
        [InlineData("", "Christmas", DonorMessages.GroupNameRequired)]
        [InlineData("Family", "", DonorMessages.PurposeRequired)]
        public void Create_MissingField_FailsWithTheMessage(string name, string purpose, string message)
        {
            Assert.Equal(message, Assert.Single(new GroupCreateDTOValidator().Validate(new GroupCreateDTO { GroupName = name, Purpose = purpose }).Errors).ErrorMessage);
        }

        [Fact]
        public void Create_TooLong_FailsWithTheColumnLimits()
        {
            var input = new GroupCreateDTO { GroupName = new string('a', GroupLimits.NameMaxLength + 1), Purpose = new string('b', GroupLimits.PurposeMaxLength + 1) };

            var messages = new GroupCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([DonorMessages.GroupNameTooLong, DonorMessages.PurposeTooLong], messages);
        }

        [Fact]
        public void Update_NoGroup_FailsWithGroupRequired()
        {
            var input = new GroupUpdateDTO { GroupName = "Family", Purpose = "Christmas" };

            Assert.Equal(DonorMessages.GroupRequired, Assert.Single(new GroupUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
            input.GroupId = 9;
            Assert.True(new GroupUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_Fails()
        {
            Assert.False(new GroupQueryDTOValidator().Validate(new GroupQueryDTO { PageSize = 1000 }).IsValid);
            Assert.True(new GroupQueryDTOValidator().Validate(new GroupQueryDTO()).IsValid);
        }

        [Fact]
        public void IdAndRespond_NoGroup_FailWithGroupRequired()
        {
            Assert.Equal(DonorMessages.GroupRequired, Assert.Single(new GroupIdDTOValidator().Validate(new GroupIdDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.GroupRequired, Assert.Single(new GroupRespondDTOValidator().Validate(new GroupRespondDTO()).Errors).ErrorMessage);
        }

        [Fact]
        public void Invite_ValidInput_IsValid()
        {
            Assert.True(new GroupInviteDTOValidator().Validate(new GroupInviteDTO { GroupId = 9, Emails = ["a@example.org", "b@example.org"] }).IsValid);
        }

        [Fact]
        public void Invite_ListRules_FailWithTheMessages()
        {
            Assert.Equal(DonorMessages.InviteEmailsRequired, Assert.Single(new GroupInviteDTOValidator().Validate(new GroupInviteDTO { GroupId = 9 }).Errors).ErrorMessage);
            var tooMany = new GroupInviteDTO { GroupId = 9, Emails = [.. Enumerable.Range(1, GroupLimits.InviteMax + 1).Select(n => $"user{n}@example.org")] };
            Assert.Equal(DonorMessages.InviteEmailsTooMany, Assert.Single(new GroupInviteDTOValidator().Validate(tooMany).Errors).ErrorMessage);
            var twice = new GroupInviteDTO { GroupId = 9, Emails = ["a@example.org", "A@Example.org"] };
            Assert.Equal(DonorMessages.InviteEmailsDuplicate, Assert.Single(new GroupInviteDTOValidator().Validate(twice).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("", DonorMessages.EmailRequired)]
        [InlineData("nope", DonorMessages.EmailInvalid)]
        [InlineData("member@example", DonorMessages.EmailInvalid)]
        public void Invite_InvalidEmail_FailsWithTheMessage(string email, string message)
        {
            Assert.Equal(message, Assert.Single(new GroupInviteDTOValidator().Validate(new GroupInviteDTO { GroupId = 9, Emails = [email] }).Errors).ErrorMessage);
        }

        [Fact]
        public void Invite_EmailLongerThanTheColumn_Fails()
        {
            string email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org";

            Assert.Equal(DonorMessages.EmailTooLong, Assert.Single(new GroupInviteDTOValidator().Validate(new GroupInviteDTO { GroupId = 9, Emails = [email] }).Errors).ErrorMessage);
        }

        [Fact]
        public void Members_ValidInput_IsValid()
        {
            var input = new GroupMembersDTO { GroupId = 9, Members = [new GroupMemberUpdateItemDTO { MemberId = 1, IsGroupAdmin = true, RelationType = GroupLimits.RelationMother }, new GroupMemberUpdateItemDTO { MemberId = 2 }] };

            Assert.True(new GroupMembersDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Members_Rules_FailWithTheMessages()
        {
            Assert.Equal(DonorMessages.MembersRequired, Assert.Single(new GroupMembersDTOValidator().Validate(new GroupMembersDTO { GroupId = 9 }).Errors).ErrorMessage);
            var twice = new GroupMembersDTO { GroupId = 9, Members = [new GroupMemberUpdateItemDTO { MemberId = 1 }, new GroupMemberUpdateItemDTO { MemberId = 1 }] };
            Assert.Equal(DonorMessages.MembersDuplicate, Assert.Single(new GroupMembersDTOValidator().Validate(twice).Errors).ErrorMessage);
            var relation = new GroupMembersDTO { GroupId = 9, Members = [new GroupMemberUpdateItemDTO { MemberId = 1, RelationType = 121 }] };
            Assert.Equal(DonorMessages.RelationTypeInvalid, Assert.Single(new GroupMembersDTOValidator().Validate(relation).Errors).ErrorMessage);
            var noMember = new GroupMembersDTO { GroupId = 9, Members = [new GroupMemberUpdateItemDTO()] };
            Assert.Equal(DonorMessages.MemberRequired, Assert.Single(new GroupMembersDTOValidator().Validate(noMember).Errors).ErrorMessage);
        }
    }
}
