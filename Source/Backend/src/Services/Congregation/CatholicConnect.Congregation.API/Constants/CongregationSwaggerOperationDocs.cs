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
            public const string GetTargetOptionsDescription = "Returns the places of a kind in the diocese of the presence (houses; at most 20 institutions of the register or parishes by name prefix: kind 2 is the institution picker, any live, active institution of a diocese where the congregation is present), the roles of the kind and, for kind 6, the countries; a Provincial only.";

            /// <summary>Summary of GetJobRoleOptions.</summary>
            public const string GetJobRoleOptionsSummary = "Get the job roles of an institution for an assignment";

            /// <summary>Description of GetJobRoleOptions.</summary>
            public const string GetJobRoleOptionsDescription = "Returns the active job roles of one institution of the diocese of an active presence in scope (Id, Name, in display order) for the Job Role select of an assignment of kind Institution; a Provincial only.";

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
        /// Operation summaries and descriptions of the InstitutionController (Congregation portal, Institutions phase IN1).
        /// </summary>
        public static class Institution
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The institutions the congregation owns through its presences in the dioceses (schools, hospitals, retreat houses...), on the shared institution register.";

            /// <summary>Summary of GetInstitutions.</summary>
            public const string GetInstitutionsSummary = "List the institutions";

            /// <summary>Description of GetInstitutions.</summary>
            public const string GetInstitutionsDescription = "Returns one page of the institutions the congregation owns through its presences, in every diocese (server-side paging, search by name or code prefix, sort, type and status filters).";

            /// <summary>Summary of GetInstitution.</summary>
            public const string GetInstitutionSummary = "Get an institution";

            /// <summary>Description of GetInstitution.</summary>
            public const string GetInstitutionDescription = "Returns one institution of the congregation with its owner, its supporting parishes and whether the caller may change it.";

            /// <summary>Summary of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsSummary = "Get the institution options";

            /// <summary>Description of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsDescription = "Returns the institution types, the parishes of the dioceses the congregation is present in (each with its diocese) and the owners it may choose (its active presences).";

            /// <summary>Summary of GetSimilarInstitutions.</summary>
            public const string GetSimilarInstitutionsSummary = "Get similar institution names";

            /// <summary>Description of GetSimilarInstitutions.</summary>
            public const string GetSimilarInstitutionsDescription = "Returns the institutions with a similar name in the diocese of the chosen presence, so a duplicate is not added.";

            /// <summary>Summary of GetInstitutionAdministrators.</summary>
            public const string GetInstitutionAdministratorsSummary = "Get the administrators";

            /// <summary>Description of GetInstitutionAdministrators.</summary>
            public const string GetInstitutionAdministratorsDescription = "Returns the current administrators of an institution of the congregation.";

            /// <summary>Summary of SaveInstitution.</summary>
            public const string SaveInstitutionSummary = "Add an institution";

            /// <summary>Description of SaveInstitution.</summary>
            public const string SaveInstitutionDescription = "Adds an institution owned by an active presence of the congregation (kind 3) with its first administrator; refused when the congregation is not present in that diocese.";

            /// <summary>Summary of UpdateInstitution.</summary>
            public const string UpdateInstitutionSummary = "Update an institution";

            /// <summary>Description of UpdateInstitution.</summary>
            public const string UpdateInstitutionDescription = "Updates an institution the congregation owns; the owner may move between its active presences.";

            /// <summary>Summary of CloseInstitution.</summary>
            public const string CloseInstitutionSummary = "Close an institution";

            /// <summary>Description of CloseInstitution.</summary>
            public const string CloseInstitutionDescription = "Closes an institution the congregation owns with the date and the reason.";

            /// <summary>Summary of ReopenInstitution.</summary>
            public const string ReopenInstitutionSummary = "Reopen an institution";

            /// <summary>Description of ReopenInstitution.</summary>
            public const string ReopenInstitutionDescription = "Reopens a closed institution the congregation owns.";

            /// <summary>Summary of RevokeInstitutionAdministrator.</summary>
            public const string RevokeInstitutionAdministratorSummary = "Revoke the Institution portal access of an administrator";

            /// <summary>Description of RevokeInstitutionAdministrator.</summary>
            public const string RevokeInstitutionAdministratorDescription = "Revokes the Institution portal access of the current administrators (no staffId) or of one staff member of an institution the congregation owns: the sign-in to that institution is switched off, unused password links are cancelled and the account loses the portal when no other institution is left.";

            /// <summary>Summary of ReplaceInstitutionAdministrator.</summary>
            public const string ReplaceInstitutionAdministratorSummary = "Name a new administrator of an institution";

            /// <summary>Description of ReplaceInstitutionAdministrator.</summary>
            public const string ReplaceInstitutionAdministratorDescription = "Names a new administrator of an open institution the congregation owns: the current administrators lose their Institution portal access and are ended, the new one is added with the same job role and invited by e-mail.";

            /// <summary>Summary of DeleteInstitution.</summary>
            public const string DeleteInstitutionSummary = "Delete an institution";

            /// <summary>Description of DeleteInstitution.</summary>
            public const string DeleteInstitutionDescription = "Deletes an institution entered by mistake that the congregation owns.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the InstitutionParishController (Congregation portal, Institutions phase IN1).
        /// </summary>
        public static class InstitutionParish
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The parishes that support an institution of the congregation.";

            /// <summary>Summary of GetSupportingParishes.</summary>
            public const string GetSupportingParishesSummary = "List the supporting parishes";

            /// <summary>Description of GetSupportingParishes.</summary>
            public const string GetSupportingParishesDescription = "Returns the current and past supporting parishes of an institution of the congregation, current ones first.";

            /// <summary>Summary of SaveSupportingParish.</summary>
            public const string SaveSupportingParishSummary = "Add a supporting parish";

            /// <summary>Description of SaveSupportingParish.</summary>
            public const string SaveSupportingParishDescription = "Adds a parish of the institution's diocese as a supporting parish of an institution the congregation owns.";

            /// <summary>Summary of EndSupportingParish.</summary>
            public const string EndSupportingParishSummary = "End a supporting parish";

            /// <summary>Description of EndSupportingParish.</summary>
            public const string EndSupportingParishDescription = "Ends the support of a parish for an institution the congregation owns.";

            /// <summary>Summary of DeleteSupportingParish.</summary>
            public const string DeleteSupportingParishSummary = "Delete a supporting parish";

            /// <summary>Description of DeleteSupportingParish.</summary>
            public const string DeleteSupportingParishDescription = "Deletes a supporting parish entered by mistake from an institution the congregation owns.";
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
        /// Swagger texts of InstitutionReportController (Institutions phase IN4).
        /// </summary>
        public static class InstitutionReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Institutions report and the Institutions dashboard card of the Congregation portal, in the scope of the token: paged, searched and sorted on the server, read only.";

            /// <summary>Summary of GetInstitutionReport.</summary>
            public const string GetInstitutionReportSummary = "Institutions report";

            /// <summary>Description of GetInstitutionReport.</summary>
            public const string GetInstitutionReportDescription = "Returns one page of the institutions of the scope with their type, owner, diocese, located-in parish, head, current staff, staff who can sign in, dates and status.";

            /// <summary>Summary of GetInstitutionReportSummary.</summary>
            public const string GetInstitutionReportSummarySummary = "Institutions report: dashboard counts";

            /// <summary>Description of GetInstitutionReportSummary.</summary>
            public const string GetInstitutionReportSummaryDescription = "Returns the total, active and closed institutions of the scope, the counts by owner kind and by type, and on the Parish portal the owned, located-in and supported counts.";

            /// <summary>Summary of GetInstitutionReportOptions.</summary>
            public const string GetInstitutionReportOptionsSummary = "Institutions report: filters";

            /// <summary>Description of GetInstitutionReportOptions.</summary>
            public const string GetInstitutionReportOptionsDescription = "Returns the active institution types and the parishes of the scope for the filters of the Institutions report.";
        }

        /// <summary>
        /// Swagger text of InstitutionComplianceController (the Safe Environment Compliance report, Institutions phase IN5).
        /// </summary>
        public static class InstitutionCompliance
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The Safe Environment Compliance report of the institutions in the caller's scope: counts of current staff by status, no names.";

            /// <summary>Summary of GetInstitutionCompliance.</summary>
            public const string GetInstitutionComplianceSummary = "Safe environment compliance";

            /// <summary>Description of GetInstitutionCompliance.</summary>
            public const string GetInstitutionComplianceDescription = "Returns one page of the active institutions of the scope with the counts of current staff compliant, due soon, expired and not cleared.";

            /// <summary>Summary of GetInstitutionComplianceSummary.</summary>
            public const string GetInstitutionComplianceSummarySummary = "Safe environment compliance totals";

            /// <summary>Description of GetInstitutionComplianceSummary.</summary>
            public const string GetInstitutionComplianceSummaryDescription = "Returns the totals of the Safe Environment Compliance report over the whole scope.";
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
