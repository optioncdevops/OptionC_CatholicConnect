namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomer
{
    /// <summary>
    /// Tests for the owner decision that "apply to child parishes" is not used any more: the property stays on the DTO and the result so the contract is stable, but no SQL parameter carries it, so the
    /// request can never switch it on, and the status reason code of a missing token budget is not a constant any more.
    /// </summary>
    public class AICustomerApplyToChildParishesTests
    {
        /// <summary>
        /// There is no SQL parameter name for the flag in any parameter class: the repository cannot send it.
        /// </summary>
        [Fact]
        public void Params_HoldNoApplyToChildParishesParameter()
        {
            var fields = typeof(CatholicConnect.AIAssistant.Infrastructure.Params).GetNestedTypes().SelectMany(type => type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static));

            Assert.DoesNotContain(fields, field => field.Name.Contains("ApplyToChildParishes", StringComparison.Ordinal));
        }

        /// <summary>
        /// The property is kept on the save DTO and on the result (a stable contract) and defaults to false.
        /// </summary>
        [Fact]
        public void Contract_KeepsTheProperty_DefaultFalse()
        {
            Assert.False(new AICustomerBaseDTO().ApplyToChildParishes);
            Assert.False(new AICustomerBaseResult().ApplyToChildParishes);
        }

        /// <summary>
        /// The retired reason code 1 (no token budget) has no constant and no text; the key limit reason is code 4.
        /// </summary>
        [Fact]
        public void StatusReason_CodeOneIsRetired_AndCodeFourIsTheKeyLimit()
        {
            Assert.DoesNotContain(typeof(AICustomerStatusReason).GetFields(), field => field.IsLiteral && Equals(field.GetRawConstantValue(), 1));
            Assert.Equal(4, AICustomerStatusReason.KeyLimitReached);
            Assert.Equal("The token limit of the key has been reached.", AICustomerStatusReasonTexts.GetText(AICustomerStatusReason.KeyLimitReached));
            Assert.Equal(string.Empty, AICustomerStatusReasonTexts.GetText(1));
        }
    }
}
