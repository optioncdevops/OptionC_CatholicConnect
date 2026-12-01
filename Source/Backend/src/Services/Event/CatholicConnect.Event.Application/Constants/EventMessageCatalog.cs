namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// Event-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class EventErrorCodes
    {
    }

    /// <summary>
    /// Event-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// </summary>
    public static class EventMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The CFR launch code was refused or is missing.</summary>
        public const string LaunchFailed = "Sign In From CFR Failed. Open The App From CFR Again.";

        /// <summary>No Event account has the e-mail address CFR proved.</summary>
        public const string LaunchAccountNotFound = "No Event Account Matches Your CFR Email. Contact Your Administrator.";

        /// <summary>The launch code is empty.</summary>
        public const string LaunchCodeRequired = "Launch Code Is Required.";

        /// <summary>The launch code is longer than the limit.</summary>
        public const string LaunchCodeTooLong = "Launch Code Is Too Long.";

        /// <summary>The account is locked.</summary>
        public const string AccountLocked = "Your Account Is Locked. Contact Your Administrator.";

        /// <summary>The account is disabled.</summary>
        public const string AccountDisabled = "Your Account Is Disabled. Contact Your Administrator.";

        /// <summary>The role asked for is not one the user holds.</summary>
        public const string RoleNotHeld = "You Do Not Hold This Role.";

        /// <summary>The role was changed.</summary>
        public const string RoleChanged = "Role Changed Successfully.";

        /// <summary>The current password given for a change is wrong.</summary>
        public const string CurrentPasswordIncorrect = "The Current Password Is Incorrect.";

        /// <summary>The password was changed.</summary>
        public const string PasswordChanged = "Password Changed Successfully.";

        /// <summary>The neutral answer of the forgot-password form, whatever the e-mail.</summary>
        public const string ForgotPasswordNeutral = "If The Email Belongs To An Account, A Password Reset Link Has Been Sent To It.";

        /// <summary>The reset link is unknown, used or expired.</summary>
        public const string ResetLinkInvalid = "This Password Reset Link Is Invalid Or Has Expired.";

        /// <summary>The password was reset.</summary>
        public const string PasswordResetSuccessful = "Password Reset Successfully.";

        /// <summary>Validation: reset token missing.</summary>
        public const string TokenRequired = "Reset Token Is Required.";

        /// <summary>Validation: reset token too long.</summary>
        public const string TokenTooLong = "Reset Token Is Too Long.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>Validation: e-mail not valid.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: e-mail too long.</summary>
        public const string EmailTooLong = "Email Is Too Long.";

        /// <summary>Validation: password missing.</summary>
        public const string PasswordRequired = "Password Is Required.";

        /// <summary>Validation: password too long.</summary>
        public const string PasswordTooLong = "Password Is Too Long.";

        /// <summary>Validation: current password missing.</summary>
        public const string CurrentPasswordRequired = "Current Password Is Required.";

        /// <summary>Validation: new password too short.</summary>
        public const string NewPasswordTooShort = "New Password Must Be At Least 8 Characters.";

        /// <summary>Validation: new password does not follow the pattern.</summary>
        public const string NewPasswordWeak = "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>Validation: confirmation differs from the new password.</summary>
        public const string PasswordsDoNotMatch = "New Password And Confirm Password Do Not Match.";

        /// <summary>Validation: role missing.</summary>
        public const string RoleRequired = "Role Is Required.";

        /// <summary>Validation: the support data node is not 1 to 9.</summary>
        public const string SupportDataNodeInvalid = "Support Data Type Is Invalid.";

        /// <summary>Validation: the identifier of a support data row is missing.</summary>
        public const string SupportDataIdRequired = "Id Is Required.";

        /// <summary>Validation: the name of a support data row is missing; {0} is the node name from SupportDataNodeName ("Location Is Required.").</summary>
        public static readonly System.Text.CompositeFormat SupportDataNameRequired = System.Text.CompositeFormat.Parse("{0} Is Required.");

        /// <summary>Validation: the name of a support data row is too long; {0} is the node name from SupportDataNodeName.</summary>
        public static readonly System.Text.CompositeFormat SupportDataNameTooLong = System.Text.CompositeFormat.Parse("{0} Must Be At Most 50 Characters.");

        /// <summary>Validation: the name of a support data row holds a character that is not allowed; {0} is the node name from SupportDataNodeName.</summary>
        public static readonly System.Text.CompositeFormat SupportDataNameInvalid = System.Text.CompositeFormat.Parse("{0} Can Only Contain Letters, Spaces, Apostrophes, Hyphens, Ampersands, Periods, Commas, Slashes And Parentheses.");

        /// <summary>Validation: the country filter of the state list is not a positive identifier.</summary>
        public const string CountryIdInvalid = "Country Is Invalid.";

        /// <summary>A support data name already exists in the list of the parish.</summary>
        public const string SupportDataNameExists = "A Record With This Name Already Exists.";

        /// <summary>A support data row that other records refer to cannot be deleted.</summary>
        public const string SupportDataInUse = "This Record Is In Use And Cannot Be Deleted.";

        /// <summary>The status row the event lifecycle depends on cannot be deleted.</summary>
        public const string SupportDataSystemRow = "This Status Is Required By The System And Cannot Be Deleted.";

        /// <summary>Validation: the event name is missing.</summary>
        public const string EventNameRequired = "Event Name Is Required.";

        /// <summary>Validation: the event name is too long.</summary>
        public const string EventNameTooLong = "Event Name Must Be At Most 50 Characters.";

        /// <summary>Validation: the event name holds a markup character.</summary>
        public const string EventNameInvalid = "Event Name Cannot Contain The Characters < Or >.";

        /// <summary>Validation: the description is missing.</summary>
        public const string EventDescriptionRequired = "Description Is Required.";

        /// <summary>Validation: the description is too long.</summary>
        public const string EventDescriptionTooLong = "Description Must Be At Most 500 Characters.";

        /// <summary>Validation: the mode is not 0 or 1.</summary>
        public const string EventModeInvalid = "Mode Of Event Is Invalid.";

        /// <summary>Validation: the number of participants is out of range.</summary>
        public const string EventParticipantsInvalid = "Number Of Participants Must Be Between 1 And 99999.";

        /// <summary>Validation: the tags are too long.</summary>
        public const string EventTagsTooLong = "Tags Must Be At Most 200 Characters.";

        /// <summary>Validation: the start date is not a yyyy-MM-dd date.</summary>
        public const string EventStartDateInvalid = "Start Date Is Not A Valid Date.";

        /// <summary>Validation: the start time is not an HH:mm time.</summary>
        public const string EventStartTimeInvalid = "Start Time Is Not A Valid Time.";

        /// <summary>Validation: the end date is not a yyyy-MM-dd date.</summary>
        public const string EventEndDateInvalid = "End Date Is Not A Valid Date.";

        /// <summary>Validation: the end time is not an HH:mm time.</summary>
        public const string EventEndTimeInvalid = "End Time Is Not A Valid Time.";

        /// <summary>Validation: the end is not after the start.</summary>
        public const string EventEndNotAfterStart = "The End Must Be After The Start.";

        /// <summary>Validation: the time zone is missing.</summary>
        public const string EventTimeZoneRequired = "Time Zone Is Required.";

        /// <summary>Validation: the time zone is too long.</summary>
        public const string EventTimeZoneTooLong = "Time Zone Must Be At Most 50 Characters.";

        /// <summary>Validation: the location is missing.</summary>
        public const string EventLocationRequired = "Location Is Required.";

        /// <summary>Validation: the category is missing.</summary>
        public const string EventCategoryRequired = "Category Is Required.";

        /// <summary>Validation: the event type is not a positive identifier.</summary>
        public const string EventTypeInvalid = "Event Type Is Invalid.";

        /// <summary>Validation: the status is missing.</summary>
        public const string EventStatusRequired = "Status Is Required.";

        /// <summary>Validation: the coordinator is missing.</summary>
        public const string EventCoordinatorRequired = "Coordinator Is Required.";

        /// <summary>Validation: a fund-raising event has no target above 0.</summary>
        public const string EventTargetAmountRequired = "Target Amount Must Be Greater Than 0 For A Fund Raising Event.";

        /// <summary>Validation: a greeting is too long.</summary>
        public const string EventGreetingTooLong = "Greeting Must Be At Most 200 Characters.";

        /// <summary>Validation: the tab is not 0 to 3.</summary>
        public const string EventTabInvalid = "Tab Is Invalid.";

        /// <summary>Validation: no image file was sent.</summary>
        public const string EventImagesRequired = "At Least One Image Is Required.";

        /// <summary>Validation: more than ten image files were sent.</summary>
        public const string EventImagesTooMany = "At Most 10 Images Can Be Uploaded At Once.";

        /// <summary>Validation: an image is larger than 2 MB.</summary>
        public const string EventImageTooLarge = "Each Image Must Be At Most 2 MB.";

        /// <summary>Validation: the logo is larger than 1 MB.</summary>
        public const string EventLogoTooLarge = "The Logo Must Be At Most 1 MB.";

        /// <summary>Validation: a file is not a PNG or JPEG image by extension and content.</summary>
        public const string EventImageInvalidType = "Only PNG, JPEG Or GIF Images Are Allowed.";

        /// <summary>Validation: a file name is too long.</summary>
        public const string EventImageNameTooLong = "The File Name Must Be At Most 100 Characters.";

        /// <summary>Validation: no logo file was sent.</summary>
        public const string EventLogoRequired = "A Logo File Is Required.";

        /// <summary>An event of the parish already has this name.</summary>
        public const string EventNameExists = "An Event With This Name Already Exists.";

        /// <summary>A lookup row is not of the parish or of its list.</summary>
        public const string EventLookupInvalid = "The Selected Location, Category, Event Type Or Status Is Not Valid.";

        /// <summary>The coordinator is not an active user of the parish.</summary>
        public const string EventCoordinatorInvalid = "The Selected Coordinator Is Not Valid.";

        /// <summary>The time zone is unknown, the end is before the start, or the start is in the past.</summary>
        public const string EventDateInvalid = "The Start Must Not Be In The Past And The End Must Not Be Before The Start.";

        /// <summary>The event is Completed and locked.</summary>
        public const string EventCompleted = "This Event Is Completed And Cannot Be Changed.";

        /// <summary>The event has not started, so it cannot be Completed.</summary>
        public const string EventNotStarted = "An Event Cannot Be Completed Before It Has Started.";

        /// <summary>The event has not started, so it cannot be set to Ongoing.</summary>
        public const string EventOngoingNotStarted = "An Event Cannot Be Set To Ongoing Before It Has Started.";

        /// <summary>The event is archived and read only.</summary>
        public const string EventArchived = "This Event Is Archived. Restore It To Change It.";

        /// <summary>The event was archived.</summary>
        public const string EventArchivedSuccessfully = "Archived Successfully.";

        /// <summary>The event was restored.</summary>
        public const string EventRestoredSuccessfully = "Restored Successfully.";

        /// <summary>The event was copied.</summary>
        public const string EventCopied = "Copied Successfully.";

        /// <summary>The event has started, so it can no longer be edited or deleted (the legacy rule: only an upcoming event).</summary>
        public const string EventNotUpcoming = "Only An Upcoming Event Can Be Edited Or Deleted.";

        /// <summary>Something refers to the event, so it cannot be deleted.</summary>
        public const string EventInUse = "This Event Is In Use And Cannot Be Deleted.";

        /// <summary>The event already has ten images.</summary>
        public const string EventImageLimit = "An Event Can Have At Most 10 Images.";

        /// <summary>The settings of a Completed event cannot change (none of the nine switches).</summary>
        public const string EventSettingsLocked = "The Settings Of A Completed Event Cannot Be Changed.";

        /// <summary>Role Rights validation: no role is chosen.</summary>
        public const string RoleRightRoleRequired = "Role Is Required.";

        /// <summary>Role Rights validation: the list of page rights is missing or empty.</summary>
        public const string RoleRightRightsRequired = "At Least One Page Right Is Required.";

        /// <summary>Role Rights validation: a page identifier is not a positive number.</summary>
        public const string RoleRightFeatureInvalid = "Page Is Not Valid.";

        /// <summary>Role Rights validation: an access value is not 0 (None), 1 (Read/Write) or 2 (Read Only).</summary>
        public const string RoleRightAccessInvalid = "Access Must Be None, Read Only Or Read/Write.";

        /// <summary>Role Rights validation: a page appears twice in the list.</summary>
        public const string RoleRightDuplicate = "A Page Appears More Than Once.";

        /// <summary>The role is not one whose rights can be edited.</summary>
        public const string RoleRightRoleNotFound = "Role Not Found.";

        /// <summary>A page of the list does not exist or is a section header.</summary>
        public const string RoleRightPageNotFound = "One Or More Pages Were Not Found.";

        /// <summary>The signed-in user's own role cannot lose access to the Role Rights page.</summary>
        public const string RoleRightOwnAccess = "You Cannot Remove Your Own Access To The Role Rights Page.";

        /// <summary>Validation: the organization name is missing.</summary>
        public const string OrganizationNameRequired = "Organization Name Is Required.";

        /// <summary>Validation: the organization name is too long.</summary>
        public const string OrganizationNameTooLong = "Organization Name Must Be At Most 250 Characters.";

        /// <summary>Validation: an address line is too long.</summary>
        public const string OrganizationAddressTooLong = "Address Lines Must Be At Most 100 Characters.";

        /// <summary>Validation: the city is too long.</summary>
        public const string OrganizationCityTooLong = "City Must Be At Most 50 Characters.";

        /// <summary>Validation: the zip code is too long.</summary>
        public const string OrganizationZipTooLong = "Zip Code Must Be At Most 10 Characters.";

        /// <summary>Validation: the phone is missing.</summary>
        public const string OrganizationPhoneRequired = "Phone Is Required.";

        /// <summary>Validation: the phone is not valid.</summary>
        public const string OrganizationPhoneInvalid = "Phone Number Must Have 10 To 15 Digits.";

        /// <summary>Validation: the web address is not an http or https address.</summary>
        public const string OrganizationWebAddressInvalid = "Web Address Must Be A Valid Http Or Https Address.";

        /// <summary>Validation: a link is too long.</summary>
        public const string OrganizationLinkTooLong = "Web Address, Twitter And Facebook Must Be At Most 255 Characters.";

        /// <summary>Validation: the state is not a positive identifier.</summary>
        public const string OrganizationStateInvalid = "State Is Invalid.";

        /// <summary>Validation: the country is missing.</summary>
        public const string OrganizationCountryRequired = "Country Is Required.";

        /// <summary>The state is not a state of the country.</summary>
        public const string OrganizationStateNotInCountry = "The State Does Not Belong To The Selected Country.";

        /// <summary>The country has states and none was given.</summary>
        public const string OrganizationStateRequired = "State Is Required For This Country.";

        /// <summary>The industry is not an active industry.</summary>
        public const string OrganizationIndustryInvalid = "Industry Is Invalid.";

        /// <summary>The currency is not a three-letter code of an active currency (event and organization profile).</summary>
        public const string CurrencyInvalid = "Currency Is Invalid.";

        /// <summary>The currency of an event with donations, pledges or bookings cannot change.</summary>
        public const string EventCurrencyLocked = "The Currency Cannot Be Changed After The Event Has Donations, Pledges Or Bookings.";

        /// <summary>The business type is not an active business type.</summary>
        public const string OrganizationBusinessTypeInvalid = "Business Type Is Invalid.";

        /// <summary>Validation: the event of a content list is not a positive identifier.</summary>
        public const string EventIdRequired = "Event Is Required.";

        /// <summary>Validation: the existing user chosen as speaker is not a positive identifier.</summary>
        public const string SpeakerUserInvalid = "Existing User Is Invalid.";

        /// <summary>Validation: the first name of a speaker is missing.</summary>
        public const string SpeakerFirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: the first name of a speaker is too long.</summary>
        public const string SpeakerFirstNameTooLong = "First Name Must Be At Most 100 Characters.";

        /// <summary>Validation: the last name of a speaker is missing.</summary>
        public const string SpeakerLastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: the last name of a speaker is too long.</summary>
        public const string SpeakerLastNameTooLong = "Last Name Must Be At Most 100 Characters.";

        /// <summary>Validation: a name of a speaker holds a character that is not allowed.</summary>
        public const string SpeakerNameInvalid = "First Name And Last Name Can Only Contain Letters, Spaces, Apostrophes, Hyphens And Periods.";

        /// <summary>Validation: the e-mail of a speaker is too long.</summary>
        public const string SpeakerEmailTooLong = "Email Must Be At Most 255 Characters.";

        /// <summary>Validation: the job title of a speaker is too long.</summary>
        public const string SpeakerJobTitleTooLong = "Job Title Must Be At Most 250 Characters.";

        /// <summary>Validation: the organization of a speaker is too long.</summary>
        public const string SpeakerOrganizationTooLong = "Organization Must Be At Most 100 Characters.";

        /// <summary>Validation: the profile of a speaker is too long.</summary>
        public const string SpeakerProfileTooLong = "Profile Must Be At Most 500 Characters.";

        /// <summary>A live speaker of the event already has this e-mail or this user.</summary>
        public const string SpeakerExists = "A Speaker With This Email Or User Already Exists For This Event.";

        /// <summary>The user chosen as speaker is not an active user of the parish.</summary>
        public const string SpeakerUserNotValid = "The Selected User Is Not Valid.";

        /// <summary>The Speakers module of the event is switched off.</summary>
        public const string SpeakersDisabled = "The Speakers Module Is Switched Off For This Event.";

        /// <summary>Validation: the sponsor name is missing.</summary>
        public const string SponsorNameRequired = "Sponsor Name Is Required.";

        /// <summary>Validation: the sponsor name is too long.</summary>
        public const string SponsorNameTooLong = "Sponsor Name Must Be At Most 100 Characters.";

        /// <summary>Validation: the sponsor name holds a markup character.</summary>
        public const string SponsorNameInvalid = "Sponsor Name Cannot Contain The Characters < Or >.";

        /// <summary>Validation: no type of sponsorship is chosen, or it is not one of the list of the organisation (-2).</summary>
        public const string SponsorshipTypeInvalid = "Select A Valid Type Of Sponsorship.";

        /// <summary>Validation: the type of donation is not 1 or 2.</summary>
        public const string SponsorDonationTypeInvalid = "Type Of Donation Must Be Amount Or In Kind Gifts.";

        /// <summary>Validation: the amount of an amount sponsor is missing or out of range.</summary>
        public const string SponsorAmountInvalid = "Donation Amount Must Be Greater Than 0 And At Most 9,999,999.99.";

        /// <summary>Validation: the item name of an in-kind sponsor is missing.</summary>
        public const string SponsorItemNameRequired = "Item Name Is Required For In Kind Gifts.";

        /// <summary>Validation: the item name of an in-kind sponsor is too long.</summary>
        public const string SponsorItemNameTooLong = "Item Name Must Be At Most 150 Characters.";

        /// <summary>Validation: the item count of an in-kind sponsor is missing or out of range.</summary>
        public const string SponsorItemCountInvalid = "Item Count Must Be Between 1 And 99,999,999.";

        /// <summary>The Sponsors module of the event is switched off.</summary>
        public const string SponsorsDisabled = "The Sponsors Module Is Switched Off For This Event.";

        /// <summary>Validation: no photo file was sent.</summary>
        public const string PhotosRequired = "At Least One Photo Is Required.";

        /// <summary>Validation: more than ten photo files were sent.</summary>
        public const string PhotosTooMany = "At Most 10 Photos Can Be Uploaded At Once.";

        /// <summary>Validation: a photo is larger than 5 MB.</summary>
        public const string PhotoTooLarge = "Each Photo Must Be At Most 5 MB.";

        /// <summary>Validation: the photos of one upload are larger than 9 MB together.</summary>
        public const string PhotosUploadTooLarge = "The Photos Of One Upload Must Be At Most 9 MB Together.";

        /// <summary>The event already has 200 photos.</summary>
        public const string PhotoLimit = "An Event Can Have At Most 200 Photos.";

        /// <summary>The Photo Gallery module of the event is switched off.</summary>
        public const string PhotoGalleryDisabled = "The Photo Gallery Module Is Switched Off For This Event.";

        /// <summary>Validation: the ticket name is missing.</summary>
        public const string TicketNameRequired = "Ticket Name Is Required.";

        /// <summary>Validation: the ticket name is longer than 50 characters.</summary>
        public const string TicketNameTooLong = "Ticket Name Must Be At Most 50 Characters.";

        /// <summary>Validation: the price of a paid ticket is missing or out of range.</summary>
        public const string TicketPriceInvalid = "Ticket Price Must Be Greater Than 0 And At Most 999,999.99.";

        /// <summary>Validation: the available quantity is out of range.</summary>
        public const string TicketQuantityInvalid = "Available Quantity Must Be Between 0 And 99,999.";

        /// <summary>Validation: the ticket description is too long.</summary>
        public const string TicketDescriptionTooLong = "Ticket Description Must Be At Most 500 Characters.";

        /// <summary>Validation: the sales start date is not a date.</summary>
        public const string TicketSalesStartDateInvalid = "Sales Start Date Is Not A Valid Date.";

        /// <summary>Validation: the sales start time is not a time.</summary>
        public const string TicketSalesStartTimeInvalid = "Sales Start Time Is Not A Valid Time.";

        /// <summary>Validation: the sales end date is not a date.</summary>
        public const string TicketSalesEndDateInvalid = "Sales End Date Is Not A Valid Date.";

        /// <summary>Validation: the sales end time is not a time.</summary>
        public const string TicketSalesEndTimeInvalid = "Sales End Time Is Not A Valid Time.";

        /// <summary>Validation: the sales period does not end after it starts.</summary>
        public const string TicketSalesEndNotAfterStart = "The Sales Period Must End After It Starts.";

        /// <summary>Validation: a tickets-per-order value is out of range.</summary>
        public const string TicketPerOrderInvalid = "Tickets Per Order Must Be Between 1 And 100.";

        /// <summary>Validation: the minimum tickets per order is above the maximum.</summary>
        public const string TicketPerOrderMinAboveMax = "Minimum Tickets Per Order Cannot Be More Than The Maximum.";

        /// <summary>Validation: the maximum tickets per order is above a limited quantity.</summary>
        public const string TicketPerOrderAboveQuantity = "Maximum Tickets Per Order Cannot Be More Than The Available Quantity.";

        /// <summary>The event already has a live ticket of this type (-1).</summary>
        public const string TicketTypeExists = "This Event Already Has A Ticket With This Name.";

        /// <summary>The ticket type is not a ticket type of the parish (-2).</summary>
        public const string TicketTypeInvalid = "The Selected Ticket Type Is Not Valid.";

        /// <summary>The sales period ends in the past or after the event (-5).</summary>
        public const string TicketSalesPeriodInvalid = "The Sales Period Must End In The Future And No Later Than The End Of The Event.";

        /// <summary>The event already has 50 tickets (-8).</summary>
        public const string TicketLimit = "An Event Can Have At Most 50 Tickets.";

        /// <summary>The limited ticket quantities exceed the number of participants (-10).</summary>
        public const string TicketCapacityExceeded = "The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event.";

        /// <summary>The Registration Form module of the event is switched off (tickets and the registration form).</summary>
        public const string RegistrationFormDisabled = "The Registration Form Module Is Switched Off For This Event.";

        /// <summary>The questions of the registration form are locked because the event has attendees (-15).</summary>
        public const string RegistrationQuestionsLocked = "The Questions Cannot Be Changed After Registrations Have Started.";

        /// <summary>Validation: no ticket was chosen (discount form, price preview).</summary>
        public const string DiscountTicketRequired = "Ticket Is Required.";

        /// <summary>Validation: the discount code is empty.</summary>
        public const string DiscountCodeRequired = "Discount Code Is Required.";

        /// <summary>Validation: the discount code is too long.</summary>
        public const string DiscountCodeTooLong = "Discount Code Must Be At Most 30 Characters.";

        /// <summary>Validation: the discount code holds other characters.</summary>
        public const string DiscountCodeInvalid = "Discount Code Can Only Contain Letters, Digits, Hyphens And Underscores.";

        /// <summary>Validation: the offer type is not one of the three.</summary>
        public const string DiscountOfferTypeInvalid = "Offer Type Must Be Buy X Get Y Free, Reduction Or Percentage.";

        /// <summary>Validation: the buy or get quantity of an offer 1 discount is missing or out of range.</summary>
        public const string DiscountBuyGetInvalid = "Quantity To Buy And Quantity To Get Must Be Between 1 And 99.";

        /// <summary>Validation: the reduction is missing or out of range.</summary>
        public const string DiscountAmountInvalid = "Discount Value Must Be Greater Than 0 And At Most 999,999.99.";

        /// <summary>Validation: the percentage is missing or out of range.</summary>
        public const string DiscountPercentInvalid = "Discount Percentage Must Be Greater Than 0 And At Most 100.";

        /// <summary>Validation: the tickets the discount applies to are not one of the three.</summary>
        public const string DiscountAppliesToInvalid = "Applies To Must Be All Tickets, Specific Tickets Or A Ticket Range.";

        /// <summary>Validation: the specific ticket numbers are not a comma separated list.</summary>
        public const string DiscountNumbersInvalid = "Ticket Numbers Must Be Numbers Above 0 Separated By Commas, Like 1,2,5.";

        /// <summary>Validation: the ticket range is not two numbers in order.</summary>
        public const string DiscountRangeInvalid = "Ticket Range Must Be Two Numbers Above 0 Like 1-10, The First Not Above The Second.";

        /// <summary>Validation: the ticket numbers text is too long.</summary>
        public const string DiscountNumbersTooLong = "Ticket Numbers Must Be At Most 30 Characters.";

        /// <summary>Validation: the first valid day is not a date.</summary>
        public const string DiscountValidFromInvalid = "Valid From Is Not A Valid Date.";

        /// <summary>Validation: the last valid day is not a date.</summary>
        public const string DiscountValidToInvalid = "Valid To Is Not A Valid Date.";

        /// <summary>Validation: the last valid day is before the first.</summary>
        public const string DiscountValidToBeforeFrom = "Valid To Cannot Be Before Valid From.";

        /// <summary>Validation: the usage limit is out of range.</summary>
        public const string DiscountUsageLimitInvalid = "Usage Limit Must Be Between 1 And 99,999.";

        /// <summary>A discount of the event already has this code (-1).</summary>
        public const string DiscountCodeExists = "A Discount With This Code Already Exists For This Event.";

        /// <summary>The ticket is not a live ticket of the event (-2).</summary>
        public const string DiscountTicketInvalid = "The Selected Ticket Is Not Valid.";

        /// <summary>A ticket number already has another discount (-11; legacy -9999).</summary>
        public const string DiscountOverlap = "Some Of These Tickets Already Have Another Discount.";

        /// <summary>The ticket is free or the reduction is not below its price (-12; legacy "@Price").</summary>
        public const string DiscountNotBelowPrice = "The Discount Must Be Less Than The Ticket Price.";

        /// <summary>A ticket number is above the ticket quantity (-13; legacy "@Count").</summary>
        public const string DiscountNumbersAboveQuantity = "The Ticket Numbers Cannot Exceed The Ticket Quantity.";

        /// <summary>The Discounts module of the event is switched off.</summary>
        public const string DiscountsDisabled = "The Discounts Module Is Switched Off For This Event.";

        /// <summary>Validation: the quantity of the price preview is out of range.</summary>
        public const string PreviewQuantityInvalid = "Quantity Must Be Between 1 And 100.";

        /// <summary>The quantity of the price preview is outside the tickets per order of the ticket (-14).</summary>
        public const string PreviewQuantityOutsideOrder = "The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.";

        /// <summary>Validation: the registration start date is missing or not a date.</summary>
        public const string RegistrationStartDateInvalid = "Registration Start Date Is Not A Valid Date.";

        /// <summary>Validation: the registration end date is missing or not a date.</summary>
        public const string RegistrationEndDateInvalid = "Registration End Date Is Not A Valid Date.";

        /// <summary>Validation: the registration end date is before the start date.</summary>
        public const string RegistrationEndBeforeStart = "Registration End Date Cannot Be Before The Start Date.";

        /// <summary>Validation: the most registrations is out of range.</summary>
        public const string RegistrationMaxInvalid = "Max Registration Count Must Be Between 0 And 99,999.";

        /// <summary>The registration period ends after the event (-5).</summary>
        public const string RegistrationPeriodInvalid = "The Registration Period Must End No Later Than The End Date Of The Event.";

        /// <summary>Validation: the form title is too long.</summary>
        public const string FormTitleTooLong = "Form Title Must Be At Most 100 Characters.";

        /// <summary>Validation: the form description is too long.</summary>
        public const string FormDescriptionTooLong = "Form Description Must Be At Most 150 Characters.";

        /// <summary>Validation: the form has more than 30 questions.</summary>
        public const string QuestionsTooMany = "A Registration Form Can Have At Most 30 Questions.";

        /// <summary>Validation: a question has no field name.</summary>
        public const string QuestionLabelRequired = "Field Name Is Required.";

        /// <summary>Validation: a field name is too long.</summary>
        public const string QuestionLabelTooLong = "Field Name Must Be At Most 100 Characters.";

        /// <summary>Validation: two questions have the same field name.</summary>
        public const string QuestionLabelDuplicate = "Each Field Name Can Be Used Only Once In The Form.";

        /// <summary>Validation: the input type is not one of the four.</summary>
        public const string QuestionInputTypeInvalid = "Input Type Must Be Text, Radio Button, Dropdown, Date, Email, Phone Or Number.";

        /// <summary>A question repeats a field every attendee already fills in.</summary>
        public const string QuestionLabelBuiltIn = "First Name, Last Name And Email Are Asked Automatically. Add Only Extra Questions.";

        /// <summary>Validation: a radio button or dropdown has no input values.</summary>
        public const string QuestionOptionsRequired = "Input Values Are Required For A Radio Button Or Dropdown.";

        /// <summary>Validation: the input values are not 2 to 20 values of at most 50 characters.</summary>
        public const string QuestionOptionsInvalid = "Input Values Must Be 2 To 20 Comma Separated Values Of At Most 50 Characters Each.";

        /// <summary>Validation: a radio button or dropdown lists the same input value more than once (any letter case).</summary>
        public const string QuestionOptionsDuplicate = "Each Input Value Can Be Used Only Once In A Question.";

        /// <summary>Validation: a question identifier is negative.</summary>
        public const string QuestionIdInvalid = "Question Id Cannot Be Negative.";

        /// <summary>A question sent with an id is not a question of the event (-2).</summary>
        public const string QuestionNotOfEvent = "A Question Of The Form Does Not Belong To This Event.";

        /// <summary>Validation: the invitation subject is empty.</summary>
        public const string InvitationSubjectRequired = "Subject Is Required.";

        /// <summary>Validation: the invitation subject is too long.</summary>
        public const string InvitationSubjectTooLong = "Subject Must Be At Most 150 Characters.";

        /// <summary>Validation: the invitation message is too long.</summary>
        public const string InvitationMessageTooLong = "Message Must Be At Most 2000 Characters.";

        /// <summary>Validation: no recipient.</summary>
        public const string InvitationRecipientsRequired = "At Least One Recipient Is Required.";

        /// <summary>Validation: more than 50 recipients.</summary>
        public const string InvitationRecipientsTooMany = "At Most 50 Recipients Can Be Invited At Once.";

        /// <summary>Validation: a recipient is not an e-mail address.</summary>
        public const string InvitationRecipientInvalid = "Every Recipient Must Be A Valid Email Address Of At Most 255 Characters.";

        /// <summary>Validation: a recipient is listed twice.</summary>
        public const string InvitationRecipientDuplicate = "A Recipient Is Listed More Than Once.";

        /// <summary>A recipient is already invited to the event (-1).</summary>
        public const string InvitationRecipientExists = "Some Recipients Have Already Been Invited To This Event.";

        /// <summary>Every mail of the invitation was sent (legacy "Sent Successfully.").</summary>
        public const string InvitationSent = "Sent Successfully.";

        /// <summary>The invitation is saved but no mail was sent (mail sending is off or failed).</summary>
        public const string InvitationNotSent = "The Invitation Is Saved But The Mails Were Not Sent.";

        /// <summary>The invitation is saved but some mails were not sent.</summary>
        public const string InvitationPartlySent = "The Invitation Is Saved But Some Mails Were Not Sent.";

        /// <summary>Start-up fault: JWTSetting:Audience is empty, so participant tokens could not be told apart from staff tokens (decision P5-1).</summary>
        public const string JwtAudienceMissing = "The JWTSetting:Audience Setting Is Required By The Event API.";

        /// <summary>A sign-up was received: the same answer for a new e-mail address and for one that already has an account (security review M3), so the form cannot be used to find out who has an account; the participant signs in next.</summary>
        public const string ParticipantSignUpReceived = "Registration Received. Please Sign In To Continue.";

        /// <summary>The participant account is disabled.</summary>
        public const string ParticipantDisabled = "Your Account Is Disabled.";

        /// <summary>A verification code was sent.</summary>
        public const string VerificationCodeSent = "A Verification Code Is Sent To Your Email Address.";

        /// <summary>A verification code was made but mail sending is off or failed.</summary>
        public const string VerificationCodeNotSent = "The Verification Code Could Not Be Sent. Please Try Again Later.";

        /// <summary>The e-mail address is already verified.</summary>
        public const string EmailAlreadyVerified = "Your Email Address Is Already Verified.";

        /// <summary>The e-mail address was verified.</summary>
        public const string EmailVerified = "Email Address Verified Successfully.";

        /// <summary>No live verification code, or it has expired.</summary>
        public const string VerificationCodeExpired = "The Verification Code Has Expired. Please Request A New One.";

        /// <summary>A wrong verification code.</summary>
        public const string VerificationCodeWrong = "The Verification Code Is Not Correct.";

        /// <summary>Too many wrong verification codes.</summary>
        public const string VerificationTooManyTries = "Too Many Wrong Codes. Please Try Again Later.";

        /// <summary>A free booking was saved: it is confirmed.</summary>
        public const string BookingConfirmed = "Your Booking Is Confirmed.";

        /// <summary>A paid booking was saved: it waits for payment.</summary>
        public const string BookingPendingPayment = "Your Booking Is Saved And Waits For Payment.";

        /// <summary>Registration of the event is off or outside its dates.</summary>
        public const string RegistrationClosed = "Registration For This Event Is Closed.";

        /// <summary>A ticket of the order is not on sale.</summary>
        public const string TicketNotOnSale = "A Selected Ticket Is Not On Sale.";

        /// <summary>Not enough tickets or places are left.</summary>
        public const string TicketsSoldOut = "Not Enough Tickets Are Left For This Order.";

        /// <summary>A required answer of an attendee is missing.</summary>
        public const string AnswerMissing = "Please Answer Every Required Question For Each Attendee.";

        /// <summary>An answer is not valid for its question.</summary>
        public const string AnswerInvalid = "An Answer Is Not Valid For Its Question.";

        /// <summary>The attendees do not match the tickets of the booking.</summary>
        public const string AttendeesMismatch = "Enter One Attendee For Each Ticket Of The Booking.";

        /// <summary>The setting EventPortal:RequireVerifiedEmail is on and the e-mail address is not verified.</summary>
        public const string EmailNotVerified = "Please Verify Your Email Address Before Booking.";

        /// <summary>A client address made too many calls to an anonymous or credential endpoint in one minute (security review M2).</summary>
        public const string TooManyRequests = "Too Many Requests. Try Again In A Minute.";

        /// <summary>No payment provider is set up (decision EV6).</summary>
        public const string PaymentNotAvailable = "Online Payment Is Not Available Yet. The Booking Stays Pending Payment.";

        /// <summary>The booking is not pending payment.</summary>
        public const string BookingNeedsNoPayment = "This Booking Does Not Wait For Payment.";

        /// <summary>The provider reported the payment as paid and the booking is Confirmed.</summary>
        public const string PaymentConfirmed = "Payment Received. Your Booking Is Confirmed.";

        /// <summary>The provider reported that the payment was not completed.</summary>
        public const string PaymentFailed = "Payment Was Not Completed. The Booking Still Waits For Payment.";

        /// <summary>The payment was already closed as failed; the participant starts a new one.</summary>
        public const string PaymentClosed = "This Payment Is Already Closed. Start A New Payment From The Booking.";

        /// <summary>The amount the provider reported is not the amount of the booking.</summary>
        public const string PaymentAmountMismatch = "The Amount Paid Does Not Match The Booking. The Booking Still Waits For Payment.";

        /// <summary>The payment was received, but the booking was Cancelled or its event is Completed, so it is not confirmed.</summary>
        public const string PaymentBookingClosed = "Payment Received, But This Booking Is No Longer Open. Please Contact The Organizer.";

        /// <summary>Validation: the payment is missing or not a number above 0.</summary>
        public const string PaymentIdInvalid = "Payment Is Not Valid.";

        /// <summary>Validation: the provider reference is too long.</summary>
        public const string PaymentReferenceTooLong = "Payment Reference Must Be At Most 100 Characters.";

        /// <summary>Validation: the provider result text is too long.</summary>
        public const string PaymentDetailsTooLong = "Payment Details Must Be At Most 500 Characters.";

        /// <summary>Validation: the amount reported is below 0.</summary>
        public const string PaymentAmountInvalid = "Amount Paid Is Not Valid.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string ParticipantEmailRequired = "Email Is Required.";

        /// <summary>Validation: e-mail not valid or too long.</summary>
        public const string ParticipantEmailInvalid = "Email Must Be A Valid Email Address Of At Most 255 Characters.";

        /// <summary>Validation: password too short.</summary>
        public const string ParticipantPasswordTooShort = "Password Must Be At Least 8 Characters.";

        /// <summary>Validation: password does not follow the pattern.</summary>
        public const string ParticipantPasswordWeak = "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>Validation: the confirmation differs from the password.</summary>
        public const string ParticipantPasswordsDoNotMatch = "Password And Confirm Password Do Not Match.";

        /// <summary>Validation: first name missing.</summary>
        public const string ParticipantFirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: first name too long.</summary>
        public const string ParticipantFirstNameTooLong = "First Name Must Be At Most 50 Characters.";

        /// <summary>Validation: middle name too long.</summary>
        public const string ParticipantMiddleNameTooLong = "Middle Name Must Be At Most 50 Characters.";

        /// <summary>Validation: last name missing.</summary>
        public const string ParticipantLastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: last name too long.</summary>
        public const string ParticipantLastNameTooLong = "Last Name Must Be At Most 50 Characters.";

        /// <summary>Validation: date of birth not a past date.</summary>
        public const string ParticipantDateOfBirthInvalid = "Date Of Birth Must Be A Date In The Past.";

        /// <summary>Validation: gender out of range.</summary>
        public const string ParticipantGenderInvalid = "Gender Must Be Male, Female Or Other.";

        /// <summary>Validation: phone missing.</summary>
        public const string ParticipantPhoneRequired = "Phone Number Is Required.";

        /// <summary>Validation: phone too long.</summary>
        public const string ParticipantPhoneTooLong = "Phone Number Must Be At Most 20 Characters.";

        /// <summary>Validation: first address line missing.</summary>
        public const string ParticipantAddressRequired = "Address Line 1 Is Required.";

        /// <summary>Validation: an address line too long.</summary>
        public const string ParticipantAddressTooLong = "An Address Line Must Be At Most 100 Characters.";

        /// <summary>Validation: city missing.</summary>
        public const string ParticipantCityRequired = "City Is Required.";

        /// <summary>Validation: city too long.</summary>
        public const string ParticipantCityTooLong = "City Must Be At Most 50 Characters.";

        /// <summary>Validation: zip code missing.</summary>
        public const string ParticipantZipCodeRequired = "Zip Code Is Required.";

        /// <summary>Validation: zip code too long.</summary>
        public const string ParticipantZipCodeTooLong = "Zip Code Must Be At Most 10 Characters.";

        /// <summary>Validation: a country or state identifier below 1.</summary>
        public const string ParticipantPlaceInvalid = "The Selected Country Or State Is Not Valid.";

        /// <summary>Validation: the verification code is not six digits.</summary>
        public const string VerificationCodeInvalid = "Verification Code Must Be Six Digits.";

        /// <summary>Validation: no ticket line or too many.</summary>
        public const string BookingItemsInvalid = "A Booking Must Have 1 To 50 Ticket Lines.";

        /// <summary>Validation: a ticket line names a ticket twice or none.</summary>
        public const string BookingTicketInvalid = "Each Ticket Line Must Name A Different Ticket.";

        /// <summary>Validation: a quantity out of range.</summary>
        public const string BookingQuantityInvalid = "Quantity Must Be Between 1 And 100.";

        /// <summary>Validation: no attendee or too many.</summary>
        public const string BookingAttendeesInvalid = "A Booking Must Have 1 To 100 Attendees.";

        /// <summary>Validation: attendee first name missing or too long.</summary>
        public const string AttendeeFirstNameInvalid = "Attendee First Name Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: attendee last name missing or too long.</summary>
        public const string AttendeeLastNameInvalid = "Attendee Last Name Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: an attendee first or last name holds a character that is not a letter, space, apostrophe, hyphen or period.</summary>
        public const string AttendeeNameInvalid = "Attendee First Name And Last Name Can Only Contain Letters, Spaces, Apostrophes, Hyphens And Periods.";

        /// <summary>Validation: a participant first, middle or last name holds a character that is not a letter, space, apostrophe, hyphen or period.</summary>
        public const string ParticipantNameInvalid = "First Name, Middle Name And Last Name Can Only Contain Letters, Spaces, Apostrophes, Hyphens And Periods.";

        /// <summary>Validation: attendee e-mail not valid.</summary>
        public const string AttendeeEmailInvalid = "Attendee Email Must Be A Valid Email Address Of At Most 255 Characters.";

        /// <summary>Validation: too many answers or a question below 1.</summary>
        public const string AttendeeAnswersInvalid = "An Attendee Can Answer At Most 30 Questions, Each Named Once.";

        /// <summary>Validation: an answer too long.</summary>
        public const string AttendeeAnswerTooLong = "An Answer Must Be At Most 1000 Characters.";

        /// <summary>Validation: an attendee or ticket identifier below 1.</summary>
        public const string AttendeeReferenceInvalid = "Each Attendee Must Name Its Ticket Or Attendee.";

        /// <summary>The ticket of a new attendee is not a live ticket of the event (-16).</summary>
        public const string AttendeeTicketInvalid = "The Selected Ticket Is Not Valid.";

        /// <summary>The ticket quantity, the event participants or the max registrations leave no seat (-17).</summary>
        public const string AttendeeSoldOut = "Not Enough Tickets Are Left For This Ticket Or The Event.";

        /// <summary>A participant booking attendee cannot be deleted (-14).</summary>
        public const string AttendeeParticipantBooking = "An Attendee Of A Participant Booking Cannot Be Deleted.";

        /// <summary>A checked-in attendee cannot be deleted (-15).</summary>
        public const string AttendeeCheckedInDelete = "A Checked-In Attendee Cannot Be Deleted.";

        /// <summary>The attendee is already checked in (-15).</summary>
        public const string AttendeeAlreadyCheckedIn = "This Attendee Is Already Checked In.";

        /// <summary>The attendee is not checked in (-21).</summary>
        public const string AttendeeNotCheckedIn = "This Attendee Is Not Checked In.";

        /// <summary>The attendee was checked in.</summary>
        public const string AttendeeCheckedIn = "Checked In Successfully.";

        /// <summary>The check-in code typed or scanned is not the code of an attendee of the event.</summary>
        public const string AttendeeCodeNotFound = "No Attendee Found For This Code.";

        /// <summary>The check-in was undone.</summary>
        public const string AttendeeCheckInUndone = "Check-In Undone Successfully.";

        /// <summary>The import file was imported.</summary>
        public const string AttendeeImported = "Imported Successfully.";

        /// <summary>Validation: the attendee code is missing.</summary>
        public const string AttendeeCodeRequired = "Attendee Code Is Required.";

        /// <summary>Validation: the attendee code is not 1 to 12 letters or digits.</summary>
        public const string AttendeeCodeInvalid = "Attendee Code Must Be 1 To 12 Letters Or Digits.";

        /// <summary>Validation: the ticket filter is not positive.</summary>
        public const string AttendeeTicketFilterInvalid = "Ticket Must Be A Positive Number.";

        /// <summary>Validation: no import file was sent.</summary>
        public const string ImportFileRequired = "An Excel File Is Required.";

        /// <summary>Validation: the import file is over 2 MB.</summary>
        public const string ImportFileTooLarge = "The Excel File Must Be At Most 2 MB.";

        /// <summary>Validation: the import file is not an .xlsx workbook by extension and first bytes.</summary>
        public const string ImportFileInvalidType = "The File Must Be An Excel Workbook (.xlsx).";

        /// <summary>Validation: the declared name of the import file is too long.</summary>
        public const string ImportFileNameTooLong = "The File Name Must Be At Most 100 Characters.";

        /// <summary>The import file could not be read as a workbook (422).</summary>
        public const string ImportNotWorkbook = "The File Is Not A Valid Excel Workbook.";

        /// <summary>The import file has no data rows (422).</summary>
        public const string ImportNoRows = "The File Has No Rows To Import.";

        /// <summary>The import file has more than 500 data rows (422).</summary>
        public const string ImportTooManyRows = "The File Can Have At Most 500 Rows.";

        /// <summary>The header row of the import file is not the template header (422).</summary>
        public const string ImportColumnsMismatch = "The Columns Of The File Do Not Match The Template.";

        /// <summary>Rows of the import file are wrong (422, with the row list).</summary>
        public const string ImportRowErrors = "The File Has Errors. Nothing Was Imported.";

        /// <summary>Import row: the ticket name is not one of the event tickets.</summary>
        public const string ImportTicketUnknown = "Ticket Name Is Not A Ticket Of This Event.";

        /// <summary>Import row: a name is missing or too long.</summary>
        public const string ImportNameInvalid = "First Name And Last Name Are Required And Must Be At Most 50 Characters Each.";

        /// <summary>Import row: the e-mail is not valid.</summary>
        public const string ImportEmailInvalid = "Email Must Be A Valid Email Address Of At Most 255 Characters.";

        /// <summary>Import row: a required question is not answered.</summary>
        public const string ImportAnswerMissing = "A Required Answer Is Missing.";

        /// <summary>Import row: an answer is not valid for its question.</summary>
        public const string ImportAnswerInvalid = "An Answer Is Not One Of The Allowed Values Or Not A Date Like 2026-12-31.";

        /// <summary>Import row: an answer is too long.</summary>
        public const string ImportAnswerTooLong = "An Answer Must Be At Most 1000 Characters.";

        /// <summary>Validation: the template title is missing or too long.</summary>
        public const string BadgeTitleRequired = "Template Title Is Required And Must Be At Most 100 Characters.";

        /// <summary>Validation: the badge text is missing or too long.</summary>
        public const string BadgeBodyRequired = "Badge Text Is Required And Must Be At Most 500 Characters.";

        /// <summary>Validation: the text colour is not #rrggbb.</summary>
        public const string BadgeColorInvalid = "Text Color Must Be A Color Like #1A2B3C.";

        /// <summary>Validation: the font size is out of range.</summary>
        public const string BadgeFontSizeInvalid = "Font Size Must Be Between 12 And 48.";

        /// <summary>Validation: the alignment is not 1, 2 or 3.</summary>
        public const string BadgeAlignmentInvalid = "Alignment Must Be Left, Center Or Right.";

        /// <summary>Validation: the background image is not a PNG or JPEG image.</summary>
        public const string BadgeImageInvalidType = "The Background Image Must Be A PNG Or JPEG Image.";

        /// <summary>Validation: the background image is over 1 MB.</summary>
        public const string BadgeImageTooLarge = "The Background Image Must Be At Most 1 MB.";

        /// <summary>The title is used by a template of the event or a system template (-23).</summary>
        public const string BadgeTitleExists = "A Badge Template With This Title Already Exists For This Event.";

        /// <summary>A system template cannot be deleted (-24).</summary>
        public const string BadgeSystemTemplate = "A System Badge Template Cannot Be Deleted.";

        /// <summary>Validation: the print has no key or more than 200.</summary>
        public const string BadgeKeysInvalid = "Select Between 1 And 200 People To Print.";

        /// <summary>Validation: a key is not A or S and digits.</summary>
        public const string BadgeKeyInvalid = "Each Badge Key Must Be A Letter A Or S Followed By A Number.";

        /// <summary>Validation: a key is listed twice.</summary>
        public const string BadgeKeyDuplicate = "A Person Is Selected More Than Once.";

        /// <summary>Validation: the template identifier is below 1.</summary>
        public const string BadgeTemplateIdInvalid = "Template Is Required.";

        /// <summary>Validation: the role filter is outside 0 to 2.</summary>
        public const string BadgeRoleInvalid = "Role Must Be 0, 1 Or 2.";

        /// <summary>Validation: the category of a budget or a contact is missing.</summary>
        public const string OperationsCategoryRequired = "Category Is Required.";

        /// <summary>The category is not a row of the parish's node (-2), or a task category identifier below 1.</summary>
        public const string OperationsCategoryInvalid = "The Selected Category Is Not Valid.";

        /// <summary>Validation: the notes of a budget or a contact are too long.</summary>
        public const string OperationsNotesTooLong = "Notes Must Be At Most 500 Characters.";

        /// <summary>The Budget module of the event is switched off (-9).</summary>
        public const string BudgetsDisabled = "The Budget Module Is Switched Off For This Event.";

        /// <summary>Validation: the budget name is missing or too long.</summary>
        public const string BudgetNameRequired = "Budget Name Is Required And Must Be At Most 100 Characters.";

        /// <summary>Another budget of the event has this name (-1).</summary>
        public const string BudgetNameExists = "A Budget With This Name Already Exists For This Event.";

        /// <summary>Validation: the estimated cost is out of range or has more than two decimals.</summary>
        public const string BudgetEstimatedInvalid = "Estimated Cost Must Be Between 0 And 99,999,999.99.";

        /// <summary>Validation: the fund allotted is out of range or has more than two decimals.</summary>
        public const string BudgetAllottedInvalid = "Fund Allotted Must Be Between 0 And 99,999,999.99.";

        /// <summary>The fund allotted would be below the expenses of the budget (-25).</summary>
        public const string BudgetAllottedBelowExpenses = "The Fund Allotted Cannot Be Less Than The Expenses Of This Budget.";

        /// <summary>Validation: the delete list has no id, more than 100, an id below 1 or an id twice.</summary>
        public const string BudgetIdsInvalid = "Select Between 1 And 100 Budgets, Each Once.";

        /// <summary>Validation: the budget of the expense list or of a new expense is below 1.</summary>
        public const string ExpenseBudgetRequired = "Budget Is Required.";

        /// <summary>Validation: the "Payment For" text is missing or too long.</summary>
        public const string ExpenseNameRequired = "Payment For Is Required And Must Be At Most 150 Characters.";

        /// <summary>Validation: the expense amount is out of range or has more than two decimals.</summary>
        public const string ExpenseAmountInvalid = "Amount Must Be Between 0.01 And 99,999,999.99.";

        /// <summary>Validation: the expense status is not 1 or 2.</summary>
        public const string ExpenseStatusInvalid = "Payment Status Must Be Pending Or Paid.";

        /// <summary>Validation or -5: a paid expense without a valid date, a pending one with a date, or a date after today in the event's time zone.</summary>
        public const string ExpensePaymentDateInvalid = "Payment Date Is Required For A Paid Expense And Cannot Be In The Future.";

        /// <summary>The expenses would be more than the fund allotted (-26).</summary>
        public const string ExpenseOverBalance = "This Expense Is More Than The Balance Of The Budget.";

        /// <summary>Validation: no attachment file was sent.</summary>
        public const string ExpenseAttachmentRequired = "An Attachment File Is Required.";

        /// <summary>An attachment can only be added to a Paid expense (the legacy rule).</summary>
        public const string ExpenseAttachmentNeedsPaid = "An Attachment Can Only Be Added To A Paid Expense.";

        /// <summary>Validation: the attachment is not a PDF, PNG or JPEG file by its extension and first bytes.</summary>
        public const string ExpenseAttachmentInvalidType = "The Attachment Must Be A PDF, PNG Or JPEG File.";

        /// <summary>Validation: the attachment is over 2 MB.</summary>
        public const string ExpenseAttachmentTooLarge = "The Attachment Must Be At Most 2 MB.";

        /// <summary>Validation: the declared file name of the attachment is too long.</summary>
        public const string ExpenseAttachmentNameTooLong = "The File Name Must Be At Most 100 Characters.";

        /// <summary>The Checklist module of the event is switched off (-9).</summary>
        public const string ChecklistDisabled = "The Checklist Module Is Switched Off For This Event.";

        /// <summary>Validation: the task name is missing or too long.</summary>
        public const string TaskTitleRequired = "Task Name Is Required And Must Be At Most 200 Characters.";

        /// <summary>Another task of the event has this name (-1).</summary>
        public const string TaskTitleExists = "A Task With This Name Already Exists For This Event.";

        /// <summary>Validation: the due date is not yyyy-MM-dd.</summary>
        public const string TaskDueDateFormatInvalid = "Due Date Must Be A Date Like 2026-12-31.";

        /// <summary>The due date is before the event's first day or after its last day, when it is set or changed (-5).</summary>
        public const string TaskDueDateOutOfRange = "The Due Date Must Be Between The Start And End Dates Of The Event.";

        /// <summary>The task status is not 0 Not Started, 1 In Progress or 2 On Hold.</summary>
        public const string TaskStatusInvalid = "Task Status Must Be Not Started, In Progress Or On Hold.";

        /// <summary>Validation or procedure: the assigned contact is not one of the contacts of the event.</summary>
        public const string TaskContactInvalid = "The Selected Contact Is Not A Contact Of This Event.";

        /// <summary>The event already has 500 tasks (-8).</summary>
        public const string TaskLimit = "An Event Can Have At Most 500 Tasks.";

        /// <summary>Validation: the order has no id, more than 500, an id below 1 or an id twice.</summary>
        public const string TaskOrderIdsInvalid = "Send Each Pending Task Once.";

        /// <summary>The order does not list exactly the pending tasks of the event (-2).</summary>
        public const string TaskOrderMismatch = "The Order Must List The Pending Tasks Of This Event.";

        /// <summary>Validation: the first name is missing or too long.</summary>
        public const string ContactFirstNameRequired = "First Name Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: the last name is too long.</summary>
        public const string ContactLastNameTooLong = "Last Name Must Be At Most 50 Characters.";

        /// <summary>Validation: a name holds a character other than letters, spaces, apostrophes, hyphens and dots.</summary>
        public const string ContactNameInvalid = "Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.";

        /// <summary>Validation: the company is missing or too long.</summary>
        public const string ContactCompanyRequired = "Company Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: the job title is missing or too long.</summary>
        public const string ContactJobTitleRequired = "Job Title Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: the e-mail is missing, not valid or too long.</summary>
        public const string ContactEmailInvalid = "Email Must Be A Valid Email Address Of At Most 255 Characters.";

        /// <summary>Another contact of the parish has this e-mail (-1).</summary>
        public const string ContactEmailExists = "A Contact With This Email Already Exists.";

        /// <summary>A contact sent for an event is not a contact of the organisation (-4), or an id is not valid.</summary>
        public const string ContactPickInvalid = "One Or More Selected Contacts Are Not Valid.";

        /// <summary>More than 50 contacts were sent for an event (-5).</summary>
        public const string ContactPickTooMany = "At Most 50 Contacts Can Be Selected For An Event.";

        /// <summary>Validation: the phone number does not have 10 to 15 digits, holds another character or is too long.</summary>
        public const string ContactPhoneInvalid = "Phone Number Must Have 10 To 15 Digits.";

        /// <summary>Validation: the user first name is missing or too long.</summary>
        public const string UserFirstNameRequired = "First Name Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: the user last name is missing or too long.</summary>
        public const string UserLastNameRequired = "Last Name Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: a user name holds a character other than letters, spaces, apostrophes, hyphens and dots.</summary>
        public const string UserNameInvalid = "Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.";

        /// <summary>Validation: the user e-mail is missing, not valid or too long.</summary>
        public const string UserEmailInvalid = "Email Must Be A Valid Email Address Of At Most 50 Characters.";

        /// <summary>Validation: the user phone number does not have 10 to 15 digits, holds another character or is too long.</summary>
        public const string UserPhoneInvalid = "Phone Number Must Have 10 To 15 Digits.";

        /// <summary>Validation: the user password is missing.</summary>
        public const string UserPasswordRequired = "Password Is Required.";

        /// <summary>Validation: the user password is shorter than 8 characters.</summary>
        public const string UserPasswordTooShort = "Password Must Be At Least 8 Characters.";

        /// <summary>Validation: the user password is longer than 40 characters.</summary>
        public const string UserPasswordTooLong = "Password Must Be At Most 40 Characters.";

        /// <summary>Validation: the user password lacks an upper-case letter, a lower-case letter, a digit or a special character.</summary>
        public const string UserPasswordWeak = "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>The user identifier is below 1 (400).</summary>
        public const string UserIdInvalid = "User Is Invalid.";

        /// <summary>An active account already has this e-mail (-1); it is not taken over.</summary>
        public const string UserEmailExists = "An Account With This Email Already Exists.";

        /// <summary>A deleted account has this e-mail (-2); it is not revived here.</summary>
        public const string UserEmailRemoved = "A Removed Account Uses This Email. Contact Support To Restore It.";

        /// <summary>The caller tries to delete himself (-3).</summary>
        public const string UserCannotDeleteSelf = "You Cannot Delete Your Own Account.";

        /// <summary>The user is the last Event Manager of the organisation (-4).</summary>
        public const string UserLastManager = "The Last Event Manager Of The Organization Cannot Be Deleted.";

        /// <summary>The user belongs to another organisation and is read only here (-5).</summary>
        public const string UserOtherOrganization = "This User Belongs To Another Organization And Cannot Be Changed Here.";

        /// <summary>A name or the e-mail holds a character that cannot be stored, or the password is empty (-6).</summary>
        public const string UserValueRejected = "A Value Contains A Character That Cannot Be Saved.";

        /// <summary>Validation: the role of the user is missing.</summary>
        public const string UserRoleRequired = "Role Is Required.";

        /// <summary>The role is not a role of the organisation (-7).</summary>
        public const string UserRoleInvalid = "The Selected Role Is Not A Role Of This Organization.";

        /// <summary>The caller tries to change his own role (-8).</summary>
        public const string UserOwnRoleChange = "You Cannot Change Your Own Role.";

        /// <summary>The user is the last Event Manager, who must keep the role (-4 on an update).</summary>
        public const string UserLastManagerRole = "The Last Event Manager Of The Organization Must Keep The Event Manager Role.";

        /// <summary>Validation: the role name is missing or too long.</summary>
        public const string RoleNameRequired = "Role Name Is Required And Must Be At Most 50 Characters.";

        /// <summary>Validation: the role name holds a character that is not allowed.</summary>
        public const string RoleNameInvalid = "Role Name Can Contain Letters, Digits, Spaces, Apostrophes, Hyphens, Dots, Ampersands And Parentheses Only.";

        /// <summary>The role identifier is below 1.</summary>
        public const string RoleIdInvalid = "Role Is Invalid.";

        /// <summary>A role of the organisation already has this name (-1).</summary>
        public const string RoleNameExists = "A Role With This Name Already Exists.";

        /// <summary>The built-in role cannot be changed or deleted (-2).</summary>
        public const string RoleBuiltIn = "The Event Manager Role Cannot Be Changed Or Deleted.";

        /// <summary>Staff still hold the role, so it cannot be deleted (-3).</summary>
        public const string RoleInUse = "This Role Is Assigned To Users And Cannot Be Deleted.";

        /// <summary>Validation: the live stream title is missing or too long.</summary>
        public const string LiveStreamTitleRequired = "Title Is Required And Must Be At Most 100 Characters.";

        /// <summary>Validation: the live stream description is too long.</summary>
        public const string LiveStreamDescriptionTooLong = "Description Must Be At Most 500 Characters.";

        /// <summary>Validation: the join link is not an absolute https address of at most 500 characters.</summary>
        public const string LiveStreamJoinUrlInvalid = "Join Link Must Be An Https Address Of At Most 500 Characters.";

        /// <summary>Validation: the meeting id or the passcode is too long.</summary>
        public const string LiveStreamMeetingTooLong = "Meeting Id And Passcode Must Be At Most 50 Characters.";

        /// <summary>Validation: a start or end date or time is missing or not valid, or the end is not after the start.</summary>
        public const string LiveStreamTimesInvalid = "Start And End Are Required And The End Must Be After The Start.";

        /// <summary>The live stream is not within the start and end of the event (-5).</summary>
        public const string LiveStreamOutsideEvent = "The Live Stream Must Be Within The Start And End Of The Event.";

        /// <summary>The event is not an online event (-27).</summary>
        public const string LiveStreamNotOnline = "Live Streaming Is Only Available For Online Events.";

        /// <summary>The event already has 50 live streams (-8).</summary>
        public const string LiveStreamLimit = "An Event Can Have At Most 50 Live Streams.";

        /// <summary>Validation: the survey title is missing or too long.</summary>
        public const string SurveyTitleRequired = "Survey Title Is Required And Must Be At Most 100 Characters.";

        /// <summary>Validation: the survey has no question or more than 50.</summary>
        public const string SurveyQuestionsRequired = "Add Between 1 And 50 Questions.";

        /// <summary>Validation: a question text is missing or too long.</summary>
        public const string SurveyQuestionTextRequired = "Question Text Is Required And Must Be At Most 200 Characters.";

        /// <summary>Validation: a question type is not Text, Single Choice or Multiple Choice.</summary>
        public const string SurveyQuestionTypeInvalid = "Question Type Must Be Text, Single Choice Or Multiple Choice.";

        /// <summary>Validation: a choice question does not have 2 to 20 options.</summary>
        public const string SurveyOptionsInvalid = "A Choice Question Needs Between 2 And 20 Options.";

        /// <summary>Validation: a text question has options.</summary>
        public const string SurveyTextQuestionOptions = "A Text Question Cannot Have Options.";

        /// <summary>Validation: an option text is missing or too long.</summary>
        public const string SurveyOptionTextRequired = "Option Text Is Required And Must Be At Most 100 Characters.";

        /// <summary>Validation: a question has the same option twice (any letter case).</summary>
        public const string SurveyOptionExists = "This Option Already Exists.";

        /// <summary>Validation: the status is not Draft, Published or Closed.</summary>
        public const string SurveyStatusInvalid = "Status Must Be Draft, Published Or Closed.";

        /// <summary>Validation: the audience is not Participants or Staff Evaluation.</summary>
        public const string SurveyAudienceInvalid = "Audience Must Be Participants Or Staff Evaluation.";

        /// <summary>Validation: the survey, the question or the event of the request is not given.</summary>
        public const string SurveyIdRequired = "Survey Is Required.";

        /// <summary>Validation: the question of the request is not given.</summary>
        public const string SurveyQuestionRequired = "Question Is Required.";

        /// <summary>Validation: the tab of the survey list is not Event Surveys or Default Surveys.</summary>
        public const string SurveyScopeInvalid = "Tab Must Be Event Surveys Or Default Surveys.";

        /// <summary>Validation: no cover image was sent.</summary>
        public const string SurveyImageRequired = "Select An Image To Upload.";

        /// <summary>Validation: the cover image is not a PNG or JPEG image.</summary>
        public const string SurveyImageInvalidType = "The Survey Image Must Be A PNG Or JPEG Image.";

        /// <summary>Validation: the cover image is larger than 1 MB.</summary>
        public const string SurveyImageTooLarge = "The Survey Image Must Be At Most 1 MB.";

        /// <summary>Validation: the declared file name is longer than 100 characters.</summary>
        public const string SurveyImageNameTooLong = "The File Name Must Be At Most 100 Characters.";

        /// <summary>Validation: the share has no attendee, more than 200 or the same attendee twice.</summary>
        public const string SurveyShareAttendeesInvalid = "Select Between 1 And 200 Attendees, Each Once.";

        /// <summary>Validation: the share subject is missing or too long.</summary>
        public const string SurveyShareSubjectRequired = "Subject Is Required And Must Be At Most 150 Characters.";

        /// <summary>Validation: the share message is missing or too long.</summary>
        public const string SurveyShareMessageRequired = "Message Is Required And Must Be At Most 2000 Characters.";

        /// <summary>Validation: the answers are not in the form the survey needs (too many, a question or option identifier missing).</summary>
        public const string SurveyAnswersInvalid = "The Answers Are Not Valid.";

        /// <summary>Validation: a text answer is longer than 1000 characters.</summary>
        public const string SurveyAnswerTooLong = "An Answer Must Be At Most 1000 Characters.";

        /// <summary>Another live survey of the parish and audience has this title (-1).</summary>
        public const string SurveyTitleExists = "A Survey With This Title Already Exists.";

        /// <summary>The event of the survey is not an event of the parish (-2).</summary>
        public const string SurveyEventInvalid = "The Selected Event Is Not Valid.";

        /// <summary>The survey has answers, so its questions, event and audience cannot change (-28).</summary>
        public const string SurveyLocked = "This Survey Already Has Answers. Only The Title, The Image And The Status Can Change.";

        /// <summary>The last question of a survey cannot be deleted.</summary>
        public const string SurveyQuestionLast = "A Survey Must Keep At Least One Question.";

        /// <summary>The parish already has 200 live surveys of the audience (-8).</summary>
        public const string SurveyLimit = "A Parish Can Have At Most 200 Surveys Of This Kind.";

        /// <summary>The survey to share is not Published (-30).</summary>
        public const string SurveyShareNotPublished = "Only A Published Survey Can Be Shared.";

        /// <summary>An attendee of the share is not an attendee of the event (-2).</summary>
        public const string SurveyShareAttendeesNotOfEvent = "The Selected Attendees Must Belong To This Event.";

        /// <summary>None of the selected attendees has an e-mail address (-3).</summary>
        public const string SurveyShareNoRecipient = "None Of The Selected Attendees Has An Email Address.";

        /// <summary>The survey no longer takes answers: it is Draft or Closed (-30).</summary>
        public const string SurveyNotOpen = "This Survey Is Not Open For Answers.";

        /// <summary>The respondent already answered the survey for this event (-1).</summary>
        public const string SurveyAlreadyAnswered = "You Have Already Answered This Survey.";

        /// <summary>A required question is not answered (-29).</summary>
        public const string SurveyRequiredUnanswered = "Answer Every Required Question.";

        /// <summary>An answer is not one of the options of its question, or a single-choice question has several (-2).</summary>
        public const string SurveyAnswerNotAllowed = "An Answer Is Not One Of The Allowed Options.";

        /// <summary>No Published staff survey exists for the event or the parish (decision P9-10).</summary>
        public const string SurveyNoEvaluationForm = "No Evaluation Form Is Published For This Organization.";

        /// <summary>The donor name of a donation is empty or longer than 100 (decision P8-4).</summary>
        public const string DonationNameRequired = "Donor Name Is Required And Must Be At Most 100 Characters.";

        /// <summary>The amount of a donation is outside 0.01 to 99,999,999.99 or has more than two decimals.</summary>
        public const string DonationAmountInvalid = "Amount Must Be Between 0.01 And 99,999,999.99.";

        /// <summary>No payment type is chosen for a donation.</summary>
        public const string DonationPaymentTypeRequired = "Payment Type Is Required.";

        /// <summary>The payment type is not a Payment Type (node 6) of the parish (-2).</summary>
        public const string DonationPaymentTypeInvalid = "The Selected Payment Type Is Not Valid.";

        /// <summary>The donation date is missing, not a date, or in the future (-5).</summary>
        public const string DonationDateInvalid = "Donation Date Is Required And Cannot Be In The Future.";

        /// <summary>The Donation module of the event is switched off (-9).</summary>
        public const string DonationsDisabled = "The Donation Module Is Switched Off For This Event.";

        /// <summary>The pledge was recorded (the 201 answer of Donate Now); nothing is charged.</summary>
        public const string PledgeRecorded = "Thank You. Your Pledge Has Been Recorded.";

        /// <summary>The first name of a pledge is empty, too long or holds characters a name cannot hold.</summary>
        public const string PledgeFirstNameInvalid = "First Name Is Required, At Most 50 Characters, And Can Only Hold Letters, Spaces, Apostrophes, Hyphens And Periods.";

        /// <summary>The last name of a pledge is empty, too long or holds characters a name cannot hold.</summary>
        public const string PledgeLastNameInvalid = "Last Name Is Required, At Most 50 Characters, And Can Only Hold Letters, Spaces, Apostrophes, Hyphens And Periods.";

        /// <summary>The e-mail address of a pledge is empty, too long or not an address.</summary>
        public const string PledgeEmailInvalid = "Enter A Valid Email Address Of At Most 255 Characters.";

        /// <summary>The pledged amount is outside 1.00 to 99,999,999.99 or has more than two decimals.</summary>
        public const string PledgeAmountInvalid = "Amount Must Be Between 1.00 And 99,999,999.99 With At Most Two Decimals.";

        /// <summary>The message of a pledge is longer than 500 characters or holds angle brackets.</summary>
        public const string PledgeMessageInvalid = "Message Must Be At Most 500 Characters And Cannot Hold Angle Brackets.";

        /// <summary>The event of a pledge is missing in the request.</summary>
        public const string PledgeEventRequired = "Event Is Required.";

        /// <summary>The event raises no funds, so it takes no pledge (-11).</summary>
        public const string PledgeNotFundRaising = "This Event Does Not Take Donations.";

        /// <summary>The same e-mail address pledged to the event within the last hour (-12).</summary>
        public const string PledgeTooSoon = "A Pledge From This Email Address Was Just Recorded. Please Try Again Later.";

        /// <summary>The event already has the most pledges one hour takes (-13).</summary>
        public const string PledgeTooMany = "Too Many Pledges Were Made For This Event Just Now. Please Try Again Later.";

        /// <summary>The item identifier of a gift list or gift is missing.</summary>
        public const string InKindItemIdRequired = "Item Is Required.";

        /// <summary>The item name is empty or longer than 50 (decision P8-6).</summary>
        public const string InKindItemNameRequired = "Item Name Is Required And Must Be At Most 50 Characters.";

        /// <summary>The item name is used by another item of the event (-1).</summary>
        public const string InKindItemNameExists = "An Item With This Name Already Exists For This Event.";

        /// <summary>The required quantity is not a whole number from 0 to 99,999.</summary>
        public const string InKindRequiredQuantityInvalid = "Required Quantity Must Be A Whole Number Between 0 And 99,999.";

        /// <summary>The event already has 200 in-kind items (-8).</summary>
        public const string InKindItemLimit = "An Event Can Have At Most 200 In-Kind Items.";

        /// <summary>The item has donor gifts and cannot be deleted (-4, decision P8-9).</summary>
        public const string InKindItemInUse = "This Item Has Donor Gifts And Cannot Be Deleted. Deactivate It Instead.";

        /// <summary>The item is inactive and takes no new gift (-28, decision P8-7).</summary>
        public const string InKindItemInactive = "This Item Is Inactive And Takes No New Gifts.";

        /// <summary>The donor name of a gift is empty or longer than 100 (decision P8-8).</summary>
        public const string InKindGiftDonorRequired = "Donor Name Is Required And Must Be At Most 100 Characters.";

        /// <summary>The role of the donor of a gift is longer than 50.</summary>
        public const string InKindGiftRoleTooLong = "Role Must Be At Most 50 Characters.";

        /// <summary>The quantity of a gift is not a whole number from 1 to 99,999.</summary>
        public const string InKindGiftQuantityInvalid = "Quantity Must Be A Whole Number Between 1 And 99,999.";

        /// <summary>The gift date is missing, not a date, or in the future (-5).</summary>
        public const string InKindGiftDateInvalid = "Gift Date Is Required And Cannot Be In The Future.";

        /// <summary>The In-Kind Gifts module of the event is switched off (-9).</summary>
        public const string InKindGiftsDisabled = "The In-Kind Gifts Module Is Switched Off For This Event.";

        /// <summary>The start date of the calendar window is missing.</summary>
        public const string CalendarStartDateRequired = "Start Date Is Required.";

        /// <summary>The end date of the calendar window is missing.</summary>
        public const string CalendarEndDateRequired = "End Date Is Required.";

        /// <summary>The end date of the calendar window is before the start date.</summary>
        public const string CalendarEndBeforeStart = "End Date Cannot Be Before Start Date.";

        /// <summary>The calendar window is longer than 62 days.</summary>
        public const string CalendarWindowTooLong = "The Calendar Window Must Be At Most 62 Days.";

        /// <summary>The event type of the calendar filter is not a positive number.</summary>
        public const string CalendarEventTypeInvalid = "Event Type Is Invalid.";

        /// <summary>Only one of the year and the month of the dashboard filter was given.</summary>
        public const string DashboardPeriodIncomplete = "Year And Month Must Be Given Together.";

        /// <summary>The year of the dashboard filter is outside the supported range.</summary>
        public const string DashboardYearInvalid = "Year Must Be Between 2000 And 2100.";

        /// <summary>The month of the dashboard filter is not 1 to 12.</summary>
        public const string DashboardMonthInvalid = "Month Must Be Between 1 And 12.";
    }

    /// <summary>
    /// Log templates written by the Event service.
    /// </summary>
    public static class EventLogMessages
    {
        /// <summary>Sign-in failed with an exception.</summary>
        public const string SignInFailed = "Error while signing in";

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

        /// <summary>The reset URL setting is empty, so no link can be built.</summary>
        public const string PasswordResetUrlMissing = "PasswordReset:ResetUrl is not configured; no reset link was built.";

        /// <summary>The reset mail was not sent (mail is off or not configured): the flow logs that it would send.</summary>
        public const string PasswordResetMailNotSent = "A password reset mail for user {UserId} would be sent, but mail is off.";

        /// <summary>Development only: the reset link, so the flow can be tried without mail.</summary>
        public const string PasswordResetLinkDevelopment = "Development only: password reset link for user {UserId}: {ResetLink}";

        /// <summary>The reset mail failed with an exception.</summary>
        public const string PasswordResetMailFailed = "Sending the password reset mail to user {UserId} failed.";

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

        /// <summary>The payment provider refused the access token call.</summary>
        public const string PaymentTokenRefused = "The payment provider refused the access token of payment {PaymentId} (HTTP {StatusCode})";

        /// <summary>The call to the payment provider failed.</summary>
        public const string PaymentTokenFailed = "The call to the payment provider for payment {PaymentId} failed";

        /// <summary>The payment provider gave no payment page for a started payment.</summary>
        public const string PaymentPageNotOpened = "The payment provider gave no payment page for payment {PaymentId} of booking {BookingId}";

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
