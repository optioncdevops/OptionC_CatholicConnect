namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// Exception texts of the Report repository (programming errors of a report definition, never shown to a user: the service answers 500 and logs them).
    /// </summary>
    public static class ReportRepositoryMessages
    {
        /// <summary>A report definition declares a parameter named like a scope or engine parameter.</summary>
        public const string EngineParameterDeclared = "A Report Parameter May Not Be Named DioceseId, ParishId, OrganizationId Or MaxRows.";
    }
}
