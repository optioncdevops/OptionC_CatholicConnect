namespace CatholicConnect.Report.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ReportService"/>: every outcome of the Diocese List report, the Report Portal sign-in and the four sacrament certificates (Baptism, Confirmation, First Holy Communion, Holy Matrimony) with its exact status code and
    /// message (success, no user, a token of another portal or without a parish, no right, too many rows, no such entry, the exception path) and the values passed to the repository.
    /// </summary>
    public class ReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        private ReportService Service(UserContextData? user = null)
        {
            return new ReportService(_repository, user ?? new UserContextData { UserId = 7, RoleId = 1 }, NullLogger<ReportService>.Instance);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_RowsWithinLimit_ReturnsSuccessWithTheRows()
        {
            _repository.AccessRight = 2;
            _repository.Data = new DioceseListReportDataResult { Rows = [new DioceseListReportResult { Code = "D1", Name = "Madras" }], TotalCount = 1 };
            var query = new DioceseListReportQueryDTO { Search = "Ma", IsClosed = false, SortBy = "code", SortDescending = true };

            var result = await Service().GetDioceseListReportAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Data.Rows, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
            Assert.Equal(AcutisFeature.Diocese, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(4, 0, 0)]
        [InlineData(0, 9, 0)]
        [InlineData(0, 0, 3)]
        public async Task GetDioceseListReportAsync_TokenOfAnotherPortal_ReturnsForbiddenWithoutReadingData(int dioceseId, int parishId, int organizationId)
        {
            var user = new UserContextData { UserId = 7, RoleId = 1, DioceseId = dioceseId, ParishId = parishId, OrganizationId = organizationId };

            var result = await Service(user).GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingRows()
        {
            _repository.AccessRight = 0;

            var result = await Service().GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedQuery);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_MoreRowsThanTheLimit_ReturnsUnprocessableEntityWithTheLimit()
        {
            _repository.Data = new DioceseListReportDataResult { TotalCount = ReportLimits.MaxRows + 1 };

            var result = await Service().GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("The Report Has More Than 5000 Rows. Narrow The Search Or The Status And Print Again.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SignInPortalAsync_ActiveAccountAndMatchingPassword_ReturnsTheAccount()
        {
            _repository.PortalAccount = new ReportPortalCredentialResult { UserId = 7, RoleId = 2, Email = "admin@example.org", PasswordMatches = true, IsActive = true };

            var result = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = "  admin@example.org ", Password = "Secret#123" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ReportMessages.PortalSignedIn, result.StatusMessage);
            var account = Assert.IsType<ReportPortalAccountResult>(result.ResultData);
            Assert.Equal(7, account.UserId);
            Assert.Equal(2, account.RoleId);
            Assert.NotNull(_repository.ReceivedSignIn);
            Assert.Equal("admin@example.org", _repository.ReceivedSignIn.Email);
            Assert.Equal("Secret#123", _repository.ReceivedSignIn.Password);
        }

        [Fact]
        public async Task SignInPortalAsync_WrongPassword_ReturnsUnAuthorizedWithTheSameMessageAsAnUnknownEmail()
        {
            _repository.PortalAccount = new ReportPortalCredentialResult { UserId = 7, RoleId = 2, PasswordMatches = false, IsActive = true };

            var wrongPassword = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = "admin@example.org", Password = "wrong" });
            _repository.PortalAccount = null;
            var unknownEmail = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = "nobody@example.org", Password = "wrong" });

            Assert.Equal(ErrorCodes.UnAuthorized, wrongPassword.StatusCode);
            Assert.Equal(ReportMessages.PortalInvalidCredentials, wrongPassword.StatusMessage);
            Assert.Null(wrongPassword.ResultData);
            Assert.Equal(wrongPassword.StatusCode, unknownEmail.StatusCode);
            Assert.Equal(wrongPassword.StatusMessage, unknownEmail.StatusMessage);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task SignInPortalAsync_DisabledOrLockedAccount_ReturnsForbidden(bool isActive, bool isLocked)
        {
            _repository.PortalAccount = new ReportPortalCredentialResult { UserId = 7, RoleId = 2, PasswordMatches = true, IsActive = isActive, IsLocked = isLocked };

            var result = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = "admin@example.org", Password = "Secret#123" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ReportMessages.PortalAccountUnavailable, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData("", "Secret#123")]
        [InlineData("   ", "Secret#123")]
        [InlineData("admin@example.org", "")]
        public async Task SignInPortalAsync_EmptyValue_ReturnsUnAuthorizedWithoutADatabaseCall(string email, string password)
        {
            var result = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = email, Password = password });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ReportMessages.PortalInvalidCredentials, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SignInPortalAsync_OverLongValues_ReturnsUnAuthorizedWithoutADatabaseCall()
        {
            var longEmail = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = new string('a', ReportLimits.PortalEmailMaxLength + 1), Password = "Secret#123" });
            var longPassword = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = "admin@example.org", Password = new string('p', ReportLimits.PortalPasswordMaxLength + 1) });

            Assert.Equal(ErrorCodes.UnAuthorized, longEmail.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, longPassword.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SignInPortalAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(new UserContextData()).SignInPortalAsync(new ReportPortalSignInDTO { Email = "admin@example.org", Password = "Secret#123" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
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
        public async Task GetEucharistCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetEucharistCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<EucharistCertificateReportResult>>(result.ResultData);
            Assert.Same(_repository.EucharistCertificate, Assert.Single(rows));
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.EucharistReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetEucharistCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetEucharistCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetEucharistCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetEucharistCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetEucharistCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetEucharistCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.EucharistReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetEucharistCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.EucharistCertificate = null;

            var result = await Service(ParishUser()).GetEucharistCertificateReportAsync(new CertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetEucharistCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetEucharistCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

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
        /// Hand-written fake of <see cref="IReportRepository"/>: answers <see cref="AccessRight"/> and <see cref="Data"/>, or throws, and records the calls.
        /// </summary>
        private sealed class FakeReportRepository: IReportRepository
        {
            /// <summary>Gets or sets the right the access check answers (Read/Write by default).</summary>
            public int AccessRight { get; set; } = 1;

            /// <summary>Gets the feature of the last access check.</summary>
            public int ReceivedFeatureId { get; private set; }

            /// <summary>Gets or sets the answer of the list procedure.</summary>
            public DioceseListReportDataResult Data { get; set; } = new();

            /// <summary>Gets or sets a value indicating whether the call throws.</summary>
            public bool Throws { get; set; }

            /// <summary>Gets the number of calls.</summary>
            public int Calls { get; private set; }

            /// <summary>Gets the filters of the last call.</summary>
            public DioceseListReportQueryDTO? ReceivedQuery { get; private set; }

            /// <summary>
            /// Records the call and answers <see cref="AccessRight"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="featureId">The feature checked.</param>
            /// <returns>The configured right.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<int> GetAcutisAccessRightAsync(int featureId)
            {
                Calls++;
                ReceivedFeatureId = featureId;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(AccessRight);
            }

            /// <summary>
            /// Records the call and answers <see cref="Data"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="query">The filters of the report.</param>
            /// <returns>The configured answer.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<DioceseListReportDataResult> GetDioceseListReportAsync(DioceseListReportQueryDTO query)
            {
                Calls++;
                ReceivedQuery = query;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(Data);
            }

            /// <summary>Gets or sets the answer of the sign-in lookup (null: no account with that e-mail).</summary>
            public ReportPortalCredentialResult? PortalAccount { get; set; }

            /// <summary>Gets the credentials of the last sign-in lookup.</summary>
            public ReportPortalSignInDTO? ReceivedSignIn { get; private set; }

            /// <summary>
            /// Records the call and answers <see cref="PortalAccount"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="input">The credentials typed.</param>
            /// <returns>The configured account.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<ReportPortalCredentialResult?> GetPortalAccountAsync(ReportPortalSignInDTO input)
            {
                Calls++;
                ReceivedSignIn = input;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(PortalAccount);
            }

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
            public EucharistCertificateReportResult? EucharistCertificate { get; set; } = new() { Id = 7, FirstName = "Daniel", ParishName = "St. Mary's Cathedral" };

            /// <summary>
            /// Records the call and answers <see cref="EucharistCertificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="id">The entry id.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<EucharistCertificateReportResult?> GetEucharistCertificateAsync(int id)
            {
                Calls++;
                ReceivedCertificateId = id;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(EucharistCertificate);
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
