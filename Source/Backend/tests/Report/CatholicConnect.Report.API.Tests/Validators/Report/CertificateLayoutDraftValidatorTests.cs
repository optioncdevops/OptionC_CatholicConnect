namespace CatholicConnect.Report.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for <see cref="CertificateLayoutDraftValidator"/>: a blank template and every built-in layout (what a copy starts from) pass after the designer's XML round
    /// trip; a design is refused with its message when it is too large, uses other data, has parameters, calculated fields or scripts, holds an unsupported control,
    /// loads a picture, link, style sheet, XML data or PDF attachment from an address or a file, uses label markup, or has an expression that cannot be read or uses a field the certificate does not have.
    /// </summary>
    public class CertificateLayoutDraftValidatorTests
    {
        private readonly CertificateLayoutDraftValidator _validator = new();

        /// <summary>Gets the report URL of each built-in layout of each certificate.</summary>
        public static TheoryData<string> BuiltInLayouts { get; } = new(
        [
            "BaptismCertificate?template=Standard", "BaptismCertificate?template=Classic", "BaptismCertificate?template=Modern",
            "HolyCommunionCertificate?template=Standard", "HolyCommunionCertificate?template=Classic", "HolyCommunionCertificate?template=Modern",
            "ConfirmationCertificate?template=Standard", "ConfirmationCertificate?template=Classic", "ConfirmationCertificate?template=Modern",
            "MatrimonyCertificate?template=Standard", "MatrimonyCertificate?template=Classic", "MatrimonyCertificate?template=Modern",
        ]);

        [Fact]
        public void Validate_BlankTemplateAfterRoundTrip_IsValid()
        {
            using var blank = LayoutFactory.CreateBlankReport(PrintCatalog.BaptismCertificate)!;
            using var report = RoundTrip(blank, out int size);

            var result = _validator.Validate(new CertificateLayoutDraft(report, typeof(BaptismCertificateReportResult), size));

            Assert.True(result.IsValid, string.Join(" ", result.Errors));
        }

        [Theory]
        [MemberData(nameof(BuiltInLayouts))]
        public void Validate_BuiltInLayoutAfterRoundTrip_IsValid(string url)
        {
            using var builtIn = LayoutFactory.GetReport(url)!;
            using var report = RoundTrip(builtIn, out int size);

            var result = _validator.Validate(new CertificateLayoutDraft(report, LayoutFactory.GetDataType(url)!, size));

            Assert.True(result.IsValid, string.Join(" ", result.Errors));
        }

        [Fact]
        public void Validate_LabelsWithCertificateFields_IsValid()
        {
            using var report = Blank();
            Detail(report).Controls.Add(Label("lblName", "Trim(Concat([FirstName], ' ', [LastName]))"));
            Detail(report).Controls.Add(Label("lblDate", "FormatString('{0:dd MMMM yyyy}', [BaptismDate])"));

            var result = _validator.Validate(Draft(report));

            Assert.True(result.IsValid, string.Join(" ", result.Errors));
        }

        [Fact]
        public void Validate_LayoutTooLarge_IsRefused()
        {
            using var report = Blank();

            var result = _validator.Validate(new CertificateLayoutDraft(report, typeof(BaptismCertificateReportResult), CertificateLayoutLimits.LayoutMaxBytes + 1));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateDesignTooLarge);
        }

        [Fact]
        public void Validate_DataOfAnotherCertificate_IsRefused()
        {
            using var report = Blank();

            var result = _validator.Validate(new CertificateLayoutDraft(report, typeof(MatrimonyCertificateReportResult), 1));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateDataSourceInvalid);
        }

        [Fact]
        public void Validate_SecondDataSource_IsRefused()
        {
            using var report = Blank();
            report.ComponentStorage.Add(new DevExpress.DataAccess.ObjectBinding.ObjectDataSource { Name = "other", DataSource = typeof(MatrimonyCertificateReportResult) });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateDataSourceInvalid);
        }

        [Fact]
        public void Validate_NoDataSource_IsRefused()
        {
            using var report = Blank();
            report.DataSource = null;

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateDataSourceInvalid);
        }

        [Fact]
        public void Validate_Parameter_IsRefused()
        {
            using var report = Blank();
            report.Parameters.Add(new DevExpress.XtraReports.Parameters.Parameter { Name = "entry" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateParametersNotAllowed);
        }

        [Fact]
        public void Validate_CalculatedField_IsRefused()
        {
            using var report = Blank();
            report.CalculatedFields.Add(new CalculatedField { Name = "fullName", Expression = "[FirstName]" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateParametersNotAllowed);
        }

        [Fact]
        public void Validate_ReportScript_IsRefused()
        {
            using var report = Blank();
            report.ScriptsSource = "private void OnBeforePrint(object sender, System.EventArgs e) { }";

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateScriptsNotAllowed);
        }

        [Fact]
        public void Validate_ControlScript_IsRefused()
        {
            using var report = Blank();
            var label = Label("lblName", "[FirstName]");
            label.Scripts.OnBeforePrint = "lblName_BeforePrint";
            Detail(report).Controls.Add(label);

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateScriptsNotAllowed);
        }

        [Fact]
        public void Validate_Subreport_IsRefusedWithItsName()
        {
            using var report = Blank();
            Detail(report).Controls.Add(new XRSubreport { Name = "subOther", ReportSourceUrl = "BaptismCertificate?template=Custom2" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateControlNotSupported, "subOther"));
        }

        [Fact]
        public void Validate_RichText_IsRefused()
        {
            using var report = Blank();
            Detail(report).Controls.Add(new XRRichText { Name = "rtfNotes" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateControlNotSupported, "rtfNotes"));
        }

        [Fact]
        public void Validate_DetailReportBand_IsRefused()
        {
            using var report = Blank();
            report.Bands.Add(new DetailReportBand { Name = "bandNested" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateControlNotSupported, "bandNested"));
        }

        [Fact]
        public void Validate_PictureFromAnAddress_IsRefused()
        {
            using var report = Blank();
            Detail(report).Controls.Add(new XRPictureBox { Name = "picLogo", ImageUrl = "http://example.invalid/logo.png" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateExternalContentNotAllowed);
        }

        [Fact]
        public void Validate_Link_IsRefused()
        {
            using var report = Blank();
            Detail(report).Controls.Add(new XRLabel { Name = "lblLink", NavigateUrl = "http://example.invalid" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateExternalContentNotAllowed);
        }

        [Fact]
        public void Validate_StyleSheetFromAFile_IsBlockedOrRefused()
        {
            using var report = Blank();

            // Once AddReportingSetup has set the access rules (another test of this run may have), DevExpress refuses to load the file at all; before, the validator refuses it.
            var blocked = Record.Exception(() => report.StyleSheetPath = @"\\server\share\styles.repss");

            if (blocked is null)
            {
                Assert.Contains(_validator.Validate(Draft(report)).Errors, error => error.ErrorMessage == ReportMessages.CertificateExternalContentNotAllowed);
            }
            else
            {
                Assert.IsType<DevExpress.Utils.Url.UriSecurityAccessException>(blocked);
            }
        }

        [Fact]
        public void Validate_XmlDataFromAFile_IsRefused()
        {
            using var report = Blank();
            report.XmlDataPath = @"C:\data.xml";

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateExternalContentNotAllowed);
        }

        [Fact]
        public void Validate_PdfAttachment_IsRefused()
        {
            using var report = Blank();
            report.ExportOptions.Pdf.Attachments.Add(new DevExpress.XtraPrinting.PdfAttachment { FilePath = "appsettings.json" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateExternalContentNotAllowed);
        }

        [Fact]
        public void Validate_LabelMarkup_IsRefused()
        {
            using var report = Blank();
            Detail(report).Controls.Add(new XRLabel { Name = "lblMarkup", AllowMarkupText = true, Text = "<image=http://example.invalid/a.png>" });

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateExternalContentNotAllowed);
        }

        [Fact]
        public void Validate_ExpressionSettingAnImageAddress_IsRefused()
        {
            using var report = Blank();
            var picture = new XRPictureBox { Name = "picLogo" };
            picture.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "ImageUrl", "[ParishName]"));
            Detail(report).Controls.Add(picture);

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == ReportMessages.CertificateExternalContentNotAllowed);
        }

        [Fact]
        public void Validate_ExpressionThatCannotBeRead_IsRefusedWithTheControlName()
        {
            using var report = Blank();
            Detail(report).Controls.Add(Label("lblBroken", "[FirstName"));

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateExpressionInvalid, "lblBroken"));
        }

        [Theory]
        [InlineData("[Nickname]", "Nickname")]
        [InlineData("[FirstName] + [GroomFirstName]", "GroomFirstName")]
        [InlineData("[Parameters.Entry]", "Parameters.Entry")]
        public void Validate_FieldTheCertificateDoesNotHave_IsRefusedWithTheField(string expression, string field)
        {
            using var report = Blank();
            Detail(report).Controls.Add(Label("lblName", expression));

            var result = _validator.Validate(Draft(report));

            Assert.Contains(result.Errors, error => error.ErrorMessage == string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateFieldUnknown, field, "lblName"));
        }

        /// <summary>A blank Baptism template.</summary>
        /// <returns>The report.</returns>
        private static XtraReport Blank()
        {
            return LayoutFactory.CreateBlankReport(PrintCatalog.BaptismCertificate)!;
        }

        /// <summary>The detail band of a report.</summary>
        /// <param name="report">The report.</param>
        /// <returns>The detail band.</returns>
        private static Band Detail(XtraReport report)
        {
            return report.Bands[BandKind.Detail];
        }

        /// <summary>A label whose text is an expression.</summary>
        /// <param name="name">The control name.</param>
        /// <param name="expression">The expression of its text.</param>
        /// <returns>The label.</returns>
        private static XRLabel Label(string name, string expression)
        {
            var label = new XRLabel { Name = name };
            label.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", expression));
            return label;
        }

        /// <summary>A Baptism draft of a small layout.</summary>
        /// <param name="report">The design.</param>
        /// <returns>The draft.</returns>
        private static CertificateLayoutDraft Draft(XtraReport report)
        {
            return new CertificateLayoutDraft(report, typeof(BaptismCertificateReportResult), 1);
        }

        /// <summary>Saves a report to its layout XML and loads it back, the way the designer sends it to the server.</summary>
        /// <param name="report">The report.</param>
        /// <param name="size">The size of the layout in bytes.</param>
        /// <returns>The loaded report.</returns>
        private static XtraReport RoundTrip(XtraReport report, out int size)
        {
            TrustedDataTypeRegistry.Register();
            using var stream = new MemoryStream();
            report.SaveLayoutToXml(stream);
            size = (int)stream.Length;
            stream.Position = 0;
            return XtraReport.FromXmlStream(stream, true);
        }
    }
}
