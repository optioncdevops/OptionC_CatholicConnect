namespace CatholicConnect.Parish.Infrastructure.Models.Input.FamilyImport
{
    /// <summary>
    /// One row of the Families sheet of an upload, every cell as the text typed: the family ref that links its members, the code, the family columns and the
    /// physical address (the mailing address is the same). One row of the table type Parish.FamilyImportFamilyType.
    /// </summary>
    public class FamilyImportFamilyDTO: ImportRowDTO
    {
        /// <summary>Gets or sets the family ref (unique in the file; the Members sheet names it).</summary>
        public string? FamilyRef { get; set; }

        /// <summary>Gets or sets the family code (read only when the parish types its codes).</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string? Name { get; set; }

        /// <summary>Gets or sets the home phone.</summary>
        public string? HomePhone { get; set; }

        /// <summary>Gets or sets the family e-mail.</summary>
        public string? Email { get; set; }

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

    /// <summary>
    /// One row of the Members sheet of an upload, every cell as the text typed: the family ref of its family, the person columns, the head, Hispanic, ethnicity,
    /// relationship, marital status and sign-in access. One row of the table type Parish.FamilyImportMemberType.
    /// </summary>
    public class FamilyImportMemberDTO: ImportPersonRowDTO
    {
        /// <summary>Gets or sets the family ref of the member's family (a ref of the Families sheet).</summary>
        public string? FamilyRef { get; set; }

        /// <summary>Gets or sets "Yes" for the head of the family.</summary>
        public string? IsHead { get; set; }

        /// <summary>Gets or sets "Yes" or "No" for Hispanic.</summary>
        public string? Hispanic { get; set; }

        /// <summary>Gets or sets the ethnicity (a name of dbo.Ethnicity).</summary>
        public string? Ethnicity { get; set; }

        /// <summary>Gets or sets the relationship (a name of Parish.RelationshipType).</summary>
        public string? Relationship { get; set; }

        /// <summary>Gets or sets the marital status ("Single" or "Married").</summary>
        public string? MaritalStatus { get; set; }

        /// <summary>Gets or sets "Yes" when the member signs in to the portal.</summary>
        public string? SignInAccess { get; set; }
    }
}
