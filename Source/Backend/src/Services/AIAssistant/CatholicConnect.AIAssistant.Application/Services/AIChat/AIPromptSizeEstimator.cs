namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// Estimates the size of the system prompt in tokens (characters divided by <see cref="CharsPerToken"/>, rounded up; no tokenizer, no call) and decides where the provider is asked to cache it.
    /// A provider caches a prompt prefix only when it has a minimum number of tokens (about 1024 for the usual models); asking for a cache that is too small is useless and costs more on providers that
    /// bill a cache write at a higher price. Pure functions, no state.
    /// </summary>
    public static class AIPromptSizeEstimator
    {
        /// <summary>
        /// The characters one token is estimated to hold. Four is the usual figure for English text; the packs are compact lines with many short codes and Spanish has longer words, so the estimate
        /// may be a little low or high: it only has to tell a prefix of a few hundred tokens from one of a few thousand.
        /// </summary>
        public const int CharsPerToken = 4;

        /// <summary>The most blocks of the stable start that are marked as a cache breakpoint: the rules block and the page block (the provider allows four breakpoints in a request).</summary>
        public const int MaxBreakpoints = 2;

        /// <summary>
        /// Estimates the tokens of a text.
        /// </summary>
        /// <param name="text">The text; null or empty gives 0.</param>
        /// <returns>The characters divided by <see cref="CharsPerToken"/>, rounded up.</returns>
        public static int EstimateTokens(string? text)
        {
            return string.IsNullOrEmpty(text) ? 0 : (text.Length + CharsPerToken - 1) / CharsPerToken;
        }

        /// <summary>
        /// Estimates the tokens of the first blocks of a prompt.
        /// </summary>
        /// <param name="blocks">The prompt blocks, in order.</param>
        /// <param name="blockCount">How many blocks from the start to add up (more than the list holds means all).</param>
        /// <returns>The sum of the estimates of those blocks.</returns>
        public static int EstimatePrefixTokens(IReadOnlyList<AIPromptBlock> blocks, int blockCount)
        {
            ArgumentNullException.ThrowIfNull(blocks);
            return blocks.Take(Math.Max(blockCount, 0)).Sum(block => EstimateTokens(block.Text));
        }

        /// <summary>
        /// Sets the cache breakpoints of a prompt. The first <paramref name="stableBlockCount"/> blocks are the stable start (the fixed instructions, the rules pack, the page pack); the blocks after it
        /// (the account's name, language and tone) differ per account and are never cached. A breakpoint goes on each of the LAST TWO stable blocks whose prefix (that block and everything before it)
        /// has at least <paramref name="minPrefixTokens"/> estimated tokens: when the rules prefix alone is large enough, a user on another page still reads the cached rules prefix; when only the
        /// whole stable start is large enough, only the last stable block carries the breakpoint; when even the whole stable start is too small, no block is marked.
        /// Every other block is set to no breakpoint, so this call is the one place that decides.
        /// </summary>
        /// <param name="blocks">The prompt blocks, in order; their <see cref="AIPromptBlock.CacheBreakpoint"/> is set here.</param>
        /// <param name="stableBlockCount">How many blocks from the start are the stable start.</param>
        /// <param name="minPrefixTokens">The fewest estimated tokens a prefix needs to be worth caching.</param>
        /// <returns>The estimated tokens of the whole stable start and the number of breakpoints set.</returns>
        public static AIPromptCachePlan PlanCache(IReadOnlyList<AIPromptBlock> blocks, int stableBlockCount, int minPrefixTokens)
        {
            ArgumentNullException.ThrowIfNull(blocks);
            int stable = Math.Clamp(stableBlockCount, 0, blocks.Count);
            var plan = new AIPromptCachePlan { EstimatedPrefixTokens = EstimatePrefixTokens(blocks, stable) };
            for (int index = 0; index < blocks.Count; index++)
            {
                bool candidate = index < stable && index >= stable - MaxBreakpoints;
                bool mark = candidate && EstimatePrefixTokens(blocks, index + 1) >= minPrefixTokens;
                blocks[index].CacheBreakpoint = mark;
                if (mark)
                {
                    plan.BreakpointCount++;
                }
            }

            return plan;
        }
    }
}
