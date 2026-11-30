namespace CatholicConnect.Report.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for CertificateReportQueryDTO (the Confirmation, First Holy Communion and Holy Matrimony Certificates): the entry id must be
    /// a positive number. The report storage runs it on the id of the viewer's report URL before the service is called (a missing or non-numeric id arrives as 0).
    /// </summary>
    public class CertificateReportQueryDTOValidator: AbstractValidator<CertificateReportQueryDTO>
    {
        /// <summary>
        /// Declares the rule of the certificate entry.
        /// </summary>
        public CertificateReportQueryDTOValidator()
        {
            RuleFor(query => query.Id).GreaterThan(0).WithMessage(ReportMessages.CertificateEntryInvalid);
        }
    }
}
