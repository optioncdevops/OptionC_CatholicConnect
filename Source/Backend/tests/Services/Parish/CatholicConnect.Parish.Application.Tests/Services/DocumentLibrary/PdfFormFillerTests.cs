namespace CatholicConnect.Parish.Application.Tests.Services.DocumentLibrary
{
    /// <summary>
    /// Tests for <see cref="PdfFormFiller"/> (phase DC3) over a small hand-built AcroForm PDF: the fields are read with their full names (a parent's name
    /// joined to its kid's), their types and whether they can be filled; Fill writes the values of the named text fields only, makes them read-only, asks
    /// the viewer to draw them, keeps every other field and the Unicode text; a PDF without a form has no field; bytes that are not a PDF throw.
    /// </summary>
    public class PdfFormFillerTests
    {
        /// <summary>The filler under test.</summary>
        private readonly PdfFormFiller _filler = new();

        /// <summary>Builds a one-page PDF with a text field, a check box, a read-only text field and a parent field with a text kid, or without a form.</summary>
        /// <param name="withForm">Whether the catalog has an AcroForm.</param>
        /// <returns>The PDF bytes.</returns>
        private static byte[] Build(bool withForm = true)
        {
            string[] objects =
            [
                withForm ? "<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [4 0 R 5 0 R 6 0 R 8 0 R] >> >>" : "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] /Annots [4 0 R 5 0 R 7 0 R 8 0 R] >>",
                "<< /Type /Annot /Subtype /Widget /FT /Tx /T (first_name) /Rect [10 10 100 30] /P 3 0 R >>",
                "<< /Type /Annot /Subtype /Widget /FT /Btn /T (agree) /Rect [10 40 30 60] /P 3 0 R >>",
                "<< /T (person) /FT /Tx /Kids [7 0 R] >>",
                "<< /Type /Annot /Subtype /Widget /T (last) /Parent 6 0 R /Rect [10 70 100 90] /P 3 0 R >>",
                "<< /Type /Annot /Subtype /Widget /FT /Tx /Ff 1 /T (office_use) /Rect [10 100 100 120] /P 3 0 R >>"
            ];
            var text = new StringBuilder("%PDF-1.4\n");
            var offsets = new List<int>();
            for (int index = 0; index < objects.Length; index++)
            {
                offsets.Add(Encoding.ASCII.GetByteCount(text.ToString()));
                text.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
            }

            int xref = Encoding.ASCII.GetByteCount(text.ToString());
            text.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
            foreach (int offset in offsets)
            {
                text.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
            }

            text.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
            return Encoding.ASCII.GetBytes(text.ToString());
        }

        /// <summary>The fields are read with their full names, types and fillable flags.</summary>
        [Fact]
        public void ReadFields_ReadsNamesTypesAndFlags()
        {
            var fields = _filler.ReadFields(Build());

            Assert.Equal(["first_name", "agree", "person.last", "office_use"], fields.Select(field => field.Name));
            Assert.Equal([DocumentLimits.PdfFieldText, DocumentLimits.PdfFieldCheckBox, DocumentLimits.PdfFieldText, DocumentLimits.PdfFieldText], fields.Select(field => field.FieldType));
            Assert.Equal([true, false, true, false], fields.Select(field => field.IsFillable));
        }

        /// <summary>A PDF without a form has no field.</summary>
        [Fact]
        public void ReadFields_NoForm_ReturnsNone()
        {
            Assert.Empty(_filler.ReadFields(Build(withForm: false)));
        }

        /// <summary>Bytes that are not a PDF throw (the service answers 422).</summary>
        [Fact]
        public void ReadFields_NotAPdf_Throws()
        {
            Assert.ThrowsAny<Exception>(() => _filler.ReadFields(Encoding.ASCII.GetBytes("not a pdf at all")));
        }

        /// <summary>Fill writes the named text fields (Unicode kept), makes them read-only, leaves the others and sets NeedAppearances.</summary>
        [Fact]
        public void Fill_WritesTheNamedTextFieldsOnly()
        {
            var values = new Dictionary<string, string> { ["first_name"] = "M\u00E1ria", ["person.last"] = "Smith", ["agree"] = "Yes", ["missing"] = "x" };

            byte[] filled = _filler.Fill(Build(), values);

            Assert.Equal([false, false, false, false], _filler.ReadFields(filled).Select(field => field.IsFillable));
            using var document = PdfReader.Open(new MemoryStream(filled), PdfDocumentOpenMode.Import);
            var fields = PdfFormFiller.CollectFields(document).ToDictionary(field => field.Name, field => field.Field);
            Assert.Equal("M\u00E1ria", fields["first_name"].Elements.GetString("/V"));
            Assert.Equal("Smith", fields["person.last"].Elements.GetString("/V"));
            Assert.False(fields["agree"].Elements.ContainsKey("/V"));
            Assert.False(fields["office_use"].Elements.ContainsKey("/V"));
            Assert.True(document.Internals.Catalog.Elements.GetDictionary("/AcroForm")!.Elements.GetBoolean("/NeedAppearances"));
        }

        /// <summary>Fill without a matching value keeps every field fillable and does not ask for appearances.</summary>
        [Fact]
        public void Fill_NoMatch_KeepsTheForm()
        {
            byte[] filled = _filler.Fill(Build(), new Dictionary<string, string>());

            Assert.Equal([true, false, true, false], _filler.ReadFields(filled).Select(field => field.IsFillable));
            using var document = PdfReader.Open(new MemoryStream(filled), PdfDocumentOpenMode.Import);
            Assert.False(document.Internals.Catalog.Elements.GetDictionary("/AcroForm")!.Elements.ContainsKey("/NeedAppearances"));
        }
    }
}
