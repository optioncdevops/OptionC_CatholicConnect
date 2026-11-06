namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="DefaultNumber"/>: each name spells its numeric value.
    /// </summary>
    public class DefaultNumberTests
    {
        [Theory]
        [InlineData(DefaultNumber.NegativeOne, -1)]
        [InlineData(DefaultNumber.Zero, 0)]
        [InlineData(DefaultNumber.One, 1)]
        [InlineData(DefaultNumber.Two, 2)]
        [InlineData(DefaultNumber.Three, 3)]
        [InlineData(DefaultNumber.Four, 4)]
        [InlineData(DefaultNumber.Five, 5)]
        [InlineData(DefaultNumber.Six, 6)]
        [InlineData(DefaultNumber.Seven, 7)]
        [InlineData(DefaultNumber.Eight, 8)]
        [InlineData(DefaultNumber.Nine, 9)]
        [InlineData(DefaultNumber.Ten, 10)]
        [InlineData(DefaultNumber.Eleven, 11)]
        [InlineData(DefaultNumber.Twelve, 12)]
        [InlineData(DefaultNumber.Thirteen, 13)]
        [InlineData(DefaultNumber.Fourteen, 14)]
        [InlineData(DefaultNumber.Fifteen, 15)]
        [InlineData(DefaultNumber.Sixteen, 16)]
        [InlineData(DefaultNumber.Seventeen, 17)]
        [InlineData(DefaultNumber.Eighteen, 18)]
        public void Value_Name_SpellsItsNumber(DefaultNumber number, int expected)
        {
            Assert.Equal(expected, (int)number);
        }
    }
}
