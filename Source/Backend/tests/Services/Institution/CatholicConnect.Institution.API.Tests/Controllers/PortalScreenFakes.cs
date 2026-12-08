namespace CatholicConnect.Institution.API.Tests.Controllers
{
    /// <summary>
    /// A hand-written fake of IInstitutionService (Institution Profile, IN3).
    /// </summary>
    public sealed class FakeInstitutionService: RecordingFake, IInstitutionService
    {
        /// <summary>Records GetProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProfileAsync()
        {
            return Record(nameof(GetProfileAsync));
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetLogoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLogoAsync()
        {
            return Record(nameof(GetLogoAsync));
        }

        /// <summary>Records UpdateProfileAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateProfileAsync(InstitutionDTO input)
        {
            return Record(nameof(UpdateProfileAsync), input);
        }
    }

    /// <summary>
    /// A hand-written fake of IJobRoleService (Job Roles, IN3).
    /// </summary>
    public sealed class FakeJobRoleService: RecordingFake, IJobRoleService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(JobRoleQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The role.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetCategoriesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCategoriesAsync()
        {
            return Record(nameof(GetCategoriesAsync));
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(JobRoleBaseDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(JobRoleDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The role.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// A hand-written fake of IInstitutionDocumentService (Documents, IN3).
    /// </summary>
    public sealed class FakeInstitutionDocumentService: RecordingFake, IInstitutionDocumentService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(InstitutionDocumentQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The document.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records GetTypesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTypesAsync()
        {
            return Record(nameof(GetTypesAsync));
        }

        /// <summary>Records GetFileAsync.</summary>
        /// <param name="id">The document.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFileAsync(int id)
        {
            return Record(nameof(GetFileAsync), id);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(InstitutionDocumentDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(InstitutionDocumentUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The document.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// Builds in-memory uploaded files for the validator and service tests.
    /// </summary>
    public static class TestFiles
    {
        /// <summary>Gets the first bytes of a PNG file.</summary>
        public static byte[] Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01];

        /// <summary>Gets the first bytes of a JPEG file.</summary>
        public static byte[] Jpeg => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];

        /// <summary>Gets the first bytes of a PDF file.</summary>
        public static byte[] Pdf => "%PDF-1.7 test"u8.ToArray();

        /// <summary>An uploaded file with the given name and content.</summary>
        /// <param name="name">The client file name.</param>
        /// <param name="content">The content.</param>
        /// <returns>The file.</returns>
        public static IFormFile File(string name, byte[] content)
        {
            ArgumentNullException.ThrowIfNull(content);
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>An uploaded file of the given size whose first bytes are a PNG signature.</summary>
        /// <param name="name">The client file name.</param>
        /// <param name="size">The size in bytes.</param>
        /// <returns>The file.</returns>
        public static IFormFile Sized(string name, int size)
        {
            byte[] content = new byte[size];
            Png.CopyTo(content, 0);
            return File(name, content);
        }
    }
}
