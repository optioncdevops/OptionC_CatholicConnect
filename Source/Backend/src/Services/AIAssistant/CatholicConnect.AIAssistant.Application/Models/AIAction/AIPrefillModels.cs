namespace CatholicConnect.AIAssistant.Application.Models.AIAction
{
    /// <summary>
    /// One column of a pasted table that fills one field of an add form.
    /// </summary>
    public sealed class AIPrefillField
    {
        /// <summary>Gets the name of the form field the value goes to (the name the portal's form uses, for example name or addressLine1).</summary>
        public required string Key { get; init; }

        /// <summary>Gets the field label in English, shown in the list of fields that are still empty.</summary>
        public required string LabelEn { get; init; }

        /// <summary>Gets the field label in Spanish.</summary>
        public required string LabelEs { get; init; }

        /// <summary>Gets the column headers that name this field, in the comparable form (lower case, no accents, single spaces).</summary>
        public required IReadOnlyList<string> Headers { get; init; }

        /// <summary>Gets a value indicating whether the form refuses a save while the field is empty.</summary>
        public bool Required { get; init; }

        /// <summary>Gets a value indicating whether the value is a date (read as month/day/year or year-month-day and written as yyyy-MM-dd).</summary>
        public bool IsDate { get; init; }

        /// <summary>Gets a value indicating whether the value is a phone number (kept as the digits when it has ten).</summary>
        public bool IsPhone { get; init; }
    }

    /// <summary>
    /// One record read from a pasted table: the values it holds and the required fields it leaves empty.
    /// </summary>
    public sealed class AIPrefillRecord
    {
        /// <summary>Gets the name shown on the card (the record's name, or "Record 1").</summary>
        public required string Subject { get; init; }

        /// <summary>Gets the values by form field name.</summary>
        public required IReadOnlyDictionary<string, string> Values { get; init; }

        /// <summary>Gets the labels of the required fields that the table did not fill, in the chat language.</summary>
        public required IReadOnlyList<string> Missing { get; init; }
    }

    /// <summary>
    /// What a pasted table asks the chat to prepare: the add page and the records.
    /// </summary>
    public sealed class AIPrefillRequest
    {
        /// <summary>Gets the route of the add page the records are for.</summary>
        public required string Route { get; init; }

        /// <summary>Gets the records, in the order of the table.</summary>
        public required IReadOnlyList<AIPrefillRecord> Records { get; init; }
    }
}
