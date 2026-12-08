namespace CatholicConnect.DPCommon.Application.Constants
{
    /// <summary>
    /// What IInstitutionInvitationService.InviteAdminAsync did (Institutions phase IN2). Not stored; the owner portal's answer to the create is "Saved Successfully." in every case.
    /// </summary>
    public enum InstitutionInvitationOutcome
    {
        /// <summary>The invitation failed with an exception (logged); the institution stays saved.</summary>
        Failed = 0,

        /// <summary>Nothing to invite: no Admin, no e-mail, already invited, or the institution is closed or deleted.</summary>
        NothingToInvite = 1,

        /// <summary>A new account was created; the invitation with the set-password link was handed to the mail service.</summary>
        Invited = 2,

        /// <summary>An existing account was given the access (IN19); the access mail with the sign-in link was handed to the mail service.</summary>
        AccessGranted = 3
    }
}
