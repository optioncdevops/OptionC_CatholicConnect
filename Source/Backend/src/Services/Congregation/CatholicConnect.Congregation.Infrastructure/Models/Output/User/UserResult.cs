namespace CatholicConnect.Congregation.Infrastructure.Models.Output.User
{
    /// <summary>
    /// One account of User/GetUsers and the answer of User/GetUser (dbo.usp_CongregationUser_Manage ActionIds 4 and 5; same columns, one class).
    /// </summary>
    public class UserResult: AccountBaseResult
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the house, or null.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the diocese of the house's presence, or null for a Provincial.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets a value indicating whether the account may sign in.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the time of the last sign-in in UTC, or null.</summary>
        public DateTime? LastSignInAt { get; set; }
    }
}
