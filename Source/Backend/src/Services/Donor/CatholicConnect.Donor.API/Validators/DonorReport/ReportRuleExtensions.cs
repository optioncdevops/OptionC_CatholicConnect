namespace CatholicConnect.Donor.API.Validators.DonorReport
{
    /// <summary>
    /// FluentValidation rules shared by report queries that are not in one inheritance chain (rule 0.26 allows three levels): the date order of
    /// every dated report and the donor type of the Event Based and Organization Based reports. Each rule is written once here.
    /// </summary>
    public static class ReportRuleExtensions
    {
        /// <summary>
        /// The end date of a report must not be before its start date (legacy "End Date can not be less than Start Date."); an empty date is
        /// no bound and passes.
        /// </summary>
        /// <typeparam name="T">The query being validated.</typeparam>
        /// <param name="rule">The rule of the end date.</param>
        /// <param name="start">Reads the start date of the query.</param>
        /// <returns>The rule with its message.</returns>
        public static IRuleBuilderOptions<T, DateTime?> NotBeforeReportStart<T>(this IRuleBuilder<T, DateTime?> rule, Func<T, DateTime?> start)
        {
            return rule.Must((input, end) => !end.HasValue || start(input) is not DateTime from || end.Value >= from).WithMessage(DonorMessages.ReportDateRangeInvalid);
        }

        /// <summary>
        /// The donor type of a report is 1 (Individual) or 2 (Group).
        /// </summary>
        /// <typeparam name="T">The query being validated.</typeparam>
        /// <param name="rule">The rule of the donor type.</param>
        /// <returns>The rule with its message.</returns>
        public static IRuleBuilderOptions<T, int> MustBeReportDonorType<T>(this IRuleBuilder<T, int> rule)
        {
            return rule.Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
        }
    }
}
