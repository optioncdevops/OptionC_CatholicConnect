namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationDocument
{
    /// <summary>
    /// Tests for <see cref="CongregationDocumentDTOValidator"/>: a PDF, a PNG and a JPEG pass; each failing rule gives its catalog message, including a file whose
    /// extension and first bytes disagree, an empty file, a file over 5 MB and a client name that is too long.
    /// </summary>
    public class CongregationDocumentValidatorTests
    {
        private static readonly byte[] _pdf = [.. "%PDF-1.7 test"u8];
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

        private readonly CongregationDocumentDTOValidator _validator = new();

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        private static CongregationDocumentDTO Valid(IFormFile? file = null)
        {
            return new CongregationDocumentDTO { PresenceId = 3, DocumentTypeId = 1, Title = "Agreement", File = file ?? File(_pdf, "agreement.pdf") };
        }

        private string Single(CongregationDocumentDTO input)
        {
            return Assert.Single(_validator.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_PdfPngJpeg_Pass()
        {
            var full = Valid(File(_png, "consent.PNG"));
            full.HouseId = 4;
            full.DocumentDate = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            full.ValidTo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            full.Title = new string('t', CongregationLimits.DocumentTitleMaxLength);

            Assert.True(_validator.Validate(Valid()).IsValid);
            Assert.True(_validator.Validate(full).IsValid);
            Assert.True(_validator.Validate(Valid(File(_jpeg, "decree.jpg"))).IsValid);
            Assert.True(_validator.Validate(Valid(File(_jpeg, "decree.jpeg"))).IsValid);
        }

        [Fact]
        public void Validate_MissingKeysAndTitle_FailWithTheirMessages()
        {
            var presence = Valid();
            presence.PresenceId = 0;
            var type = Valid();
            type.DocumentTypeId = 0;
            var house = Valid();
            house.HouseId = 0;
            var title = Valid();
            title.Title = " ";
            var longTitle = Valid();
            longTitle.Title = new string('t', CongregationLimits.DocumentTitleMaxLength + 1);

            Assert.Equal(DPCommonMessages.CongregationRequired, Single(presence));
            Assert.Equal(DPCommonMessages.DocumentTypeRequired, Single(type));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(house));
            Assert.Equal(DPCommonMessages.DocumentTitleRequired, Single(title));
            Assert.Equal(DPCommonMessages.DocumentTitleTooLong, Single(longTitle));
        }

        [Fact]
        public void Validate_ValidToBeforeTheDocumentDate_Fails()
        {
            var input = Valid();
            input.DocumentDate = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            input.ValidTo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal(DPCommonMessages.DocumentValidToBeforeDate, Single(input));
        }

        [Fact]
        public void Validate_NoFileOrEmptyFile_FailsWithRequired()
        {
            var none = Valid();
            none.File = null;

            Assert.Equal(DPCommonMessages.DocumentFileRequired, Single(none));
            Assert.Equal(DPCommonMessages.DocumentFileRequired, Single(Valid(File([], "a.pdf"))));
        }

        [Fact]
        public void Validate_FileOverFiveMegabytes_Fails()
        {
            byte[] big = new byte[CongregationLimits.DocumentMaxBytes + 1];
            _pdf.CopyTo(big, 0);

            Assert.Equal(DPCommonMessages.DocumentFileTooLarge, Single(Valid(File(big, "big.pdf"))));
        }

        [Fact]
        public void Validate_FileNameTooLong_Fails()
        {
            string name = new string('a', CongregationLimits.DocumentFileNameMaxLength) + ".pdf";

            Assert.Equal(DPCommonMessages.DocumentFileNameTooLong, Single(Valid(File(_pdf, name))));
        }

        [Theory]
        [InlineData("renamed.pdf", "png")]
        [InlineData("renamed.png", "pdf")]
        [InlineData("script.exe", "pdf")]
        [InlineData("image.gif", "png")]
        public void Validate_ExtensionAndSignatureDisagree_FailsWithInvalidType(string name, string content)
        {
            byte[] bytes = content == "png" ? _png : _pdf;

            Assert.Equal(DPCommonMessages.DocumentFileInvalidType, Single(Valid(File(bytes, name))));
        }
    }
}
