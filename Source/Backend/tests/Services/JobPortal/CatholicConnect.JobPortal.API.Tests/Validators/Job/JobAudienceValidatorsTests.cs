namespace CatholicConnect.JobPortal.API.Tests.Validators.Job
{
    /// <summary>
    /// Tests for the audience validators (JobAudienceDTOValidator with AudiencePlaceDTOValidator): a valid audience passes, an empty list passes (no audience), and
    /// each rule refuses its own bad value with its catalog message.
    /// </summary>
    public class JobAudienceValidatorsTests
    {
        private readonly JobAudienceDTOValidator _validator = new();

        /// <summary>Validates an audience changed by the test and returns the error messages.</summary>
        /// <param name="change">The change to a valid audience of a diocese, a school and a parish.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private List<string> ErrorsOf(Action<JobAudienceDTO> change)
        {
            var audience = new JobAudienceDTO { JobId = 5, Places = [Place(AudienceKind.Diocese, 21), Place(AudienceKind.School, 7), Place(AudienceKind.Parish, 1001)], Groups = [], Version = 1_765_000_000_000 };
            change(audience);
            return [.. _validator.Validate(audience).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        /// <summary>Builds one place.</summary>
        /// <param name="kind">The kind of place.</param>
        /// <param name="id">The place id.</param>
        /// <returns>The place.</returns>
        private static AudiencePlaceDTO Place(AudienceKind kind, int id)
        {
            return new AudiencePlaceDTO { PlaceKind = (int)kind, PlaceId = id };
        }

        [Fact]
        public void Validate_ValidPlaces_IsValid()
        {
            Assert.Empty(ErrorsOf(_ => { }));
        }

        [Fact]
        public void Validate_EveryoneAlone_IsValid()
        {
            Assert.Empty(ErrorsOf(audience => audience.Places = [Place(AudienceKind.Everyone, 0)]));
        }

        [Fact]
        public void Validate_EmptyList_IsValid()
        {
            Assert.Empty(ErrorsOf(audience => audience.Places = []));
        }

        [Fact]
        public void Validate_FiftyPlaces_IsValid()
        {
            Assert.Empty(ErrorsOf(audience => audience.Places = [.. Enumerable.Range(1, AudienceLimits.PlacesMax).Select(id => Place(AudienceKind.Parish, id))]));
        }

        [Fact]
        public void Validate_NoVersion_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceVersionRequired], ErrorsOf(audience => audience.Version = null));
        }

        [Fact]
        public void Validate_NoList_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceRequired], ErrorsOf(audience => audience.Places = null));
        }

        [Fact]
        public void Validate_MoreThanFiftyPlaces_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceTooManyPlaces], ErrorsOf(audience => audience.Places = [.. Enumerable.Range(1, AudienceLimits.PlacesMax + 1).Select(id => Place(AudienceKind.Parish, id))]));
        }

        [Fact]
        public void TooManyPlacesMessage_NamesTheLimit()
        {
            Assert.Contains(AudienceLimits.PlacesMax.ToString(System.Globalization.CultureInfo.InvariantCulture), JobPortalMessages.AudienceTooManyPlaces, StringComparison.Ordinal);
        }

        [Fact]
        public void Validate_EveryoneWithAPlace_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceEveryoneExclusive], ErrorsOf(audience => audience.Places!.Add(Place(AudienceKind.Everyone, 0))));
        }

        [Fact]
        public void Validate_SamePlaceTwice_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudiencePlacesNotUnique], ErrorsOf(audience => audience.Places!.Add(Place(AudienceKind.Diocese, 21))));
        }

        [Fact]
        public void Validate_SameIdOfAnotherKind_IsValid()
        {
            Assert.Empty(ErrorsOf(audience => audience.Places!.Add(Place(AudienceKind.Parish, 21))));
        }

        [Theory]
        [InlineData(-1, 1)]
        [InlineData(2, 1)]
        [InlineData(5, 1)]
        [InlineData(0, 5)]
        [InlineData(1, 0)]
        [InlineData(4, -3)]
        [InlineData(3, 0)]
        public void Validate_BadKindOrId_IsRefused(int kind, int id)
        {
            Assert.Equal([JobPortalMessages.AudienceInvalid], ErrorsOf(audience => audience.Places = [new AudiencePlaceDTO { PlaceKind = kind, PlaceId = id }]));
        }

        [Fact]
        public void Validate_NullPlace_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceInvalid], ErrorsOf(audience => audience.Places!.Add(null!)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_NoJob_IsRefused(int jobId)
        {
            Assert.Equal([JobPortalMessages.JobIdRequired], ErrorsOf(audience => audience.JobId = jobId));
        }

        [Fact]
        public void Validate_RoleKindAndPickedGroups_IsValid()
        {
            Assert.Empty(ErrorsOf(audience => audience.Groups = [new AudienceGroupDTO { GroupKind = 1 }, new AudienceGroupDTO { GroupKind = 4, GroupId = 9 }, new AudienceGroupDTO { GroupKind = 5, GroupId = 2 }]));
        }

        [Fact]
        public void Validate_TwentyGroups_IsValid()
        {
            Assert.Empty(ErrorsOf(audience => audience.Groups = [.. Enumerable.Range(1, AudienceLimits.GroupsMax).Select(id => new AudienceGroupDTO { GroupKind = 4, GroupId = id })]));
        }

        [Fact]
        public void Validate_NoGroupList_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceGroupsRequired], ErrorsOf(audience => audience.Groups = null));
        }

        [Fact]
        public void Validate_TwentyOneGroups_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceTooManyGroups], ErrorsOf(audience => audience.Groups = [.. Enumerable.Range(1, AudienceLimits.GroupsMax + 1).Select(id => new AudienceGroupDTO { GroupKind = 4, GroupId = id })]));
        }

        [Fact]
        public void Validate_RepeatedGroup_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceGroupsNotUnique], ErrorsOf(audience => audience.Groups = [new AudienceGroupDTO { GroupKind = 5, GroupId = 2 }, new AudienceGroupDTO { GroupKind = 5, GroupId = 2 }]));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(-1, 0)]
        [InlineData(256, 0)]
        [InlineData(4, -1)]
        public void Validate_BadGroup_IsRefused(int kind, int id)
        {
            Assert.Equal([JobPortalMessages.AudienceGroupInvalid], ErrorsOf(audience => audience.Groups = [new AudienceGroupDTO { GroupKind = kind, GroupId = id }]));
        }

        [Fact]
        public void Validate_NullGroup_IsRefused()
        {
            Assert.Equal([JobPortalMessages.AudienceGroupInvalid], ErrorsOf(audience => audience.Groups = [null!]));
        }

        [Fact]
        public void ToSqlJson_WritesThePathsTheProcedureReads()
        {
            var audience = new JobAudienceDTO { JobId = 5, Places = [Place(AudienceKind.Everyone, 0)] };

            Assert.Equal("[{\"PlaceKind\":0,\"PlaceId\":0}]", audience.ToSqlJson());
        }

        [Fact]
        public void ToSqlJson_EmptyList_WritesAnEmptyArray()
        {
            Assert.Equal("[]", new JobAudienceDTO { JobId = 5 }.ToSqlJson());
        }
    }

    /// <summary>
    /// Tests for AudiencePlaceQueryDTOValidator, the place picker query: a kind of 1 to 3, a diocese above 0 when sent, no sort other than Name, and the shared
    /// paging rules.
    /// </summary>
    public class AudiencePlaceQueryDTOValidatorTests
    {
        private readonly AudiencePlaceQueryDTOValidator _validator = new();

        /// <summary>Validates a query changed by the test and returns the error messages.</summary>
        /// <param name="change">The change to a valid parish query.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private List<string> ErrorsOf(Action<AudiencePlaceQueryDTO> change)
        {
            var query = new AudiencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Parish, DioceseId = 21, Search = "Sacred", PageNumber = 1, PageSize = 10 };
            change(query);
            return [.. _validator.Validate(query).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        [Theory]
        [InlineData((int)AudienceKind.Diocese)]
        [InlineData((int)AudienceKind.Parish)]
        [InlineData((int)AudienceKind.School)]
        public void Validate_EachKind_IsValid(int kind)
        {
            Assert.Empty(ErrorsOf(query => query.PlaceKind = kind));
        }

        [Fact]
        public void Validate_NoDiocese_IsValid()
        {
            Assert.Empty(ErrorsOf(query => query.DioceseId = null));
        }

        [Fact]
        public void Validate_SortByName_IsValid()
        {
            Assert.Empty(ErrorsOf(query => query.SortBy = "name"));
        }

        [Theory]
        [InlineData((int)AudienceKind.Everyone)]
        [InlineData(2)]
        [InlineData(5)]
        public void Validate_BadKind_IsRefused(int kind)
        {
            Assert.Equal([JobPortalMessages.PlaceKindInvalid], ErrorsOf(query => query.PlaceKind = kind));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Validate_BadDiocese_IsRefused(int dioceseId)
        {
            Assert.Equal([JobPortalMessages.DioceseFilterInvalid], ErrorsOf(query => query.DioceseId = dioceseId));
        }

        [Fact]
        public void Validate_OtherSort_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], ErrorsOf(query => query.SortBy = "Id"));
        }

        [Fact]
        public void Validate_BadPage_IsRefused()
        {
            Assert.NotEmpty(ErrorsOf(query => query.PageNumber = 0));
        }
    }

    /// <summary>
    /// Tests for AudienceGroupQueryDTOValidator, the group picker query (phase JP8): a kind id of 1 to 255, a diocese above 0 when sent, no sort other than Name, a
    /// page size of at most 50 and the shared paging rules.
    /// </summary>
    public class AudienceGroupQueryDTOValidatorTests
    {
        private readonly AudienceGroupQueryDTOValidator _validator = new();

        /// <summary>Validates a query changed by the test and returns the error messages.</summary>
        /// <param name="change">The change to a valid ministry body query.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private List<string> ErrorsOf(Action<AudienceGroupQueryDTO> change)
        {
            var query = new AudienceGroupQueryDTO { GroupKind = 4, DioceseId = 21, Search = "Youth", PageNumber = 1, PageSize = 20, SortBy = "Name" };
            change(query);
            return [.. _validator.Validate(query).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        [Fact]
        public void Validate_ValidQuery_IsValid()
        {
            Assert.Empty(ErrorsOf(_ => { }));
        }

        [Fact]
        public void Validate_NoDioceseAndPageSizeFifty_IsValid()
        {
            Assert.Empty(ErrorsOf(query =>
            {
                query.DioceseId = null;
                query.PageSize = AudienceLimits.GroupPageSizeMax;
            }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(256)]
        public void Validate_BadKind_IsRefused(int kind)
        {
            Assert.Equal([JobPortalMessages.GroupKindInvalid], ErrorsOf(query => query.GroupKind = kind));
        }

        [Fact]
        public void Validate_BadDiocese_IsRefused()
        {
            Assert.Equal([JobPortalMessages.DioceseFilterInvalid], ErrorsOf(query => query.DioceseId = 0));
        }

        [Fact]
        public void Validate_PageSizeFiftyOne_IsRefused()
        {
            Assert.Equal([JobPortalMessages.GroupPageSizeInvalid], ErrorsOf(query => query.PageSize = AudienceLimits.GroupPageSizeMax + 1));
        }

        [Fact]
        public void Validate_OtherSort_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], ErrorsOf(query => query.SortBy = "Id"));
        }

        [Fact]
        public void Validate_LongSearch_IsRefused()
        {
            Assert.NotEmpty(ErrorsOf(query => query.Search = new string('a', 101)));
        }
    }
}
