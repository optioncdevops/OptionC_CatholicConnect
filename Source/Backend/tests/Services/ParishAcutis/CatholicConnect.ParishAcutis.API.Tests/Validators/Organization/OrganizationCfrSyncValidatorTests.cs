namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Organization
{
    /// <summary>
    /// Tests for the CFR sync validators of the organisations (OrganizationCfrSyncValidators.cs): a positive organisation, at most 50 positive user ids, the paging rules
    /// and a known status tab, with the EDCommon texts Donor shows.
    /// </summary>
    public class OrganizationCfrSyncValidatorTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Organization_NotPositive_FailsWithItsMessage(int organizationId)
        {
            var errors = new OrganizationCfrOrganizationDTOValidator().Validate(new EdCfrOrganizationDTO { OrganizationId = organizationId }).Errors;

            Assert.Equal([EdCommonMessages.CfrSyncOrganizationInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Enable_PositiveOrganization_IsValid()
        {
            Assert.True(new OrganizationCfrEnableDTOValidator().Validate(new EdCfrEnableDTO { OrganizationId = 1040, IsEnabled = true }).IsValid);
        }

        [Fact]
        public void Enable_NoOrganization_FailsWithItsMessage()
        {
            Assert.Equal([EdCommonMessages.CfrSyncOrganizationInvalid], new OrganizationCfrEnableDTOValidator().Validate(new EdCfrEnableDTO()).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(1)]
        [InlineData(2)]
        public void Enable_EventDonorOrNoProduct_IsValid(int? productId)
        {
            Assert.True(new OrganizationCfrEnableDTOValidator().Validate(new EdCfrEnableDTO { OrganizationId = 1040, IsEnabled = true, ProductId = productId }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(-1)]
        public void Enable_UnknownProduct_FailsWithItsMessage(int productId)
        {
            Assert.Equal([EdCommonMessages.CfrSyncProductInvalid], new OrganizationCfrEnableDTOValidator().Validate(new EdCfrEnableDTO { OrganizationId = 1040, IsEnabled = true, ProductId = productId }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Run_NoUserList_IsValid()
        {
            Assert.True(new OrganizationCfrSyncRunDTOValidator().Validate(new EdCfrSyncRunDTO { OrganizationId = 1040 }).IsValid);
        }

        [Fact]
        public void Run_FiftyPositiveUsers_IsValid()
        {
            Assert.True(new OrganizationCfrSyncRunDTOValidator().Validate(new EdCfrSyncRunDTO { OrganizationId = 1040, UserIds = [.. Enumerable.Range(1, 50)] }).IsValid);
        }

        [Fact]
        public void Run_FiftyOneUsers_FailsWithItsMessage()
        {
            var errors = new OrganizationCfrSyncRunDTOValidator().Validate(new EdCfrSyncRunDTO { OrganizationId = 1040, UserIds = [.. Enumerable.Range(1, 51)] }).Errors;

            Assert.Equal([EdCommonMessages.CfrSyncUsersInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Run_UserIdNotPositive_FailsWithItsMessage()
        {
            var errors = new OrganizationCfrSyncRunDTOValidator().Validate(new EdCfrSyncRunDTO { OrganizationId = 1040, UserIds = [5, 0] }).Errors;

            Assert.Equal([EdCommonMessages.CfrSyncUsersInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void List_ValidQuery_IsValid()
        {
            Assert.True(new OrganizationCfrSyncListQueryDTOValidator().Validate(new EdCfrSyncListQueryDTO { OrganizationId = 1040, Status = EdCfrSyncStatusFilter.Failed }).IsValid);
        }

        [Fact]
        public void List_NoOrganization_FailsWithItsMessage()
        {
            var errors = new OrganizationCfrSyncListQueryDTOValidator().Validate(new EdCfrSyncListQueryDTO()).Errors;

            Assert.Equal([EdCommonMessages.CfrSyncOrganizationInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void List_UnknownStatus_FailsWithItsMessage()
        {
            var errors = new OrganizationCfrSyncListQueryDTOValidator().Validate(new EdCfrSyncListQueryDTO { OrganizationId = 1040, Status = (EdCfrSyncStatusFilter)99 }).Errors;

            Assert.Equal([EdCommonMessages.CfrSyncStatusInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void List_PageNumberBelowOne_Fails()
        {
            Assert.False(new OrganizationCfrSyncListQueryDTOValidator().Validate(new EdCfrSyncListQueryDTO { OrganizationId = 1040, PageNumber = 0 }).IsValid);
        }
    }
}
