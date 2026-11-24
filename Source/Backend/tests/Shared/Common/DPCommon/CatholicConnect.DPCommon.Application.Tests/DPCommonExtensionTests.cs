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
