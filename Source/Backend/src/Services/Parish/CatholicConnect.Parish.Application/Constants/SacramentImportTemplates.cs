namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// One column of a register import sheet: the header the template writes and the reader expects, where the cell goes in the row, and how the template helps
    /// the person filling it (a date column, a list of choices).
    /// </summary>
    public sealed class SacramentImportColumn
    {
        /// <summary>Gets the column header ("*" marks a required value).</summary>
        public required string Header { get; init; }

        /// <summary>Gets the action that copies the cell text into the row.</summary>
        public required Action<SacramentImportRowDTO, string?> Assign { get; init; }

        /// <summary>Gets a value indicating whether the column holds a date (yyyy-MM-dd).</summary>
        public bool IsDate { get; init; }

        /// <summary>Gets the values the template offers.</summary>
        public IReadOnlyList<string> Choices { get; init; } = [];

        /// <summary>
        /// Creates a text column.
        /// </summary>
        /// <param name="header">The header.</param>
        /// <param name="assign">Copies the cell text into the row.</param>
        /// <returns>The column.</returns>
        public static SacramentImportColumn Text(string header, Action<SacramentImportRowDTO, string?> assign)
        {
            return new SacramentImportColumn { Header = header, Assign = assign };
        }

        /// <summary>
        /// Creates a date column.
        /// </summary>
        /// <param name="header">The header.</param>
        /// <param name="assign">Copies the cell text into the row.</param>
        /// <returns>The column.</returns>
        public static SacramentImportColumn Date(string header, Action<SacramentImportRowDTO, string?> assign)
        {
            return new SacramentImportColumn { Header = header, Assign = assign, IsDate = true };
        }

        /// <summary>
        /// Creates a column with a list of choices.
        /// </summary>
        /// <param name="header">The header.</param>
        /// <param name="assign">Copies the cell text into the row.</param>
        /// <param name="choices">The values the template offers.</param>
        /// <returns>The column.</returns>
        public static SacramentImportColumn Choice(string header, Action<SacramentImportRowDTO, string?> assign, IReadOnlyList<string> choices)
        {
            return new SacramentImportColumn { Header = header, Assign = assign, Choices = choices };
        }
    }

    /// <summary>
    /// The register texts of the error messages of an import (the same as the register form).
    /// </summary>
    public sealed class SacramentImportTexts
    {
        /// <summary>Gets the register's "Id Is Required." text.</summary>
        public required string CodeRequired { get; init; }

        /// <summary>Gets the register's code length text.</summary>
        public required string CodeTooLong { get; init; }

        /// <summary>Gets the register's code used text.</summary>
        public required string CodeExists { get; init; }

        /// <summary>Gets the register's date required text.</summary>
        public required string DateRequired { get; init; }

        /// <summary>Gets the register's date in the future text.</summary>
        public required string DateInFuture { get; init; }

        /// <summary>Gets the baptism rule text (the spouse text for matrimony).</summary>
        public required string BaptismRequired { get; init; }

        /// <summary>Gets the first name required text (the groom's for matrimony).</summary>
        public required string FirstNameRequired { get; init; }

        /// <summary>Gets the last name required text (the groom's for matrimony).</summary>
        public required string LastNameRequired { get; init; }

        /// <summary>Gets the text of a birth after the sacrament.</summary>
        public required string BirthAfterSacrament { get; init; }
    }

    /// <summary>
    /// The definition of one register import: the kind, the sheet, the name the logs use, the columns, and the message of each error bit of a row (the register's
    /// own texts, the same as the form).
    /// </summary>
    public sealed class SacramentImportDefinition
    {
        /// <summary>Gets the register.</summary>
        public required SacramentImportKind Kind { get; init; }

        /// <summary>Gets the name of the sheet.</summary>
        public required string SheetName { get; init; }

        /// <summary>Gets the name of the import in the log texts.</summary>
        public required string LogName { get; init; }

        /// <summary>Gets the columns of the sheet, in order.</summary>
        public required IReadOnlyList<SacramentImportColumn> Columns { get; init; }

        /// <summary>Gets the message of each error bit.</summary>
        public required IReadOnlyList<KeyValuePair<SacramentImportErrors, string>> Errors { get; init; }
    }

    /// <summary>
    /// The four register imports (baptism, holy eucharist, confirmation, matrimony): their sheets, the conversion of the read rows and the error messages. The
    /// legacy templates (GemBox files in the public wwwroot folder) are replaced by workbooks built from these definitions.
    /// </summary>
    public static class SacramentImportTemplates
    {
        /// <summary>The sheet of the baptism import.</summary>
        public const string BaptismSheet = "Baptism";

        /// <summary>The sheet of the holy eucharist import.</summary>
        public const string EucharistSheet = "Holy Eucharist";

        /// <summary>The sheet of the confirmation import.</summary>
        public const string ConfirmationSheet = "Confirmation";

        /// <summary>The sheet of the matrimony import.</summary>
        public const string MatrimonySheet = "Matrimony";

        /// <summary>The header of the member code column of the one-person registers.</summary>
        public const string MemberCode = "Member Id";

        /// <summary>The header of the first name column.</summary>
        public const string FirstName = "First Name *";

        /// <summary>The header of the middle name column.</summary>
        public const string MiddleName = "Middle Name";

        /// <summary>The header of the last name column.</summary>
        public const string LastName = "Last Name *";

        /// <summary>The header of the father's name column (optional on the later registers).</summary>
        public const string FatherName = "Father Name";

        /// <summary>The header of the mother's name column (optional on the later registers).</summary>
        public const string MotherName = "Mother Name";

        /// <summary>The header of the minister column.</summary>
        public const string Minister = "Minister *";

        /// <summary>The baptism import.</summary>
        public static SacramentImportDefinition Baptism { get; } = new()
        {
            Kind = SacramentImportKind.Baptism,
            SheetName = BaptismSheet,
            LogName = "baptism",
            Columns =
            [
                SacramentImportColumn.Text("Baptism Id", (row, value) => row.Code = value),
                SacramentImportColumn.Text(MemberCode, (row, value) => row.MemberCode = value),
                SacramentImportColumn.Text(FirstName, (row, value) => row.FirstName = value),
                SacramentImportColumn.Text(MiddleName, (row, value) => row.MiddleName = value),
                SacramentImportColumn.Text(LastName, (row, value) => row.LastName = value),
                SacramentImportColumn.Choice("Gender *", (row, value) => row.Gender = value, ImportChoices.Genders),
                SacramentImportColumn.Date("Date Of Birth", (row, value) => row.DateOfBirth = value),
                SacramentImportColumn.Text("Place Of Birth", (row, value) => row.PlaceOfBirth = value),
                SacramentImportColumn.Text("Father Name *", (row, value) => row.FatherName = value),
                SacramentImportColumn.Text("Mother Name *", (row, value) => row.MotherName = value),
                SacramentImportColumn.Text("Baptism Name *", (row, value) => row.ChristianName = value),
                SacramentImportColumn.Date("Date Of Baptism *", (row, value) => row.SacramentDate = value),
                SacramentImportColumn.Text("Place Of Baptism *", (row, value) => row.Place = value),
                SacramentImportColumn.Text(Minister, (row, value) => row.MinisterName = value),
                SacramentImportColumn.Text("God Father Name", (row, value) => row.FirstPerson = value),
                SacramentImportColumn.Text("God Mother Name", (row, value) => row.SecondPerson = value),
                .. RegisterColumns()
            ],
            Errors = Messages(new SacramentImportTexts
            {
                CodeRequired = ParishMessages.BaptismCodeRequired,
                CodeTooLong = ParishMessages.BaptismCodeTooLong,
                CodeExists = ParishMessages.BaptismCodeExists,
                DateRequired = ParishMessages.BaptismDateRequired,
                DateInFuture = ParishMessages.BaptismDateInFuture,
                BaptismRequired = ParishMessages.BaptismRequired,
                FirstNameRequired = ParishMessages.FirstNameRequired,
                LastNameRequired = ParishMessages.LastNameRequired,
                BirthAfterSacrament = ParishMessages.BaptismBeforeBirth
            })
        };

        /// <summary>The holy eucharist import.</summary>
        public static SacramentImportDefinition Eucharist { get; } = new()
        {
            Kind = SacramentImportKind.Eucharist,
            SheetName = EucharistSheet,
            LogName = "holy eucharist",
            Columns =
            [
                SacramentImportColumn.Text("Eucharist Id", (row, value) => row.Code = value),
                SacramentImportColumn.Text(MemberCode, (row, value) => row.MemberCode = value),
                SacramentImportColumn.Text(FirstName, (row, value) => row.FirstName = value),
                SacramentImportColumn.Text(MiddleName, (row, value) => row.MiddleName = value),
                SacramentImportColumn.Text(LastName, (row, value) => row.LastName = value),
                SacramentImportColumn.Text(FatherName, (row, value) => row.FatherName = value),
                SacramentImportColumn.Text(MotherName, (row, value) => row.MotherName = value),
                SacramentImportColumn.Date("Date Of Holy Eucharist *", (row, value) => row.SacramentDate = value),
                SacramentImportColumn.Date("Date Of Reconciliation", (row, value) => row.OtherDate = value),
                SacramentImportColumn.Text("Place Of Holy Eucharist *", (row, value) => row.Place = value),
                SacramentImportColumn.Text(Minister, (row, value) => row.MinisterName = value),
                .. RegisterColumns()
            ],
            Errors = Messages(new SacramentImportTexts
            {
                CodeRequired = ParishMessages.EucharistCodeRequired,
                CodeTooLong = ParishMessages.EucharistCodeTooLong,
                CodeExists = ParishMessages.EucharistCodeExists,
                DateRequired = ParishMessages.EucharistDateRequired,
                DateInFuture = ParishMessages.EucharistDateInFuture,
                BaptismRequired = ParishMessages.BaptismRequired,
                FirstNameRequired = ParishMessages.FirstNameRequired,
                LastNameRequired = ParishMessages.LastNameRequired,
                BirthAfterSacrament = ParishMessages.BaptismBeforeBirth
            })
        };

        /// <summary>The confirmation import.</summary>
        public static SacramentImportDefinition Confirmation { get; } = new()
        {
            Kind = SacramentImportKind.Confirmation,
            SheetName = ConfirmationSheet,
            LogName = "confirmation",
            Columns =
            [
                SacramentImportColumn.Text("Confirmation Id", (row, value) => row.Code = value),
                SacramentImportColumn.Text(MemberCode, (row, value) => row.MemberCode = value),
                SacramentImportColumn.Text(FirstName, (row, value) => row.FirstName = value),
                SacramentImportColumn.Text(MiddleName, (row, value) => row.MiddleName = value),
                SacramentImportColumn.Text(LastName, (row, value) => row.LastName = value),
                SacramentImportColumn.Text(FatherName, (row, value) => row.FatherName = value),
                SacramentImportColumn.Text(MotherName, (row, value) => row.MotherName = value),
                SacramentImportColumn.Text("Confirmation Name", (row, value) => row.ChristianName = value),
                SacramentImportColumn.Date("Date Of Confirmation *", (row, value) => row.SacramentDate = value),
                SacramentImportColumn.Text("Sponsor Name", (row, value) => row.FirstPerson = value),
                SacramentImportColumn.Text("Place Of Confirmation *", (row, value) => row.Place = value),
                SacramentImportColumn.Text(Minister, (row, value) => row.MinisterName = value),
                .. RegisterColumns()
            ],
            Errors = Messages(new SacramentImportTexts
            {
                CodeRequired = ParishMessages.ConfirmationCodeRequired,
                CodeTooLong = ParishMessages.ConfirmationCodeTooLong,
                CodeExists = ParishMessages.ConfirmationCodeExists,
                DateRequired = ParishMessages.ConfirmationDateRequired,
                DateInFuture = ParishMessages.ConfirmationDateInFuture,
                BaptismRequired = ParishMessages.BaptismRequired,
                FirstNameRequired = ParishMessages.FirstNameRequired,
                LastNameRequired = ParishMessages.LastNameRequired,
                BirthAfterSacrament = ParishMessages.BaptismBeforeBirth
            })
        };

        /// <summary>The matrimony import (the groom in the person columns, the bride in the spouse columns).</summary>
        public static SacramentImportDefinition Matrimony { get; } = new()
        {
            Kind = SacramentImportKind.Matrimony,
            SheetName = MatrimonySheet,
            LogName = "matrimony",
            Columns =
            [
                SacramentImportColumn.Text("Matrimony Id", (row, value) => row.Code = value),
                SacramentImportColumn.Text("Groom Member Id", (row, value) => row.MemberCode = value),
                SacramentImportColumn.Text("Groom First Name *", (row, value) => row.FirstName = value),
                SacramentImportColumn.Text("Groom Middle Name", (row, value) => row.MiddleName = value),
                SacramentImportColumn.Text("Groom Last Name *", (row, value) => row.LastName = value),
                SacramentImportColumn.Date("Groom Date Of Birth", (row, value) => row.DateOfBirth = value),
                SacramentImportColumn.Text("Groom Father Name", (row, value) => row.FatherName = value),
                SacramentImportColumn.Text("Groom Mother Name", (row, value) => row.MotherName = value),
                SacramentImportColumn.Text("Bride Member Id", (row, value) => row.SpouseMemberCode = value),
                SacramentImportColumn.Text("Bride First Name *", (row, value) => row.SpouseFirstName = value),
                SacramentImportColumn.Text("Bride Middle Name", (row, value) => row.SpouseMiddleName = value),
                SacramentImportColumn.Text("Bride Last Name *", (row, value) => row.SpouseLastName = value),
                SacramentImportColumn.Date("Bride Date Of Birth", (row, value) => row.SpouseDateOfBirth = value),
                SacramentImportColumn.Text("Bride Father Name", (row, value) => row.SpouseFatherName = value),
                SacramentImportColumn.Text("Bride Mother Name", (row, value) => row.SpouseMotherName = value),
                SacramentImportColumn.Date("Date Of Marriage *", (row, value) => row.SacramentDate = value),
                SacramentImportColumn.Text("Witness 1 *", (row, value) => row.FirstPerson = value),
                SacramentImportColumn.Text("Witness 2 *", (row, value) => row.SecondPerson = value),
                SacramentImportColumn.Text("Place Of Marriage *", (row, value) => row.Place = value),
                SacramentImportColumn.Text(Minister, (row, value) => row.MinisterName = value),
                .. RegisterColumns()
            ],
            Errors = Messages(new SacramentImportTexts
            {
                CodeRequired = ParishMessages.MatrimonyCodeRequired,
                CodeTooLong = ParishMessages.MatrimonyCodeTooLong,
                CodeExists = ParishMessages.MatrimonyCodeExists,
                DateRequired = ParishMessages.MarriageDateRequired,
                DateInFuture = ParishMessages.MarriageDateInFuture,
                BaptismRequired = ParishMessages.SpouseBaptismRequired,
                FirstNameRequired = ParishMessages.GroomFirstNameRequired,
                LastNameRequired = ParishMessages.GroomLastNameRequired,
                BirthAfterSacrament = ParishMessages.SpouseBirthAfterMarriage
            })
        };

        /// <summary>
        /// Returns the definition of a register import.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <returns>The definition.</returns>
        public static SacramentImportDefinition For(SacramentImportKind kind)
        {
            return kind switch
            {
                SacramentImportKind.Baptism => Baptism,
                SacramentImportKind.Eucharist => Eucharist,
                SacramentImportKind.Confirmation => Confirmation,
                SacramentImportKind.Matrimony => Matrimony,
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
            };
        }

        /// <summary>
        /// Returns the sheet of a register import, for the template and for the reader.
        /// </summary>
        /// <param name="definition">The register import.</param>
        /// <returns>The one sheet of the workbook.</returns>
        public static IReadOnlyList<ExcelSheetDefinition> Sheets(SacramentImportDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            return
            [
                new ExcelSheetDefinition
                {
                    Name = definition.SheetName,
                    DataRows = ImportLimits.SacramentMaxRows,
                    Columns = [.. definition.Columns.Select(column => new ExcelColumnDefinition { Header = column.Header, IsDate = column.IsDate, Choices = column.Choices })]
                }
            ];
        }

        /// <summary>
        /// Converts the read rows of the sheet into the rows the procedure stages.
        /// </summary>
        /// <param name="definition">The register import.</param>
        /// <param name="rows">The rows read from the workbook.</param>
        /// <returns>The rows to stage.</returns>
        public static IReadOnlyList<SacramentImportRowDTO> ToRows(SacramentImportDefinition definition, IReadOnlyList<ExcelSheetRow> rows)
        {
            ArgumentNullException.ThrowIfNull(definition);
            ArgumentNullException.ThrowIfNull(rows);
            return
            [
                .. rows.Select(row =>
                {
                    var item = new SacramentImportRowDTO { RowNo = row.RowNumber };
                    foreach (var column in definition.Columns)
                    {
                        column.Assign(item, row.Text(column.Header));
                    }

                    return item;
                })
            ];
        }

        /// <summary>
        /// Returns the columns every register sheet ends with: the register book references, the notations and the remarks.
        /// </summary>
        /// <returns>The columns.</returns>
        public static IReadOnlyList<SacramentImportColumn> RegisterColumns()
        {
            return
            [
                SacramentImportColumn.Text("Book Number", (row, value) => row.BookNumber = value),
                SacramentImportColumn.Text("Page Number", (row, value) => row.BookPage = value),
                SacramentImportColumn.Text("Entry Number", (row, value) => row.EntryNumber = value),
                SacramentImportColumn.Text("Notations", (row, value) => row.Notations = value),
                SacramentImportColumn.Text("Remarks", (row, value) => row.Remarks = value)
            ];
        }

        /// <summary>
        /// Builds the message of each error bit from the register's own texts and the shared import texts.
        /// </summary>
        /// <param name="texts">The register's texts.</param>
        /// <returns>The messages, in bit order.</returns>
        public static IReadOnlyList<KeyValuePair<SacramentImportErrors, string>> Messages(SacramentImportTexts texts)
        {
            ArgumentNullException.ThrowIfNull(texts);
            return
            [
                new(SacramentImportErrors.CodeRequired, texts.CodeRequired),
                new(SacramentImportErrors.CodeTooLong, texts.CodeTooLong),
                new(SacramentImportErrors.CodeExists, texts.CodeExists),
                new(SacramentImportErrors.MemberUnknown, ParishMessages.ImportMemberCodeUnknown),
                new(SacramentImportErrors.MemberTaken, ParishMessages.ImportMemberTaken),
                new(SacramentImportErrors.BaptismRequired, texts.BaptismRequired),
                new(SacramentImportErrors.FirstNameRequired, texts.FirstNameRequired),
                new(SacramentImportErrors.LastNameRequired, texts.LastNameRequired),
                new(SacramentImportErrors.NameTooLong, ParishMessages.PersonNameTooLong),
                new(SacramentImportErrors.GenderInvalid, ParishMessages.ImportGenderInvalid),
                new(SacramentImportErrors.DateOfBirthInvalid, ParishMessages.ImportDateOfBirthInvalid),
                new(SacramentImportErrors.SacramentDateRequired, texts.DateRequired),
                new(SacramentImportErrors.SacramentDateInvalid, ParishMessages.ImportSacramentDateInvalid),
                new(SacramentImportErrors.SacramentDateInFuture, texts.DateInFuture),
                new(SacramentImportErrors.ReconciliationDateInvalid, ParishMessages.ImportReconciliationDateInvalid),
                new(SacramentImportErrors.ParentsRequired, ParishMessages.ImportParentsRequired),
                new(SacramentImportErrors.ChristianNameRequired, ParishMessages.BaptismNameRequired),
                new(SacramentImportErrors.GodparentRequired, ParishMessages.GodparentRequired),
                new(SacramentImportErrors.PlaceRequired, ParishMessages.SacramentPlaceRequired),
                new(SacramentImportErrors.MinisterRequired, ParishMessages.MinisterNameRequired),
                new(SacramentImportErrors.TextTooLong, ParishMessages.ImportTextTooLong),
                new(SacramentImportErrors.WitnessRequired, ParishMessages.ImportWitnessRequired),
                new(SacramentImportErrors.SpouseNameRequired, ParishMessages.ImportBrideNameRequired),
                new(SacramentImportErrors.SpouseMemberUnknown, ParishMessages.ImportBrideMemberCodeUnknown),
                new(SacramentImportErrors.SameMember, ParishMessages.MatrimonySameMember),
                new(SacramentImportErrors.BirthAfterSacrament, texts.BirthAfterSacrament)
            ];
        }
    }
}
