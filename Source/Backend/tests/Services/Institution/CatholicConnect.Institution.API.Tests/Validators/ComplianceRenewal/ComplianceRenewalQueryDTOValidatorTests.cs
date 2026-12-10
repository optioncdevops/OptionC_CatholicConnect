namespace CatholicConnect.Institution.API.Tests.Validators.ComplianceRenewal
{
    /// <summary>
    /// Tests for <see cref="ComplianceRenewalQueryDTOValidator"/>: the window (1, 30, 60, 90 or none), the item kind (1 to 4 or none) and the sort whitelist.
    /// </summary>
    public class ComplianceRenewalQueryDTOValidatorTests
    {
        private readonly ComplianceRenewalQueryDTOValidator _validator = new();

        [Theory]
        [InlineData(null, true)]
        [InlineData(StaffTrackingLimits.WindowOverdue, true)]
        [InlineData(StaffTrackingLimits.Window30, true)]
        [InlineData(StaffTrackingLimits.Window90, true)]
        [InlineData(45, false)]
        public void Window_OnlyTheListedValues(int? window, bool valid)
        {
            var result = _validator.Validate(new ComplianceRenewalQueryDTO { Window = window });

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(!valid, result.Errors.Exists(error => error.ErrorMessage == StaffTrackingMessages.WindowInvalid));
        }

        [Theory]
        [InlineData((byte)1, true)]
        [InlineData((byte)4, true)]
        [InlineData((byte)5, false)]
        public void ItemKind_OneToFour(byte kind, bool valid)
        {
            Assert.Equal(valid, _validator.Validate(new ComplianceRenewalQueryDTO { ItemKind = kind }).IsValid);
        }

        [Theory]
        [InlineData(StaffTrackingLimits.SortByDueOn, true)]
        [InlineData(StaffTrackingLimits.SortByName, true)]
        [InlineData("Email", false)]
        public void SortBy_Whitelist(string sortBy, bool valid)
        {
            Assert.Equal(valid, _validator.Validate(new ComplianceRenewalQueryDTO { SortBy = sortBy }).IsValid);
        }
    }
}
