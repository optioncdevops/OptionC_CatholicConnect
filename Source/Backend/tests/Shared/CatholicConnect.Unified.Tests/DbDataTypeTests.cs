namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="DbDataType"/>: the numbers are stored and exchanged, so they must never be renumbered.
    /// </summary>
    public class DbDataTypeTests
    {
        [Theory]
        [InlineData(DbDataType.BigInt, 0)]
        [InlineData(DbDataType.Boolean, 1)]
        [InlineData(DbDataType.Byte, 2)]
        [InlineData(DbDataType.Char, 3)]
        [InlineData(DbDataType.Date, 4)]
        [InlineData(DbDataType.DateTime, 5)]
        [InlineData(DbDataType.SmallDateTime, 6)]
        [InlineData(DbDataType.Decimal, 7)]
        [InlineData(DbDataType.Double, 8)]
        [InlineData(DbDataType.Money, 9)]
        [InlineData(DbDataType.Int, 10)]
        [InlineData(DbDataType.Int16, 11)]
        [InlineData(DbDataType.Int32, 12)]
        [InlineData(DbDataType.Int64, 13)]
        [InlineData(DbDataType.SByte, 14)]
        [InlineData(DbDataType.Single, 15)]
        [InlineData(DbDataType.String, 16)]
        [InlineData(DbDataType.TimeSpan, 17)]
        [InlineData(DbDataType.UInt16, 18)]
        [InlineData(DbDataType.UInt32, 19)]
        [InlineData(DbDataType.UInt64, 20)]
        [InlineData(DbDataType.ByteArray, 21)]
        [InlineData(DbDataType.VarChar, 22)]
        [InlineData(DbDataType.NVarChar, 23)]
        [InlineData(DbDataType.None, 24)]
        [InlineData(DbDataType.Memo, 25)]
        [InlineData(DbDataType.Blob, 26)]
        [InlineData(DbDataType.Text, 27)]
        [InlineData(DbDataType.Xml, 28)]
        [InlineData(DbDataType.Bit, 29)]
        [InlineData(DbDataType.NText, 30)]
        public void Value_Type_HasItsStoredNumber(DbDataType type, int expected)
        {
            Assert.Equal(expected, (int)type);
        }
    }
}
