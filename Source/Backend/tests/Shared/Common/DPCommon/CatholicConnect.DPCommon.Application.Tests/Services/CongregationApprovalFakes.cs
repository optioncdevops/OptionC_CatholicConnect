namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICongregationApprovalRepository (phase RC8).
    /// </summary>
    public sealed class FakeCongregationApprovalRepository: CongregationRepositoryFake, ICongregationApprovalRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationApprovalListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetAsync.</summary>
        public CongregationApprovalResult? Item { get; set; }

        /// <summary>Gets or sets the answer of GetPendingCountsAsync.</summary>
        public IReadOnlyList<CongregationPendingCountResult> Counts { get; set; } = [];

        /// <summary>Gets or sets the answer of GetPortalManagedAsync.</summary>
        public CongregationPortalManagedResult Switch { get; set; } = new();

        /// <summary>Gets the approve flag of the last DecideAsync.</summary>
        public bool? ReceivedApprove { get; private set; }

        /// <summary>Gets the kind of the last GetPortalManagedAsync.</summary>
        public CongregationPortalItemKind? ReceivedKind { get; private set; }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationApprovalListResult>> GetListAsync(CongregationType type, CongregationApprovalQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="item">The item.</param>
        /// <returns>The configured item.</returns>
        public Task<CongregationApprovalResult?> GetAsync(CongregationType type, CongregationApprovalItemDTO item)
        {
            Record(type, item);
            return Task.FromResult(Item);
        }

        /// <summary>Records DecideAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The decision.</param>
        /// <param name="approve">True to approve.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DecideAsync(CongregationType type, CongregationApprovalDecisionDTO input, bool approve)
        {
            Record(type, input);
            ReceivedApprove = approve;
            return Task.FromResult(Outcome);
        }

        /// <summary>Records GetPendingCountsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured counts.</returns>
        public Task<IReadOnlyList<CongregationPendingCountResult>> GetPendingCountsAsync(CongregationType type)
        {
            Record(type, null);
            return Task.FromResult(Counts);
        }

        /// <summary>Records GetPortalManagedAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The record.</param>
        /// <returns>The configured switch.</returns>
        public Task<CongregationPortalManagedResult> GetPortalManagedAsync(CongregationType type, CongregationPortalItemKind kind, int id)
        {
            Record(type, id);
            ReceivedKind = kind;
            return Task.FromResult(Switch);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationPortalGuard (phase RC8): answers the configured switch and records the question.
    /// </summary>
    public sealed class FakeCongregationPortalGuard: ICongregationPortalGuard
    {
        /// <summary>Gets or sets whether the presence is managed in the portal.</summary>
        public bool Managed { get; set; }

        /// <summary>Gets the kind of the last question.</summary>
        public CongregationPortalItemKind? ReceivedKind { get; private set; }

        /// <summary>Gets the record of the last question.</summary>
        public int? ReceivedId { get; private set; }

        /// <summary>Records the question and answers the configured switch.</summary>
        /// <param name="type">The type.</param>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The record.</param>
        /// <returns>The configured switch.</returns>
        public Task<bool> IsPortalManagedAsync(CongregationType type, CongregationPortalItemKind kind, int id)
        {
            ReceivedKind = kind;
            ReceivedId = id;
            return Task.FromResult(Managed);
        }
    }
}
