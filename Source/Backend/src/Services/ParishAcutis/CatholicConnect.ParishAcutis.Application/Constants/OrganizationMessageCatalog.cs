namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// User-facing texts of the organisation screens of the Acutis portal (the Donor and Event organisations, moved from the Donor SuperAdmin). They are Donor's texts word for
    /// word (DonorMessages), so the form answers as it did in Donor; they live in their own class because several names already exist in ParishAcutisMessages with the Acutis
    /// wording. Title Case sentences ending with a period (rule 0.27).
    /// </summary>
    public static class OrganizationMessages
    {
        /// <summary>The organisation name is empty.</summary>
        public const string NameRequired = "Organization Name Is Required.";

        /// <summary>The organisation name is longer than the column.</summary>
        public const string NameTooLong = "Organization Name Must Be At Most 250 Characters.";

        /// <summary>The address is empty.</summary>
        public const string AddressRequired = "Address Is Required.";

        /// <summary>The address is longer than the column.</summary>
        public const string AddressTooLong = "Address Must Be At Most 300 Characters.";

        /// <summary>The city is empty.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>The city is longer than the column.</summary>
        public const string CityTooLong = "City Must Be At Most 100 Characters.";

        /// <summary>The city holds a digit.</summary>
        public const string CityNoDigits = "City Cannot Contain Numbers.";

        /// <summary>The state is empty or not a two-letter abbreviation.</summary>
        public const string StateRequired = "State Is Required.";

        /// <summary>The zip code is empty.</summary>
        public const string ZipCodeRequired = "Zip Code Is Required.";

        /// <summary>The zip code is not 5 digits or ZIP+4.</summary>
        public const string ZipCodeInvalid = "Zip Code Must Be 5 Digits Or In The Format Of Zip+4.";

        /// <summary>The country is empty.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>The country is longer than the column.</summary>
        public const string CountryTooLong = "Country Must Be At Most 50 Characters.";

        /// <summary>The phone number is empty.</summary>
        public const string PhoneNumberRequired = "Phone Number Is Required.";

        /// <summary>The phone number is not 10 digits.</summary>
        public const string PhoneNumberInvalid = "Phone Number Must Be 10 Digits.";

        /// <summary>The fax number is empty.</summary>
        public const string FaxRequired = "Fax Is Required.";

        /// <summary>The fax number is not 10 digits.</summary>
        public const string FaxInvalid = "Fax Must Be 10 Digits.";

        /// <summary>The start date of the Donor licence is empty.</summary>
        public const string StartDateRequired = "Start Date Is Required.";

        /// <summary>The start date of a new organisation is before today.</summary>
        public const string StartDateInPast = "Start Date Cannot Be Before Today.";

        /// <summary>The end date of the Donor licence is empty.</summary>
        public const string EndDateRequired = "End Date Is Required.";

        /// <summary>The end date is before the start date.</summary>
        public const string EndDateBeforeStartDate = "End Date Cannot Be Less Than Start Date.";

        /// <summary>The e-mail is empty.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>The e-mail is longer than the column.</summary>
        public const string EmailTooLong = "Email Must Be At Most 50 Characters.";

        /// <summary>The e-mail is not an address.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>The Admin password is empty.</summary>
        public const string PasswordRequired = "Password Is Required.";

        /// <summary>The Admin password is too short.</summary>
        public const string PasswordTooShort = "Password Must Be At Least 8 Characters.";

        /// <summary>The Admin password is too long.</summary>
        public const string PasswordTooLong = "Password Must Be At Most 50 Characters.";

        /// <summary>The Admin password misses a kind of character.</summary>
        public const string PasswordWeak = "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of !@#$%&.";

        /// <summary>The organisation id is missing or not positive.</summary>
        public const string OrganizationRequired = "Organization Is Required.";

        /// <summary>The access-rights save has no row.</summary>
        public const string AccessItemsRequired = "Select At Least One Row To Save.";

        /// <summary>The access-rights save has more rows than one page.</summary>
        public const string AccessItemsTooMany = "At Most 100 Rows Can Be Saved At Once.";

        /// <summary>The access-rights save names an organisation twice.</summary>
        public const string AccessItemsDuplicate = "Each Row Can Be Saved Only Once.";

        /// <summary>Another organisation already has the e-mail (outcome 3).</summary>
        public const string EmailInUse = "This Email Is Already Used By Another Organization.";

        /// <summary>The state or the country is not in the lists (outcome 12).</summary>
        public const string LookupInvalid = "Select A Valid State And Country.";

        /// <summary>The MattMoney organisation id of the Payment Settings tab is not above 0.</summary>
        public const string ProviderOrganizationRequired = "MattMoney Organization Id Is Required.";

        /// <summary>The Organization Key is longer than the procedure parameter.</summary>
        public const string OrgKeyTooLong = "Organization Key Must Be At Most 200 Characters.";

        /// <summary>The Application Key is longer than MattMoney accepts.</summary>
        public const string AppKeyTooLong = "Application Key Must Be At Most 64 Characters.";

        /// <summary>MattMoney's health check refused the Organization Key entered on the Payment Settings tab.</summary>
        public const string OrgKeyNotAccepted = "The Organization Key Was Not Accepted By MattMoney.";

        /// <summary>The MattMoney organisation id already belongs to another organisation (outcome 3).</summary>
        public const string PaymentIdTaken = "The Payment Provider Id Belongs To Another Organization.";

        /// <summary>MattMoney:BaseUrl or MattMoney:OrgKeyEncryptionKey of this API is missing (a configuration fault).</summary>
        public const string PaymentSettingsIncomplete = "The MattMoney Settings Are Incomplete.";

        /// <summary>MattMoney could not be reached to check the Organization Key.</summary>
        public const string PaymentProviderUnavailable = "The Payment Provider Is Not Available. Please Try Again Later.";
    }
}
