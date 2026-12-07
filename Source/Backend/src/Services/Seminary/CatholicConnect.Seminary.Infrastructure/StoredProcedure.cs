namespace CatholicConnect.Seminary.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Seminary microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Seminary schema (Seminary.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Seminary.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Seminary.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example SeminaryManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Seminary operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string SeminaryManage = "Seminary.usp_Seminary_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;SeminaryResult&gt;(StoredProcedure.SeminaryManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>
        /// Sign-in and access of the Seminary Portal (script 623_Seminary_Authentication.sql), selected by @ActionId: 1 get the account (with the password check),
        /// 2 list the memberships, 3 get the access of a membership on a feature, 4 get the menu, 5 record the sign-in.
        /// </summary>
        public const string AuthenticationManage = "Seminary.usp_Authentication_Manage";

        /// <summary>Seminary Profile (script 628), selected by @ActionId: 1 get, 2 update.</summary>
        public const string SeminaryProfileManage = "Seminary.usp_SeminaryProfile_Manage";

        /// <summary>Staff And Rights (script 628), selected by @ActionId: 1 add, 2 update, 3 end access, 4 get, 5 list, 6 rights, 7 save rights, 8 set password.</summary>
        public const string StaffManage = "Seminary.usp_Staff_Manage";

        /// <summary>Settings (script 628), selected by @ActionId: 1 get, 2 save year level, 3 delete year level, 4 move year level, 5 save grade, 6 delete grade, 7 save master value, 8 delete master value, 9 save settings.</summary>
        public const string SettingsManage = "Seminary.usp_Settings_Manage";

        /// <summary>
        /// Admissions (script 629), selected by @ActionId: 1 add, 2 get, 3 list, 4 lookups, 5 duplicates, 6 checklist item, 7 attach document, 8 get document, 9 accept, 10 return.
        /// </summary>
        public const string ApplicationManage = "Seminary.usp_Application_Manage";

        /// <summary>Admissions tab counts (script 644), one action (no @ActionId): the number of applications of the seminary, in all and by status.</summary>
        public const string ApplicationCounts = "Seminary.usp_Application_Counts";

        /// <summary>Seminarians (script 630), selected by @ActionId: 1 list, 2 get, 3 lookups, 4 change status, 5 get document.</summary>
        public const string SeminarianManage = "Seminary.usp_Seminarian_Manage";

        /// <summary>
        /// Formation (script 631), selected by @ActionId: 1 grid, 2 proposals, 3 lookups, 4 checks, 5 propose, 6 approve, 7 reject, 8 assign Formator, 9 spiritual director, 10 year levels,
        /// 11 out-of-order stage change, 12 the sponsor's decision on a leave.
        /// </summary>
        public const string FormationManage = "Seminary.usp_Formation_Manage";

        /// <summary>
        /// Evaluations (script 632), selected by @ActionId: 1 list, 2 get, 3 lookups, 4 open cycle, 5 save draft, 6 submit, 7 waive self-evaluation, 8 vote, 9 close review, 10 send back,
        /// 11 sign, 12 release, 13 correction.
        /// </summary>
        public const string EvaluationManage = "Seminary.usp_Evaluation_Manage";

        /// <summary>
        /// Academics (script 633), selected by @ActionId: 1 lookups, 2 courses, 3 course, 4 lock preview, 5 transcripts, 6 transcript, 7 add semester, 8 save course, 9 enroll, 10 remove
        /// enrollment, 11 save grades, 12 lock semester, 13 release transcript.
        /// </summary>
        public const string AcademicsManage = "Seminary.usp_Academics_Manage";

        /// <summary>
        /// Internships (script 634), selected by @ActionId: 1 lookups, 2 sites, 3 placements, 4 placement, 5 save site, 6 save placement, 7 site approval, 8 start, 9 confirm week,
        /// 10 supervisor evaluation, 11 review.
        /// </summary>
        public const string InternshipManage = "Seminary.usp_Internship_Manage";

        /// <summary>
        /// Milestones (script 635), selected by @ActionId: 1 lookups, 2 list, 3 get, 4 add, 5 save facts, 6 open voting, 7 vote, 8 send to sponsor, 9 decision, 10 ceremony.
        /// </summary>
        public const string MilestoneManage = "Seminary.usp_Milestone_Manage";

        /// <summary>
        /// Dashboard (script 643), selected by @ActionId: 1 get (figures, stages, admissions by month, staff, task counts, tasks, recent activity).
        /// </summary>
        public const string DashboardManage = "Seminary.usp_Dashboard_Manage";
    }
}
