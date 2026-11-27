namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationApprovalService (phase RC8): records each call, its argument and the type, and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeCongregationApprovalService: RecordingFake, ICongregationApprovalService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationApprovalQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, type);
        }

        /// <summary>Records GetAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="item">The item.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAsync(CongregationType type, CongregationApprovalItemDTO item)
        {
            return Record(nameof(GetAsync), item, type);
        }

        /// <summary>Records ApproveAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The decision.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveAsync(CongregationType type, CongregationApprovalDecisionDTO input)
        {
            return Record(nameof(ApproveAsync), input, type);
        }

        /// <summary>Records DeclineAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The decision.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeclineAsync(CongregationType type, CongregationApprovalDecisionDTO input)
        {
            return Record(nameof(DeclineAsync), input, type);
        }

        /// <summary>Records GetPendingCountsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPendingCountsAsync(CongregationType type)
        {
            return Record(nameof(GetPendingCountsAsync), null, type);
        }

        /// <summary>Records GetPortalManagedAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPortalManagedAsync(CongregationType type, int presenceId)
        {
            return Record(nameof(GetPortalManagedAsync), presenceId, type);
        }
    }
}
