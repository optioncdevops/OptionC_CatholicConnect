namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Member
{
    /// <summary>
    /// A row of Member/GetMembers (Congregation.usp_Member_Manage ActionId 5): the Diocese member row (kind, status, dates, current house, away) plus the diocese.
    /// </summary>
    public class MemberListResult: CongregationMemberListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of Member/GetMember (ActionId 4): the list row plus the religious person the portal owns (RC18) and the congregation.
    /// </summary>
    public class MemberResult: MemberListResult
    {
        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the first address line.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the notes of the membership.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the congregation.</summary>
        public string CongregationName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One move of a member between the presences of the congregation (Member/GetTransferHistory, ActionId 7; dbo.CongregationMemberTransfer).
    /// </summary>
    public class MemberTransferResult
    {
        /// <summary>Gets or sets the history row.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the presence the member left.</summary>
        public int FromPresenceId { get; set; }

        /// <summary>Gets or sets the diocese the member left.</summary>
        public string FromDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the presence the member joined.</summary>
        public int ToPresenceId { get; set; }

        /// <summary>Gets or sets the diocese the member joined.</summary>
        public string ToDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the day of the move.</summary>
        public DateTime TransferDate { get; set; }

        /// <summary>Gets or sets the note of the move.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the portal account that moved the member.</summary>
        public string? TransferredByName { get; set; }
    }
}
