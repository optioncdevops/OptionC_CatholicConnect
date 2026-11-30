namespace CatholicConnect.Report.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ReportService"/>: every outcome of the four sacrament certificates (Baptism, Confirmation, First Holy Communion, Holy Matrimony) with its exact status code and
    /// message (success, no user, a token without a parish, no right, no such entry, the exception path) and the values passed to the repository.
    /// </summary>
    public class ReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        private ReportService Service(UserContextData? user = null)
        {
            return new ReportService(_repository, user ?? new UserContextData { UserId = 7, RoleId = 1 }, NullLogger<ReportService>.Instance);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<BaptismCertificateReportResult>>(result.ResultData);
            Assert.Same(_repository.Certificate, Assert.Single(rows));
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.BaptismReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.Certificate = null;

            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<ConfirmationCertificateReportResult>>(result.ResultData);
            Assert.Same(_repository.ConfirmationCertificate, Assert.Single(rows));
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.ConfirmationReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.ConfirmationReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.ConfirmationCertificate = null;

            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<HolyCommunionCertificateReportResult>>(result.ResultData);
            Assert.Same(_repository.HolyCommunionCertificate, Assert.Single(rows));
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.EucharistReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.EucharistReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.HolyCommunionCertificate = null;

            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<MatrimonyCertificateReportResult>>(result.ResultData);
            Assert.Same(_repository.MatrimonyCertificate, Assert.Single(rows));
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.MatrimonyReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.MatrimonyReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.MatrimonyCertificate = null;

            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// A signed-in user of a parish (the token the Parish app sends).
        /// </summary>
        /// <returns>The user context.</returns>
        private static UserContextData ParishUser()
        {
            return new UserContextData { UserId = 7, RoleId = 3, ParishId = 12 };
        }

        /// <summary>
        /// Hand-written fake of <see cref="IReportRepository"/>: answers <see cref="AccessRight"/> and the certificate rows, or throws, and records the calls.
        /// </summary>
        private sealed class FakeReportRepository: IReportRepository
        {
            /// <summary>Gets or sets the right the access check answers (Read/Write by default).</summary>
            public int AccessRight { get; set; } = 1;

            /// <summary>Gets the feature of the last access check.</summary>
            public int ReceivedFeatureId { get; private set; }

            /// <summary>Gets or sets a value indicating whether the call throws.</summary>
            public bool Throws { get; set; }

            /// <summary>Gets the number of calls.</summary>
            public int Calls { get; private set; }

            /// <summary>Gets or sets the answer of the certificate read (null: no such entry in the parish).</summary>
            public BaptismCertificateReportResult? Certificate { get; set; } = new() { Id = 7, FirstName = "Nelson", LastName = "A", ParishName = "St. John the Baptist Church" };

            /// <summary>Gets the entry id of the last certificate read, or null when it was not read.</summary>
            public int? ReceivedCertificateId { get; private set; }

            /// <summary>
            /// Records the call and answers <see cref="AccessRight"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="featureId">The feature checked.</param>
            /// <returns>The configured right.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<int> GetParishAccessRightAsync(int featureId)
            {
                Calls++;
                ReceivedFeatureId = featureId;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(AccessRight);
            }

            /// <summary>
            /// Records the call and answers <see cref="Certificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="id">The entry id.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<BaptismCertificateReportResult?> GetBaptismCertificateAsync(int id)
            {
                Calls++;
                ReceivedCertificateId = id;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(Certificate);
            }

            /// <summary>Gets or sets the answer of the Confirmation Certificate read (null: no such entry in the parish).</summary>
            public ConfirmationCertificateReportResult? ConfirmationCertificate { get; set; } = new() { Id = 7, FirstName = "Maria", ConfirmationName = "Teresa", ParishName = "St. Mary's Cathedral" };

            /// <summary>
            /// Records the call and answers <see cref="ConfirmationCertificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="id">The entry id.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<ConfirmationCertificateReportResult?> GetConfirmationCertificateAsync(int id)
            {
                Calls++;
                ReceivedCertificateId = id;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(ConfirmationCertificate);
            }

            /// <summary>Gets or sets the answer of the First Holy Communion Certificate read (null: no such entry in the parish).</summary>
            public HolyCommunionCertificateReportResult? HolyCommunionCertificate { get; set; } = new() { Id = 7, FirstName = "Daniel", ParishName = "St. Mary's Cathedral" };

            /// <summary>
            /// Records the call and answers <see cref="HolyCommunionCertificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="id">The entry id.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<HolyCommunionCertificateReportResult?> GetHolyCommunionCertificateAsync(int id)
            {
                Calls++;
                ReceivedCertificateId = id;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(HolyCommunionCertificate);
            }

            /// <summary>Gets or sets the answer of the Holy Matrimony Certificate read (null: no such entry in the parish).</summary>
            public MatrimonyCertificateReportResult? MatrimonyCertificate { get; set; } = new() { Id = 7, GroomFirstName = "John", BrideFirstName = "Maria", ParishName = "St. Mary's Cathedral" };

            /// <summary>
            /// Records the call and answers <see cref="MatrimonyCertificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="id">The entry id.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<MatrimonyCertificateReportResult?> GetMatrimonyCertificateAsync(int id)
            {
                Calls++;
                ReceivedCertificateId = id;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(MatrimonyCertificate);
            }
        }
    }
}
