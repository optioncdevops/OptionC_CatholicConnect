namespace CatholicConnect.JobPortal.Infrastructure.Enums
{
    /// <summary>
    /// The role a Job Portal account plays, derived at sign-in from the source account and JobPortal.PosterRole (column JobPortal.Account.PortalRole;
    /// values fixed once stored).
    /// </summary>
    public enum JobPortalRole
    {
        /// <summary>No account (an anonymous request).</summary>
        None = 0,

        /// <summary>Sees the jobs aimed at them and applies.</summary>
        JobSeeker = 1,

        /// <summary>Posts jobs for a diocese.</summary>
        DiocesePoster = 2,

        /// <summary>Posts jobs for a parish.</summary>
        ParishPoster = 3,

        /// <summary>Posts jobs for an organization of the Donor and Event database.</summary>
        OrganizationPoster = 4
    }

    /// <summary>
    /// Where a Job Portal account comes from (column JobPortal.Account.SourceKind; values fixed once stored).
    /// </summary>
    public enum AccountSource
    {
        /// <summary>A sign-in row of dbo.UserDetails in optionccom_parish.</summary>
        ParishUser = 1,

        /// <summary>A parishioner of Parish.Member with no sign-in row.</summary>
        Parishioner = 2,

        /// <summary>A user of dbo.UserDetails in optionccom_ed (Donor and Event organizations).</summary>
        OrganizationUser = 3
    }
}
