namespace CatholicConnect.Donor.API.Tests.Validators.CfrSync
{
    /// <summary>
    /// Tests for the CFR sync validators (<see cref="CfrOrganizationDTOValidator"/>, <see cref="CfrEnableDTOValidator"/>): a positive organisation passes and a missing or
    /// negative one gives the catalog message.
    /// </summary>
    public class CfrSyncValidatorTests
    {
        [Fact]
        public void Organization_Positive_IsValid()
        {
            Assert.True(new CfrOrganizationDTOValidator().Validate(new CfrOrganizationDTO { OrganizationId = 1 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Organization_NotPositive_GivesTheCatalogMessage(int organizationId)
        {
            var result = new CfrOrganizationDTOValidator().Validate(new CfrOrganizationDTO { OrganizationId = organizationId });

            Assert.Equal([EDCommonMessages.CfrSyncOrganizationInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Enable_ValidOrganization_IsValidForBothSwitchValues()
        {
            Assert.True(new CfrEnableDTOValidator().Validate(new CfrEnableDTO { OrganizationId = 7, IsEnabled = true }).IsValid);
            Assert.True(new CfrEnableDTOValidator().Validate(new CfrEnableDTO { OrganizationId = 7, IsEnabled = false }).IsValid);
        }

        [Fact]
        public void Enable_MissingOrganization_GivesTheCatalogMessage()
        {
            var result = new CfrEnableDTOValidator().Validate(new CfrEnableDTO { IsEnabled = true });

            Assert.Equal([EDCommonMessages.CfrSyncOrganizationInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Run_NoUsers_IsValid()
        {
            Assert.True(new CfrSyncRunDTOValidator().Validate(new CfrSyncRunDTO { OrganizationId = 3 }).IsValid);
            Assert.True(new CfrSyncRunDTOValidator().Validate(new CfrSyncRunDTO { OrganizationId = 3, UserIds = [] }).IsValid);
        }

        [Fact]
        public void Run_ChosenUsersWithinTheLimit_IsValid()
        {
            var input = new CfrSyncRunDTO { OrganizationId = 3, UserIds = [.. Enumerable.Range(1, CfrSyncLimits.MaxUserIdsPerRun)] };

            Assert.True(new CfrSyncRunDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Run_TooManyUsers_GivesTheCatalogMessage()
        {
            var input = new CfrSyncRunDTO { OrganizationId = 3, UserIds = [.. Enumerable.Range(1, CfrSyncLimits.MaxUserIdsPerRun + 1)] };

            var result = new CfrSyncRunDTOValidator().Validate(input);

            Assert.Equal([EDCommonMessages.CfrSyncUsersInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Run_NotPositiveUser_GivesTheCatalogMessage()
        {
            var result = new CfrSyncRunDTOValidator().Validate(new CfrSyncRunDTO { OrganizationId = 3, UserIds = [4, 0] });

            Assert.Equal([EDCommonMessages.CfrSyncUsersInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Run_MissingOrganization_GivesTheCatalogMessage()
        {
            var result = new CfrSyncRunDTOValidator().Validate(new CfrSyncRunDTO { UserIds = [1] });

            Assert.Equal([EDCommonMessages.CfrSyncOrganizationInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void List_DefaultPagingAndPositiveOrganization_IsValid()
        {
            Assert.True(new CfrSyncListQueryDTOValidator().Validate(new CfrSyncListQueryDTO { OrganizationId = 9 }).IsValid);
        }

        [Fact]
        public void List_MissingOrganization_GivesTheCatalogMessage()
        {
            var result = new CfrSyncListQueryDTOValidator().Validate(new CfrSyncListQueryDTO());

            Assert.Equal([EDCommonMessages.CfrSyncOrganizationInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(CfrSyncStatusFilter.Success)]
        [InlineData(CfrSyncStatusFilter.Failed)]
        [InlineData(CfrSyncStatusFilter.YetToSync)]
        public void List_KnownStatusOrNone_IsValid(CfrSyncStatusFilter? status)
        {
            Assert.True(new CfrSyncListQueryDTOValidator().Validate(new CfrSyncListQueryDTO { OrganizationId = 9, Status = status }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(-1)]
        public void List_UnknownStatus_GivesTheCatalogMessage(int status)
        {
            var result = new CfrSyncListQueryDTOValidator().Validate(new CfrSyncListQueryDTO { OrganizationId = 9, Status = (CfrSyncStatusFilter)status });

            Assert.Equal([EDCommonMessages.CfrSyncStatusInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void List_PageSizeOutOfRange_IsInvalid()
        {
            var result = new CfrSyncListQueryDTOValidator().Validate(new CfrSyncListQueryDTO { OrganizationId = 9, PageSize = 0 });

            Assert.False(result.IsValid);
        }
    }
}
