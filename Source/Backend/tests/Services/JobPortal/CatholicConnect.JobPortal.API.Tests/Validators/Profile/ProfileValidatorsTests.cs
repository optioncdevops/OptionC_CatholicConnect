namespace CatholicConnect.JobPortal.API.Tests.Validators.Profile
{
    /// <summary>
    /// Tests for the profile validators (PHASE.md D3-4 and D3-5): a valid section passes, an empty list passes (it clears the section), and each rule refuses its
    /// own bad value with its catalog message.
    /// </summary>
    public class ProfileValidatorsTests
    {
        /// <summary>Returns the distinct error messages of a validation.</summary>
        /// <typeparam name="T">The DTO type.</typeparam>
        /// <param name="validator">The validator.</param>
        /// <param name="input">The DTO.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private static List<string> ErrorsOf<T>(AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        /// <summary>Builds a valid experience.</summary>
        /// <returns>The experience.</returns>
        private static ExperienceDTO Experience()
        {
            return new ExperienceDTO { Title = "Teacher", Organization = "St. Example School", Location = "Springfield", StartMonth = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), EndMonth = new DateTime(2022, 6, 1, 0, 0, 0, DateTimeKind.Unspecified), Description = "Taught music." };
        }

        /// <summary>Builds a valid certification.</summary>
        /// <returns>The certification.</returns>
        private static CertificationDTO Certification()
        {
            return new CertificationDTO { Name = "First Aid", Issuer = "Red Cross", IssuedMonth = new DateTime(2021, 3, 1, 0, 0, 0, DateTimeKind.Unspecified), ExpiresMonth = new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Unspecified), Link = "https://example.org/cert" };
        }

        [Fact]
        public void Summary_ValidAndEmpty_AreValid()
        {
            Assert.Empty(ErrorsOf(new ProfileSummaryDTOValidator(), new ProfileSummaryDTO { Headline = "Music teacher", About = "About me." }));
            Assert.Empty(ErrorsOf(new ProfileSummaryDTOValidator(), new ProfileSummaryDTO()));
        }

        [Fact]
        public void Summary_TooLong_IsRefused()
        {
            var errors = ErrorsOf(new ProfileSummaryDTOValidator(), new ProfileSummaryDTO { Headline = new string('h', ProfileLimits.HeadlineMaxLength + 1), About = new string('a', ProfileLimits.TextMaxLength + 1) });

            Assert.Contains(JobPortalMessages.HeadlineTooLong, errors);
            Assert.Contains(JobPortalMessages.ProfileAboutTooLong, errors);
        }

        [Fact]
        public void Experiences_ValidCurrentAndEmpty_AreValid()
        {
            var current = Experience();
            current.EndMonth = null;
            var sameMonth = Experience();
            sameMonth.EndMonth = sameMonth.StartMonth;

            Assert.Empty(ErrorsOf(new ExperiencesDTOValidator(), new ExperiencesDTO { Items = [Experience(), current, sameMonth] }));
            Assert.Empty(ErrorsOf(new ExperiencesDTOValidator(), new ExperiencesDTO { Items = [] }));
        }

        [Fact]
        public void Experiences_NoListOrTooMany_IsRefused()
        {
            Assert.Contains(JobPortalMessages.ProfileItemsRequired, ErrorsOf(new ExperiencesDTOValidator(), new ExperiencesDTO { Items = null }));
            Assert.Contains(JobPortalMessages.ExperiencesTooMany, ErrorsOf(new ExperiencesDTOValidator(), new ExperiencesDTO { Items = [.. Enumerable.Range(0, ProfileLimits.ExperiencesMax + 1).Select(_ => Experience())] }));
            Assert.Contains(JobPortalMessages.ProfileItemInvalid, ErrorsOf(new ExperiencesDTOValidator(), new ExperiencesDTO { Items = [null!] }));
        }

        [Fact]
        public void Experience_EachRule_RefusesItsValue()
        {
            var bad = new ExperienceDTO { Title = " ", Organization = null, Location = new string('l', ProfileLimits.NameMaxLength + 1), StartMonth = null, Description = new string('d', ProfileLimits.TextMaxLength + 1) };
            var errors = ErrorsOf(new ExperienceDTOValidator(), bad);

            Assert.Contains(JobPortalMessages.ExperienceTitleRequired, errors);
            Assert.Contains(JobPortalMessages.ExperienceOrganizationRequired, errors);
            Assert.Contains(JobPortalMessages.ExperienceLocationTooLong, errors);
            Assert.Contains(JobPortalMessages.ExperienceStartRequired, errors);
            Assert.Contains(JobPortalMessages.DescriptionTooLong, errors);

            var tooLong = Experience();
            tooLong.Title = new string('t', ProfileLimits.NameMaxLength + 1);
            tooLong.Organization = new string('o', ProfileLimits.NameMaxLength + 1);
            Assert.Contains(JobPortalMessages.ExperienceTitleTooLong, ErrorsOf(new ExperienceDTOValidator(), tooLong));
            Assert.Contains(JobPortalMessages.ExperienceOrganizationTooLong, ErrorsOf(new ExperienceDTOValidator(), tooLong));

            var midMonth = Experience();
            midMonth.StartMonth = new DateTime(2020, 1, 15, 0, 0, 0, DateTimeKind.Unspecified);
            Assert.Contains(JobPortalMessages.MonthInvalid, ErrorsOf(new ExperienceDTOValidator(), midMonth));

            var endBefore = Experience();
            endBefore.EndMonth = new DateTime(2019, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);
            Assert.Contains(JobPortalMessages.ExperienceEndBeforeStart, ErrorsOf(new ExperienceDTOValidator(), endBefore));
        }

        [Fact]
        public void Education_ValidAndEmpty_AreValid()
        {
            Assert.Empty(ErrorsOf(new EducationListDTOValidator(), new EducationListDTO { Items = [new EducationDTO { School = "St. Example College", Qualification = "BA", Field = "Music", EducationLevelId = 3, StartYear = 2010, EndYear = 2013 }, new EducationDTO { School = "School" }] }));
            Assert.Empty(ErrorsOf(new EducationListDTOValidator(), new EducationListDTO { Items = [] }));
        }

        [Fact]
        public void Education_EachRule_RefusesItsValue()
        {
            Assert.Contains(JobPortalMessages.EducationTooMany, ErrorsOf(new EducationListDTOValidator(), new EducationListDTO { Items = [.. Enumerable.Range(0, ProfileLimits.EducationMax + 1).Select(_ => new EducationDTO { School = "School" })] }));
            var errors = ErrorsOf(new EducationDTOValidator(), new EducationDTO { School = "", Qualification = new string('q', ProfileLimits.NameMaxLength + 1), Field = new string('f', ProfileLimits.NameMaxLength + 1), EducationLevelId = 0, StartYear = ProfileLimits.YearMin - 1, EndYear = DateTime.UtcNow.Year + ProfileLimits.YearsAhead + 1 });

            Assert.Contains(JobPortalMessages.SchoolRequired, errors);
            Assert.Contains(JobPortalMessages.QualificationTooLong, errors);
            Assert.Contains(JobPortalMessages.FieldTooLong, errors);
            Assert.Contains(JobPortalMessages.EducationLevelInvalid, errors);
            Assert.Contains(JobPortalMessages.YearInvalid, errors);
            Assert.Contains(JobPortalMessages.SchoolTooLong, ErrorsOf(new EducationDTOValidator(), new EducationDTO { School = new string('s', ProfileLimits.NameMaxLength + 1) }));
            Assert.Contains(JobPortalMessages.EndYearBeforeStart, ErrorsOf(new EducationDTOValidator(), new EducationDTO { School = "School", StartYear = 2015, EndYear = 2014 }));
        }

        [Fact]
        public void Certifications_ValidAndEmpty_AreValid()
        {
            Assert.Empty(ErrorsOf(new CertificationsDTOValidator(), new CertificationsDTO { Items = [Certification(), new CertificationDTO { Name = "Choir" }] }));
            Assert.Empty(ErrorsOf(new CertificationsDTOValidator(), new CertificationsDTO { Items = [] }));
        }

        [Theory]
        [InlineData("http://example.org/cert")]
        [InlineData("javascript:alert(1)")]
        [InlineData("not a link")]
        public void Certification_LinkNotHttps_IsRefused(string link)
        {
            var certification = Certification();
            certification.Link = link;

            Assert.Contains(JobPortalMessages.CertificationLinkInvalid, ErrorsOf(new CertificationDTOValidator(), certification));
        }

        [Fact]
        public void Certification_EachRule_RefusesItsValue()
        {
            Assert.Contains(JobPortalMessages.CertificationsTooMany, ErrorsOf(new CertificationsDTOValidator(), new CertificationsDTO { Items = [.. Enumerable.Range(0, ProfileLimits.CertificationsMax + 1).Select(_ => Certification())] }));
            Assert.Contains(JobPortalMessages.CertificationNameRequired, ErrorsOf(new CertificationDTOValidator(), new CertificationDTO()));
            Assert.Contains(JobPortalMessages.CertificationNameTooLong, ErrorsOf(new CertificationDTOValidator(), new CertificationDTO { Name = new string('n', ProfileLimits.NameMaxLength + 1) }));
            Assert.Contains(JobPortalMessages.IssuerTooLong, ErrorsOf(new CertificationDTOValidator(), new CertificationDTO { Name = "N", Issuer = new string('i', ProfileLimits.NameMaxLength + 1) }));
            var expiresBefore = Certification();
            expiresBefore.ExpiresMonth = new DateTime(2020, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);
            Assert.Contains(JobPortalMessages.ExpiresBeforeIssued, ErrorsOf(new CertificationDTOValidator(), expiresBefore));
            Assert.Contains(JobPortalMessages.CertificationLinkInvalid, ErrorsOf(new CertificationDTOValidator(), new CertificationDTO { Name = "N", Link = "https://example.org/" + new string('x', ProfileLimits.LinkMaxLength) }));
        }

        [Fact]
        public void Skills_ValidAndEmpty_AreValid()
        {
            Assert.Empty(ErrorsOf(new ProfileSkillsDTOValidator(), new ProfileSkillsDTO { SkillIds = [1, 2, 3] }));
            Assert.Empty(ErrorsOf(new ProfileSkillsDTOValidator(), new ProfileSkillsDTO { SkillIds = [] }));
        }

        [Fact]
        public void Skills_EachRule_RefusesItsValue()
        {
            Assert.Contains(JobPortalMessages.SkillIdsRequired, ErrorsOf(new ProfileSkillsDTOValidator(), new ProfileSkillsDTO { SkillIds = null }));
            Assert.Contains(JobPortalMessages.SkillsTooMany, ErrorsOf(new ProfileSkillsDTOValidator(), new ProfileSkillsDTO { SkillIds = [.. Enumerable.Range(1, ProfileLimits.SkillsMax + 1)] }));
            Assert.Contains(JobPortalMessages.ProfileSkillInvalid, ErrorsOf(new ProfileSkillsDTOValidator(), new ProfileSkillsDTO { SkillIds = [1, 1] }));
            Assert.Contains(JobPortalMessages.ProfileSkillInvalid, ErrorsOf(new ProfileSkillsDTOValidator(), new ProfileSkillsDTO { SkillIds = [0] }));
        }

        [Fact]
        public void Languages_ValidAndEmpty_AreValid()
        {
            Assert.Empty(ErrorsOf(new LanguagesDTOValidator(), new LanguagesDTO { Items = [new LanguageDTO { Name = "English", LevelId = 4 }, new LanguageDTO { Name = "Tamil", LevelId = 1 }] }));
            Assert.Empty(ErrorsOf(new LanguagesDTOValidator(), new LanguagesDTO { Items = [] }));
        }

        [Fact]
        public void Languages_EachRule_RefusesItsValue()
        {
            Assert.Contains(JobPortalMessages.LanguagesTooMany, ErrorsOf(new LanguagesDTOValidator(), new LanguagesDTO { Items = [.. Enumerable.Range(0, ProfileLimits.LanguagesMax + 1).Select(index => new LanguageDTO { Name = $"Language {index}", LevelId = 1 })] }));
            Assert.Contains(JobPortalMessages.LanguagesNotUnique, ErrorsOf(new LanguagesDTOValidator(), new LanguagesDTO { Items = [new LanguageDTO { Name = "English", LevelId = 1 }, new LanguageDTO { Name = " english ", LevelId = 2 }] }));
            Assert.Contains(JobPortalMessages.LanguageNameRequired, ErrorsOf(new LanguageDTOValidator(), new LanguageDTO { LevelId = 1 }));
            Assert.Contains(JobPortalMessages.LanguageNameTooLong, ErrorsOf(new LanguageDTOValidator(), new LanguageDTO { Name = new string('l', ProfileLimits.LanguageMaxLength + 1), LevelId = 1 }));
            Assert.Contains(JobPortalMessages.LanguageLevelInvalid, ErrorsOf(new LanguageDTOValidator(), new LanguageDTO { Name = "English", LevelId = ProfileLimits.LanguageLevelMax + 1 }));
        }

        [Fact]
        public void Badges_ValidAndEmpty_AreValid()
        {
            Assert.Empty(ErrorsOf(new BadgesDTOValidator(), new BadgesDTO { Items = [new BadgeChoiceDTO { Kind = (int)ProfileBadgeKind.Parishioner, SourceId = 5, IsShown = true }, new BadgeChoiceDTO { Kind = (int)ProfileBadgeKind.Organization, SourceId = 5 }] }));
            Assert.Empty(ErrorsOf(new BadgesDTOValidator(), new BadgesDTO { Items = [] }));
        }

        [Theory]
        [InlineData(0, 5)]
        [InlineData(8, 5)]
        [InlineData(1, 0)]
        public void Badges_KindOrSourceNotValid_IsRefused(int kind, int sourceId)
        {
            Assert.Contains(JobPortalMessages.BadgesInvalid, ErrorsOf(new BadgesDTOValidator(), new BadgesDTO { Items = [new BadgeChoiceDTO { Kind = kind, SourceId = sourceId }] }));
        }

        [Fact]
        public void Badges_RepeatedOrMissing_IsRefused()
        {
            Assert.Contains(JobPortalMessages.BadgesInvalid, ErrorsOf(new BadgesDTOValidator(), new BadgesDTO { Items = [new BadgeChoiceDTO { Kind = 1, SourceId = 5 }, new BadgeChoiceDTO { Kind = 1, SourceId = 5, IsShown = true }] }));
            Assert.Contains(JobPortalMessages.BadgesInvalid, ErrorsOf(new BadgesDTOValidator(), new BadgesDTO { Items = [null!] }));
            Assert.Contains(JobPortalMessages.ProfileItemsRequired, ErrorsOf(new BadgesDTOValidator(), new BadgesDTO { Items = null }));
        }
    }
}
