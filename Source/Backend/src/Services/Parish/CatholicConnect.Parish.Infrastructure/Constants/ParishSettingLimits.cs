namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the General Settings page. The prefix lengths equal the Parish.ParishSetting columns (script 059) and the legacy form; the banner
    /// rules are the image rules of the portals (PNG or JPEG by signature and extension). The validator is authoritative and the frontend mirrors
    /// these values.
    /// </summary>
    public static class ParishSettingLimits
    {
        /// <summary>The longest Family, Member or Staff id prefix (nvarchar(15)).</summary>
        public const int ProfilePrefixMaxLength = 15;

        /// <summary>The longest sacramental register prefix (nvarchar(5)).</summary>
        public const int RegisterPrefixMaxLength = 5;

        /// <summary>The most banner images a parish keeps (the procedure refuses the next one with -3).</summary>
        public const int MaxBanners = 10;

        /// <summary>The largest banner image accepted, in bytes (2 MB).</summary>
        public const int BannerMaxBytes = 2_097_152;

        /// <summary>The longest original file name stored with a banner (nvarchar(255)).</summary>
        public const int OriginalFileNameMaxLength = 255;

        /// <summary>The longest stored file name of a banner (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The extension of a PNG image.</summary>
        public const string PngExtension = ".png";

        /// <summary>The first extension of a JPEG image.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The second extension of a JPEG image.</summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>The number of leading bytes read to recognise the image type.</summary>
        public const int ImageSignatureLength = 8;

        /// <summary>Gets the signature every PNG file starts with.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>Gets the signature every JPEG file starts with.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];
    }
}
