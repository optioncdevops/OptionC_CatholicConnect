namespace CatholicConnect.Report.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for <see cref="CertificateTicketQueryDTOValidator"/>: a ticket and a certificate kind pass; an empty ticket or a kind outside 1 to 4 gives the
    /// catalog message once.
    /// </summary>
    public class CertificateTicketQueryDTOValidatorTests
    {
        private static string[] Messages(CertificateTicketQueryDTO query)
        {
            return [.. new CertificateTicketQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(CertificateKind.Baptism)]
        [InlineData(CertificateKind.Matrimony)]
        public void Query_Valid_IsValid(byte kind)
        {
            Assert.Empty(Messages(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = kind }));
        }

        [Fact]
        public void Query_EmptyTicket_GivesTheCatalogMessage()
        {
            Assert.Equal([ReportMessages.CertificateTicketMalformed], Messages(new CertificateTicketQueryDTO { TicketId = Guid.Empty, Kind = CertificateKind.Baptism }));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)5)]
        public void Query_KindOutOfRange_GivesTheCatalogMessage(byte kind)
        {
            Assert.Equal([ReportMessages.CertificateTicketMalformed], Messages(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = kind }));
        }
    }
}
