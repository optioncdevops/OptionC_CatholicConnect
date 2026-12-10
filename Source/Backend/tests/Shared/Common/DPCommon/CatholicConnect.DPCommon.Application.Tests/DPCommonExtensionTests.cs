namespace CatholicConnect.DPCommon.Application.Tests
{
    /// <summary>
    /// Tests for <see cref="DPCommonExtension"/>: the registration entry point the Diocese and Parish hosts call.
    /// </summary>
    public class DPCommonExtensionTests
    {
        [Fact]
        public void AddDPCommonSetup_Services_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            var result = services.AddDPCommonSetup();

            Assert.Same(services, result);
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheInstitutionRepositoriesServicesAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionRepository) && descriptor.ImplementationType == typeof(InstitutionRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionParishRepository) && descriptor.ImplementationType == typeof(InstitutionParishRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionImportRepository) && descriptor.ImplementationType == typeof(InstitutionImportRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionService) && descriptor.ImplementationType == typeof(InstitutionService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionParishService) && descriptor.ImplementationType == typeof(InstitutionParishService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionImportService) && descriptor.ImplementationType == typeof(InstitutionImportService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionInvitationRepository) && descriptor.ImplementationType == typeof(InstitutionInvitationRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionInvitationService) && descriptor.ImplementationType == typeof(InstitutionInvitationService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<InstitutionDTO>) && descriptor.ImplementationType == typeof(InstitutionDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<InstitutionCloseDTO>) && descriptor.ImplementationType == typeof(InstitutionCloseDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<InstitutionParishDTO>) && descriptor.ImplementationType == typeof(InstitutionParishDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<InstitutionAdministratorRevokeDTO>) && descriptor.ImplementationType == typeof(InstitutionAdministratorRevokeDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<InstitutionAdministratorReplaceDTO>) && descriptor.ImplementationType == typeof(InstitutionAdministratorReplaceDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionReportRepository) && descriptor.ImplementationType == typeof(InstitutionReportRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IInstitutionReportService) && descriptor.ImplementationType == typeof(InstitutionReportService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<InstitutionReportQueryDTO>) && descriptor.ImplementationType == typeof(InstitutionReportQueryDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheReligiousPersonRepositoryServiceAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IReligiousPersonRepository) && descriptor.ImplementationType == typeof(ReligiousPersonRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IReligiousPersonService) && descriptor.ImplementationType == typeof(ReligiousPersonService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<ReligiousPersonDTO>) && descriptor.ImplementationType == typeof(ReligiousPersonDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<ReligiousPersonUpdateDTO>) && descriptor.ImplementationType == typeof(ReligiousPersonUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<ReligiousPersonPhotoDTO>) && descriptor.ImplementationType == typeof(ReligiousPersonPhotoDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheUserSignatureRepositoryServiceAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IUserSignatureRepository) && descriptor.ImplementationType == typeof(UserSignatureRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IUserSignatureService) && descriptor.ImplementationType == typeof(UserSignatureService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<UserSignatureImageDTO>) && descriptor.ImplementationType == typeof(UserSignatureImageDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<UserSignatureDTO>) && descriptor.ImplementationType == typeof(UserSignatureDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheCongregationRepositoriesServicesAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationPresenceRepository) && descriptor.ImplementationType == typeof(CongregationPresenceRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationRequestRepository) && descriptor.ImplementationType == typeof(CongregationRequestRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationPresenceService) && descriptor.ImplementationType == typeof(CongregationPresenceService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationRequestService) && descriptor.ImplementationType == typeof(CongregationRequestService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationPresenceDTO>) && descriptor.ImplementationType == typeof(CongregationPresenceDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationRequestDTO>) && descriptor.ImplementationType == typeof(CongregationRequestDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationRequestIdDTO>) && descriptor.ImplementationType == typeof(CongregationRequestIdDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheRC1CongregationRepositoriesServicesAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationHouseRepository) && descriptor.ImplementationType == typeof(CongregationHouseRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationParishRepository) && descriptor.ImplementationType == typeof(CongregationParishRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationDocumentRepository) && descriptor.ImplementationType == typeof(CongregationDocumentRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationHouseService) && descriptor.ImplementationType == typeof(CongregationHouseService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationParishService) && descriptor.ImplementationType == typeof(CongregationParishService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationDocumentService) && descriptor.ImplementationType == typeof(CongregationDocumentService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationPresenceUpdateDTO>) && descriptor.ImplementationType == typeof(CongregationPresenceUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationHouseDTO>) && descriptor.ImplementationType == typeof(CongregationHouseDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationHouseUpdateDTO>) && descriptor.ImplementationType == typeof(CongregationHouseUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationParishDTO>) && descriptor.ImplementationType == typeof(CongregationParishDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationParishUpdateDTO>) && descriptor.ImplementationType == typeof(CongregationParishUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationParishEndDTO>) && descriptor.ImplementationType == typeof(CongregationParishEndDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationDocumentDTO>) && descriptor.ImplementationType == typeof(CongregationDocumentDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheRC3FormationRepositoryAndService()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationFormationRepository) && descriptor.ImplementationType == typeof(CongregationFormationRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationFormationService) && descriptor.ImplementationType == typeof(CongregationFormationService) && descriptor.Lifetime == ServiceLifetime.Scoped);
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheRC4AssignmentAndAbsenceRepositoriesServicesAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationAssignmentRepository) && descriptor.ImplementationType == typeof(CongregationAssignmentRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationAbsenceRepository) && descriptor.ImplementationType == typeof(CongregationAbsenceRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationAssignmentService) && descriptor.ImplementationType == typeof(CongregationAssignmentService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationAbsenceService) && descriptor.ImplementationType == typeof(CongregationAbsenceService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationAssignmentDTO>) && descriptor.ImplementationType == typeof(CongregationAssignmentDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationAssignmentUpdateDTO>) && descriptor.ImplementationType == typeof(CongregationAssignmentUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationAssignmentEndDTO>) && descriptor.ImplementationType == typeof(CongregationAssignmentEndDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationAbsenceDTO>) && descriptor.ImplementationType == typeof(CongregationAbsenceDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationAbsenceUpdateDTO>) && descriptor.ImplementationType == typeof(CongregationAbsenceUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CongregationAbsenceReturnDTO>) && descriptor.ImplementationType == typeof(CongregationAbsenceReturnDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheRC5ParishViewRepositoryAndService()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationParishViewRepository) && descriptor.ImplementationType == typeof(CongregationParishViewRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICongregationParishViewService) && descriptor.ImplementationType == typeof(CongregationParishViewService) && descriptor.Lifetime == ServiceLifetime.Scoped);
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheNewsRepositoryServiceAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(INewsRepository) && descriptor.ImplementationType == typeof(NewsRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(INewsService) && descriptor.ImplementationType == typeof(NewsService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<NewsDTO>) && descriptor.ImplementationType == typeof(NewsDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<NewsUpdateDTO>) && descriptor.ImplementationType == typeof(NewsUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<NewsBannerUploadDTO>) && descriptor.ImplementationType == typeof(NewsBannerUploadDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<NewsFileUploadDTO>) && descriptor.ImplementationType == typeof(NewsFileUploadDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheEventsRepositoryServiceAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IChurchEventRepository) && descriptor.ImplementationType == typeof(ChurchEventRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IChurchEventService) && descriptor.ImplementationType == typeof(ChurchEventService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<ChurchEventDTO>) && descriptor.ImplementationType == typeof(ChurchEventDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<ChurchEventUpdateDTO>) && descriptor.ImplementationType == typeof(ChurchEventUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<ChurchEventBannerUploadDTO>) && descriptor.ImplementationType == typeof(ChurchEventBannerUploadDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<ChurchEventFileUploadDTO>) && descriptor.ImplementationType == typeof(ChurchEventFileUploadDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheCircularsRepositoryServiceAndValidators()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICircularRepository) && descriptor.ImplementationType == typeof(CircularRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICircularService) && descriptor.ImplementationType == typeof(CircularService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CircularDTO>) && descriptor.ImplementationType == typeof(CircularDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CircularUpdateDTO>) && descriptor.ImplementationType == typeof(CircularUpdateDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CircularIdDTO>) && descriptor.ImplementationType == typeof(CircularIdDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CircularStatusDTO>) && descriptor.ImplementationType == typeof(CircularStatusDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CircularFileUploadDTO>) && descriptor.ImplementationType == typeof(CircularFileUploadDTOValidator));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CircularAttachmentUploadDTO>) && descriptor.ImplementationType == typeof(CircularAttachmentUploadDTOValidator));
        }

        [Fact]
        public void AddDPCommonSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => DPCommonExtension.AddDPCommonSetup(null!));
        }

        [Fact]
        public void AddDPCommonSetup_Services_RegistersTheLegacySyncQueueOnly()
        {
            var services = new ServiceCollection();

            services.AddDPCommonSetup();

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ILegacySyncRepository) && descriptor.ImplementationType == typeof(LegacySyncRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ILegacySyncQueueService) && descriptor.ImplementationType == typeof(LegacySyncQueueService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ILegacySyncService));
            Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ILegacySyncProcessor));
        }

        [Fact]
        public void AddDPCommonLegacySyncSetup_Services_RegistersTheSyncServiceAndTheProcessor()
        {
            var services = new ServiceCollection();

            var result = services.AddDPCommonLegacySyncSetup();

            Assert.Same(services, result);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ILegacySyncService) && descriptor.ImplementationType == typeof(LegacySyncService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ILegacySyncProcessor) && descriptor.ImplementationType == typeof(LegacySyncProcessor) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Throws<ArgumentNullException>(() => DPCommonExtension.AddDPCommonLegacySyncSetup(null!));
        }
    }
}
