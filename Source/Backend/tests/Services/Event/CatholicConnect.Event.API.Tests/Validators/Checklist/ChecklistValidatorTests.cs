namespace CatholicConnect.Event.API.Tests.Validators.Checklist
{
    /// <summary>
    /// Tests for the checklist task and task order validators (decisions P7-7 and P7-8): each rule with a valid value and each failing value with its message.
    /// </summary>
    public class ChecklistValidatorTests
    {
        private static ChecklistTaskDTO Valid()
        {
            return new ChecklistTaskDTO { Title = "Book the hall", DueDate = "2026-12-01", CategoryId = 9, AssignedUserId = 2 };
        }

        private static string[] Messages(ChecklistTaskDTO input)
        {
            return [.. new ChecklistTaskDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Task_Valid_HasNoError()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Task_TitleOnly_IsValid()
        {
            Assert.Empty(Messages(new ChecklistTaskDTO { Title = "Book the hall" }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void Task_TitleMissing_FailsWithTitleRequired(string title)
        {
            var input = Valid();
            input.Title = title;

            Assert.Equal([EventMessages.TaskTitleRequired], Messages(input));
        }

        [Fact]
        public void Task_TitleOf201_FailsWithTitleRequired()
        {
            var input = Valid();
            input.Title = new string('t', ChecklistLimits.TitleMaxLength + 1);

            Assert.Equal([EventMessages.TaskTitleRequired], Messages(input));
        }

        [Fact]
        public void Task_DueDateNotADate_FailsWithDueDateFormatInvalid()
        {
            var input = Valid();
            input.DueDate = "12/01/2026";

            Assert.Equal([EventMessages.TaskDueDateFormatInvalid], Messages(input));
        }

        [Fact]
        public void Task_CategoryZero_FailsWithCategoryInvalid()
        {
            var input = Valid();
            input.CategoryId = 0;

            Assert.Equal([EventMessages.OperationsCategoryInvalid], Messages(input));
        }

        [Fact]
        public void Task_UserZero_FailsWithUserInvalid()
        {
            var input = Valid();
            input.AssignedUserId = 0;

            Assert.Equal([EventMessages.TaskUserInvalid], Messages(input));
        }

        [Fact]
        public void Order_FiveHundredDistinct_IsValid()
        {
            Assert.True(new ChecklistOrderDTOValidator().Validate(new ChecklistOrderDTO { Ids = [.. Enumerable.Range(1, ChecklistLimits.TasksMax)] }).IsValid);
        }

        [Theory]
        [InlineData(new int[0])]
        [InlineData(new[] { 4, 4 })]
        [InlineData(new[] { -1 })]
        public void Order_EmptyDuplicateOrNegative_FailsWithIdsInvalid(int[] ids)
        {
            var errors = new ChecklistOrderDTOValidator().Validate(new ChecklistOrderDTO { Ids = [.. ids] }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([EventMessages.TaskOrderIdsInvalid], errors);
        }

        [Fact]
        public void Order_FiveHundredAndOne_FailsWithIdsInvalid()
        {
            Assert.False(new ChecklistOrderDTOValidator().Validate(new ChecklistOrderDTO { Ids = [.. Enumerable.Range(1, ChecklistLimits.TasksMax + 1)] }).IsValid);
        }
    }
}
