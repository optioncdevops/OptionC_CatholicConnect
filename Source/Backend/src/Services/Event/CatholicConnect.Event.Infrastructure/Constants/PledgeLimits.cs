namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the donation pledges a visitor makes on the public event page (script 141, Event.DonationPledge), shared by the validator and the repository; they equal the column
    /// sizes and the check of the script. The largest amount is the organiser form's (DonationLimits.AmountMax); the smallest is one whole unit of the currency.
    /// </summary>
    public static class PledgeLimits
    {
        /// <summary>The longest first or last name (nvarchar(50)).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The longest e-mail address (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest message (nvarchar(500)).</summary>
        public const int MessageMaxLength = 500;

        /// <summary>The smallest pledge amount (CK_DonationPledge_Amount).</summary>
        public const decimal AmountMin = 1.00m;

        /// <summary>The largest pledge amount: the one of the organiser form.</summary>
        public const decimal AmountMax = DonationLimits.AmountMax;

        /// <summary>The number of decimals of an amount.</summary>
        public const int AmountScale = DonationLimits.AmountScale;

        /// <summary>The minutes during which the same e-mail address cannot pledge to the same event again (the procedure's default, sent explicitly).</summary>
        public const int CooldownMinutes = 60;

        /// <summary>The most pledges one event takes in an hour, whoever makes them (the procedure's default, sent explicitly).</summary>
        public const int MaxPerHour = 100;

        /// <summary>The characters a first or last name may hold: letters, spaces, apostrophes, hyphens and periods; no markup.</summary>
        public const string NamePattern = @"^[\p{L}\p{M} '\-\.]+$";

        /// <summary>The characters a message must not hold: no angle brackets, so no markup or script can be stored.</summary>
        public const string MessagePattern = @"^[^<>]*$";
    }
}
