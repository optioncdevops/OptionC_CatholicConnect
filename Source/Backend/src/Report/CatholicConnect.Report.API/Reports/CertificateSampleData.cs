namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// The made-up certificate row the certificate designer's Preview is filled with (a parish or diocese template has no person behind it while it is designed,
    /// so without a row every field of the preview would be empty). The values are invented placeholders, never data of a person; no picture is attached (the
    /// logo and signature boxes stay empty in the preview).
    /// </summary>
    public static class CertificateSampleData
    {
        private const string ParishName = "St. Mary's Catholic Church";
        private const string DioceseName = "Diocese Of Sample City";
        private const string Street = "100 Church Street";
        private const string City = "Sample City";
        private const string ZipCode = "00000";
        private const string PastorName = "Rev. John Doe";
        private const string MinisterName = "Rev. James Smith";
        private const string BookNumber = "12";
        private const string BookPage = "34";
        private const string EntryNumber = "56";
        private const string FatherName = "Joseph Sample";
        private const string MotherName = "Mary Sample";
        private const string FirstName = "Anna";
        private const string MiddleName = "Maria";
        private const string LastName = "Sample";
        private const string FirstSponsorName = "Peter Example";
        private const string SecondSponsorName = "Martha Example";
        private const string GroomFirstName = "Thomas";
        private const string BrideFirstName = "Clare";
        private const string BrideLastName = "Example";

        /// <summary>
        /// Creates the one-row sample data source of a certificate's data type, filled with invented values for every text and date field of the certificate.
        /// </summary>
        /// <param name="dataType">The data type the design is bound to (one of the four certificate Result types, DesignerDataTypeProvider).</param>
        /// <returns>A one-row list of the data type, or null when the type is not a certificate.</returns>
        public static System.Collections.IList? Create(Type dataType)
        {
            ArgumentNullException.ThrowIfNull(dataType);
            var date = new DateTime(2020, 5, 17, 0, 0, 0, DateTimeKind.Unspecified);
            return dataType switch
            {
                _ when dataType == typeof(BaptismCertificateReportResult) => new List<BaptismCertificateReportResult>
                {
                    new()
                    {
                        ParishName = ParishName, AddressLine1 = Street, City = City, ZipCode = ZipCode, DioceseName = DioceseName, PastorName = PastorName, Code = EntryNumber,
                        Place = ParishName, MinisterName = MinisterName, BookNumber = BookNumber, BookPage = BookPage, EntryNumber = EntryNumber,
                        FirstName = FirstName, MiddleName = MiddleName, LastName = LastName, FatherName = FatherName, MotherName = MotherName,
                        BaptismName = FirstName, DateOfBirth = date.AddMonths(-2), PlaceOfBirth = City, BaptismDate = date, GodfatherName = FirstSponsorName, GodmotherName = SecondSponsorName,
                    },
                },
                _ when dataType == typeof(HolyCommunionCertificateReportResult) => new List<HolyCommunionCertificateReportResult>
                {
                    new()
                    {
                        ParishName = ParishName, AddressLine1 = Street, City = City, ZipCode = ZipCode, DioceseName = DioceseName, PastorName = PastorName, Code = EntryNumber,
                        Place = ParishName, MinisterName = MinisterName, BookNumber = BookNumber, BookPage = BookPage, EntryNumber = EntryNumber,
                        FirstName = FirstName, MiddleName = MiddleName, LastName = LastName, FatherName = FatherName, MotherName = MotherName,
                        EucharistDate = date, ReconciliationDate = date.AddMonths(-1),
                    },
                },
                _ when dataType == typeof(ConfirmationCertificateReportResult) => new List<ConfirmationCertificateReportResult>
                {
                    new()
                    {
                        ParishName = ParishName, AddressLine1 = Street, City = City, ZipCode = ZipCode, DioceseName = DioceseName, PastorName = PastorName, Code = EntryNumber,
                        Place = ParishName, MinisterName = MinisterName, BookNumber = BookNumber, BookPage = BookPage, EntryNumber = EntryNumber,
                        FirstName = FirstName, MiddleName = MiddleName, LastName = LastName, FatherName = FatherName, MotherName = MotherName,
                        ConfirmationName = MiddleName, ConfirmationDate = date, SponsorName = SecondSponsorName,
                    },
                },
                _ when dataType == typeof(MatrimonyCertificateReportResult) => new List<MatrimonyCertificateReportResult>
                {
                    new()
                    {
                        ParishName = ParishName, AddressLine1 = Street, City = City, ZipCode = ZipCode, DioceseName = DioceseName, PastorName = PastorName, Code = EntryNumber,
                        Place = ParishName, MinisterName = MinisterName, BookNumber = BookNumber, BookPage = BookPage, EntryNumber = EntryNumber,
                        GroomFirstName = GroomFirstName, GroomLastName = LastName, GroomDateOfBirth = date.AddYears(-30), GroomFatherName = FatherName, GroomMotherName = MotherName,
                        BrideFirstName = BrideFirstName, BrideLastName = BrideLastName, BrideDateOfBirth = date.AddYears(-28), BrideFatherName = FirstSponsorName, BrideMotherName = SecondSponsorName,
                        MarriageDate = date, FirstWitnessName = FirstSponsorName, SecondWitnessName = SecondSponsorName,
                    },
                },
                _ => null,
            };
        }
    }
}
