namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICircularService (DPCommon): every method answers with the same configured ResultArgs and records its name, the portal and the arguments.
    /// </summary>
    public sealed class FakeCircularService: ICircularService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal received by the last call.</summary>
        public CircularPortal? LastPortal { get; private set; }

        /// <summary>Gets the arguments received by the last call, after the portal.</summary>
        public object?[] LastArguments { get; private set; } = [];

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="portal">The portal.</param>
        /// <param name="arguments">The other arguments.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, CircularPortal portal, params object?[] arguments)
        {
            Calls.Add(name);
            LastPortal = portal;
            LastArguments = arguments;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CircularPortal portal, CircularQueryDTO query)
        {
            return Record(nameof(GetListAsync), portal, query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(CircularPortal portal, int id)
        {
            return Record(nameof(GetByIdAsync), portal, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(CircularPortal portal)
        {
            return Record(nameof(GetOptionsAsync), portal);
        }

        /// <summary>Records GetSupersedeOptionsAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSupersedeOptionsAsync(CircularPortal portal, CircularSupersedeQueryDTO query)
        {
            return Record(nameof(GetSupersedeOptionsAsync), portal, query);
        }

        /// <summary>Records GetCircularFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="circularId">The circular.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCircularFileAsync(CircularPortal portal, int circularId)
        {
            return Record(nameof(GetCircularFileAsync), portal, circularId);
        }

        /// <summary>Records GetAttachmentAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="circularId">The circular.</param>
        /// <param name="fileId">The attachment.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAttachmentAsync(CircularPortal portal, int circularId, int fileId)
        {
            return Record(nameof(GetAttachmentAsync), portal, circularId, fileId);
        }

        /// <summary>Records GetAcknowledgmentReportAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAcknowledgmentReportAsync(CircularPortal portal, CircularAcknowledgmentQueryDTO query)
        {
            return Record(nameof(GetAcknowledgmentReportAsync), portal, query);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CircularPortal portal, CircularDTO input)
        {
            return Record(nameof(AddAsync), portal, input);
        }

        /// <summary>Records UploadCircularFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The circular and the file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadCircularFileAsync(CircularPortal portal, CircularFileUploadDTO input)
        {
            return Record(nameof(UploadCircularFileAsync), portal, input);
        }

        /// <summary>Records UploadAttachmentAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The circular and the file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadAttachmentAsync(CircularPortal portal, CircularAttachmentUploadDTO input)
        {
            return Record(nameof(UploadAttachmentAsync), portal, input);
        }

        /// <summary>Records AcknowledgeAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The circular.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AcknowledgeAsync(CircularPortal portal, CircularIdDTO input)
        {
            return Record(nameof(AcknowledgeAsync), portal, input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CircularPortal portal, CircularUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), portal, input);
        }

        /// <summary>Records SetStatusAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The circular and the status.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetStatusAsync(CircularPortal portal, CircularStatusDTO input)
        {
            return Record(nameof(SetStatusAsync), portal, input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(CircularPortal portal, int id)
        {
            return Record(nameof(DeleteAsync), portal, id);
        }

        /// <summary>Records DeleteCircularFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="circularId">The circular.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCircularFileAsync(CircularPortal portal, int circularId)
        {
            return Record(nameof(DeleteCircularFileAsync), portal, circularId);
        }

        /// <summary>Records DeleteAttachmentAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="circularId">The circular.</param>
        /// <param name="fileId">The attachment.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAttachmentAsync(CircularPortal portal, int circularId, int fileId)
        {
            return Record(nameof(DeleteAttachmentAsync), portal, circularId, fileId);
        }
    }
}
