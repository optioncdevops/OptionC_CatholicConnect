namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for the cleaning of a provider's error text before it is written to the server log.
    /// </summary>
    public class AIAdapterTransportRedactTests
    {
        /// <summary>
        /// A key-like run is hidden, whitespace is collapsed and a normal sentence stays readable.
        /// </summary>
        [Fact]
        public void Redact_HidesKeyLikeRunsAndKeepsTheSentence()
        {
            string cleaned = AIAdapterTransport.Redact("  Incorrect key  provided: xai-AbCdEfGhIjKlMnOpQrStUvWxYz0123456789 for team\n7.  ");

            Assert.Equal("Incorrect key provided: *** for team 7.", cleaned);
        }

        /// <summary>
        /// Nothing, blank text and an overlong text give an empty string, an empty string and a cut text.
        /// </summary>
        [Fact]
        public void Redact_HandlesNothingBlankAndLongText()
        {
            Assert.Equal(string.Empty, AIAdapterTransport.Redact(null));
            Assert.Equal(string.Empty, AIAdapterTransport.Redact("   "));
            Assert.Equal(300, AIAdapterTransport.Redact(string.Join(' ', Enumerable.Repeat("word", 200))).Length);
        }
    }
}
