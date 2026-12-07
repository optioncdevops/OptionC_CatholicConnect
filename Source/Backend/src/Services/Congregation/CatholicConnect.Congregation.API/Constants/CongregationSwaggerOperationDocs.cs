namespace CatholicConnect.Congregation.API.Constants
{
    /// <summary>
    /// Swagger text of the Congregation microservice, one nested class per feature: the controller description used in <c>[SwaggerTag(...)]</c> and a
    /// <c>{Action}Summary</c> / <c>{Action}Description</c> pair per action used in <c>[SwaggerOperation(...)]</c>.
    /// </summary>
    public static class CongregationSwaggerOperationDocs
    {
        /// <summary>
        /// Operation summaries and descriptions of the AuthenticationController (Congregation portal).
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of the Congregation portal (Provincials and Local Superiors): the Congregation access token, the profile, the password change and the forgot / reset password flow.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get the session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in congregation account, its role and the menu of the role (Congregation.ModuleFeature with the role's right), read fresh from the database.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in to the Congregation portal";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of a congregation account and answers the Congregation token (its own audience: no staff endpoint accepts it) with the account: role, congregation, province and house.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Request a password reset link";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Mails a one-time reset link to a congregation account; the answer is the same neutral message whether or not the e-mail belongs to an account.";

            /// <summary>Summary of ResetPassword.</summary>
            public const string ResetPasswordSummary = "Reset the password";

            /// <summary>Description of ResetPassword.</summary>
            public const string ResetPasswordDescription = "Sets a new password with the token of a reset or invite link; the token works once.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get the signed-in account";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the signed-in congregation account, read fresh: the same object as the user of the sign-in answer.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change the password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the password of the signed-in congregation account when the current password is right.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the DashboardController (Congregation portal).
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dashboard of the Congregation portal: counts of the dioceses, houses and members in the scope of the signed-in account.";

            /// <summary>Summary of GetDashboard.</summary>
            public const string GetDashboardSummary = "Get the portal dashboard";

            /// <summary>Description of GetDashboard.</summary>
            public const string GetDashboardDescription = "Returns the dioceses, houses, members, members in formation, away now and overdue, and the pending approvals (0 until approvals exist) of the congregation, the province or the house of a Local Superior.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the PresenceController (Congregation portal).
        /// </summary>
        public static class Presence
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dioceses where the congregation is present, read only in the Congregation portal (the diocese owns the presence and its agreement).";

            /// <summary>Summary of GetPresences.</summary>
            public const string GetPresencesSummary = "List the dioceses of the congregation";

            /// <summary>Description of GetPresences.</summary>
            public const string GetPresencesDescription = "Returns one page of the presences in the scope of the signed-in account (the congregation, the province, or the presence of the house of a Local Superior) with houses, members and away counts; search by diocese name prefix, sort by diocese, province, arrivedOn, status or agreementValidTo, optional status filter (1 Present, 2 Withdrawn).";

            /// <summary>Summary of GetPresence.</summary>
            public const string GetPresenceSummary = "Get one diocese of the congregation";

            /// <summary>Description of GetPresence.</summary>
            public const string GetPresenceDescription = "Returns one presence in scope with the agreement, the contact, the notes and the open parish links; one outside the scope is not found.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the HouseController (Congregation portal, RC7).
        /// </summary>
        public static class House
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The houses of the congregation in the Congregation portal.";

            /// <summary>Summary of GetHouseOptions.</summary>
            public const string GetHouseOptionsSummary = "Get the house types, houses and parishes for a select";

            /// <summary>Description of GetHouseOptions.</summary>
            public const string GetHouseOptionsDescription = "Returns the house types, the active houses in scope (of presenceId when given) and, with presenceId, at most 20 parishes of the diocese of the presence whose name starts with search.";

            /// <summary>Summary of GetHouses.</summary>
            public const string GetHousesSummary = "List the houses";

            /// <summary>Description of GetHouses.</summary>
            public const string GetHousesDescription = "Returns one page of the houses of every presence in scope (optional presenceId and isActive); search by name prefix, sort by name, diocese, type, parish, city, establishedOn or active. A Local Superior sees the own house only.";

            /// <summary>Summary of GetHouse.</summary>
            public const string GetHouseSummary = "Get a house";

            /// <summary>Description of GetHouse.</summary>
            public const string GetHouseDescription = "Returns one house in scope (the Diocese house detail); one of another congregation, province or (Local Superior) another house is not found.";

            /// <summary>Summary of SaveHouse.</summary>
            public const string SaveHouseSummary = "Add a house";

            /// <summary>Description of SaveHouse.</summary>
            public const string SaveHouseDescription = "Adds a house to a presence (diocese) of the congregation in scope with the rules of the Diocese house page; a Provincial only.";

            /// <summary>Summary of UpdateHouse.</summary>
            public const string UpdateHouseSummary = "Update a house";

            /// <summary>Description of UpdateHouse.</summary>
            public const string UpdateHouseDescription = "Updates a house in scope with the rules of the Diocese house page; a Local Superior may update the own house only.";

            /// <summary>Summary of DeleteHouse.</summary>
            public const string DeleteHouseSummary = "Delete a house";

            /// <summary>Description of DeleteHouse.</summary>
            public const string DeleteHouseDescription = "Deletes a house in scope; refused while it has current residents; a Provincial only.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the MemberController (Congregation portal, RC7).
        /// </summary>
        public static class Member
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The members of the congregation in the Congregation portal: the religious person, the membership and the transfer between dioceses.";

            /// <summary>Summary of GetMembers.</summary>
            public const string GetMembersSummary = "List the members";

            /// <summary>Description of GetMembers.</summary>
            public const string GetMembersDescription = "Returns one page of the members of every presence in scope (optional presenceId, houseId of the current residence, memberStatus); search by first or last name prefix, sort by name, diocese, house, kind, status, entryDate, firstProfessionDate or perpetualProfessionDate. A Local Superior sees the current residents of the house.";

            /// <summary>Summary of GetMember.</summary>
            public const string GetMemberSummary = "Get a member";

            /// <summary>Description of GetMember.</summary>
            public const string GetMemberDescription = "Returns one member in scope with the person (birth date, e-mail, mobile, address) and the congregation.";

            /// <summary>Summary of GetTransferHistory.</summary>
            public const string GetTransferHistorySummary = "Get the transfer history of a member";

            /// <summary>Description of GetTransferHistory.</summary>
            public const string GetTransferHistoryDescription = "Returns every move of a member in scope between the dioceses of the congregation, newest first; empty for a member outside the scope.";

            /// <summary>Summary of SaveMember.</summary>
            public const string SaveMemberSummary = "Add a member";

            /// <summary>Description of SaveMember.</summary>
            public const string SaveMemberDescription = "Creates the religious person (role by kind: religious man, seminarian or religious woman) in the diocese of the presence and the membership in one transaction (RC18); a Provincial only.";

            /// <summary>Summary of UpdateMember.</summary>
            public const string UpdateMemberSummary = "Update a member";

            /// <summary>Description of UpdateMember.</summary>
            public const string UpdateMemberDescription = "Updates the religious person and the membership of a member in scope; a pastor member keeps the person record.";

            /// <summary>Summary of TransferMember.</summary>
            public const string TransferMemberSummary = "Transfer a member to another diocese";

            /// <summary>Description of TransferMember.</summary>
            public const string TransferMemberDescription = "Moves a member to another presence of the congregation in scope (RC18): the same person row gets the new diocese, the membership the new presence, the open assignments in the old diocese end on the transfer date and a history row is kept; a Provincial only.";

            /// <summary>Summary of DeleteMember.</summary>
            public const string DeleteMemberSummary = "Delete a member";

            /// <summary>Description of DeleteMember.</summary>
            public const string DeleteMemberDescription = "Unlinks a member in scope (the open assignments end; the person row stays); a Provincial only.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the FormationController (Congregation portal, RC7).
        /// </summary>
        public static class Formation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The formation of the members in the Congregation portal: who is in formation, and the formation rows of a member.";

            /// <summary>Summary of GetFormation.</summary>
            public const string GetFormationSummary = "List the members in formation";

            /// <summary>Description of GetFormation.</summary>
            public const string GetFormationDescription = "Returns one page of the members in formation (the RC3 rule) of every presence in scope (optional presenceId and formationStageId on the current stage); search by name prefix, sort by name, diocese, kind, stage, since, entryDate, firstProfessionDate or perpetualProfessionDate.";

            /// <summary>Summary of GetMemberFormation.</summary>
            public const string GetMemberFormationSummary = "Get the formation of a member";

            /// <summary>Description of GetMemberFormation.</summary>
            public const string GetMemberFormationDescription = "Returns a member in scope with every formation row of the person in date order.";

            /// <summary>Summary of GetFormationStageOptions.</summary>
            public const string GetFormationStageOptionsSummary = "Get the formation stages";

            /// <summary>Description of GetFormationStageOptions.</summary>
            public const string GetFormationStageOptionsDescription = "Returns the active formation stages of the type of the congregation (men or women).";

            /// <summary>Summary of SaveMemberFormation.</summary>
            public const string SaveMemberFormationSummary = "Save a formation row";

            /// <summary>Description of SaveMemberFormation.</summary>
            public const string SaveMemberFormationDescription = "Adds a formation row of a member in scope (id null) or changes one of its rows; a pastor's formation is kept by the diocese.";

            /// <summary>Summary of DeleteMemberFormation.</summary>
            public const string DeleteMemberFormationSummary = "Delete a formation row";

            /// <summary>Description of DeleteMemberFormation.</summary>
            public const string DeleteMemberFormationDescription = "Deletes a formation row of a member in scope.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the AssignmentController (Congregation portal, RC7).
        /// </summary>
        public static class Assignment
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The assignments of the members in the Congregation portal; parish and diocesan posts wait for the approval of the diocese.";

            /// <summary>Summary of GetAssignments.</summary>
            public const string GetAssignmentsSummary = "List the assignments";

            /// <summary>Description of GetAssignments.</summary>
            public const string GetAssignmentsDescription = "Returns one page of the assignments of one member (memberId) or of the members of the presences in scope (optional presenceId); filters assignmentKind, status, approvalStatus; each row carries approvalStatus (1 Pending, 2 Approved, 3 Declined, null when no approval is needed) and approvalNote.";

            /// <summary>Summary of GetAssignment.</summary>
            public const string GetAssignmentSummary = "Get an assignment";

            /// <summary>Description of GetAssignment.</summary>
            public const string GetAssignmentDescription = "Returns one assignment in scope with its approval.";

            /// <summary>Summary of GetTargetOptions.</summary>
            public const string GetTargetOptionsSummary = "Get the places of an assignment kind";

            /// <summary>Description of GetTargetOptions.</summary>
            public const string GetTargetOptionsDescription = "Returns the places of a kind in the diocese of the presence (houses, works, at most 20 parish institutions or parishes by name prefix), the roles of the kind and, for kind 6, the countries; a Provincial only.";

            /// <summary>Summary of SaveAssignment.</summary>
            public const string SaveAssignmentSummary = "Add an assignment";

            /// <summary>Description of SaveAssignment.</summary>
            public const string SaveAssignmentDescription = "Adds an assignment to a member in scope with the rules of the Diocese assignment page; kinds 3 Parish Institution, 4 Parish Ministry and 5 Diocesan Institution Or Office start Pending until the diocese approves them (RC19); a Provincial only.";

            /// <summary>Summary of UpdateAssignment.</summary>
            public const string UpdateAssignmentSummary = "Update an assignment";

            /// <summary>Description of UpdateAssignment.</summary>
            public const string UpdateAssignmentDescription = "Updates an assignment in scope; a change of the kind, place, role or start of a kind 3 to 5 assignment sets it back to Pending; a Provincial only.";

            /// <summary>Summary of EndAssignment.</summary>
            public const string EndAssignmentSummary = "End an assignment";

            /// <summary>Description of EndAssignment.</summary>
            public const string EndAssignmentDescription = "Ends an assignment in scope on the given date (not before its start); a Provincial only.";

            /// <summary>Summary of DeleteAssignment.</summary>
            public const string DeleteAssignmentSummary = "Delete an assignment";

            /// <summary>Description of DeleteAssignment.</summary>
            public const string DeleteAssignmentDescription = "Deletes an assignment in scope; a Provincial only.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the AbsenceController (Congregation portal, RC7).
        /// </summary>
        public static class Absence
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The away and abroad records of the members in the Congregation portal.";

            /// <summary>Summary of GetAbsences.</summary>
            public const string GetAbsencesSummary = "List the absences";

            /// <summary>Description of GetAbsences.</summary>
            public const string GetAbsencesDescription = "Returns one page of the absences of one member (memberId) or of the members of the presences in scope (optional presenceId); status 1 Planned, 2 Away Now, 3 Overdue, 4 Returned.";

            /// <summary>Summary of GetAbsence.</summary>
            public const string GetAbsenceSummary = "Get an absence";

            /// <summary>Description of GetAbsence.</summary>
            public const string GetAbsenceDescription = "Returns one absence in scope.";

            /// <summary>Summary of GetAbsenceOptions.</summary>
            public const string GetAbsenceOptionsSummary = "Get the absence options";

            /// <summary>Description of GetAbsenceOptions.</summary>
            public const string GetAbsenceOptionsDescription = "Returns the active purposes, the countries and the country of the diocese of presenceId (null without a presence in scope).";

            /// <summary>Summary of SaveAbsence.</summary>
            public const string SaveAbsenceSummary = "Add an absence";

            /// <summary>Description of SaveAbsence.</summary>
            public const string SaveAbsenceDescription = "Records an absence of a member in scope with the rules of the Diocese page (no overlap).";

            /// <summary>Summary of UpdateAbsence.</summary>
            public const string UpdateAbsenceSummary = "Update an absence";

            /// <summary>Description of UpdateAbsence.</summary>
            public const string UpdateAbsenceDescription = "Updates an absence in scope.";

            /// <summary>Summary of RecordReturn.</summary>
            public const string RecordReturnSummary = "Record a return";

            /// <summary>Description of RecordReturn.</summary>
            public const string RecordReturnDescription = "Records the return of an absence in scope (not before its start).";

            /// <summary>Summary of DeleteAbsence.</summary>
            public const string DeleteAbsenceSummary = "Delete an absence";

            /// <summary>Description of DeleteAbsence.</summary>
            public const string DeleteAbsenceDescription = "Deletes an absence in scope.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the WorkController (Congregation portal, RC7).
        /// </summary>
        public static class Work
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The works of the congregation in the Congregation portal (schools, clinics, retreat houses...).";

            /// <summary>Summary of GetWorks.</summary>
            public const string GetWorksSummary = "List the works";

            /// <summary>Description of GetWorks.</summary>
            public const string GetWorksDescription = "Returns one page of the works of every presence in scope (optional presenceId, workTypeId, isActive); search by name prefix, sort by name, diocese, type, parish, city, startedOn or active.";

            /// <summary>Summary of GetWork.</summary>
            public const string GetWorkSummary = "Get a work";

            /// <summary>Description of GetWork.</summary>
            public const string GetWorkDescription = "Returns one work in scope (the Diocese work detail).";

            /// <summary>Summary of GetWorkOptions.</summary>
            public const string GetWorkOptionsSummary = "Get the work options";

            /// <summary>Description of GetWorkOptions.</summary>
            public const string GetWorkOptionsDescription = "Returns the active work types and, with presenceId, at most 20 parishes of the diocese of the presence whose name starts with search.";

            /// <summary>Summary of SaveWork.</summary>
            public const string SaveWorkSummary = "Add a work";

            /// <summary>Description of SaveWork.</summary>
            public const string SaveWorkDescription = "Adds a work to a presence in scope with the rules of the Diocese work page.";

            /// <summary>Summary of UpdateWork.</summary>
            public const string UpdateWorkSummary = "Update a work";

            /// <summary>Description of UpdateWork.</summary>
            public const string UpdateWorkDescription = "Updates a work in scope.";

            /// <summary>Summary of DeleteWork.</summary>
            public const string DeleteWorkSummary = "Delete a work";

            /// <summary>Description of DeleteWork.</summary>
            public const string DeleteWorkDescription = "Deletes a work in scope; refused while members are assigned to it.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the ParishController (Congregation portal, RC7).
        /// </summary>
        public static class Parish
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The parishes the congregation serves in or is entrusted with, in the Congregation portal; a proposed link waits for the approval of the diocese.";

            /// <summary>Summary of GetParishes.</summary>
            public const string GetParishesSummary = "List the parish links";

            /// <summary>Description of GetParishes.</summary>
            public const string GetParishesDescription = "Returns one page of the parish links of every presence in scope (optional presenceId, linkKind, status 1 current / 2 ended, approvalStatus); each row carries approvalStatus (null when the diocese entered the link) and approvalNote.";

            /// <summary>Summary of ProposeParish.</summary>
            public const string ProposeParishSummary = "Propose a parish link";

            /// <summary>Description of ProposeParish.</summary>
            public const string ProposeParishDescription = "Proposes a Serves In or Entrusted (men only) link of a presence in scope to a parish of its diocese; the link is Pending until the diocese approves it (RC19).";
        }

        /// <summary>
        /// Operation summaries and descriptions of the UserController (Congregation portal, Provincial only).
        /// </summary>
        public static class User
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The accounts a Provincial manages in the Congregation portal: invite, edit, deactivate and send a new password link to the Local Superiors of the houses in scope.";

            /// <summary>Summary of GetUsers.</summary>
            public const string GetUsersSummary = "List the portal accounts";

            /// <summary>Description of GetUsers.</summary>
            public const string GetUsersDescription = "Returns one page of the accounts of the congregation within the province of the Provincial; search by first name, last name or e-mail prefix, sort by name, email, role, province, house, diocese, status or lastSignInAt, optional role and isActive filters.";

            /// <summary>Summary of GetUser.</summary>
            public const string GetUserSummary = "Get a portal account";

            /// <summary>Description of GetUser.</summary>
            public const string GetUserDescription = "Returns one account in the scope of the Provincial; one of another congregation or province is not found.";

            /// <summary>Summary of SaveUser.</summary>
            public const string SaveUserSummary = "Invite a Local Superior";

            /// <summary>Description of SaveUser.</summary>
            public const string SaveUserDescription = "Creates the account of the Local Superior of a house in scope and mails an invite link (valid 7 days) that sets the password; the e-mail must not be used by another account.";

            /// <summary>Summary of UpdateUser.</summary>
            public const string UpdateUserSummary = "Update a Local Superior";

            /// <summary>Description of UpdateUser.</summary>
            public const string UpdateUserDescription = "Updates the names, e-mail and house of a Local Superior in scope (Provincials are managed by Acutis).";

            /// <summary>Summary of DeactivateUser.</summary>
            public const string DeactivateUserSummary = "Deactivate a Local Superior";

            /// <summary>Description of DeactivateUser.</summary>
            public const string DeactivateUserDescription = "Deactivates a Local Superior in scope: the account can no longer sign in and its open session is refused on the next request.";

            /// <summary>Summary of ResetUserPassword.</summary>
            public const string ResetUserPasswordSummary = "Send a new password link";

            /// <summary>Description of ResetUserPassword.</summary>
            public const string ResetUserPasswordDescription = "Mails a new one-time password link (valid 7 days) to a Local Superior in scope; earlier links stop working.";
        }

        /// <summary>
        /// Swagger text of ReportController (Congregation portal, Religious Congregations RC9).
        /// </summary>
        public static class Report
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The reports of the Congregation portal in the scope of the signed-in account: the summary per diocese, the members away and overdue and the temporary assignments ending.";

            /// <summary>Summary of GetSummary.</summary>
            public const string GetSummarySummary = "Portal report: summary";

            /// <summary>Description of GetSummary.</summary>
            public const string GetSummaryDescription = "Returns one page of the dioceses where the congregation is present (in the province, or the Local Superior's house) with the member and house counts.";

            /// <summary>Summary of GetAwayMembers.</summary>
            public const string GetAwayMembersSummary = "Portal report: away and overdue";

            /// <summary>Description of GetAwayMembers.</summary>
            public const string GetAwayMembersDescription = "Returns one page of the members in scope who are away now or overdue, with the abroad flag.";

            /// <summary>Summary of GetAssignmentsEnding.</summary>
            public const string GetAssignmentsEndingSummary = "Portal report: assignments ending";

            /// <summary>Description of GetAssignmentsEnding.</summary>
            public const string GetAssignmentsEndingDescription = "Returns one page of the temporary assignments of the members in scope that end within the given number of days or are overdue.";
        }

        /// <summary>
        /// Swagger text of SeminaryController (Seminaries, the Congregation portal's own seminaries).
        /// </summary>
        public static class Seminary
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The seminaries of the signed-in Provincial's congregation: Add Seminary with its first Seminary Portal Administrator, Edit and Activate / Deactivate (a seminary is never deleted).";

            /// <summary>Summary of GetSeminaries.</summary>
            public const string GetSeminariesSummary = "Get Seminaries";

            /// <summary>Description of GetSeminaries.</summary>
            public const string GetSeminariesDescription = "Returns one page of the seminaries of the signed-in Provincial's congregation, searched and sorted on the server.";

            /// <summary>Summary of GetSeminary.</summary>
            public const string GetSeminarySummary = "Get Seminary";

            /// <summary>Description of GetSeminary.</summary>
            public const string GetSeminaryDescription = "Returns one seminary with its stages and its Administrator.";

            /// <summary>Summary of GetSeminaryOptions.</summary>
            public const string GetSeminaryOptionsSummary = "Get Seminary Options";

            /// <summary>Description of GetSeminaryOptions.</summary>
            public const string GetSeminaryOptionsDescription = "Returns the dioceses, states and countries of the Add and Edit Seminary form.";

            /// <summary>Summary of SaveSeminary.</summary>
            public const string SaveSeminarySummary = "Save Seminary";

            /// <summary>Description of SaveSeminary.</summary>
            public const string SaveSeminaryDescription = "Adds a seminary owned by the signed-in owner and creates its first Seminary Portal Administrator.";

            /// <summary>Summary of UpdateSeminary.</summary>
            public const string UpdateSeminarySummary = "Update Seminary";

            /// <summary>Description of UpdateSeminary.</summary>
            public const string UpdateSeminaryDescription = "Changes the details and stages of a seminary the signed-in owner owns.";

            /// <summary>Summary of SetSeminaryStatus.</summary>
            public const string SetSeminaryStatusSummary = "Set Seminary Status";

            /// <summary>Description of SetSeminaryStatus.</summary>
            public const string SetSeminaryStatusDescription = "Activates or deactivates a seminary the signed-in owner owns.";
        }
    }
}
