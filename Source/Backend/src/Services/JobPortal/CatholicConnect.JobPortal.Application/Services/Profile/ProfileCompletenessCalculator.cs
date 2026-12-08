namespace CatholicConnect.JobPortal.Application.Services.Profile
{
    /// <summary>
    /// The profile completeness of D3-6 worked out once (phase JP9, PHASE.md D9-7): the share of the items the procedure reports as done, rounded down, and the
    /// codes of the items missing in the procedure's order. Used by ProfileService (My Profile), ApplicationService (the apply form) and DashboardService (the
    /// seeker dashboard), so the three answers cannot drift. A public static helper of a service project (rule 0.17.2 names feature helpers), recorded as a
    /// deviation with NoticeService.NoticeText: three services must give the same answer and a copy in each is worse.
    /// </summary>
    public static class ProfileCompletenessCalculator
    {
        /// <summary>
        /// Works out the completeness of a list of items.
        /// </summary>
        /// <param name="items">The completeness items as the procedure reported them (fn_ProfileCompleteness or the copies in usp_Profile_Manage 1 and
        /// usp_Application_Manage 3).</param>
        /// <returns>The percent done (0 when there is no item) and the missing codes.</returns>
        public static ProfileCompletenessResult From(IReadOnlyCollection<CompletenessItemResult> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            int done = items.Count(item => item.IsDone);
            return new ProfileCompletenessResult
            {
                Percent = items.Count == 0 ? 0 : done * ProfileLimits.PercentWhole / items.Count,
                Missing = [.. items.Where(item => !item.IsDone).Select(item => item.Code)]
            };
        }
    }
}
