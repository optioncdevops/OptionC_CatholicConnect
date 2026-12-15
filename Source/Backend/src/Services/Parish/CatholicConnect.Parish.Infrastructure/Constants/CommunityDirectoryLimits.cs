namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Community Directory (Parish.usp_CommunityDirectory_Get, scripts 860 and 863; Parish.DirectoryContact column sizes, script 868).
    /// </summary>
    public static class CommunityDirectoryLimits
    {
        /// <summary>The letter filter of the families list: one letter A to Z (@Letter nchar(1)).</summary>
        public const string LetterPattern = @"^[A-Za-z]$";

        /// <summary>The longest topic of "Who to contact for..." (Parish.DirectoryContact.Topic nvarchar(100), script 868).</summary>
        public const int ContactTopicMaxLength = 100;

        /// <summary>The longest contact name (Parish.DirectoryContact.ContactName nvarchar(150)).</summary>
        public const int ContactNameMaxLength = 150;

        /// <summary>The longest phone text (Parish.DirectoryContact.Phone nvarchar(50)).</summary>
        public const int ContactPhoneMaxLength = 50;

        /// <summary>The longest e-mail address (Parish.DirectoryContact.Email nvarchar(255)).</summary>
        public const int ContactEmailMaxLength = 255;

        /// <summary>The highest display order (CK_DirectoryContact_SortOrder: 0 to 999).</summary>
        public const int ContactSortOrderMax = 999;

        /// <summary>The longest note of an "I'm Interested" (Parish.MinistryInterest.Note nvarchar(1000), script 880).</summary>
        public const int InterestNoteMaxLength = 1000;
    }
}
