namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIPromptSizeEstimator"/>: the token estimate, and the decision where the provider is asked to cache the stable start of the prompt
    /// (two breakpoints, one breakpoint, or none when the start is too small) with the account block after it never cached.
    /// </summary>
    public class AIPromptSizeEstimatorTests
    {
        private static AIPromptBlock Block(int tokens)
        {
            return new AIPromptBlock { Text = new string('x', tokens * AIPromptSizeEstimator.CharsPerToken) };
        }

        /// <summary>
        /// The estimate is the characters divided by four, rounded up, and empty text is zero.
        /// </summary>
        /// <param name="length">The number of characters.</param>
        /// <param name="expected">The estimated tokens.</param>
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(4, 1)]
        [InlineData(5, 2)]
        [InlineData(4096, 1024)]
        [InlineData(4097, 1025)]
        public void EstimateTokens_Text_IsCharsOverFourRoundedUp(int length, int expected)
        {
            Assert.Equal(expected, AIPromptSizeEstimator.EstimateTokens(new string('a', length)));
            Assert.Equal(0, AIPromptSizeEstimator.EstimateTokens(null));
            Assert.Equal(0, AIPromptSizeEstimator.EstimateTokens(string.Empty));
        }

        /// <summary>
        /// The prefix estimate adds up the first blocks only; a count larger than the list means all blocks and a count below one means none.
        /// </summary>
        [Fact]
        public void EstimatePrefixTokens_FirstBlocks_AreAddedUp()
        {
            AIPromptBlock[] blocks = [Block(100), Block(200), Block(300)];

            Assert.Equal(100, AIPromptSizeEstimator.EstimatePrefixTokens(blocks, 1));
            Assert.Equal(300, AIPromptSizeEstimator.EstimatePrefixTokens(blocks, 2));
            Assert.Equal(600, AIPromptSizeEstimator.EstimatePrefixTokens(blocks, 3));
            Assert.Equal(600, AIPromptSizeEstimator.EstimatePrefixTokens(blocks, 9));
            Assert.Equal(0, AIPromptSizeEstimator.EstimatePrefixTokens(blocks, 0));
            Assert.Equal(0, AIPromptSizeEstimator.EstimatePrefixTokens(blocks, -1));
            Assert.Throws<ArgumentNullException>(() => AIPromptSizeEstimator.EstimatePrefixTokens(null!, 1));
        }

        /// <summary>
        /// When the fixed instructions and the rules pack alone reach the minimum, both the rules block and the page block carry a breakpoint (a user on another page still reads the rules prefix); the
        /// instructions block and the account block carry none.
        /// </summary>
        [Fact]
        public void PlanCache_RulesPrefixAlreadyLargeEnough_MarksTheRulesAndThePageBlock()
        {
            List<AIPromptBlock> blocks = [Block(200), Block(1000), Block(500), Block(30)];

            var plan = AIPromptSizeEstimator.PlanCache(blocks, 3, 1024);

            Assert.Equal(2, plan.BreakpointCount);
            Assert.False(plan.IsSkipped);
            Assert.Equal(1700, plan.EstimatedPrefixTokens);
            Assert.Equal([false, true, true, false], blocks.Select(block => block.CacheBreakpoint));
        }

        /// <summary>
        /// When only the whole stable start reaches the minimum, only the last stable block (the page block) carries the breakpoint.
        /// </summary>
        [Fact]
        public void PlanCache_OnlyTheWholeStableStartLargeEnough_MarksThePageBlockOnly()
        {
            List<AIPromptBlock> blocks = [Block(200), Block(500), Block(500), Block(30)];

            var plan = AIPromptSizeEstimator.PlanCache(blocks, 3, 1024);

            Assert.Equal(1, plan.BreakpointCount);
            Assert.Equal([false, false, true, false], blocks.Select(block => block.CacheBreakpoint));
        }

        /// <summary>
        /// When even the whole stable start is below the minimum, no block is marked and the plan says that caching is skipped.
        /// </summary>
        [Fact]
        public void PlanCache_StableStartTooSmall_MarksNothing()
        {
            List<AIPromptBlock> blocks = [Block(200), Block(300), Block(100), Block(30)];

            var plan = AIPromptSizeEstimator.PlanCache(blocks, 3, 1024);

            Assert.Equal(0, plan.BreakpointCount);
            Assert.True(plan.IsSkipped);
            Assert.Equal(600, plan.EstimatedPrefixTokens);
            Assert.All(blocks, block => Assert.False(block.CacheBreakpoint));
        }

        /// <summary>
        /// The account block is never counted in the stable start and never marked, however large it is; the exact minimum counts (a prefix of exactly the minimum is cached).
        /// </summary>
        [Fact]
        public void PlanCache_AccountBlockIsNeverCounted_AndTheMinimumIsInclusive()
        {
            List<AIPromptBlock> huge = [Block(10), Block(10), Block(10), Block(5000)];
            List<AIPromptBlock> exact = [Block(24), Block(500), Block(500), Block(1)];
            List<AIPromptBlock> oneBelow = [Block(23), Block(500), Block(500), Block(1)];

            Assert.True(AIPromptSizeEstimator.PlanCache(huge, 3, 1024).IsSkipped);
            Assert.False(huge[3].CacheBreakpoint);
            Assert.False(AIPromptSizeEstimator.PlanCache(exact, 3, 1024).IsSkipped);
            Assert.True(AIPromptSizeEstimator.PlanCache(oneBelow, 3, 1024).IsSkipped);
        }

        /// <summary>
        /// The plan sets every flag, so a block that was marked before is cleared when the start is too small; no plan marks more than two blocks (the provider allows four).
        /// </summary>
        [Fact]
        public void PlanCache_OverwritesEarlierFlagsAndNeverMarksMoreThanTwo()
        {
            List<AIPromptBlock> blocks = [Block(2000), Block(2000), Block(2000), Block(2000), Block(2000)];
            foreach (var block in blocks)
            {
                block.CacheBreakpoint = true;
            }

            var plan = AIPromptSizeEstimator.PlanCache(blocks, 5, 1024);

            Assert.Equal(AIPromptSizeEstimator.MaxBreakpoints, plan.BreakpointCount);
            Assert.Equal([false, false, false, true, true], blocks.Select(block => block.CacheBreakpoint));
            AIPromptSizeEstimator.PlanCache(blocks, 5, 1_000_000);
            Assert.All(blocks, block => Assert.False(block.CacheBreakpoint));
        }

        /// <summary>
        /// A stable count larger than the list, zero or negative is handled: nothing throws and an empty list gives an empty plan.
        /// </summary>
        [Fact]
        public void PlanCache_UnusualCounts_AreHandled()
        {
            List<AIPromptBlock> blocks = [Block(2000)];

            Assert.Equal(1, AIPromptSizeEstimator.PlanCache(blocks, 9, 1024).BreakpointCount);
            Assert.Equal(0, AIPromptSizeEstimator.PlanCache(blocks, 0, 1024).BreakpointCount);
            Assert.Equal(0, AIPromptSizeEstimator.PlanCache(blocks, -3, 1024).BreakpointCount);
            Assert.Equal(0, AIPromptSizeEstimator.PlanCache([], 3, 1024).BreakpointCount);
            Assert.Throws<ArgumentNullException>(() => AIPromptSizeEstimator.PlanCache(null!, 3, 1024));
        }
    }
}
