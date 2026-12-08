namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The account the signed-in person chooses among the accounts of their e-mail (Choose Your Account).
    /// </summary>
    public class ChooseAccountDTO
    {
        /// <summary>Gets or sets the Job Portal account id (JobPortal.Account.Id) to switch to.</summary>
        public int AccountId { get; set; }
    }
}
