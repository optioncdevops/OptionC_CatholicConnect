namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// Event-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class EventErrorCodes
    {
        /// <summary>The payment provider cannot be reached or answered an error: the request can be tried again later.</summary>
        public const int ServiceUnavailable = 503;
    }

    /// <summary>
    /// Event-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// </summary>
    public static class EventMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid email or password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed in successfully.";

        /// <summary>The CFR launch code was refused or is missing.</summary>
        public const string LaunchFailed = "Sign in from CFR failed. Open the app from CFR again.";

        /// <summary>No Event account has the e-mail address CFR proved.</summary>
        public const string LaunchAccountNotFound = "No event account matches your CFR email. Contact your administrator.";

        /// <summary>The launch code is empty.</summary>
        public const string LaunchCodeRequired = "Launch code is required.";

        /// <summary>The launch code is longer than the limit.</summary>
        public const string LaunchCodeTooLong = "Launch code is too long.";

        /// <summary>The e-mail address typed too many wrong passwords and is locked for a while; {0} is the time left (for example "15 minutes"). The same answer for a known and an unknown address.</summary>
        public static readonly System.Text.CompositeFormat SignInLockedOut = System.Text.CompositeFormat.Parse("Too many failed sign-in attempts. Try again in {0}.");

        /// <summary>The account is locked.</summary>
        public const string AccountLocked = "Your account is locked. Contact your administrator.";

        /// <summary>The account is disabled.</summary>
        public const string AccountDisabled = "Your account is disabled. Contact your administrator.";

        /// <summary>The role asked for is not one the user holds.</summary>
        public const string RoleNotHeld = "You do not hold this role.";

        /// <summary>The role was changed.</summary>
        public const string RoleChanged = "Role changed successfully.";

        /// <summary>The current password given for a change is wrong.</summary>
        public const string CurrentPasswordIncorrect = "The current password is incorrect.";

        /// <summary>The password was changed.</summary>
        public const string PasswordChanged = "Password changed successfully.";

        /// <summary>The neutral answer of the forgot-password form, whatever the e-mail.</summary>
        public const string ForgotPasswordNeutral = "If the email belongs to an account, a password reset link has been sent to it.";

        /// <summary>The reset link is unknown, used or expired.</summary>
        public const string ResetLinkInvalid = "This password reset link is invalid or has expired.";

        /// <summary>The password was reset.</summary>
        public const string PasswordResetSuccessful = "Password reset successfully.";

        /// <summary>Validation: reset token missing.</summary>
        public const string TokenRequired = "Reset token is required.";

        /// <summary>Validation: reset token too long.</summary>
        public const string TokenTooLong = "Reset token is too long.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string EmailRequired = "Email is required.";

        /// <summary>Validation: e-mail not valid.</summary>
        public const string EmailInvalid = "Enter a valid email address.";

        /// <summary>Validation: e-mail too long.</summary>
        public const string EmailTooLong = "Email is too long.";

        /// <summary>Validation: password missing.</summary>
        public const string PasswordRequired = "Password is required.";

        /// <summary>Validation: password too long.</summary>
        public const string PasswordTooLong = "Password is too long.";

        /// <summary>Validation: current password missing.</summary>
        public const string CurrentPasswordRequired = "Current password is required.";

        /// <summary>Validation: new password too short.</summary>
        public const string NewPasswordTooShort = "New password must be at least 8 characters.";

        /// <summary>Validation: new password does not follow the pattern.</summary>
        public const string NewPasswordWeak = "New password must contain an upper-case letter, a lower-case letter, a digit and a special character.";

        /// <summary>Validation: the new password is the same as the current one.</summary>
        public const string NewPasswordSameAsCurrent = "New password must be different from the current password.";

        /// <summary>Validation: confirmation differs from the new password.</summary>
        public const string PasswordsDoNotMatch = "New password and confirm password do not match.";

        /// <summary>Validation: role missing.</summary>
        public const string RoleRequired = "Role is required.";

        /// <summary>Validation: the support data node is not 1 to 9.</summary>
        public const string SupportDataNodeInvalid = "Support data type is invalid.";

        /// <summary>Validation: the identifier of a support data row is missing.</summary>
        public const string SupportDataIdRequired = "Id is required.";

        /// <summary>Validation: the name of a support data row is missing; {0} is the node name from SupportDataNodeName ("Location Is Required.").</summary>
        public static readonly System.Text.CompositeFormat SupportDataNameRequired = System.Text.CompositeFormat.Parse("{0} is required.");

        /// <summary>Validation: the name of a support data row is too long; {0} is the node name from SupportDataNodeName.</summary>
        public static readonly System.Text.CompositeFormat SupportDataNameTooLong = System.Text.CompositeFormat.Parse("{0} must be at most 50 characters.");

        /// <summary>Validation: the name of a support data row holds a character that is not allowed; {0} is the node name from SupportDataNodeName.</summary>
        public static readonly System.Text.CompositeFormat SupportDataNameInvalid = System.Text.CompositeFormat.Parse("{0} can only contain letters, digits, spaces, apostrophes, hyphens, ampersands, periods, commas, slashes and parentheses.");

        /// <summary>Validation: the country filter of the state list is not a positive identifier.</summary>
        public const string CountryIdInvalid = "Country is invalid.";

        /// <summary>A support data name already exists in the list of the parish.</summary>
        public const string SupportDataNameExists = "A record with this name already exists.";

        /// <summary>A support data row that other records refer to cannot be deleted.</summary>
        public const string SupportDataInUse = "This record is in use and cannot be deleted.";

        /// <summary>The status row the event lifecycle depends on cannot be deleted.</summary>
        public const string SupportDataSystemRow = "This status is required by the system and cannot be deleted.";

        /// <summary>Validation: the event name is missing.</summary>
        public const string EventNameRequired = "Event name is required.";

        /// <summary>Validation: the event name is too long.</summary>
        public const string EventNameTooLong = "Event name must be at most 50 characters.";

        /// <summary>Validation: the event name holds a markup character.</summary>
        public const string EventNameInvalid = "Event name cannot contain the characters < Or >.";

        /// <summary>Validation: the description is missing.</summary>
        public const string EventDescriptionRequired = "Description is required.";

        /// <summary>Validation: the description is too long.</summary>
        public const string EventDescriptionTooLong = "Description must be at most 500 characters.";

        /// <summary>Validation: the mode is not 0 or 1.</summary>
        public const string EventModeInvalid = "Mode of event is invalid.";

        /// <summary>Validation: the number of participants is out of range.</summary>
        public const string EventParticipantsInvalid = "Number of participants must be between 1 and 99999.";

        /// <summary>Validation: the tags are too long.</summary>
        public const string EventTagsTooLong = "Tags must be at most 200 characters.";

        /// <summary>Validation: the start date is not a yyyy-MM-dd date.</summary>
        public const string EventStartDateInvalid = "Start date is not a valid date.";

        /// <summary>Validation: the start time is not an HH:mm time.</summary>
        public const string EventStartTimeInvalid = "Start time is not a valid time.";

        /// <summary>Validation: the end date is not a yyyy-MM-dd date.</summary>
        public const string EventEndDateInvalid = "End date is not a valid date.";

        /// <summary>Validation: the end time is not an HH:mm time.</summary>
        public const string EventEndTimeInvalid = "End time is not a valid time.";

        /// <summary>Validation: the end is not after the start.</summary>
        public const string EventEndNotAfterStart = "The end must be after the start.";

        /// <summary>Validation: the time zone is missing.</summary>
        public const string EventTimeZoneRequired = "Time zone is required.";

        /// <summary>Validation: the time zone is too long.</summary>
        public const string EventTimeZoneTooLong = "Time zone must be at most 50 characters.";

        /// <summary>Validation: the location is missing.</summary>
        public const string EventLocationRequired = "Location is required.";

        /// <summary>Validation: an online event has no meeting link.</summary>
        public const string EventMeetingLinkRequired = "Meeting link is required for an online event.";

        /// <summary>Validation: the meeting link is not an http or https address.</summary>
        public const string EventMeetingLinkInvalid = "Meeting link must be a valid HTTP or HTTPS address.";

        /// <summary>Validation: the meeting link is too long.</summary>
        public const string EventMeetingLinkTooLong = "Meeting link must be at most 500 characters.";

        /// <summary>Validation: the category is missing.</summary>
        public const string EventCategoryRequired = "Category is required.";

        /// <summary>Validation: the event type is not a positive identifier.</summary>
        public const string EventTypeInvalid = "Event type is invalid.";

        /// <summary>Validation: the status is missing.</summary>
        public const string EventStatusRequired = "Status is required.";

        /// <summary>Validation: the coordinator is missing.</summary>
        public const string EventCoordinatorRequired = "Coordinator is required.";

        /// <summary>Validation: a fund-raising event has no target above 0.</summary>
        public const string EventTargetAmountRequired = "Target amount must be greater than 0 for a fundraising event.";

        /// <summary>Validation: a greeting is too long.</summary>
        public const string EventGreetingTooLong = "Greeting must be at most 200 characters.";

        /// <summary>Validation: the tab is not 0 to 3.</summary>
        public const string EventTabInvalid = "Tab is invalid.";

        /// <summary>Validation: no image file was sent.</summary>
        public const string EventImagesRequired = "At least one image is required.";

        /// <summary>Validation: more than ten image files were sent.</summary>
        public const string EventImagesTooMany = "At most 10 images can be uploaded at once.";

        /// <summary>Validation: an image is larger than 2 MB.</summary>
        public const string EventImageTooLarge = "Each image must be at most 2 MB.";

        /// <summary>Validation: the logo is larger than 1 MB.</summary>
        public const string EventLogoTooLarge = "The logo must be at most 1 MB.";

        /// <summary>Validation: a file is not a PNG or JPEG image by extension and content.</summary>
        public const string EventImageInvalidType = "Only PNG, JPEG or GIF images are allowed.";

        /// <summary>Validation: a file name is too long.</summary>
        public const string EventImageNameTooLong = "The file name must be at most 100 characters.";

        /// <summary>Validation: no logo file was sent.</summary>
        public const string EventLogoRequired = "A logo file is required.";

        /// <summary>An event of the parish already has this name.</summary>
        public const string EventNameExists = "An event with this name already exists.";

        /// <summary>A lookup row is not of the parish or of its list.</summary>
        public const string EventLookupInvalid = "The selected location, category, event type or status is not valid.";

        /// <summary>The coordinator is not an active user of the parish.</summary>
        public const string EventCoordinatorInvalid = "The selected coordinator is not valid.";

        /// <summary>The time zone is unknown, the end is before the start, or the start is in the past.</summary>
        public const string EventDateInvalid = "The start must not be in the past and the end must not be before the start.";

        /// <summary>The event is Completed and locked.</summary>
        public const string EventCompleted = "This event is completed and cannot be changed.";

        /// <summary>The event has not started, so it cannot be Completed.</summary>
        public const string EventNotStarted = "An event cannot be completed before it has started.";

        /// <summary>The event has not started, so it cannot be set to Ongoing.</summary>
        public const string EventOngoingNotStarted = "An event cannot be set to ongoing before it has started.";

        /// <summary>The event is archived and read only.</summary>
        public const string EventArchived = "This event is archived. Restore it to change it.";

        /// <summary>The event was archived.</summary>
        public const string EventArchivedSuccessfully = "Archived successfully.";

        /// <summary>The event was restored.</summary>
        public const string EventRestoredSuccessfully = "Restored successfully.";

        /// <summary>The event was copied.</summary>
        public const string EventCopied = "Copied successfully.";

        /// <summary>The event has started, so it can no longer be edited or deleted (the legacy rule: only an upcoming event).</summary>
        public const string EventNotUpcoming = "Only an upcoming event can be edited or deleted.";

        /// <summary>Something refers to the event, so it cannot be deleted.</summary>
        public const string EventInUse = "This event is in use and cannot be deleted.";

        /// <summary>The event already has ten images.</summary>
        public const string EventImageLimit = "An event can have at most 10 images.";

        /// <summary>The settings of a Completed event cannot change (none of the nine switches).</summary>
        public const string EventSettingsLocked = "The settings of a completed event cannot be changed.";

        /// <summary>Role Rights validation: no role is chosen.</summary>
        public const string RoleRightRoleRequired = "Role is required.";

        /// <summary>Role Rights validation: the list of page rights is missing or empty.</summary>
        public const string RoleRightRightsRequired = "At least one page right is required.";

        /// <summary>Role Rights validation: a page identifier is not a positive number.</summary>
        public const string RoleRightFeatureInvalid = "Page is not valid.";

        /// <summary>Role Rights validation: an access value is not 0 (None), 1 (Read/Write) or 2 (Read Only).</summary>
        public const string RoleRightAccessInvalid = "Access must be none, read only or read/write.";

        /// <summary>Role Rights validation: a page appears twice in the list.</summary>
        public const string RoleRightDuplicate = "A page appears more than once.";

        /// <summary>The role is not one whose rights can be edited.</summary>
        public const string RoleRightRoleNotFound = "Role not found.";

        /// <summary>A page of the list does not exist or is a section header.</summary>
        public const string RoleRightPageNotFound = "One or more pages were not found.";

        /// <summary>The signed-in user's own role cannot lose access to the Role Rights page.</summary>
        public const string RoleRightOwnAccess = "You cannot remove your own access to the role rights page.";

        /// <summary>Validation: the organization name is missing.</summary>
        public const string OrganizationNameRequired = "Organization name is required.";

        /// <summary>Validation: the organization name is too long.</summary>
        public const string OrganizationNameTooLong = "Organization name must be at most 250 characters.";

        /// <summary>Validation: an address line is too long.</summary>
        public const string OrganizationAddressTooLong = "Address lines must be at most 100 characters.";

        /// <summary>Validation: address line 1 is too short or has no letter.</summary>
        public const string OrganizationAddressInvalid = "Address must be at least 3 characters and contain a letter.";

        /// <summary>Validation: the city is too short or has characters other than letters.</summary>
        public const string OrganizationCityInvalid = "City must be at least 2 characters and use letters, spaces, apostrophes, hyphens and dots only.";

        /// <summary>Validation: the city is too long.</summary>
        public const string OrganizationCityTooLong = "City must be at most 50 characters.";

        /// <summary>Validation: the zip code is too long.</summary>
        public const string OrganizationZipTooLong = "Zip code must be at most 10 characters.";

        /// <summary>A United States zip code is not 12345 or 12345-6789 (save answers -8).</summary>
        public const string OrganizationZipInvalid = "Enter a zip code as 12345 or 12345-6789.";

        /// <summary>The zip code belongs to another state than the one chosen (save answers -9).</summary>
        public const string OrganizationZipNotInState = "The zip code does not match the selected state.";

        /// <summary>Validation: the phone is missing.</summary>
        public const string OrganizationPhoneRequired = "Phone is required.";

        /// <summary>Validation: the phone is not valid.</summary>
        public const string OrganizationPhoneInvalid = "Phone number must have 10 to 15 digits.";

        /// <summary>Validation: the web address is not an http or https address.</summary>
        public const string OrganizationWebAddressInvalid = "Web address must be a valid HTTP or HTTPS address.";

        /// <summary>Validation: a link is too long.</summary>
        public const string OrganizationLinkTooLong = "Web address, Twitter and Facebook must be at most 255 characters.";

        /// <summary>Validation: the state is not a positive identifier.</summary>
        public const string OrganizationStateInvalid = "State is invalid.";

        /// <summary>Validation: the country is missing.</summary>
        public const string OrganizationCountryRequired = "Country is required.";

        /// <summary>The state is not a state of the country.</summary>
        public const string OrganizationStateNotInCountry = "The state does not belong to the selected country.";

        /// <summary>The country has states and none was given.</summary>
        public const string OrganizationStateRequired = "State is required for this country.";

        /// <summary>The industry is not an active industry.</summary>
        public const string OrganizationIndustryInvalid = "Industry is invalid.";

        /// <summary>The currency is not a three-letter code of an active currency (event and organization profile).</summary>
        public const string CurrencyInvalid = "Currency is invalid.";

        /// <summary>The currency of an event with donations, pledges or bookings cannot change.</summary>
        public const string EventCurrencyLocked = "The currency cannot be changed after the event has donations, pledges or bookings.";

        /// <summary>The business type is not an active business type.</summary>
        public const string OrganizationBusinessTypeInvalid = "Business type is invalid.";

        /// <summary>Validation: the event of a content list is not a positive identifier.</summary>
        public const string EventIdRequired = "Event is required.";

        /// <summary>Validation: the existing user chosen as speaker is not a positive identifier.</summary>
        public const string SpeakerUserInvalid = "Existing user is invalid.";

        /// <summary>Validation: the first name of a speaker is missing.</summary>
        public const string SpeakerFirstNameRequired = "First name is required.";

        /// <summary>Validation: the first name of a speaker is too long.</summary>
        public const string SpeakerFirstNameTooLong = "First name must be at most 100 characters.";

        /// <summary>Validation: the last name of a speaker is missing.</summary>
        public const string SpeakerLastNameRequired = "Last name is required.";

        /// <summary>Validation: the last name of a speaker is too long.</summary>
        public const string SpeakerLastNameTooLong = "Last name must be at most 100 characters.";

        /// <summary>Validation: a name of a speaker holds a character that is not allowed.</summary>
        public const string SpeakerNameInvalid = "First name and last name can only contain letters, spaces, apostrophes, hyphens and periods.";

        /// <summary>Validation: the e-mail of a speaker is too long.</summary>
        public const string SpeakerEmailTooLong = "Email must be at most 255 characters.";

        /// <summary>Validation: the job title of a speaker is too long.</summary>
        public const string SpeakerJobTitleTooLong = "Job title must be at most 250 characters.";

        /// <summary>Validation: the organization of a speaker is too long.</summary>
        public const string SpeakerOrganizationTooLong = "Organization must be at most 100 characters.";

        /// <summary>Validation: the profile of a speaker is too long.</summary>
        public const string SpeakerProfileTooLong = "Profile must be at most 500 characters.";

        /// <summary>A live speaker of the event already has this e-mail or this user.</summary>
        public const string SpeakerExists = "A speaker with this email or user already exists for this event.";

        /// <summary>The user chosen as speaker is not an active user of the parish.</summary>
        public const string SpeakerUserNotValid = "The selected user is not valid.";

        /// <summary>The Speakers module of the event is switched off.</summary>
        public const string SpeakersDisabled = "The speakers module is switched off for this event.";

        /// <summary>Validation: the sponsor name is missing.</summary>
        public const string SponsorNameRequired = "Sponsor name is required.";

        /// <summary>Validation: the sponsor name is too long.</summary>
        public const string SponsorNameTooLong = "Sponsor name must be at most 100 characters.";

        /// <summary>Validation: the sponsor name holds a markup character.</summary>
        public const string SponsorNameInvalid = "Sponsor name cannot contain the characters < Or >.";

        /// <summary>Validation: no type of sponsorship is chosen, or it is not one of the list of the organisation (-2).</summary>
        public const string SponsorshipTypeInvalid = "Select a valid type of sponsorship.";

        /// <summary>Validation: the type of donation is not 1 or 2.</summary>
        public const string SponsorDonationTypeInvalid = "Type of donation must be amount or in kind gifts.";

        /// <summary>Validation: the amount of an amount sponsor is missing or out of range.</summary>
        public const string SponsorAmountInvalid = "Donation amount must be greater than 0 and at most 9,999,999.99.";

        /// <summary>Validation: the item name of an in-kind sponsor is missing.</summary>
        public const string SponsorItemNameRequired = "Item name is required for in kind gifts.";

        /// <summary>Validation: the item name of an in-kind sponsor is too long.</summary>
        public const string SponsorItemNameTooLong = "Item name must be at most 150 characters.";

        /// <summary>Validation: the item count of an in-kind sponsor is missing or out of range.</summary>
        public const string SponsorItemCountInvalid = "Item count must be between 1 and 99,999,999.";

        /// <summary>The Sponsors module of the event is switched off.</summary>
        public const string SponsorsDisabled = "The sponsors module is switched off for this event.";

        /// <summary>Validation: no photo file was sent.</summary>
        public const string PhotosRequired = "At least one photo is required.";

        /// <summary>Validation: more than ten photo files were sent.</summary>
        public const string PhotosTooMany = "At most 10 photos can be uploaded at once.";

        /// <summary>Validation: a photo is larger than 5 MB.</summary>
        public const string PhotoTooLarge = "Each photo must be at most 5 MB.";

        /// <summary>Validation: the photos of one upload are larger than 9 MB together.</summary>
        public const string PhotosUploadTooLarge = "The photos of one upload must be at most 9 MB together.";

        /// <summary>A photo file could not be written to the storage folder; the photo is not added.</summary>
        public const string PhotoSaveFailed = "The photo could not be saved. Please try again or choose a different file.";

        /// <summary>The server has no photo storage folder configured (ApplicationFilePath:Doc_BasePath is empty); nothing the user can fix.</summary>
        public const string PhotoStorageNotConfigured = "Photo storage is not set up on the server. Please contact support.";

        /// <summary>The event already has 200 photos.</summary>
        public const string PhotoLimit = "An event can have at most 200 photos.";

        /// <summary>The Photo Gallery module of the event is switched off.</summary>
        public const string PhotoGalleryDisabled = "The photo gallery module is switched off for this event.";

        /// <summary>Validation: the ticket name is missing.</summary>
        public const string TicketNameRequired = "Ticket name is required.";

        /// <summary>Validation: the ticket name is longer than 50 characters.</summary>
        public const string TicketNameTooLong = "Ticket name must be at most 50 characters.";

        /// <summary>Validation: the price of a paid ticket is missing or out of range.</summary>
        public const string TicketPriceInvalid = "Ticket price must be greater than 0 and at most 999,999.99.";

        /// <summary>Validation: the available quantity is out of range.</summary>
        public const string TicketQuantityInvalid = "Available quantity must be between 0 and 99,999.";

        /// <summary>Validation: the ticket description is too long.</summary>
        public const string TicketDescriptionTooLong = "Ticket description must be at most 500 characters.";

        /// <summary>Validation: the sales start date is not a date.</summary>
        public const string TicketSalesStartDateInvalid = "Sales start date is not a valid date.";

        /// <summary>Validation: the sales start time is not a time.</summary>
        public const string TicketSalesStartTimeInvalid = "Sales start time is not a valid time.";

        /// <summary>Validation: the sales end date is not a date.</summary>
        public const string TicketSalesEndDateInvalid = "Sales end date is not a valid date.";

        /// <summary>Validation: the sales end time is not a time.</summary>
        public const string TicketSalesEndTimeInvalid = "Sales end time is not a valid time.";

        /// <summary>Validation: the sales period does not end after it starts.</summary>
        public const string TicketSalesEndNotAfterStart = "The sales period must end after it starts.";

        /// <summary>Validation: a tickets-per-order value is out of range.</summary>
        public const string TicketPerOrderInvalid = "Tickets per order must be between 1 and 100.";

        /// <summary>Validation: the minimum tickets per order is above the maximum.</summary>
        public const string TicketPerOrderMinAboveMax = "Minimum tickets per order cannot be more than the maximum.";

        /// <summary>Validation: the maximum tickets per order is above a limited quantity.</summary>
        public const string TicketPerOrderAboveQuantity = "Maximum tickets per order cannot be more than the available quantity.";

        /// <summary>The event already has a live ticket of this type (-1).</summary>
        public const string TicketTypeExists = "This event already has a ticket with this name.";

        /// <summary>The ticket type is not a ticket type of the parish (-2).</summary>
        public const string TicketTypeInvalid = "The selected ticket type is not valid.";

        /// <summary>The sales period ends in the past or after the event (-5).</summary>
        public const string TicketSalesPeriodInvalid = "The sales period must end in the future and no later than the end of the event.";

        /// <summary>The event already has 50 tickets (-8).</summary>
        public const string TicketLimit = "An event can have at most 50 tickets.";

        /// <summary>The limited ticket quantities exceed the number of participants (-10).</summary>
        public const string TicketCapacityExceeded = "The ticket quantities cannot exceed the number of participants of the event.";

        /// <summary>The Registration Form module of the event is switched off (tickets and the registration form).</summary>
        public const string RegistrationFormDisabled = "The registration form module is switched off for this event.";

        /// <summary>The questions of the registration form are locked because the event has attendees (-15).</summary>
        public const string RegistrationQuestionsLocked = "The questions cannot be changed after registrations have started.";

        /// <summary>Validation: no ticket was chosen (discount form, price preview).</summary>
        public const string DiscountTicketRequired = "Ticket is required.";

        /// <summary>Validation: the discount code is empty.</summary>
        public const string DiscountCodeRequired = "Discount code is required.";

        /// <summary>Validation: the discount code is too long.</summary>
        public const string DiscountCodeTooLong = "Discount code must be at most 30 characters.";

        /// <summary>Validation: the discount code holds other characters.</summary>
        public const string DiscountCodeInvalid = "Discount code can only contain letters, digits, hyphens and underscores.";

        /// <summary>Validation: the offer type is not one of the three.</summary>
        public const string DiscountOfferTypeInvalid = "Offer type must be buy x get y free, reduction or percentage.";

        /// <summary>Validation: the buy or get quantity of an offer 1 discount is missing or out of range.</summary>
        public const string DiscountBuyGetInvalid = "Quantity to buy and quantity to get must be between 1 and 99.";

        /// <summary>Validation: the reduction is missing or out of range.</summary>
        public const string DiscountAmountInvalid = "Discount value must be greater than 0 and at most 999,999.99.";

        /// <summary>Validation: the percentage is missing or out of range.</summary>
        public const string DiscountPercentInvalid = "Discount percentage must be greater than 0 and at most 100.";

        /// <summary>Validation: the tickets the discount applies to are not one of the three.</summary>
        public const string DiscountAppliesToInvalid = "Applies to must be all tickets, specific tickets or a ticket range.";

        /// <summary>Validation: the specific ticket numbers are not a comma separated list.</summary>
        public const string DiscountNumbersInvalid = "Ticket numbers must be numbers above 0 separated by commas, like 1,2,5.";

        /// <summary>Validation: the ticket range is not two numbers in order.</summary>
        public const string DiscountRangeInvalid = "Ticket range must be two numbers above 0 like 1-10, the first not above the second.";

        /// <summary>Validation: the ticket numbers text is too long.</summary>
        public const string DiscountNumbersTooLong = "Ticket numbers must be at most 30 characters.";

        /// <summary>Validation: the first valid day is not a date.</summary>
        public const string DiscountValidFromInvalid = "Valid from is not a valid date.";

        /// <summary>Validation: the last valid day is not a date.</summary>
        public const string DiscountValidToInvalid = "Valid to is not a valid date.";

        /// <summary>Validation: the last valid day is before the first.</summary>
        public const string DiscountValidToBeforeFrom = "Valid to cannot be before valid from.";

        /// <summary>Validation: the usage limit is out of range.</summary>
        public const string DiscountUsageLimitInvalid = "Usage limit must be between 1 and 99,999.";

        /// <summary>A discount of the event already has this code (-1).</summary>
        public const string DiscountCodeExists = "A discount with this code already exists for this event.";

        /// <summary>The ticket is not a live ticket of the event (-2).</summary>
        public const string DiscountTicketInvalid = "The selected ticket is not valid.";

        /// <summary>A ticket number already has another discount (-11; legacy -9999).</summary>
        public const string DiscountOverlap = "Some of these tickets already have another discount.";

        /// <summary>The ticket is free or the reduction is not below its price (-12; legacy "@Price").</summary>
        public const string DiscountNotBelowPrice = "The discount must be less than the ticket price.";

        /// <summary>A ticket number is above the ticket quantity (-13; legacy "@Count").</summary>
        public const string DiscountNumbersAboveQuantity = "The ticket numbers cannot exceed the ticket quantity.";

        /// <summary>The Discounts module of the event is switched off.</summary>
        public const string DiscountsDisabled = "The discounts module is switched off for this event.";

        /// <summary>Validation: the quantity of the price preview is out of range.</summary>
        public const string PreviewQuantityInvalid = "Quantity must be between 1 and 100.";

        /// <summary>The quantity of the price preview is outside the tickets per order of the ticket (-14).</summary>
        public const string PreviewQuantityOutsideOrder = "The quantity must be between the minimum and maximum tickets per order of the ticket.";

        /// <summary>Validation: the registration start date is missing or not a date.</summary>
        public const string RegistrationStartDateInvalid = "Registration start date is not a valid date.";

        /// <summary>Validation: the registration end date is missing or not a date.</summary>
        public const string RegistrationEndDateInvalid = "Registration end date is not a valid date.";

        /// <summary>Validation: the registration end date is before the start date.</summary>
        public const string RegistrationEndBeforeStart = "Registration end date cannot be before the start date.";

        /// <summary>Validation: the most registrations is out of range.</summary>
        public const string RegistrationMaxInvalid = "Max registration count must be between 0 and 99,999.";

        /// <summary>Validation: registration is open and the most registrations is 0.</summary>
        public const string RegistrationMaxRequired = "Max registration count must be at least 1 when registration is open.";

        /// <summary>The most registrations is above the number of participants of the event (-10).</summary>
        public const string RegistrationMaxAboveCapacity = "Max registration count cannot exceed the number of participants of the event.";

        /// <summary>The registration period ends after the event (-5).</summary>
        public const string RegistrationPeriodInvalid = "The registration period must end no later than the end date of the event.";

        /// <summary>Validation: the form title is too long.</summary>
        public const string FormTitleTooLong = "Form title must be at most 100 characters.";

        /// <summary>Validation: the form description is too long.</summary>
        public const string FormDescriptionTooLong = "Form description must be at most 150 characters.";

        /// <summary>Validation: the form has more than 30 questions.</summary>
        public const string QuestionsTooMany = "A registration form can have at most 30 questions.";

        /// <summary>Validation: a question has no field name.</summary>
        public const string QuestionLabelRequired = "Field name is required.";

        /// <summary>Validation: a field name is too long.</summary>
        public const string QuestionLabelTooLong = "Field name must be at most 100 characters.";

        /// <summary>Validation: two questions have the same field name.</summary>
        public const string QuestionLabelDuplicate = "Each field name can be used only once in the form.";

        /// <summary>Validation: the input type is not one of the four.</summary>
        public const string QuestionInputTypeInvalid = "Input type must be text, radio button, dropdown, date, email, phone or number.";

        /// <summary>A question repeats a field every attendee already fills in.</summary>
        public const string QuestionLabelBuiltIn = "First name, last name and email are asked automatically. Add only extra questions.";

        /// <summary>Validation: a radio button or dropdown has no input values.</summary>
        public const string QuestionOptionsRequired = "Input values are required for a radio button or dropdown.";

        /// <summary>Validation: the input values are not 2 to 20 values of at most 50 characters.</summary>
        public const string QuestionOptionsInvalid = "Input values must be 2 to 20 comma separated values of at most 50 characters each.";

        /// <summary>Validation: a radio button or dropdown lists the same input value more than once (any letter case).</summary>
        public const string QuestionOptionsDuplicate = "Each input value can be used only once in a question.";

        /// <summary>Validation: a question identifier is negative.</summary>
        public const string QuestionIdInvalid = "Question id cannot be negative.";

        /// <summary>A question sent with an id is not a question of the event (-2).</summary>
        public const string QuestionNotOfEvent = "A question of the form does not belong to this event.";

        /// <summary>Validation: the invitation subject is empty.</summary>
        public const string InvitationSubjectRequired = "Subject is required.";

        /// <summary>Validation: the invitation subject is too long.</summary>
        public const string InvitationSubjectTooLong = "Subject must be at most 150 characters.";

        /// <summary>Validation: the invitation message is too long.</summary>
        public const string InvitationMessageTooLong = "Message must be at most 2000 characters.";

        /// <summary>Validation: no recipient.</summary>
        public const string InvitationRecipientsRequired = "At least one recipient is required.";

        /// <summary>Validation: more than 50 recipients.</summary>
        public const string InvitationRecipientsTooMany = "At most 50 recipients can be invited at once.";

        /// <summary>Validation: a recipient is not an e-mail address.</summary>
        public const string InvitationRecipientInvalid = "Every recipient must be a valid email address of at most 255 characters.";

        /// <summary>Validation: a recipient is listed twice.</summary>
        public const string InvitationRecipientDuplicate = "A recipient is listed more than once.";

        /// <summary>A recipient is already invited to the event (-1).</summary>
        public const string InvitationRecipientExists = "Some recipients have already been invited to this event.";

        /// <summary>Every mail of the invitation was sent (legacy "Sent Successfully.").</summary>
        public const string InvitationSent = "Sent successfully.";

        /// <summary>The invitation is saved but no mail was sent (mail sending is off or failed).</summary>
        public const string InvitationNotSent = "The invitation is saved but the mails were not sent.";

        /// <summary>The invitation is saved but some mails were not sent.</summary>
        public const string InvitationPartlySent = "The invitation is saved but some mails were not sent.";

        /// <summary>Start-up fault: JWTSetting:Audience is empty, so participant tokens could not be told apart from staff tokens (decision P5-1).</summary>
        public const string JwtAudienceMissing = "The JWTSetting:audience setting is required by the event API.";

        /// <summary>A sign-up was received and the account was created; the participant signs in next.</summary>
        public const string ParticipantSignUpReceived = "Registration received. Please sign in to continue.";

        /// <summary>Sign Out ended the session: the token of the request is on the deny list (QA D68).</summary>
        public const string SignedOut = "Signed out successfully.";

        /// <summary>The token was signed out (it is on the deny list) and is refused.</summary>
        public const string TokenRevoked = "The token was signed out.";

        /// <summary>The sign-up e-mail already has an account (QA D66): nothing is created and nobody is signed in.</summary>
        public const string ParticipantEmailExists = "An account with this email already exists. Sign in or reset your password.";

        /// <summary>The image captcha of the sign-up was missing, wrong, expired or already used.</summary>
        public const string CaptchaFailed = "The captcha answer is wrong or has expired. Type the characters of the new image.";

        /// <summary>The participant account is disabled.</summary>
        public const string ParticipantDisabled = "Your account is disabled.";

        /// <summary>A verification code was sent.</summary>
        public const string VerificationCodeSent = "A verification code is sent to your email address.";

        /// <summary>A verification code was made but mail sending is off or failed.</summary>
        public const string VerificationCodeNotSent = "The verification code could not be sent. Please try again later.";

        /// <summary>The e-mail address is already verified.</summary>
        public const string EmailAlreadyVerified = "Your email address is already verified.";

        /// <summary>The e-mail address was verified.</summary>
        public const string EmailVerified = "Email address verified successfully.";

        /// <summary>No live verification code, or it has expired.</summary>
        public const string VerificationCodeExpired = "The verification code has expired. Please request a new one.";

        /// <summary>A wrong verification code.</summary>
        public const string VerificationCodeWrong = "The verification code is not correct.";

        /// <summary>Too many wrong verification codes.</summary>
        public const string VerificationTooManyTries = "Too many wrong codes. Please try again later.";

        /// <summary>A free booking was saved: it is confirmed.</summary>
        public const string BookingConfirmed = "Your booking is confirmed.";

        /// <summary>A paid booking was saved: it waits for payment.</summary>
        public const string BookingPendingPayment = "Your booking is saved and waits for payment.";

        /// <summary>Registration of the event is off or outside its dates.</summary>
        public const string RegistrationClosed = "Registration for this event is closed.";

        /// <summary>A ticket of the order is not on sale.</summary>
        public const string TicketNotOnSale = "A selected ticket is not on sale.";

        /// <summary>Not enough tickets or places are left.</summary>
        public const string TicketsSoldOut = "Not enough tickets are left for this order.";

        /// <summary>A required answer of an attendee is missing.</summary>
        public const string AnswerMissing = "Please answer every required question for each attendee.";

        /// <summary>An answer is not valid for its question.</summary>
        public const string AnswerInvalid = "An answer is not valid for its question.";

        /// <summary>The attendees do not match the tickets of the booking.</summary>
        public const string AttendeesMismatch = "Enter one attendee for each ticket of the booking.";

        /// <summary>The booking was cancelled by the staff.</summary>
        public const string BookingCancelled = "Booking cancelled successfully.";

        /// <summary>The booking is already cancelled.</summary>
        public const string BookingAlreadyCancelled = "This booking is already cancelled.";

        /// <summary>A paid ticket was booked for an event whose organisation has no payment key in its payment settings.</summary>
        public const string PaidTicketNotPayable = "Online payment is not set up for this event, so paid tickets cannot be booked.";

        /// <summary>The setting EventPortal:RequireVerifiedEmail is on and the e-mail address is not verified.</summary>
        public const string EmailNotVerified = "Please verify your email address before booking.";

        /// <summary>A client address made too many calls to an anonymous or credential endpoint in one minute (security review M2).</summary>
        public const string TooManyRequests = "Too many requests. Try again in a minute.";

        /// <summary>No payment provider is set up (decision EV6).</summary>
        public const string PaymentNotAvailable = "Online payment is not available yet. The booking stays pending payment.";

        /// <summary>The booking is not pending payment.</summary>
        public const string BookingNeedsNoPayment = "This booking does not wait for payment.";

        /// <summary>The provider reported the payment as paid and the booking is Confirmed.</summary>
        public const string PaymentConfirmed = "Payment received. Your booking is confirmed.";

        /// <summary>The provider reported that the payment was not completed.</summary>
        public const string PaymentFailed = "Payment was not completed. The booking still waits for payment.";

        /// <summary>The payment was already closed as failed; the participant starts a new one.</summary>
        public const string PaymentClosed = "This payment is already closed. Start a new payment from the booking.";

        /// <summary>The amount the provider reported is not the amount of the booking.</summary>
        public const string PaymentAmountMismatch = "The amount paid does not match the booking. The booking still waits for payment.";

        /// <summary>The payment was received, but the booking was Cancelled or its event is Completed, so it is not confirmed.</summary>
        public const string PaymentBookingClosed = "Payment received, but this booking is no longer open. Please contact the organizer.";

        /// <summary>The booking is paid with a card; the organisation takes no card payments online (no active payment key or cards not enabled).</summary>
        public const string PaymentCardNotAccepted = "This organization does not accept card payments online. The booking stays pending payment.";

        /// <summary>The payment provider declined the card.</summary>
        public const string CardDeclined = "The card was declined. Check the card details or use another card.";

        /// <summary>The payment provider cannot be reached or answered an error.</summary>
        public const string PaymentProviderUnavailable = "The payment provider is not available. Please try again later.";

        /// <summary>Validation: the first name on the card is missing.</summary>
        public const string CardHolderFirstNameRequired = "First name on the card is required.";

        /// <summary>Validation: the last name on the card is missing.</summary>
        public const string CardHolderLastNameRequired = "Last name on the card is required.";

        /// <summary>Validation: a name on the card is too long or holds a character that is not a letter, a space, an apostrophe or a hyphen.</summary>
        public const string CardHolderNameInvalid = "Name on the card must be at most 32 letters.";

        /// <summary>Validation: the card type is not Amex, Discover, MasterCard or Visa.</summary>
        public const string CardTypeInvalid = "Select a valid card type.";

        /// <summary>Validation: the card number is missing, not digits, of the wrong length or fails the check digit.</summary>
        public const string CardNumberInvalid = "Enter a valid card number.";

        /// <summary>Validation: the card number does not start like the card type.</summary>
        public const string CardNumberTypeMismatch = "The card number does not match the card type.";

        /// <summary>Validation: the expiry month or year is missing or out of range.</summary>
        public const string CardExpiryInvalid = "Enter a valid expiry date.";

        /// <summary>Validation: the card expired before this month.</summary>
        public const string CardExpired = "The card has expired.";

        /// <summary>Validation: the security code is not 3 or 4 digits.</summary>
        public const string CardCvvInvalid = "Security code must be 3 or 4 digits.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string ParticipantEmailRequired = "Email is required.";

        /// <summary>Validation: e-mail not valid or too long.</summary>
        public const string ParticipantEmailInvalid = "Email must be a valid email address of at most 255 characters.";

        /// <summary>Validation: password too short.</summary>
        public const string ParticipantPasswordTooShort = "Password must be at least 8 characters.";

        /// <summary>Validation: password does not follow the pattern.</summary>
        public const string ParticipantPasswordWeak = "Password must contain an upper-case letter, a lower-case letter, a digit and a special character.";

        /// <summary>Validation: the confirmation differs from the password.</summary>
        public const string ParticipantPasswordsDoNotMatch = "Password and confirm password do not match.";

        /// <summary>Validation: first name missing.</summary>
        public const string ParticipantFirstNameRequired = "First name is required.";

        /// <summary>Validation: first name too long.</summary>
        public const string ParticipantFirstNameTooLong = "First name must be at most 50 characters.";

        /// <summary>Validation: middle name too long.</summary>
        public const string ParticipantMiddleNameTooLong = "Middle name must be at most 50 characters.";

        /// <summary>Validation: last name missing.</summary>
        public const string ParticipantLastNameRequired = "Last name is required.";

        /// <summary>Validation: last name too long.</summary>
        public const string ParticipantLastNameTooLong = "Last name must be at most 50 characters.";

        /// <summary>Validation: date of birth not a past date.</summary>
        public const string ParticipantDateOfBirthInvalid = "Date of birth must be a date in the past.";

        /// <summary>Validation: gender out of range.</summary>
        public const string ParticipantGenderInvalid = "Gender must be male, female or other.";

        /// <summary>Validation: phone missing.</summary>
        public const string ParticipantPhoneRequired = "Phone number is required.";

        /// <summary>Validation: phone too long.</summary>
        public const string ParticipantPhoneTooLong = "Phone number must be at most 20 characters.";

        /// <summary>Validation: first address line missing.</summary>
        public const string ParticipantAddressRequired = "Address line 1 is required.";

        /// <summary>Validation: an address line too long.</summary>
        public const string ParticipantAddressTooLong = "An address line must be at most 100 characters.";

        /// <summary>Validation: city missing.</summary>
        public const string ParticipantCityRequired = "City is required.";

        /// <summary>Validation: city too long.</summary>
        public const string ParticipantCityTooLong = "City must be at most 50 characters.";

        /// <summary>Validation: zip code missing.</summary>
        public const string ParticipantZipCodeRequired = "Zip code is required.";

        /// <summary>Validation: zip code too long.</summary>
        public const string ParticipantZipCodeTooLong = "Zip code must be at most 10 characters.";

        /// <summary>Validation: a country or state identifier below 1.</summary>
        public const string ParticipantPlaceInvalid = "The selected country or state is not valid.";

        /// <summary>Validation: the verification code is not six digits.</summary>
        public const string VerificationCodeInvalid = "Verification code must be six digits.";

        /// <summary>Validation: no ticket line or too many.</summary>
        public const string BookingItemsInvalid = "A booking must have 1 to 50 ticket lines.";

        /// <summary>Validation: a ticket line names a ticket twice or none.</summary>
        public const string BookingTicketInvalid = "Each ticket line must name a different ticket.";

        /// <summary>Validation: a quantity out of range.</summary>
        public const string BookingQuantityInvalid = "Quantity must be between 1 and 100.";

        /// <summary>Validation: no attendee or too many.</summary>
        public const string BookingAttendeesInvalid = "A booking must have 1 to 100 attendees.";

        /// <summary>Validation: attendee first name missing or too long.</summary>
        public const string AttendeeFirstNameInvalid = "Attendee first name is required and must be at most 50 characters.";

        /// <summary>Validation: attendee last name missing or too long.</summary>
        public const string AttendeeLastNameInvalid = "Attendee last name is required and must be at most 50 characters.";

        /// <summary>Validation: an attendee first or last name holds a character that is not a letter, space, apostrophe, hyphen or period.</summary>
        public const string AttendeeNameInvalid = "Attendee first name and last name can only contain letters, spaces, apostrophes, hyphens and periods.";

        /// <summary>Validation: a participant first, middle or last name holds a character that is not a letter, space, apostrophe, hyphen or period.</summary>
        public const string ParticipantNameInvalid = "First name, middle name and last name can only contain letters, spaces, apostrophes, hyphens and periods.";

        /// <summary>Validation: attendee e-mail not valid.</summary>
        public const string AttendeeEmailInvalid = "Attendee email must be a valid email address of at most 255 characters.";

        /// <summary>Validation: too many answers or a question below 1.</summary>
        public const string AttendeeAnswersInvalid = "An attendee can answer at most 30 questions, each named once.";

        /// <summary>Validation: an answer too long.</summary>
        public const string AttendeeAnswerTooLong = "An answer must be at most 1000 characters.";

        /// <summary>Validation: an attendee or ticket identifier below 1.</summary>
        public const string AttendeeReferenceInvalid = "Each attendee must name its ticket or attendee.";

        /// <summary>The ticket of a new attendee is not a live ticket of the event (-16).</summary>
        public const string AttendeeTicketInvalid = "The selected ticket is not valid.";

        /// <summary>The ticket quantity, the event participants or the max registrations leave no seat (-17).</summary>
        public const string AttendeeSoldOut = "Not enough tickets are left for this ticket or the event.";

        /// <summary>A participant booking attendee cannot be deleted (-14).</summary>
        public const string AttendeeParticipantBooking = "An attendee of a participant booking cannot be deleted.";

        /// <summary>A checked-in attendee cannot be deleted (-15).</summary>
        public const string AttendeeCheckedInDelete = "A checked-in attendee cannot be deleted.";

        /// <summary>The attendee is already checked in (-15).</summary>
        public const string AttendeeAlreadyCheckedIn = "This attendee is already checked in.";

        /// <summary>The attendee is not checked in (-21).</summary>
        public const string AttendeeNotCheckedIn = "This attendee is not checked in.";

        /// <summary>The attendee was checked in.</summary>
        public const string AttendeeCheckedIn = "Checked in successfully.";

        /// <summary>The check-in code typed or scanned is not the code of an attendee of the event.</summary>
        public const string AttendeeCodeNotFound = "No attendee found for this code.";

        /// <summary>The check-in was undone.</summary>
        public const string AttendeeCheckInUndone = "Check-in undone successfully.";

        /// <summary>The import file was imported.</summary>
        public const string AttendeeImported = "Imported successfully.";

        /// <summary>Validation: the attendee code is missing.</summary>
        public const string AttendeeCodeRequired = "Attendee code is required.";

        /// <summary>Validation: the attendee code is not 1 to 12 letters or digits.</summary>
        public const string AttendeeCodeInvalid = "Attendee code must be 1 to 12 letters or digits.";

        /// <summary>Validation: the ticket filter is not positive.</summary>
        public const string AttendeeTicketFilterInvalid = "Ticket must be a positive number.";

        /// <summary>Validation: no import file was sent.</summary>
        public const string ImportFileRequired = "An Excel file is required.";

        /// <summary>Validation: the import file is over 2 MB.</summary>
        public const string ImportFileTooLarge = "The Excel file must be at most 2 MB.";

        /// <summary>Validation: the import file is not an .xlsx workbook by extension and first bytes.</summary>
        public const string ImportFileInvalidType = "The file must be an Excel workbook (.xlsx).";

        /// <summary>Validation: the declared name of the import file is too long.</summary>
        public const string ImportFileNameTooLong = "The file name must be at most 100 characters.";

        /// <summary>The import file could not be read as a workbook (422).</summary>
        public const string ImportNotWorkbook = "The file is not a valid Excel workbook.";

        /// <summary>The import file has no data rows (422).</summary>
        public const string ImportNoRows = "The file has no rows to import.";

        /// <summary>The import file has more than 500 data rows (422).</summary>
        public const string ImportTooManyRows = "The file can have at most 500 rows.";

        /// <summary>The header row of the import file is not the template header (422).</summary>
        public const string ImportColumnsMismatch = "The columns of the file do not match the template.";

        /// <summary>Rows of the import file are wrong (422, with the row list).</summary>
        public const string ImportRowErrors = "The file has errors. Nothing was imported.";

        /// <summary>Import row: the ticket name is not one of the event tickets.</summary>
        public const string ImportTicketUnknown = "Ticket name is not a ticket of this event.";

        /// <summary>Import row: a name is missing or too long.</summary>
        public const string ImportNameInvalid = "First name and last name are required and must be at most 50 characters each.";

        /// <summary>Import row: the e-mail is not valid.</summary>
        public const string ImportEmailInvalid = "Email must be a valid email address of at most 255 characters.";

        /// <summary>Import row: a required question is not answered.</summary>
        public const string ImportAnswerMissing = "A required answer is missing.";

        /// <summary>Import row: an answer is not valid for its question.</summary>
        public const string ImportAnswerInvalid = "An answer is not one of the allowed values or not a date like 2026-12-31.";

        /// <summary>Import row: an answer is too long.</summary>
        public const string ImportAnswerTooLong = "An answer must be at most 1000 characters.";

        /// <summary>Validation: the template title is missing or too long.</summary>
        public const string BadgeTitleRequired = "Template title is required and must be at most 100 characters.";

        /// <summary>Validation: the badge text is missing or too long.</summary>
        public const string BadgeBodyRequired = "Badge text is required and must be at most 500 characters.";

        /// <summary>Validation: the text colour is not #rrggbb.</summary>
        public const string BadgeColorInvalid = "Text color must be a color like #1a2b3c.";

        /// <summary>Validation: the font size is out of range.</summary>
        public const string BadgeFontSizeInvalid = "Font size must be between 12 and 48.";

        /// <summary>Validation: the alignment is not 1, 2 or 3.</summary>
        public const string BadgeAlignmentInvalid = "Alignment must be left, center or right.";

        /// <summary>Validation: the background image is not a PNG or JPEG image.</summary>
        public const string BadgeImageInvalidType = "The background image must be a PNG or JPEG image.";

        /// <summary>Validation: the background image is over 1 MB.</summary>
        public const string BadgeImageTooLarge = "The background image must be at most 1 MB.";

        /// <summary>The title is used by a template of the event or a system template (-23).</summary>
        public const string BadgeTitleExists = "A badge template with this title already exists for this event.";

        /// <summary>A system template cannot be deleted (-24).</summary>
        public const string BadgeSystemTemplate = "A system badge template cannot be deleted.";

        /// <summary>Validation: the print has no key or more than 200.</summary>
        public const string BadgeKeysInvalid = "Select between 1 and 200 people to print.";

        /// <summary>Validation: a key is not A or S and digits.</summary>
        public const string BadgeKeyInvalid = "Each badge key must be a letter a or s followed by a number.";

        /// <summary>Validation: a key is listed twice.</summary>
        public const string BadgeKeyDuplicate = "A person is selected more than once.";

        /// <summary>Validation: the template identifier is below 1.</summary>
        public const string BadgeTemplateIdInvalid = "Template is required.";

        /// <summary>Validation: the role filter is outside 0 to 2.</summary>
        public const string BadgeRoleInvalid = "Role must be 0, 1 or 2.";

        /// <summary>Validation: the category of a budget or a contact is missing.</summary>
        public const string OperationsCategoryRequired = "Category is required.";

        /// <summary>The category is not a row of the parish's node (-2), or a task category identifier below 1.</summary>
        public const string OperationsCategoryInvalid = "The selected category is not valid.";

        /// <summary>Validation: the notes of a budget or a contact are too long.</summary>
        public const string OperationsNotesTooLong = "Notes must be at most 500 characters.";

        /// <summary>The Budget module of the event is switched off (-9).</summary>
        public const string BudgetsDisabled = "The budget module is switched off for this event.";

        /// <summary>Validation: the budget name is missing or too long.</summary>
        public const string BudgetNameRequired = "Budget name is required and must be at most 100 characters.";

        /// <summary>Another budget of the event has this name (-1).</summary>
        public const string BudgetNameExists = "A budget with this name already exists for this event.";

        /// <summary>Validation: the estimated cost is out of range or has more than two decimals.</summary>
        public const string BudgetEstimatedInvalid = "Estimated cost must be between 0 and 99,999,999.99.";

        /// <summary>Validation: the fund allotted is out of range or has more than two decimals.</summary>
        public const string BudgetAllottedInvalid = "Fund allotted must be between 0 and 99,999,999.99.";

        /// <summary>Validation: the fund allotted is more than the estimated cost of the budget.</summary>
        public const string BudgetAllottedOverEstimate = "Fund allotted cannot be more than the estimated cost.";

        /// <summary>The fund allotted would be below the expenses of the budget (-25).</summary>
        public const string BudgetAllottedBelowExpenses = "The fund allotted cannot be less than the expenses of this budget.";

        /// <summary>Validation: the delete list has no id, more than 100, an id below 1 or an id twice.</summary>
        public const string BudgetIdsInvalid = "Select between 1 and 100 budgets, each once.";

        /// <summary>Validation: the budget of the expense list or of a new expense is below 1.</summary>
        public const string ExpenseBudgetRequired = "Budget is required.";

        /// <summary>Validation: the "Payment For" text is missing or too long.</summary>
        public const string ExpenseNameRequired = "Payment for is required and must be at most 150 characters.";

        /// <summary>Validation: the expense amount is out of range or has more than two decimals.</summary>
        public const string ExpenseAmountInvalid = "Amount must be between 0.01 and 99,999,999.99.";

        /// <summary>Validation: the expense status is not 1 or 2.</summary>
        public const string ExpenseStatusInvalid = "Payment status must be pending or paid.";

        /// <summary>Validation or -5: a paid expense without a valid date, a pending one with a date, or a date after today in the event's time zone.</summary>
        public const string ExpensePaymentDateInvalid = "Payment date is required for a paid expense and cannot be in the future.";

        /// <summary>The expenses would be more than the fund allotted (-26).</summary>
        public const string ExpenseOverBalance = "This expense is more than the balance of the budget.";

        /// <summary>Validation: no attachment file was sent.</summary>
        public const string ExpenseAttachmentRequired = "An attachment file is required.";

        /// <summary>An attachment can only be added to a Paid expense (the legacy rule).</summary>
        public const string ExpenseAttachmentNeedsPaid = "An attachment can only be added to a paid expense.";

        /// <summary>Validation: the attachment is not a PDF, PNG or JPEG file by its extension and first bytes.</summary>
        public const string ExpenseAttachmentInvalidType = "The attachment must be a PDF, PNG or JPEG file.";

        /// <summary>Validation: the attachment is over 2 MB.</summary>
        public const string ExpenseAttachmentTooLarge = "The attachment must be at most 2 MB.";

        /// <summary>Validation: the declared file name of the attachment is too long.</summary>
        public const string ExpenseAttachmentNameTooLong = "The file name must be at most 100 characters.";

        /// <summary>The Checklist module of the event is switched off (-9).</summary>
        public const string ChecklistDisabled = "The checklist module is switched off for this event.";

        /// <summary>Validation: the task name is missing or too long.</summary>
        public const string TaskTitleRequired = "Task name is required and must be at most 200 characters.";

        /// <summary>Another task of the event has this name (-1).</summary>
        public const string TaskTitleExists = "A task with this name already exists for this event.";

        /// <summary>Validation: the due date is not yyyy-MM-dd.</summary>
        public const string TaskDueDateFormatInvalid = "Due date must be a date like 2026-12-31.";

        /// <summary>The due date is before the event's first day or after its last day, when it is set or changed (-5).</summary>
        public const string TaskDueDateOutOfRange = "The due date must be between the start and end dates of the event.";

        /// <summary>The task status is not 0 Not Started, 1 In Progress or 2 On Hold.</summary>
        public const string TaskStatusInvalid = "Task status must be not started, in progress or on hold.";

        /// <summary>Validation or procedure: the assigned contact is not one of the contacts of the event.</summary>
        public const string TaskContactInvalid = "The selected contact is not a contact of this event.";

        /// <summary>Validation or procedure (-3): the assignee is not a contact of the event or a user of the organization, or both a contact and a user were sent.</summary>
        public const string TaskAssigneeInvalid = "The selected assignee must be one contact of this event or one user of this organization.";

        /// <summary>The event already has 500 tasks (-8).</summary>
        public const string TaskLimit = "An event can have at most 500 tasks.";

        /// <summary>Validation: the order has no id, more than 500, an id below 1 or an id twice.</summary>
        public const string TaskOrderIdsInvalid = "Send each pending task once.";

        /// <summary>The order does not list exactly the pending tasks of the event (-2).</summary>
        public const string TaskOrderMismatch = "The order must list the pending tasks of this event.";

        /// <summary>Validation: the first name is missing or too long.</summary>
        public const string ContactFirstNameRequired = "First name is required and must be at most 50 characters.";

        /// <summary>Validation: the last name is too long.</summary>
        public const string ContactLastNameTooLong = "Last name must be at most 50 characters.";

        /// <summary>Validation: a name holds a character other than letters, spaces, apostrophes, hyphens and dots.</summary>
        public const string ContactNameInvalid = "Names can contain letters, spaces, apostrophes, hyphens and dots only.";

        /// <summary>Validation: the company is missing or too long.</summary>
        public const string ContactCompanyRequired = "Company is required and must be at most 50 characters.";

        /// <summary>Validation: the job title is missing or too long.</summary>
        public const string ContactJobTitleRequired = "Job title is required and must be at most 50 characters.";

        /// <summary>Validation: the e-mail is missing, not valid or too long.</summary>
        public const string ContactEmailInvalid = "Email must be a valid email address of at most 255 characters.";

        /// <summary>Another contact of the parish has this e-mail (-1).</summary>
        public const string ContactEmailExists = "A contact with this email already exists.";

        /// <summary>A contact assigned to a checklist task cannot be deleted (-4).</summary>
        public const string ContactInUse = "This contact is assigned to a checklist task and cannot be deleted. Assign the task to someone else first.";

        /// <summary>A contact sent for an event is not a contact of the organisation (-4), or an id is not valid.</summary>
        public const string ContactPickInvalid = "One or more selected contacts are not valid.";

        /// <summary>More than 50 contacts were sent for an event (-5).</summary>
        public const string ContactPickTooMany = "At most 50 contacts can be selected for an event.";

        /// <summary>Validation: the phone number does not have 10 to 15 digits, holds another character or is too long.</summary>
        public const string ContactPhoneInvalid = "Phone number must have 10 to 15 digits.";

        /// <summary>Validation: the user first name is missing or too long.</summary>
        public const string UserFirstNameRequired = "First name is required and must be at most 50 characters.";

        /// <summary>Validation: the user last name is missing or too long.</summary>
        public const string UserLastNameRequired = "Last name is required and must be at most 50 characters.";

        /// <summary>Validation: a user name holds a character other than letters, spaces, apostrophes, hyphens and dots.</summary>
        public const string UserNameInvalid = "Names can contain letters, spaces, apostrophes, hyphens and dots only.";

        /// <summary>Validation: the user e-mail is missing, not valid or too long.</summary>
        public const string UserEmailInvalid = "Email must be a valid email address of at most 50 characters.";

        /// <summary>Validation: the user phone number does not have 10 to 15 digits, holds another character or is too long.</summary>
        public const string UserPhoneInvalid = "Phone number must have 10 to 15 digits.";

        /// <summary>Validation: the user password is missing.</summary>
        public const string UserPasswordRequired = "Password is required.";

        /// <summary>Validation: the user password is shorter than 8 characters.</summary>
        public const string UserPasswordTooShort = "Password must be at least 8 characters.";

        /// <summary>Validation: the user password is longer than 40 characters.</summary>
        public const string UserPasswordTooLong = "Password must be at most 40 characters.";

        /// <summary>Validation: the user password lacks an upper-case letter, a lower-case letter, a digit or a special character.</summary>
        public const string UserPasswordWeak = "Password must contain an upper-case letter, a lower-case letter, a digit and a special character.";

        /// <summary>The user identifier is below 1 (400).</summary>
        public const string UserIdInvalid = "User is invalid.";

        /// <summary>An active account already has this e-mail (-1); it is not taken over.</summary>
        public const string UserEmailExists = "An account with this email already exists.";

        /// <summary>A deleted account has this e-mail (-2); it is not revived here.</summary>
        public const string UserEmailRemoved = "A removed account uses this email. Contact support to restore it.";

        /// <summary>The caller tries to delete himself (-3).</summary>
        public const string UserCannotDeleteSelf = "You cannot delete your own account.";

        /// <summary>The user is the last Event Manager of the organisation (-4).</summary>
        public const string UserLastManager = "The last event manager of the organization cannot be deleted.";

        /// <summary>The user belongs to another organisation and is read only here (-5).</summary>
        public const string UserOtherOrganization = "This user belongs to another organization and cannot be changed here.";

        /// <summary>A name or the e-mail holds a character that cannot be stored, or the password is empty (-6).</summary>
        public const string UserValueRejected = "A value contains a character that cannot be saved.";

        /// <summary>Validation: the role of the user is missing.</summary>
        public const string UserRoleRequired = "Role is required.";

        /// <summary>The role is not a role of the organisation (-7).</summary>
        public const string UserRoleInvalid = "The selected role is not a role of this organization.";

        /// <summary>The caller tries to change his own role (-8).</summary>
        public const string UserOwnRoleChange = "You cannot change your own role.";

        /// <summary>The user is the last Event Manager, who must keep the role (-4 on an update).</summary>
        public const string UserLastManagerRole = "The last event manager of the organization must keep the event manager role.";

        /// <summary>Validation: the role name is missing or too long.</summary>
        public const string RoleNameRequired = "Role name is required and must be at most 50 characters.";

        /// <summary>Validation: the role name holds a character that is not allowed.</summary>
        public const string RoleNameInvalid = "Role name can contain letters, digits, spaces, apostrophes, hyphens, dots, ampersands and parentheses only.";

        /// <summary>The role identifier is below 1.</summary>
        public const string RoleIdInvalid = "Role is invalid.";

        /// <summary>A role of the organisation already has this name (-1).</summary>
        public const string RoleNameExists = "A role with this name already exists.";

        /// <summary>The built-in role cannot be changed or deleted (-2).</summary>
        public const string RoleBuiltIn = "The event manager role cannot be changed or deleted.";

        /// <summary>Staff still hold the role, so it cannot be deleted (-3).</summary>
        public const string RoleInUse = "This role is assigned to users and cannot be deleted.";

        /// <summary>Validation: the live stream title is missing or too long.</summary>
        public const string LiveStreamTitleRequired = "Title is required and must be at most 100 characters.";

        /// <summary>Validation: the live stream description is too long.</summary>
        public const string LiveStreamDescriptionTooLong = "Description must be at most 500 characters.";

        /// <summary>Validation: the join link is not an absolute https address of at most 500 characters.</summary>
        public const string LiveStreamJoinUrlInvalid = "Join link must be an HTTPS address of at most 500 characters.";

        /// <summary>Validation: the meeting id or the passcode is too long.</summary>
        public const string LiveStreamMeetingTooLong = "Meeting id and passcode must be at most 50 characters.";

        /// <summary>Validation: a start or end date or time is missing or not valid, or the end is not after the start.</summary>
        public const string LiveStreamTimesInvalid = "Start and end are required and the end must be after the start.";

        /// <summary>The live stream is not within the start and end of the event (-5).</summary>
        public const string LiveStreamOutsideEvent = "The live stream must be within the start and end of the event.";

        /// <summary>The event is not an online event (-27).</summary>
        public const string LiveStreamNotOnline = "Live streaming is only available for online events.";

        /// <summary>The event already has 50 live streams (-8).</summary>
        public const string LiveStreamLimit = "An event can have at most 50 live streams.";

        /// <summary>Validation: the survey title is missing or too long.</summary>
        public const string SurveyTitleRequired = "Survey title is required and must be at most 100 characters.";

        /// <summary>Validation: the survey has no question or more than 50.</summary>
        public const string SurveyQuestionsRequired = "Add between 1 and 50 questions.";

        /// <summary>Validation: a question text is missing or too long.</summary>
        public const string SurveyQuestionTextRequired = "Question text is required and must be at most 200 characters.";

        /// <summary>Validation: a question type is not Text, Single Choice or Multiple Choice.</summary>
        public const string SurveyQuestionTypeInvalid = "Question type must be text, single choice or multiple choice.";

        /// <summary>Validation: a choice question does not have 2 to 20 options.</summary>
        public const string SurveyOptionsInvalid = "A choice question needs between 2 and 20 options.";

        /// <summary>Validation: a text question has options.</summary>
        public const string SurveyTextQuestionOptions = "A text question cannot have options.";

        /// <summary>Validation: an option text is missing or too long.</summary>
        public const string SurveyOptionTextRequired = "Option text is required and must be at most 100 characters.";

        /// <summary>Validation: a question has the same option twice (any letter case).</summary>
        public const string SurveyOptionExists = "This option already exists.";

        /// <summary>Validation: the status is not Draft, Published or Closed.</summary>
        public const string SurveyStatusInvalid = "Status must be draft, published or closed.";

        /// <summary>Validation: the audience is not Participants or Staff Evaluation.</summary>
        public const string SurveyAudienceInvalid = "Audience must be participants or staff evaluation.";

        /// <summary>Validation: the survey, the question or the event of the request is not given.</summary>
        public const string SurveyIdRequired = "Survey is required.";

        /// <summary>Validation: the question of the request is not given.</summary>
        public const string SurveyQuestionRequired = "Question is required.";

        /// <summary>Validation: the tab of the survey list is not Event Surveys or Default Surveys.</summary>
        public const string SurveyScopeInvalid = "Tab must be event surveys or default surveys.";

        /// <summary>Validation: no cover image was sent.</summary>
        public const string SurveyImageRequired = "Select an image to upload.";

        /// <summary>Validation: the cover image is not a PNG or JPEG image.</summary>
        public const string SurveyImageInvalidType = "The survey image must be a PNG or JPEG image.";

        /// <summary>Validation: the cover image is larger than 1 MB.</summary>
        public const string SurveyImageTooLarge = "The survey image must be at most 1 MB.";

        /// <summary>Validation: the declared file name is longer than 100 characters.</summary>
        public const string SurveyImageNameTooLong = "The file name must be at most 100 characters.";

        /// <summary>Validation: the share has no attendee, more than 200 or the same attendee twice.</summary>
        public const string SurveyShareAttendeesInvalid = "Select between 1 and 200 attendees, each once.";

        /// <summary>Validation: the share subject is missing or too long.</summary>
        public const string SurveyShareSubjectRequired = "Subject is required and must be at most 150 characters.";

        /// <summary>Validation: the share message is missing or too long.</summary>
        public const string SurveyShareMessageRequired = "Message is required and must be at most 2000 characters.";

        /// <summary>Validation: the answers are not in the form the survey needs (too many, a question or option identifier missing).</summary>
        public const string SurveyAnswersInvalid = "The answers are not valid.";

        /// <summary>Validation: a text answer is longer than 1000 characters.</summary>
        public const string SurveyAnswerTooLong = "An answer must be at most 1000 characters.";

        /// <summary>Another live survey of the parish and audience has this title (-1).</summary>
        public const string SurveyTitleExists = "A survey with this title already exists.";

        /// <summary>The event of the survey is not an event of the parish (-2).</summary>
        public const string SurveyEventInvalid = "The selected event is not valid.";

        /// <summary>The survey has answers, so its questions, event and audience cannot change (-28).</summary>
        public const string SurveyLocked = "This survey already has answers. Only the title, the image and the status can change.";

        /// <summary>The last question of a survey cannot be deleted.</summary>
        public const string SurveyQuestionLast = "A survey must keep at least one question.";

        /// <summary>The parish already has 200 live surveys of the audience (-8).</summary>
        public const string SurveyLimit = "A parish can have at most 200 surveys of this kind.";

        /// <summary>The survey to share is not Published (-30).</summary>
        public const string SurveyShareNotPublished = "Only a published survey can be shared.";

        /// <summary>An attendee of the share is not an attendee of the event (-2).</summary>
        public const string SurveyShareAttendeesNotOfEvent = "The selected attendees must belong to this event.";

        /// <summary>None of the selected attendees has an e-mail address (-3).</summary>
        public const string SurveyShareNoRecipient = "None of the selected attendees has an email address.";

        /// <summary>The survey no longer takes answers: it is Draft or Closed (-30).</summary>
        public const string SurveyNotOpen = "This survey is not open for answers.";

        /// <summary>The respondent already answered the survey for this event (-1).</summary>
        public const string SurveyAlreadyAnswered = "You have already answered this survey.";

        /// <summary>A required question is not answered (-29).</summary>
        public const string SurveyRequiredUnanswered = "Answer every required question.";

        /// <summary>An answer is not one of the options of its question, or a single-choice question has several (-2).</summary>
        public const string SurveyAnswerNotAllowed = "An answer is not one of the allowed options.";

        /// <summary>No Published staff survey exists for the event or the parish (decision P9-10).</summary>
        public const string SurveyNoEvaluationForm = "No evaluation form is published for this organization.";

        /// <summary>The donor name of a donation is empty or longer than 100 (decision P8-4).</summary>
        public const string DonationNameRequired = "Donor name is required and must be at most 100 characters.";

        /// <summary>The amount of a donation is outside 0.01 to 99,999,999.99 or has more than two decimals.</summary>
        public const string DonationAmountInvalid = "Amount must be between 0.01 and 99,999,999.99.";

        /// <summary>No payment type is chosen for a donation.</summary>
        public const string DonationPaymentTypeRequired = "Payment type is required.";

        /// <summary>The payment type is not a Payment Type (node 6) of the parish (-2).</summary>
        public const string DonationPaymentTypeInvalid = "The selected payment type is not valid.";

        /// <summary>The donation date is missing, not a date, or in the future (-5).</summary>
        public const string DonationDateInvalid = "Donation date is required and cannot be in the future.";

        /// <summary>The Donation module of the event is switched off (-9).</summary>
        public const string DonationsDisabled = "The donation module is switched off for this event.";

        /// <summary>The pledge was recorded (the 201 answer of Donate Now); nothing is charged.</summary>
        public const string PledgeRecorded = "Thank you. Your pledge has been recorded.";

        /// <summary>The first name of a pledge is empty, too long or holds characters a name cannot hold.</summary>
        public const string PledgeFirstNameInvalid = "First name is required, at most 50 characters, and can only hold letters, spaces, apostrophes, hyphens and periods.";

        /// <summary>The last name of a pledge is empty, too long or holds characters a name cannot hold.</summary>
        public const string PledgeLastNameInvalid = "Last name is required, at most 50 characters, and can only hold letters, spaces, apostrophes, hyphens and periods.";

        /// <summary>The e-mail address of a pledge is empty, too long or not an address.</summary>
        public const string PledgeEmailInvalid = "Enter a valid email address of at most 255 characters.";

        /// <summary>The pledged amount is outside 1.00 to 99,999,999.99 or has more than two decimals.</summary>
        public const string PledgeAmountInvalid = "Amount must be between 1.00 and 99,999,999.99 with at most two decimals.";

        /// <summary>The message of a pledge is longer than 500 characters or holds angle brackets.</summary>
        public const string PledgeMessageInvalid = "Message must be at most 500 characters and cannot hold angle brackets.";

        /// <summary>The event of a pledge is missing in the request.</summary>
        public const string PledgeEventRequired = "Event is required.";

        /// <summary>The event raises no funds, so it takes no pledge (-11).</summary>
        public const string PledgeNotFundRaising = "This event does not take donations.";

        /// <summary>The same e-mail address pledged to the event within the last hour (-12).</summary>
        public const string PledgeTooSoon = "A pledge from this email address was just recorded. Please try again later.";

        /// <summary>The event already has the most pledges one hour takes (-13).</summary>
        public const string PledgeTooMany = "Too many pledges were made for this event just now. Please try again later.";

        /// <summary>The item identifier of a gift list or gift is missing.</summary>
        public const string InKindItemIdRequired = "Item is required.";

        /// <summary>The item name is empty or longer than 50 (decision P8-6).</summary>
        public const string InKindItemNameRequired = "Item name is required and must be at most 50 characters.";

        /// <summary>The item name is used by another item of the event (-1).</summary>
        public const string InKindItemNameExists = "An item with this name already exists for this event.";

        /// <summary>The required quantity is not a whole number from 0 to 99,999.</summary>
        public const string InKindRequiredQuantityInvalid = "Required quantity must be a whole number between 1 and 99,999.";

        /// <summary>The event already has 200 in-kind items (-8).</summary>
        public const string InKindItemLimit = "An event can have at most 200 in-kind items.";

        /// <summary>The item has donor gifts and cannot be deleted (-4, decision P8-9).</summary>
        public const string InKindItemInUse = "This item has donor gifts and cannot be deleted. Deactivate it instead.";

        /// <summary>The item is inactive and takes no new gift (-28, decision P8-7).</summary>
        public const string InKindItemInactive = "This item is inactive and takes no new gifts.";

        /// <summary>The donor name of a gift is empty or longer than 100 (decision P8-8).</summary>
        public const string InKindGiftDonorRequired = "Donor name is required and must be at most 100 characters.";

        /// <summary>The role of the donor of a gift is longer than 50.</summary>
        public const string InKindGiftRoleTooLong = "Role must be at most 50 characters.";

        /// <summary>The quantity of a gift is not a whole number from 1 to 99,999.</summary>
        public const string InKindGiftQuantityInvalid = "Quantity must be a whole number between 1 and 99,999.";

        /// <summary>The gift date is missing, not a date, or in the future (-5).</summary>
        public const string InKindGiftDateInvalid = "Gift date is required and cannot be in the future.";

        /// <summary>The In-Kind Gifts module of the event is switched off (-9).</summary>
        public const string InKindGiftsDisabled = "The in-kind gifts module is switched off for this event.";

        /// <summary>The start date of the calendar window is missing.</summary>
        public const string CalendarStartDateRequired = "Start date is required.";

        /// <summary>The end date of the calendar window is missing.</summary>
        public const string CalendarEndDateRequired = "End date is required.";

        /// <summary>The end date of the calendar window is before the start date.</summary>
        public const string CalendarEndBeforeStart = "End date cannot be before start date.";

        /// <summary>The calendar window is longer than 62 days.</summary>
        public const string CalendarWindowTooLong = "The calendar window must be at most 62 days.";

        /// <summary>The event type of the calendar filter is not a positive number.</summary>
        public const string CalendarEventTypeInvalid = "Event type is invalid.";

        /// <summary>Only one of the year and the month of the dashboard filter was given.</summary>
        public const string DashboardPeriodIncomplete = "Year and month must be given together.";

        /// <summary>The year of the dashboard filter is outside the supported range.</summary>
        public const string DashboardYearInvalid = "Year must be between 2000 and 2100.";

        /// <summary>The month of the dashboard filter is not 1 to 12.</summary>
        public const string DashboardMonthInvalid = "Month must be between 1 and 12.";
    }

    /// <summary>
    /// Log templates written by the Event service.
    /// </summary>
    public static class EventLogMessages
    {
        /// <summary>Sign-in failed with an exception.</summary>
        public const string SignInFailed = "Error while signing in";

        /// <summary>Sign Out failed with an exception while putting the token on the deny list.</summary>
        public const string SignOutFailed = "Error while signing out";

        /// <summary>A sign-in from the CFR app hub failed with an exception.</summary>
        public const string LaunchSignInFailed = "Error while signing in from a CFR launch";

        /// <summary>A role switch failed with an exception.</summary>
        public const string SwitchRoleFailed = "Error while switching the role of user {UserId}";

        /// <summary>Loading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Error while loading the session of user {UserId}";

        /// <summary>A password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Error while changing the password of user {UserId}";

        /// <summary>The forgot-password flow failed with an exception.</summary>
        public const string ForgotPasswordFailed = "The Event forgot-password request failed.";

        /// <summary>The request came from no site or from a site that is not on the Cors:AllowOrigin list, so no reset link was built.</summary>
        public const string PasswordResetOriginRefused = "The forgot-password request came from no origin or from an origin that is not trusted (Cors:AllowOrigin); no reset link was built.";

        /// <summary>A queued mail was not sent (mail is off or not configured).</summary>
        public const string QueuedMailNotSent = "A queued mail was not sent: mail is off or the send was refused.";

        /// <summary>Development only: the reset link, so the flow can be tried without mail.</summary>
        public const string PasswordResetLinkDevelopment = "Development only: password reset link for user {UserId}: {ResetLink}";

        /// <summary>A queued mail failed with an exception.</summary>
        public const string QueuedMailFailed = "Sending a queued mail failed.";

        /// <summary>A reset was refused (unknown, used or expired token).</summary>
        public const string ResetTokenRefused = "An Event password reset was refused: the token is unknown, used or expired.";

        /// <summary>The reset failed with an exception.</summary>
        public const string ResetPasswordFailed = "The Event password reset failed.";

        /// <summary>The access check failed with an exception.</summary>
        public const string AccessCheckFailed = "Error while checking the access of user {UserId} to feature {FeatureId}";

        /// <summary>An action was refused for lack of rights.</summary>
        public const string AccessDenied = "User {UserId} with role {RoleId} was refused feature {FeatureId} (write {RequiresWrite})";

        /// <summary>Reading a support data list failed with an exception.</summary>
        public const string GetSupportDataFailed = "Error while reading support data list {NodeId} of parish {ParishId} for user {UserId}";

        /// <summary>Reading one support data row failed with an exception.</summary>
        public const string GetSupportDataByIdFailed = "Error while reading support data row {Id} of list {NodeId} in parish {ParishId}";

        /// <summary>Reading the countries failed with an exception.</summary>
        public const string GetCountriesFailed = "Error while reading the countries for user {UserId}";

        /// <summary>Reading the states failed with an exception.</summary>
        public const string GetStatesFailed = "Error while reading the states of country {CountryId} for user {UserId}";

        /// <summary>Adding a support data row failed with an exception.</summary>
        public const string SaveSupportDataFailed = "Error while adding a row to support data list {NodeId} of parish {ParishId} by user {UserId}";

        /// <summary>Updating a support data row failed with an exception.</summary>
        public const string UpdateSupportDataFailed = "Error while updating support data row {Id} of list {NodeId} by user {UserId}";

        /// <summary>Deleting a support data row failed with an exception.</summary>
        public const string DeleteSupportDataFailed = "Error while deleting support data row {Id} of list {NodeId} by user {UserId}";

        /// <summary>Reading the event list failed with an exception.</summary>
        public const string GetEventsFailed = "Error while reading the events of parish {ParishId} for user {UserId}";

        /// <summary>Reading one event failed with an exception.</summary>
        public const string GetEventByIdFailed = "Error while reading event {Id} of parish {ParishId}";

        /// <summary>Reading the coordinators failed with an exception.</summary>
        public const string GetCoordinatorsFailed = "Error while reading the coordinators of parish {ParishId}";

        /// <summary>Reading the event form lists failed with an exception.</summary>
        public const string GetEventOptionsFailed = "Error while reading the event form lists of parish {ParishId}";

        /// <summary>Adding an event failed with an exception.</summary>
        public const string SaveEventFailed = "Error while adding an event to parish {ParishId} by user {UserId}";

        /// <summary>Updating an event failed with an exception.</summary>
        public const string UpdateEventFailed = "Error while updating event {Id} by user {UserId}";

        /// <summary>Setting the status failed with an exception.</summary>
        public const string UpdateEventStatusFailed = "Error while setting the status of event {Id} by user {UserId}";

        /// <summary>Updating the greetings failed with an exception.</summary>
        public const string UpdateGreetingsFailed = "Error while updating the greetings of event {Id} by user {UserId}";

        /// <summary>Deleting an event failed with an exception.</summary>
        public const string DeleteEventFailed = "Error while deleting event {Id} by user {UserId}";

        /// <summary>Archiving an event failed with an exception.</summary>
        public const string ArchiveEventFailed = "Error while archiving event {Id} by user {UserId}";

        /// <summary>Restoring an event failed with an exception.</summary>
        public const string RestoreEventFailed = "Error while restoring event {Id} by user {UserId}";

        /// <summary>Copying an event failed with an exception.</summary>
        public const string CopyEventFailed = "Error while copying event {Id} by user {UserId}";

        /// <summary>Uploading images failed with an exception.</summary>
        public const string UploadEventImagesFailed = "Error while uploading images of event {EventId} by user {UserId}";

        /// <summary>Deleting an image failed with an exception.</summary>
        public const string DeleteEventImageFailed = "Error while deleting image {ImageId} of event {EventId} by user {UserId}";

        /// <summary>Reading an image failed with an exception.</summary>
        public const string GetEventImageFailed = "Error while reading image {ImageId} of event {EventId}";

        /// <summary>Uploading the logo failed with an exception.</summary>
        public const string UploadOrganizerLogoFailed = "Error while uploading the organizer logo of event {EventId} by user {UserId}";

        /// <summary>Reading the logo failed with an exception.</summary>
        public const string GetOrganizerLogoFailed = "Error while reading the organizer logo of event {EventId}";

        /// <summary>A stored row points at a file that is not on disk.</summary>
        public const string EventFileMissing = "The file {FileName} of event {EventId} is missing from the file folder";

        /// <summary>Removing a stored file failed; the row is already gone.</summary>
        public const string EventFileCleanupFailed = "Could not remove the file {FileName}";

        /// <summary>Reading the settings failed with an exception.</summary>
        public const string GetEventSettingFailed = "Error while reading the settings of event {EventId}";

        /// <summary>Updating the settings failed with an exception.</summary>
        public const string UpdateEventSettingFailed = "Error while updating the settings of event {EventId} by user {UserId}";

        /// <summary>Listing the roles of the Role Rights page failed with an exception.</summary>
        public const string GetRoleRightRolesFailed = "Error while listing the roles of the Role Rights page for user {UserId}";

        /// <summary>Reading the page rights of a role failed with an exception.</summary>
        public const string GetRoleRightsFailed = "Error while reading the page rights of role {RoleId}";

        /// <summary>Saving the page rights of a role failed with an exception.</summary>
        public const string UpdateRoleRightsFailed = "Error while saving the page rights of role {RoleId} by user {UserId}";

        /// <summary>Reading the roles of the organization failed with an exception.</summary>
        public const string GetRolesFailed = "Error while reading the roles of the organization for user {UserId}";

        /// <summary>Reading one role failed with an exception.</summary>
        public const string GetRoleByIdFailed = "Error while reading role {Id} for user {UserId}";

        /// <summary>Reading the role options failed with an exception.</summary>
        public const string GetRoleOptionsFailed = "Error while reading the role options for user {UserId}";

        /// <summary>Adding a role failed with an exception.</summary>
        public const string SaveRoleFailed = "Error while adding a role for user {UserId}";

        /// <summary>Renaming a role failed with an exception.</summary>
        public const string UpdateRoleFailed = "Error while renaming role {Id} for user {UserId}";

        /// <summary>Deleting a role failed with an exception.</summary>
        public const string DeleteRoleFailed = "Error while deleting role {Id} for user {UserId}";

        /// <summary>Reading the profile failed with an exception.</summary>
        public const string GetOrganizationProfileFailed = "Error while reading the organization profile of parish {ParishId}";

        /// <summary>Reading the profile lists failed with an exception.</summary>
        public const string GetOrganizationProfileOptionsFailed = "Error while reading the organization profile lists for country {CountryId}";

        /// <summary>Saving the profile failed with an exception.</summary>
        public const string SaveOrganizationProfileFailed = "Error while saving the organization profile of parish {ParishId} by user {UserId}";

        /// <summary>Reading the speakers failed with an exception.</summary>
        public const string GetSpeakersFailed = "Error while reading the speakers of event {EventId} for user {UserId}";

        /// <summary>Reading one speaker failed with an exception.</summary>
        public const string GetSpeakerByIdFailed = "Error while reading speaker {Id} of event {EventId}";

        /// <summary>Reading the existing users of the speaker form failed with an exception.</summary>
        public const string GetExistingUsersFailed = "Error while reading the existing users for the speakers of event {EventId} in parish {ParishId}";

        /// <summary>Adding a speaker failed with an exception.</summary>
        public const string SaveSpeakerFailed = "Error while adding a speaker to event {EventId} by user {UserId}";

        /// <summary>Updating a speaker failed with an exception.</summary>
        public const string UpdateSpeakerFailed = "Error while updating speaker {Id} of event {EventId} by user {UserId}";

        /// <summary>Deleting a speaker failed with an exception.</summary>
        public const string DeleteSpeakerFailed = "Error while deleting speaker {Id} of event {EventId} by user {UserId}";

        /// <summary>Uploading a speaker logo failed with an exception.</summary>
        public const string UploadSpeakerLogoFailed = "Error while uploading the logo of speaker {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading a speaker logo failed with an exception.</summary>
        public const string GetSpeakerLogoFailed = "Error while reading the logo of speaker {Id} of event {EventId}";

        /// <summary>Removing a speaker logo failed with an exception.</summary>
        public const string DeleteSpeakerLogoFailed = "Error while removing the logo of speaker {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading the sponsors failed with an exception.</summary>
        public const string GetSponsorsFailed = "Error while reading the sponsors of event {EventId} for user {UserId}";

        /// <summary>Loading the sponsorship types failed with an exception.</summary>
        public const string GetSponsorshipTypesFailed = "Error while loading the sponsorship types of event {EventId} by user {UserId}";

        /// <summary>Reading one sponsor failed with an exception.</summary>
        public const string GetSponsorByIdFailed = "Error while reading sponsor {Id} of event {EventId}";

        /// <summary>Adding a sponsor failed with an exception.</summary>
        public const string SaveSponsorFailed = "Error while adding a sponsor to event {EventId} by user {UserId}";

        /// <summary>Updating a sponsor failed with an exception.</summary>
        public const string UpdateSponsorFailed = "Error while updating sponsor {Id} of event {EventId} by user {UserId}";

        /// <summary>Deleting a sponsor failed with an exception.</summary>
        public const string DeleteSponsorFailed = "Error while deleting sponsor {Id} of event {EventId} by user {UserId}";

        /// <summary>Uploading a sponsor logo failed with an exception.</summary>
        public const string UploadSponsorLogoFailed = "Error while uploading the logo of sponsor {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading a sponsor logo failed with an exception.</summary>
        public const string GetSponsorLogoFailed = "Error while reading the logo of sponsor {Id} of event {EventId}";

        /// <summary>Removing a sponsor logo failed with an exception.</summary>
        public const string DeleteSponsorLogoFailed = "Error while removing the logo of sponsor {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading the photos failed with an exception.</summary>
        public const string GetPhotosFailed = "Error while reading the photos of event {EventId} for user {UserId}";

        /// <summary>Reading one photo failed with an exception.</summary>
        public const string GetPhotoFailed = "Error while reading photo {Id} of event {EventId}";

        /// <summary>Uploading photos failed with an exception.</summary>
        public const string UploadPhotosFailed = "Error while uploading photos to event {EventId} by user {UserId}";

        /// <summary>Deleting a photo failed with an exception.</summary>
        public const string DeletePhotoFailed = "Error while deleting photo {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading the tickets failed with an exception.</summary>
        public const string GetTicketsFailed = "Error while reading the tickets of event {EventId} for user {UserId}";

        /// <summary>Reading one ticket failed with an exception.</summary>
        public const string GetTicketByIdFailed = "Error while reading ticket {Id} of event {EventId}";

        /// <summary>Reading the ticket types failed with an exception.</summary>
        public const string GetTicketTypesFailed = "Error while reading the ticket types for user {UserId}";

        /// <summary>Adding a ticket failed with an exception.</summary>
        public const string SaveTicketFailed = "Error while adding a ticket to event {EventId} by user {UserId}";

        /// <summary>Updating a ticket failed with an exception.</summary>
        public const string UpdateTicketFailed = "Error while updating ticket {Id} of event {EventId} by user {UserId}";

        /// <summary>Deleting a ticket failed with an exception.</summary>
        public const string DeleteTicketFailed = "Error while deleting ticket {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading the discounts failed with an exception.</summary>
        public const string GetDiscountsFailed = "Error while reading the discounts of event {EventId} for user {UserId}";

        /// <summary>Reading one discount failed with an exception.</summary>
        public const string GetDiscountByIdFailed = "Error while reading discount {Id} of event {EventId}";

        /// <summary>Reading the ticket options of the discount form failed with an exception.</summary>
        public const string GetDiscountTicketsFailed = "Error while reading the tickets of event {EventId} for the discount form";

        /// <summary>The price preview failed with an exception.</summary>
        public const string GetPricePreviewFailed = "Error while computing the price of ticket {TicketId} of event {EventId}";

        /// <summary>Adding a discount failed with an exception.</summary>
        public const string SaveDiscountFailed = "Error while adding a discount to event {EventId} by user {UserId}";

        /// <summary>Updating a discount failed with an exception.</summary>
        public const string UpdateDiscountFailed = "Error while updating discount {Id} of event {EventId} by user {UserId}";

        /// <summary>Deleting a discount failed with an exception.</summary>
        public const string DeleteDiscountFailed = "Error while deleting discount {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading the registration settings failed with an exception.</summary>
        public const string GetRegistrationSettingsFailed = "Error while reading the registration settings of event {EventId}";

        /// <summary>Saving the registration settings failed with an exception.</summary>
        public const string SaveRegistrationSettingsFailed = "Error while saving the registration settings of event {EventId} by user {UserId}";

        /// <summary>Reading the registration form failed with an exception.</summary>
        public const string GetRegistrationFormFailed = "Error while reading the registration form of event {EventId}";

        /// <summary>Saving the registration form failed with an exception.</summary>
        public const string SaveRegistrationFormFailed = "Error while saving the registration form of event {EventId} by user {UserId}";

        /// <summary>Deleting a registration question failed with an exception.</summary>
        public const string DeleteRegistrationQuestionFailed = "Error while deleting question {Id} of event {EventId} by user {UserId}";

        /// <summary>Reading the invitations failed with an exception.</summary>
        public const string GetInvitationsFailed = "Error while reading the invitations of event {EventId} for user {UserId}";

        /// <summary>Building the share links failed with an exception.</summary>
        public const string GetShareLinksFailed = "Error while building the share links of event {EventId}";

        /// <summary>Sending an invitation failed with an exception.</summary>
        public const string SendInvitationFailed = "Error while sending an invitation of event {EventId} by user {UserId}";

        /// <summary>The public address of the event portal is not configured (EventPortal:PublicBaseUrl).</summary>
        public const string EventPortalUrlMissing = "The setting EventPortal:PublicBaseUrl is empty; the links of event {EventId} cannot be built";

        /// <summary>A mail of an invitation was not sent (mail sending is off, not configured, or failed).</summary>
        public const string InvitationMailNotSent = "Invitation {InvitationId} of event {EventId}: {NotSent} of {Total} mails were not sent";

        /// <summary>A public read failed with an exception.</summary>
        public const string PublicEventReadFailed = "Error while reading the public {Part} of event {EventId}";

        /// <summary>A public image is in the database but not in the file folder.</summary>
        public const string PublicFileMissing = "The public file {FileName} of event {EventId} is missing from the file folder";

        /// <summary>The account-exists mail of a sign-up was not sent (the address is not logged).</summary>
        public const string AccountExistsMailNotSent = "The account-exists mail of a sign-up was not sent";

        /// <summary>A participant sign-up failed with an exception.</summary>
        public const string ParticipantSignUpFailed = "Error while signing a participant up";

        /// <summary>Making an image captcha failed with an exception.</summary>
        public const string CaptchaCreateFailed = "Error while creating a captcha";

        /// <summary>A participant sign-in failed with an exception.</summary>
        public const string ParticipantSignInFailed = "Error while signing a participant in";

        /// <summary>A participant account action failed with an exception.</summary>
        public const string ParticipantAccountFailed = "Error while running {Action} for participant {ParticipantId}";

        /// <summary>A verification mail was not sent (mail sending is off, not configured, or failed).</summary>
        public const string VerificationMailNotSent = "The verification code of participant {ParticipantId} was not sent by mail";

        /// <summary>A notification action failed with an exception.</summary>
        public const string ParticipantNotificationFailed = "Error while running {Action} on the notifications of participant {ParticipantId}";

        /// <summary>A booking action failed with an exception.</summary>
        public const string BookingFailed = "Error while running {Action} on booking {BookingId} (event {EventId}) of participant {ParticipantId}";

        /// <summary>A booking mail was not sent.</summary>
        public const string BookingMailNotSent = "The mail of booking {BookingId} was not sent";

        /// <summary>A payment was asked for but no payment provider is set up.</summary>
        public const string PaymentNotConfigured = "Payment of booking {BookingId} asked for, but no payment provider is set up";

        /// <summary>The organisation has no payment key stored (or it cannot be decrypted with the configured key).</summary>
        public const string MattMoneyKeyMissing = "No payment key is stored for organization {OrganizationId}";

        /// <summary>The payment provider answered an HTTP error or could not be reached.</summary>
        public const string MattMoneyCallFailed = "The call to {Path} of the payment provider for organization {OrganizationId} failed (HTTP {StatusCode})";

        /// <summary>The payment provider refused a call (a decline or an invalid request).</summary>
        public const string MattMoneyRefused = "The payment provider refused {Path} for organization {OrganizationId}: code {ProviderCode}, {ProviderMessage}";

        /// <summary>The payment of a booking could not be charged because the payment provider is unavailable.</summary>
        public const string PaymentProviderFailed = "The payment provider failed for payment {PaymentId} of booking {BookingId}";

        /// <summary>The orders list failed with an exception.</summary>
        public const string GetOrdersFailed = "Error while reading the orders of event {EventId} for user {UserId}";

        /// <summary>The attendee list failed with an exception.</summary>
        public const string GetAttendeesFailed = "Error while reading the attendees of event {EventId} for user {UserId}";

        /// <summary>The dashboard read failed with an exception.</summary>
        public const string GetDashboardFailed = "Error while reading the dashboard for user {UserId}";

        /// <summary>Reading the calendar failed with an exception.</summary>
        public const string GetCalendarFailed = "Error while reading the calendar for user {UserId}";

        /// <summary>The attendee detail failed with an exception.</summary>
        public const string GetAttendeeByIdFailed = "Error while reading attendee {Id} of event {EventId}";

        /// <summary>Adding an attendee failed with an exception.</summary>
        public const string SaveAttendeeFailed = "Error while adding an attendee to event {EventId} for user {UserId}";

        /// <summary>Updating an attendee failed with an exception.</summary>
        public const string UpdateAttendeeFailed = "Error while updating attendee {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting an attendee failed with an exception.</summary>
        public const string DeleteAttendeeFailed = "Error while deleting attendee {Id} of event {EventId} for user {UserId}";

        /// <summary>The attendee import failed with an exception.</summary>
        public const string ImportAttendeesFailed = "Error while importing attendees into event {EventId} for user {UserId}";

        /// <summary>The import template failed with an exception.</summary>
        public const string ImportTemplateFailed = "Error while building the attendee import template of event {EventId} for user {UserId}";

        /// <summary>A check-in action failed with an exception.</summary>
        public const string CheckInFailed = "Error while running a check-in on event {EventId} for user {UserId}";

        /// <summary>The badge people list failed with an exception.</summary>
        public const string GetBadgePeopleFailed = "Error while reading the badge people of event {EventId} for user {UserId}";

        /// <summary>The badge template list failed with an exception.</summary>
        public const string GetBadgeTemplatesFailed = "Error while reading the badge templates of event {EventId} for user {UserId}";

        /// <summary>The badge template detail failed with an exception.</summary>
        public const string GetBadgeTemplateByIdFailed = "Error while reading badge template {Id} of event {EventId}";

        /// <summary>Adding a badge template failed with an exception.</summary>
        public const string SaveBadgeTemplateFailed = "Error while adding a badge template to event {EventId} for user {UserId}";

        /// <summary>Deleting a badge template failed with an exception.</summary>
        public const string DeleteBadgeTemplateFailed = "Error while deleting badge template {Id} of event {EventId} for user {UserId}";

        /// <summary>Reading a badge background image failed with an exception.</summary>
        public const string GetBadgeTemplateImageFailed = "Error while reading the background image of badge template {Id} of event {EventId}";

        /// <summary>Printing badges failed with an exception.</summary>
        public const string PrintBadgesFailed = "Error while printing badges of event {EventId} for user {UserId}";

        /// <summary>A badge preview failed with an exception.</summary>
        public const string PreviewBadgeFailed = "Error while previewing badge template {Id} of event {EventId} for user {UserId}";

        /// <summary>The budget list failed with an exception.</summary>
        public const string GetBudgetsFailed = "Error while reading the budgets of event {EventId} for user {UserId}";

        /// <summary>The budget form failed with an exception.</summary>
        public const string GetBudgetByIdFailed = "Error while reading budget {Id} of event {EventId}";

        /// <summary>Adding a budget failed with an exception.</summary>
        public const string SaveBudgetFailed = "Error while adding a budget to event {EventId} for user {UserId}";

        /// <summary>Updating a budget failed with an exception.</summary>
        public const string UpdateBudgetFailed = "Error while updating budget {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting budgets failed with an exception.</summary>
        public const string DeleteBudgetsFailed = "Error while deleting budgets of event {EventId} for user {UserId}";

        /// <summary>The expense list failed with an exception.</summary>
        public const string GetExpensesFailed = "Error while reading the expenses of budget {BudgetId} of event {EventId}";

        /// <summary>The expense detail failed with an exception.</summary>
        public const string GetExpenseByIdFailed = "Error while reading expense {Id} of event {EventId}";

        /// <summary>Adding an expense failed with an exception.</summary>
        public const string SaveExpenseFailed = "Error while adding an expense to budget {BudgetId} of event {EventId} for user {UserId}";

        /// <summary>Updating an expense failed with an exception.</summary>
        public const string UpdateExpenseFailed = "Error while updating expense {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting an expense failed with an exception.</summary>
        public const string DeleteExpenseFailed = "Error while deleting expense {Id} of event {EventId} for user {UserId}";

        /// <summary>Uploading an expense attachment failed with an exception.</summary>
        public const string UploadExpenseAttachmentFailed = "Error while uploading the attachment of expense {Id} of event {EventId} for user {UserId}";

        /// <summary>Removing an expense attachment failed with an exception.</summary>
        public const string DeleteExpenseAttachmentFailed = "Error while removing the attachment of expense {Id} of event {EventId} for user {UserId}";

        /// <summary>Reading an expense attachment failed with an exception.</summary>
        public const string GetExpenseAttachmentFailed = "Error while reading the attachment of expense {Id} of event {EventId}";

        /// <summary>The checklist failed with an exception.</summary>
        public const string GetTasksFailed = "Error while reading the checklist of event {EventId} for user {UserId}";

        /// <summary>The task form failed with an exception.</summary>
        public const string GetTaskByIdFailed = "Error while reading task {Id} of event {EventId}";

        /// <summary>Adding a task failed with an exception.</summary>
        public const string SaveTaskFailed = "Error while adding a task to event {EventId} for user {UserId}";

        /// <summary>Updating a task (the form, the complete or the important toggle) failed with an exception.</summary>
        public const string UpdateTaskFailed = "Error while updating task {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting a task failed with an exception.</summary>
        public const string DeleteTaskFailed = "Error while deleting task {Id} of event {EventId} for user {UserId}";

        /// <summary>Saving the task order failed with an exception.</summary>
        public const string SaveTaskOrderFailed = "Error while saving the task order of event {EventId} for user {UserId}";

        /// <summary>A contact directory list (contacts or parish users) failed with an exception.</summary>
        public const string GetContactsFailed = "Error while reading the contact directory for user {UserId}";

        /// <summary>The contact form failed with an exception.</summary>
        public const string GetContactByIdFailed = "Error while reading contact {Id} for user {UserId}";

        /// <summary>Adding a contact failed with an exception.</summary>
        public const string SaveContactFailed = "Error while adding a contact for user {UserId}";

        /// <summary>Reading the contacts picked for an event failed.</summary>
        public const string GetEventContactListFailed = "Error while reading the contacts of event {EventId} for user {UserId}";

        /// <summary>Saving the contacts picked for an event failed.</summary>
        public const string SaveEventContactsFailed = "Error while saving the contacts of event {EventId} for user {UserId}";

        /// <summary>Updating a contact or a favourite flag failed with an exception.</summary>
        public const string UpdateContactFailed = "Error while updating contact {Id} for user {UserId}";

        /// <summary>Deleting a contact failed with an exception.</summary>
        public const string DeleteContactFailed = "Error while deleting contact {Id} for user {UserId}";

        /// <summary>The participant list failed with an exception.</summary>
        public const string GetParticipantListFailed = "Error while reading the participants of the organization for user {UserId}";

        /// <summary>The user list failed with an exception.</summary>
        public const string GetUsersFailed = "Error while reading the users of the organization for user {UserId}";

        /// <summary>The user form failed with an exception.</summary>
        public const string GetUserByIdFailed = "Error while reading user {Id} for user {UserId}";

        /// <summary>Adding a user failed with an exception.</summary>
        public const string SaveUserFailed = "Error while adding a user for user {UserId}";

        /// <summary>Updating a user failed with an exception.</summary>
        public const string UpdateUserFailed = "Error while updating user {Id} for user {UserId}";

        /// <summary>Setting the password of a user failed with an exception.</summary>
        public const string SetUserPasswordFailed = "Error while setting the password of user {Id} for user {UserId}";

        /// <summary>Deleting a user failed with an exception.</summary>
        public const string DeleteUserFailed = "Error while deleting user {Id} for user {UserId}";

        /// <summary>The live stream list failed with an exception.</summary>
        public const string GetLiveStreamsFailed = "Error while reading the live streams of event {EventId} for user {UserId}";

        /// <summary>The live stream detail failed with an exception.</summary>
        public const string GetLiveStreamByIdFailed = "Error while reading live stream {Id} of event {EventId}";

        /// <summary>Adding a live stream failed with an exception.</summary>
        public const string SaveLiveStreamFailed = "Error while adding a live stream to event {EventId} for user {UserId}";

        /// <summary>Updating a live stream failed with an exception.</summary>
        public const string UpdateLiveStreamFailed = "Error while updating live stream {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting a live stream failed with an exception.</summary>
        public const string DeleteLiveStreamFailed = "Error while deleting live stream {Id} of event {EventId} for user {UserId}";

        /// <summary>The participant join links failed with an exception.</summary>
        public const string GetMyLiveStreamsFailed = "Error while reading the live streams of booking {Id} for participant {UserId}";

        /// <summary>The donation list failed with an exception.</summary>
        public const string GetDonationsFailed = "Error while reading the donations of event {EventId} for user {UserId}";

        /// <summary>Reading one donation failed with an exception.</summary>
        public const string GetDonationByIdFailed = "Error while reading donation {Id} of event {EventId}";

        /// <summary>Adding a donation failed with an exception.</summary>
        public const string SaveDonationFailed = "Error while adding a donation to event {EventId} for user {UserId}";

        /// <summary>Updating a donation failed with an exception.</summary>
        public const string UpdateDonationFailed = "Error while updating donation {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting a donation failed with an exception.</summary>
        public const string DeleteDonationFailed = "Error while deleting donation {Id} of event {EventId} for user {UserId}";

        /// <summary>Reading the pledges of an event failed with an exception.</summary>
        public const string GetPledgesFailed = "Error while reading the pledges of event {EventId} for user {UserId}";

        /// <summary>Deleting a pledge failed with an exception.</summary>
        public const string DeletePledgeFailed = "Error while deleting pledge {Id} of event {EventId} for user {UserId}";

        /// <summary>Recording a pledge from the public event page failed with an exception (no name, e-mail address or message is logged).</summary>
        public const string PledgeFailed = "Error while recording a pledge for event {EventId}";

        /// <summary>The in-kind item list failed with an exception.</summary>
        public const string GetInKindItemsFailed = "Error while reading the in-kind items of event {EventId} for user {UserId}";

        /// <summary>Reading one in-kind item failed with an exception.</summary>
        public const string GetInKindItemByIdFailed = "Error while reading in-kind item {Id} of event {EventId}";

        /// <summary>Adding an in-kind item failed with an exception.</summary>
        public const string SaveInKindItemFailed = "Error while adding an in-kind item to event {EventId} for user {UserId}";

        /// <summary>Updating an in-kind item failed with an exception.</summary>
        public const string UpdateInKindItemFailed = "Error while updating in-kind item {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting an in-kind item failed with an exception.</summary>
        public const string DeleteInKindItemFailed = "Error while deleting in-kind item {Id} of event {EventId} for user {UserId}";

        /// <summary>Activating or deactivating an in-kind item failed with an exception.</summary>
        public const string SetInKindItemActiveFailed = "Error while setting in-kind item {Id} of event {EventId} active or inactive for user {UserId}";

        /// <summary>The donor gift list failed with an exception.</summary>
        public const string GetInKindGiftsFailed = "Error while reading the gifts of in-kind item {ItemId} of event {EventId} for user {UserId}";

        /// <summary>Reading one donor gift failed with an exception.</summary>
        public const string GetInKindGiftByIdFailed = "Error while reading in-kind gift {Id} of event {EventId}";

        /// <summary>Adding a donor gift failed with an exception.</summary>
        public const string SaveInKindGiftFailed = "Error while adding a gift to in-kind item {ItemId} of event {EventId} for user {UserId}";

        /// <summary>Updating a donor gift failed with an exception.</summary>
        public const string UpdateInKindGiftFailed = "Error while updating in-kind gift {Id} of event {EventId} for user {UserId}";

        /// <summary>Deleting a donor gift failed with an exception.</summary>
        public const string DeleteInKindGiftFailed = "Error while deleting in-kind gift {Id} of event {EventId} for user {UserId}";

        /// <summary>The survey list failed with an exception.</summary>
        public const string GetSurveysFailed = "Error while reading the surveys for user {UserId}";

        /// <summary>The survey detail failed with an exception.</summary>
        public const string GetSurveyByIdFailed = "Error while reading survey {Id} for user {UserId}";

        /// <summary>The survey image download failed with an exception.</summary>
        public const string GetSurveyImageFailed = "Error while reading the image of survey {Id} for user {UserId}";

        /// <summary>The survey results failed with an exception.</summary>
        public const string GetSurveyResultsFailed = "Error while reading the results of survey {Id} for user {UserId}";

        /// <summary>The text answers of a survey question failed with an exception.</summary>
        public const string GetSurveyTextAnswersFailed = "Error while reading the text answers of question {QuestionId} of survey {Id}";

        /// <summary>The respondents of a survey failed with an exception.</summary>
        public const string GetSurveyRespondentsFailed = "Error while reading the respondents of survey {Id} for user {UserId}";

        /// <summary>Adding a survey failed with an exception.</summary>
        public const string SaveSurveyFailed = "Error while adding a survey for user {UserId}";

        /// <summary>Uploading a survey image failed with an exception.</summary>
        public const string UploadSurveyImageFailed = "Error while saving the image of survey {Id} for user {UserId}";

        /// <summary>Sharing a survey failed with an exception.</summary>
        public const string ShareSurveyFailed = "Error while sharing survey {Id} with the attendees of event {EventId} for user {UserId}";

        /// <summary>Updating a survey failed with an exception.</summary>
        public const string UpdateSurveyFailed = "Error while updating survey {Id} for user {UserId}";

        /// <summary>Setting the status of a survey failed with an exception.</summary>
        public const string SetSurveyStatusFailed = "Error while setting the status of survey {Id} for user {UserId}";

        /// <summary>Deleting a survey failed with an exception.</summary>
        public const string DeleteSurveyFailed = "Error while deleting survey {Id} for user {UserId}";

        /// <summary>Reading the attendees who have not answered a survey failed with an exception.</summary>
        public const string GetSurveyPendingFailed = "Error while reading the attendees who have not answered survey {Id} for user {UserId}";

        /// <summary>Deleting a survey question failed with an exception.</summary>
        public const string DeleteSurveyQuestionFailed = "Error while deleting question {QuestionId} of survey {Id} for user {UserId}";

        /// <summary>Removing a survey image failed with an exception.</summary>
        public const string DeleteSurveyImageFailed = "Error while removing the image of survey {Id} for user {UserId}";

        /// <summary>The evaluation list failed with an exception.</summary>
        public const string GetEvaluationsFailed = "Error while reading the evaluations for user {UserId}";

        /// <summary>The evaluation results of an event failed with an exception.</summary>
        public const string GetEventEvaluationFailed = "Error while reading the evaluation results of event {EventId} for user {UserId}";

        /// <summary>The evaluation form of an event failed with an exception.</summary>
        public const string GetEvaluationFormFailed = "Error while reading the evaluation form of event {EventId} for user {UserId}";

        /// <summary>Saving an evaluation failed with an exception.</summary>
        public const string SaveEvaluationFailed = "Error while saving the evaluation of event {EventId} for user {UserId}";

        /// <summary>The surveys of a participant's booking failed with an exception.</summary>
        public const string GetMySurveysFailed = "Error while reading the surveys of booking {Id} for participant {UserId}";

        /// <summary>One participant survey failed with an exception.</summary>
        public const string GetMySurveyFailed = "Error while reading survey {SurveyId} of booking {Id} for participant {UserId}";

        /// <summary>The participant survey image failed with an exception.</summary>
        public const string GetMySurveyImageFailed = "Error while reading the image of survey {SurveyId} of booking {Id} for participant {UserId}";

        /// <summary>Saving a participant's survey answers failed with an exception.</summary>
        public const string SaveMySurveyFailed = "Error while saving the answers to survey {SurveyId} of booking {Id} for participant {UserId}";
    }

    /// <summary>
    /// Mail content of the Event service (not a message catalog entry: the HTML of a mail is content). The service fills the placeholders with string.Format and
    /// HTML-encodes every value typed by a user.
    /// </summary>
    public static class EventMailContents
    {
        /// <summary>The body of an invitation: {0} the encoded message (line breaks as &lt;br /&gt;), {1} the encoded link to the event's landing page.</summary>
        public static readonly System.Text.CompositeFormat InvitationBody = System.Text.CompositeFormat.Parse("<p>{0}</p><p>If you are interested, <a href=\"{1}\" target=\"_blank\">click here</a>.</p>");

        /// <summary>The address of the public registration page of an event: {0} the public base address without its last slash, {1} the encrypted token of the event (IPublicLinkProtector).</summary>
        public static readonly System.Text.CompositeFormat RegistrationUrl = System.Text.CompositeFormat.Parse("{0}/registration?e={1}");

        /// <summary>The address of the public landing page an invitation links to: {0} the public base address without its last slash, {1} the encrypted token of the event (IPublicLinkProtector).</summary>
        public static readonly System.Text.CompositeFormat InvitationUrl = System.Text.CompositeFormat.Parse("{0}/sharing?e={1}");

        /// <summary>The Facebook share link: {0} the escaped registration address.</summary>
        public static readonly System.Text.CompositeFormat FacebookShareUrl = System.Text.CompositeFormat.Parse("https://www.facebook.com/sharer/sharer.php?u={0}");

        /// <summary>The Twitter share link: {0} the escaped registration address, {1} the escaped event name.</summary>
        public static readonly System.Text.CompositeFormat TwitterShareUrl = System.Text.CompositeFormat.Parse("https://x.com/intent/post?url={0}&text={1}");

        /// <summary>The subject of the e-mail verification mail.</summary>
        public const string VerificationSubject = "Your Verification Code";

        /// <summary>The body of the e-mail verification mail: {0} the encoded first name, {1} the code, {2} the minutes it stays valid.</summary>
        public static readonly System.Text.CompositeFormat VerificationBody = System.Text.CompositeFormat.Parse("<p>Dear {0},</p><p>Your verification code is <strong>{1}</strong>. It is valid for {2} minutes.</p>");

        /// <summary>The subject of the mail an address gets when someone signs up with it and it already has an account.</summary>
        public const string AccountExistsSubject = "You Already Have An Account";

        /// <summary>The body of the account-exists mail.</summary>
        public const string AccountExistsBody = "<p>Someone used this email address to register for an event, but an account with it already exists. Please sign in with your password. If you did not try to register, you can ignore this message.</p>";

        /// <summary>The subject of the booking mail: {0} the encoded event name.</summary>
        public static readonly System.Text.CompositeFormat BookingSubject = System.Text.CompositeFormat.Parse("Your Booking For {0}");

        /// <summary>The body of the booking mail: {0} the encoded first name, {1} the booking code, {2} the encoded event name, {3} the total, {4} the status text.</summary>
        public static readonly System.Text.CompositeFormat BookingBody = System.Text.CompositeFormat.Parse("<p>Dear {0},</p><p>Your booking <strong>{1}</strong> for {2} is saved. Total: {3}. Status: {4}.</p>");

        /// <summary>The status text of a confirmed booking in the booking mail.</summary>
        public const string BookingStatusConfirmed = "Confirmed";

        /// <summary>The status text of a booking that waits for payment in the booking mail.</summary>
        public const string BookingStatusPending = "Pending Payment";
    }
}
