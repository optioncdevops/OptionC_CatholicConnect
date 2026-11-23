namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the mass requests (the columns of script 149 and the legacy forms). The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class MassRequestLimits
    {
        /// <summary>The longest first or last name of a requester (nvarchar(100), the member name size).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest e-mail (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest mobile number (nvarchar(20)).</summary>
        public const int MobileMaxLength = 20;

        /// <summary>The longest dedicated to text (nvarchar(100)).</summary>
        public const int DedicatedToMaxLength = 100;

        /// <summary>The longest intention (nvarchar(100)).</summary>
        public const int IntentionMaxLength = 100;

        /// <summary>The longest additional information (nvarchar(255)).</summary>
        public const int AdditionalInformationMaxLength = 255;

        /// <summary>The longest reason of a rejection (nvarchar(500), the legacy dialog limit).</summary>
        public const int ReasonMaxLength = 500;

        /// <summary>The precision of the amount recorded with an approval (decimal(18,2)).</summary>
        public const int AmountPrecision = 18;

        /// <summary>The scale of the amount recorded with an approval (decimal(18,2)).</summary>
        public const int AmountScale = 2;
    }
}
