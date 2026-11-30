namespace CatholicConnect.Report.API.Services
{
    /// <summary>
    /// The report storage of the DevExpress Web Document Viewer (ReportViewerController, route DXXRDV): gives the viewer the layout of a report
    /// by name (LayoutFactory) and fills it with the data of IReportService, which checks the signed-in user and the right. A report URL is
    /// "{ReportName}?{parameter}={value}" (PrintCatalog). Reports are read only: nothing is saved from the viewer. A refusal or a failure is
    /// thrown as a FaultException carrying the service's StatusMessage, which the viewer shows unchanged.
    /// </summary>
    /// <param name="reportService">The report data service.</param>
    /// <param name="dioceseListValidator">The validator of the Diocese List filters.</param>
    /// <param name="baptismCertificateValidator">The validator of the Baptism Certificate entry.</param>
    /// <param name="certificateValidator">The validator of the entry of the Confirmation, First Holy Communion and Holy Matrimony Certificates.</param>
    public class ViewerLayoutStore(IReportService reportService, IValidator<DioceseListReportQueryDTO> dioceseListValidator, IValidator<BaptismCertificateReportQueryDTO> baptismCertificateValidator, IValidator<CertificateReportQueryDTO> certificateValidator): ReportStorageWebExtension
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
            using var report = LayoutFactory.GetReport(url.Split('?', 2)[0]);
            return report != null;
        }

        /// <summary>
        /// Gives the layout of the named report, without data.
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>The report layout as XML.</returns>
        /// <exception cref="FaultException">The report name is not known.</exception>
        public override byte[] GetData(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            using var report = LayoutFactory.GetReport(url.Split('?', 2)[0]) ?? throw new FaultException(ReportMessages.ReportNotFound);
            using var stream = new MemoryStream();
            report.SaveLayoutToXml(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Fills the report with its data once the viewer has loaded the layout.
        /// </summary>
        /// <remarks>
        /// Diocese List: the URL parameters become a DioceseListReportQueryDTO (an absent status means all; a status other than true or false
        /// is refused), DioceseListReportQueryDTOValidator checks it, and IReportService.GetDioceseListReportAsync reads the rows.
        /// Users: the designer layout DXItem over the same rows, so it takes the same parameters and the same checks; setting DataSource
        /// replaces the design-time ObjectDataSource of the layout.
        /// Baptism Certificate: the "id" parameter becomes a BaptismCertificateReportQueryDTO (a missing or non-numeric id is 0),
        /// BaptismCertificateReportQueryDTOValidator refuses anything but a positive number, and IReportService.GetBaptismCertificateReportAsync reads
        /// the one row (Parish token, right on the "Baptism Report" feature, entry of the token's parish).
        /// Confirmation, First Holy Communion and Holy Matrimony Certificates: the same, with a CertificateReportQueryDTO checked by CertificateReportQueryDTOValidator
        /// and IReportService.GetConfirmationCertificateReportAsync, GetEucharistCertificateReportAsync or GetMatrimonyCertificateReportAsync (right on the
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
                case PrintCatalog.DioceseList:
                case PrintCatalog.Users:
                    string isClosedText = parameters.TryGetValue(PrintCatalog.IsClosedParameter, out var isClosedValue) ? isClosedValue.ToString() : string.Empty;
                    bool? isClosed = null;
                    if (!string.IsNullOrEmpty(isClosedText))
                    {
                        isClosed = bool.TryParse(isClosedText, out bool closed) ? closed : throw new FaultException(ReportMessages.IsClosedInvalid);
                    }

                    var query = new DioceseListReportQueryDTO
                    {
                        Search = parameters.TryGetValue(PrintCatalog.SearchParameter, out var search) && !string.IsNullOrWhiteSpace(search) ? search.ToString().Trim() : null,
                        IsClosed = isClosed,
                        SortBy = parameters.TryGetValue(PrintCatalog.SortByParameter, out var sortBy) && !string.IsNullOrWhiteSpace(sortBy) ? sortBy.ToString() : null,
                        SortDescending = parameters.TryGetValue(PrintCatalog.SortDescendingParameter, out var descending) && bool.TryParse(descending.ToString(), out bool isDescending) && isDescending,
                    };
                    var validation = await dioceseListValidator.ValidateAsync(query);
                    if (!validation.IsValid)
                    {
                        throw new FaultException(string.Join(" ", validation.Errors.Select(error => error.ErrorMessage)));
                    }

                    var result = await reportService.GetDioceseListReportAsync(query);
                    if (result.StatusCode != ErrorCodes.Success || result.ResultData is not List<DioceseListReportResult> rows)
                    {
                        throw new FaultException(result.StatusMessage);
                    }

                    report.DataSource = rows;
                    break;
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
                case PrintCatalog.EucharistCertificate:
                    var eucharistQuery = new CertificateReportQueryDTO
                    {
                        Id = parameters.TryGetValue(PrintCatalog.IdParameter, out var eucharistId) ? ConversionHelper.ToInt32(eucharistId.ToString()) : 0,
                    };
                    var eucharistValidation = await certificateValidator.ValidateAsync(eucharistQuery);
                    if (!eucharistValidation.IsValid)
                    {
                        throw new FaultException(string.Join(" ", eucharistValidation.Errors.Select(error => error.ErrorMessage)));
                    }

                    var eucharistResult = await reportService.GetEucharistCertificateReportAsync(eucharistQuery);
                    if (eucharistResult.StatusCode != ErrorCodes.Success || eucharistResult.ResultData is not List<EucharistCertificateReportResult> eucharistRows)
                    {
                        throw new FaultException(eucharistResult.StatusMessage);
                    }

                    report.DataSource = eucharistRows;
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
