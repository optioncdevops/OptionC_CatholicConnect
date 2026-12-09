namespace CatholicConnect.Event.API.Constants
{
    /// <summary>
    /// Swagger text of the Event microservice. The controller description is used in
    /// <c>[SwaggerTag(EventSwaggerOperationDocs.EventControllerDescription)]</c> on the controller; the operation summary and description are used in
    /// <c>[SwaggerOperation(Summary = EventSwaggerOperationDocs.GetXxxSummary, Description = EventSwaggerOperationDocs.GetXxxDescription)]</c> on every action.
    /// Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and <c>{Action}Description</c>
    /// (one sentence), grouped in a nested class per feature.
    /// </summary>
    public static class EventSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string EventControllerDescription = "Endpoints for Event operations.";

        /// <summary>
        /// Swagger text of SessionController.
        /// </summary>
        public static class Session
        {
            /// <summary>Description of SessionController.</summary>
            public const string ControllerDescription = "Ends the session of an Event portal user or a participant.";

            /// <summary>Summary of SignOut.</summary>
            public const string SignOutSummary = "Sign out";

            /// <summary>Description of SignOut.</summary>
            public const string SignOutDescription = "Puts the token of the request on the deny list, so a copy of it is refused with 401 from now on.";
        }

        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of Event portal users: access token, session, role switch and password change.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of an Event portal user and returns the access token, the user, the roles and the menu.";

            /// <summary>Summary of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchSummary = "Sign in from CFR";

            /// <summary>Description of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchDescription = "Exchanges the one-time code of a CFR app hub launch for the person's e-mail and signs in the matching Event portal user.";

            /// <summary>Summary of SwitchRole.</summary>
            public const string SwitchRoleSummary = "Switch role";

            /// <summary>Description of SwitchRole.</summary>
            public const string SwitchRoleDescription = "Issues a new access token and menu for another role the signed-in user holds.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in user, the roles and the menu of the current role, read fresh from the database.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in user's password after checking the current one.";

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
        /// Swagger text of SupportDataController.
        /// </summary>
        public static class SupportData
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The lists an event refers to: the locations, categories, event types, statuses, offer types, payment types, task categories and ticket types of the signed-in user's parish, and the global country and state lists.";

            /// <summary>Summary of GetSupportData.</summary>
            public const string GetSupportDataSummary = "Get a support data list";

            /// <summary>Description of GetSupportData.</summary>
            public const string GetSupportDataDescription = "Returns one page of a list of the parish (searched by the start of the name and sorted by name in the database) and copies the default set of the list on its first use.";

            /// <summary>Summary of GetSupportDataById.</summary>
            public const string GetSupportDataByIdSummary = "Get a support data row";

            /// <summary>Description of GetSupportDataById.</summary>
            public const string GetSupportDataByIdDescription = "Returns one row of a list of the parish for the edit form, or 404 when the parish has no such row in that list.";

            /// <summary>Summary of SaveSupportData.</summary>
            public const string SaveSupportDataSummary = "Add a support data row";

            /// <summary>Description of SaveSupportData.</summary>
            public const string SaveSupportDataDescription = "Adds a row to a list of the parish and returns its identifier, or 409 when the name already exists in the list.";

            /// <summary>Summary of UpdateSupportData.</summary>
            public const string UpdateSupportDataSummary = "Rename a support data row";

            /// <summary>Description of UpdateSupportData.</summary>
            public const string UpdateSupportDataDescription = "Renames a row of a list of the parish, or answers 404 when the parish has no such row and 409 when the name already exists.";

            /// <summary>Summary of DeleteSupportData.</summary>
            public const string DeleteSupportDataSummary = "Delete a support data row";

            /// <summary>Description of DeleteSupportData.</summary>
            public const string DeleteSupportDataDescription = "Deletes a row of a list of the parish, or answers 404 when the parish has no such row and 409 when other records refer to it.";

            /// <summary>Summary of GetCountries.</summary>
            public const string GetCountriesSummary = "Get the countries";

            /// <summary>Description of GetCountries.</summary>
            public const string GetCountriesDescription = "Returns one page of the global country list (read only), searched by the start of the name.";

            /// <summary>Summary of GetStates.</summary>
            public const string GetStatesSummary = "Get the states";

            /// <summary>Description of GetStates.</summary>
            public const string GetStatesDescription = "Returns one page of the global state list (read only), optionally of one country, searched by the start of the name.";
        }

        /// <summary>
        /// Swagger text of EventController.
        /// </summary>
        public static class Event
        {

            /// <summary>Summary of GetEvents.</summary>
            public const string GetEventsSummary = "Get the events";

            /// <summary>Description of GetEvents.</summary>
            public const string GetEventsDescription = "Returns one page of the events of the parish for a tab (All, Ongoing, Upcoming, Past), searched by the start of the name and sorted in the database.";

            /// <summary>Summary of GetEventById.</summary>
            public const string GetEventByIdSummary = "Get an event";

            /// <summary>Description of GetEventById.</summary>
            public const string GetEventByIdDescription = "Returns one event with its images for the edit form and the view page, or 404 when the parish has no such event.";

            /// <summary>Summary of SaveEvent.</summary>
            public const string SaveEventSummary = "Add an event";

            /// <summary>Description of SaveEvent.</summary>
            public const string SaveEventDescription = "Adds an event to the parish and returns its identifier, or 409 for a duplicate name and 422 for a broken lookup, coordinator or date rule.";

            /// <summary>Summary of UpdateEvent.</summary>
            public const string UpdateEventSummary = "Update an event";

            /// <summary>Description of UpdateEvent.</summary>
            public const string UpdateEventDescription = "Updates an event of the parish, or answers 404 when it is not found, 409 when the name exists or the event is Completed, and 422 for a broken rule.";

            /// <summary>Summary of DeleteEvent.</summary>
            public const string DeleteEventSummary = "Delete an event";

            /// <summary>Description of DeleteEvent.</summary>
            public const string DeleteEventDescription = "Soft-deletes an event of the parish, or answers 404 when it is not found and 409 when it is Completed or in use.";

            /// <summary>Summary of ArchiveEvent.</summary>
            public const string ArchiveEventSummary = "Archive an event";

            /// <summary>Description of ArchiveEvent.</summary>
            public const string ArchiveEventDescription = "Archives an event of the parish: it leaves the event tabs, the dashboard, the calendar and the public page and is read only until it is restored. Answers 404 when the event is not found.";

            /// <summary>Summary of RestoreEvent.</summary>
            public const string RestoreEventSummary = "Restore an event";

            /// <summary>Description of RestoreEvent.</summary>
            public const string RestoreEventDescription = "Restores an archived event of the parish so that it is listed and can be changed again. Answers 404 when the event is not found.";

            /// <summary>Summary of CopyEvent.</summary>
            public const string CopyEventSummary = "Copy an event";

            /// <summary>Description of CopyEvent.</summary>
            public const string CopyEventDescription = "Creates a new Planned event from an event of the parish with all its setup (settings, registration form, tickets, discounts, speakers, sponsors, budget, checklist, in-kind items, live streams, contacts, badge templates), without bookings, donations, orders or files. A past event is copied to the next upcoming date. Answers 201 with the new id, 404 when the event is not found and 422 when the parish has no Planned status.";

            /// <summary>Summary of UpdateEventStatus.</summary>
            public const string UpdateEventStatusSummary = "Set the status of an event";

            /// <summary>Description of UpdateEventStatus.</summary>
            public const string UpdateEventStatusDescription = "Sets the status of an event; the only change a Completed event accepts, so it also reopens one; Completed needs a started event.";

            /// <summary>Summary of UpdateGreetings.</summary>
            public const string UpdateGreetingsSummary = "Update the greetings of an event";

            /// <summary>Description of UpdateGreetings.</summary>
            public const string UpdateGreetingsDescription = "Updates the two greeting texts of an event, or answers 409 when the event is Completed.";

            /// <summary>Summary of GetEventOptions.</summary>
            public const string GetEventOptionsSummary = "Get the event form lists";

            /// <summary>Description of GetEventOptions.</summary>
            public const string GetEventOptionsDescription = "Returns the locations, categories, event types and statuses of the parish and the time zone names in one call.";

            /// <summary>Summary of GetCoordinators.</summary>
            public const string GetCoordinatorsSummary = "Get the coordinators";

            /// <summary>Description of GetCoordinators.</summary>
            public const string GetCoordinatorsDescription = "Returns one page of the active users of the parish who can coordinate an event, searched by the start of the first or last name.";
        }

        /// <summary>
        /// Swagger text of EventFileController.
        /// </summary>
        public static class EventFile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The cover images and the organizer logo of an event: upload, delete and the authenticated download.";

            /// <summary>Summary of UploadEventImages.</summary>
            public const string UploadEventImagesSummary = "Upload event images";

            /// <summary>Description of UploadEventImages.</summary>
            public const string UploadEventImagesDescription = "Uploads one to ten PNG, JPEG or GIF cover images (at most 2 MB each, checked by content) to an event; an event keeps at most ten.";

            /// <summary>Summary of DeleteEventImage.</summary>
            public const string DeleteEventImageSummary = "Delete an event image";

            /// <summary>Description of DeleteEventImage.</summary>
            public const string DeleteEventImageDescription = "Deletes a cover image of an event, or answers 404 when it is not found and 409 when the event is Completed.";

            /// <summary>Summary of GetEventImage.</summary>
            public const string GetEventImageSummary = "Get an event image";

            /// <summary>Description of GetEventImage.</summary>
            public const string GetEventImageDescription = "Returns a cover image of an event as an image file, or 404 when it is not found.";

            /// <summary>Summary of UploadOrganizerLogo.</summary>
            public const string UploadOrganizerLogoSummary = "Upload the organizer logo";

            /// <summary>Description of UploadOrganizerLogo.</summary>
            public const string UploadOrganizerLogoDescription = "Uploads the PNG, JPEG or GIF organizer logo (at most 1 MB, checked by content) of an event, replacing the previous one.";

            /// <summary>Summary of GetOrganizerLogo.</summary>
            public const string GetOrganizerLogoSummary = "Get the organizer logo";

            /// <summary>Description of GetOrganizerLogo.</summary>
            public const string GetOrganizerLogoDescription = "Returns the organizer logo of an event as an image file, or 404 when there is none.";
        }

        /// <summary>
        /// Swagger text of EventSettingController.
        /// </summary>
        public static class EventSetting
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The module switches of one event: which modules (checklist, budget, donations and so on) the event uses.";

            /// <summary>Summary of GetEventSetting.</summary>
            public const string GetEventSettingSummary = "Get the event settings";

            /// <summary>Description of GetEventSetting.</summary>
            public const string GetEventSettingDescription = "Returns the nine module switches of an event with its name, completion state, fund-raising flag and mode.";

            /// <summary>Summary of UpdateEventSetting.</summary>
            public const string UpdateEventSettingSummary = "Update the event settings";

            /// <summary>Description of UpdateEventSetting.</summary>
            public const string UpdateEventSettingDescription = "Updates the nine module switches of an event; none of them can change while the event is Completed.";
        }

        /// <summary>
        /// Swagger text of OrganizationProfileController.
        /// </summary>
        public static class OrganizationProfile
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The organization profile of the signed-in user's parish: the name, address and contacts shown to event participants.";

            /// <summary>Summary of GetOrganizationProfile.</summary>
            public const string GetOrganizationProfileSummary = "Get the organization profile";

            /// <summary>Description of GetOrganizationProfile.</summary>
            public const string GetOrganizationProfileDescription = "Returns the profile of the parish, pre-filled from the parish record until it is first saved.";

            /// <summary>Summary of GetOrganizationProfileOptions.</summary>
            public const string GetOrganizationProfileOptionsSummary = "Get the profile form lists";

            /// <summary>Description of GetOrganizationProfileOptions.</summary>
            public const string GetOrganizationProfileOptionsDescription = "Returns the countries (with whether they have states), the states of the selected country, the industries and the business types.";

            /// <summary>Summary of SaveOrganizationProfile.</summary>
            public const string SaveOrganizationProfileSummary = "Save the organization profile";

            /// <summary>Description of SaveOrganizationProfile.</summary>
            public const string SaveOrganizationProfileDescription = "Saves the profile of the parish; the state must belong to the country and is required when the country has states; the industry and the business type are optional.";
        }

        /// <summary>
        /// Swagger text of SpeakerController.
        /// </summary>
        public static class Speaker
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The speakers of one event: typed speakers or existing users of the parish, with their logos.";

            /// <summary>Summary of GetSpeakers.</summary>
            public const string GetSpeakersSummary = "Get the speakers";

            /// <summary>Description of GetSpeakers.</summary>
            public const string GetSpeakersDescription = "Returns one page of the speakers of an event with the event name, whether it is Completed and whether the Speakers module is on.";

            /// <summary>Summary of GetSpeakerById.</summary>
            public const string GetSpeakerByIdSummary = "Get a speaker";

            /// <summary>Description of GetSpeakerById.</summary>
            public const string GetSpeakerByIdDescription = "Returns one speaker of an event for the edit form.";

            /// <summary>Summary of GetExistingUsers.</summary>
            public const string GetExistingUsersSummary = "Get the users that can be speakers";

            /// <summary>Description of GetExistingUsers.</summary>
            public const string GetExistingUsersDescription = "Returns one page of the active users of the parish, each marked when it is already a speaker of the event.";

            /// <summary>Summary of SaveSpeaker.</summary>
            public const string SaveSpeakerSummary = "Add a speaker";

            /// <summary>Description of SaveSpeaker.</summary>
            public const string SaveSpeakerDescription = "Adds a typed speaker or an existing user of the parish to an event; an e-mail or user is a speaker of an event once.";

            /// <summary>Summary of UpdateSpeaker.</summary>
            public const string UpdateSpeakerSummary = "Update a speaker";

            /// <summary>Description of UpdateSpeaker.</summary>
            public const string UpdateSpeakerDescription = "Updates a speaker of an event.";

            /// <summary>Summary of DeleteSpeaker.</summary>
            public const string DeleteSpeakerSummary = "Delete a speaker";

            /// <summary>Description of DeleteSpeaker.</summary>
            public const string DeleteSpeakerDescription = "Deletes a speaker of an event.";

            /// <summary>Summary of UploadSpeakerLogo.</summary>
            public const string UploadSpeakerLogoSummary = "Upload a speaker logo";

            /// <summary>Description of UploadSpeakerLogo.</summary>
            public const string UploadSpeakerLogoDescription = "Uploads the logo of a speaker (PNG, JPEG or GIF, at most 1 MB), replacing the previous one.";

            /// <summary>Summary of GetSpeakerLogo.</summary>
            public const string GetSpeakerLogoSummary = "Get a speaker logo";

            /// <summary>Description of GetSpeakerLogo.</summary>
            public const string GetSpeakerLogoDescription = "Returns the logo of a speaker as an image file, or 404 when there is none.";

            /// <summary>Summary of DeleteSpeakerLogo.</summary>
            public const string DeleteSpeakerLogoSummary = "Remove a speaker logo";

            /// <summary>Description of DeleteSpeakerLogo.</summary>
            public const string DeleteSpeakerLogoDescription = "Removes the logo of a speaker and its file.";
        }

        /// <summary>
        /// Swagger text of SponsorController.
        /// </summary>
        public static class Sponsor
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The sponsors of one event: the amount or the in-kind gift of each, with their logos.";

            /// <summary>Summary of GetSponsors.</summary>
            public const string GetSponsorsSummary = "Get the sponsors";

            /// <summary>Description of GetSponsors.</summary>
            public const string GetSponsorsDescription = "Returns one page of the sponsors of an event with the event name, whether it is Completed and whether the Sponsors module is on.";

            /// <summary>Summary of GetSponsorshipTypes.</summary>
            public const string GetSponsorshipTypesSummary = "Get the sponsorship types";

            /// <summary>Description of GetSponsorshipTypes.</summary>
            public const string GetSponsorshipTypesDescription = "Returns the Sponsorship Type list of the organisation (Title Sponsor, Associate Sponsor and the types added in Support Data) for the type dropdown of the sponsor form.";

            /// <summary>Summary of GetSponsorById.</summary>
            public const string GetSponsorByIdSummary = "Get a sponsor";

            /// <summary>Description of GetSponsorById.</summary>
            public const string GetSponsorByIdDescription = "Returns one sponsor of an event for the edit form.";

            /// <summary>Summary of SaveSponsor.</summary>
            public const string SaveSponsorSummary = "Add a sponsor";

            /// <summary>Description of SaveSponsor.</summary>
            public const string SaveSponsorDescription = "Adds a sponsor to an event: a Title or Associate sponsor giving an amount or an in-kind gift.";

            /// <summary>Summary of UpdateSponsor.</summary>
            public const string UpdateSponsorSummary = "Update a sponsor";

            /// <summary>Description of UpdateSponsor.</summary>
            public const string UpdateSponsorDescription = "Updates a sponsor of an event.";

            /// <summary>Summary of DeleteSponsor.</summary>
            public const string DeleteSponsorSummary = "Delete a sponsor";

            /// <summary>Description of DeleteSponsor.</summary>
            public const string DeleteSponsorDescription = "Deletes a sponsor of an event.";

            /// <summary>Summary of UploadSponsorLogo.</summary>
            public const string UploadSponsorLogoSummary = "Upload a sponsor logo";

            /// <summary>Description of UploadSponsorLogo.</summary>
            public const string UploadSponsorLogoDescription = "Uploads the logo of a sponsor (PNG, JPEG or GIF, at most 1 MB), replacing the previous one.";

            /// <summary>Summary of GetSponsorLogo.</summary>
            public const string GetSponsorLogoSummary = "Get a sponsor logo";

            /// <summary>Description of GetSponsorLogo.</summary>
            public const string GetSponsorLogoDescription = "Returns the logo of a sponsor as an image file, or 404 when there is none.";

            /// <summary>Summary of DeleteSponsorLogo.</summary>
            public const string DeleteSponsorLogoSummary = "Remove a sponsor logo";

            /// <summary>Description of DeleteSponsorLogo.</summary>
            public const string DeleteSponsorLogoDescription = "Removes the logo of a sponsor and its file.";
        }

        /// <summary>
        /// Swagger text of PhotoGalleryController.
        /// </summary>
        public static class PhotoGallery
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The photo gallery of one event: upload, view and delete photos.";

            /// <summary>Summary of GetPhotos.</summary>
            public const string GetPhotosSummary = "Get the photos";

            /// <summary>Description of GetPhotos.</summary>
            public const string GetPhotosDescription = "Returns one page of the photos of an event, newest first, with the event name, whether it is Completed and whether the Photo Gallery module is on.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get a photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns one photo of an event as an image file.";

            /// <summary>Summary of UploadPhotos.</summary>
            public const string UploadPhotosSummary = "Upload photos";

            /// <summary>Description of UploadPhotos.</summary>
            public const string UploadPhotosDescription = "Uploads one to ten photos (PNG, JPEG or GIF, at most 5 MB each and 9 MB together) to the gallery of an event; an event holds at most 200 photos.";

            /// <summary>Summary of DeletePhoto.</summary>
            public const string DeletePhotoSummary = "Delete a photo";

            /// <summary>Description of DeletePhoto.</summary>
            public const string DeletePhotoDescription = "Deletes a photo of an event and its file.";
        }

        /// <summary>
        /// Swagger text of TicketController.
        /// </summary>
        public static class Ticket
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The tickets of one event: the ticket type, free or paid, the quantity, the sales period, the tickets per order and the ticket code.";

            /// <summary>Summary of GetTickets.</summary>
            public const string GetTicketsSummary = "Get the tickets";

            /// <summary>Description of GetTickets.</summary>
            public const string GetTicketsDescription = "Returns one page of the tickets of an event with the event name, whether it is Completed, whether the Registration Form module is on, its number of participants and its end.";

            /// <summary>Summary of GetTicketById.</summary>
            public const string GetTicketByIdSummary = "Get a ticket";

            /// <summary>Description of GetTicketById.</summary>
            public const string GetTicketByIdDescription = "Returns one ticket of an event for the edit form.";

            /// <summary>Summary of GetTicketTypes.</summary>
            public const string GetTicketTypesSummary = "Get the ticket types";

            /// <summary>Description of GetTicketTypes.</summary>
            public const string GetTicketTypesDescription = "Returns the ticket types of the parish for the ticket form; the default ticket types are added on the first call.";

            /// <summary>Summary of SaveTicket.</summary>
            public const string SaveTicketSummary = "Add a ticket";

            /// <summary>Description of SaveTicket.</summary>
            public const string SaveTicketDescription = "Adds a ticket to an event; the server generates the ticket code.";

            /// <summary>Summary of UpdateTicket.</summary>
            public const string UpdateTicketSummary = "Update a ticket";

            /// <summary>Description of UpdateTicket.</summary>
            public const string UpdateTicketDescription = "Updates a ticket of an event; the ticket code does not change.";

            /// <summary>Summary of DeleteTicket.</summary>
            public const string DeleteTicketSummary = "Delete a ticket";

            /// <summary>Description of DeleteTicket.</summary>
            public const string DeleteTicketDescription = "Deletes a ticket of an event together with its discounts.";
        }

        /// <summary>
        /// Swagger text of DiscountController.
        /// </summary>
        public static class Discount
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The discounts of the tickets of one event (buy X get Y free, a reduction or a percentage) and the price preview of an order.";

            /// <summary>Summary of GetDiscounts.</summary>
            public const string GetDiscountsSummary = "Get the discounts";

            /// <summary>Description of GetDiscounts.</summary>
            public const string GetDiscountsDescription = "Returns one page of the discounts of an event with the event name, whether it is Completed and whether the Discounts module is on.";

            /// <summary>Summary of GetDiscountById.</summary>
            public const string GetDiscountByIdSummary = "Get a discount";

            /// <summary>Description of GetDiscountById.</summary>
            public const string GetDiscountByIdDescription = "Returns one discount of an event for the edit form.";

            /// <summary>Summary of GetDiscountTickets.</summary>
            public const string GetDiscountTicketsSummary = "Get the tickets of the discount form";

            /// <summary>Description of GetDiscountTickets.</summary>
            public const string GetDiscountTicketsDescription = "Returns the tickets of an event with their price and quantity, for the Ticket field of the discount form.";

            /// <summary>Summary of GetPricePreview.</summary>
            public const string GetPricePreviewSummary = "Preview the price of an order";

            /// <summary>Description of GetPricePreview.</summary>
            public const string GetPricePreviewDescription = "Returns the amount, the discount and the total of an order of a ticket with the discounts that apply today.";

            /// <summary>Summary of SaveDiscount.</summary>
            public const string SaveDiscountSummary = "Add a discount";

            /// <summary>Description of SaveDiscount.</summary>
            public const string SaveDiscountDescription = "Adds a discount to a ticket of an event.";

            /// <summary>Summary of UpdateDiscount.</summary>
            public const string UpdateDiscountSummary = "Update a discount";

            /// <summary>Description of UpdateDiscount.</summary>
            public const string UpdateDiscountDescription = "Updates a discount of an event.";

            /// <summary>Summary of DeleteDiscount.</summary>
            public const string DeleteDiscountSummary = "Delete a discount";

            /// <summary>Description of DeleteDiscount.</summary>
            public const string DeleteDiscountDescription = "Deletes a discount of an event.";
        }

        /// <summary>
        /// Swagger text of RegistrationController.
        /// </summary>
        public static class Registration
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The registration settings (open, period, most registrations) and the registration form (custom questions) of one event.";

            /// <summary>Summary of GetRegistrationSettings.</summary>
            public const string GetRegistrationSettingsSummary = "Get the registration settings";

            /// <summary>Description of GetRegistrationSettings.</summary>
            public const string GetRegistrationSettingsDescription = "Returns the registration settings of an event with its name and dates.";

            /// <summary>Summary of GetRegistrationForm.</summary>
            public const string GetRegistrationFormSummary = "Get the registration form";

            /// <summary>Description of GetRegistrationForm.</summary>
            public const string GetRegistrationFormDescription = "Returns the title, the description and the questions of the registration form of an event.";

            /// <summary>Summary of SaveRegistrationSettings.</summary>
            public const string SaveRegistrationSettingsSummary = "Save the registration settings";

            /// <summary>Description of SaveRegistrationSettings.</summary>
            public const string SaveRegistrationSettingsDescription = "Saves whether registration is open, the registration period and the most registrations of an event.";

            /// <summary>Summary of SaveRegistrationForm.</summary>
            public const string SaveRegistrationFormSummary = "Save the registration form";

            /// <summary>Description of SaveRegistrationForm.</summary>
            public const string SaveRegistrationFormDescription = "Saves the registration form of an event whole: the questions sent, in their order; a question not sent is removed.";

            /// <summary>Summary of DeleteRegistrationQuestion.</summary>
            public const string DeleteRegistrationQuestionSummary = "Delete a question";

            /// <summary>Description of DeleteRegistrationQuestion.</summary>
            public const string DeleteRegistrationQuestionDescription = "Deletes one question of the registration form of an event.";
        }

        /// <summary>
        /// Swagger text of InvitationController.
        /// </summary>
        public static class Invitation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The promotion of one event: the share links and the e-mail invitations with their history.";

            /// <summary>Summary of GetInvitations.</summary>
            public const string GetInvitationsSummary = "Get the invitations";

            /// <summary>Description of GetInvitations.</summary>
            public const string GetInvitationsDescription = "Returns one page of the people invited to an event, newest first, with whether each mail was sent.";

            /// <summary>Summary of GetShareLinks.</summary>
            public const string GetShareLinksSummary = "Get the share links";

            /// <summary>Description of GetShareLinks.</summary>
            public const string GetShareLinksDescription = "Returns the registration link of an event and its Facebook and Twitter share links.";

            /// <summary>Summary of SendInvitation.</summary>
            public const string SendInvitationSummary = "Send an invitation";

            /// <summary>Description of SendInvitation.</summary>
            public const string SendInvitationDescription = "Saves an invitation to an event for one to fifty e-mail addresses and sends the mails when mail sending is switched on.";
        }

        /// <summary>
        /// Swagger text of PublicEventController.
        /// </summary>
        public static class PublicEvent
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The public event portal without sign-in: find events, the page of an event with its tickets, offers, images and registration form.";

            /// <summary>Summary of GetEvents.</summary>
            public const string GetEventsSummary = "Find events";

            /// <summary>Description of GetEvents.</summary>
            public const string GetEventsDescription = "Returns one page of the events open to the public that have not ended, soonest first, searched by the start of the name.";

            /// <summary>Summary of GetEventContacts.</summary>
            public const string GetEventContactsSummary = "Get the people in charge of a public event";

            /// <summary>Description of GetEventContacts.</summary>
            public const string GetEventContactsDescription = "Returns the name, job title, company, phone and e-mail of each person in charge of a public event.";

            /// <summary>Summary of GetEvent.</summary>
            public const string GetEventSummary = "Get a public event";

            /// <summary>Description of GetEvent.</summary>
            public const string GetEventDescription = "Returns the public page of an event: details, registration status, images, speakers, sponsors and photos.";

            /// <summary>Summary of ResolveLink.</summary>
            public const string ResolveLinkSummary = "Resolve a public event link";

            /// <summary>Description of ResolveLink.</summary>
            public const string ResolveLinkDescription = "Turns the encrypted link of a public event (the e value of its registration or sharing address) back into the event identifier the public pages read with.";

            /// <summary>Summary of GetTickets.</summary>
            public const string GetTicketsSummary = "Get the tickets on sale";

            /// <summary>Description of GetTickets.</summary>
            public const string GetTicketsDescription = "Returns the tickets of a public event with what is left, the order limits, the sales period and the offers of today.";

            /// <summary>Summary of GetPricePreview.</summary>
            public const string GetPricePreviewSummary = "Price an order";

            /// <summary>Description of GetPricePreview.</summary>
            public const string GetPricePreviewDescription = "Returns what an order of a quantity of one ticket costs with the discounts that apply today.";

            /// <summary>Summary of GetRegistrationForm.</summary>
            public const string GetRegistrationFormSummary = "Get the registration form";

            /// <summary>Description of GetRegistrationForm.</summary>
            public const string GetRegistrationFormDescription = "Returns the questions every attendee of a public event answers.";

            /// <summary>Summary of GetEventFile.</summary>
            public const string GetEventFileSummary = "Get a public image";

            /// <summary>Description of GetEventFile.</summary>
            public const string GetEventFileDescription = "Returns an image, the organizer logo, a speaker or sponsor logo, or a photo of a public event.";

            /// <summary>Summary of GetCountries.</summary>
            public const string GetCountriesSummary = "Get the countries";

            /// <summary>Description of GetCountries.</summary>
            public const string GetCountriesDescription = "Returns one page of the countries for the sign-up form.";

            /// <summary>Summary of GetStates.</summary>
            public const string GetStatesSummary = "Get the states";

            /// <summary>Description of GetStates.</summary>
            public const string GetStatesDescription = "Returns one page of the states of a country for the sign-up form.";

            /// <summary>Summary of Donate.</summary>
            public const string DonateSummary = "Make a pledge";

            /// <summary>Description of Donate.</summary>
            public const string DonateDescription = "Records a pledge (first and last name, e-mail address, amount from 1.00, optional message) a visitor makes to a public fund-raising event that takes donations; nothing is charged. The same e-mail address cannot pledge to the event again within an hour.";
        }

        /// <summary>
        /// Swagger text of ParticipantAccountController.
        /// </summary>
        public static class ParticipantAccount
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The accounts of the participants of the public portal: sign-up, sign-in, profile, password and e-mail verification.";

            /// <summary>Summary of SignUp.</summary>
            public const string SignUpSummary = "Sign up";

            /// <summary>Description of SignUp.</summary>
            public const string SignUpDescription = "Creates a participant account. The answer is the same whether or not the e-mail address already has one and carries no token; the participant signs in next.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of a participant and returns a participant token.";

            /// <summary>Summary of GetCaptcha.</summary>
            public const string GetCaptchaSummary = "Get a captcha";

            /// <summary>Description of GetCaptcha.</summary>
            public const string GetCaptchaDescription = "Makes a new image captcha for the sign-up form and returns its identifier and the image (a data address); the sign-up sends the identifier and the typed characters back, and a captcha can be tried once and expires after a few minutes.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get my profile";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the profile of the signed-in participant.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change my password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the password of the signed-in participant; the current password is required.";

            /// <summary>Summary of SendVerificationCode.</summary>
            public const string SendVerificationCodeSummary = "Send a verification code";

            /// <summary>Description of SendVerificationCode.</summary>
            public const string SendVerificationCodeDescription = "Mails a new six-digit code to the e-mail address of the signed-in participant.";

            /// <summary>Summary of VerifyEmail.</summary>
            public const string VerifyEmailSummary = "Verify my e-mail";

            /// <summary>Description of VerifyEmail.</summary>
            public const string VerifyEmailDescription = "Verifies the e-mail address of the signed-in participant with the code that was mailed.";
        }

        /// <summary>
        /// Swagger text of ParticipantBookingController.
        /// </summary>
        public static class ParticipantBooking
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The bookings of the signed-in participant: book tickets, my events, edit the attendees and pay.";

            /// <summary>Summary of SaveBooking.</summary>
            public const string SaveBookingSummary = "Book tickets";

            /// <summary>Description of SaveBooking.</summary>
            public const string SaveBookingDescription = "Books tickets of an event with one attendee per ticket; the server prices the order.";

            /// <summary>Summary of GetMyBookings.</summary>
            public const string GetMyBookingsSummary = "Get my bookings";

            /// <summary>Description of GetMyBookings.</summary>
            public const string GetMyBookingsDescription = "Returns one page of the bookings of the signed-in participant, newest first.";

            /// <summary>Summary of GetMyBookingById.</summary>
            public const string GetMyBookingByIdSummary = "Get my booking";

            /// <summary>Description of GetMyBookingById.</summary>
            public const string GetMyBookingByIdDescription = "Returns one booking of the signed-in participant with its tickets, attendees and answers.";

            /// <summary>Summary of UpdateAttendees.</summary>
            public const string UpdateAttendeesSummary = "Edit my details";

            /// <summary>Description of UpdateAttendees.</summary>
            public const string UpdateAttendeesDescription = "Replaces the names and answers of the attendees of a booking of the signed-in participant.";

            /// <summary>Summary of PayBooking.</summary>
            public const string PayBookingSummary = "Pay a booking";

            /// <summary>Description of PayBooking.</summary>
            public const string PayBookingDescription = "Charges the card of the participant for a booking that waits for payment and confirms the booking when the payment provider approves (409 when the card is declined or no card key is set up, 503 while the provider is not available). The card is never stored.";

            /// <summary>Summary of GetMyLiveStreams.</summary>
            public const string GetMyLiveStreamsSummary = "Get my live streams";

            /// <summary>Description of GetMyLiveStreams.</summary>
            public const string GetMyLiveStreamsDescription = "Returns the live streams (join link, meeting id, passcode, local times) of the event of a Confirmed booking of the signed-in participant.";
        }

        /// <summary>
        /// Swagger text of ParticipantNotificationController.
        /// </summary>
        public static class ParticipantNotification
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The notifications of the signed-in participant.";

            /// <summary>Summary of GetNotifications.</summary>
            public const string GetNotificationsSummary = "Get my notifications";

            /// <summary>Description of GetNotifications.</summary>
            public const string GetNotificationsDescription = "Returns one page of the notifications of the signed-in participant, newest first.";

            /// <summary>Summary of GetNotificationSummary.</summary>
            public const string GetNotificationSummarySummary = "Get the notification bell";

            /// <summary>Description of GetNotificationSummary.</summary>
            public const string GetNotificationSummaryDescription = "Returns the number of unread notifications and the latest five.";

            /// <summary>Summary of MarkNotificationRead.</summary>
            public const string MarkNotificationReadSummary = "Mark a notification read";

            /// <summary>Description of MarkNotificationRead.</summary>
            public const string MarkNotificationReadDescription = "Marks a notification of the signed-in participant read.";
        }

        /// <summary>
        /// Swagger text of OrderController.
        /// </summary>
        public static class Order
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The orders (bookings) of an event of the parish, for the staff.";

            /// <summary>Summary of GetOrders.</summary>
            public const string GetOrdersSummary = "Get the orders";

            /// <summary>Description of GetOrders.</summary>
            public const string GetOrdersDescription = "Returns one page of the bookings of an event with the buyer, the tickets, the amount, the discount codes and the status.";

            /// <summary>Summary of CancelOrder.</summary>
            public const string CancelOrderSummary = "Cancel an order";

            /// <summary>Description of CancelOrder.</summary>
            public const string CancelOrderDescription = "Cancels a Pending Payment or Confirmed booking of an event of the parish: the tickets are free again and the booking leaves the counts and the revenue. No money is paid back.";
        }

        /// <summary>
        /// Swagger text of AttendeeController.
        /// </summary>
        public static class Attendee
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The attendees of an event of the parish: the list, staff add, edit and delete, and the Excel import with its template.";

            /// <summary>Summary of GetAttendees.</summary>
            public const string GetAttendeesSummary = "Get the attendees";

            /// <summary>Description of GetAttendees.</summary>
            public const string GetAttendeesDescription = "Returns one page of the attendees of an event, filtered by ticket, paid or free and check-in status, with the event header.";

            /// <summary>Summary of GetAttendeeById.</summary>
            public const string GetAttendeeByIdSummary = "Get an attendee";

            /// <summary>Description of GetAttendeeById.</summary>
            public const string GetAttendeeByIdDescription = "Returns one attendee with its answers and the event's questions and tickets; id 0 returns the blank add form.";

            /// <summary>Summary of GetImportTemplate.</summary>
            public const string GetImportTemplateSummary = "Download the import template";

            /// <summary>Description of GetImportTemplate.</summary>
            public const string GetImportTemplateDescription = "Returns the Excel template of the attendee import of an event: the fixed columns, one column per question and an instructions sheet.";

            /// <summary>Summary of SaveAttendee.</summary>
            public const string SaveAttendeeSummary = "Add an attendee";

            /// <summary>Description of SaveAttendee.</summary>
            public const string SaveAttendeeDescription = "Adds an attendee to an event through a staff booking, checking the ticket, the capacity and the required answers.";

            /// <summary>Summary of ImportAttendees.</summary>
            public const string ImportAttendeesSummary = "Import attendees";

            /// <summary>Description of ImportAttendees.</summary>
            public const string ImportAttendeesDescription = "Imports the attendees of an Excel file made from the template; every row is checked and nothing is written when a row is wrong.";

            /// <summary>Summary of UpdateAttendee.</summary>
            public const string UpdateAttendeeSummary = "Update an attendee";

            /// <summary>Description of UpdateAttendee.</summary>
            public const string UpdateAttendeeDescription = "Updates the names, the e-mail and the answers of an attendee; the ticket never changes.";

            /// <summary>Summary of DeleteAttendee.</summary>
            public const string DeleteAttendeeSummary = "Delete an attendee";

            /// <summary>Description of DeleteAttendee.</summary>
            public const string DeleteAttendeeDescription = "Deletes an attendee added by staff or imported who is not checked in.";
        }

        /// <summary>
        /// Swagger text of CheckInController.
        /// </summary>
        public static class CheckIn
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The check-in of the attendees of an event of the parish: by scanned or typed code, by row, and undo.";

            /// <summary>Summary of GetCheckIns.</summary>
            public const string GetCheckInsSummary = "Get the check-in list";

            /// <summary>Description of GetCheckIns.</summary>
            public const string GetCheckInsDescription = "Returns one page of the attendees of an event with their check-in time, filtered by check-in status and ticket.";

            /// <summary>Summary of CheckIn.</summary>
            public const string CheckInSummary = "Check in by code";

            /// <summary>Description of CheckIn.</summary>
            public const string CheckInDescription = "Checks in the attendee of the event whose attendee code was scanned or typed and returns the attendee.";

            /// <summary>Summary of CheckInAttendee.</summary>
            public const string CheckInAttendeeSummary = "Check in an attendee";

            /// <summary>Description of CheckInAttendee.</summary>
            public const string CheckInAttendeeDescription = "Checks in one attendee of the event from the list and returns the attendee.";

            /// <summary>Summary of UndoCheckIn.</summary>
            public const string UndoCheckInSummary = "Undo a check-in";

            /// <summary>Description of UndoCheckIn.</summary>
            public const string UndoCheckInDescription = "Clears the check-in of one attendee of the event and returns the attendee.";
        }

        /// <summary>
        /// Swagger text of BadgeController.
        /// </summary>
        public static class Badge
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The badges of an event of the parish: the people, the badge templates and the printable badge documents.";

            /// <summary>Summary of GetBadgePeople.</summary>
            public const string GetBadgePeopleSummary = "Get the badge people";

            /// <summary>Description of GetBadgePeople.</summary>
            public const string GetBadgePeopleDescription = "Returns one page of the attendees and speakers of an event who can get a badge, filtered by role.";

            /// <summary>Summary of GetBadgeTemplates.</summary>
            public const string GetBadgeTemplatesSummary = "Get the badge templates";

            /// <summary>Description of GetBadgeTemplates.</summary>
            public const string GetBadgeTemplatesDescription = "Returns the system badge templates and the event's own templates.";

            /// <summary>Summary of GetBadgeTemplateById.</summary>
            public const string GetBadgeTemplateByIdSummary = "Get a badge template";

            /// <summary>Description of GetBadgeTemplateById.</summary>
            public const string GetBadgeTemplateByIdDescription = "Returns one badge template of the event or a system template.";

            /// <summary>Summary of GetBadgeTemplateImage.</summary>
            public const string GetBadgeTemplateImageSummary = "Get a template background";

            /// <summary>Description of GetBadgeTemplateImage.</summary>
            public const string GetBadgeTemplateImageDescription = "Returns the background image of a badge template as a PNG or JPEG file.";

            /// <summary>Summary of PreviewBadge.</summary>
            public const string PreviewBadgeSummary = "Preview a badge";

            /// <summary>Description of PreviewBadge.</summary>
            public const string PreviewBadgeDescription = "Returns a printable HTML document with one sample badge made from the template.";

            /// <summary>Summary of SaveBadgeTemplate.</summary>
            public const string SaveBadgeTemplateSummary = "Add a badge template";

            /// <summary>Description of SaveBadgeTemplate.</summary>
            public const string SaveBadgeTemplateDescription = "Adds a badge template to the event: title, text with placeholders, colour, font size, alignment and an optional background image.";

            /// <summary>Summary of PrintBadges.</summary>
            public const string PrintBadgesSummary = "Print badges";

            /// <summary>Description of PrintBadges.</summary>
            public const string PrintBadgesDescription = "Returns a printable HTML document with one badge per selected person, made from the chosen template.";

            /// <summary>Summary of DeleteBadgeTemplate.</summary>
            public const string DeleteBadgeTemplateSummary = "Delete a badge template";

            /// <summary>Description of DeleteBadgeTemplate.</summary>
            public const string DeleteBadgeTemplateDescription = "Deletes a badge template of the event and its background image; system templates cannot be deleted.";
        }

        /// <summary>
        /// Swagger text of BudgetController.
        /// </summary>
        public static class Budget
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The budgets of an event of the parish with their expenses and expense attachments, and the summary totals.";

            /// <summary>Summary of GetBudgets.</summary>
            public const string GetBudgetsSummary = "Get the budgets";

            /// <summary>Description of GetBudgets.</summary>
            public const string GetBudgetsDescription = "Returns one page of the budgets of an event with the balance and status of each and the totals estimated, allotted, spent and paid.";

            /// <summary>Summary of GetBudgetById.</summary>
            public const string GetBudgetByIdSummary = "Get a budget";

            /// <summary>Description of GetBudgetById.</summary>
            public const string GetBudgetByIdDescription = "Returns one budget with the categories of the parish, or the blank form for id 0.";

            /// <summary>Summary of SaveBudget.</summary>
            public const string SaveBudgetSummary = "Add a budget";

            /// <summary>Description of SaveBudget.</summary>
            public const string SaveBudgetDescription = "Adds a budget to the event: name, category, estimated cost, fund allotted and notes.";

            /// <summary>Summary of UpdateBudget.</summary>
            public const string UpdateBudgetSummary = "Update a budget";

            /// <summary>Description of UpdateBudget.</summary>
            public const string UpdateBudgetDescription = "Updates a budget; the fund allotted cannot go below its expenses.";

            /// <summary>Summary of DeleteBudgets.</summary>
            public const string DeleteBudgetsSummary = "Delete budgets";

            /// <summary>Description of DeleteBudgets.</summary>
            public const string DeleteBudgetsDescription = "Deletes up to 100 budgets of the event with their expenses and attachments.";

            /// <summary>Summary of GetExpenses.</summary>
            public const string GetExpensesSummary = "Get the expenses";

            /// <summary>Description of GetExpenses.</summary>
            public const string GetExpensesDescription = "Returns one page of the expenses of a budget, newest first by default.";

            /// <summary>Summary of GetExpenseById.</summary>
            public const string GetExpenseByIdSummary = "Get an expense";

            /// <summary>Description of GetExpenseById.</summary>
            public const string GetExpenseByIdDescription = "Returns one expense of the event for the expense form.";

            /// <summary>Summary of SaveExpense.</summary>
            public const string SaveExpenseSummary = "Add an expense";

            /// <summary>Description of SaveExpense.</summary>
            public const string SaveExpenseDescription = "Adds an expense to a budget; the expenses cannot exceed the fund allotted and a paid expense cannot be dated in the future.";

            /// <summary>Summary of UpdateExpense.</summary>
            public const string UpdateExpenseSummary = "Update an expense";

            /// <summary>Description of UpdateExpense.</summary>
            public const string UpdateExpenseDescription = "Updates an expense with the same balance and date rules as the add.";

            /// <summary>Summary of DeleteExpense.</summary>
            public const string DeleteExpenseSummary = "Delete an expense";

            /// <summary>Description of DeleteExpense.</summary>
            public const string DeleteExpenseDescription = "Deletes an expense and its attachment.";

            /// <summary>Summary of UploadExpenseAttachment.</summary>
            public const string UploadExpenseAttachmentSummary = "Upload an expense attachment";

            /// <summary>Description of UploadExpenseAttachment.</summary>
            public const string UploadExpenseAttachmentDescription = "Uploads the PDF, PNG or JPEG attachment of an expense (at most 2 MB), replacing the previous one.";

            /// <summary>Summary of DeleteExpenseAttachment.</summary>
            public const string DeleteExpenseAttachmentSummary = "Remove an expense attachment";

            /// <summary>Description of DeleteExpenseAttachment.</summary>
            public const string DeleteExpenseAttachmentDescription = "Removes the attachment of an expense.";

            /// <summary>Summary of GetExpenseAttachment.</summary>
            public const string GetExpenseAttachmentSummary = "Download an expense attachment";

            /// <summary>Description of GetExpenseAttachment.</summary>
            public const string GetExpenseAttachmentDescription = "Returns the attachment of an expense as a file with its original name.";
        }

        /// <summary>
        /// Swagger text of DashboardController.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The figures of the staff dashboard of the parish: events by phase, attendees, bookings, revenue, checklist tasks and the next events, and the events calendar.";

            /// <summary>Summary of GetDashboard.</summary>
            public const string GetDashboardSummary = "Get the dashboard";

            /// <summary>Description of GetDashboard.</summary>
            public const string GetDashboardDescription = "Returns the figures of the dashboard for the signed-in user's parish in one answer, for one month when a year and a month are given.";

            /// <summary>Summary of GetCalendar.</summary>
            public const string GetCalendarSummary = "Get the calendar";

            /// <summary>Description of GetCalendar.</summary>
            public const string GetCalendarDescription = "Returns the events of the signed-in user's parish that overlap a window of dates (at most 62 days), optionally for one event type.";
        }

        /// <summary>
        /// Swagger text of ChecklistController.
        /// </summary>
        public static class Checklist
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The checklist of an event of the parish: the tasks with their due dates, categories, assigned users, completion, importance and order.";

            /// <summary>Summary of GetTasks.</summary>
            public const string GetTasksSummary = "Get the checklist";

            /// <summary>Description of GetTasks.</summary>
            public const string GetTasksDescription = "Returns every task of the event (at most 500): the pending ones in their order, then the completed ones, with the counts.";

            /// <summary>Summary of GetTaskById.</summary>
            public const string GetTaskByIdSummary = "Get a task";

            /// <summary>Description of GetTaskById.</summary>
            public const string GetTaskByIdDescription = "Returns one task with the task categories and the active users of the parish, or the blank form for id 0.";

            /// <summary>Summary of SaveTask.</summary>
            public const string SaveTaskSummary = "Add a task";

            /// <summary>Description of SaveTask.</summary>
            public const string SaveTaskDescription = "Adds a task to the checklist of the event; a new pending task goes last.";

            /// <summary>Summary of UpdateTask.</summary>
            public const string UpdateTaskSummary = "Update a task";

            /// <summary>Description of UpdateTask.</summary>
            public const string UpdateTaskDescription = "Updates a task of the checklist.";

            /// <summary>Summary of DeleteTask.</summary>
            public const string DeleteTaskSummary = "Delete a task";

            /// <summary>Description of DeleteTask.</summary>
            public const string DeleteTaskDescription = "Deletes a task of the checklist.";

            /// <summary>Summary of SetTaskCompleted.</summary>
            public const string SetTaskCompletedSummary = "Complete or reopen a task";

            /// <summary>Description of SetTaskCompleted.</summary>
            public const string SetTaskCompletedDescription = "Marks a task completed (stamping who and when) or reopens it at the end of the pending list.";

            /// <summary>Summary of SetTaskStatus.</summary>
            public const string SetTaskStatusSummary = "Set the status of a task";

            /// <summary>Description of SetTaskStatus.</summary>
            public const string SetTaskStatusDescription = "Sets a task to Not Started, In Progress or On Hold. Completed is the Done flag, not a status.";

            /// <summary>Summary of SetTaskImportant.</summary>
            public const string SetTaskImportantSummary = "Mark a task important";

            /// <summary>Description of SetTaskImportant.</summary>
            public const string SetTaskImportantDescription = "Marks a task important or not.";

            /// <summary>Summary of SaveTaskOrder.</summary>
            public const string SaveTaskOrderSummary = "Save the task order";

            /// <summary>Description of SaveTaskOrder.</summary>
            public const string SaveTaskOrderDescription = "Saves the order of the pending tasks; the list must hold every pending task of the event once.";
        }

        /// <summary>
        /// Swagger text of ParticipantDirectoryController.
        /// </summary>
        public static class ParticipantDirectory
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The participants of the organization: the self-registered accounts that booked one of its events (read only).";

            /// <summary>Summary of GetParticipants.</summary>
            public const string GetParticipantsSummary = "Get the participants";

            /// <summary>Description of GetParticipants.</summary>
            public const string GetParticipantsDescription = "Returns one page of the participant accounts that booked an event of the organization, with search and sort; a password is never returned.";
        }

        /// <summary>
        /// Swagger text of UserController.
        /// </summary>
        public static class User
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The staff who work on the events of the organization: list, add, edit, set the password of and remove Event Manager accounts.";

            /// <summary>Summary of GetUsers.</summary>
            public const string GetUsersSummary = "Get the users";

            /// <summary>Description of GetUsers.</summary>
            public const string GetUsersDescription = "Returns one page of the staff users of the organization, with search and sort; a password is never returned.";

            /// <summary>Summary of GetUserById.</summary>
            public const string GetUserByIdSummary = "Get a user";

            /// <summary>Description of GetUserById.</summary>
            public const string GetUserByIdDescription = "Returns one staff user of the organization; a user of another organization answers 404.";

            /// <summary>Summary of SaveUser.</summary>
            public const string SaveUserSummary = "Add a user";

            /// <summary>Description of SaveUser.</summary>
            public const string SaveUserDescription = "Adds an Event Manager account for a new e-mail; an e-mail that already has an account answers 409 and the account is never taken over.";

            /// <summary>Summary of UpdateUser.</summary>
            public const string UpdateUserSummary = "Update a user";

            /// <summary>Description of UpdateUser.</summary>
            public const string UpdateUserDescription = "Updates the name, the phone and the role of a staff user of the organization; the e-mail never changes.";

            /// <summary>Summary of SetUserPassword.</summary>
            public const string SetUserPasswordSummary = "Set a password";

            /// <summary>Description of SetUserPassword.</summary>
            public const string SetUserPasswordDescription = "Sets the password of a staff user; it is encrypted in SQL Server and never returned or logged.";

            /// <summary>Summary of DeleteUser.</summary>
            public const string DeleteUserSummary = "Delete a user";

            /// <summary>Description of DeleteUser.</summary>
            public const string DeleteUserDescription = "Deletes (soft) a staff user; the caller himself and the last Event Manager of the organization cannot be deleted.";
        }

        /// <summary>
        /// Swagger text of ContactController.
        /// </summary>
        public static class Contact
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The contact directory of the parish: the contacts and the active users of the parish, with favourites.";

            /// <summary>Summary of GetContacts.</summary>
            public const string GetContactsSummary = "Get the contacts";

            /// <summary>Description of GetContacts.</summary>
            public const string GetContactsDescription = "Returns one page of the contacts of the parish, favourites first.";

            /// <summary>Summary of GetParishUsers.</summary>
            public const string GetParishUsersSummary = "Get the parish users";

            /// <summary>Description of GetParishUsers.</summary>
            public const string GetParishUsersDescription = "Returns one page of the active users of the parish with their role, favourites first.";

            /// <summary>Summary of GetContactById.</summary>
            public const string GetContactByIdSummary = "Get a contact";

            /// <summary>Description of GetContactById.</summary>
            public const string GetContactByIdDescription = "Returns one contact with the categories of the parish, or the categories alone for id 0.";

            /// <summary>Summary of SaveContact.</summary>
            public const string SaveContactSummary = "Add a contact";

            /// <summary>Description of SaveContact.</summary>
            public const string SaveContactDescription = "Adds a contact to the directory of the parish; the e-mail is unique in the parish.";

            /// <summary>Summary of UpdateContact.</summary>
            public const string UpdateContactSummary = "Update a contact";

            /// <summary>Description of UpdateContact.</summary>
            public const string UpdateContactDescription = "Updates a contact of the parish.";

            /// <summary>Summary of DeleteContact.</summary>
            public const string DeleteContactSummary = "Delete a contact";

            /// <summary>Description of DeleteContact.</summary>
            public const string DeleteContactDescription = "Deletes a contact of the parish.";

            /// <summary>Summary of SetContactFavourite.</summary>
            public const string SetContactFavouriteSummary = "Mark a contact favourite";

            /// <summary>Description of SetContactFavourite.</summary>
            public const string SetContactFavouriteDescription = "Marks a contact of the parish favourite or not.";

            /// <summary>Summary of SetUserFavourite.</summary>
            public const string SetUserFavouriteSummary = "Mark a parish user favourite";

            /// <summary>Description of SetUserFavourite.</summary>
            public const string SetUserFavouriteDescription = "Marks an active user of the parish favourite or not in the directory.";

            /// <summary>Summary of GetEventContactList.</summary>
            public const string GetEventContactListSummary = "Get the contacts of an event";

            /// <summary>Description of GetEventContactList.</summary>
            public const string GetEventContactListDescription = "Returns the contacts of the directory that are picked as the people in charge of an event of the parish.";

            /// <summary>Summary of SaveEventContacts.</summary>
            public const string SaveEventContactsSummary = "Save the contacts of an event";

            /// <summary>Description of SaveEventContacts.</summary>
            public const string SaveEventContactsDescription = "Replaces the contacts picked as the people in charge of an event with the given list of directory contacts (at most 50).";
        }

        /// <summary>
        /// Swagger text of LiveStreamController (named after the feature: a type name may not end in "Stream", CA1711).
        /// </summary>
        public static class LiveStreaming
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The live streams of an online event of the parish: the join link, meeting id, passcode and times (no meeting is created with a provider).";

            /// <summary>Summary of GetLiveStreams.</summary>
            public const string GetLiveStreamsSummary = "Get the live streams";

            /// <summary>Description of GetLiveStreams.</summary>
            public const string GetLiveStreamsDescription = "Returns the live streams of an event (at most 50, by start) with whether the event is online, its time zone, start and end.";

            /// <summary>Summary of GetLiveStreamById.</summary>
            public const string GetLiveStreamByIdSummary = "Get a live stream";

            /// <summary>Description of GetLiveStreamById.</summary>
            public const string GetLiveStreamByIdDescription = "Returns one live stream of the event for the edit form.";

            /// <summary>Summary of SaveLiveStream.</summary>
            public const string SaveLiveStreamSummary = "Add a live stream";

            /// <summary>Description of SaveLiveStream.</summary>
            public const string SaveLiveStreamDescription = "Adds a live stream to an online event; it must be within the event's start and end.";

            /// <summary>Summary of UpdateLiveStream.</summary>
            public const string UpdateLiveStreamSummary = "Update a live stream";

            /// <summary>Description of UpdateLiveStream.</summary>
            public const string UpdateLiveStreamDescription = "Updates a live stream of the event.";

            /// <summary>Summary of DeleteLiveStream.</summary>
            public const string DeleteLiveStreamSummary = "Delete a live stream";

            /// <summary>Description of DeleteLiveStream.</summary>
            public const string DeleteLiveStreamDescription = "Deletes a live stream of the event.";
        }

        /// <summary>
        /// Swagger text of DonationController.
        /// </summary>
        public static class Donation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The donations an organiser records for an event of the parish (donor name, payment type, amount, date), with the total; the Event service's own records.";

            /// <summary>Summary of GetDonations.</summary>
            public const string GetDonationsSummary = "Get the donations";

            /// <summary>Description of GetDonations.</summary>
            public const string GetDonationsDescription = "Returns one page of the donations of an event, searched by donor name prefix and sorted by date, name or amount, with the total amount of the event.";

            /// <summary>Summary of GetDonationById.</summary>
            public const string GetDonationByIdSummary = "Get a donation";

            /// <summary>Description of GetDonationById.</summary>
            public const string GetDonationByIdDescription = "Returns one donation with the payment types of the parish for the form; id 0 gives the blank form.";

            /// <summary>Summary of SaveDonation.</summary>
            public const string SaveDonationSummary = "Add a donation";

            /// <summary>Description of SaveDonation.</summary>
            public const string SaveDonationDescription = "Records a donation of an event; the payment type must be one of the parish and the date cannot be in the future.";

            /// <summary>Summary of UpdateDonation.</summary>
            public const string UpdateDonationSummary = "Update a donation";

            /// <summary>Description of UpdateDonation.</summary>
            public const string UpdateDonationDescription = "Updates a donation of the event.";

            /// <summary>Summary of DeleteDonation.</summary>
            public const string DeleteDonationSummary = "Delete a donation";

            /// <summary>Description of DeleteDonation.</summary>
            public const string DeleteDonationDescription = "Deletes a donation of the event.";

            /// <summary>Summary of GetPledges.</summary>
            public const string GetPledgesSummary = "Get the pledges";

            /// <summary>Description of GetPledges.</summary>
            public const string GetPledgesDescription = "Returns one page of the pledges visitors made to an event on the public event page, searched by the start of the name or e-mail address and sorted by date, name or amount, with the pledged total (a promise, not money received).";

            /// <summary>Summary of DeletePledge.</summary>
            public const string DeletePledgeSummary = "Delete a pledge";

            /// <summary>Description of DeletePledge.</summary>
            public const string DeletePledgeDescription = "Deletes a pledge of the event.";
        }

        /// <summary>
        /// Swagger text of InKindItemController.
        /// </summary>
        public static class InKindItem
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The in-kind gift items of an event of the parish with the required and received quantities, activate / deactivate, and the donor gifts recorded against each item; the Event service's own records.";

            /// <summary>Summary of GetInKindItems.</summary>
            public const string GetInKindItemsSummary = "Get the in-kind items";

            /// <summary>Description of GetInKindItems.</summary>
            public const string GetInKindItemsDescription = "Returns the in-kind items of an event (at most 200, by name) with the required and received quantities and the totals.";

            /// <summary>Summary of GetInKindItemById.</summary>
            public const string GetInKindItemByIdSummary = "Get an in-kind item";

            /// <summary>Description of GetInKindItemById.</summary>
            public const string GetInKindItemByIdDescription = "Returns one in-kind item of the event for the edit form.";

            /// <summary>Summary of SaveInKindItem.</summary>
            public const string SaveInKindItemSummary = "Add an in-kind item";

            /// <summary>Description of SaveInKindItem.</summary>
            public const string SaveInKindItemDescription = "Adds an active in-kind item to an event; the name is unique in the event and an event has at most 200 items.";

            /// <summary>Summary of UpdateInKindItem.</summary>
            public const string UpdateInKindItemSummary = "Update an in-kind item";

            /// <summary>Description of UpdateInKindItem.</summary>
            public const string UpdateInKindItemDescription = "Updates the name and required quantity of an in-kind item of the event.";

            /// <summary>Summary of DeleteInKindItem.</summary>
            public const string DeleteInKindItemSummary = "Delete an in-kind item";

            /// <summary>Description of DeleteInKindItem.</summary>
            public const string DeleteInKindItemDescription = "Deletes an in-kind item that has no donor gifts; an item with gifts is refused (deactivate it instead).";

            /// <summary>Summary of SetInKindItemActive.</summary>
            public const string SetInKindItemActiveSummary = "Activate or deactivate an in-kind item";

            /// <summary>Description of SetInKindItemActive.</summary>
            public const string SetInKindItemActiveDescription = "Activates or deactivates an in-kind item; an inactive item takes no new gift.";

            /// <summary>Summary of GetInKindGifts.</summary>
            public const string GetInKindGiftsSummary = "Get the donor gifts of an item";

            /// <summary>Description of GetInKindGifts.</summary>
            public const string GetInKindGiftsDescription = "Returns one page of the donor gifts of an in-kind item, searched by donor name prefix and sorted by date, name or quantity, with the item header.";

            /// <summary>Summary of GetInKindGiftById.</summary>
            public const string GetInKindGiftByIdSummary = "Get a donor gift";

            /// <summary>Description of GetInKindGiftById.</summary>
            public const string GetInKindGiftByIdDescription = "Returns one donor gift of the event for the edit form.";

            /// <summary>Summary of SaveInKindGift.</summary>
            public const string SaveInKindGiftSummary = "Add a donor gift";

            /// <summary>Description of SaveInKindGift.</summary>
            public const string SaveInKindGiftDescription = "Records a donor gift against an active in-kind item; the date cannot be in the future.";

            /// <summary>Summary of UpdateInKindGift.</summary>
            public const string UpdateInKindGiftSummary = "Update a donor gift";

            /// <summary>Description of UpdateInKindGift.</summary>
            public const string UpdateInKindGiftDescription = "Updates a donor gift of the event.";

            /// <summary>Summary of DeleteInKindGift.</summary>
            public const string DeleteInKindGiftSummary = "Delete a donor gift";

            /// <summary>Description of DeleteInKindGift.</summary>
            public const string DeleteInKindGiftDescription = "Deletes a donor gift of the event.";
        }

        /// <summary>
        /// Swagger text of SurveyController.
        /// </summary>
        public static class Survey
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The event and default surveys of the parish: the builder with questions and options, the cover image, the results and the share with attendees of an event.";

            /// <summary>Summary of GetSurveys.</summary>
            public const string GetSurveysSummary = "Get the surveys";

            /// <summary>Description of GetSurveys.</summary>
            public const string GetSurveysDescription = "Returns one page of the surveys of the Event Surveys or Default Surveys tab, searched by title prefix and sorted by title or creation time.";

            /// <summary>Summary of GetSurveyById.</summary>
            public const string GetSurveyByIdSummary = "Get a survey";

            /// <summary>Description of GetSurveyById.</summary>
            public const string GetSurveyByIdDescription = "Returns one survey with its questions and options and the events of the parish for the builder; id 0 gives the blank form.";

            /// <summary>Summary of GetSurveyImage.</summary>
            public const string GetSurveyImageSummary = "Get the survey image";

            /// <summary>Description of GetSurveyImage.</summary>
            public const string GetSurveyImageDescription = "Returns the cover image file of a survey of the parish.";

            /// <summary>Summary of GetSurveyResults.</summary>
            public const string GetSurveyResultsSummary = "Get the survey results";

            /// <summary>Description of GetSurveyResults.</summary>
            public const string GetSurveyResultsDescription = "Returns the number of answers per question and per option of a survey, for one event or for all events of a default survey.";

            /// <summary>Summary of GetSurveyTextAnswers.</summary>
            public const string GetSurveyTextAnswersSummary = "Get the text answers";

            /// <summary>Description of GetSurveyTextAnswers.</summary>
            public const string GetSurveyTextAnswersDescription = "Returns one page of the text answers of a question of a survey, newest first.";

            /// <summary>Summary of GetSurveyRespondents.</summary>
            public const string GetSurveyRespondentsSummary = "Get the respondents";

            /// <summary>Description of GetSurveyRespondents.</summary>
            public const string GetSurveyRespondentsDescription = "Returns one page of the people who answered a survey, sorted by submitted time or name.";

            /// <summary>Summary of GetSurveyPending.</summary>
            public const string GetSurveyPendingSummary = "Get the attendees who have not answered";

            /// <summary>Description of GetSurveyPending.</summary>
            public const string GetSurveyPendingDescription = "Returns one page of the attendees who were sent a survey and have not answered it yet, sorted by invitation time, name or e-mail.";

            /// <summary>Summary of SaveSurvey.</summary>
            public const string SaveSurveySummary = "Add a survey";

            /// <summary>Description of SaveSurvey.</summary>
            public const string SaveSurveyDescription = "Adds a survey with its questions and options; the title must be unique among the live surveys of the parish and audience.";

            /// <summary>Summary of UploadSurveyImage.</summary>
            public const string UploadSurveyImageSummary = "Upload the survey image";

            /// <summary>Description of UploadSurveyImage.</summary>
            public const string UploadSurveyImageDescription = "Uploads the cover image (PNG or JPEG, at most 1 MB) of a survey, replacing the previous one.";

            /// <summary>Summary of ShareSurvey.</summary>
            public const string ShareSurveySummary = "Share a survey";

            /// <summary>Description of ShareSurvey.</summary>
            public const string ShareSurveyDescription = "Records the share of a Published survey with chosen attendees of an event; the invitations stay Not Sent while mail is off.";

            /// <summary>Summary of UpdateSurvey.</summary>
            public const string UpdateSurveySummary = "Update a survey";

            /// <summary>Description of UpdateSurvey.</summary>
            public const string UpdateSurveyDescription = "Updates a survey with its questions and options; once it has answers only the title, the image and the status can change.";

            /// <summary>Summary of SetSurveyStatus.</summary>
            public const string SetSurveyStatusSummary = "Set the survey status";

            /// <summary>Description of SetSurveyStatus.</summary>
            public const string SetSurveyStatusDescription = "Sets a survey Draft, Published or Closed.";

            /// <summary>Summary of DeleteSurvey.</summary>
            public const string DeleteSurveySummary = "Delete a survey";

            /// <summary>Description of DeleteSurvey.</summary>
            public const string DeleteSurveyDescription = "Deletes a survey (soft delete); its answers stay for the history.";

            /// <summary>Summary of DeleteSurveyQuestion.</summary>
            public const string DeleteSurveyQuestionSummary = "Delete a survey question";

            /// <summary>Description of DeleteSurveyQuestion.</summary>
            public const string DeleteSurveyQuestionDescription = "Deletes one question, with its options, of a survey that has no answers yet; the survey keeps at least one question.";

            /// <summary>Summary of DeleteSurveyImage.</summary>
            public const string DeleteSurveyImageSummary = "Remove the survey image";

            /// <summary>Description of DeleteSurveyImage.</summary>
            public const string DeleteSurveyImageDescription = "Removes the cover image of a survey.";
        }

        /// <summary>
        /// Swagger text of EvaluationController.
        /// </summary>
        public static class Evaluation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The post-event evaluation of the staff: the events with their evaluation counts, the evaluation form of an event and its results.";

            /// <summary>Summary of GetEvaluations.</summary>
            public const string GetEvaluationsSummary = "Get the evaluations";

            /// <summary>Description of GetEvaluations.</summary>
            public const string GetEvaluationsDescription = "Returns one page of the events of the parish with the number of staff evaluations and the signed-in user's own.";

            /// <summary>Summary of GetEventEvaluation.</summary>
            public const string GetEventEvaluationSummary = "Get the evaluation results";

            /// <summary>Description of GetEventEvaluation.</summary>
            public const string GetEventEvaluationDescription = "Returns the results of the evaluation form of an event and the staff who answered.";

            /// <summary>Summary of GetEvaluationForm.</summary>
            public const string GetEvaluationFormSummary = "Get the evaluation form";

            /// <summary>Description of GetEvaluationForm.</summary>
            public const string GetEvaluationFormDescription = "Returns the evaluation form of an event with the signed-in user's own answers.";

            /// <summary>Summary of SaveEvaluation.</summary>
            public const string SaveEvaluationSummary = "Save an evaluation";

            /// <summary>Description of SaveEvaluation.</summary>
            public const string SaveEvaluationDescription = "Saves the signed-in user's evaluation of an event; an earlier evaluation of the user is replaced.";
        }

        /// <summary>
        /// Swagger text of ParticipantSurveyController.
        /// </summary>
        public static class ParticipantSurvey
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The surveys a participant with a Confirmed booking answers in the participant portal, once per survey and event.";

            /// <summary>Summary of GetMySurveys.</summary>
            public const string GetMySurveysSummary = "Get my surveys";

            /// <summary>Description of GetMySurveys.</summary>
            public const string GetMySurveysDescription = "Returns the Published surveys of the event of a Confirmed booking and the default surveys of its parish, with whether each is answered.";

            /// <summary>Summary of GetMySurvey.</summary>
            public const string GetMySurveySummary = "Get my survey";

            /// <summary>Description of GetMySurvey.</summary>
            public const string GetMySurveyDescription = "Returns one survey of a Confirmed booking with the participant's own answers once answered.";

            /// <summary>Summary of GetMySurveyImage.</summary>
            public const string GetMySurveyImageSummary = "Get my survey image";

            /// <summary>Description of GetMySurveyImage.</summary>
            public const string GetMySurveyImageDescription = "Returns the cover image file of a survey of a Confirmed booking.";

            /// <summary>Summary of SaveMySurvey.</summary>
            public const string SaveMySurveySummary = "Answer a survey";

            /// <summary>Description of SaveMySurvey.</summary>
            public const string SaveMySurveyDescription = "Saves the participant's answers to a survey of a Confirmed booking; a survey is answered once for an event.";
        }

        /// <summary>
        /// Swagger text of RoleRightController.
        /// </summary>
        public static class RoleRight
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The page rights of the roles of the organisation: which pages of the Event portal a role cannot open, may only read or may also change.";

            /// <summary>Summary of GetRoleRightRoles.</summary>
            public const string GetRoleRightRolesSummary = "List the roles";

            /// <summary>Description of GetRoleRightRoles.</summary>
            public const string GetRoleRightRolesDescription = "Returns the roles whose page rights can be edited.";

            /// <summary>Summary of GetRoleRights.</summary>
            public const string GetRoleRightsSummary = "Get the page rights of a role";

            /// <summary>Description of GetRoleRights.</summary>
            public const string GetRoleRightsDescription = "Returns every page of the portal with its group, route and the access the role has in the signed-in organisation (None, Read Only or Read/Write).";

            /// <summary>Summary of UpdateRoleRights.</summary>
            public const string UpdateRoleRightsSummary = "Save the page rights of a role";

            /// <summary>Description of UpdateRoleRights.</summary>
            public const string UpdateRoleRightsDescription = "Saves the access of a role to the listed pages for the signed-in organisation in one transaction; a role cannot remove its own access to the Role Rights page.";
        }

        /// <summary>
        /// Swagger text of RoleController.
        /// </summary>
        public static class Role
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The roles of the organization: list, add, rename and delete the roles that staff users hold; the page rights of a role are set on Role Rights.";

            /// <summary>Summary of GetRoles.</summary>
            public const string GetRolesSummary = "Get the roles";

            /// <summary>Description of GetRoles.</summary>
            public const string GetRolesDescription = "Returns one page of the roles of the organization (the built-in Event Manager role and its own), with the number of users of each, search and sort.";

            /// <summary>Summary of GetRoleById.</summary>
            public const string GetRoleByIdSummary = "Get a role";

            /// <summary>Description of GetRoleById.</summary>
            public const string GetRoleByIdDescription = "Returns one role of the organization for the edit form.";

            /// <summary>Summary of GetRoleOptions.</summary>
            public const string GetRoleOptionsSummary = "Get the role options";

            /// <summary>Description of GetRoleOptions.</summary>
            public const string GetRoleOptionsDescription = "Returns every role of the organization by name for the Role field of the user form.";

            /// <summary>Summary of SaveRole.</summary>
            public const string SaveRoleSummary = "Add a role";

            /// <summary>Description of SaveRole.</summary>
            public const string SaveRoleDescription = "Adds a role to the organization; the name must not be used by another role of the organization. The role has no page right until it is set on Role Rights.";

            /// <summary>Summary of UpdateRole.</summary>
            public const string UpdateRoleSummary = "Rename a role";

            /// <summary>Description of UpdateRole.</summary>
            public const string UpdateRoleDescription = "Renames a role of the organization; the built-in Event Manager role cannot be renamed.";

            /// <summary>Summary of DeleteRole.</summary>
            public const string DeleteRoleSummary = "Delete a role";

            /// <summary>Description of DeleteRole.</summary>
            public const string DeleteRoleDescription = "Deletes a role of the organization and its page rights; refused for the built-in Event Manager role and while users hold the role.";
        }
    }
}
