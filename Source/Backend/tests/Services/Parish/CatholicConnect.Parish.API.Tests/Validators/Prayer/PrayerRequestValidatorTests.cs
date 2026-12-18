namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the staff prayer request validators: valid queries and forms pass; the audience, category and status filters and the new status must be known; the
    /// identifiers and the member must be positive; the paging rules apply.
    /// </summary>
    public class PrayerRequestValidatorTests
    {
        /// <summary>Valid queries and forms pass.</summary>
        [Fact]
        public void ValidInputs_Pass()
        {
            Assert.True(new PrayerRequestQueryDTOValidator().Validate(new PrayerRequestQueryDTO()).IsValid);
            Assert.True(new PrayerRequestQueryDTOValidator().Validate(new PrayerRequestQueryDTO { Audience = PrayerAudience.Clergy, Category = PrayerCategory.Family, Status = PrayerStatus.Hidden, SortBy = "createdAt" }).IsValid);
            Assert.True(new PrayerRequestStatusDTOValidator().Validate(new PrayerRequestStatusDTO { Id = 3, Status = PrayerStatus.Closed }).IsValid);
            Assert.True(new PrayerRequestStatusDTOValidator().Validate(new PrayerRequestStatusDTO { Id = 3, Status = PrayerStatus.PendingApproval }).IsValid);
            Assert.True(new PrayerRequestStatusDTOValidator().Validate(new PrayerRequestStatusDTO { Id = 3, Status = PrayerStatus.Declined }).IsValid);
            Assert.True(new PrayerRequestMassIntentionDTOValidator().Validate(new PrayerRequestMassIntentionDTO { Id = 3 }).IsValid);
            Assert.True(new PrayerChainQueryDTOValidator().Validate(new PrayerChainQueryDTO { Search = "Smi" }).IsValid);
            Assert.True(new PrayerChainMemberDTOValidator().Validate(new PrayerChainMemberDTO { MemberId = 5 }).IsValid);
        }

        /// <summary>An unknown filter value is refused with its catalog message.</summary>
        [Fact]
        public void UnknownFilters_AreRefused()
        {
            var result = new PrayerRequestQueryDTOValidator().Validate(new PrayerRequestQueryDTO { Audience = (PrayerAudience)9 });
            Assert.Equal(ParishMessages.PrayerAudienceInvalid, Assert.Single(result.Errors).ErrorMessage);

            result = new PrayerRequestQueryDTOValidator().Validate(new PrayerRequestQueryDTO { Category = (PrayerCategory)9 });
            Assert.Equal(ParishMessages.PrayerCategoryInvalid, Assert.Single(result.Errors).ErrorMessage);

            result = new PrayerRequestQueryDTOValidator().Validate(new PrayerRequestQueryDTO { Status = (PrayerStatus)9 });
            Assert.Equal(ParishMessages.PrayerStatusInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        /// <summary>The forms refuse a missing identifier, member or unknown status.</summary>
        [Fact]
        public void Forms_RefuseMissingValues()
        {
            Assert.Equal(ParishMessages.PrayerRequestInvalid, Assert.Single(new PrayerRequestStatusDTOValidator().Validate(new PrayerRequestStatusDTO { Id = 0, Status = PrayerStatus.Active }).Errors).ErrorMessage);
            Assert.Equal(ParishMessages.PrayerStatusInvalid, Assert.Single(new PrayerRequestStatusDTOValidator().Validate(new PrayerRequestStatusDTO { Id = 3, Status = 0 }).Errors).ErrorMessage);
            Assert.Equal(ParishMessages.PrayerRequestInvalid, Assert.Single(new PrayerRequestMassIntentionDTOValidator().Validate(new PrayerRequestMassIntentionDTO { Id = -1 }).Errors).ErrorMessage);
            Assert.Equal(ParishMessages.PrayerMemberInvalid, Assert.Single(new PrayerChainMemberDTOValidator().Validate(new PrayerChainMemberDTO { MemberId = 0 }).Errors).ErrorMessage);
        }

        /// <summary>The paging rules apply to the lists.</summary>
        [Fact]
        public void Paging_IsValidated()
        {
            Assert.False(new PrayerRequestQueryDTOValidator().Validate(new PrayerRequestQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(new PrayerChainQueryDTOValidator().Validate(new PrayerChainQueryDTO { PageSize = 0 }).IsValid);
        }
    }
}
