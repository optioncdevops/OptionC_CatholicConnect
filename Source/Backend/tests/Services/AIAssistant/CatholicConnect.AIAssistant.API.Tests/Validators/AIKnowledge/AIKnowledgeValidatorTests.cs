namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIKnowledge
{
    /// <summary>
    /// Tests for the knowledge validators: the list filters and sort whitelists, the page key, the Draft form, the term form, the page edit (lengths of the table columns, no control characters) and the
    /// sensitivity range.
    /// </summary>
    public class AIKnowledgeValidatorTests
    {
        /// <summary>
        /// The version list accepts no filter and a full valid filter, and refuses a bad portal, a status outside 1 to 4, a non-positive version and a sort column outside the whitelist.
        /// </summary>
        [Fact]
        public void VersionQuery_ValidAndInvalid()
        {
            var validator = new AIKnowledgeVersionQueryDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgeVersionQueryDTO()).IsValid);
            Assert.True(validator.Validate(new AIKnowledgeVersionQueryDTO { PortalCode = "diocese", Status = 2, VersionId = 3, SortBy = "CreatedAt", SortDescending = true }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgeVersionQueryDTO { PortalCode = "Diocese;DROP" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PortalInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeVersionQueryDTO { Status = 5 }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.StatusInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeVersionQueryDTO { VersionId = 0 }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.FilterIdInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeVersionQueryDTO { SortBy = "PortalCode; DROP" }).Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
        }

        /// <summary>
        /// The page list needs a positive version, a positive parent when given and a sort column of the list.
        /// </summary>
        [Fact]
        public void PageQuery_ValidAndInvalid()
        {
            var validator = new AIKnowledgePageQueryDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgePageQueryDTO { VersionId = 1, ParentId = 4, SortBy = "Route" }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgePageQueryDTO { VersionId = 0 }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionRequired);
            Assert.Contains(validator.Validate(new AIKnowledgePageQueryDTO { VersionId = 1, ParentId = -1 }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.FilterIdInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgePageQueryDTO { VersionId = 1, SortBy = "Hash" }).Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
        }

        /// <summary>
        /// The diff needs a positive version and a sort column of the diff.
        /// </summary>
        [Fact]
        public void DiffQuery_ValidAndInvalid()
        {
            var validator = new AIKnowledgeDiffQueryDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgeDiffQueryDTO { VersionId = 1, SortBy = "Change" }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgeDiffQueryDTO()).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionRequired);
            Assert.Contains(validator.Validate(new AIKnowledgeDiffQueryDTO { VersionId = 1, SortBy = "Title" }).Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
        }

        /// <summary>
        /// The glossary needs a version or a portal (one of the two), and a portal code of lower-case letters, digits and hyphens.
        /// </summary>
        [Fact]
        public void GlossaryQuery_NeedsAVersionOrAPortal()
        {
            var validator = new AIKnowledgeGlossaryQueryDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgeGlossaryQueryDTO { VersionId = 3 }).IsValid);
            Assert.True(validator.Validate(new AIKnowledgeGlossaryQueryDTO { PortalCode = "parish" }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgeGlossaryQueryDTO()).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionOrPortalRequired);
            Assert.Contains(validator.Validate(new AIKnowledgeGlossaryQueryDTO { PortalCode = "Par ish" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PortalInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeGlossaryQueryDTO { VersionId = 0, PortalCode = "parish" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.FilterIdInvalid);
        }

        /// <summary>
        /// The freshness list accepts no filter and each valid filter, and refuses a bad portal, a kind outside 1 to 3, a sort column outside the whitelist and bad paging.
        /// </summary>
        [Fact]
        public void FreshnessQuery_ValidAndInvalid()
        {
            var validator = new AIKnowledgeFreshnessQueryDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgeFreshnessQueryDTO()).IsValid);
            Assert.True(validator.Validate(new AIKnowledgeFreshnessQueryDTO { PortalCode = "parish", Kind = AIKnowledgeFreshnessKind.Thin, SortBy = "Reason", SortDescending = true, PageNumber = 2, PageSize = 25 }).IsValid);
            Assert.All(AIKnowledgeLimits.FreshnessSortColumns, column => Assert.True(validator.Validate(new AIKnowledgeFreshnessQueryDTO { SortBy = column }).IsValid));
            Assert.Contains(validator.Validate(new AIKnowledgeFreshnessQueryDTO { PortalCode = "Diocese;DROP" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PortalInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeFreshnessQueryDTO { Kind = 0 }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.KindInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeFreshnessQueryDTO { Kind = 4 }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.KindInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeFreshnessQueryDTO { SortBy = "PageTitle" }).Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
            Assert.False(validator.Validate(new AIKnowledgeFreshnessQueryDTO { PageNumber = 0 }).IsValid);
        }

        /// <summary>
        /// The page key needs a positive version and a page code within its column.
        /// </summary>
        [Fact]
        public void PageKey_ValidAndInvalid()
        {
            var validator = new AIKnowledgePageKeyDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgePageKeyDTO { VersionId = 1, PageCode = "sample-registry" }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgePageKeyDTO { VersionId = 0, PageCode = "x" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionRequired);
            Assert.Contains(validator.Validate(new AIKnowledgePageKeyDTO { VersionId = 1, PageCode = " " }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PageCodeRequired);
            Assert.Contains(validator.Validate(new AIKnowledgePageKeyDTO { VersionId = 1, PageCode = new string('a', AIKnowledgeLimits.CodeMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.CodeTooLong);
        }

        /// <summary>
        /// The Draft form needs a portal code (lower-case letters, digits, hyphens, at most 30) and a build label of at most 100 characters.
        /// </summary>
        [Fact]
        public void Draft_ValidAndInvalid()
        {
            var validator = new AIKnowledgeDraftDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgeDraftDTO { PortalCode = "diocese", BuildLabel = new string('b', AIKnowledgeLimits.BuildLabelMaxLength), CopyPublished = true }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgeDraftDTO()).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PortalRequired);
            Assert.Contains(validator.Validate(new AIKnowledgeDraftDTO { PortalCode = "DIOCESE" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PortalInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeDraftDTO { PortalCode = new string('a', AIKnowledgeLimits.PortalCodeMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PortalInvalid);
            Assert.Contains(validator.Validate(new AIKnowledgeDraftDTO { PortalCode = "diocese", BuildLabel = new string('b', AIKnowledgeLimits.BuildLabelMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.BuildLabelTooLong);
        }

        /// <summary>
        /// Publish and discard need a positive version.
        /// </summary>
        [Fact]
        public void VersionId_MustBePositive()
        {
            var validator = new AIKnowledgeVersionIdDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgeVersionIdDTO { VersionId = 1 }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgeVersionIdDTO()).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionRequired);
        }

        /// <summary>
        /// The term form needs a version and both terms within their columns, and refuses a meaning or a synonym list longer than its column; the optional texts may be empty.
        /// </summary>
        [Fact]
        public void Term_ValidAndInvalid()
        {
            var validator = new AIKnowledgeTermDTOValidator();
            var valid = new AIKnowledgeTermDTO { VersionId = 1, TermEn = "Baptism", TermEs = "Bautismo" };

            Assert.True(validator.Validate(valid).IsValid);
            Assert.True(validator.Validate(new AIKnowledgeTermDTO { VersionId = 1, TermEn = "a", TermEs = "b", MeaningEn = new string('m', AIKnowledgeLimits.MeaningMaxLength), Synonyms = new string('s', AIKnowledgeLimits.SynonymsMaxLength) }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgeTermDTO { VersionId = 0, TermEn = "a", TermEs = "b" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionRequired);
            Assert.Contains(validator.Validate(new AIKnowledgeTermDTO { VersionId = 1, TermEs = "b" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.TermEnRequired);
            Assert.Contains(validator.Validate(new AIKnowledgeTermDTO { VersionId = 1, TermEn = "a" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.TermEsRequired);
            Assert.Contains(validator.Validate(new AIKnowledgeTermDTO { VersionId = 1, TermEn = new string('a', AIKnowledgeLimits.TermMaxLength + 1), TermEs = "b" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.TermTooLong);
            Assert.Contains(validator.Validate(new AIKnowledgeTermDTO { VersionId = 1, TermEn = "a", TermEs = "b", MeaningEs = new string('m', AIKnowledgeLimits.MeaningMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.MeaningTooLong);
            Assert.Contains(validator.Validate(new AIKnowledgeTermDTO { VersionId = 1, TermEn = "a", TermEs = "b", Synonyms = new string('s', AIKnowledgeLimits.SynonymsMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.SynonymsTooLong);
        }

        /// <summary>
        /// The page edit needs the page key, a Spanish title and purposes within their columns, and refuses a line break or another control character (a purpose goes into one pack line).
        /// </summary>
        [Fact]
        public void PageUpdate_ValidAndInvalid()
        {
            var validator = new AIKnowledgePageUpdateDTOValidator();

            Assert.True(validator.Validate(new AIKnowledgePageUpdateDTO { VersionId = 1, PageCode = "p", TitleEs = "Titulo", PurposeEn = new string('p', AIKnowledgeLimits.PurposeMaxLength), PurposeEs = null }).IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgePageUpdateDTO { VersionId = 0, PageCode = "p", TitleEs = "t" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionRequired);
            Assert.Contains(validator.Validate(new AIKnowledgePageUpdateDTO { VersionId = 1, PageCode = "p", TitleEs = " " }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.TitleEsRequired);
            Assert.Contains(validator.Validate(new AIKnowledgePageUpdateDTO { VersionId = 1, PageCode = "p", TitleEs = new string('t', AIKnowledgeLimits.TitleMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.TitleEsTooLong);
            Assert.Contains(validator.Validate(new AIKnowledgePageUpdateDTO { VersionId = 1, PageCode = "p", TitleEs = "t", PurposeEn = new string('p', AIKnowledgeLimits.PurposeMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.PurposeTooLong);
            Assert.Contains(validator.Validate(new AIKnowledgePageUpdateDTO { VersionId = 1, PageCode = "p", TitleEs = "t", PurposeEs = "one\ntwo" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.TextInvalidCharacters);
            Assert.Contains(validator.Validate(new AIKnowledgePageUpdateDTO { VersionId = 1, PageCode = "p", TitleEs = "t\r" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.TextInvalidCharacters);
        }

        /// <summary>
        /// The sensitivity change needs the page key, a field code and a sensitivity from 0 to 3.
        /// </summary>
        /// <param name="sensitivity">The sensitivity sent.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(0, true)]
        [InlineData(3, true)]
        [InlineData(-1, false)]
        [InlineData(4, false)]
        public void FieldSensitivity_RangeIsZeroToThree(int sensitivity, bool valid)
        {
            var validator = new AIKnowledgeFieldSensitivityDTOValidator();

            var result = validator.Validate(new AIKnowledgeFieldSensitivityDTO { VersionId = 1, PageCode = "p", FieldCode = "f", Sensitivity = sensitivity });

            Assert.Equal(valid, result.IsValid);
            Assert.Contains(validator.Validate(new AIKnowledgeFieldSensitivityDTO { VersionId = 1, PageCode = "p", Sensitivity = 1 }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.FieldCodeRequired);
            Assert.Contains(validator.Validate(new AIKnowledgeFieldSensitivityDTO { VersionId = 0, PageCode = "p", FieldCode = "f" }).Errors, error => error.ErrorMessage == AIKnowledgeMessages.VersionRequired);
        }
    }
}
