namespace CatholicConnect.Donor.Infrastructure.Models.Input.Donor
{
    /// <summary>
    /// Input DTO of Add Donor (Admin): the profile fields, the e-mail and the first password the Admin types. The organisation is the one of
    /// the token, never an input.
    /// </summary>
    public class DonorCreateDTO: ProfileDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address (required, at most 50 characters; the sign-in).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first password of a new account (the strength rule); an existing account keeps its own password.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the new member in the organisation: 2 Admin or 3 Donor (required; an existing member keeps his role).
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Admin's donor edit: the profile fields of a member of the token's organisation.
    /// </summary>
    public class DonorUpdateDTO: ProfileDTO
    {
        /// <summary>
        /// Gets or sets the member to change.
        /// </summary>
        public int DonorId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Admin's Set Password: a donor of the token's organisation and the new password (the strength rule).
    /// </summary>
    public class DonorPasswordDTO: NewPasswordDTO
    {
        /// <summary>
        /// Gets or sets the donor whose password is set.
        /// </summary>
        public int DonorId { get; set; }
    }

    /// <summary>
    /// Input DTO of promote / demote: a member of the token's organisation and the new role (2 Admin or 3 Donor).
    /// </summary>
    public class DonorRoleDTO
    {
        /// <summary>
        /// Gets or sets the member whose role changes.
        /// </summary>
        public int DonorId { get; set; }

        /// <summary>
        /// Gets or sets the new role: 2 promotes a donor to Admin, 3 demotes an Admin promoted from donor.
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// Input DTO of Activate / Deactivate of the donor list: a donor of the token's organisation and the status to set.
    /// </summary>
    public class DonorStatusDTO
    {
        /// <summary>
        /// Gets or sets the donor whose status changes.
        /// </summary>
        public int DonorId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the donor is active (true: he can sign in to the organisation; false: he cannot).
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Query DTO of the Admin's paged lists without filters (groups: search name, sortBy name or created; rights: search name or e-mail,
    /// sortBy name or email).
    /// </summary>
    public class DonorQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query DTO of the donor list: paging, search (first name, last name, e-mail or phone prefix), sortBy name (default), email or joined, and
    /// the join-date filter.
    /// </summary>
    public class DonorListQueryDTO: DonorQueryDTO
    {
        /// <summary>
        /// Gets or sets the first join date listed, or null.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last join date listed, or null (not before DateFrom).
        /// </summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Input DTO of the Admin's donor photo upload (multipart form fields "donorId" and "file").
    /// </summary>
    public class DonorPhotoDTO: ImageUploadDTO
    {
        /// <summary>
        /// Gets or sets the member whose photo is replaced.
        /// </summary>
        public int DonorId { get; set; }
    }
}
