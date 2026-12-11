namespace CatholicConnect.Report.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for CertificateTicketQueryDTO (a certificate a member views once, phase 16 step C): a ticket that parsed as a GUID and a
    /// report URL of a certificate kind. The report storage runs it before the service claims the ticket (an unparsable ticket arrives as Guid.Empty).
    /// </summary>
    public class CertificateTicketQueryDTOValidator: AbstractValidator<CertificateTicketQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the ticket and the kind.
        /// </summary>
        public CertificateTicketQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(query => query.TicketId).NotEqual(Guid.Empty).WithMessage(ReportMessages.CertificateTicketMalformed);
            RuleFor(query => query.Kind).InclusiveBetween(CertificateKind.Baptism, CertificateKind.Matrimony).WithMessage(ReportMessages.CertificateTicketMalformed);
        }
    }
}
