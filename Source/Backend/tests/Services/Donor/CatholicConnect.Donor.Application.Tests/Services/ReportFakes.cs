namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory repositories of the phase 6 reports (IDonorReportRepository, IDonationReportRepository, IFailedDonationReportRepository,
    /// IGroupReportRepository): answer one or two configured rows with a configured total count, answer null out of scope, record whether a read
    /// was an export, and can throw.
    /// </summary>
    public sealed class FakeReportRepository: IDonorReportRepository, IDonationReportRepository, IFailedDonationReportRepository, IGroupReportRepository
    {
        /// <summary>Gets or sets a value indicating whether the picked id is the organisation's.</summary>
        public bool InScope { get; set; } = true;

        /// <summary>Gets or sets the total count every read answers.</summary>
        public int TotalCount { get; set; } = 2;

        /// <summary>Gets or sets the text of every name column (to check that a formula-like text stays text).</summary>
        public string Name { get; set; } = "Doe, Jane";

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the isExport flag of every read, in order.</summary>
        public List<bool> Exports { get; } = [];

        /// <summary>Answers fixed bounds.</summary>
        /// <returns>The bounds.</returns>
        public Task<DonorReportFilterResult> GetFiltersAsync()
        {
            ThrowIfAsked();
            return Task.FromResult(new DonorReportFilterResult { EventsCount = 12, MaxAmountDonated = 400.43m, YearCount = 2 });
        }

        /// <summary>Answers two Donor List rows, one of an OptionC user.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page.</returns>
        public Task<DonationPagedResult<DonorReportRowResult>> GetListAsync(DonorReportQueryDTO query, bool isExport)
        {
            Seen(isExport);
            List<DonorReportRowResult> items = [new() { DonorId = 7, DonorName = Name, GenderName = "Female", Email = "jane@e2e.catholicconnect.local", StateName = "Ohio", InvitedOn = new DateTime(2024, 1, 2), FundsDonated = 100m }, new() { DonorId = 8, DonorName = "Roe, Ann", IsOptionCUser = true, AssociationYears = 2, FundsDonated = 50.5m }];
            return Task.FromResult(new DonationPagedResult<DonorReportRowResult> { Items = items, TotalCount = TotalCount, TotalAmount = 150.5m });
        }

        /// <summary>Answers one Top Donor row.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page.</returns>
        public Task<TopDonorPagedResult> GetTopDonorsAsync(TopDonorQueryDTO query, bool isExport)
        {
            Seen(isExport);
            return Task.FromResult(new TopDonorPagedResult { Items = [new TopDonorResult { DonorId = 7, DonorName = Name, Email = "jane@e2e.catholicconnect.local", EstimatedGiftsValue = 10m, FundsRaised = 20m }], TotalCount = TotalCount, TotalFunds = 20m, TotalGifts = 10m });
        }

        /// <summary>Answers one event row in scope, else null.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page, or null.</returns>
        public Task<DonationPagedResult<EventBasedReportRowResult>?> GetEventBasedAsync(EventBasedReportQueryDTO query, bool isExport)
        {
            Seen(isExport);
            var page = new DonationPagedResult<EventBasedReportRowResult> { Items = [new EventBasedReportRowResult { DonorName = Name, EventName = "Feast", GroupName = "Unit 1A", DonatedAs = "By Cash", GiftType = "Rice", IsInKind = true, Quantity = 3, DonatedOn = new DateTime(2024, 3, 1), Amount = 25m, EventTotal = 25m, GroupTotal = 25m }], TotalCount = TotalCount, TotalAmount = 25m };
            return Task.FromResult(InScope ? page : null);
        }

        /// <summary>Answers one category row in scope, else null.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page, or null.</returns>
        public Task<DonationPagedResult<OrganizationBasedReportRowResult>?> GetOrganizationBasedAsync(OrganizationBasedReportQueryDTO query, bool isExport)
        {
            Seen(isExport);
            var page = new DonationPagedResult<OrganizationBasedReportRowResult> { Items = [new OrganizationBasedReportRowResult { DonorName = Name, IsOrgDonation = true, CategoryName = "Normal", DonatedAs = "By CC", Amount = 3.2m, CategoryTotal = 3.2m }], TotalCount = TotalCount, TotalAmount = 3.2m };
            return Task.FromResult(InScope ? page : null);
        }

        /// <summary>Answers one family row (an organisation donation) in scope, else null.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page, or null.</returns>
        public Task<DonationPagedResult<FamilyReportRowResult>?> GetFamilyAsync(FamilyReportQueryDTO query, bool isExport)
        {
            Seen(isExport);
            var page = new DonationPagedResult<FamilyReportRowResult> { Items = [new FamilyReportRowResult { DonorName = Name, RelationName = "Mother", GroupName = "Unit 1A", IsOrgDonation = true, CategoryName = "Normal", DonatedAs = "By Check", Amount = 40m }], TotalCount = TotalCount, TotalAmount = 40m };
            return Task.FromResult(InScope ? page : null);
        }

        /// <summary>Answers one individual row in scope, else null.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page, or null.</returns>
        public Task<DonationPagedResult<DonationReportRowResult>?> GetIndividualAsync(IndividualReportQueryDTO query, bool isExport)
        {
            Seen(isExport);
            var page = new DonationPagedResult<DonationReportRowResult> { Items = [new DonationReportRowResult { DonorName = Name, EventName = "Feast", GroupName = "Test Gp", DonatedAs = "By eCheck", Amount = 1m }], TotalCount = TotalCount, TotalAmount = 1m };
            return Task.FromResult(InScope ? page : null);
        }

        /// <summary>Answers one failed row of the tab.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page.</returns>
        public Task<DonationPagedResult<FailedDonationReportRowResult>> GetListAsync(FailedDonationReportQueryDTO query, bool isExport)
        {
            Seen(isExport);
            ArgumentNullException.ThrowIfNull(query);
            var row = query.ListKind == ReportLimits.ListCheque ? new FailedDonationReportRowResult { DonorName = Name, ChequeNumber = "1001", FailedReason = "Signature Missing", Amount = 75m } : new FailedDonationReportRowResult { DonorName = Name, PaymentType = "Credit Card", PaymentStatusId = 2, PaymentStatusName = "Rejected", FailedReason = "Card Declined", Amount = 9m };
            return Task.FromResult(new DonationPagedResult<FailedDonationReportRowResult> { Items = [row], TotalCount = TotalCount, TotalAmount = row.Amount });
        }

        /// <summary>Answers two groups.</summary>
        /// <returns>The groups.</returns>
        public Task<List<GroupReportPickerResult>> GetGroupsAsync()
        {
            ThrowIfAsked();
            return Task.FromResult(new List<GroupReportPickerResult> { new() { GroupId = 3, GroupName = "Unit 1A", IsFamilyGroup = true }, new() { GroupId = 4, GroupName = "Sample" } });
        }

        /// <summary>Answers a family and a friends group in scope, else null.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">Whether it is an export.</param>
        /// <returns>The page, or null.</returns>
        public Task<PagedResult<GroupReportRowResult>?> GetListAsync(GroupReportQueryDTO query, bool isExport)
        {
            Seen(isExport);
            var page = new PagedResult<GroupReportRowResult> { Items = [new GroupReportRowResult { GroupId = 3, GroupName = Name, IsFamilyGroup = true, ActiveCount = 2 }, new GroupReportRowResult { GroupId = 4, GroupName = "Sample", Purpose = "Friends", InactiveCount = 1 }], TotalCount = TotalCount };
            return Task.FromResult(InScope ? page : null);
        }

        /// <summary>Records a read and throws when asked.</summary>
        /// <param name="isExport">Whether it is an export.</param>
        private void Seen(bool isExport)
        {
            ThrowIfAsked();
            Exports.Add(isExport);
        }

        /// <summary>Throws when asked.</summary>
        private void ThrowIfAsked()
        {
            if (Throws)
            {
                throw new InvalidOperationException("Test failure.");
            }
        }
    }
}
