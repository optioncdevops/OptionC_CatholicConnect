namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The one-time launch code the CFR app hub hands to the Job Portal app at /sso/authorization.
    /// </summary>
    public class CfrLaunchDTO
    {
        /// <summary>Gets or sets the one-time code to exchange with CFR for the person's e-mail.</summary>
        public string Code { get; set; } = string.Empty;
    }
}
