namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// File-system implementation of <see cref="IFileHandlerService"/> rooted at the service's portal folder under the common document folder
    /// ({ApplicationFilePath:Doc_BasePath}\{PortalFolder}, the portal folder set in code by the host).
    /// All relative paths are resolved with <see cref="ResolvePath"/>, which refuses anything outside the root, and file
    /// names are reduced to their name part, so a client-supplied name such as "..\..\x.exe" cannot escape the root.
    /// </summary>
    /// <param name="options">The ApplicationFilePath settings.</param>
    public class FileHandlerService(IOptions<ApplicationFilePathSetting> options): IFileHandlerService
    {
        private const int BufferSize = 81920;

        private static readonly StringComparison _pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        /// <summary>
        /// Saves an uploaded file under a unique name ("{fileName or GUID}_{UTC timestamp}{extension}").
        /// </summary>
        /// <remarks>
        /// The extension is taken from the uploaded file name and the name prefix is reduced to its name part, so a folder
        /// segment or an invalid character in a client-supplied name cannot reach the path. The file is created with
        /// FileMode.CreateNew, so an existing file is never overwritten, and an empty result is deleted and reported.
        /// </remarks>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="fileName">Optional name prefix; a GUID is used when blank.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The full path of the saved file.</returns>
        /// <exception cref="ArgumentException">The file is missing or empty, or the folder would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        /// <exception cref="IOException">The file could not be written, or it was written empty.</exception>
        public async Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            ValidateFile(file);

            string folder = EnsureDirectory(directoryPath);
            string fullPath = Path.Combine(folder, UniqueName(fileName, Path.GetExtension(file.FileName)));
            await WriteAsync(file, fullPath, FileMode.CreateNew, cancellationToken);
            return fullPath;
        }

        /// <summary>
        /// Saves a stream under a unique name ("{fileName or GUID}_{UTC timestamp}{extension}").
        /// </summary>
        /// <remarks>
        /// A seekable stream is rewound to its start before it is checked and copied; a stream that cannot seek is copied
        /// from its current position. The file is created with FileMode.CreateNew, so an existing file is never overwritten.
        /// </remarks>
        /// <param name="stream">The content; it must not be empty and is read from its start.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="fileName">Optional name prefix; a GUID is used when blank.</param>
        /// <param name="fileExtension">Extension with or without the dot.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The full path of the saved file.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="stream"/> or <paramref name="fileExtension"/> is null.</exception>
        /// <exception cref="ArgumentException">The stream is empty, or the folder would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        /// <exception cref="IOException">The file could not be written.</exception>
        public async Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentNullException.ThrowIfNull(fileExtension);

            if (stream.CanSeek)
            {
                stream.Position = 0;
                if (stream.Length == 0)
                {
                    throw new ArgumentException(ExceptionMessages.StreamEmpty, nameof(stream));
                }
            }

            string folder = EnsureDirectory(directoryPath);
            string extension = fileExtension.StartsWith('.') ? fileExtension : $".{fileExtension}";
            string fullPath = Path.Combine(folder, UniqueName(fileName, extension));

            await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
            {
                await stream.CopyToAsync(target, cancellationToken);
            }

            return fullPath;
        }

        /// <summary>
        /// Saves an uploaded file keeping its own name plus a UTC timestamp ("{name}_{yyyyMMddHHmmssfff}{extension}").
        /// </summary>
        /// <remarks>
        /// The client-supplied name is reduced to its name part and invalid file-name characters become "_", so the saved
        /// name is always safe. The file is created with FileMode.CreateNew, and an empty result is deleted and reported.
        /// </remarks>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The name of the saved file (without folder).</returns>
        /// <exception cref="ArgumentException">The file is missing or empty, or the folder would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        /// <exception cref="IOException">The file could not be written, or it was written empty.</exception>
        public async Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            ValidateFile(file);

            string folder = EnsureDirectory(directoryPath);
            string name = $"{Path.GetFileNameWithoutExtension(SafeName(file.FileName))}_{DateTime.UtcNow:yyyyMMddHHmmssfff}{SafeExtension(file.FileName)}";
            await WriteAsync(file, Path.Combine(folder, name), FileMode.CreateNew, cancellationToken);
            return name;
        }

        /// <summary>
        /// Saves an uploaded file under the given name; when that name is taken, "-1", "-2", ... is added before the extension.
        /// </summary>
        /// <remarks>
        /// Any folder part of <paramref name="fileName"/> is ignored and invalid file-name characters become "_". Existing
        /// files are never overwritten (use ReplaceFileAsync for that), and an empty result is deleted and reported.
        /// </remarks>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="fileName">Wanted file name (any folder part is ignored).</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The name the file was saved under.</returns>
        /// <exception cref="ArgumentException">The file is missing or empty, the name is blank, or the folder would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        /// <exception cref="IOException">The file could not be written, or it was written empty.</exception>
        public async Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            ValidateFile(file);
            ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

            string folder = EnsureDirectory(directoryPath);
            string name = FreeFileName(folder, SafeName(fileName));
            await WriteAsync(file, Path.Combine(folder, name), FileMode.CreateNew, cancellationToken);
            return name;
        }

        /// <summary>
        /// Overwrites a file (or creates it) with an uploaded file.
        /// </summary>
        /// <remarks>
        /// The path is resolved against the root and its folder is created when missing. The file is opened with
        /// FileMode.Create, so existing content is replaced; when the new content is written empty the file is deleted and reported.
        /// </remarks>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="filePath">Path of the file to replace, relative to the root.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The full path of the file.</returns>
        /// <exception cref="ArgumentException">The file is missing or empty, or the path would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        /// <exception cref="IOException">The file could not be written, or it was written empty.</exception>
        public async Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            ValidateFile(file);

            string fullPath = ResolvePath(filePath);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? GetRoot());
            await WriteAsync(file, fullPath, FileMode.Create, cancellationToken);
            return fullPath;
        }

        /// <summary>
        /// Reads a file.
        /// </summary>
        /// <remarks>
        /// The file name is reduced to its name part, so it cannot point outside the folder. The whole file is loaded into
        /// memory; a missing file and a zero-length file are both answered with null.
        /// </remarks>
        /// <param name="directoryPath">Folder, relative to the root.</param>
        /// <param name="fileName">File name.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The content, or null when the file does not exist or is empty.</returns>
        /// <exception cref="ArgumentException">The folder would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        public async Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            string fullPath = Path.Combine(ResolvePath(directoryPath), SafeName(fileName));
            if (!File.Exists(fullPath))
            {
                return null;
            }

            byte[] bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
            return bytes.Length == 0 ? null : bytes;
        }

        /// <summary>
        /// Deletes a file.
        /// </summary>
        /// <remarks>
        /// Only a file is deleted, never a folder. A file that does not exist is not an error; the caller learns it from the result.
        /// </remarks>
        /// <param name="filePath">Path of the file, relative to the root.</param>
        /// <returns>True when a file was deleted; false when it did not exist.</returns>
        /// <exception cref="ArgumentException">The path is blank or would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        public bool DeleteFile(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

            string fullPath = ResolvePath(filePath);
            if (!File.Exists(fullPath))
            {
                return false;
            }

            File.Delete(fullPath);
            return true;
        }

        /// <summary>
        /// Moves a file to another folder; when the name is taken there, "-1", "-2", ... is added before the extension.
        /// </summary>
        /// <remarks>
        /// Both paths are resolved against the root. The destination folder is created when missing, and an existing file in
        /// it is never overwritten.
        /// </remarks>
        /// <param name="sourcePath">Path of the file, relative to the root.</param>
        /// <param name="destinationDirectory">Target folder, relative to the root; it is created when missing.</param>
        /// <returns>The name the file now has, or null when the source does not exist.</returns>
        /// <exception cref="ArgumentException">A path would leave the root.</exception>
        /// <exception cref="InvalidOperationException">ApplicationFilePath:Doc_BasePath is not configured.</exception>
        /// <exception cref="IOException">The file could not be moved.</exception>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            string source = ResolvePath(sourcePath);
            if (!File.Exists(source))
            {
                return null;
            }

            string folder = EnsureDirectory(destinationDirectory);
            string name = FreeFileName(folder, Path.GetFileName(source));
            File.Move(source, Path.Combine(folder, name));
            return name;
        }

        private static void ValidateFile(IFormFile file)
        {
            if (file is null || string.IsNullOrWhiteSpace(file.FileName) || file.Length == 0)
            {
                throw new ArgumentException(ExceptionMessages.FileInvalid, nameof(file));
            }
        }

        private static string SafeName(string fileName)
        {
            string name = Path.GetFileName(fileName ?? string.Empty);
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '_');
            }

            return name.Length == 0 ? "file" : name;
        }

        private static string SafeExtension(string fileName)
        {
            return Path.GetExtension(SafeName(fileName));
        }

        private static string UniqueName(string? fileName, string extension)
        {
            string prefix = string.IsNullOrWhiteSpace(fileName) ? Guid.NewGuid().ToString("N") : Path.GetFileNameWithoutExtension(SafeName(fileName));
            return $"{prefix}_{DateTime.UtcNow:yyyyMMddHHmmssfff}{SafeExtension($"x{extension}")}";
        }

        private static string FreeFileName(string folder, string fileName)
        {
            string name = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            string candidate = fileName;
            for (int index = 1; File.Exists(Path.Combine(folder, candidate)); index++)
            {
                candidate = $"{name}-{index}{extension}";
            }

            return candidate;
        }

        private static async Task WriteAsync(IFormFile file, string fullPath, FileMode mode, CancellationToken cancellationToken)
        {
            await using (var target = new FileStream(fullPath, mode, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
            {
                await file.CopyToAsync(target, cancellationToken);
            }

            // An empty file must never be handed back to a caller as if the upload worked (disk full, client gone mid-upload).
            var written = new FileInfo(fullPath);
            if (written.Length == 0)
            {
                written.Delete();
                throw new IOException(ExceptionMessages.UploadWrittenEmpty.Replace("{0}", SafeName(file.FileName), StringComparison.Ordinal));
            }
        }

        private string GetRoot()
        {
            string path = options.Value.DocBasePath;
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new InvalidOperationException(ExceptionMessages.DocBasePathMissing.Replace("{0}", ApplicationFilePathSetting.SectionName, StringComparison.Ordinal));
            }

            string portal = options.Value.PortalFolder ?? string.Empty;
            if (portal.Length > 0 && (portal.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || portal.Contains('\\', StringComparison.Ordinal) || portal.Contains('/', StringComparison.Ordinal) || portal is "." or ".."))
            {
                throw new InvalidOperationException(ExceptionMessages.PortalFolderInvalid);
            }

            return Path.GetFullPath(Path.Combine(path, portal));
        }

        private string ResolvePath(string relativePath)
        {
            string root = GetRoot();
            string full = Path.GetFullPath(Path.Combine(root, relativePath ?? string.Empty));
            string rootWithSeparator = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;

            if (!full.StartsWith(rootWithSeparator, _pathComparison) && !string.Equals(full, root, _pathComparison))
            {
                throw new ArgumentException(ExceptionMessages.PathOutsideBaseFolder, nameof(relativePath));
            }

            return full;
        }

        private string EnsureDirectory(string directoryPath)
        {
            string folder = ResolvePath(directoryPath);
            _ = Directory.CreateDirectory(folder);
            return folder;
        }
    }
}
