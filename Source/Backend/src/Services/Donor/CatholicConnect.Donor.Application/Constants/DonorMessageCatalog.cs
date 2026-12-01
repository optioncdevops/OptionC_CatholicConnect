namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// Donor-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class DonorErrorCodes
    {
        /// <summary>HTTP 503: a webhook update Donor cannot apply yet (its payment is not stored yet); MattMoney sends it again (contract v3 section 4).</summary>
        public const int ServiceUnavailable = 503;
    }

    /// <summary>
    /// Donor-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages. Title Case (rule 0.27).
    /// </summary>
    public static class DonorMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The CFR launch code was refused or is missing.</summary>
        public const string LaunchFailed = "Sign In From CFR Failed. Open The App From CFR Again.";

        /// <summary>No donor-app account has the e-mail address CFR proved.</summary>
        public const string LaunchAccountNotFound = "No Donor Account Matches Your CFR Email. Contact Your Administrator.";

        /// <summary>The launch code is empty.</summary>
        public const string LaunchCodeRequired = "Launch Code Is Required.";

        /// <summary>The launch code is longer than the limit.</summary>
        public const string LaunchCodeTooLong = "Launch Code Is Too Long.";

        /// <summary>Sign-in succeeded for an Admin of several organisations, who must choose one first.</summary>
        public const string ChooseOrganization = "Choose The Organization To Work With.";

        /// <summary>The account has every access switched off (the legacy text, in Title Case).</summary>
        public const string AccountDeactivated = "Your Account Has Been Deactivated, Please Contact Administrator.";

        /// <summary>The account has no organisation with an active Donor licence.</summary>
        public const string LicenceInactive = "Your Organization Does Not Have An Active Donor Licence, Please Contact Administrator.";

        /// <summary>The organisation was chosen.</summary>
        public const string OrganizationSelected = "Organization Selected Successfully.";

        /// <summary>The organisation asked for is not an active organisation where the user is Admin.</summary>
        public const string OrganizationNotAllowed = "You Are Not An Administrator Of This Organization.";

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

        /// <summary>A new account was created by the sign-up.</summary>
        public const string SignedUpSuccessfully = "Signed Up Successfully. Please Sign In.";

        /// <summary>An existing account joined the organisation.</summary>
        public const string JoinedSuccessfully = "You Have Joined The Organization. Please Sign In.";

        /// <summary>The account is already a member of the organisation.</summary>
        public const string AlreadyMember = "You Are Already A Member Of This Organization.";

        /// <summary>The existing account's password is wrong at sign-up.</summary>
        public const string ExistingAccountPasswordIncorrect = "An Account With This Email Exists. Enter Its Password To Join.";

        /// <summary>The organisation is not open for sign-up.</summary>
        public const string OrganizationNotOpen = "This Organization Is Not Open For Sign Up.";

        /// <summary>The account with this e-mail is deleted.</summary>
        public const string AccountUnavailable = "This Account Cannot Be Used, Please Contact Administrator.";

        /// <summary>The membership in the organisation was removed by the organisation.</summary>
        public const string MembershipRemoved = "Your Membership In This Organization Was Removed, Please Contact The Organization.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>Validation: e-mail not valid.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: e-mail too long.</summary>
        public const string EmailTooLong = "Email Must Be At Most 50 Characters.";

        /// <summary>Validation: password missing.</summary>
        public const string PasswordRequired = "Password Is Required.";

        /// <summary>Validation: password too long.</summary>
        public const string PasswordTooLong = "Password Must Be At Most 50 Characters.";

        /// <summary>Validation: current password missing.</summary>
        public const string CurrentPasswordRequired = "Current Password Is Required.";

        /// <summary>Validation: new password missing.</summary>
        public const string NewPasswordRequired = "New Password Is Required.";

        /// <summary>Validation: new password too short.</summary>
        public const string NewPasswordTooShort = "Password Must Be At Least 8 Characters.";

        /// <summary>Validation: new password does not follow the strength rule.</summary>
        public const string NewPasswordWeak = "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of !@#$%&.";

        /// <summary>Validation: role missing or not a Donor role.</summary>
        public const string RoleRequired = "Role Is Required.";

        /// <summary>Validation: organisation missing.</summary>
        public const string OrganizationRequired = "Organization Is Required.";

        /// <summary>Validation: reset token missing.</summary>
        public const string TokenRequired = "Reset Token Is Required.";

        /// <summary>Validation: reset token too long.</summary>
        public const string TokenTooLong = "Reset Token Is Too Long.";

        /// <summary>Validation: first name missing.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: first name too long.</summary>
        public const string FirstNameTooLong = "First Name Must Be At Most 50 Characters.";

        /// <summary>Validation: last name missing.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: last name too long.</summary>
        public const string LastNameTooLong = "Last Name Must Be At Most 50 Characters.";

        /// <summary>Validation: a first name with a digit (AuthenticationLimits.NoDigitsPattern; the legacy .txtOnly rule, owner decision 2026-11-25).</summary>
        public const string FirstNameNoDigits = "First Name Cannot Contain Numbers.";

        /// <summary>Validation: a last name with a digit (AuthenticationLimits.NoDigitsPattern).</summary>
        public const string LastNameNoDigits = "Last Name Cannot Contain Numbers.";

        /// <summary>Validation: a city (donor physical or mailing, organisation) with a digit (AuthenticationLimits.NoDigitsPattern).</summary>
        public const string CityNoDigits = "City Cannot Contain Numbers.";

        /// <summary>An organisation already has the e-mail.</summary>
        public const string OrganizationEmailInUse = "This Email Is Already Used By Another Organization.";

        /// <summary>A state or country is not in the look-up lists.</summary>
        public const string LookupInvalid = "Select A Valid State And Country.";

        /// <summary>Add Donor: the e-mail is already a member of the organisation.</summary>
        public const string DonorAlreadyMember = "This Email Is Already A Member Of The Organization.";

        /// <summary>Add Donor: an existing account joined the organisation (it keeps its own password).</summary>
        public const string DonorJoined = "The Existing Account Was Added To The Organization.";

        /// <summary>Add Donor: a deleted member of the organisation was restored.</summary>
        public const string DonorReactivated = "The Donor Was Restored To The Organization.";

        /// <summary>Delete refused: only a donor (role 3) can be deleted.</summary>
        public const string DonorNotDeletable = "Only Donors Can Be Deleted.";

        /// <summary>Set Password refused: only a donor's (role 3) password can be set.</summary>
        public const string PasswordNotSettable = "Only A Donor's Password Can Be Set Here.";

        /// <summary>The Admin set a donor's password.</summary>
        public const string PasswordSet = "Password Set Successfully.";

        /// <summary>Promote refused: only a donor can be promoted.</summary>
        public const string NotPromotable = "Only A Donor Can Be Promoted.";

        /// <summary>Demote refused: only an Admin promoted from donor can be demoted.</summary>
        public const string NotDemotable = "Only An Admin Promoted From Donor Can Be Demoted.";

        /// <summary>Demote refused: the caller is the Admin to demote.</summary>
        public const string CannotDemoteSelf = "You Cannot Demote Yourself.";

        /// <summary>Promote or demote succeeded (the legacy text).</summary>
        public const string PermissionUpdated = "Permission Updated Successfully.";

        /// <summary>Validation: no image was uploaded.</summary>
        public const string ImageRequired = "Image Is Required.";

        /// <summary>Validation: the image is larger than 1 MB.</summary>
        public const string ImageTooLarge = "Image Must Be At Most 1 MB.";

        /// <summary>Validation: the file is not a PNG, JPG or GIF image, or its content does not match its extension.</summary>
        public const string ImageInvalidType = "Upload A PNG, JPG Or GIF Image.";

        /// <summary>Validation: organisation name missing.</summary>
        public const string OrganizationNameRequired = "Organization Name Is Required.";

        /// <summary>Validation: organisation name too long.</summary>
        public const string OrganizationNameTooLong = "Organization Name Must Be At Most 250 Characters.";

        /// <summary>Validation: address missing.</summary>
        public const string AddressRequired = "Address Is Required.";

        /// <summary>Validation: organisation address too long.</summary>
        public const string OrganizationAddressTooLong = "Address Must Be At Most 300 Characters.";

        /// <summary>Validation: city missing.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>Validation: organisation city too long.</summary>
        public const string OrganizationCityTooLong = "City Must Be At Most 100 Characters.";

        /// <summary>Validation: state missing or not an abbreviation.</summary>
        public const string StateRequired = "State Is Required.";

        /// <summary>Validation: zip code missing.</summary>
        public const string ZipCodeRequired = "Zip Code Is Required.";

        /// <summary>Validation: zip code not 5 digits or zip+4 (the legacy text, in Title Case).</summary>
        public const string ZipCodeInvalid = "Zip Code Must Be 5 Digits Or In The Format Of Zip+4.";

        /// <summary>Validation: country missing.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>Validation: country name too long.</summary>
        public const string CountryTooLong = "Country Must Be At Most 50 Characters.";

        /// <summary>Validation: phone number missing.</summary>
        public const string PhoneNumberRequired = "Phone Number Is Required.";

        /// <summary>Validation: phone number not 10 digits.</summary>
        public const string PhoneNumberInvalid = "Phone Number Must Be 10 Digits.";

        /// <summary>Validation: fax missing.</summary>
        public const string FaxRequired = "Fax Is Required.";

        /// <summary>Validation: fax not 10 digits.</summary>
        public const string FaxInvalid = "Fax Must Be 10 Digits.";

        /// <summary>Validation: licence start date missing.</summary>
        public const string StartDateRequired = "Start Date Is Required.";

        /// <summary>Validation: the licence start date of a new organisation is before today.</summary>
        public const string StartDateInPast = "Start Date Cannot Be Before Today.";

        /// <summary>Validation: licence end date missing.</summary>
        public const string EndDateRequired = "End Date Is Required.";

        /// <summary>Validation: the licence end date is before the start date (the legacy text, in Title Case).</summary>
        public const string EndDateBeforeStartDate = "End Date Cannot Be Less Than Start Date.";

        /// <summary>Validation: an access-rights save without rows.</summary>
        public const string AccessItemsRequired = "Select At Least One Row To Save.";

        /// <summary>Validation: an access-rights save with more than 100 rows.</summary>
        public const string AccessItemsTooMany = "At Most 100 Rows Can Be Saved At Once.";

        /// <summary>Validation: an access-rights save with the same row twice.</summary>
        public const string AccessItemsDuplicate = "Each Row Can Be Saved Only Once.";

        /// <summary>Validation: donor id missing.</summary>
        public const string DonorRequired = "Donor Is Required.";

        /// <summary>Validation: group id missing.</summary>
        public const string GroupRequired = "Group Is Required.";

        /// <summary>Validation: the new role is not Admin (2) or Donor (3).</summary>
        public const string RoleInvalid = "Role Must Be Admin Or Donor.";

        /// <summary>Validation: gender not 1, 2 or 3.</summary>
        public const string GenderInvalid = "Select A Valid Gender.";

        /// <summary>Validation: home number not 10 digits.</summary>
        public const string HomeNumberInvalid = "Home Number Must Be 10 Digits.";

        /// <summary>Validation: work number not 10 digits.</summary>
        public const string WorkNumberInvalid = "Work Number Must Be 10 Digits.";

        /// <summary>Validation: date of birth not in the past.</summary>
        public const string DateOfBirthInFuture = "Date Of Birth Must Be In The Past.";

        /// <summary>Validation: a profile address line too long.</summary>
        public const string AddressTooLong = "Address Must Be At Most 100 Characters.";

        /// <summary>Validation: a profile city too long.</summary>
        public const string CityTooLong = "City Must Be At Most 50 Characters.";

        /// <summary>Validation: a state id not greater than zero.</summary>
        public const string StateInvalid = "Select A Valid State.";

        /// <summary>Validation: a country id not greater than zero.</summary>
        public const string CountryInvalid = "Select A Valid Country.";

        /// <summary>Validation: education level too long.</summary>
        public const string EducationLevelTooLong = "Education Level Must Be At Most 200 Characters.";

        /// <summary>Validation: college attended too long.</summary>
        public const string CollegeAttendedTooLong = "College Attended Must Be At Most 200 Characters.";

        /// <summary>Validation: high school attended too long.</summary>
        public const string HighSchoolAttendedTooLong = "High School Attended Must Be At Most 100 Characters.";

        /// <summary>Validation: occupation too long.</summary>
        public const string OccupationTooLong = "Occupation Must Be At Most 200 Characters.";

        /// <summary>Validation: interests too long.</summary>
        public const string InterestsTooLong = "Interests Must Be At Most 200 Characters.";

        /// <summary>Validation: the donor list date filter ends before it starts (the legacy text, in Title Case).</summary>
        public const string DateRangeInvalid = "End Date Cannot Be Less Than Start Date.";

        /// <summary>Validation: the group name is missing.</summary>
        public const string GroupNameRequired = "Group Name Is Required.";

        /// <summary>Validation: the group name is longer than Donor.GroupsDetails.GroupName (100).</summary>
        public const string GroupNameTooLong = "Group Name Must Be At Most 100 Characters.";

        /// <summary>Validation: the purpose of the group is missing (legacy: required).</summary>
        public const string PurposeRequired = "Purpose Is Required.";

        /// <summary>Validation: the purpose is longer than Donor.GroupsDetails.Purpose (1000).</summary>
        public const string PurposeTooLong = "Purpose Must Be At Most 1000 Characters.";

        /// <summary>Validation: an invitation without an e-mail.</summary>
        public const string InviteEmailsRequired = "Enter At Least One Email Address.";

        /// <summary>Validation: more e-mails than one invitation takes (GroupLimits.InviteMax).</summary>
        public const string InviteEmailsTooMany = "At Most 50 Email Addresses Can Be Invited At Once.";

        /// <summary>Validation: the same e-mail twice in one invitation.</summary>
        public const string InviteEmailsDuplicate = "Each Email Address Can Be Invited Only Once.";

        /// <summary>Validation: a members save without rows.</summary>
        public const string MembersRequired = "Select At Least One Member To Save.";

        /// <summary>Validation: more rows than a members save takes (GroupLimits.MembersMax).</summary>
        public const string MembersTooMany = "At Most 100 Members Can Be Saved At Once.";

        /// <summary>Validation: the same member twice in one save.</summary>
        public const string MembersDuplicate = "Each Member Can Be Saved Only Once.";

        /// <summary>Validation: the member id is missing (0).</summary>
        public const string MemberRequired = "Member Is Required.";

        /// <summary>Validation: the invitation id is missing (0).</summary>
        public const string InvitationRequired = "Invitation Is Required.";

        /// <summary>Validation: the relation type is not one the page offers (101 Mother, 102 Father).</summary>
        public const string RelationTypeInvalid = "Select A Valid Relation Type.";

        /// <summary>Validation: the organisation view list is neither Referred nor Invited.</summary>
        public const string MembershipStatusInvalid = "Status Must Be Referred Or Invited.";

        /// <summary>The caller does not administer the group.</summary>
        public const string NotGroupAdmin = "Only A Group Admin Can Change This Group.";

        /// <summary>Every e-mail of an invitation was already invited or joined (the legacy title "Group Member Exists Already").</summary>
        public const string GroupMemberExists = "Group Member Exists Already.";

        /// <summary>An invitation was accepted (legacy text).</summary>
        public const string InvitationJoined = "Joined Successfully.";

        /// <summary>An invitation was rejected (legacy text).</summary>
        public const string InvitationRejected = "Rejected Successfully.";

        /// <summary>The caller left the group (legacy text).</summary>
        public const string ExitedSuccessfully = "Exited Successfully.";

        /// <summary>The caller is not a joined member of the group, so he cannot exit.</summary>
        public const string NotJoinedMember = "Only A Joined Member Can Exit The Group.";

        /// <summary>The creator of the group cannot be removed (legacy: no delete on the creator's row).</summary>
        public const string CreatorNotRemovable = "The Group Creator Cannot Be Removed.";

        /// <summary>The caller tried to remove himself.</summary>
        public const string CannotRemoveSelf = "Use Exit To Leave The Group.";

        /// <summary>A subscription was switched on (legacy text).</summary>
        public const string SubscribedSuccessfully = "Subscribed Successfully.";

        /// <summary>A subscription was switched off (legacy text).</summary>
        public const string UnsubscribedSuccessfully = "Unsubscribed Successfully.";

        /// <summary>Import: the workbook is missing or empty.</summary>
        public const string ImportFileRequired = "Workbook Is Required.";

        /// <summary>Import: the workbook is larger than 2 MB.</summary>
        public const string ImportFileTooLarge = "Workbook Must Be At Most 2 MB.";

        /// <summary>Import: the file is not an .xlsx workbook.</summary>
        public const string ImportFileType = "Upload An Excel Workbook (.xlsx).";

        /// <summary>Import: the workbook cannot be opened.</summary>
        public const string ImportFileInvalid = "The Workbook Cannot Be Read.";

        /// <summary>Import: the header row is not the one of the template.</summary>
        public const string ImportHeadersInvalid = "The Workbook Does Not Match The Import Template. Download The Template And Try Again.";

        /// <summary>Import: more data rows than allowed (file or commit).</summary>
        public const string ImportTooManyRows = "At Most 2,000 Donors Can Be Imported At Once.";

        /// <summary>Import: the workbook or the commit has no data row.</summary>
        public const string ImportNoRows = "The Workbook Has No Donors.";

        /// <summary>Import: every row of the preview is valid.</summary>
        public const string ImportValidated = "Data Validated Successfully.";

        /// <summary>Import: the preview has rows with errors.</summary>
        public const string ImportValidatedWithErrors = "Data Validated With Errors.";

        /// <summary>Import: Commit refused because rows have errors.</summary>
        public const string ImportHasErrors = "Correct The Rows With Errors Before Saving.";

        /// <summary>Import: the rows were saved (legacy text).</summary>
        public const string ImportSaved = "Imported Successfully.";

        /// <summary>Import: the last import was reverted (legacy text "Revert Successfully." corrected).</summary>
        public const string ImportReverted = "Reverted Successfully.";

        /// <summary>Import validation: gender missing.</summary>
        public const string GenderRequired = "Gender Is Required.";

        /// <summary>Import validation: gender not one of the accepted forms.</summary>
        public const string ImportGenderInvalid = "Gender Must Be M, F Or O.";

        /// <summary>Import validation: date of birth missing.</summary>
        public const string DateOfBirthRequired = "Date Of Birth Is Required.";

        /// <summary>Import validation: a date that cannot be read.</summary>
        public const string ImportDateInvalid = "Enter A Valid Date (MM/DD/YYYY).";

        /// <summary>Import validation: a state abbreviation not in the look-up list.</summary>
        public const string ImportStateInvalid = "Enter A Valid State Abbreviation (E.g. NY).";

        /// <summary>Import validation: an e-mail already used by an earlier row of the file; {0} is that row.</summary>
        public const string ImportEmailRepeated = "This Email Is Already In Row {0}.";

        /// <summary>Validation: the event name is missing.</summary>
        public const string EventNameRequired = "Event Name Is Required.";

        /// <summary>Validation: the event name is longer than Donor.Event.EventName (50).</summary>
        public const string EventNameTooLong = "Event Name Must Be At Most 50 Characters.";

        /// <summary>Validation: the description is missing (EMS editor: required).</summary>
        public const string DescriptionRequired = "Description Is Required.";

        /// <summary>Validation: the description is longer than Donor.Event.Description (500).</summary>
        public const string DescriptionTooLong = "Description Must Be At Most 500 Characters.";

        /// <summary>Validation: the start time is missing.</summary>
        public const string StartTimeRequired = "Start Time Is Required.";

        /// <summary>Validation: the end time is missing.</summary>
        public const string EndTimeRequired = "End Time Is Required.";

        /// <summary>Validation: on the same day the end time is not after the start time.</summary>
        public const string EndTimeBeforeStartTime = "End Time Must Be After Start Time.";

        /// <summary>Validation: the location is missing.</summary>
        public const string LocationRequired = "Location Is Required.";

        /// <summary>Validation: the location is longer than Donor.Event.Location (50).</summary>
        public const string LocationTooLong = "Location Must Be At Most 50 Characters.";

        /// <summary>Validation: the target amount is outside 0 to 999,999,999.99.</summary>
        public const string TargetAmountRange = "Target Amount Must Be Between 0 And 999,999,999.99.";

        /// <summary>Validation: the target amount has more than two decimals.</summary>
        public const string TargetAmountDecimals = "Target Amount Can Have At Most Two Decimals.";

        /// <summary>Validation: a fund-raising event without a target amount.</summary>
        public const string TargetAmountRequired = "Target Amount Is Required For A Fund Raising Event.";

        /// <summary>Validation: the status is not 1 to 4.</summary>
        public const string StatusInvalid = "Select A Valid Status.";

        /// <summary>Validation: more items than an event takes (EventLimits.ItemsMax).</summary>
        public const string EventItemsTooMany = "An Event Can Have At Most 50 Items.";

        /// <summary>Validation: two items of the event have the same name.</summary>
        public const string EventItemsDuplicate = "Each Item Name Can Be Used Only Once In An Event.";

        /// <summary>Validation: an item name is missing.</summary>
        public const string ItemNameRequired = "Item Name Is Required.";

        /// <summary>Validation: an item name is longer than Donor.EventItem.ItemName (50).</summary>
        public const string ItemNameTooLong = "Item Name Must Be At Most 50 Characters.";

        /// <summary>Validation: the required quantity is outside 1 to 99,999.</summary>
        public const string RequiredQuantityInvalid = "Required Quantity Must Be Between 1 And 99,999.";

        /// <summary>Validation: the purpose of an item is longer than Donor.EventItem.Purpose (500).</summary>
        public const string ItemPurposeTooLong = "Item Purpose Must Be At Most 500 Characters.";

        /// <summary>Validation: the item date range ends before it starts.</summary>
        public const string ItemDateRangeInvalid = "Item End Date Cannot Be Less Than Item Start Date.";

        /// <summary>Validation: an item id that is zero or negative.</summary>
        public const string ItemInvalid = "Select A Valid Item.";

        /// <summary>Validation: the event id is missing (0).</summary>
        public const string EventRequired = "Event Is Required.";

        /// <summary>Validation: the image id is missing (0).</summary>
        public const string ImageIdInvalid = "Select A Valid Image.";

        /// <summary>Validation: an event image that is not a PNG or JPEG, or whose content does not match its extension.</summary>
        public const string EventImageInvalidType = "Upload A PNG Or JPG Image.";

        /// <summary>Another not-deleted event of the organisation has the name.</summary>
        public const string EventNameInUse = "An Event With This Name Already Exists.";

        /// <summary>An item id that is not an item of the event, or two items with the same name (checked again by the procedure).</summary>
        public const string EventItemsInvalid = "The Items Of The Event Are Not Valid.";

        /// <summary>The event already has 5 images.</summary>
        public const string EventImageLimit = "An Event Can Have At Most 5 Images.";

        /// <summary>Validation: the category name is missing.</summary>
        public const string CategoryNameRequired = "Category Name Is Required.";

        /// <summary>Validation: the category name is longer than Donor.OrgDonationPurposeCategory.CategoryName (100).</summary>
        public const string CategoryNameTooLong = "Category Name Must Be At Most 100 Characters.";

        /// <summary>Validation: the category id is missing (0).</summary>
        public const string CategoryRequired = "Category Is Required.";

        /// <summary>A category create refused: the name is in use (the legacy text, in Title Case).</summary>
        public const string CategorySaveExists = "Could Not Save, Category Already Exists.";

        /// <summary>A category rename refused: the name is in use (the legacy text, in Title Case).</summary>
        public const string CategoryUpdateExists = "Could Not Update, Category Already Exists.";

        /// <summary>A new-donor e-mail of an in-hand donation already had an account: the donation was recorded on it (legacy DonorRegister did it silently, defect 5).</summary>
        public const string InHandExistingDonor = "Saved Successfully. This Email Already Has An Account, So The Donation Was Recorded On It.";

        /// <summary>An in-hand gift whose item lines do not fit the event.</summary>
        public const string InHandItemsInvalid = "The In-Kind Items Are Not Valid For This Event.";

        /// <summary>Validation: the donor type is not 1 or 2.</summary>
        public const string DonorTypeInvalid = "Select A Valid Donor Type.";

        /// <summary>Validation: the donation type is not 1 to 3.</summary>
        public const string DonationTypeInvalid = "Select A Valid Donation Type.";

        /// <summary>Validation: a cash or cheque amount outside the limits.</summary>
        public const string AmountRange = "Amount Must Be Between 1.00 And 99,999,999.99.";

        /// <summary>Validation: a gift estimate outside the limits.</summary>
        public const string EstimateRange = "Estimate Must Be Between 0.00 And 99,999,999.99.";

        /// <summary>Validation: an amount or estimate with more than two decimals.</summary>
        public const string AmountDecimals = "Amount Can Have At Most Two Decimals.";

        /// <summary>Validation: the free-text gift type is missing.</summary>
        public const string GiftTypeRequired = "Gift Type Is Required.";

        /// <summary>Validation: the free-text gift type is longer than Ref_InKindOrGiftDetails.GiftType (100).</summary>
        public const string GiftTypeTooLong = "Gift Type Must Be At Most 100 Characters.";

        /// <summary>Validation: a gift or item quantity outside 1 to 9,999.</summary>
        public const string QuantityRange = "Quantity Must Be Between 1 And 9,999.";

        /// <summary>Validation: more item lines than an event has items.</summary>
        public const string InKindLinesTooMany = "At Most 50 Items Can Be Given At Once.";

        /// <summary>Validation: the same item twice in one gift.</summary>
        public const string InKindLinesDuplicate = "Each Item Can Be Given Only Once.";

        /// <summary>Validation: the cheque number is not 1 to 20 digits.</summary>
        public const string ChequeNumberInvalid = "Check Number Must Be 1 To 20 Digits.";

        /// <summary>Validation: the account number is not 1 to 17 digits.</summary>
        public const string AccountNumberInvalid = "Account Number Must Be 1 To 17 Digits.";

        /// <summary>Validation: the cheque date is missing.</summary>
        public const string ChequeDateRequired = "Check Date Is Required.";

        /// <summary>Validation: the cheque date is before today (the legacy picker allowed today and later).</summary>
        public const string ChequeDateInPast = "Check Date Cannot Be Before Today.";

        /// <summary>Validation: the description is longer than the form allows (500).</summary>
        public const string InHandDescriptionTooLong = "Description Must Be At Most 500 Characters.";

        /// <summary>Validation: the event filter is negative.</summary>
        public const string EventFilterInvalid = "Select A Valid Event.";

        /// <summary>Validation: the donor or group filter is not a valid id.</summary>
        public const string DonatedByInvalid = "Select A Valid Donor Or Group.";

        /// <summary>Validation: the cheque id is missing (0).</summary>
        public const string ChequeRequired = "Check Is Required.";

        /// <summary>Validation: a reject without a reason.</summary>
        public const string ReasonRequired = "Reason Is Required.";

        /// <summary>Validation: the reason is longer than Ref_InHandChequeDetails.Reason (500).</summary>
        public const string ReasonTooLong = "Reason Must Be At Most 500 Characters.";

        /// <summary>A cheque was approved (the legacy text).</summary>
        public const string ChequeApproved = "Approved Successfully.";

        /// <summary>A cheque was rejected (the legacy text).</summary>
        public const string ChequeRejected = "Rejected Successfully.";

        /// <summary>A cheque that is not Submitted cannot change (defect 6).</summary>
        public const string ChequeNotSubmitted = "Only A Submitted Check Can Be Approved Or Rejected.";

        /// <summary>A pledge line whose item is not an offered item of the event (checked again by the procedure).</summary>
        public const string PledgeItemsInvalid = "The Items Are Not Valid For This Event.";

        /// <summary>Validation: a pledge save without a line.</summary>
        public const string PledgeLinesRequired = "At Least One Item Is Required.";

        /// <summary>Validation: more pledge lines than an event has items.</summary>
        public const string PledgeLinesTooMany = "At Most 50 Items Can Be Pledged At Once.";

        /// <summary>Validation: the same item twice in one pledge save.</summary>
        public const string PledgeLinesDuplicate = "Each Item Can Be Pledged Only Once.";

        /// <summary>Validation: a pledged quantity outside 0 to 9,999 (0 removes the open pledge).</summary>
        public const string PledgeQuantityRange = "Quantity Must Be Between 0 And 9,999.";

        /// <summary>Validation: a pledged line without a date.</summary>
        public const string CommittedDateRequired = "Committed Date Is Required.";

        /// <summary>Validation: a pledged line dated before today (the legacy picker allowed future dates only).</summary>
        public const string CommittedDateInPast = "Committed Date Cannot Be Before Today.";

        /// <summary>Validation: a delete of My Commitments names neither or both of the item pledge and the money pledge.</summary>
        public const string PledgeDeleteTarget = "Select One Pledge To Delete.";

        /// <summary>A money pledge whose payment went through cannot be deleted.</summary>
        public const string PledgePaid = "A Paid Pledge Cannot Be Deleted.";

        /// <summary>Validation: a confirmation without a received quantity (field audit 2026-11-25: the standard "Is Required." wording).</summary>
        public const string ReceiptLinesRequired = "Received Quantity Is Required.";

        /// <summary>Validation: more confirmation lines than an event has items.</summary>
        public const string ReceiptLinesTooMany = "At Most 50 Pledges Can Be Confirmed At Once.";

        /// <summary>Validation: the same pledge twice in one confirmation.</summary>
        public const string ReceiptLinesDuplicate = "Each Pledge Can Be Confirmed Only Once.";

        /// <summary>Validation: a pledge id that is zero or negative.</summary>
        public const string PledgeInvalid = "Select A Valid Pledge.";

        /// <summary>Validation: a confirmation line without a receiver.</summary>
        public const string ReceivedByRequired = "Received By Is Required.";

        /// <summary>A Received By who is not an Admin of the organisation (the legacy list missed the Ref-row Admins, defect 10).</summary>
        public const string ReceiverNotAdmin = "Received By Must Be An Admin Of The Organization.";

        /// <summary>Validation: Make Donation names neither or both of an event and an organisation.</summary>
        public const string DonationTargetRequired = "Select An Event Or An Organization.";

        /// <summary>Validation: an online donation amount outside 1.00 to 999,999.99 (PHASE.md 1.1 Q12).</summary>
        public const string GivingAmountRange = "Amount Must Be Between 1.00 And 999,999.99.";

        /// <summary>Validation: a donation frequency outside 1 to 5.</summary>
        public const string DonationFrequencyInvalid = "Select A Valid Donation Frequency.";

        /// <summary>Validation: an organisation donation that is not one-time (the legacy forced frequency 1).</summary>
        public const string OrganizationDonationOneTime = "An Organization Donation Can Only Be One Time.";

        /// <summary>Validation: a scheduled one-time donation without its date.</summary>
        public const string ScheduledDateRequired = "Date Is Required.";

        /// <summary>Validation: a scheduled one-time donation dated before today.</summary>
        public const string ScheduledDateInPast = "Date Cannot Be Before Today.";

        /// <summary>Validation: a recurring donation without Effective From.</summary>
        public const string EffectiveFromRequired = "Effective From Is Required.";

        /// <summary>Validation: Effective From before today.</summary>
        public const string EffectiveFromInPast = "Effective From Cannot Be Before Today.";

        /// <summary>Validation: a recurring donation without Authorized Until.</summary>
        public const string AuthorizedUntilRequired = "Authorized Until Date Is Required.";

        /// <summary>Validation: Authorized Until earlier than Effective From + 6 days (weekly), + 1 month (monthly) or + 1 year (annual) (field audit 2026-11-25: the app's "Enter A Valid ..." wording).</summary>
        public const string RecurringRangeInvalid = "Enter A Valid Date Range.";

        /// <summary>Validation: Authorized Until more than 5 years after Effective From (PHASE.md 1.1, not in the legacy).</summary>
        public const string DateRangeTooLong = "Authorized Until Date Must Be Within 5 Years Of Effective From.";

        /// <summary>Validation: a weekly donation without a day (the legacy text, corrected and in Title Case).</summary>
        public const string WeekDaysRequired = "Please Select At Least One Day From The Week Days.";

        /// <summary>Validation: Choose Date of a monthly or annual donation outside 1 to 28.</summary>
        public const string DayOfMonthRange = "Choose Date Must Be Between 1 And 28.";

        /// <summary>Validation: a prayer intention longer than 200 characters (the legacy text area).</summary>
        public const string PrayerIntentionTooLong = "Prayer Intention Must Be At Most 200 Characters.";

        /// <summary>The organisation given to has no payment set-up, or the donor no payment account (IPaymentGateway.CanPay).</summary>
        public const string PaymentNotAvailable = "Online Payment Is Not Available For This Organization.";

        /// <summary>A category that is not the organisation's or the global one, or a schedule without any instalment.</summary>
        public const string DonationDetailsInvalid = "The Donation Details Are Not Valid.";

        /// <summary>The provider funded a one-time donation (the legacy toast, in Title Case).</summary>
        public const string PaymentSucceeded = "Your Payment Has Been Processed Successfully.";

        /// <summary>The provider is still processing a one-time donation.</summary>
        public const string PaymentProcessing = "Your Payment Is Being Processed.";

        /// <summary>The provider rejected a one-time donation; the reason is on the donation.</summary>
        public const string PaymentRejected = "Your Payment Was Rejected.";

        /// <summary>The fixed reason of the stub gateway when it is configured to reject (PaymentGateway:Stub:Outcome Rejected).</summary>
        public const string StubPaymentRejected = "Declined By The Payment Provider.";

        /// <summary>A webhook update changed the status of a donation (the legacy text, in Title Case).</summary>
        public const string PaymentStatusUpdated = "Payment Status Updated.";

        /// <summary>A webhook update that was already applied, or that names the status the donation already has: nothing changed.</summary>
        public const string PaymentStatusAlreadyReceived = "Payment Status Already Received.";

        /// <summary>A gateway result whose status is not a forward transition of the donation's status.</summary>
        public const string PaymentStatusInvalidState = "The Payment Status Cannot Change From Its Current State.";

        /// <summary>A webhook update Donor does not act on (an unknown transaction type, or a move the transitions refuse): stored and acknowledged.</summary>
        public const string PaymentStatusIgnored = "Payment Status Ignored.";

        /// <summary>A webhook update whose payment is not known yet (the sale's answer may still be being stored): MattMoney sends it again.</summary>
        public const string PaymentNotKnownYet = "The Payment Is Not Known Yet.";

        /// <summary>Start-up: PaymentGateway:Provider names a provider that has no implementation.</summary>
        public const string PaymentProviderNotSupported = "The Payment Provider Is Not Supported.";

        /// <summary>Start-up: MattMoney:Enabled is true but a MattMoney setting or the webhook path key is missing or invalid.</summary>
        public const string MattMoneySettingsInvalid = "The MattMoney Settings Are Incomplete.";

        /// <summary>Wishlist Pay or an automatic instalment by a donor who has no Primary payment method of the organisation.</summary>
        public const string PaymentMethodRequired = "Add A Payment Method Before Paying.";

        /// <summary>The reason stored when MattMoney declines without a message.</summary>
        public const string PaymentDeclinedReason = "Declined By The Payment Provider.";

        /// <summary>MattMoney could not be reached or answered an error; nothing was charged.</summary>
        public const string PaymentProviderUnavailable = "The Payment Provider Is Not Available. Please Try Again Later.";

        /// <summary>MattMoney refused to store the card or bank account; its reason is in the answer's FailedReason.</summary>
        public const string PaymentMethodNotAccepted = "The Payment Method Was Not Accepted.";

        /// <summary>The donor saved a card or bank account.</summary>
        public const string PaymentMethodSaved = "Payment Method Saved Successfully.";

        /// <summary>The donor changed the Primary method.</summary>
        public const string PaymentMethodPrimaryUpdated = "Primary Payment Method Updated Successfully.";

        /// <summary>A delete of the Primary method (as MattMoney's own app: choose another Primary first).</summary>
        public const string PaymentMethodPrimaryNotDeletable = "The Primary Payment Method Cannot Be Deleted.";

        /// <summary>The organisation does not take the method type chosen (Payment Settings).</summary>
        public const string PaymentMethodTypeNotAccepted = "This Organization Does Not Accept This Payment Method.";

        /// <summary>Validation: Make Donation without a saved method and without a new one, or with both.</summary>
        public const string PaymentMethodChoiceRequired = "Select A Payment Method Or Add A New One.";

        /// <summary>Validation: a method id that is not above 0.</summary>
        public const string PaymentMethodIdRequired = "Select A Payment Method.";

        /// <summary>Validation: a method type that is not 1 Card or 2 eCheck.</summary>
        public const string PaymentMethodTypeInvalid = "Select A Valid Payment Method Type.";

        /// <summary>Validation: a holder first name that is empty.</summary>
        public const string HolderFirstNameRequired = "Holder First Name Is Required.";

        /// <summary>Validation: a holder last name that is empty.</summary>
        public const string HolderLastNameRequired = "Holder Last Name Is Required.";

        /// <summary>Validation: a holder name longer than 32 characters or with characters other than letters, space, apostrophe and hyphen.</summary>
        public const string HolderNameInvalid = "Holder Name Must Be At Most 32 Letters.";

        /// <summary>Validation: a card type that is not 1 to 4.</summary>
        public const string CardTypeInvalid = "Select A Valid Card Type.";

        /// <summary>Validation: a card number that is not 15 (American Express) or 16 digits, or fails the check digit.</summary>
        public const string CardNumberInvalid = "Enter A Valid Card Number.";

        /// <summary>Validation: a card number whose first digits do not belong to the card type chosen.</summary>
        public const string CardNumberTypeMismatch = "The Card Number Does Not Match The Card Type.";

        /// <summary>Validation: an expiry month or year out of range.</summary>
        public const string CardExpiryInvalid = "Enter A Valid Expiry Date.";

        /// <summary>Validation: an expiry month and year before the current month.</summary>
        public const string CardExpired = "The Card Has Expired.";

        /// <summary>Validation: a CVV that is not 3 or 4 digits.</summary>
        public const string CvvInvalid = "CVV Must Be 3 Or 4 Digits.";

        /// <summary>Validation: a routing number that is not 9 digits.</summary>
        public const string RoutingNumberInvalid = "Routing Number Must Be 9 Digits.";

        /// <summary>Validation: a bank account number that is not 7 to 17 digits.</summary>
        public const string BankAccountNumberInvalid = "Account Number Must Be 7 To 17 Digits.";

        /// <summary>Validation: a bank holder type that is not 0 Personal or 1 Business.</summary>
        public const string AchHolderTypeInvalid = "Select A Valid Account Holder Type.";

        /// <summary>Validation: the MattMoney organisation id of Payment Settings that is not above 0.</summary>
        public const string ProviderOrganizationRequired = "MattMoney Organization Id Is Required.";

        /// <summary>Validation: an OrgKey longer than 200 characters.</summary>
        public const string OrgKeyTooLong = "Organization Key Must Be At Most 200 Characters.";

        /// <summary>Validation: an AppKey longer than 64 characters (MattMoney's limit).</summary>
        public const string AppKeyTooLong = "Application Key Must Be At Most 64 Characters.";

        /// <summary>MattMoney's health check refused the OrgKey entered on Payment Settings.</summary>
        public const string OrgKeyNotAccepted = "The Organization Key Was Not Accepted By MattMoney.";

        /// <summary>The MattMoney id entered on Payment Settings already belongs to another organisation.</summary>
        public const string OrganizationPaymentIdTaken = "The Payment Provider Id Belongs To Another Organization.";

        /// <summary>An Admin voided a payment.</summary>
        public const string PaymentVoided = "The Payment Has Been Voided.";

        /// <summary>An Admin refunded a payment.</summary>
        public const string PaymentRefunded = "The Payment Has Been Refunded.";

        /// <summary>MattMoney did not void or refund; its message is in the answer's ProviderMessage.</summary>
        public const string PaymentReversalRefused = "The Payment Provider Did Not Accept The Request.";

        /// <summary>A void or refund of a payment that was already voided or refunded.</summary>
        public const string PaymentAlreadyReversed = "This Payment Has Already Been Voided Or Refunded.";

        /// <summary>A void or refund of a payment whose status does not allow it (not Processing or Funded).</summary>
        public const string PaymentNotReversible = "This Payment Cannot Be Voided Or Refunded.";

        /// <summary>A void or refund of a payment that another request is voiding or refunding now (script 068 claim).</summary>
        public const string PaymentReversalInProgress = "A Void Or Refund Of This Payment Is Already In Progress.";

        /// <summary>Validation: a void or refund without a donation.</summary>
        public const string ReversalDonationRequired = "Select A Donation.";

        /// <summary>A schedule or money pledge that can no longer be changed (stopped, or the pledge is paid, charged or cancelled).</summary>
        public const string ScheduleNotEditable = "This Donation Can No Longer Be Changed.";

        /// <summary>Stop Recurring done (legacy "Recurring Stoped Successfully.", typo fixed).</summary>
        public const string RecurringStopped = "Recurring Stopped Successfully.";

        /// <summary>Stop Recurring of a schedule that is already stopped.</summary>
        public const string RecurringAlreadyStopped = "This Recurring Donation Is Already Stopped.";

        /// <summary>Validation: a schedule edit names neither or both of a schedule and a money pledge.</summary>
        public const string ScheduleKeyRequired = "Select A Recurring Donation Or A Money Pledge.";

        /// <summary>Validation: Stop Recurring without a schedule.</summary>
        public const string ScheduleRequired = "Select A Recurring Donation.";

        /// <summary>Validation: Stop Recurring without Stop On (legacy "Please Select Date.").</summary>
        public const string StopOnRequired = "Stop On Is Required.";

        /// <summary>Validation: Stop On before today.</summary>
        public const string StopOnInPast = "Stop On Cannot Be Before Today.";

        /// <summary>Validation: a Stop Recurring comment longer than 200 characters.</summary>
        public const string StopCommentsTooLong = "Comments Must Be At Most 200 Characters.";

        /// <summary>Validation: a My Giving status filter other than 1 Processing, 2 Funded, 3 Cancelled.</summary>
        public const string StatusGroupInvalid = "Select A Valid Status.";

        /// <summary>Validation: a Failed Donations tab other than 1 online or 2 in-hand cheques.</summary>
        public const string FailedListInvalid = "Select A Valid List.";

        /// <summary>An event added to the caller's wishlist (or a removed row restored).</summary>
        public const string WishlistAdded = "Added To Wishlist Successfully.";

        /// <summary>An add of an event that is already on the caller's wishlist (legacy toast "Already Added to Wishlist.", Title Case).</summary>
        public const string WishlistAlreadyAdded = "Already Added To Wishlist.";

        /// <summary>A wishlist row removed (legacy toast).</summary>
        public const string WishlistRemoved = "Removed Successfully.";

        /// <summary>Validation: a wishlist add without an event.</summary>
        public const string WishlistEventRequired = "Select An Event.";

        /// <summary>Validation: a wishlist remove without a row.</summary>
        public const string WishlistRowRequired = "Select A Wishlist Event.";

        /// <summary>Validation: a wishlist payment without any row, or with more than 50.</summary>
        public const string WishlistLinesRange = "Select Between 1 And 50 Events To Pay.";

        /// <summary>Validation: a wishlist payment naming the same event twice.</summary>
        public const string WishlistEventTwice = "An Event Can Be Paid Only Once.";

        /// <summary>A wishlist payment whose rows were not all funded: some were rejected or could not be charged.</summary>
        public const string WishlistPaymentPartial = "Some Of Your Payments Were Not Successful.";

        /// <summary>Validation: an event read or save without an event.</summary>
        public const string EventSelectRequired = "Select An Event.";

        /// <summary>Validation: a survey read, filter or answer without an event (field audit 2026-11-25: the survey pages say "Event Is Required.").</summary>
        public const string SurveyEventRequired = "Event Is Required.";

        /// <summary>Validation: an event image read without an image.</summary>
        public const string EventImageSelectRequired = "Select An Image.";

        /// <summary>Validation: an Event Settings save without any row, or with more than 100.</summary>
        public const string EventSettingsRange = "Select Between 1 And 100 Events To Save.";

        /// <summary>Validation: an Event Settings save naming the same event twice.</summary>
        public const string EventSettingsEventTwice = "An Event Can Be Saved Only Once.";

        /// <summary>A social share link was created.</summary>
        public const string ShareLinkCreated = "Share Link Created Successfully.";

        /// <summary>An e-mail share was stored (one link per address) while mail is off: no message left the server.</summary>
        public const string ShareMailOff = "Share Saved. Mail Is Off, So No Email Was Sent.";

        /// <summary>A donor's social or e-mail share of an event that only allows group sharing (legacy: the Facebook, Email and Twitter rows hidden).</summary>
        public const string ShareNotGlobal = "This Event Can Only Be Shared In Groups.";

        /// <summary>One answer for every link that is unknown, malformed or no longer valid, so a link cannot be probed.</summary>
        public const string ShareLinkInvalid = "This Link Is Not Valid Or Has Expired.";

        /// <summary>A link accepted: the referral recorded and the organisation joined.</summary>
        public const string ShareAccepted = "Invitation Accepted Successfully.";

        /// <summary>A link of an organisation whose Admin removed the caller's membership.</summary>
        public const string ShareMembershipRemoved = "You Are No Longer A Member Of This Organization, Please Contact Administrator.";

        /// <summary>An event shared in at least one new group (legacy "This event shared successfully in below groups").</summary>
        public const string ShareGroupsDone = "Event Shared Successfully.";

        /// <summary>A group share whose groups all had the event already (legacy "This event already shared in below groups").</summary>
        public const string ShareGroupsAlreadyShared = "This Event Is Already Shared In The Selected Groups.";

        /// <summary>Validation: a share link of a channel other than 1 Facebook or 2 Twitter.</summary>
        public const string ShareChannelInvalid = "Select A Valid Share Channel.";

        /// <summary>Validation: an e-mail share without an address, or with more than 10.</summary>
        public const string ShareEmailsRange = "Enter Between 1 And 10 Email Addresses.";

        /// <summary>Validation: an e-mail share naming the same address twice.</summary>
        public const string ShareEmailsDuplicate = "Each Email Address Can Be Entered Only Once.";

        /// <summary>Validation: an e-mail share without content.</summary>
        public const string ShareContentRequired = "Content Is Required.";

        /// <summary>Validation: an e-mail share content longer than 100 characters.</summary>
        public const string ShareContentTooLong = "Content Must Be At Most 100 Characters.";

        /// <summary>Validation: a group share without a group, or with more than 50.</summary>
        public const string ShareGroupsRange = "Select Between 1 And 50 Groups.";

        /// <summary>Validation: a group share naming the same group twice.</summary>
        public const string ShareGroupsDuplicate = "Each Group Can Be Selected Only Once.";

        /// <summary>Validation: a group share description longer than 500 characters.</summary>
        public const string ShareDescriptionTooLong = "Description Must Be At Most 500 Characters.";

        /// <summary>Validation: feedback without an organisation.</summary>
        public const string FeedbackOrganizationRequired = "Select An Organization.";

        /// <summary>Validation: a feedback event or a filter id that is not a positive id.</summary>
        public const string FeedbackEventInvalid = "Select A Valid Event.";

        /// <summary>Validation: a feedback type other than 1 to 3.</summary>
        public const string FeedbackTypeInvalid = "Select A Valid Feedback Type.";

        /// <summary>Validation: empty feedback.</summary>
        public const string FeedbackRequired = "Feedback Is Required.";

        /// <summary>Validation: feedback longer than 500 characters.</summary>
        public const string FeedbackTooLong = "Feedback Must Be At Most 500 Characters.";

        /// <summary>Validation: a reply without a feedback.</summary>
        public const string FeedbackSelectRequired = "Select A Feedback.";

        /// <summary>Validation: an empty reply.</summary>
        public const string FeedbackReplyRequired = "Reply Is Required.";

        /// <summary>Validation: a reply longer than 500 characters.</summary>
        public const string FeedbackReplyTooLong = "Reply Must Be At Most 500 Characters.";

        /// <summary>Validation: a donor filter that is not a positive id.</summary>
        public const string FeedbackDonorInvalid = "Select A Valid Donor.";

        /// <summary>Validation: the end date of a filter before its start date (legacy "End Date can not be less than Start Date."; the one date-range text of the app).</summary>
        public const string FeedbackEndDateBeforeStart = "End Date Cannot Be Less Than Start Date.";

        /// <summary>A reply was saved (legacy text).</summary>
        public const string FeedbackReplied = "Replied Successfully.";

        /// <summary>The feedback has a reply already (one reply per feedback).</summary>
        public const string FeedbackAlreadyReplied = "This Feedback Is Already Replied.";

        /// <summary>Validation: a survey without a title.</summary>
        public const string SurveyTitleRequired = "Survey Title Is Required.";

        /// <summary>Validation: a survey title longer than 100 characters.</summary>
        public const string SurveyTitleTooLong = "Survey Title Must Be At Most 100 Characters.";

        /// <summary>Validation: a survey id that is missing (0).</summary>
        public const string SurveySelectRequired = "Select A Survey.";

        /// <summary>Validation: a survey without a question.</summary>
        public const string SurveyQuestionsRequired = "Add At Least One Question.";

        /// <summary>Validation: a survey with more than 50 questions.</summary>
        public const string SurveyQuestionsTooMany = "A Survey Can Have At Most 50 Questions.";

        /// <summary>Validation: an empty question.</summary>
        public const string SurveyQuestionRequired = "Question Is Required.";

        /// <summary>Validation: a question longer than 200 characters.</summary>
        public const string SurveyQuestionTooLong = "Question Must Be At Most 200 Characters.";

        /// <summary>Validation: a question type other than 1 to 3.</summary>
        public const string SurveyQuestionTypeInvalid = "Select A Valid Question Type.";

        /// <summary>Validation: the same saved question twice in one survey.</summary>
        public const string SurveyQuestionDuplicate = "Each Question Can Be Entered Only Once.";

        /// <summary>Validation: a choice question with fewer than 2 or more than 4 options.</summary>
        public const string SurveyOptionsRange = "Enter Between 2 And 4 Options.";

        /// <summary>Validation: an empty option.</summary>
        public const string SurveyOptionRequired = "Option Is Required.";

        /// <summary>Validation: an option longer than 100 characters.</summary>
        public const string SurveyOptionTooLong = "Option Must Be At Most 100 Characters.";

        /// <summary>Validation: two options of a question that match ignoring case (legacy "This option already exist.").</summary>
        public const string SurveyOptionDuplicate = "Each Option Can Be Entered Only Once.";

        /// <summary>Validation: a Textbox question with options.</summary>
        public const string SurveyTextboxNoOptions = "A Textbox Question Has No Options.";

        /// <summary>Another live survey of the organisation has the title (legacy "Already Exist Survey Title.").</summary>
        public const string SurveyTitleExists = "Survey Title Already Exists.";

        /// <summary>The event has a live survey already.</summary>
        public const string SurveyEventHasSurvey = "This Event Already Has A Survey.";

        /// <summary>The default survey exists already.</summary>
        public const string SurveyDefaultExists = "The Default Survey Already Exists.";

        /// <summary>A survey with answers cannot be deleted (the legacy page note, now enforced on the server).</summary>
        public const string SurveyAnswered = "Surveys Once Responded Cannot Be Deleted.";

        /// <summary>Validation: the survey settings must enable exactly one kind (legacy "enable any one.").</summary>
        public const string SurveySettingExactlyOne = "Enable Exactly One Survey Type.";

        /// <summary>Validation: an answer save without an answer (legacy "Please answer any one question.").</summary>
        public const string SurveyAnswersRequired = "Answer At Least One Question.";

        /// <summary>Validation: the same question answered twice in one save.</summary>
        public const string SurveyAnswerQuestionDuplicate = "Each Question Can Be Answered Only Once.";

        /// <summary>Validation: a text answer longer than 100 characters.</summary>
        public const string SurveyAnswerTooLong = "Answer Must Be At Most 100 Characters.";

        /// <summary>Validation: the same option chosen twice in one answer.</summary>
        public const string SurveyOptionSelectedTwice = "Each Option Can Be Selected Only Once.";

        /// <summary>A single-choice question answered with more than one option.</summary>
        public const string SurveySingleOption = "Select One Option.";

        /// <summary>A choice question answered without an option, or a text question answered with options.</summary>
        public const string SurveyAnswerMismatch = "The Answers Do Not Match The Questions.";

        /// <summary>The donor answered the survey for this event already (one response per donor, survey and event).</summary>
        public const string SurveyAlreadyAnswered = "You Have Already Answered This Survey.";

        /// <summary>Validation: an option id that is not a positive id.</summary>
        public const string SurveyOptionInvalid = "Select A Valid Option.";

        /// <summary>Validation: a question filter that is not a positive id.</summary>
        public const string SurveyQuestionInvalid = "Select A Valid Question.";

        /// <summary>Validation: an option filter without a question, or not a positive id.</summary>
        public const string SurveyOptionFilterInvalid = "Select A Question Before An Option.";

        /// <summary>Validation: a survey share without a donor or a group.</summary>
        public const string SurveyShareRecipientsRequired = "Select At Least One Donor Or Group.";

        /// <summary>Validation: a survey share with more than 100 donors.</summary>
        public const string SurveyShareDonorsTooMany = "Select At Most 100 Donors.";

        /// <summary>Validation: a survey share with more than 50 groups.</summary>
        public const string SurveyShareGroupsTooMany = "Select At Most 50 Groups.";

        /// <summary>Validation: a survey share naming the same donor twice.</summary>
        public const string SurveyShareDonorDuplicate = "Each Donor Can Be Selected Only Once.";

        /// <summary>A survey was shared with at least one new recipient; mail is off.</summary>
        public const string SurveyShared = "Survey Shared. Mail Is Off, So No Email Was Sent.";

        /// <summary>Every selected recipient had the survey already.</summary>
        public const string SurveyAlreadyShared = "This Survey Is Already Shared With The Selected Donors.";

        /// <summary>Validation: a report end date before its start date (the one date-range text of the app).</summary>
        public const string ReportDateRangeInvalid = "End Date Cannot Be Less Than Start Date.";

        /// <summary>Validation: a report sortBy that is not in the list of the action.</summary>
        public const string ReportSortInvalid = "Select A Valid Sort.";

        /// <summary>Validation: a Donor List donor status other than 0 Active or 1 Inactive.</summary>
        public const string ReportDonorStatusInvalid = "Select A Valid Donor Status.";

        /// <summary>Validation: a negative range bound, or a from above its to (events, amount, association).</summary>
        public const string ReportRangeInvalid = "Select A Valid Range.";

        /// <summary>Validation: an event status filter outside 1 to 4.</summary>
        public const string ReportEventStatusInvalid = "Select A Valid Event Status.";

        /// <summary>Validation: a category filter that is not a valid id.</summary>
        public const string ReportCategoryInvalid = "Select A Valid Category.";

        /// <summary>Validation: Donation By Family without a family group.</summary>
        public const string ReportFamilyGroupRequired = "Select A Family Group.";

        /// <summary>Validation: Donation By Individuals without a donor.</summary>
        public const string ReportDonorRequired = "Select A Donor.";

        /// <summary>Validation: a Donor Groups group filter that is not a positive id.</summary>
        public const string ReportGroupInvalid = "Select A Valid Group.";

        /// <summary>An export of more rows than the cap (10,000).</summary>
        public const string ReportTooManyRows = "Too Many Rows To Export. Narrow The Filters.";

        /// <summary>A client address made too many calls to an anonymous or credential endpoint in one minute (phase 8 security review).</summary>
        public const string TooManyRequests = "Too Many Requests. Try Again In A Minute.";
    }

    /// <summary>
    /// Log templates written by the Donor service (named placeholders, used with AppLogger).
    /// </summary>
    public static class DonorLogMessages
    {
        /// <summary>The sign-in failed with an exception.</summary>
        public const string SignInFailed = "Donor sign-in failed.";

        /// <summary>A sign-in from the CFR app hub failed with an exception.</summary>
        public const string LaunchSignInFailed = "Donor sign-in from a CFR launch failed.";

        /// <summary>The session could not be read.</summary>
        public const string GetSessionFailed = "Reading the Donor session of user {UserId} failed.";

        /// <summary>The organisation choice failed with an exception.</summary>
        public const string SelectOrganizationFailed = "Choosing organisation {OrganizationId} for user {UserId} failed.";

        /// <summary>The role switch failed with an exception.</summary>
        public const string SwitchRoleFailed = "Switching the role of user {UserId} failed.";

        /// <summary>The password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Changing the password of user {UserId} failed.";

        /// <summary>The access check failed with an exception.</summary>
        public const string AccessCheckFailed = "The Donor access check of user {UserId} failed.";

        /// <summary>A guarded action was refused.</summary>
        public const string AccessDenied = "Donor access denied: user {UserId}, role {RoleId}, organisation {OrganizationId}.";

        /// <summary>The forgot-password flow failed with an exception.</summary>
        public const string ForgotPasswordFailed = "The Donor forgot-password request failed.";

        /// <summary>The reset URL setting is empty, so no link can be built.</summary>
        public const string PasswordResetUrlMissing = "PasswordReset:ResetUrl is not configured; no reset link was built.";

        /// <summary>The reset mail was not sent (mail is off or not configured): the flow logs that it would send.</summary>
        public const string PasswordResetMailNotSent = "A password reset mail for user {UserId} would be sent, but mail is off.";

        /// <summary>Development only: the reset link, so the flow can be tried without mail.</summary>
        public const string PasswordResetLinkDevelopment = "Development only: password reset link for user {UserId}: {ResetLink}";

        /// <summary>The reset mail failed with an exception.</summary>
        public const string PasswordResetMailFailed = "Sending the password reset mail to user {UserId} failed.";

        /// <summary>A reset was refused (unknown, used or expired token).</summary>
        public const string ResetTokenRefused = "A Donor password reset was refused: the token is unknown, used or expired.";

        /// <summary>The reset failed with an exception.</summary>
        public const string ResetPasswordFailed = "The Donor password reset failed.";

        /// <summary>The organisation list of the sign-up failed with an exception.</summary>
        public const string GetOrganizationsFailed = "Reading the organisations open for sign-up failed.";

        /// <summary>The e-mail check of the sign-up failed with an exception.</summary>
        public const string CheckEmailFailed = "The sign-up e-mail check for organisation {OrganizationId} failed.";

        /// <summary>The sign-up failed with an exception.</summary>
        public const string SignUpFailed = "The sign-up to organisation {OrganizationId} failed.";

        /// <summary>A sign-up created or joined an account.</summary>
        public const string SignedUp = "Sign-up to organisation {OrganizationId} succeeded with outcome {Outcome}.";

        /// <summary>A look-up list could not be read.</summary>
        public const string GetLookupFailed = "Reading the Donor look-up list {List} failed.";

        /// <summary>The organisation list or access rights could not be read.</summary>
        public const string GetOrganizationsListFailed = "Reading the organisation list failed.";

        /// <summary>One organisation could not be read.</summary>
        public const string GetOrganizationFailed = "Reading organisation {OrganizationId} failed.";

        /// <summary>An organisation create or update failed with an exception.</summary>
        public const string SaveOrganizationFailed = "Saving organisation {OrganizationId} failed.";

        /// <summary>The organisation access rights could not be saved.</summary>
        public const string SaveOrganizationAccessFailed = "Saving the organisation access rights failed.";

        /// <summary>A logo upload or download failed with an exception.</summary>
        public const string LogoFailed = "The logo of organisation {OrganizationId} failed.";

        /// <summary>A stored logo file is not in the folder.</summary>
        public const string LogoFileMissing = "The logo file of organisation {OrganizationId} is missing.";

        /// <summary>The Acutis logo of an organisation could not be read; Donor's own logo is used.</summary>
        public const string AcutisLogoFailed = "The Acutis logo of organisation {OrganizationId} could not be read; the Donor logo is used.";

        /// <summary>A replaced or orphan file could not be deleted.</summary>
        public const string FileCleanupFailed = "Deleting the file {FileName} failed.";

        /// <summary>A donor list (donors, groups, members, rights) could not be read.</summary>
        public const string GetDonorsFailed = "Reading a donor list of organisation {OrganizationId} failed.";

        /// <summary>One donor could not be read.</summary>
        public const string GetDonorFailed = "Reading donor {DonorId} of organisation {OrganizationId} failed.";

        /// <summary>A donor write failed with an exception.</summary>
        public const string SaveDonorFailed = "Saving donor {DonorId} of organisation {OrganizationId} failed.";

        /// <summary>The donor access rights could not be saved.</summary>
        public const string SaveDonorRightsFailed = "Saving the donor access rights of organisation {OrganizationId} failed.";

        /// <summary>A photo upload or download failed with an exception.</summary>
        public const string PhotoFailed = "The photo of user {UserId} failed.";

        /// <summary>A stored photo file is not in the folder (9 legacy names have no file).</summary>
        public const string PhotoFileMissing = "The photo file of user {UserId} is missing.";

        /// <summary>The signed-in user's profile could not be read or saved.</summary>
        public const string ProfileFailed = "The profile of user {UserId} failed.";

        /// <summary>A group list or a group of the signed-in donor could not be read.</summary>
        public const string GetGroupsFailed = "Reading the groups of user {UserId} failed.";

        /// <summary>A group write of the signed-in donor failed.</summary>
        public const string SaveGroupFailed = "Saving group {GroupId} for user {UserId} failed.";

        /// <summary>The organisation view of the signed-in donor could not be read.</summary>
        public const string GetMembershipsFailed = "Reading the organisations of user {UserId} failed.";

        /// <summary>The answer to an organisation invitation failed.</summary>
        public const string SaveMembershipFailed = "Answering membership {MembershipId} of user {UserId} failed.";

        /// <summary>The subscriptions of the signed-in donor could not be read.</summary>
        public const string GetSubscriptionsFailed = "Reading the subscriptions of user {UserId} failed.";

        /// <summary>A subscription change of the signed-in donor failed.</summary>
        public const string SaveSubscriptionFailed = "Saving a subscription of user {UserId} failed.";

        /// <summary>A step of the donor import failed.</summary>
        public const string ImportFailed = "The donor import of organisation {OrganizationId} failed.";

        /// <summary>The revert list or the revert of the last import failed.</summary>
        public const string RevertFailed = "The revert of the last import of organisation {OrganizationId} failed.";

        /// <summary>An event list, picker or event could not be read.</summary>
        public const string GetEventsFailed = "Reading the events of organisation {OrganizationId} failed.";

        /// <summary>An event write failed with an exception.</summary>
        public const string SaveEventFailed = "Saving event {EventId} of organisation {OrganizationId} failed.";

        /// <summary>An event image upload, download or delete failed with an exception.</summary>
        public const string EventImageFailed = "An image of event {EventId} failed.";

        /// <summary>A stored event image file is not in the folder.</summary>
        public const string EventImageFileMissing = "The image file {ImageId} of event {EventId} is missing.";

        /// <summary>A category list, picker or category could not be read.</summary>
        public const string GetCategoriesFailed = "Reading the categories of organisation {OrganizationId} failed.";

        /// <summary>A category write failed with an exception.</summary>
        public const string SaveCategoryFailed = "Saving category {CategoryId} of organisation {OrganizationId} failed.";

        /// <summary>An in-hand form list, group member list or item list could not be read.</summary>
        public const string GetInHandFormFailed = "Reading the in-hand form lists of organisation {OrganizationId} failed.";

        /// <summary>An in-hand save failed with an exception (nothing was saved).</summary>
        public const string SaveInHandFailed = "Saving an in-hand donation of organisation {OrganizationId} failed.";

        /// <summary>A donation list, history, single donor or group donations read failed.</summary>
        public const string GetDonationsFailed = "Reading the donations of organisation {OrganizationId} failed.";

        /// <summary>A cheque approve or reject failed with an exception.</summary>
        public const string ChequeStatusFailed = "Changing the status of cheque {ChequeId} of organisation {OrganizationId} failed.";

        /// <summary>A read of the signed-in donor's pledges, event picker or pledge form failed.</summary>
        public const string GetCommitmentsFailed = "Reading the pledges of user {UserId} failed.";

        /// <summary>A pledge save or delete of the signed-in donor failed with an exception (nothing was saved).</summary>
        public const string SaveCommitmentFailed = "Saving or deleting a pledge of user {UserId} failed.";

        /// <summary>A pledges list, pledge status or confirmation load of the Admin failed.</summary>
        public const string GetPledgesFailed = "Reading the pledges of organisation {OrganizationId} failed.";

        /// <summary>A pledge confirmation failed with an exception (nothing was saved).</summary>
        public const string ConfirmPledgeFailed = "Confirming pledges of event {EventId} of organisation {OrganizationId} failed.";

        /// <summary>A Make Donation form could not be read.</summary>
        public const string GetDonationFormFailed = "Reading the Make Donation form of user {UserId} failed.";

        /// <summary>A donation save or its payment failed with an exception (a one-time donation then stays Pending).</summary>
        public const string SaveDonationFailed = "Saving a donation of user {UserId} failed.";

        /// <summary>The payment procedure refused the gateway result of a donation the API had just saved.</summary>
        public const string PaymentApplyRefused = "The payment result of donation {DonationId} was refused with outcome {Outcome}.";

        /// <summary>A MattMoney webhook update could not be recorded (the body is not logged: it carries payer details and the OrgKey).</summary>
        public const string PaymentWebhookFailed = "Recording the payment webhook of reference {ProviderReference} failed.";

        /// <summary>A webhook whose Custom1 is not the OrgKey of the payment's organisation was refused (never applied).</summary>
        public const string PaymentWebhookKeyRefused = "A payment webhook of reference {ProviderReference} for organisation {OrganizationId} carried another organisation key.";

        /// <summary>A webhook for a reference Donor does not know yet (answered 503 so MattMoney retries).</summary>
        public const string PaymentWebhookUnknown = "A payment webhook of reference {ProviderReference} matched no payment.";

        /// <summary>A MattMoney call failed at the transport or answered a non-success HTTP status (no key, token, card data or body logged).</summary>
        public const string MattMoneyCallFailed = "The MattMoney call {Operation} for organisation {OrganizationId} failed with HTTP status {StatusCode}.";

        /// <summary>MattMoney declined or refused a call (statusCode 1 or 2); its statusMessage carries no card data.</summary>
        public const string MattMoneyRefused = "MattMoney refused {Operation} for organisation {OrganizationId} with status code {ResultCode}: {ResultDetail}";

        /// <summary>An organisation has no usable MattMoney key (none saved, or the key cannot be decrypted with the configured passphrase).</summary>
        public const string MattMoneyKeyMissing = "Organisation {OrganizationId} has no usable MattMoney key.";

        /// <summary>Reading the saved methods of a donor failed.</summary>
        public const string PaymentMethodsFailed = "Reading the payment methods of user {UserId} failed.";

        /// <summary>Saving, changing or deleting a saved method failed.</summary>
        public const string PaymentMethodSaveFailed = "Saving a payment method of user {UserId} failed.";

        /// <summary>Reading or saving the Payment Settings of an organisation failed.</summary>
        public const string PaymentSettingsFailed = "The payment settings of organisation {OrganizationId} could not be read or saved.";

        /// <summary>A void or refund of an Admin failed.</summary>
        public const string PaymentReversalFailed = "The reversal {Kind} of donation {DonationId} failed.";

        /// <summary>The summary of one run of the daily job of the automatic instalments.</summary>
        public const string RecurringChargeRun = "The recurring charge run claimed {Claimed}, charged {Charged} and failed {Failed} instalments.";

        /// <summary>One instalment of the daily job could not be charged or applied (it is retried the next day).</summary>
        public const string RecurringChargeItemFailed = "Charging instalment {DonationId} failed.";

        /// <summary>A run of the daily job failed.</summary>
        public const string RecurringChargeRunFailed = "The recurring charge run failed.";

        /// <summary>A schedule or money pledge could not be read for edit.</summary>
        public const string GetScheduleFailed = "Reading a schedule for edit of user {UserId} failed.";

        /// <summary>A schedule or money pledge update (or its payment) failed with an exception.</summary>
        public const string UpdateScheduleFailed = "Updating a schedule of user {UserId} failed.";

        /// <summary>A Stop Recurring failed.</summary>
        public const string StopScheduleFailed = "Stopping a schedule of user {UserId} failed.";

        /// <summary>A My Giving list could not be read.</summary>
        public const string GetMyGivingFailed = "Reading My Giving of user {UserId} failed.";

        /// <summary>The Failed Donations list could not be read.</summary>
        public const string GetFailedDonationsFailed = "Reading the failed donations of user {UserId} failed.";

        /// <summary>The wishlist or its count could not be read.</summary>
        public const string GetWishlistFailed = "Reading the wishlist of user {UserId} failed.";

        /// <summary>A wishlist add or remove failed.</summary>
        public const string SaveWishlistFailed = "Changing the wishlist of user {UserId} failed.";

        /// <summary>A wishlist payment failed with an exception (rows already charged keep their result).</summary>
        public const string PayWishlistFailed = "Paying the wishlist of user {UserId} failed.";

        /// <summary>The save of a wishlist payment row was refused by the procedure (the row is reported as not saved; nothing was charged).</summary>
        public const string WishlistRowRefused = "The wishlist payment row of event {EventId} was refused with outcome {Outcome}.";

        /// <summary>The donor event cards could not be read.</summary>
        public const string GetDonorEventsFailed = "Reading the event cards of user {UserId} failed.";

        /// <summary>The details of an event could not be read.</summary>
        public const string GetDonorEventDetailsFailed = "Reading the details of event {EventId} for user {UserId} failed.";

        /// <summary>The upcoming events could not be read.</summary>
        public const string GetUpcomingEventsFailed = "Reading the upcoming events of organisation {OrganizationId} failed.";

        /// <summary>The Event Settings list could not be read.</summary>
        public const string GetEventSettingsFailed = "Reading the event settings of organisation {OrganizationId} failed.";

        /// <summary>An Event Settings save failed with an exception.</summary>
        public const string SaveEventSettingsFailed = "Saving the event settings of organisation {OrganizationId} failed.";

        /// <summary>A share (link, e-mail or group) failed with an exception.</summary>
        public const string ShareEventFailed = "Sharing event {EventId} by user {UserId} failed.";

        /// <summary>An e-mail share was stored while mail is off: the number of messages and the sharer only, never an address or a token.</summary>
        public const string ShareMailNotSent = "{Count} share mails of user {UserId} would be sent, but mail is off.";

        /// <summary>The group picker or the Shared Events list could not be read.</summary>
        public const string GetSharedEventsFailed = "Reading the shared events of user {UserId} failed.";

        /// <summary>A share link could not be resolved (anonymous; never the token).</summary>
        public const string ResolveShareFailed = "Resolving a share link failed.";

        /// <summary>A share link could not be accepted (never the token).</summary>
        public const string AcceptShareFailed = "Accepting a share link by user {UserId} failed.";

        /// <summary>A tree event picker could not be read.</summary>
        public const string GetTreeEventsFailed = "Reading the tree events of user {UserId} failed.";

        /// <summary>A tree of an event could not be read.</summary>
        public const string GetEventTreeFailed = "Reading the tree of event {EventId} for user {UserId} failed.";

        /// <summary>A feedback read or write failed with an exception.</summary>
        public const string FeedbackFailed = "A feedback action of user {UserId} in organisation {OrganizationId} failed.";

        /// <summary>A survey read or write of the builder failed with an exception.</summary>
        public const string SurveyFailed = "A survey action on survey {SurveyId} by user {UserId} failed.";

        /// <summary>A stored survey image file is not in the folder.</summary>
        public const string SurveyImageFileMissing = "The image file of survey {SurveyId} is missing.";

        /// <summary>The survey settings could not be read or saved.</summary>
        public const string SurveySettingFailed = "The survey settings of organisation {OrganizationId} failed.";

        /// <summary>A survey answer read or save failed with an exception.</summary>
        public const string SurveyAnswerFailed = "A survey answer action on survey {SurveyId} for event {EventId} by user {UserId} failed.";

        /// <summary>A survey report read or export failed with an exception.</summary>
        public const string SurveyReportFailed = "A survey report on survey {SurveyId} by user {UserId} failed.";

        /// <summary>A survey share read or save failed with an exception.</summary>
        public const string SurveyShareFailed = "Sharing survey {SurveyId} by user {UserId} failed.";

        /// <summary>A survey share was stored while mail is off: the number of messages and the sharer only, never an address or a token.</summary>
        public const string SurveyShareMailNotSent = "{Count} survey share mails of user {UserId} would be sent, but mail is off.";

        /// <summary>A survey share link could not be resolved (anonymous; never the token).</summary>
        public const string ResolveSurveyShareFailed = "Resolving a survey share link failed.";

        /// <summary>A survey share link could not be opened (never the token).</summary>
        public const string OpenSurveyShareFailed = "Opening a survey share link by user {UserId} failed.";

        /// <summary>A report read or export failed with an exception.</summary>
        public const string ReportFailed = "The {Report} report of user {UserId} in organisation {OrganizationId} failed.";

        /// <summary>A dashboard or notification read failed with an exception.</summary>
        public const string DashboardFailed = "The {Dashboard} dashboard of user {UserId} in organisation {OrganizationId} failed.";
    }
}
