namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// The action name of the phase JP8 action (JobController.GetAudienceGroups). It belongs in ApiActionName.JobPortal of CatholicConnect.Unified, next to
    /// GetAudiencePlaces (rule 0.22); this build was not allowed to change a shared project, so it is kept here as TalentActionName, HiringActionName and
    /// AlertActionName are (a recorded deviation, known-deviations.md). The value is the action name, so the route does not change when it moves.
    /// </summary>
    public static class GroupActionName
    {
        /// <summary>Returns one page of the groups (ministry bodies or congregations) a poster may choose for a job's audience (JobController).</summary>
        public const string GetAudienceGroups = nameof(GetAudienceGroups);
    }
}
