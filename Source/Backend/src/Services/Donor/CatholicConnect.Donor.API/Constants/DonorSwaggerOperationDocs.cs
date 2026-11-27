namespace CatholicConnect.Donor.API.Constants
{
    /// <summary>
    /// Swagger text of the Donor microservice, grouped per controller. The controller description is used in
    /// <c>[SwaggerTag(DonorSwaggerOperationDocs.{Feature}.ControllerDescription)]</c> on the controller; the operation summary and description
    /// are used in <c>[SwaggerOperation(Summary = DonorSwaggerOperationDocs.{Feature}.{Action}Summary, Description = DonorSwaggerOperationDocs.{Feature}.{Action}Description)]</c>
    /// on every action. Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and
    /// <c>{Action}Description</c> (one sentence).
    /// </summary>
    public static class DonorSwaggerOperationDocs
    {
        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of donor-app users: access token, organisation choice, role switch, session, password change and the forgot / reset password flow.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password and returns the access token, the user, the roles and the menu, or the organisations an Admin must choose from.";

            /// <summary>Summary of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchSummary = "Sign in from CFR";

            /// <summary>Description of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchDescription = "Exchanges the one-time code of a CFR app hub launch for the person's e-mail and signs in the matching donor-app user.";

            /// <summary>Summary of SelectOrganization.</summary>
            public const string SelectOrganizationSummary = "Select organization";

            /// <summary>Description of SelectOrganization.</summary>
            public const string SelectOrganizationDescription = "Chooses the organisation an Admin works in and returns a new access token, the user, the roles and the menu.";

            /// <summary>Summary of SwitchRole.</summary>
            public const string SwitchRoleSummary = "Switch role";

            /// <summary>Description of SwitchRole.</summary>
            public const string SwitchRoleDescription = "Switches the signed-in user to another role the user holds and returns a new access token and the menu of that role.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in user, the roles the user holds and the menu of the current role.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in user's password after checking the current password.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Forgot password";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Sends a one-time password reset link to the e-mail of an account; the answer is the same whatever the e-mail.";

            /// <summary>Summary of ResetPassword.</summary>
            public const string ResetPasswordSummary = "Reset password";

            /// <summary>Description of ResetPassword.</summary>
            public const string ResetPasswordDescription = "Sets a new password with the one-time token of a reset link.";
        }

        /// <summary>
        /// Swagger text of RegistrationController.
        /// </summary>
        public static class Registration
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Public sign-up of donors to an organisation: the organisations open for sign-up, the e-mail check and the sign-up.";

            /// <summary>Summary of GetOrganizations.</summary>
            public const string GetOrganizationsSummary = "Get organizations";

            /// <summary>Description of GetOrganizations.</summary>
            public const string GetOrganizationsDescription = "Returns the organisations with an active Donor licence that a donor can sign up to.";

            /// <summary>Summary of CheckEmail.</summary>
            public const string CheckEmailSummary = "Check email";

            /// <summary>Description of CheckEmail.</summary>
            public const string CheckEmailDescription = "Tells whether an e-mail is new, belongs to an existing account or is already a member of the organisation.";

            /// <summary>Summary of SignUp.</summary>
            public const string SignUpSummary = "Sign up";

            /// <summary>Description of SignUp.</summary>
            public const string SignUpDescription = "Creates a donor account in the organisation, or adds an existing account to it after checking its password; the role is always Donor.";
        }

        /// <summary>
        /// Swagger text of LookupController.
        /// </summary>
        public static class Lookup
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The look-up lists of the donor-app forms: states, countries and the relation types of family groups.";

            /// <summary>Summary of GetStates.</summary>
            public const string GetStatesSummary = "Get states";

            /// <summary>Description of GetStates.</summary>
            public const string GetStatesDescription = "Returns the states (id, name, abbreviation) of the address and organisation forms.";

            /// <summary>Summary of GetCountries.</summary>
            public const string GetCountriesSummary = "Get countries";

            /// <summary>Description of GetCountries.</summary>
            public const string GetCountriesDescription = "Returns the countries (id, name, code) of the address and organisation forms, United States first.";

            /// <summary>Summary of GetRelationTypes.</summary>
            public const string GetRelationTypesSummary = "Get relation types";

            /// <summary>Description of GetRelationTypes.</summary>
            public const string GetRelationTypesDescription = "Returns the relation types of family group members (Mother, Father).";
        }

        /// <summary>
        /// Swagger text of OrganizationController.
        /// </summary>
        public static class Organization
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Organisations of the platform for the SuperAdmin: list, add with the first Admin, edit, logo and the Donor and Event access rights.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get organizations";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the organisations with their licence, place and active donor count.";

            /// <summary>Summary of GetById.</summary>
            public const string GetByIdSummary = "Get organization";

            /// <summary>Description of GetById.</summary>
            public const string GetByIdDescription = "Returns every field of one organisation for the edit form.";

            /// <summary>Summary of Create.</summary>
            public const string CreateSummary = "Add organization";

            /// <summary>Description of Create.</summary>
            public const string CreateDescription = "Creates an organisation and its first Admin account (or makes the existing account with the e-mail its Admin).";

            /// <summary>Summary of Update.</summary>
            public const string UpdateSummary = "Update organization";

            /// <summary>Description of Update.</summary>
            public const string UpdateDescription = "Changes the fields, the licence and the Event access of an organisation; the e-mail is not editable.";

            /// <summary>Summary of UploadLogo.</summary>
            public const string UploadLogoSummary = "Upload logo";

            /// <summary>Description of UploadLogo.</summary>
            public const string UploadLogoDescription = "Stores the logo of an organisation (PNG, JPG or GIF, at most 1 MB), replacing the previous one.";

            /// <summary>Summary of GetLogo.</summary>
            public const string GetLogoSummary = "Get logo";

            /// <summary>Description of GetLogo.</summary>
            public const string GetLogoDescription = "Returns the logo of an organisation as an image file.";

            /// <summary>Summary of GetAccessRights.</summary>
            public const string GetAccessRightsSummary = "Get access rights";

            /// <summary>Description of GetAccessRights.</summary>
            public const string GetAccessRightsDescription = "Returns one page of the organisations whose licence has not ended, with the Donor and Event access switches.";

            /// <summary>Summary of SaveAccessRights.</summary>
            public const string SaveAccessRightsSummary = "Save access rights";

            /// <summary>Description of SaveAccessRights.</summary>
            public const string SaveAccessRightsDescription = "Switches the Donor and Event access of the organisations of one page on or off.";
        }

        /// <summary>
        /// Swagger text of DonorController.
        /// </summary>
        public static class Donor
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Donors of the Admin's organisation: list, groups, add, edit, password, photo, promote / demote, delete and the donor access rights.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get donors";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the members of the organisation with a join-date filter and a search on name, e-mail or phone.";

            /// <summary>Summary of GetById.</summary>
            public const string GetByIdSummary = "Get donor";

            /// <summary>Description of GetById.</summary>
            public const string GetByIdDescription = "Returns the profile and history of one member of the organisation.";

            /// <summary>Summary of Create.</summary>
            public const string CreateSummary = "Add donor";

            /// <summary>Description of Create.</summary>
            public const string CreateDescription = "Adds a donor to the organisation: a new account with the typed password, or an existing account that joins.";

            /// <summary>Summary of Update.</summary>
            public const string UpdateSummary = "Update donor";

            /// <summary>Description of Update.</summary>
            public const string UpdateDescription = "Changes the profile of a member of the organisation; the e-mail is not editable.";

            /// <summary>Summary of SetPassword.</summary>
            public const string SetPasswordSummary = "Set password";

            /// <summary>Description of SetPassword.</summary>
            public const string SetPasswordDescription = "Sets a donor's password (the strength rule applies).";

            /// <summary>Summary of Delete.</summary>
            public const string DeleteSummary = "Delete donor";

            /// <summary>Description of Delete.</summary>
            public const string DeleteDescription = "Removes a donor (role Donor only) from the organisation.";

            /// <summary>Summary of ChangeRole.</summary>
            public const string ChangeRoleSummary = "Promote or demote";

            /// <summary>Description of ChangeRole.</summary>
            public const string ChangeRoleDescription = "Promotes a donor to Admin, or demotes an Admin promoted from donor back to Donor.";

            /// <summary>Summary of UploadPhoto.</summary>
            public const string UploadPhotoSummary = "Upload photo";

            /// <summary>Description of UploadPhoto.</summary>
            public const string UploadPhotoDescription = "Stores the photo of a member (PNG, JPG or GIF, at most 1 MB), replacing the previous one.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns the photo of a member as an image file.";

            /// <summary>Summary of GetGroups.</summary>
            public const string GetGroupsSummary = "Get groups";

            /// <summary>Description of GetGroups.</summary>
            public const string GetGroupsDescription = "Returns one page of the donor groups of the organisation with their joined member count.";

            /// <summary>Summary of GetGroupMembers.</summary>
            public const string GetGroupMembersSummary = "Get group members";

            /// <summary>Description of GetGroupMembers.</summary>
            public const string GetGroupMembersDescription = "Returns the members of a group of the organisation with their status.";

            /// <summary>Summary of GetRights.</summary>
            public const string GetRightsSummary = "Get donor rights";

            /// <summary>Description of GetRights.</summary>
            public const string GetRightsDescription = "Returns one page of the donors who have signed in, with their Donor access switch.";

            /// <summary>Summary of GetDateRange.</summary>
            public const string GetDateRangeSummary = "Get donor list date range";

            /// <summary>Description of GetDateRange.</summary>
            public const string GetDateRangeDescription = "Returns the earliest and latest join date of the listed members (null when none), the default date filter of the donor list.";

            /// <summary>Summary of SaveRights.</summary>
            public const string SaveRightsSummary = "Save donor rights";

            /// <summary>Description of SaveRights.</summary>
            public const string SaveRightsDescription = "Switches the Donor access of the donors of one page on or off.";
        }

        /// <summary>
        /// Swagger text of ProfileController.
        /// </summary>
        public static class Profile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in user's own profile: read, save, photo and the read-only history.";

            /// <summary>Summary of Get.</summary>
            public const string GetSummary = "Get profile";

            /// <summary>Description of Get.</summary>
            public const string GetDescription = "Returns the signed-in user's profile and history.";

            /// <summary>Summary of Update.</summary>
            public const string UpdateSummary = "Update profile";

            /// <summary>Description of Update.</summary>
            public const string UpdateDescription = "Saves the signed-in user's profile; the e-mail is not editable.";

            /// <summary>Summary of UploadPhoto.</summary>
            public const string UploadPhotoSummary = "Upload photo";

            /// <summary>Description of UploadPhoto.</summary>
            public const string UploadPhotoDescription = "Stores the signed-in user's photo (PNG, JPG or GIF, at most 1 MB), replacing the previous one.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns the signed-in user's photo as an image file.";
        }

        /// <summary>
        /// Swagger text of GroupController.
        /// </summary>
        public static class Group
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in donor's groups: created and referred lists, add, edit, members, invitations, join / reject, exit and delete.";

            /// <summary>Summary of GetCreated.</summary>
            public const string GetCreatedSummary = "Get created groups";

            /// <summary>Description of GetCreated.</summary>
            public const string GetCreatedDescription = "Returns one page of the groups the signed-in donor created and still belongs to.";

            /// <summary>Summary of GetReferred.</summary>
            public const string GetReferredSummary = "Get referred groups";

            /// <summary>Description of GetReferred.</summary>
            public const string GetReferredDescription = "Returns one page of the signed-in donor's open invitations and of the groups he joined but did not create.";

            /// <summary>Summary of GetById.</summary>
            public const string GetByIdSummary = "Get group";

            /// <summary>Description of GetById.</summary>
            public const string GetByIdDescription = "Returns a group with its members, for a donor invited to or joined the group.";

            /// <summary>Summary of GetPendingInvitations.</summary>
            public const string GetPendingInvitationsSummary = "Get pending invitations";

            /// <summary>Description of GetPendingInvitations.</summary>
            public const string GetPendingInvitationsDescription = "Returns the invitations of e-mails that have no account yet, for a group admin.";

            /// <summary>Summary of Create.</summary>
            public const string CreateSummary = "Create group";

            /// <summary>Description of Create.</summary>
            public const string CreateDescription = "Creates a family or friends group with the signed-in donor as its creator and admin.";

            /// <summary>Summary of Invite.</summary>
            public const string InviteSummary = "Invite members";

            /// <summary>Description of Invite.</summary>
            public const string InviteDescription = "Invites e-mails to a group the signed-in donor administers; an e-mail without an account waits as a pending invitation.";

            /// <summary>Summary of Update.</summary>
            public const string UpdateSummary = "Update group";

            /// <summary>Description of Update.</summary>
            public const string UpdateDescription = "Saves the name and purpose of a group the signed-in donor administers.";

            /// <summary>Summary of UpdateMembers.</summary>
            public const string UpdateMembersSummary = "Update members";

            /// <summary>Description of UpdateMembers.</summary>
            public const string UpdateMembersDescription = "Saves the admin flag and, for a family group, the relation type of members of a group the signed-in donor administers.";

            /// <summary>Summary of Respond.</summary>
            public const string RespondSummary = "Join or reject";

            /// <summary>Description of Respond.</summary>
            public const string RespondDescription = "Accepts or rejects the signed-in donor's own invitation to a group.";

            /// <summary>Summary of Exit.</summary>
            public const string ExitSummary = "Exit group";

            /// <summary>Description of Exit.</summary>
            public const string ExitDescription = "Leaves a group the signed-in donor joined; a leaving admin hands admin to the member invited first.";

            /// <summary>Summary of MarkRead.</summary>
            public const string MarkReadSummary = "Mark invitation read";

            /// <summary>Description of MarkRead.</summary>
            public const string MarkReadDescription = "Marks the signed-in donor's own open invitation to a group as read.";

            /// <summary>Summary of Delete.</summary>
            public const string DeleteSummary = "Delete group";

            /// <summary>Description of Delete.</summary>
            public const string DeleteDescription = "Deletes a group; only its creator or a group admin may.";

            /// <summary>Summary of RemoveMember.</summary>
            public const string RemoveMemberSummary = "Remove member";

            /// <summary>Description of RemoveMember.</summary>
            public const string RemoveMemberDescription = "Removes a member (not the creator, not oneself) from a group the signed-in donor administers.";

            /// <summary>Summary of DeletePendingInvitation.</summary>
            public const string DeletePendingInvitationSummary = "Delete pending invitation";

            /// <summary>Description of DeletePendingInvitation.</summary>
            public const string DeletePendingInvitationDescription = "Deletes the invitation of an e-mail without an account from a group the signed-in donor administers.";
        }

        /// <summary>
        /// Swagger text of MembershipController.
        /// </summary>
        public static class Membership
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in donor's organisations: the referred (accepted) organisations, the open invitations and their answer.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get organizations";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the signed-in donor's referred organisations or open organisation invitations.";

            /// <summary>Summary of Respond.</summary>
            public const string RespondSummary = "Join or reject";

            /// <summary>Description of Respond.</summary>
            public const string RespondDescription = "Accepts or rejects the signed-in donor's own invitation to an organisation.";
        }

        /// <summary>
        /// Swagger text of SubscriptionController.
        /// </summary>
        public static class Subscription
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in donor's subscriptions to his organisations and joined groups, with their history.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get subscriptions";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns the signed-in donor's organisations and joined groups with the subscription of each.";

            /// <summary>Summary of GetOrganizationHistory.</summary>
            public const string GetOrganizationHistorySummary = "Get organization history";

            /// <summary>Description of GetOrganizationHistory.</summary>
            public const string GetOrganizationHistoryDescription = "Returns who referred the signed-in donor to one of his organisations, when, and when he joined.";

            /// <summary>Summary of GetGroupHistory.</summary>
            public const string GetGroupHistorySummary = "Get group history";

            /// <summary>Description of GetGroupHistory.</summary>
            public const string GetGroupHistoryDescription = "Returns who invited the signed-in donor to one of his groups, when, and when he joined.";

            /// <summary>Summary of GetLogo.</summary>
            public const string GetLogoSummary = "Get organization logo";

            /// <summary>Description of GetLogo.</summary>
            public const string GetLogoDescription = "Returns the logo of one of the signed-in donor's organisations as an image file.";

            /// <summary>Summary of SetOrganization.</summary>
            public const string SetOrganizationSummary = "Set organization subscription";

            /// <summary>Description of SetOrganization.</summary>
            public const string SetOrganizationDescription = "Subscribes the signed-in donor to one of his organisations or unsubscribes him; the value sent is the new value.";

            /// <summary>Summary of SetGroup.</summary>
            public const string SetGroupSummary = "Set group subscription";

            /// <summary>Description of SetGroup.</summary>
            public const string SetGroupDescription = "Subscribes the signed-in donor to a group he joined or unsubscribes him; the value sent is the new value.";
        }

        /// <summary>
        /// Swagger text of DonorImportController.
        /// </summary>
        public static class DonorImport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Import Donors wizard (template, validate, commit) and Revert Last Import of the Admin's organisation. The workbook is read in memory and never stored.";

            /// <summary>Summary of GetTemplate.</summary>
            public const string GetTemplateSummary = "Download import template";

            /// <summary>Description of GetTemplate.</summary>
            public const string GetTemplateDescription = "Returns DonorImport.xlsx: one worksheet with the 19 headers of the import, the date columns formatted mm/dd/yyyy.";

            /// <summary>Summary of Validate.</summary>
            public const string ValidateSummary = "Validate an import workbook";

            /// <summary>Description of Validate.</summary>
            public const string ValidateDescription = "Reads an .xlsx workbook (at most 2 MB and 2,000 donors) and returns every row with its errors and e-mail status; nothing is saved. A wrong header row answers 400.";

            /// <summary>Summary of Commit.</summary>
            public const string CommitSummary = "Import donors";

            /// <summary>Description of Commit.</summary>
            public const string CommitDescription = "Checks the edited rows again and imports them in one transaction: new accounts without a password, existing accounts join, members are skipped. Rows with errors answer 422.";

            /// <summary>Summary of GetRevertList.</summary>
            public const string GetRevertListSummary = "Get revert list";

            /// <summary>Description of GetRevertList.</summary>
            public const string GetRevertListDescription = "Returns one page of the accounts and memberships the last import created (accounts with a donation are left out).";

            /// <summary>Summary of Revert.</summary>
            public const string RevertSummary = "Revert last import";

            /// <summary>Description of Revert.</summary>
            public const string RevertDescription = "Marks the accounts and memberships of the last import deleted in one transaction and clears the list.";
        }

        /// <summary>
        /// Swagger text of EventController.
        /// </summary>
        public static class Event
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Donor's own events of the Admin's organisation: list, add, edit and delete with in-kind items, images, and the event picker.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get events";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the organisation's events with the shown status (an Active event past its end date is Completed), filtered by status and start date.";

            /// <summary>Summary of GetById.</summary>
            public const string GetByIdSummary = "Get event";

            /// <summary>Description of GetById.</summary>
            public const string GetByIdDescription = "Returns one event of the organisation with its in-kind items and image ids for the edit form.";

            /// <summary>Summary of Create.</summary>
            public const string CreateSummary = "Add event";

            /// <summary>Description of Create.</summary>
            public const string CreateDescription = "Creates an event of the organisation with its in-kind items; the name must not be used by another event of the organisation.";

            /// <summary>Summary of Update.</summary>
            public const string UpdateSummary = "Update event";

            /// <summary>Description of Update.</summary>
            public const string UpdateDescription = "Changes an event and its whole item list: items with an id are updated, items without one added, missing items removed.";

            /// <summary>Summary of Delete.</summary>
            public const string DeleteSummary = "Delete event";

            /// <summary>Description of Delete.</summary>
            public const string DeleteDescription = "Marks an event of the organisation deleted; donations and pledges keep it.";

            /// <summary>Summary of UploadImage.</summary>
            public const string UploadImageSummary = "Upload event image";

            /// <summary>Description of UploadImage.</summary>
            public const string UploadImageDescription = "Stores a PNG or JPEG image (at most 1 MB) of an event under a server-generated name; at most 5 images per event.";

            /// <summary>Summary of DeleteImage.</summary>
            public const string DeleteImageSummary = "Delete event image";

            /// <summary>Description of DeleteImage.</summary>
            public const string DeleteImageDescription = "Deletes an image of an event: the record, then the file.";

            /// <summary>Summary of GetImage.</summary>
            public const string GetImageSummary = "Get event image";

            /// <summary>Description of GetImage.</summary>
            public const string GetImageDescription = "Returns an image of an event as a file; the browser never receives a path.";

            /// <summary>Summary of GetPicker.</summary>
            public const string GetPickerSummary = "Get event picker";

            /// <summary>Description of GetPicker.</summary>
            public const string GetPickerDescription = "Returns the organisation's fund-raising events by name for the donation screens, deleted ones only when asked for.";

            /// <summary>Summary of GetDateRange.</summary>
            public const string GetDateRangeSummary = "Get event list date range";

            /// <summary>Description of GetDateRange.</summary>
            public const string GetDateRangeDescription = "Returns the earliest and latest start date of the organisation's events (null when none), the default date filter of the event list.";
        }

        /// <summary>
        /// Swagger text of CategoryController.
        /// </summary>
        public static class Category
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Charitable organisation donation categories of the Admin's organisation: list with the global category, add, rename, delete and the picker.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get categories";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the organisation's charitable donation categories and the global one, deleted ones only when asked for.";

            /// <summary>Summary of GetById.</summary>
            public const string GetByIdSummary = "Get category";

            /// <summary>Description of GetById.</summary>
            public const string GetByIdDescription = "Returns one not-deleted category of the organisation or the global one.";

            /// <summary>Summary of Create.</summary>
            public const string CreateSummary = "Add category";

            /// <summary>Description of Create.</summary>
            public const string CreateDescription = "Creates a category of the organisation; the name must not be used by another not-deleted category of the organisation or the global one.";

            /// <summary>Summary of Update.</summary>
            public const string UpdateSummary = "Update category";

            /// <summary>Description of Update.</summary>
            public const string UpdateDescription = "Renames a category of the organisation; the global category and other organisations' categories cannot be changed.";

            /// <summary>Summary of Delete.</summary>
            public const string DeleteSummary = "Delete category";

            /// <summary>Description of Delete.</summary>
            public const string DeleteDescription = "Marks a category of the organisation deleted; donations keep it.";

            /// <summary>Summary of GetPicker.</summary>
            public const string GetPickerSummary = "Get category picker";

            /// <summary>Description of GetPicker.</summary>
            public const string GetPickerDescription = "Returns the organisation's and the global categories that are not deleted, by name.";
        }

        /// <summary>
        /// Swagger text of InHandController.
        /// </summary>
        public static class InHand
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "In-hand cash, gifts and cheques of the Admin's organisation: the form lists, the group members, the offered items of an event and the save.";

            /// <summary>Summary of GetFormData.</summary>
            public const string GetFormDataSummary = "Get in-hand form lists";

            /// <summary>Description of GetFormData.</summary>
            public const string GetFormDataDescription = "Returns the donors, the groups with joined members, the fund-raising events and the categories of the organisation.";

            /// <summary>Summary of GetGroupMembers.</summary>
            public const string GetGroupMembersSummary = "Get group members";

            /// <summary>Description of GetGroupMembers.</summary>
            public const string GetGroupMembersDescription = "Returns the joined members of a group of the organisation.";

            /// <summary>Summary of GetEventItems.</summary>
            public const string GetEventItemsSummary = "Get event items";

            /// <summary>Description of GetEventItems.</summary>
            public const string GetEventItemsDescription = "Returns the offered (active, not deleted) items of a fund-raising event of the organisation; an empty list means a free-text gift.";

            /// <summary>Summary of Create.</summary>
            public const string CreateSummary = "Save in-hand donation";

            /// <summary>Description of Create.</summary>
            public const string CreateDescription = "Records a cash, gift or cheque donation received by hand, for an existing donor, a group member or a new donor, in one transaction.";
        }

        /// <summary>
        /// Swagger text of DonationController.
        /// </summary>
        public static class Donation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Donation Details of the Admin's organisation: online, in-hand and cheque lists, cheque approve and reject, the single donor view and the group donations.";

            /// <summary>Summary of GetOnline.</summary>
            public const string GetOnlineSummary = "Get online donations";

            /// <summary>Description of GetOnline.</summary>
            public const string GetOnlineDescription = "Returns one page of the paid online donations summed per donor (or group and member) and event, with the total.";

            /// <summary>Summary of GetOnlineHistory.</summary>
            public const string GetOnlineHistorySummary = "Get online donation history";

            /// <summary>Description of GetOnlineHistory.</summary>
            public const string GetOnlineHistoryDescription = "Returns the paid online donations of one row of the online list and their grand total.";

            /// <summary>Summary of GetInHand.</summary>
            public const string GetInHandSummary = "Get in-hand donations";

            /// <summary>Description of GetInHand.</summary>
            public const string GetInHandDescription = "Returns one page of the in-hand cash donations, gift lines and approved cheques, with the total.";

            /// <summary>Summary of GetCheques.</summary>
            public const string GetChequesSummary = "Get cheques";

            /// <summary>Description of GetCheques.</summary>
            public const string GetChequesDescription = "Returns one page of the cheques of any status, with the total.";

            /// <summary>Summary of SetChequeStatus.</summary>
            public const string SetChequeStatusSummary = "Approve or reject cheque";

            /// <summary>Description of SetChequeStatus.</summary>
            public const string SetChequeStatusDescription = "Approves or rejects a Submitted cheque of the organisation; a reject needs a reason.";

            /// <summary>Summary of GetDonorDonations.</summary>
            public const string GetDonorDonationsSummary = "Get donor donations";

            /// <summary>Description of GetDonorDonations.</summary>
            public const string GetDonorDonationsDescription = "Returns the profile and one page of the donations of a member of the organisation.";

            /// <summary>Summary of GetGroupDonations.</summary>
            public const string GetGroupDonationsSummary = "Get group donations";

            /// <summary>Description of GetGroupDonations.</summary>
            public const string GetGroupDonationsDescription = "Returns one page of the donations made for a group of the organisation.";
        }

        /// <summary>
        /// Swagger text of CommitmentController.
        /// </summary>
        public static class Commitment
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The signed-in donor's pledges: My Commitments (open item pledges and unpaid money pledges), the events he can pledge to, the pledge form, the save and the delete.";

            /// <summary>Summary of GetMine.</summary>
            public const string GetMineSummary = "Get my commitments";

            /// <summary>Description of GetMine.</summary>
            public const string GetMineDescription = "Returns one page of the caller's open item pledges and unpaid money pledges, newest first.";

            /// <summary>Summary of GetEventPicker.</summary>
            public const string GetEventPickerSummary = "Get events to pledge to";

            /// <summary>Description of GetEventPicker.</summary>
            public const string GetEventPickerDescription = "Returns the fund-raising, not-deleted events of the caller's organisations.";

            /// <summary>Summary of GetPledgeForm.</summary>
            public const string GetPledgeFormSummary = "Get pledge form";

            /// <summary>Description of GetPledgeForm.</summary>
            public const string GetPledgeFormDescription = "Returns the event, its offered items with the raised quantities and the caller's open pledges, and the caller's joined groups.";

            /// <summary>Summary of SavePledges.</summary>
            public const string SavePledgesSummary = "Save pledges";

            /// <summary>Description of SavePledges.</summary>
            public const string SavePledgesDescription = "Adds, updates in place or (quantity 0) removes the caller's open pledges of one event, individually or for a joined group, in one transaction.";

            /// <summary>Summary of DeleteMine.</summary>
            public const string DeleteMineSummary = "Delete my pledge";

            /// <summary>Description of DeleteMine.</summary>
            public const string DeleteMineDescription = "Removes the caller's open item pledge, or marks the caller's unpaid money pledge deleted.";
        }

        /// <summary>
        /// Swagger text of PledgeController.
        /// </summary>
        public static class Pledge
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Pledges of the Admin's organisation: the pledges list, the pledge status per item, the Confirm Donation page and the confirmation.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get pledges";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the open item pledges and unpaid money pledges of the organisation's events.";

            /// <summary>Summary of GetStatus.</summary>
            public const string GetStatusSummary = "Get pledge status";

            /// <summary>Description of GetStatus.</summary>
            public const string GetStatusDescription = "Returns one page of the required, committed, received and yet-to-receive quantities per item.";

            /// <summary>Summary of GetConfirmation.</summary>
            public const string GetConfirmationSummary = "Get confirmation page";

            /// <summary>Description of GetConfirmation.</summary>
            public const string GetConfirmationDescription = "Returns the donor, the event, the donor's open pledges of the event and the Admins who can receive.";

            /// <summary>Summary of Confirm.</summary>
            public const string ConfirmSummary = "Confirm received pledges";

            /// <summary>Description of Confirm.</summary>
            public const string ConfirmDescription = "Records the received quantities as in-kind gifts in one transaction; a smaller quantity leaves the rest of the pledge open.";
        }

        /// <summary>
        /// Swagger text of GivingController (Make Donation of the signed-in donor).
        /// </summary>
        public static class Giving
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Make Donation, My Giving and Failed Donations of the signed-in donor: the form and the save of a one-time (charged at once through the payment gateway), scheduled or recurring donation, the edit and stop of a schedule, and the lists of his giving.";

            /// <summary>Summary of GetDonationForm.</summary>
            public const string GetDonationFormSummary = "Get donation form";

            /// <summary>Description of GetDonationForm.</summary>
            public const string GetDonationFormDescription = "Returns the event or organisation header, whether the payment can be taken, the caller's joined groups and, for an organisation, its categories.";

            /// <summary>Summary of SaveDonation.</summary>
            public const string SaveDonationSummary = "Save donation";

            /// <summary>Description of SaveDonation.</summary>
            public const string SaveDonationDescription = "Saves a one-time donation and charges it through the payment gateway, or saves a schedule with all its instalments as Pending, in one transaction.";

            /// <summary>Summary of GetSchedule.</summary>
            public const string GetScheduleSummary = "Get schedule for edit";

            /// <summary>Description of GetSchedule.</summary>
            public const string GetScheduleDescription = "Returns a recurring donation or money pledge of the signed-in donor with the form of its event, whether it can still be changed and its values.";

            /// <summary>Summary of UpdateSchedule.</summary>
            public const string UpdateScheduleSummary = "Update schedule";

            /// <summary>Description of UpdateSchedule.</summary>
            public const string UpdateScheduleDescription = "Updates a recurring donation or money pledge of the signed-in donor in place, replacing only its open instalments; a money pledge changed to one time is charged now.";

            /// <summary>Summary of StopSchedule.</summary>
            public const string StopScheduleSummary = "Stop recurring";

            /// <summary>Description of StopSchedule.</summary>
            public const string StopScheduleDescription = "Stops a recurring donation of the signed-in donor: the open instalments dated on or after Stop On are cancelled and the date and comment recorded.";

            /// <summary>Summary of GetSingleGiving.</summary>
            public const string GetSingleGivingSummary = "Get single giving";

            /// <summary>Description of GetSingleGiving.</summary>
            public const string GetSingleGivingDescription = "Returns one page of the signed-in donor's (or his groups') one-time online and in-hand donations, filtered by online, type and status, with the total amount.";

            /// <summary>Summary of GetRecurringGiving.</summary>
            public const string GetRecurringGivingSummary = "Get recurring giving";

            /// <summary>Description of GetRecurringGiving.</summary>
            public const string GetRecurringGivingDescription = "Returns one page of the signed-in donor's active or inactive recurring donations, each with every instalment.";

            /// <summary>Summary of GetFailedDonations.</summary>
            public const string GetFailedDonationsSummary = "Get failed donations";

            /// <summary>Description of GetFailedDonations.</summary>
            public const string GetFailedDonationsDescription = "Returns one page of the signed-in donor's rejected online donations or rejected in-hand cheques with the reason.";
        }

        /// <summary>
        /// Swagger text of PaymentController (the payment provider's signed callbacks).
        /// </summary>
        public static class Payment
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Callbacks of the payment provider: anonymous, accepted only with a valid HMAC-SHA256 signature of the body in the X-Payment-Signature header.";

            /// <summary>Summary of Callback.</summary>
            public const string CallbackSummary = "Payment callback";

            /// <summary>Description of Callback.</summary>
            public const string CallbackDescription = "Records a signed payment status of a donation and applies it once per reference and status, forward transitions and the provider's later moves only.";

            /// <summary>Summary of OrganizationSettings.</summary>
            public const string OrganizationSettingsSummary = "Organisation payment settings";

            /// <summary>Description of OrganizationSettings.</summary>
            public const string OrganizationSettingsDescription = "Applies MattMoney's signed settings of a registered organisation: active, card and bank enabled; the organisation takes online payments only when active with a method.";
        }

        /// <summary>
        /// Swagger text of PaymentAccountController.
        /// </summary>
        public static class PaymentAccount
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "MattMoney accounts: the donor's saved-account page and the return from the MattMoney page, and the SuperAdmin registration of an organisation.";

            /// <summary>Summary of StartSetup.</summary>
            public const string StartSetupSummary = "Open the account page";

            /// <summary>Description of StartSetup.</summary>
            public const string StartSetupDescription = "Answers the MattMoney page where the signed-in donor adds or changes the saved account used for automatic charges.";

            /// <summary>Summary of Return.</summary>
            public const string ReturnSummary = "Record the page return";

            /// <summary>Description of Return.</summary>
            public const string ReturnDescription = "Records a signed return from the MattMoney page: the donor's MattMoney account and the payment's reference; the final status comes only from the signed callback.";

            /// <summary>Summary of RegisterOrganization.</summary>
            public const string RegisterOrganizationSummary = "Register an organisation";

            /// <summary>Description of RegisterOrganization.</summary>
            public const string RegisterOrganizationDescription = "Registers an organisation with MattMoney and keeps its key encrypted on the server; it takes payments after MattMoney activates it.";
        }

        /// <summary>
        /// Swagger text of WishlistController (My Wishlist of the signed-in donor).
        /// </summary>
        public static class Wishlist
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "My Wishlist of the signed-in donor: add and remove events, the list with Goal and Raised, the count, and the payment of chosen rows, each as a one-time donation charged through the payment gateway.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get wishlist";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the signed-in donor's wishlist (event, organisation, description, Goal, Raised, whether it can be paid) with his joined groups.";

            /// <summary>Summary of GetCount.</summary>
            public const string GetCountSummary = "Get wishlist count";

            /// <summary>Description of GetCount.</summary>
            public const string GetCountDescription = "Returns the number of events on the signed-in donor's wishlist.";

            /// <summary>Summary of Add.</summary>
            public const string AddSummary = "Add to wishlist";

            /// <summary>Description of Add.</summary>
            public const string AddDescription = "Adds a fund-raising event of the signed-in donor's organisations to his wishlist, restoring a removed row; an event already listed answers Already Added To Wishlist.";

            /// <summary>Summary of Remove.</summary>
            public const string RemoveSummary = "Remove from wishlist";

            /// <summary>Description of Remove.</summary>
            public const string RemoveDescription = "Removes a row of the signed-in donor's wishlist.";

            /// <summary>Summary of Pay.</summary>
            public const string PaySummary = "Pay wishlist";

            /// <summary>Description of Pay.</summary>
            public const string PayDescription = "Checks every row (event, group, payment set-up), then saves each row as a one-time donation, charges it with the stored method and returns the result per row.";
        }

        /// <summary>
        /// Swagger texts of EventDonorController (the donor-side events).
        /// </summary>
        public static class EventDonor
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The events a donor may see: the event cards of his organisations with Goal and Raised, the event details with the images, and the image files.";

            /// <summary>Summary of GetEvents.</summary>
            public const string GetEventsSummary = "Get event cards";

            /// <summary>Description of GetEvents.</summary>
            public const string GetEventsDescription = "Returns one page of the fund-raising events of the signed-in donor's organisations (Planning and Active by default, or one shown status), with Goal, Raised when shown, the share switch and whether Donate is offered.";

            /// <summary>Summary of GetEventDetails.</summary>
            public const string GetEventDetailsSummary = "Get event details";

            /// <summary>Description of GetEventDetails.</summary>
            public const string GetEventDetailsDescription = "Returns the details of an event the caller may see (a donor: of his organisations; an Admin: of his organisation, read only) with No of Donors Donated, the invitation and the images.";

            /// <summary>Summary of GetImage.</summary>
            public const string GetImageSummary = "Get event image";

            /// <summary>Description of GetImage.</summary>
            public const string GetImageDescription = "Returns an image file of an event the caller may see.";
        }

        /// <summary>
        /// Swagger texts of EventSettingController (Upcoming Events and Event Settings of the Admin).
        /// </summary>
        public static class EventSetting
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Upcoming Events and Event Settings of the Admin's organisation: the fund-raising events that start after today, and the Show Raised Amount and Event Survey switches of each event.";

            /// <summary>Summary of GetUpcoming.</summary>
            public const string GetUpcomingSummary = "Get upcoming events";

            /// <summary>Description of GetUpcoming.</summary>
            public const string GetUpcomingDescription = "Returns one page of the fund-raising, Planning or Active events of the organisation that start after today, with Goal and Raised.";

            /// <summary>Summary of GetSettings.</summary>
            public const string GetSettingsSummary = "Get event settings";

            /// <summary>Description of GetSettings.</summary>
            public const string GetSettingsDescription = "Returns one page of the fund-raising events of the organisation with their Show Raised Amount and Event Survey switches.";

            /// <summary>Summary of SaveSettings.</summary>
            public const string SaveSettingsSummary = "Save event settings";

            /// <summary>Description of SaveSettings.</summary>
            public const string SaveSettingsDescription = "Saves the two switches of events of the organisation, all or nothing.";
        }

        /// <summary>
        /// Swagger texts of EventShareController (event sharing).
        /// </summary>
        public static class EventShare
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Event sharing: share links for Facebook and Twitter, e-mail shares and Invite Donors (mail is off), group shares and the Shared Events of the donor's groups, and the share link landing (resolve before sign-in, accept after).";

            /// <summary>Summary of GetGroups.</summary>
            public const string GetGroupsSummary = "Get groups to share in";

            /// <summary>Description of GetGroups.</summary>
            public const string GetGroupsDescription = "Returns the signed-in donor's joined groups of the event's organisation where the event is not shared yet.";

            /// <summary>Summary of GetGroupSharedEvents.</summary>
            public const string GetGroupSharedEventsSummary = "Get shared events";

            /// <summary>Description of GetGroupSharedEvents.</summary>
            public const string GetGroupSharedEventsDescription = "Returns one page of the events shared in the signed-in donor's joined, subscribed groups (optionally one group).";

            /// <summary>Summary of CreateLink.</summary>
            public const string CreateLinkSummary = "Create share link";

            /// <summary>Description of CreateLink.</summary>
            public const string CreateLinkDescription = "Creates a share link (/share/{token}) of an event for Facebook or Twitter; the server keeps only the hash of the token.";

            /// <summary>Summary of ShareByEmail.</summary>
            public const string ShareByEmailSummary = "Share by e-mail";

            /// <summary>Description of ShareByEmail.</summary>
            public const string ShareByEmailDescription = "Creates one share link per address (1 to 10) for a donor's share or the Admin's Invite Donors; mail is off, so nothing is sent yet.";

            /// <summary>Summary of ShareToGroups.</summary>
            public const string ShareToGroupsSummary = "Share to groups";

            /// <summary>Description of ShareToGroups.</summary>
            public const string ShareToGroupsDescription = "Shares an event in joined groups of the signed-in donor (one share per event and group) and answers per group whether it was shared now.";

            /// <summary>Summary of Resolve.</summary>
            public const string ResolveSummary = "Resolve share link";

            /// <summary>Description of Resolve.</summary>
            public const string ResolveDescription = "Anonymous: returns only the event name and the organisation name of a valid share link; any other link gets one generic answer.";

            /// <summary>Summary of Accept.</summary>
            public const string AcceptSummary = "Accept share link";

            /// <summary>Description of Accept.</summary>
            public const string AcceptDescription = "Records the referral of the signed-in donor and makes him an accepted, subscribed member of the event's organisation; returns the event to open.";
        }

        /// <summary>
        /// Swagger texts of EventTreeController (Invited Tree and Giving Tree).
        /// </summary>
        public static class EventTree
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The referral trees of an event: the Invited Tree of the signed-in donor and the Giving Tree of the Admin's organisation, at most five levels, with each person's donated amount.";

            /// <summary>Summary of GetInvitedEvents.</summary>
            public const string GetInvitedEventsSummary = "Get Invited Tree events";

            /// <summary>Description of GetInvitedEvents.</summary>
            public const string GetInvitedEventsDescription = "Returns the fund-raising events of the signed-in donor's organisations for the Invited Tree picker.";

            /// <summary>Summary of GetInvitedTree.</summary>
            public const string GetInvitedTreeSummary = "Get Invited Tree";

            /// <summary>Description of GetInvitedTree.</summary>
            public const string GetInvitedTreeDescription = "Returns the signed-in donor and the people he referred to the event, down to five levels, with each one's donated amount and the event total.";

            /// <summary>Summary of GetGivingTreeEvents.</summary>
            public const string GetGivingTreeEventsSummary = "Get Giving Tree events";

            /// <summary>Description of GetGivingTreeEvents.</summary>
            public const string GetGivingTreeEventsDescription = "Returns the fund-raising events of the organisation for the Giving Tree picker.";

            /// <summary>Summary of GetGivingTree.</summary>
            public const string GetGivingTreeSummary = "Get Giving Tree";

            /// <summary>Description of GetGivingTree.</summary>
            public const string GetGivingTreeDescription = "Returns the referral forest of an event of the organisation, keeping the branches where someone gave, with each donor's amount and the event total.";
        }

        /// <summary>
        /// Swagger texts of FeedbackController (Add Feedback of a donor, the Admin's Feedback replies).
        /// </summary>
        public static class Feedback
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Donor feedback to an organisation (Appreciation, Improvement, Positive Notes) and the organisation Admin's one reply per feedback, with the donor's and the Admin's lists.";

            /// <summary>Summary of GetMyOrganizations.</summary>
            public const string GetMyOrganizationsSummary = "Get my feedback organisations";

            /// <summary>Description of GetMyOrganizations.</summary>
            public const string GetMyOrganizationsDescription = "Returns the signed-in donor's organisations with the total and replied counts of his feedback.";

            /// <summary>Summary of GetEvents.</summary>
            public const string GetEventsSummary = "Get feedback events";

            /// <summary>Description of GetEvents.</summary>
            public const string GetEventsDescription = "Returns the fund-raising events of one of the donor's organisations, or of the Admin's organisation.";

            /// <summary>Summary of GetMine.</summary>
            public const string GetMineSummary = "Get my feedback";

            /// <summary>Description of GetMine.</summary>
            public const string GetMineDescription = "Returns one page of the signed-in donor's feedback with the replies, newest first.";

            /// <summary>Summary of GetDonorSummary.</summary>
            public const string GetDonorSummarySummary = "Get feedback donors";

            /// <summary>Description of GetDonorSummary.</summary>
            public const string GetDonorSummaryDescription = "Returns one page of the donors with feedback to the Admin's organisation in the filter, with their total and replied counts.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get feedback list";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the feedback to the Admin's organisation in the filter, newest first.";

            /// <summary>Summary of GetDonors.</summary>
            public const string GetDonorsSummary = "Get feedback donor picker";

            /// <summary>Description of GetDonors.</summary>
            public const string GetDonorsDescription = "Returns the donors who posted feedback to the Admin's organisation.";

            /// <summary>Summary of Save.</summary>
            public const string SaveSummary = "Save feedback";

            /// <summary>Description of Save.</summary>
            public const string SaveDescription = "Saves a feedback of the signed-in donor to one of his organisations, optionally about one of its events.";

            /// <summary>Summary of Reply.</summary>
            public const string ReplySummary = "Reply to feedback";

            /// <summary>Description of Reply.</summary>
            public const string ReplyDescription = "Saves the Admin's reply to a feedback of his organisation; a feedback is replied once.";
        }

        /// <summary>
        /// Swagger texts of SurveyController (Survey Details, Create / Edit Survey, the Default Survey, the survey image).
        /// </summary>
        public static class Survey
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The survey builder: an organisation's event surveys (Admin) and the one default survey (SuperAdmin), with their questions, options and image.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get event surveys";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the Admin organisation's live event surveys with their question and respondent counts.";

            /// <summary>Summary of GetEventPicker.</summary>
            public const string GetEventPickerSummary = "Get survey events";

            /// <summary>Description of GetEventPicker.</summary>
            public const string GetEventPickerDescription = "Returns the Admin organisation's fund-raising Active or Completed events that have no live survey.";

            /// <summary>Summary of GetDefaultSurveyEvents.</summary>
            public const string GetDefaultSurveyEventsSummary = "Get default survey events";

            /// <summary>Description of GetDefaultSurveyEvents.</summary>
            public const string GetDefaultSurveyEventsDescription = "Returns one page of the Admin organisation's events with answers to the default survey.";

            /// <summary>Summary of GetDefault.</summary>
            public const string GetDefaultSummary = "Get default survey id";

            /// <summary>Description of GetDefault.</summary>
            public const string GetDefaultDescription = "Returns the id of the default survey, or 0 when none exists yet.";

            /// <summary>Summary of GetById.</summary>
            public const string GetByIdSummary = "Get survey";

            /// <summary>Description of GetById.</summary>
            public const string GetByIdDescription = "Returns a survey of the caller with its live questions and options for the editor.";

            /// <summary>Summary of GetImage.</summary>
            public const string GetImageSummary = "Get survey image";

            /// <summary>Description of GetImage.</summary>
            public const string GetImageDescription = "Returns the image of a survey the caller may see as a file; the browser never receives a path.";

            /// <summary>Summary of Create.</summary>
            public const string CreateSummary = "Create survey";

            /// <summary>Description of Create.</summary>
            public const string CreateDescription = "Creates an Admin's survey for one of his events, or the SuperAdmin's default survey, with 1 to 50 questions.";

            /// <summary>Summary of UploadImage.</summary>
            public const string UploadImageSummary = "Upload survey image";

            /// <summary>Description of UploadImage.</summary>
            public const string UploadImageDescription = "Stores a PNG, JPG or GIF image (at most 1 MB) of a survey under a server-generated name.";

            /// <summary>Summary of Update.</summary>
            public const string UpdateSummary = "Update survey";

            /// <summary>Description of Update.</summary>
            public const string UpdateDescription = "Updates the title and the questions of a survey; a changed answered question becomes a new question.";

            /// <summary>Summary of Delete.</summary>
            public const string DeleteSummary = "Delete survey";

            /// <summary>Description of Delete.</summary>
            public const string DeleteDescription = "Deletes a survey of the Admin's organisation that has no answer.";
        }

        /// <summary>
        /// Swagger texts of SurveySettingController (Survey Settings).
        /// </summary>
        public static class SurveySetting
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The organisation's survey switches: whether the default survey or the event surveys are offered after a donation.";

            /// <summary>Summary of Get.</summary>
            public const string GetSummary = "Get survey settings";

            /// <summary>Description of Get.</summary>
            public const string GetDescription = "Returns the Admin organisation's survey settings; without a saved row both kinds are enabled.";

            /// <summary>Summary of Save.</summary>
            public const string SaveSummary = "Save survey settings";

            /// <summary>Description of Save.</summary>
            public const string SaveDescription = "Saves the Admin organisation's survey settings; exactly one kind is enabled.";
        }

        /// <summary>
        /// Swagger texts of SurveyAnswerController (the post-donation survey, the donor's Survey page).
        /// </summary>
        public static class SurveyAnswer
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "A donor's survey answers: the survey offered after a donation to an event, the save, and the surveys he answered.";

            /// <summary>Summary of GetForEvent.</summary>
            public const string GetForEventSummary = "Get survey of an event";

            /// <summary>Description of GetForEvent.</summary>
            public const string GetForEventDescription = "Returns the survey offered to the signed-in donor for an event he can see, or null when nothing is offered.";

            /// <summary>Summary of GetMine.</summary>
            public const string GetMineSummary = "Get my answered surveys";

            /// <summary>Description of GetMine.</summary>
            public const string GetMineDescription = "Returns one page of the surveys the signed-in donor answered, one row per survey and event.";

            /// <summary>Summary of GetMyAnswers.</summary>
            public const string GetMyAnswersSummary = "Get my answers";

            /// <summary>Description of GetMyAnswers.</summary>
            public const string GetMyAnswersDescription = "Returns the signed-in donor's answers of one survey and event, read only.";

            /// <summary>Summary of Save.</summary>
            public const string SaveSummary = "Save answers";

            /// <summary>Description of Save.</summary>
            public const string SaveDescription = "Saves the signed-in donor's answers of a survey for an event, once per survey and event.";
        }

        /// <summary>
        /// Swagger texts of SurveyReportController (Survey Answered Details, Survey Report, Default Survey Report).
        /// </summary>
        public static class SurveyReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The answers of a survey: per question the answered count and per option its count and percentage, the respondents with their answers, and the Excel export.";

            /// <summary>Summary of GetSurveys.</summary>
            public const string GetSurveysSummary = "Get report surveys";

            /// <summary>Description of GetSurveys.</summary>
            public const string GetSurveysDescription = "Returns the surveys the caller may report on: the Admin's event surveys and the default survey for his events, or the SuperAdmin's default survey.";

            /// <summary>Summary of GetSummary.</summary>
            public const string GetSummarySummary = "Get survey summary";

            /// <summary>Description of GetSummary.</summary>
            public const string GetSummaryDescription = "Returns the questions of a survey with the answered count and each option's count and percentage, optionally for one event or question.";

            /// <summary>Summary of GetRespondents.</summary>
            public const string GetRespondentsSummary = "Get survey respondents";

            /// <summary>Description of GetRespondents.</summary>
            public const string GetRespondentsDescription = "Returns one page of the respondents of a survey with their answers, optionally those who chose one option of a question.";

            /// <summary>Summary of Export.</summary>
            public const string ExportSummary = "Export survey report";

            /// <summary>Description of Export.</summary>
            public const string ExportDescription = "Returns the report of a survey as an Excel workbook with a summary sheet and an answers sheet.";
        }

        /// <summary>
        /// Swagger texts of SurveyShareController (Send Survey and the survey link).
        /// </summary>
        public static class SurveyShare
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sending an event survey to donors and groups of the organisation with one private link each, and the survey link landing before and after sign-in.";

            /// <summary>Summary of GetDonors.</summary>
            public const string GetDonorsSummary = "Get survey share donors";

            /// <summary>Description of GetDonors.</summary>
            public const string GetDonorsDescription = "Returns one page of the organisation's donors the survey has not been sent to yet.";

            /// <summary>Summary of GetGroups.</summary>
            public const string GetGroupsSummary = "Get survey share groups";

            /// <summary>Description of GetGroups.</summary>
            public const string GetGroupsDescription = "Returns one page of the organisation's groups the survey has not been sent to yet.";

            /// <summary>Summary of Share.</summary>
            public const string ShareSummary = "Send survey";

            /// <summary>Description of Share.</summary>
            public const string ShareDescription = "Sends a survey to donors and to the members of groups, one private link per new recipient; mail is off, so nothing is mailed.";

            /// <summary>Summary of Resolve.</summary>
            public const string ResolveSummary = "Resolve survey link";

            /// <summary>Description of Resolve.</summary>
            public const string ResolveDescription = "Returns the survey title and the organisation name of a survey link; no sign-in is needed.";

            /// <summary>Summary of Open.</summary>
            public const string OpenSummary = "Open survey link";

            /// <summary>Description of Open.</summary>
            public const string OpenDescription = "Returns the survey and event of a survey link for its signed-in recipient.";
        }

        /// <summary>
        /// Swagger texts of DonorReportController (Donor List and Top Donor List).
        /// </summary>
        public static class DonorReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Donor List report of the organisation's donors with their groups, donated events, years of association and funds, and the Top Donor List, each with an Excel export.";

            /// <summary>Summary of GetFilters.</summary>
            public const string GetFiltersSummary = "Get donor list filters";

            /// <summary>Description of GetFilters.</summary>
            public const string GetFiltersDescription = "Returns the bounds of the Donor List range filters: the organisation's event count, the largest member funds total and the longest membership in years.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get donor list";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the Donor List with the filters, search and sort applied and the total of Funds Donated.";

            /// <summary>Summary of Export.</summary>
            public const string ExportSummary = "Export donor list";

            /// <summary>Description of Export.</summary>
            public const string ExportDescription = "Returns the filtered Donor List as an Excel workbook (at most 10,000 rows).";

            /// <summary>Summary of GetTopDonors.</summary>
            public const string GetTopDonorsSummary = "Get top donors";

            /// <summary>Description of GetTopDonors.</summary>
            public const string GetTopDonorsDescription = "Returns one page of the donors who gave to the organisation with their funds raised and estimated gift value, and both totals.";

            /// <summary>Summary of ExportTopDonors.</summary>
            public const string ExportTopDonorsSummary = "Export top donors";

            /// <summary>Description of ExportTopDonors.</summary>
            public const string ExportTopDonorsDescription = "Returns the Top Donor List as an Excel workbook (at most 10,000 rows).";
        }

        /// <summary>
        /// Swagger texts of DonationReportController (the donation reports).
        /// </summary>
        public static class DonationReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The donation reports of the organisation by event, by organisation category, by family group and by donor, for cash and online transfers or for gifts, each with an Excel export.";

            /// <summary>Summary of GetEventBased.</summary>
            public const string GetEventBasedSummary = "Get event based donations";

            /// <summary>Description of GetEventBased.</summary>
            public const string GetEventBasedDescription = "Returns one page of the donations to the organisation's events, grouped by event (and group), with the event, group and grand totals.";

            /// <summary>Summary of ExportEventBased.</summary>
            public const string ExportEventBasedSummary = "Export event based donations";

            /// <summary>Description of ExportEventBased.</summary>
            public const string ExportEventBasedDescription = "Returns the Event Based Donation report as an Excel workbook (at most 10,000 rows).";

            /// <summary>Summary of GetOrganizationBased.</summary>
            public const string GetOrganizationBasedSummary = "Get organization based donations";

            /// <summary>Description of GetOrganizationBased.</summary>
            public const string GetOrganizationBasedDescription = "Returns one page of the donations to the organisation itself, grouped by category (and group), with the category, group and grand totals.";

            /// <summary>Summary of ExportOrganizationBased.</summary>
            public const string ExportOrganizationBasedSummary = "Export organization based donations";

            /// <summary>Description of ExportOrganizationBased.</summary>
            public const string ExportOrganizationBasedDescription = "Returns the Organization Based Donation report as an Excel workbook (at most 10,000 rows).";

            /// <summary>Summary of GetFamily.</summary>
            public const string GetFamilySummary = "Get family donations";

            /// <summary>Description of GetFamily.</summary>
            public const string GetFamilyDescription = "Returns one page of the donations made as one family group of the organisation, with each member's relation and the grand total.";

            /// <summary>Summary of ExportFamily.</summary>
            public const string ExportFamilySummary = "Export family donations";

            /// <summary>Description of ExportFamily.</summary>
            public const string ExportFamilyDescription = "Returns Donation By Family as an Excel workbook (at most 10,000 rows).";

            /// <summary>Summary of GetIndividual.</summary>
            public const string GetIndividualSummary = "Get individual donations";

            /// <summary>Description of GetIndividual.</summary>
            public const string GetIndividualDescription = "Returns one page of one member's donations to the organisation, individual or as a group, with the grand total.";

            /// <summary>Summary of ExportIndividual.</summary>
            public const string ExportIndividualSummary = "Export individual donations";

            /// <summary>Description of ExportIndividual.</summary>
            public const string ExportIndividualDescription = "Returns Donation By Individuals as an Excel workbook (at most 10,000 rows).";
        }

        /// <summary>
        /// Swagger texts of FailedDonationReportController (the Admin Failed Donations report).
        /// </summary>
        public static class FailedDonationReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The organisation's online donations that completed without being funded and its rejected checks, with the grand total and an Excel export.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get failed donations";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the failed online donations (completed, neither Funded nor Pending) or of the rejected checks, with the grand total.";

            /// <summary>Summary of Export.</summary>
            public const string ExportSummary = "Export failed donations";

            /// <summary>Description of Export.</summary>
            public const string ExportDescription = "Returns one tab of the Failed Donations report as an Excel workbook (at most 10,000 rows).";
        }

        /// <summary>
        /// Swagger texts of GroupReportController (the Donor Groups report).
        /// </summary>
        public static class GroupReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The organisation's family and friends groups with their active and inactive members, and an Excel export.";

            /// <summary>Summary of GetGroups.</summary>
            public const string GetGroupsSummary = "Get report groups";

            /// <summary>Description of GetGroups.</summary>
            public const string GetGroupsDescription = "Returns the organisation's groups for the Group filter, with whether each is a family group.";

            /// <summary>Summary of GetList.</summary>
            public const string GetListSummary = "Get donor groups";

            /// <summary>Description of GetList.</summary>
            public const string GetListDescription = "Returns one page of the organisation's groups, family groups first, with their active and inactive member counts.";

            /// <summary>Summary of Export.</summary>
            public const string ExportSummary = "Export donor groups";

            /// <summary>Description of Export.</summary>
            public const string ExportDescription = "Returns the Donor Groups report as an Excel workbook (at most 10,000 rows).";
        }

        /// <summary>
        /// Swagger text of CfrSyncController.
        /// </summary>
        public static class CfrSync
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The CFR sync of an organisation, for the SuperAdmin: the Enable CFR switch, the push of the organisation and its users to CFR, who is already migrated, and the status of each push.";

            /// <summary>Summary of GetCfrSyncStatus.</summary>
            public const string GetCfrSyncStatusSummary = "Get the CFR sync status";

            /// <summary>Description of GetCfrSyncStatus.</summary>
            public const string GetCfrSyncStatusDescription = "Returns whether CFR is enabled for the organisation, whether it was synced, the primary administrator, the counts of synced, failed and not yet synced rows and the latest result of each push.";

            /// <summary>Summary of GetCfrSyncList.</summary>
            public const string GetCfrSyncListSummary = "List the CFR sync rows";

            /// <summary>Description of GetCfrSyncList.</summary>
            public const string GetCfrSyncListDescription = "Returns one page of the organisation and its eligible users with the CFR status of each (Success, Failed or Yet To Sync), searched by name or e-mail and sorted on the server.";

            /// <summary>Summary of UpdateCfrEnabled.</summary>
            public const string UpdateCfrEnabledSummary = "Enable or disable CFR";

            /// <summary>Description of UpdateCfrEnabled.</summary>
            public const string UpdateCfrEnabledDescription = "Turns CFR on or off for the organisation; turning it on needs an Admin account and pushes the organisation and the Admin account to CFR.";

            /// <summary>Summary of RunCfrSync.</summary>
            public const string RunCfrSyncSummary = "Sync users with CFR";

            /// <summary>Description of RunCfrSync.</summary>
            public const string RunCfrSyncDescription = "Sends the organisation, when it is not synced, and then the chosen users, or the next batch of users that are not synced yet, to CFR; users that already succeeded are skipped.";
        }

        /// <summary>
        /// Swagger texts of DashboardController (the Donor, Admin and Super Admin dashboards and the donor's notification bell).
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The home dashboards of the donor app: the donor's giving totals and recent activity, the Admin's funds, donors, events and chart, the Super Admin's organisation counters, and the donor's notification bell.";

            /// <summary>Summary of GetDonorDashboard.</summary>
            public const string GetDonorDashboardSummary = "Get donor dashboard";

            /// <summary>Description of GetDonorDashboard.</summary>
            public const string GetDonorDashboardDescription = "Returns the signed-in donor's totals, the 10 newest donations and commitments, and the 5 newest events shared with the donor's groups.";

            /// <summary>Summary of GetAdminDashboard.</summary>
            public const string GetAdminDashboardSummary = "Get admin dashboard";

            /// <summary>Description of GetAdminDashboard.</summary>
            public const string GetAdminDashboardDescription = "Returns the organisation's funds, donor, retention and event counts, licence days left, next and upcoming events, top donors, target-exceeded events and the funds chart of this year.";

            /// <summary>Summary of GetSuperAdminDashboard.</summary>
            public const string GetSuperAdminDashboardSummary = "Get super admin dashboard";

            /// <summary>Description of GetSuperAdminDashboard.</summary>
            public const string GetSuperAdminDashboardDescription = "Returns the number of organisations overall and of those created this calendar year.";

            /// <summary>Summary of GetNotifications.</summary>
            public const string GetNotificationsSummary = "Get notifications";

            /// <summary>Description of GetNotifications.</summary>
            public const string GetNotificationsDescription = "Returns the signed-in donor's 20 newest unread group invitations and their total count.";
        }
    }
}
