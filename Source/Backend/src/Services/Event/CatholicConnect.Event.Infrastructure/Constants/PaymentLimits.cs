namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the online card payment of a booking (script 131 columns and MattMoney's card rules, the same as Donor). The lengths of the first two equal the columns of
    /// Event.BookingPayment; the validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class PaymentLimits
    {
        /// <summary>The longest provider reference (Event.BookingPayment.ProviderReference varchar(100)).</summary>
        public const int ReferenceMaxLength = 100;

        /// <summary>The longest provider result text (Event.BookingPayment.ResultDetails nvarchar(500)).</summary>
        public const int DetailsMaxLength = 500;

        /// <summary>The longest passphrase of the organisation keys (the @EncryptionKey parameter, nvarchar(128)).</summary>
        public const int EncryptionKeyMaxLength = 128;

        /// <summary>The card type American Express.</summary>
        public const int CardTypeAmex = 1;

        /// <summary>The card type Discover.</summary>
        public const int CardTypeDiscover = 2;

        /// <summary>The card type MasterCard.</summary>
        public const int CardTypeMasterCard = 3;

        /// <summary>The card type Visa.</summary>
        public const int CardTypeVisa = 4;

        /// <summary>The number of digits of an American Express card.</summary>
        public const int CardNumberAmexLength = 15;

        /// <summary>The number of digits of every other card.</summary>
        public const int CardNumberLength = 16;

        /// <summary>The shortest security code.</summary>
        public const int CvvMinLength = 3;

        /// <summary>The longest security code.</summary>
        public const int CvvMaxLength = 4;

        /// <summary>The longest name on the card that MattMoney accepts.</summary>
        public const int HolderNameMaxLength = 32;

        /// <summary>The first month of a year.</summary>
        public const int MonthMin = 1;

        /// <summary>The last month of a year.</summary>
        public const int MonthMax = 12;

        /// <summary>The last expiry year accepted.</summary>
        public const int ExpirationYearMax = 2099;

        /// <summary>The status code of MattMoney (and the result code the procedure stores) for an approved payment.</summary>
        public const int ResultCodeApproved = 0;
    }
}
