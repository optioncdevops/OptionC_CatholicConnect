namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the donations of an event (decisions P8-4 and P8-5), shared by the validators and the repository; they equal the column sizes and checks of script 117.
    /// </summary>
    public static class DonationLimits
    {
        /// <summary>The longest donor name (Event.Donation.Name).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The smallest donation amount.</summary>
        public const decimal AmountMin = 0.01m;

        /// <summary>The largest donation amount (decimal(18,2) with CK 0.01 to 99,999,999.99).</summary>
        public const decimal AmountMax = 99999999.99m;

        /// <summary>The number of decimals of an amount.</summary>
        public const int AmountScale = 2;
    }
}
