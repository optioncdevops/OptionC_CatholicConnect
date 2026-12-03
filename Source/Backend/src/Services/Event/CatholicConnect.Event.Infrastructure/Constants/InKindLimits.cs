namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the in-kind gift items and the donor gifts of an event (decisions P8-6 and P8-8), shared by the validators and the repository; they equal the column
    /// sizes and checks of script 117.
    /// </summary>
    public static class InKindLimits
    {
        /// <summary>The longest item name (Event.InKindItem.Name).</summary>
        public const int ItemNameMaxLength = 50;

        /// <summary>The smallest required quantity of an item (QA defect D39: an item needs a target of at least 1).</summary>
        public const int RequiredQuantityMin = 1;

        /// <summary>The largest required quantity of an item (the legacy limit of 5 digits).</summary>
        public const int RequiredQuantityMax = 99999;

        /// <summary>The longest donor name of a gift (Event.InKindGift.DonorName).</summary>
        public const int DonorNameMaxLength = 100;

        /// <summary>The longest donor role of a gift (Event.InKindGift.DonorRole).</summary>
        public const int DonorRoleMaxLength = 50;

        /// <summary>The smallest quantity of a gift.</summary>
        public const int GiftQuantityMin = 1;

        /// <summary>The largest quantity of a gift.</summary>
        public const int GiftQuantityMax = 99999;
    }
}
