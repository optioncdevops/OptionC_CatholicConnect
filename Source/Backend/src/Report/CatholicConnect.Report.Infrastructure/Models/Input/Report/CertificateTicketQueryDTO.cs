namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// A certificate a member views once (phase 16 step C, F9): the single-use ticket the Parish API issued ("ticket" parameter of the report URL) and the
    /// kind of certificate the report URL names (1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony).
    /// </summary>
    public class CertificateTicketQueryDTO
    {
        /// <summary>
        /// Gets or sets the single-use ticket (Parish.CertificateViewTicket.Id).
        /// </summary>
        public Guid TicketId { get; set; }

        /// <summary>
        /// Gets or sets the kind of certificate of the report URL; the claimed ticket must be of the same kind.
        /// </summary>
        public byte Kind { get; set; }
    }
}
