namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The columns every sacrament certificate prints: the register entry's identity and book reference (result set 1 of the certificate action, ActionId 7,
    /// of the Parish sacrament procedures) and the parish header (result set 2, read into this class and copied onto the entry). The DevExpress reports bind
    /// these properties by name; the two pictures (ParishLogo, PastorSignature) are read by the service from the files the header names.
    /// </summary>
    public class CertificateBaseResult
    {
        /// <summary>Gets or sets the parish name (the Parish Name line, and the place when the entry has none).</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line of the parish.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line of the parish.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city of the parish (the Parish Address line, and the seal of the Baptism Certificate).</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the postal code of the parish.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the diocese of the parish.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the name of the parish priest (the Pastor's Name, or the church representative's signature of the Baptism Certificate).</summary>
        public string? PastorName { get; set; }

        /// <summary>
        /// Gets or sets the stored file name of the parish logo under Parishes/Logos of the Diocese/Parish shared folder (result set 2), or null when the parish has
        /// no logo. Read by the service only: hidden from the designer's field list.
        /// </summary>
        [Browsable(false)]
        public string? LogoFileName { get; set; }

        /// <summary>
        /// Gets or sets the stored file name of the parish priest's account signature under Users/Signatures of the Diocese/Parish shared folder (result set 2), or
        /// null when the parish has no parish priest or he has no signature. Read by the service only: hidden from the designer's field list.
        /// </summary>
        [Browsable(false)]
        public string? PastorSignatureFileName { get; set; }

        /// <summary>Gets or sets the parish logo (PNG or JPEG bytes) the certificate prints, or null when there is none or its file is missing.</summary>
        public byte[]? ParishLogo { get; set; }

        /// <summary>Gets or sets the parish priest's signature (PNG or JPEG bytes) printed where the parish priest signs, or null when there is none or its file is missing.</summary>
        public byte[]? PastorSignature { get; set; }

        /// <summary>Gets or sets the entry identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the register code of the entry (the Certificate No.).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the place (church) where the sacrament was received.</summary>
        public string? Place { get; set; }

        /// <summary>Gets or sets the minister (the officiant).</summary>
        public string? MinisterName { get; set; }

        /// <summary>Gets or sets the register book number.</summary>
        public string? BookNumber { get; set; }

        /// <summary>Gets or sets the register page number.</summary>
        public string? BookPage { get; set; }

        /// <summary>Gets or sets the entry number on the register page.</summary>
        public string? EntryNumber { get; set; }

        /// <summary>Gets or sets the notations of the entry (marginal notes of the register).</summary>
        public string? Notations { get; set; }
    }

    /// <summary>
    /// The columns of a certificate of one person (Baptism, Confirmation, First Holy Communion): the person and the parents, on top of <see cref="CertificateBaseResult"/>.
    /// </summary>
    public class CertificatePersonResult: CertificateBaseResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the father's name.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name.</summary>
        public string? MotherName { get; set; }
    }
}
