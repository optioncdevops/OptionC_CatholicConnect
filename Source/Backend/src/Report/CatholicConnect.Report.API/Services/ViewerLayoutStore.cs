namespace CatholicConnect.Report.API.Services
{
    /// <summary>
    /// The report storage of the DevExpress Web Document Viewer (ReportViewerController, route DXXRDV) and of the certificate designer (CertificateDesignerController,
    /// route DXXRD): gives the viewer and the designer the layout of a report URL and fills it with the data of IReportService, which checks the signed-in user and the
    /// right. A report URL is "{ReportName}?{parameter}={value}" (PrintCatalog). A built-in layout comes from LayoutFactory and is never saved; a parish's own
    /// template ("template=Custom{Id}") comes from the database for the token's parish and is the only layout the designer may save, after
    /// CertificateLayoutDraftValidator accepted it. A refusal or a failure is thrown as a FaultException carrying the service's or the validator's message, which the
    /// viewer and the designer show unchanged.
    /// </summary>
    /// <param name="reportService">The report data service.</param>
    /// <param name="baptismCertificateValidator">The validator of the Baptism Certificate entry.</param>
    /// <param name="certificateValidator">The validator of the entry of the Confirmation, First Holy Communion and Holy Matrimony Certificates.</param>
    /// <param name="layoutValidator">The validator of a certificate design the designer saves.</param>
    /// <param name="ticketValidator">The validator of the ticket of a certificate a member views once (phase 16 step C).</param>
    public class ViewerLayoutStore(IReportService reportService, IValidator<BaptismCertificateReportQueryDTO> baptismCertificateValidator, IValidator<CertificateReportQueryDTO> certificateValidator, IValidator<CertificateLayoutDraft> layoutValidator, IValidator<CertificateTicketQueryDTO> ticketValidator): ReportStorageWebExtension
    {
        /// <summary>
        /// Only a parish's own certificate template can be saved (from the certificate designer); a built-in layout never is.
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>True for a parish template (LayoutFactory.IsCustomTemplate).</returns>
        public override bool CanSetData(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            return LayoutFactory.IsCustomTemplate(url);
        }

        /// <summary>
        /// Accepts a URL whose report name is a known certificate.
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>True when the report name is known.</returns>
        public override bool IsValidUrl(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            return LayoutFactory.GetDataType(url) is not null;
        }

        /// <summary>
        /// Gives the layout of a report URL, without data; the synchronous entry DevExpress uses when the asynchronous engine is not in charge (it waits for GetDataAsync).
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>The report layout as XML.</returns>
        /// <exception cref="FaultException">The report name is not known, or the parish template cannot be read.</exception>
        public override byte[] GetData(string url)
        {
            return GetDataAsync(url).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Gives the layout of a report URL, without data. A built-in certificate: the layout of the URL's "template" parameter (the parish's Report Settings choice),
        /// or the Standard layout when the parameter is missing or unknown (LayoutFactory.GetReport). A parish's own template: its saved layout; until it is first saved,
        /// the built-in layout it was copied from (BaseCode), or a blank page bound to the certificate's fields (LayoutFactory.CreateBlankReport).
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>The report layout as XML.</returns>
        /// <exception cref="FaultException">The report name is not known, or the service refused the parish template (its message is shown).</exception>
        public override async Task<byte[]> GetDataAsync(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            if (!LayoutFactory.IsCustomTemplate(url))
            {
                using var builtIn = LayoutFactory.GetReport(url) ?? throw new FaultException(ReportMessages.ReportNotFound);
                using var builtInStream = new MemoryStream();
                builtIn.SaveLayoutToXml(builtInStream);
                return builtInStream.ToArray();
            }

            var templateResult = await reportService.GetCertificateTemplateLayoutAsync(LayoutFactory.GetTemplateQuery(url));
            if (templateResult.StatusCode != ErrorCodes.Success || templateResult.ResultData is not CertificateTemplateLayoutResult template)
            {
                throw new FaultException(templateResult.StatusMessage);
            }

            if (template.Layout is { Length: > 0 })
            {
                return template.Layout;
            }

            using var start = (string.IsNullOrEmpty(template.BaseCode) ? LayoutFactory.CreateBlankReport(url) : LayoutFactory.GetReport(QueryHelpers.AddQueryString(url.Split('?', 2)[0], PrintCatalog.TemplateParameter, template.BaseCode))) ?? throw new FaultException(ReportMessages.ReportNotFound);
            using var stream = new MemoryStream();
            start.SaveLayoutToXml(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Saves a design from the certificate designer; the synchronous entry DevExpress uses when the asynchronous engine is not in charge (it waits for SetDataAsync).
        /// </summary>
        /// <param name="report">The design.</param>
        /// <param name="url">The report URL of the parish template.</param>
        /// <exception cref="FaultException">The design is refused or cannot be saved.</exception>
        public override void SetData(XtraReport report, string url)
        {
            SetDataAsync(report, url).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Saves a design from the certificate designer as the layout of the parish template the URL names: CertificateLayoutDraftValidator checks the design (size,
        /// data, parameters, scripts, controls, addresses, fields), then IReportService.SaveCertificateTemplateLayoutAsync checks Read/Write on Report Settings and
        /// stores it for the token's parish.
        /// </summary>
        /// <param name="report">The design.</param>
        /// <param name="url">The report URL of the parish template, for example "BaptismCertificate?template=Custom100001".</param>
        /// <returns>A task that completes when the design is saved.</returns>
        /// <exception cref="FaultException">The URL is not a parish template, the design breaks a rule (every message, joined), or the service refused or failed.</exception>
        public override async Task SetDataAsync(XtraReport report, string url)
        {
            ArgumentNullException.ThrowIfNull(report);
            ArgumentNullException.ThrowIfNull(url);
            var dataType = (LayoutFactory.IsCustomTemplate(url) ? LayoutFactory.GetDataType(url) : null) ?? throw new FaultException(ReportMessages.CertificateTemplateNotFound);

            using var stream = new MemoryStream();
            report.SaveLayoutToXml(stream);
            byte[] layout = stream.ToArray();
            var validation = await layoutValidator.ValidateAsync(new CertificateLayoutDraft(report, dataType, layout.Length));
            if (!validation.IsValid)
            {
                throw new FaultException(string.Join(" ", validation.Errors.Select(error => error.ErrorMessage).Distinct()));
            }

            var query = LayoutFactory.GetTemplateQuery(url);
            var saved = await reportService.SaveCertificateTemplateLayoutAsync(new CertificateLayoutDTO { SacramentType = query.SacramentType, Code = query.Code, Layout = layout });
            if (saved.StatusCode != ErrorCodes.Success)
            {
                throw new FaultException(saved.StatusMessage);
            }
        }

        /// <summary>
        /// Refuses "Save As": a new certificate template is created on the Report Settings page, which gives it its parish, sacrament and name.
        /// </summary>
        /// <param name="report">The design.</param>
        /// <param name="defaultUrl">The name the designer proposes.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="FaultException">Always, with ReportMessages.CertificateSaveAsNotSupported.</exception>
        public override string SetNewData(XtraReport report, string defaultUrl)
        {
            throw new FaultException(ReportMessages.CertificateSaveAsNotSupported);
        }

        /// <summary>
        /// Refuses "Save As" (asynchronous entry): a new certificate template is created on the Report Settings page.
        /// </summary>
        /// <param name="report">The design.</param>
        /// <param name="defaultUrl">The name the designer proposes.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="FaultException">Always, with ReportMessages.CertificateSaveAsNotSupported.</exception>
        public override Task<string> SetNewDataAsync(XtraReport report, string defaultUrl)
        {
            throw new FaultException(ReportMessages.CertificateSaveAsNotSupported);
        }

        /// <summary>
        /// Lists no report for the designer's Open dialog: a template is opened from the Report Settings page, one at a time.
        /// </summary>
        /// <returns>An empty list.</returns>
        public override Dictionary<string, string> GetUrls()
        {
            return [];
        }

        /// <summary>
        /// Lists no report for the designer's Open dialog (asynchronous entry): a template is opened from the Report Settings page, one at a time.
        /// </summary>
        /// <returns>An empty list.</returns>
        public override Task<Dictionary<string, string>> GetUrlsAsync()
        {
            return Task.FromResult(new Dictionary<string, string>());
        }

        /// <summary>
        /// Fills the report with its data once the viewer has loaded the layout.
        /// </summary>
        /// <remarks>
        /// A parish's own template opened without an "id" parameter (the certificate designer, which loads the design through this storage) gets no data and is
        /// shown with its fields empty, but only to a user with Read/Write on Report Settings (IReportService.GetCertificateDesignerAccessAsync), so the viewer cannot
        /// be used to open a design without that right. Every certificate page sends an id, so a printed certificate is always filled and checked as below.
        /// Baptism Certificate: the "id" parameter becomes a BaptismCertificateReportQueryDTO (a missing or non-numeric id is 0),
        /// BaptismCertificateReportQueryDTOValidator refuses anything but a positive number, and IReportService.GetBaptismCertificateReportAsync reads
        /// the one row (Parish token, right on the "Baptism Report" feature, entry of the token's parish).
        /// Confirmation, First Holy Communion and Holy Matrimony Certificates: the same, with a CertificateReportQueryDTO checked by CertificateReportQueryDTOValidator
        /// and IReportService.GetConfirmationCertificateReportAsync, GetHolyCommunionCertificateReportAsync or GetMatrimonyCertificateReportAsync (right on the
        /// "Confirmation Report", "Holy Eucharist Report" or "Matrimony Report" feature).
        /// A certificate a member views once (phase 16 step C, F9): a "ticket" parameter replaces "id"; the report name gives the kind, CertificateTicketQueryDTOValidator
        /// checks the ticket and the kind, and IReportService.GetTicketCertificateReportAsync claims the ticket and reads the entry for its issuing parish (no Parish
        /// report right: the ticket is the authorisation). A refused, expired or used ticket is shown as the service's message.
        /// </remarks>
        /// <param name="url">The report URL with its parameters.</param>
        /// <param name="report">The loaded report.</param>
        /// <returns>A task that completes when the data is set.</returns>
        /// <exception cref="FaultException">The report is not known, a parameter is invalid, a design is opened without the designer right, or the service refused or failed (its message is shown in the viewer).</exception>
        public override async Task AfterGetDataAsync(string url, XtraReport report)
        {
            ArgumentNullException.ThrowIfNull(url);
            ArgumentNullException.ThrowIfNull(report);
            string[] parts = url.Split('?', 2);
            var parameters = QueryHelpers.ParseQuery(parts.Length > 1 ? parts[1] : string.Empty);
            if (LayoutFactory.IsCustomTemplate(url) && !parameters.ContainsKey(PrintCatalog.IdParameter))
            {
                var access = await reportService.GetCertificateDesignerAccessAsync();
                if (access.StatusCode != ErrorCodes.Success)
                {
                    throw new FaultException(access.StatusMessage);
                }

                return;
            }

            if (parameters.TryGetValue(PrintCatalog.TicketParameter, out var ticketValue))
            {
                var ticketQuery = new CertificateTicketQueryDTO
                {
                    TicketId = ConversionHelper.ToGuid(ticketValue.ToString()),
                    Kind = parts[0] switch
                    {
                        PrintCatalog.BaptismCertificate => CertificateKind.Baptism,
                        PrintCatalog.HolyCommunionCertificate => CertificateKind.HolyCommunion,
                        PrintCatalog.ConfirmationCertificate => CertificateKind.Confirmation,
                        PrintCatalog.MatrimonyCertificate => CertificateKind.Matrimony,
                        _ => default
                    }
                };
                var ticketValidation = await ticketValidator.ValidateAsync(ticketQuery);
                if (!ticketValidation.IsValid)
                {
                    throw new FaultException(string.Join(" ", ticketValidation.Errors.Select(error => error.ErrorMessage).Distinct()));
                }

                var ticketResult = await reportService.GetTicketCertificateReportAsync(ticketQuery);
                if (ticketResult.StatusCode != ErrorCodes.Success || ticketResult.ResultData is null)
                {
                    throw new FaultException(ticketResult.StatusMessage);
                }

                report.DataSource = ticketResult.ResultData;
                return;
            }

            switch (parts[0])
            {
                case PrintCatalog.BaptismCertificate:
                    var certificateQuery = new BaptismCertificateReportQueryDTO
                    {
                        Id = parameters.TryGetValue(PrintCatalog.IdParameter, out var idValue) ? ConversionHelper.ToInt32(idValue.ToString()) : 0,
                    };
                    var certificateValidation = await baptismCertificateValidator.ValidateAsync(certificateQuery);
                    if (!certificateValidation.IsValid)
                    {
                        throw new FaultException(string.Join(" ", certificateValidation.Errors.Select(error => error.ErrorMessage)));
                    }

                    var certificateResult = await reportService.GetBaptismCertificateReportAsync(certificateQuery);
                    if (certificateResult.StatusCode != ErrorCodes.Success || certificateResult.ResultData is not List<BaptismCertificateReportResult> certificates)
                    {
                        throw new FaultException(certificateResult.StatusMessage);
                    }

                    report.DataSource = certificates;
                    break;
                case PrintCatalog.ConfirmationCertificate:
                    var confirmationQuery = new CertificateReportQueryDTO
                    {
                        Id = parameters.TryGetValue(PrintCatalog.IdParameter, out var confirmationId) ? ConversionHelper.ToInt32(confirmationId.ToString()) : 0,
                    };
                    var confirmationValidation = await certificateValidator.ValidateAsync(confirmationQuery);
                    if (!confirmationValidation.IsValid)
                    {
                        throw new FaultException(string.Join(" ", confirmationValidation.Errors.Select(error => error.ErrorMessage)));
                    }

                    var confirmationResult = await reportService.GetConfirmationCertificateReportAsync(confirmationQuery);
                    if (confirmationResult.StatusCode != ErrorCodes.Success || confirmationResult.ResultData is not List<ConfirmationCertificateReportResult> confirmationRows)
                    {
                        throw new FaultException(confirmationResult.StatusMessage);
                    }

                    report.DataSource = confirmationRows;
                    break;
                case PrintCatalog.HolyCommunionCertificate:
                    var holyCommunionQuery = new CertificateReportQueryDTO
                    {
                        Id = parameters.TryGetValue(PrintCatalog.IdParameter, out var holyCommunionId) ? ConversionHelper.ToInt32(holyCommunionId.ToString()) : 0,
                    };
                    var holyCommunionValidation = await certificateValidator.ValidateAsync(holyCommunionQuery);
                    if (!holyCommunionValidation.IsValid)
                    {
                        throw new FaultException(string.Join(" ", holyCommunionValidation.Errors.Select(error => error.ErrorMessage)));
                    }

                    var holyCommunionResult = await reportService.GetHolyCommunionCertificateReportAsync(holyCommunionQuery);
                    if (holyCommunionResult.StatusCode != ErrorCodes.Success || holyCommunionResult.ResultData is not List<HolyCommunionCertificateReportResult> holyCommunionRows)
                    {
                        throw new FaultException(holyCommunionResult.StatusMessage);
                    }

                    report.DataSource = holyCommunionRows;
                    break;
                case PrintCatalog.MatrimonyCertificate:
                    var matrimonyQuery = new CertificateReportQueryDTO
                    {
                        Id = parameters.TryGetValue(PrintCatalog.IdParameter, out var matrimonyId) ? ConversionHelper.ToInt32(matrimonyId.ToString()) : 0,
                    };
                    var matrimonyValidation = await certificateValidator.ValidateAsync(matrimonyQuery);
                    if (!matrimonyValidation.IsValid)
                    {
                        throw new FaultException(string.Join(" ", matrimonyValidation.Errors.Select(error => error.ErrorMessage)));
                    }

                    var matrimonyResult = await reportService.GetMatrimonyCertificateReportAsync(matrimonyQuery);
                    if (matrimonyResult.StatusCode != ErrorCodes.Success || matrimonyResult.ResultData is not List<MatrimonyCertificateReportResult> matrimonyRows)
                    {
                        throw new FaultException(matrimonyResult.StatusMessage);
                    }

                    report.DataSource = matrimonyRows;
                    break;
                default:
                    throw new FaultException(ReportMessages.ReportNotFound);
            }
        }
    }
}
