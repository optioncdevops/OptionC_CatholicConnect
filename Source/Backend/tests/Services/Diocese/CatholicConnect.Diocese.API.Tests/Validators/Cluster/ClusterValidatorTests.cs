namespace CatholicConnect.Diocese.API.Tests.Validators.Cluster
{
    /// <summary>
    /// Tests for <see cref="ClusterDTOValidator"/>, <see cref="ClusterUpdateDTOValidator"/> and <see cref="ClusterQueryDTOValidator"/>: the name, two to fifty
    /// distinct parishes, a main parish that is one of them, the Id length, the identifier and the parish filter.
    /// </summary>
    public class ClusterValidatorTests
    {
        private static ClusterDTO Valid()
        {
            return new ClusterDTO { Name = "North Cluster", ParishIds = [4, 5, 6], MainParishId = 5 };
        }

        private static List<string> Messages(ClusterDTO input)
        {
            return [.. new ClusterDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Add_CompleteForm_IsValid()
        {
            Assert.True(new ClusterDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_EmptyForm_ListsTheRequiredFields()
        {
            var messages = Messages(new ClusterDTO());

            Assert.Contains(DioceseMessages.NameRequired, messages);
            Assert.Contains(DioceseMessages.ClusterTooFewParishes, messages);
            Assert.Contains(DioceseMessages.ClusterMainParishRequired, messages);
        }

        [Fact]
        public void Add_OneParish_Fails()
        {
            var input = Valid();
            input.ParishIds = [5];

            Assert.Contains(DioceseMessages.ClusterTooFewParishes, Messages(input));
        }

        [Fact]
        public void Add_TooManyParishes_Fails()
        {
            var input = Valid();
            input.ParishIds = [.. Enumerable.Range(1, ClusterLimits.MaxParishes + 1)];

            Assert.Contains(DioceseMessages.ClusterTooManyParishes, Messages(input));
        }

        [Theory]
        [InlineData(4, 4)]
        [InlineData(0, 5)]
        [InlineData(-1, 5)]
        public void Add_RepeatedOrInvalidParish_Fails(int first, int second)
        {
            var input = Valid();
            input.ParishIds = [first, second];
            input.MainParishId = second;

            Assert.Contains(DioceseMessages.ClusterParishesInvalid, Messages(input));
        }

        [Fact]
        public void Add_MainParishNotSelected_Fails()
        {
            var input = Valid();
            input.MainParishId = 9;

            Assert.Equal(DioceseMessages.ClusterMainParishNotInCluster, Assert.Single(new ClusterDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(8)]
        public void Add_ParishPriest_NoneOrPositive_IsValid(int? pastorId)
        {
            var input = Valid();
            input.PastorId = pastorId;

            Assert.True(new ClusterDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Update_ParishPriestNotPositive_Fails(int pastorId)
        {
            var valid = Valid();
            var input = new ClusterUpdateDTO { Id = 3, Name = valid.Name, ParishIds = valid.ParishIds, MainParishId = valid.MainParishId, PastorId = pastorId };

            Assert.Equal(DioceseMessages.ClusterPastorInvalid, Assert.Single(new ClusterUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        /// <summary>The name refuses an HTML tag and accepts plain text.</summary>
        [Fact]
        public void Add_NameWithHtml_Fails()
        {
            var input = Valid();
            Assert.DoesNotContain(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Name"), Messages(input));

            input.Name = "<b>North</b>";
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Name"), Messages(input));
        }

        [Fact]
        public void Add_LongNameAndCode_Fail()
        {
            var input = Valid();
            input.Name = new string('n', ClusterLimits.NameMaxLength + 1);
            input.Code = new string('c', ClusterLimits.CodeMaxLength + 1);

            var messages = Messages(input);

            Assert.Contains(DioceseMessages.NameTooLong, messages);
            Assert.Contains(DioceseMessages.CodeTooLong, messages);
        }

        [Fact]
        public void Update_WithoutId_Fails()
        {
            var valid = Valid();
            var input = new ClusterUpdateDTO { Name = valid.Name, ParishIds = valid.ParishIds, MainParishId = valid.MainParishId };

            Assert.Equal(DioceseMessages.ClusterIdRequired, Assert.Single(new ClusterUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_CompleteForm_IsValid()
        {
            var valid = Valid();
            var input = new ClusterUpdateDTO { Id = 3, Name = valid.Name, ParishIds = valid.ParishIds, MainParishId = valid.MainParishId };

            Assert.True(new ClusterUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Query_InvalidParishFilter_Fails()
        {
            Assert.Equal(DioceseMessages.ClusterFilterParishInvalid, Assert.Single(new ClusterQueryDTOValidator().Validate(new ClusterQueryDTO { ParishId = 0 }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_NoFilter_IsValid()
        {
            Assert.True(new ClusterQueryDTOValidator().Validate(new ClusterQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void Name_WithMarkup_FailsWithTheHtmlMessage(string value)
        {
            var input = Valid();
            input.Name = value;

            string[] messages = [.. new ClusterDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(messages, message => message.EndsWith(" Must Not Contain HTML Tags.", StringComparison.Ordinal));
        }
    }
}
