namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the blogs and forums (Parish.Post, Parish.PostTagLink and Parish.PostComment, script 095, decision P59): the title, the media link, the
    /// content, the tags of a post, the JPEG or PNG image of a blog post of at most 2 MB (the signatures and extensions are those of the banner images,
    /// ParishSettingLimits), the comment and the sort keys of the list. The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class PostLimits
    {
        /// <summary>The longest title (nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest media link (nvarchar(250)).</summary>
        public const int MediaLinkMaxLength = 250;

        /// <summary>The longest content accepted (the column is nvarchar(max); the request is bounded).</summary>
        public const int ContentMaxLength = 5000;

        /// <summary>The most tags one post may carry.</summary>
        public const int TagsMax = 20;

        /// <summary>The largest image of a blog post accepted, in bytes (2 MB).</summary>
        public const int MaxImageBytes = 2_097_152;

        /// <summary>The longest original file name stored with an image (nvarchar(255)).</summary>
        public const int OriginalFileNameMaxLength = 255;

        /// <summary>The longest stored file name of an image (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The longest comment (nvarchar(500)).</summary>
        public const int CommentMaxLength = 500;

        /// <summary>The sort key of the post date (the default, latest first).</summary>
        public const string SortByPostDate = "postDate";

        /// <summary>The sort key of the title.</summary>
        public const string SortByTitle = "title";

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;
    }
}
