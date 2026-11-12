namespace CatholicConnect.Parish.Infrastructure.Models.Input.StaffImport
{
    /// <summary>
    /// One row of the Staff sheet of an upload, every cell as the text typed: the person columns, the mission parish and the address (the mailing address; the
    /// physical address is the same). One row of the table type Parish.StaffImportRowType.
    /// </summary>
    public class StaffImportRowDTO: ImportPersonRowDTO
    {
        /// <summary>Gets or sets the mission parish (a name of a mission parish of the parish).</summary>
        public string? MissionParish { get; set; }

        /// <summary>Gets or sets address line 1.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets address line 2.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state (a name or code of a state of the country).</summary>
        public string? State { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country (a name of dbo.Country).</summary>
        public string? Country { get; set; }
    }
}
