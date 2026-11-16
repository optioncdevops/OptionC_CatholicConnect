namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Diocese-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// None yet: every outcome of the Diocese service maps to a shared code (409 for a duplicate, 422 for a rule, 403 for a right).
    /// </summary>
    public static class DioceseErrorCodes
    {
    }

    /// <summary>
    /// Diocese-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// Title Case, a complete sentence ending with a period (backend-api-standards rule 0.27).
    /// </summary>
    public static class DioceseMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The transfer id of a sign-in-as request is missing.</summary>
        public const string TransferIdRequired = "Transfer Id Is Required.";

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

        /// <summary>A person chosen on the diocese form is not an active member of the diocese with the expected role.</summary>
        public const string DiocesePersonInvalid = "The Selected Bishop, Secretary, Vicar General Or Administrator Is Not Valid For This Diocese.";

        /// <summary>Another diocese already has the name typed on the diocese form.</summary>
        public const string DioceseNameExists = "A Diocese With This Name Already Exists.";

        /// <summary>The state does not belong to the country.</summary>
        public const string StateNotInCountry = "The Selected State Does Not Belong To The Selected Country.";

        /// <summary>A vicariate with the same code exists in the diocese.</summary>
        public const string VicariateCodeExists = "A Vicariate With This Id Already Exists.";

        /// <summary>A vicariate with the same name exists in the diocese.</summary>
        public const string VicariateNameExists = "A Vicariate With This Name Already Exists.";

        /// <summary>A vicariate with the same e-mail exists in the diocese.</summary>
        public const string VicariateEmailExists = "A Vicariate With This Email Already Exists.";

        /// <summary>The vicar chosen is not an active pastor of the diocese.</summary>
        public const string VicarInvalid = "The Selected Vicar General Is Not An Active Pastor Of This Diocese.";

        /// <summary>The vicariate code is required because the diocese does not generate codes.</summary>
        public const string VicariateCodeRequired = "Id Is Required.";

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

        /// <summary>Validation: diocese name missing.</summary>
        public const string DioceseNameRequired = "Diocese Name Is Required.";

        /// <summary>Validation: diocese name too long.</summary>
        public const string DioceseNameTooLong = "Diocese Name Is Too Long.";

        /// <summary>Validation: motto too long.</summary>
        public const string MottoTooLong = "Motto Is Too Long.";

        /// <summary>Validation: start date missing.</summary>
        public const string StartDateRequired = "Start Date Is Required.";

        /// <summary>Validation: start date in the future.</summary>
        public const string StartDateInFuture = "Start Date Cannot Be In The Future.";

        /// <summary>Validation: establishment date missing.</summary>
        public const string EstablishmentDateRequired = "Establishment Date Is Required.";

        /// <summary>Validation: establishment date in the future.</summary>
        public const string EstablishmentDateInFuture = "Establishment Date Cannot Be In The Future.";

        /// <summary>Validation: establishment date before the start date.</summary>
        public const string EstablishmentDateBeforeStart = "Establishment Date Cannot Be Before The Start Date.";

        /// <summary>Validation: address line 1 missing.</summary>
        public const string AddressLine1Required = "Address Line 1 Is Required.";

        /// <summary>Validation: an address line too long.</summary>
        public const string AddressTooLong = "Address Is Too Long.";

        /// <summary>Validation: city missing.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>Validation: city too long.</summary>
        public const string CityTooLong = "City Is Too Long.";

        /// <summary>Validation: state missing.</summary>
        public const string StateRequired = "State Is Required.";

        /// <summary>Validation: country missing.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>Validation: zip code missing.</summary>
        public const string ZipCodeRequired = "Zip Code Is Required.";

        /// <summary>Validation: zip code not valid.</summary>
        public const string ZipCodeInvalid = "Enter A Valid Zip Code.";

        /// <summary>Validation: mobile number missing.</summary>
        public const string MobileRequired = "Mobile Number Is Required.";

        /// <summary>Validation: mobile number not valid.</summary>
        public const string MobileInvalid = "Please Enter Minimum 10 Digits.";

        /// <summary>Validation: landline not valid.</summary>
        public const string PhoneInvalid = "Phone (Landline) Must Have At Least 10 Digits.";

        /// <summary>Validation: fax not valid.</summary>
        public const string FaxInvalid = "Fax Must Contain Digits Only.";

        /// <summary>Validation: website not valid.</summary>
        public const string WebsiteInvalid = "Enter A Valid Website Address.";

        /// <summary>Validation: a person id is not a valid identifier.</summary>
        public const string PersonInvalid = "Select A Valid Person.";

        /// <summary>Validation: vicariate code too long.</summary>
        public const string VicariateCodeTooLong = "Id Is Too Long.";

        /// <summary>Validation: vicariate name missing.</summary>
        public const string VicariateNameRequired = "Name Is Required.";

        /// <summary>Validation: vicariate name too long.</summary>
        public const string VicariateNameTooLong = "Name Is Too Long.";

        /// <summary>Validation: vicar missing.</summary>
        public const string VicarRequired = "Vicar General Is Required.";

        /// <summary>Validation: vicariate identifier missing.</summary>
        public const string VicariateIdRequired = "Vicariate Is Required.";

        /// <summary>A vicariate used by parishes cannot be deleted (the legacy "Record referred").</summary>
        public const string VicariateInUse = "This Vicariate Is Used By Parishes And Cannot Be Deleted.";

        /// <summary>A parish or mission parish with the same code exists in the diocese.</summary>
        public const string ParishCodeExists = "A Parish Or Mission Parish With This Id Already Exists.";

        /// <summary>A parish or mission parish with the same e-mail exists.</summary>
        public const string ParishEmailExists = "A Parish Or Mission Parish With This Email Already Exists.";

        /// <summary>An account with the login e-mail of the parish administrator exists.</summary>
        public const string ParishAdminEmailExists = "An Account With This Login Email Already Exists.";

        /// <summary>A new parish administrator account needs a password.</summary>
        public const string ParishAdminPasswordRequired = "Password Is Required To Create The Parish Administrator.";

        /// <summary>The vicariate is not one of the diocese.</summary>
        public const string ParishVicariateInvalid = "The Selected Vicariate Is Not Valid For This Diocese.";

        /// <summary>The parish of a mission parish is not one of the diocese.</summary>
        public const string MainParishInvalid = "The Selected Parish Is Not Valid For This Diocese.";

        /// <summary>A parish with mission parishes cannot be deleted.</summary>
        public const string ParishHasMissionParishes = "This Parish Has Mission Parishes And Cannot Be Deleted.";

        /// <summary>A parish with live families of the Parish portal cannot be deleted.</summary>
        public const string ParishHasFamilies = "This Parish Has Families And Cannot Be Deleted.";

        /// <summary>A mission parish with live families of the Parish portal cannot be deleted.</summary>
        public const string MissionParishHasFamilies = "This Mission Parish Has Families And Cannot Be Deleted.";

        /// <summary>The parish or mission parish code is required because the diocese does not generate codes.</summary>
        public const string ParishCodeRequired = "Id Is Required.";

        /// <summary>The pastor or a priest of the clergy is not valid for the new parish.</summary>
        public const string ParishClergyInvalid = "The Selected Pastor, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish.";

        /// <summary>Validation: patron missing.</summary>
        public const string PatronRequired = "Patron Is Required.";

        /// <summary>Validation: patron too long.</summary>
        public const string PatronTooLong = "Patron Is Too Long.";

        /// <summary>Validation: name of a parish or mission parish missing.</summary>
        public const string NameRequired = "Name Is Required.";

        /// <summary>Validation: name too long.</summary>
        public const string NameTooLong = "Name Is Too Long.";

        /// <summary>Validation: code too long.</summary>
        public const string CodeTooLong = "Id Is Too Long.";

        /// <summary>Validation: a text field too long (website, landmark, address).</summary>
        public const string TextTooLong = "The Text Is Too Long.";

        /// <summary>Validation: the parish of a mission parish missing.</summary>
        public const string MainParishRequired = "Parish Is Required.";

        /// <summary>Validation: the parish to update missing.</summary>
        public const string ParishIdRequired = "Parish Is Required.";

        /// <summary>Validation: the mission parish to update missing.</summary>
        public const string MissionParishIdRequired = "Mission Parish Is Required.";

        /// <summary>Validation: first name of the administrator missing.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: last name of the administrator missing.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: a person name too long or with characters other than letters.</summary>
        public const string PersonNameInvalid = "Enter A Valid Name.";

        /// <summary>Validation: gender of the administrator missing.</summary>
        public const string GenderRequired = "Gender Is Required.";

        /// <summary>Validation: the same priest chosen twice in the clergy lists.</summary>
        public const string ClergyDuplicate = "A Priest Can Be Chosen Only Once.";
    }

    /// <summary>
    /// Log templates written by the Diocese service (named placeholders, AppLogger only).
    /// </summary>
    public static class DioceseLogMessages
    {
        /// <summary>Sign-in failed with an exception.</summary>
        public const string SignInFailed = "Error while signing in";

        /// <summary>A role switch failed with an exception.</summary>
        public const string SwitchRoleFailed = "Error while switching the role of user {UserId}";

        /// <summary>Loading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Error while loading the session of user {UserId}";

        /// <summary>A password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Error while changing the password of user {UserId}";

        /// <summary>Consuming a sign-in-as transfer failed with an exception.</summary>
        public const string ConsumeLoginTransferFailed = "Error while signing in with a sign-in transfer";

        /// <summary>A sign-in-as transfer was refused (unknown, used, expired, for another portal, or its account cannot sign in); neither the transfer id nor the reason is logged.</summary>
        public const string LoginTransferRefused = "A sign-in transfer was refused";

        /// <summary>A user signed in through a sign-in-as transfer (the audit line; the creator is in dbo.LoginTransfer).</summary>
        public const string LoginTransferSignedIn = "User {UserId} signed in through a sign-in transfer";

        /// <summary>The access check failed with an exception.</summary>
        public const string AccessCheckFailed = "Error while checking the access of user {UserId} to feature {FeatureId}";

        /// <summary>An action was refused for lack of rights.</summary>
        public const string AccessDenied = "User {UserId} with role {RoleId} was refused feature {FeatureId} (write {RequiresWrite})";

        /// <summary>Loading the diocese failed with an exception.</summary>
        public const string GetDioceseFailed = "Error while loading diocese {DioceseId}";

        /// <summary>Loading the diocese form lists failed with an exception.</summary>
        public const string GetDioceseOptionsFailed = "Error while loading the form lists of diocese {DioceseId}";

        /// <summary>Updating the diocese failed with an exception.</summary>
        public const string UpdateDioceseFailed = "Error while updating diocese {DioceseId}";

        /// <summary>Loading the vicariate list failed with an exception.</summary>
        public const string GetVicariatesFailed = "Error while loading the vicariates of diocese {DioceseId}";

        /// <summary>Loading a vicariate failed with an exception.</summary>
        public const string GetVicariateFailed = "Error while loading vicariate {VicariateId}";

        /// <summary>Loading the vicariate form lists failed with an exception.</summary>
        public const string GetVicariateOptionsFailed = "Error while loading the vicariate form lists of diocese {DioceseId}";

        /// <summary>Adding a vicariate failed with an exception.</summary>
        public const string SaveVicariateFailed = "Error while adding a vicariate to diocese {DioceseId}";

        /// <summary>Updating a vicariate failed with an exception.</summary>
        public const string UpdateVicariateFailed = "Error while updating vicariate {VicariateId}";

        /// <summary>Deleting a vicariate failed with an exception.</summary>
        public const string DeleteVicariateFailed = "Error while deleting vicariate {VicariateId}";

        /// <summary>Loading the parish list failed with an exception.</summary>
        public const string GetParishesFailed = "Error while loading the parishes of diocese {DioceseId}";

        /// <summary>Loading a parish failed with an exception.</summary>
        public const string GetParishFailed = "Error while loading parish {ParishId}";

        /// <summary>Loading the parish form lists failed with an exception.</summary>
        public const string GetParishOptionsFailed = "Error while loading the parish form lists of diocese {DioceseId}";

        /// <summary>Adding a parish failed with an exception.</summary>
        public const string SaveParishFailed = "Error while adding a parish to diocese {DioceseId}";

        /// <summary>Updating a parish failed with an exception.</summary>
        public const string UpdateParishFailed = "Error while updating parish {ParishId}";

        /// <summary>Deleting a parish failed with an exception.</summary>
        public const string DeleteParishFailed = "Error while deleting parish {ParishId}";

        /// <summary>Loading the mission parish list failed with an exception.</summary>
        public const string GetMissionParishesFailed = "Error while loading the mission parishes of diocese {DioceseId}";

        /// <summary>Loading a mission parish failed with an exception.</summary>
        public const string GetMissionParishFailed = "Error while loading mission parish {MissionParishId}";

        /// <summary>Loading the mission parish form lists failed with an exception.</summary>
        public const string GetMissionParishOptionsFailed = "Error while loading the mission parish form lists of diocese {DioceseId}";

        /// <summary>Adding a mission parish failed with an exception.</summary>
        public const string SaveMissionParishFailed = "Error while adding a mission parish to diocese {DioceseId}";

        /// <summary>Updating a mission parish failed with an exception.</summary>
        public const string UpdateMissionParishFailed = "Error while updating mission parish {MissionParishId}";

        /// <summary>Deleting a mission parish failed with an exception.</summary>
        public const string DeleteMissionParishFailed = "Error while deleting mission parish {MissionParishId}";
    }
}
