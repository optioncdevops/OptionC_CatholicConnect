namespace CatholicConnect.Unified.Enums
{
    /// <summary>
    /// Data types used to describe database parameters and columns. The numeric values are fixed (they may be stored
    /// or exchanged), so never renumber a member; add new members at the end.
    /// </summary>
    public enum DbDataType
    {
        /// <summary>64-bit integer (bigint).</summary>
        BigInt = 0,

        /// <summary>True or false (boolean).</summary>
        Boolean = 1,

        /// <summary>Unsigned 8-bit integer.</summary>
        Byte = 2,

        /// <summary>Fixed-length text (char).</summary>
        Char = 3,

        /// <summary>Calendar date without time.</summary>
        Date = 4,

        /// <summary>Date and time.</summary>
        DateTime = 5,

        /// <summary>Date and time with minute precision.</summary>
        SmallDateTime = 6,

        /// <summary>Exact decimal number.</summary>
        Decimal = 7,

        /// <summary>Double-precision floating-point number.</summary>
        Double = 8,

        /// <summary>Currency amount.</summary>
        Money = 9,

        /// <summary>Integer (int).</summary>
        Int = 10,

        /// <summary>16-bit integer.</summary>
        Int16 = 11,

        /// <summary>32-bit integer.</summary>
        Int32 = 12,

        /// <summary>64-bit integer.</summary>
        Int64 = 13,

        /// <summary>Signed 8-bit integer.</summary>
        SByte = 14,

        /// <summary>Single-precision floating-point number.</summary>
        Single = 15,

        /// <summary>Text.</summary>
        String = 16,

        /// <summary>Time interval.</summary>
        TimeSpan = 17,

        /// <summary>Unsigned 16-bit integer.</summary>
        UInt16 = 18,

        /// <summary>Unsigned 32-bit integer.</summary>
        UInt32 = 19,

        /// <summary>Unsigned 64-bit integer.</summary>
        UInt64 = 20,

        /// <summary>Binary data as a byte array.</summary>
        ByteArray = 21,

        /// <summary>Variable-length text (varchar).</summary>
        VarChar = 22,

        /// <summary>Variable-length Unicode text (nvarchar).</summary>
        NVarChar = 23,

        /// <summary>No type.</summary>
        None = 24,

        /// <summary>Long text (memo).</summary>
        Memo = 25,

        /// <summary>Large binary object.</summary>
        Blob = 26,

        /// <summary>Long text (text).</summary>
        Text = 27,

        /// <summary>XML document.</summary>
        Xml = 28,

        /// <summary>Single bit (bit).</summary>
        Bit = 29,

        /// <summary>Long Unicode text (ntext).</summary>
        NText = 30
    }
}
