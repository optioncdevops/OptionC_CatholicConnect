namespace CatholicConnect.Parish.Infrastructure.Models.Input.MemberProfile
{
    /// <summary>
    /// The Edit Contact dialog of My Profile for a member (Parish.usp_MemberProfile_Manage ActionId 2, script 885): the member's own mobile number and e-mail.
    /// The member is always the one linked to the signed-in account; the sign-in e-mail never changes here.
    /// </summary>
    public class MemberProfileContactDTO
    {
        /// <summary>
        /// Gets or sets the mobile number (required, at least 10 digits).
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the contact e-mail, or null or empty to clear it.
        /// </summary>
        public string? Email { get; set; }
    }
}
