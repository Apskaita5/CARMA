using System;
using System.IO;

namespace A5Soft.CARMA.Domain.Files
{
    /// <summary>
    /// A container class for file data and metadata.
    /// </summary>
    /// <remarks>
    /// <para>The file name and the content type come from the client and are untrusted: never use the file name as
    /// a path (store under a name of the app's own; <c>Path.GetFileName</c> at the very least), and check the size and
    /// the type of the content itself on the server: [MaxFileSize] and [FileExtension] check property values a client
    /// sets, not the stream.</para>
    /// <para>A file crosses the data portal upstream only (client to server). A use case whose result is a file (a
    /// download) returns it as such; a file nested in a result is written as null.</para>
    /// <para>So a FileContent property of a domain object (or a DTO) is an upload: a repository never loads it, and a
    /// fetched object holds null. Null means nothing uploaded, never a deletion. Whether a file exists is a property of
    /// its own (e.g. <c>bool ScanUploaded</c>); deleting a file is a use case of its own; a non-null upload in an update
    /// is handled as the use case decides (overwrite, refuse, add another).</para>
    /// <para>The instance is shared, not copied: a DTO made from a domain object holds the same one. Whoever created it
    /// disposes it (the data portal disposes the files it received after the call).</para>
    /// </remarks>
    [Serializable]
    public class FileContent : IDisposable
    {
        public FileContent(Stream content, string contentType, string fileName)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            ContentType = contentType ?? throw new ArgumentNullException(nameof(contentType));
            FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
        }


        /// <summary>
        /// Gets a (binary) file content.
        /// </summary>
        public Stream Content { get; }

        /// <summary>
        /// Gets a file content MIME type as defined by IANA.
        /// https://developer.mozilla.org/en-US/docs/Web/HTTP/Basics_of_HTTP/MIME_types/Common_types
        /// </summary>
        public string ContentType { get; }

        /// <summary>
        /// Gets a name of the file.
        /// </summary>
        public string FileName { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            Content.Dispose();
        }
    }
}
