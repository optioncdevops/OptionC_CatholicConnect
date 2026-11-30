namespace CatholicConnect.Report.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for BaptismCertificateReportQueryDTO: the entry id must be a positive number. The report storage runs it on the id of
    /// the viewer's report URL before the service is called (a missing or non-numeric id arrives as 0).
    /// </summary>
    public class BaptismCertificateReportQueryDTOValidator: AbstractValidator<BaptismCertificateReportQueryDTO>
    {
        /// <summary>
        /// Declares the rule of the certificate entry.
        /// </summary>
        public BaptismCertificateReportQueryDTOValidator()
        {
            RuleFor(query => query.Id).GreaterThan(0).WithMessage(ReportMessages.BaptismEntryInvalid);
        }
    }
}
