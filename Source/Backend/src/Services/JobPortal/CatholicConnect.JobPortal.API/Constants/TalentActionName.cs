namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// The action names of the phase JP7 actions (TalentController and InvitationController). They belong in ApiActionName.JobPortal of CatholicConnect.Unified
    /// (rule 0.22); this build was not allowed to change a shared project, so they are kept here as HiringActionName and AlertActionName are (a recorded
    /// deviation, known-deviations.md). The values are the action names, so the routes do not change when they move.
    /// </summary>
    public static class TalentActionName
    {
        /// <summary>Returns the filters of Talent Search (TalentController).</summary>
        public const string GetTalentFilters = nameof(GetTalentFilters);

        /// <summary>Returns one page of the people in reach (TalentController).</summary>
        public const string SearchTalent = nameof(SearchTalent);

        /// <summary>Returns the profile of one person in reach (TalentController).</summary>
        public const string GetTalentProfile = nameof(GetTalentProfile);

        /// <summary>Returns the invite form of one person (TalentController).</summary>
        public const string GetInviteJobs = nameof(GetInviteJobs);

        /// <summary>Invites a person to apply for a job (TalentController).</summary>
        public const string InviteToApply = nameof(InviteToApply);

        /// <summary>Returns one page of the unit's invitations (TalentController).</summary>
        public const string GetSentInvitations = nameof(GetSentInvitations);

        /// <summary>Withdraws a Pending invitation (TalentController).</summary>
        public const string WithdrawInvitation = nameof(WithdrawInvitation);

        /// <summary>Returns one page of the invitations the seeker received (InvitationController).</summary>
        public const string GetMyInvitations = nameof(GetMyInvitations);

        /// <summary>Answers an invitation Not Interested (InvitationController).</summary>
        public const string DeclineInvitation = nameof(DeclineInvitation);

        /// <summary>Returns one page of the employers the seeker blocked (InvitationController).</summary>
        public const string GetBlockedEmployers = nameof(GetBlockedEmployers);

        /// <summary>Removes the seeker's block of an employer (InvitationController).</summary>
        public const string UnblockEmployer = nameof(UnblockEmployer);
    }
}
