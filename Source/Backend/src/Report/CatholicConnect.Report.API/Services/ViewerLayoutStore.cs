namespace CatholicConnect.Report.API.Services
{
    /// <summary>
    /// The report storage of the DevExpress Web Document Viewer (ReportViewerController, route DXXRDV): gives the viewer the layout of a report
    /// by name (LayoutFactory) and fills it with the data of IReportService, which checks the signed-in user and the right. A report URL is
    /// "{ReportName}?{parameter}={value}" (PrintCatalog). Reports are read only: nothing is saved from the viewer. A refusal or a failure is
    /// thrown as a FaultException carrying the service's StatusMessage, which the viewer shows unchanged.
    /// </summary>
    /// <param name="reportService">The report data service.</param>
    /// <param name="baptismCertificateValidator">The validator of the Baptism Certificate entry.</param>
    /// <param name="certificateValidator">The validator of the entry of the Confirmation, First Holy Communion and Holy Matrimony Certificates.</param>
    public class ViewerLayoutStore(IReportService reportService, IValidator<BaptismCertificateReportQueryDTO> baptismCertificateValidator, IValidator<CertificateReportQueryDTO> certificateValidator): ReportStorageWebExtension
    {
        /// <summary>
        /// Reports are never saved from the viewer.
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>Always false.</returns>
        public override bool CanSetData(string url)
        {
            return false;
        }

        /// <summary>
        /// Accepts a URL whose report name is known to LayoutFactory.
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>True when the report name is known.</returns>
        public override bool IsValidUrl(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            using var report = LayoutFactory.GetReport(url);
            return report != null;
        }

        /// <summary>
        /// Gives the layout of the named report, without data: the layout of the URL's "template" parameter (the parish's Report Settings choice), or the
        /// Standard layout when the parameter is missing or unknown (LayoutFactory.GetReport).
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>The report layout as XML.</returns>
        /// <exception cref="FaultException">The report name is not known.</exception>
        public override byte[] GetData(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            using var report = LayoutFactory.GetReport(url) ?? throw new FaultException(ReportMessages.ReportNotFound);
            using var stream = new MemoryStream();
            report.SaveLayoutToXml(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Fills the report with its data once the viewer has loaded the layout.
        /// </summary>
        /// <remarks>
        /// Baptism Certificate: the "id" parameter becomes a BaptismCertificateReportQueryDTO (a missing or non-numeric id is 0),
        /// BaptismCertificateReportQueryDTOValidator refuses anything but a positive number, and IReportService.GetBaptismCertificateReportAsync reads
        /// the one row (Parish token, right on the "Baptism Report" feature, entry of the token's parish).
        /// Confirmation, First Holy Communion and Holy Matrimony Certificates: the same, with a CertificateReportQueryDTO checked by CertificateReportQueryDTOValidator
        /// and IReportService.GetConfirmationCertificateReportAsync, GetHolyCommunionCertificateReportAsync or GetMatrimonyCertificateReportAsync (right on the
        /// "Confirmation Report", "Holy Eucharist Report" or "Matrimony Report" feature).
        /// </remarks>
        /// <param name="url">The report URL with its parameters.</param>
        /// <param name="report">The loaded report.</param>
        /// <returns>A task that completes when the data is set.</returns>
        /// <exception cref="FaultException">The report is not known, a parameter is invalid, or the service refused or failed (its message is shown in the viewer).</exception>
        public override async Task AfterGetDataAsync(string url, XtraReport report)
        {
            ArgumentNullException.ThrowIfNull(url);
            ArgumentNullException.ThrowIfNull(report);
            string[] parts = url.Split('?', 2);
            var parameters = QueryHelpers.ParseQuery(parts.Length > 1 ? parts[1] : string.Empty);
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
