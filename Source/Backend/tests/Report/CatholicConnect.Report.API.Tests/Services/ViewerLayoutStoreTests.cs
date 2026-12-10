namespace CatholicConnect.Report.API.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="ViewerLayoutStore"/>: the known and unknown report names, the layouts of the four sacrament certificates, the entry id read from the report
    /// URL, the data set on the report, and the refusals (an invalid id, a refusal of the service) shown with the API's message; for a parish's own template the
    /// layout read (saved, copied from a built-in layout, blank), the save of a valid design, the refusal of an invalid design or a built-in URL, and Save As refused.
    /// </summary>
    public class ViewerLayoutStoreTests
    {
        private readonly FakeReportService _service = new();

        private ViewerLayoutStore Storage()
        {
            return new ViewerLayoutStore(_service, new BaptismCertificateReportQueryDTOValidator(), new CertificateReportQueryDTOValidator(), new CertificateLayoutDraftValidator(), new CertificateTicketQueryDTOValidator());
        }

        [Fact]
        public void GetData_BaptismCertificate_ReturnsTheLayout()
        {
            byte[] layout = Storage().GetData("BaptismCertificate?id=7");

            Assert.NotEmpty(layout);
        }

        [Fact]
        public async Task AfterGetDataAsync_BaptismCertificateWithId_PassesTheIdAndSetsTheRow()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("BaptismCertificate?id=7", report);

            Assert.Same(_service.Certificates, report.DataSource);
            Assert.NotNull(_service.ReceivedCertificateQuery);
            Assert.Equal(7, _service.ReceivedCertificateQuery.Id);
        }

        [Theory]
        [InlineData("BaptismCertificate")]
        [InlineData("BaptismCertificate?id=")]
        [InlineData("BaptismCertificate?id=abc")]
        [InlineData("BaptismCertificate?id=0")]
        [InlineData("BaptismCertificate?id=-3")]
        public async Task AfterGetDataAsync_BaptismCertificateWithoutAValidId_ThrowsBaptismEntryInvalidWithoutCallingTheService(string url)
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync(url, report));

            Assert.Equal(ReportMessages.BaptismEntryInvalid, error.Message);
            Assert.Null(_service.ReceivedCertificateQuery);
        }

        [Theory]
        [InlineData("BaptismCertificate", CertificateKind.Baptism)]
        [InlineData("HolyCommunionCertificate", CertificateKind.HolyCommunion)]
        [InlineData("ConfirmationCertificate", CertificateKind.Confirmation)]
        [InlineData("MatrimonyCertificate", CertificateKind.Matrimony)]
        public async Task AfterGetDataAsync_TicketUrl_PassesTheTicketAndKindAndSetsTheRows(string name, byte kind)
        {
            var ticket = Guid.NewGuid();
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync($"{name}?ticket={ticket}&template=Standard", report);

            Assert.Same(_service.Certificates, report.DataSource);
            Assert.Equal(ticket, _service.ReceivedTicketQuery!.TicketId);
            Assert.Equal(kind, _service.ReceivedTicketQuery.Kind);
            Assert.Null(_service.ReceivedCertificateQuery);
        }

        [Theory]
        [InlineData("BaptismCertificate?ticket=")]
        [InlineData("BaptismCertificate?ticket=not-a-ticket")]
        [InlineData("BaptismCertificate?ticket=00000000-0000-0000-0000-000000000000")]
        public async Task AfterGetDataAsync_MalformedTicket_ThrowsTheTicketMessageWithoutCallingTheService(string url)
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync(url, report));

            Assert.Equal(ReportMessages.CertificateTicketMalformed, error.Message);
            Assert.Null(_service.ReceivedTicketQuery);
        }

        [Fact]
        public async Task AfterGetDataAsync_RefusedTicket_ThrowsTheServiceMessage()
        {
            _service.TicketAnswer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ReportMessages.CertificateTicketInvalid };
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync($"BaptismCertificate?ticket={Guid.NewGuid()}", report));

            Assert.Equal(ReportMessages.CertificateTicketInvalid, error.Message);
            Assert.Null(report.DataSource);
        }

        [Fact]
        public async Task AfterGetDataAsync_BaptismCertificateRefused_ThrowsTheServiceMessage()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("BaptismCertificate?id=99", report));

            Assert.Equal(ErrorMessages.NoRecordFound, error.Message);
            Assert.Null(report.DataSource);
        }

        [Theory]
        [InlineData(PrintCatalog.ConfirmationCertificate)]
        [InlineData(PrintCatalog.HolyCommunionCertificate)]
        [InlineData(PrintCatalog.MatrimonyCertificate)]
        public void GetData_SacramentCertificate_ReturnsTheLayout(string name)
        {
            byte[] layout = Storage().GetData($"{name}?id=7");

            Assert.NotEmpty(layout);
        }

        [Theory]
        [InlineData("BaptismCertificate?id=7&template=Classic", "Classic")]
        [InlineData("BaptismCertificate?id=7&template=Modern", "Modern")]
        [InlineData("HolyCommunionCertificate?id=7&template=Classic", "Classic")]
        [InlineData("HolyCommunionCertificate?id=7&template=Modern", "Modern")]
        [InlineData("ConfirmationCertificate?id=7&template=Classic", "Classic")]
        [InlineData("ConfirmationCertificate?id=7&template=Modern", "Modern")]
        [InlineData("MatrimonyCertificate?id=7&template=Classic", "Classic")]
        [InlineData("MatrimonyCertificate?id=7&template=Modern", "Modern")]
        public void GetData_CertificateTemplate_ReturnsTheLayoutOfTheTemplate(string url, string template)
        {
            byte[] layout = Storage().GetData(url);

            Assert.NotEmpty(layout);
            Assert.Contains(template, System.Text.Encoding.UTF8.GetString(layout), StringComparison.Ordinal);
        }

        [Fact]
        public async Task AfterGetDataAsync_ConfirmationCertificateWithId_PassesTheIdAndSetsTheRow()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("ConfirmationCertificate?id=7", report);

            Assert.Same(_service.Confirmations, report.DataSource);
            Assert.Equal(7, _service.ReceivedSacramentQuery?.Id);
        }

        [Fact]
        public async Task AfterGetDataAsync_HolyCommunionCertificateWithId_PassesTheIdAndSetsTheRow()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("HolyCommunionCertificate?id=8", report);

            Assert.Same(_service.HolyCommunions, report.DataSource);
            Assert.Equal(8, _service.ReceivedSacramentQuery?.Id);
        }

        [Fact]
        public async Task AfterGetDataAsync_MatrimonyCertificateWithId_PassesTheIdAndSetsTheRow()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("MatrimonyCertificate?id=9", report);

            Assert.Same(_service.Matrimonies, report.DataSource);
            Assert.Equal(9, _service.ReceivedSacramentQuery?.Id);
        }

        [Theory]
        [InlineData("ConfirmationCertificate")]
        [InlineData("ConfirmationCertificate?id=abc")]
        [InlineData("HolyCommunionCertificate?id=0")]
        [InlineData("HolyCommunionCertificate?id=")]
        [InlineData("MatrimonyCertificate?id=-3")]
        public async Task AfterGetDataAsync_SacramentCertificateWithoutAValidId_ThrowsCertificateEntryInvalidWithoutCallingTheService(string url)
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync(url, report));

            Assert.Equal(ReportMessages.CertificateEntryInvalid, error.Message);
            Assert.Null(_service.ReceivedSacramentQuery);
        }

        [Theory]
        [InlineData("ConfirmationCertificate?id=99")]
        [InlineData("HolyCommunionCertificate?id=99")]
        [InlineData("MatrimonyCertificate?id=99")]
        public async Task AfterGetDataAsync_SacramentCertificateRefused_ThrowsTheServiceMessage(string url)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync(url, report));

            Assert.Equal(ErrorMessages.Forbidden, error.Message);
            Assert.Null(report.DataSource);
        }

        [Theory]
        [InlineData(PrintCatalog.BaptismCertificate, false)]
        [InlineData("BaptismCertificate?id=7&template=Classic", false)]
        [InlineData("BaptismCertificate?template=Custom100001", true)]
        [InlineData("MatrimonyCertificate?template=Custom100002", true)]
        [InlineData("Unknown?template=Custom100001", false)]
        public void CanSetData_Url_ReturnsTrueOnlyForAParishTemplate(string url, bool expected)
        {
            Assert.Equal(expected, Storage().CanSetData(url));
        }

        [Fact]
        public async Task GetDataAsync_ParishTemplateWithSavedLayout_ReturnsThatLayout()
        {
            _service.Template = new CertificateTemplateLayoutResult { Id = 100001, Code = "Custom100001", Layout = [1, 2, 3] };

            byte[] layout = await Storage().GetDataAsync("BaptismCertificate?id=7&template=Custom100001");

            Assert.Equal([1, 2, 3], layout);
            Assert.NotNull(_service.ReceivedLayoutQuery);
            Assert.Equal(1, _service.ReceivedLayoutQuery.SacramentType);
            Assert.Equal("Custom100001", _service.ReceivedLayoutQuery.Code);
        }

        [Fact]
        public async Task GetDataAsync_UnsavedCopyOfABuiltInLayout_ReturnsTheBuiltInLayout()
        {
            _service.Template = new CertificateTemplateLayoutResult { Id = 100001, Code = "Custom100001", BaseCode = PrintCatalog.ClassicTemplate };
            using var classic = LayoutFactory.GetReport("ConfirmationCertificate?template=Classic")!;
            using var expected = new MemoryStream();
            classic.SaveLayoutToXml(expected);

            byte[] layout = await Storage().GetDataAsync("ConfirmationCertificate?template=Custom100001");

            Assert.Equal(expected.ToArray().Length, layout.Length);
        }

        [Fact]
        public async Task GetDataAsync_UnsavedBlankTemplate_ReturnsABlankPageBoundToTheCertificate()
        {
            _service.Template = new CertificateTemplateLayoutResult { Id = 100001, Code = "Custom100001" };
            TrustedDataTypeRegistry.Register();

            byte[] layout = await Storage().GetDataAsync("MatrimonyCertificate?template=Custom100001");

            using var stream = new MemoryStream(layout);
            using var report = XtraReport.FromXmlStream(stream, true);
            var dataSource = Assert.IsType<DevExpress.DataAccess.ObjectBinding.ObjectDataSource>(report.DataSource);
            Assert.Equal(typeof(MatrimonyCertificateReportResult), dataSource.DataSource);
            Assert.Empty(report.AllControls<XRLabel>());
        }

        [Fact]
        public async Task GetDataAsync_ParishTemplateRefused_ThrowsTheServiceMessage()
        {
            _service.TemplateAnswer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ReportMessages.CertificateTemplateNotFound };

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().GetDataAsync("BaptismCertificate?template=Custom999"));

            Assert.Equal(ReportMessages.CertificateTemplateNotFound, error.Message);
        }

        [Fact]
        public async Task SetDataAsync_ValidDesignOfAParishTemplate_SavesTheLayout()
        {
            using var report = LayoutFactory.CreateBlankReport(PrintCatalog.BaptismCertificate)!;
            report.Bands[BandKind.Detail].Controls.Add(new XRLabel { Name = "lblName", ExpressionBindings = { new ExpressionBinding("BeforePrint", "Text", "[FirstName]") } });

            await Storage().SetDataAsync(report, "BaptismCertificate?template=Custom100001");

            Assert.NotNull(_service.ReceivedLayout);
            Assert.Equal(1, _service.ReceivedLayout.SacramentType);
            Assert.Equal("Custom100001", _service.ReceivedLayout.Code);
            Assert.NotEmpty(_service.ReceivedLayout.Layout);
        }

        [Fact]
        public async Task SetDataAsync_InvalidDesign_ThrowsTheRuleMessageWithoutSaving()
        {
            using var report = LayoutFactory.CreateBlankReport(PrintCatalog.BaptismCertificate)!;
            report.Bands[BandKind.Detail].Controls.Add(new XRSubreport { Name = "subOther" });

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().SetDataAsync(report, "BaptismCertificate?template=Custom100001"));

            Assert.Contains("subOther", error.Message, StringComparison.Ordinal);
            Assert.Null(_service.ReceivedLayout);
        }

        [Theory]
        [InlineData("BaptismCertificate?template=Classic")]
        [InlineData("BaptismCertificate")]
        [InlineData("Unknown?template=Custom100001")]
        public async Task SetDataAsync_NotAParishTemplate_ThrowsCertificateTemplateNotFoundWithoutSaving(string url)
        {
            using var report = LayoutFactory.CreateBlankReport(PrintCatalog.BaptismCertificate)!;

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().SetDataAsync(report, url));

            Assert.Equal(ReportMessages.CertificateTemplateNotFound, error.Message);
            Assert.Null(_service.ReceivedLayout);
        }

        [Fact]
        public async Task SetDataAsync_ServiceRefuses_ThrowsTheServiceMessage()
        {
            _service.SaveAnswer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            using var report = LayoutFactory.CreateBlankReport(PrintCatalog.BaptismCertificate)!;

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().SetDataAsync(report, "BaptismCertificate?template=Custom100001"));

            Assert.Equal(ErrorMessages.Forbidden, error.Message);
        }

        [Fact]
        public async Task AfterGetDataAsync_ParishTemplateWithoutId_SetsNoData()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("BaptismCertificate?template=Custom100001", report);

            Assert.Null(report.DataSource);
            Assert.Null(_service.ReceivedCertificateQuery);
        }

        [Fact]
        public async Task AfterGetDataAsync_ParishTemplateWithoutIdAndWithoutTheDesignerRight_ThrowsTheServiceMessage()
        {
            _service.DesignerAccess = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("BaptismCertificate?template=Custom100001", report));

            Assert.Equal(ErrorMessages.Forbidden, error.Message);
            Assert.Null(report.DataSource);
        }

        [Fact]
        public async Task AfterGetDataAsync_ParishTemplateWithId_FillsTheCertificate()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("BaptismCertificate?id=7&template=Custom100001", report);

            Assert.Same(_service.Certificates, report.DataSource);
            Assert.Equal(7, _service.ReceivedCertificateQuery?.Id);
        }

        [Fact]
        public async Task AfterGetDataAsync_ParishTemplateWithAnInvalidId_ThrowsBaptismEntryInvalid()
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("BaptismCertificate?id=&template=Custom100001", report));

            Assert.Equal(ReportMessages.BaptismEntryInvalid, error.Message);
        }

        [Fact]
        public async Task SetNewDataAsync_AnyDesign_ThrowsCertificateSaveAsNotSupported()
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().SetNewDataAsync(report, "Copy"));

            Assert.Equal(ReportMessages.CertificateSaveAsNotSupported, error.Message);
        }

        [Fact]
        public async Task GetUrlsAsync_Always_ReturnsNoReport()
        {
            Assert.Empty(await Storage().GetUrlsAsync());
        }

        [Fact]
        public void GetUrls_Always_ReturnsNoReport()
        {
            Assert.Empty(Storage().GetUrls());
        }

        [Theory]
        [InlineData("BaptismCertificate?id=7", true)]
        [InlineData("ConfirmationCertificate?id=7", true)]
        [InlineData("HolyCommunionCertificate?id=7", true)]
        [InlineData("MatrimonyCertificate?id=7", true)]
        [InlineData("BaptismCertificate?id=7&template=Classic", true)]
        [InlineData("MatrimonyCertificate?id=7&template=Modern", true)]
        [InlineData("ConfirmationCertificate?id=7&template=Unknown", true)]
        [InlineData("Unknown", false)]
        [InlineData("Unknown?template=Classic", false)]
        public void IsValidUrl_ReportName_ReturnsWhetherTheReportIsKnown(string url, bool expected)
        {
            Assert.Equal(expected, Storage().IsValidUrl(url));
        }

        [Fact]
        public void GetData_UnknownReport_ThrowsReportNotFound()
        {
            var error = Assert.Throws<FaultException>(() => Storage().GetData("Unknown"));

            Assert.Equal(ReportMessages.ReportNotFound, error.Message);
        }

        [Fact]
        public async Task AfterGetDataAsync_UnknownReport_ThrowsReportNotFound()
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("Unknown", report));

            Assert.Equal(ReportMessages.ReportNotFound, error.Message);
        }

        /// <summary>
        /// Hand-written fake of <see cref="IReportService"/>: records the entry id and answers success with the certificate rows unless
        /// <see cref="Answer"/> is set.
        /// </summary>
        private sealed class FakeReportService: IReportService
        {
            /// <summary>Gets or sets the parish template a successful layout read answers.</summary>
            public CertificateTemplateLayoutResult Template { get; set; } = new() { Id = 100001, Code = "Custom100001", Layout = [1] };

            /// <summary>Gets or sets an answer of the layout read that replaces the successful one.</summary>
            public ResultArgs? TemplateAnswer { get; set; }

            /// <summary>Gets the query of the last layout read, or null when it was not called.</summary>
            public CertificateLayoutQueryDTO? ReceivedLayoutQuery { get; private set; }

            /// <summary>Gets or sets an answer of the layout save that replaces the successful one.</summary>
            public ResultArgs? SaveAnswer { get; set; }

            /// <summary>Gets the input of the last layout save, or null when it was not called.</summary>
            public CertificateLayoutDTO? ReceivedLayout { get; private set; }

            /// <summary>
            /// Records the query and answers <see cref="TemplateAnswer"/>, or success with <see cref="Template"/>.
            /// </summary>
            /// <param name="query">The sacrament and the template code.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query)
            {
                ReceivedLayoutQuery = query;
                return Task.FromResult(TemplateAnswer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = Template });
            }

            /// <summary>Gets or sets an answer of the designer gate that replaces the successful one.</summary>
            public ResultArgs? DesignerAccess { get; set; }

            /// <summary>
            /// Answers <see cref="DesignerAccess"/>, or success.
            /// </summary>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetCertificateDesignerAccessAsync()
            {
                return Task.FromResult(DesignerAccess ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success });
            }

            /// <summary>
            /// Records the input and answers <see cref="SaveAnswer"/>, or success.
            /// </summary>
            /// <param name="input">The sacrament, the template code and the layout.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input)
            {
                ReceivedLayout = SaveAnswer is null ? input : null;
                return Task.FromResult(SaveAnswer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully });
            }

            /// <summary>Gets or sets an answer that replaces the successful one.</summary>
            public ResultArgs? Answer { get; set; }

            /// <summary>Gets the row a successful certificate answer carries.</summary>
            public List<BaptismCertificateReportResult> Certificates { get; } = [new BaptismCertificateReportResult { Id = 7, FirstName = "Nelson", LastName = "A" }];

            /// <summary>Gets the entry of the last certificate call, or null when it was not called.</summary>
            public BaptismCertificateReportQueryDTO? ReceivedCertificateQuery { get; private set; }

            /// <summary>
            /// Records the entry and answers <see cref="Answer"/>, or success with <see cref="Certificates"/>.
            /// </summary>
            /// <param name="query">The entry of the certificate.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetBaptismCertificateReportAsync(BaptismCertificateReportQueryDTO query)
            {
                ReceivedCertificateQuery = query;
                return Task.FromResult(Answer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = Certificates });
            }

            /// <summary>Gets the row a successful Confirmation Certificate answer carries.</summary>
            public List<ConfirmationCertificateReportResult> Confirmations { get; } = [new ConfirmationCertificateReportResult { Id = 7, FirstName = "Maria" }];

            /// <summary>Gets the row a successful First Holy Communion Certificate answer carries.</summary>
            public List<HolyCommunionCertificateReportResult> HolyCommunions { get; } = [new HolyCommunionCertificateReportResult { Id = 8, FirstName = "Daniel" }];

            /// <summary>Gets the row a successful Holy Matrimony Certificate answer carries.</summary>
            public List<MatrimonyCertificateReportResult> Matrimonies { get; } = [new MatrimonyCertificateReportResult { Id = 9, GroomFirstName = "John", BrideFirstName = "Maria" }];

            /// <summary>Gets the entry of the last Confirmation, First Holy Communion or Holy Matrimony Certificate call, or null when none was called.</summary>
            public CertificateReportQueryDTO? ReceivedSacramentQuery { get; private set; }

            /// <summary>
            /// Records the entry and answers <see cref="Answer"/>, or success with <see cref="Confirmations"/>.
            /// </summary>
            /// <param name="query">The entry of the certificate.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetConfirmationCertificateReportAsync(CertificateReportQueryDTO query)
            {
                ReceivedSacramentQuery = query;
                return Task.FromResult(Answer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = Confirmations });
            }

            /// <summary>
            /// Records the entry and answers <see cref="Answer"/>, or success with <see cref="HolyCommunions"/>.
            /// </summary>
            /// <param name="query">The entry of the certificate.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetHolyCommunionCertificateReportAsync(CertificateReportQueryDTO query)
            {
                ReceivedSacramentQuery = query;
                return Task.FromResult(Answer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = HolyCommunions });
            }

            /// <summary>
            /// Records the entry and answers <see cref="Answer"/>, or success with <see cref="Matrimonies"/>.
            /// </summary>
            /// <param name="query">The entry of the certificate.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetMatrimonyCertificateReportAsync(CertificateReportQueryDTO query)
            {
                ReceivedSacramentQuery = query;
                return Task.FromResult(Answer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = Matrimonies });
            }

            /// <summary>Gets or sets the answer of a ticket view (null: success with <see cref="Certificates"/>).</summary>
            public ResultArgs? TicketAnswer { get; set; }

            /// <summary>Gets the query of the last ticket view, or null when it was not called.</summary>
            public CertificateTicketQueryDTO? ReceivedTicketQuery { get; private set; }

            /// <summary>
            /// Records the ticket and answers <see cref="TicketAnswer"/>, or success with <see cref="Certificates"/>.
            /// </summary>
            /// <param name="query">The ticket and the kind.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetTicketCertificateReportAsync(CertificateTicketQueryDTO query)
            {
                ReceivedTicketQuery = query;
                return Task.FromResult(TicketAnswer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = Certificates });
            }
        }
    }
}
