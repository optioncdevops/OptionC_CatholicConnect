namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Whose signature a call of the user signature feature reads or writes. The API chooses it by the endpoint (never the request), and the scope values come
    /// from the token (UserContextData), never from the client.
    /// </summary>
    public enum UserSignatureScope
    {
        /// <summary>The signed-in user's own signature (My Profile of the Diocese and Parish portals).</summary>
        Own = 1,

        /// <summary>The signature of an account of the signed-in user's diocese (the Diocese Staff form).</summary>
        Diocese = 2,

        /// <summary>The signature of an account of the signed-in user's parish (the Parish Staff form).</summary>
        Parish = 3
    }

    /// <summary>
    /// Limits of the signature upload of a sign-in account (dbo.UserDetails.SignatureFileName, script 643), shared by the validators and the repository.
    /// </summary>
    public static class UserSignatureLimits
    {
        /// <summary>The largest signature image accepted, in bytes (1 MB).</summary>
        public const int ImageMaxBytes = 1_048_576;

        /// <summary>The longest stored signature file name (dbo.UserDetails.SignatureFileName nvarchar(260)).</summary>
        public const int FileNameMaxLength = 260;

        /// <summary>The primary role of a parish Member (dbo.Role 10), who never has a signature.</summary>
        public const int MemberRoleId = 10;

        /// <summary>How many leading bytes are read to recognise the image type.</summary>
        public const int ImageSignatureLength = 8;

        /// <summary>The leading bytes of a PNG file.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>The leading bytes of a JPEG file.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

        /// <summary>The file extension of a PNG image.</summary>
        public const string PngExtension = ".png";

        /// <summary>The short file extension of a JPEG image.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The long file extension of a JPEG image.</summary>
        public const string JpegExtension = ".jpeg";
    }
}
