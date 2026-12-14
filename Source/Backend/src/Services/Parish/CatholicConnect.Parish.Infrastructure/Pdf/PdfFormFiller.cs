namespace CatholicConnect.Parish.Infrastructure.Pdf
{
    /// <summary>
    /// IPdfFormFiller with PDFsharp 6.2.4 (MIT licence; the 6.5 line is AGPL and is not used). It works on the raw form dictionaries (/AcroForm, /Fields,
    /// /Kids, /T, /FT, /Ff, /V) and never creates PDFsharp's typed field objects: those build an XFont for the text fields, which needs a font resolver
    /// that a server does not have. The values are written as Unicode text strings and the viewer is asked to redraw the fields (/NeedAppearances), so no
    /// font is embedded. Stateless: registered once as a singleton.
    /// </summary>
    public sealed class PdfFormFiller: IPdfFormFiller
    {
        /// <summary>The catalog entry of the interactive form.</summary>
        private const string AcroFormKey = "/AcroForm";

        /// <summary>The form entry of the top-level fields.</summary>
        private const string FieldsKey = "/Fields";

        /// <summary>The field entry of the children.</summary>
        private const string KidsKey = "/Kids";

        /// <summary>The field entry of the partial name.</summary>
        private const string NameKey = "/T";

        /// <summary>The field entry of the field type (inherited from the parent when missing).</summary>
        private const string TypeKey = "/FT";

        /// <summary>The field entry of the flags (inherited from the parent when missing).</summary>
        private const string FlagsKey = "/Ff";

        /// <summary>The field entry of the value.</summary>
        private const string ValueKey = "/V";

        /// <summary>The form entry that asks the viewer to redraw the fields.</summary>
        private const string NeedAppearancesKey = "/NeedAppearances";

        /// <summary>The field type of a text field.</summary>
        private const string TextType = "/Tx";

        /// <summary>The field type of a button (check box, radio button or push button).</summary>
        private const string ButtonType = "/Btn";

        /// <summary>The field type of a choice field (combo box or list box).</summary>
        private const string ChoiceType = "/Ch";

        /// <summary>The field type of a signature field.</summary>
        private const string SignatureType = "/Sig";

        /// <summary>The flag of a read-only field (bit 1).</summary>
        private const int ReadOnlyFlag = 1;

        /// <summary>The flag of a radio button group (bit 16).</summary>
        private const int RadioFlag = 1 << 15;

        /// <summary>The flag of a push button (bit 17).</summary>
        private const int PushButtonFlag = 1 << 16;

        /// <summary>The flag of a combo box (bit 18).</summary>
        private const int ComboFlag = 1 << 17;

        /// <summary>The separator of the partial names in a full field name.</summary>
        private const string NameSeparator = ".";

        /// <summary>
        /// Reads the terminal fields of the PDF's form.
        /// </summary>
        /// <remarks>
        /// Purpose: The field list of the field map editor and the upload check of a personalised PDF (at least one field).
        /// Business Logic: Opens the PDF read-only in memory and walks the form tree; see CollectFields.
        /// Response Details: The fields in document order; empty when the PDF has no form. Throws when the bytes are not a readable PDF (the caller decides).
        /// </remarks>
        /// <param name="pdf">The PDF file.</param>
        /// <returns>The fields.</returns>
        public IReadOnlyList<PdfFormFieldResult> ReadFields(byte[] pdf)
        {
            ArgumentNullException.ThrowIfNull(pdf);
            using var stream = new MemoryStream(pdf, false);
            using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
            var fields = CollectFields(document);
            return [.. fields.Select(field => new PdfFormFieldResult
            {
                Name = field.Name,
                FieldType = field.Type switch
                {
                    TextType => DocumentLimits.PdfFieldText,
                    ButtonType when (field.Flags & PushButtonFlag) != 0 => DocumentLimits.PdfFieldPushButton,
                    ButtonType when (field.Flags & RadioFlag) != 0 => DocumentLimits.PdfFieldRadioButton,
                    ButtonType => DocumentLimits.PdfFieldCheckBox,
                    ChoiceType when (field.Flags & ComboFlag) != 0 => DocumentLimits.PdfFieldComboBox,
                    ChoiceType => DocumentLimits.PdfFieldListBox,
                    SignatureType => DocumentLimits.PdfFieldSignature,
                    _ => DocumentLimits.PdfFieldOther
                },
                IsFillable = field.Type == TextType && (field.Flags & ReadOnlyFlag) == 0
            })];
        }

        /// <summary>
        /// Writes the values into the text fields of the same full names and marks them read-only.
        /// </summary>
        /// <remarks>
        /// Purpose: The personalised preview and download of the Documents Center (the signed-in user's own data, never stored).
        /// Business Logic: Opens the PDF for change in memory; for each text field whose full name is in the values, sets /V (a Unicode text string) and the
        /// read-only flag on the field itself (its widgets follow it); sets /NeedAppearances so the viewer draws the new values; saves to a new array.
        /// Response Details: The filled PDF. Throws when the bytes are not a readable PDF (the caller decides).
        /// </remarks>
        /// <param name="pdf">The PDF file.</param>
        /// <param name="values">The values by full field name.</param>
        /// <returns>The filled PDF file.</returns>
        public byte[] Fill(byte[] pdf, IReadOnlyDictionary<string, string> values)
        {
            ArgumentNullException.ThrowIfNull(pdf);
            ArgumentNullException.ThrowIfNull(values);
            using var input = new MemoryStream(pdf, false);
            using var document = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
            int filled = 0;
            foreach (var field in CollectFields(document).Where(field => field.Type == TextType))
            {
                if (values.TryGetValue(field.Name, out string? value))
                {
                    field.Field.Elements[ValueKey] = new PdfString(value ?? string.Empty, PdfStringEncoding.Unicode);
                    field.Field.Elements.SetInteger(FlagsKey, field.Flags | ReadOnlyFlag);
                    filled++;
                }
            }

            if (filled > 0)
            {
                document.Internals.Catalog.Elements.GetDictionary(AcroFormKey)?.Elements.SetBoolean(NeedAppearancesKey, true);
            }

            using var output = new MemoryStream();
            document.Save(output);
            return output.ToArray();
        }

        /// <summary>
        /// Walks the form tree of an open PDF and returns its terminal fields: a field none of whose children has a partial name (its children, if any, are
        /// only widgets). The type and the flags are inherited from the parent when the field has none; an explicit stack keeps the walk iterative.
        /// </summary>
        /// <param name="document">The open PDF.</param>
        /// <returns>The terminal fields with their full names, types (PDF names such as /Tx) and flags, in document order.</returns>
        public static List<(PdfDictionary Field, string Name, string? Type, int Flags)> CollectFields(PdfDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);
            var result = new List<(PdfDictionary Field, string Name, string? Type, int Flags)>();
            var roots = document.Internals.Catalog.Elements.GetDictionary(AcroFormKey)?.Elements.GetArray(FieldsKey);
            if (roots is null)
            {
                return result;
            }

            var pending = new Stack<(PdfDictionary Field, string Parent, string? Type, int Flags)>();
            for (int index = roots.Elements.Count - 1; index >= 0; index--)
            {
                var root = roots.Elements.GetDictionary(index);
                if (root is not null)
                {
                    pending.Push((root, string.Empty, null, 0));
                }
            }

            while (pending.Count > 0)
            {
                var (field, parent, inheritedType, inheritedFlags) = pending.Pop();
                string partial = field.Elements.GetString(NameKey);
                string name = string.IsNullOrEmpty(partial) ? parent : parent.Length == 0 ? partial : string.Concat(parent, NameSeparator, partial);
                string ownType = field.Elements.GetName(TypeKey);
                string? type = string.IsNullOrEmpty(ownType) ? inheritedType : ownType;
                int flags = field.Elements.ContainsKey(FlagsKey) ? field.Elements.GetInteger(FlagsKey) : inheritedFlags;
                var kids = field.Elements.GetArray(KidsKey);
                bool hasNamedKids = false;
                for (int index = (kids?.Elements.Count ?? 0) - 1; index >= 0; index--)
                {
                    var kid = kids!.Elements.GetDictionary(index);
                    if (kid is not null && kid.Elements.ContainsKey(NameKey))
                    {
                        hasNamedKids = true;
                        pending.Push((kid, name, type, flags));
                    }
                }

                if (!hasNamedKids && name.Length > 0)
                {
                    result.Add((field, name, type, flags));
                }
            }

            return result;
        }
    }
}
