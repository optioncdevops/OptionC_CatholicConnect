namespace CatholicConnect.Parish.API.Tests.Validators.DocumentCenter
{
    /// <summary>
    /// Tests for <see cref="CenterDocumentQueryDTOValidator"/>: an empty query and every whitelisted sort and file type pass; any other sort or file type, a
    /// category or a language that is not positive fail with their catalog messages.
    /// </summary>
    public class DocumentCenterValidatorTests
    {
        /// <summary>Gets the accepted sort keys.</summary>
        public static TheoryData<string> Sorts { get; } = [DocumentLimits.CenterSortByRelevant, DocumentLimits.CenterSortByNewest, DocumentLimits.CenterSortByTitle];

        /// <summary>Gets the accepted file types.</summary>
        public static TheoryData<string> FileTypes { get; } = [DocumentLimits.FileTypePdf, DocumentLimits.FileTypeWord, DocumentLimits.FileTypeExcel, DocumentLimits.FileTypeImage];

        /// <summary>The messages of the validator.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(CenterDocumentQueryDTO input)
        {
            return [.. new CenterDocumentQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>An empty query passes.</summary>
        [Fact]
        public void EmptyQuery_Passes()
        {
            Assert.Empty(Messages(new CenterDocumentQueryDTO()));
            Assert.Empty(Messages(new CenterDocumentQueryDTO { CategoryId = 1, LanguageId = 3, Search = "form" }));
        }

        /// <summary>Each whitelisted sort passes.</summary>
        /// <param name="sortBy">The sort key.</param>
        [Theory]
        [MemberData(nameof(Sorts))]
        public void Sort_Whitelisted_Passes(string sortBy)
        {
            Assert.Empty(Messages(new CenterDocumentQueryDTO { SortBy = sortBy }));
        }

        /// <summary>Each file type passes.</summary>
        /// <param name="fileType">The file type.</param>
        [Theory]
        [MemberData(nameof(FileTypes))]
        public void FileType_Known_Passes(string fileType)
        {
            Assert.Empty(Messages(new CenterDocumentQueryDTO { FileType = fileType }));
        }

        /// <summary>Unknown values fail with their messages.</summary>
        [Fact]
        public void UnknownValues_Fail()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new CenterDocumentQueryDTO { SortBy = "updatedAt" }));
            Assert.Equal([ParishMessages.DocumentFileTypeFilterInvalid], Messages(new CenterDocumentQueryDTO { FileType = "exe" }));
            Assert.Equal([ParishMessages.DocumentFileTypeFilterInvalid], Messages(new CenterDocumentQueryDTO { FileType = "PDF" }));
            Assert.Equal([ParishMessages.DocumentCategoryInvalid], Messages(new CenterDocumentQueryDTO { CategoryId = 0 }));
            Assert.Equal([ParishMessages.DocumentLanguageInvalid], Messages(new CenterDocumentQueryDTO { LanguageId = -1 }));
        }

        /// <summary>The Saved filter needs no other value.</summary>
        [Fact]
        public void SavedOnly_Passes()
        {
            Assert.Empty(Messages(new CenterDocumentQueryDTO { SavedOnly = true }));
        }

        /// <summary>The save request needs a positive document.</summary>
        [Fact]
        public void Save_DocumentMustBePositive()
        {
            var validator = new CenterDocumentSaveDTOValidator();

            Assert.True(validator.Validate(new CenterDocumentSaveDTO { DocumentId = 4 }).IsValid);
            Assert.Equal([ParishMessages.DocumentInvalid], validator.Validate(new CenterDocumentSaveDTO()).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>My Downloads sorts by newest or title only.</summary>
        [Fact]
        public void MyDownloads_SortWhitelist()
        {
            var validator = new MyDownloadQueryDTOValidator();

            Assert.True(validator.Validate(new MyDownloadQueryDTO()).IsValid);
            Assert.True(validator.Validate(new MyDownloadQueryDTO { SortBy = DocumentLimits.CenterSortByNewest, Search = "form" }).IsValid);
            Assert.True(validator.Validate(new MyDownloadQueryDTO { SortBy = DocumentLimits.CenterSortByTitle }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new MyDownloadQueryDTO { SortBy = DocumentLimits.CenterSortByRelevant }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
