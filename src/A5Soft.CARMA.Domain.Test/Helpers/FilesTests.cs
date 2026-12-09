using System;
using System.IO;
using A5Soft.CARMA.Domain.Files;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class FilesTests
    {
        [Theory]
        [InlineData(".PDF", FileType.Pdf)]
        [InlineData("tif", FileType.Tiff)]
        [InlineData(".htm", FileType.Html)]
        [InlineData(".gz", FileType.GZip)]
        [InlineData("gzip", FileType.GZip)]
        [InlineData(" .docx ", FileType.Docx)]
        [InlineData("exe", FileType.Unknown)]
        [InlineData("1", FileType.Unknown)]
        [InlineData("15", FileType.Unknown)]
        [InlineData(" ", FileType.Unknown)]
        [InlineData(null, FileType.Unknown)]
        public void GetFileType_ByExtension_NeverByNumber(string extension, FileType expected)
        {
            Assert.Equal(expected, extension.GetFileType());
        }

        [Fact]
        public void GetFileType_EveryTypeByItsName()
        {
            foreach (FileType type in Enum.GetValues(typeof(FileType)))
            {
                if (type == FileType.Unknown) continue;
                Assert.Equal(type, type.ToString().GetFileType());
            }
        }

        [Fact]
        public void GetFileExtension_EveryValue_RoundTripsThroughGetFileType()
        {
            foreach (FileType type in Enum.GetValues(typeof(FileType)))
            {
                if (type == FileType.Unknown) continue;
                var extension = type.GetFileExtension();
                Assert.StartsWith(".", extension);
                Assert.Equal(extension.ToLowerInvariant(), extension);
                Assert.Equal(type, extension.GetFileType());
            }
        }

        [Fact]
        public void GetFileExtension_GZipAndUnknown()
        {
            Assert.Equal(".gz", FileType.GZip.GetFileExtension());
            Assert.Equal(string.Empty, FileType.Unknown.GetFileExtension());
            Assert.Equal(".tiff", FileType.Tiff.GetFileExtension());
        }

        [Theory]
        [InlineData(FileType.Pdf, "application/pdf")]
        [InlineData(FileType.Unknown, "application/octet-stream")]
        [InlineData(FileType.Adoc, "application/vnd.lt.archyvai.adoc-2008")]
        [InlineData(FileType.Docx, "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
        [InlineData(FileType.Json, "application/json")]
        public void GetFileMediaType_KnownTypes(FileType type, string expected)
        {
            Assert.Equal(expected, type.GetFileMediaType());
        }

        [Fact]
        public void GetFileMediaType_EveryValueHasOne()
        {
            foreach (FileType type in Enum.GetValues(typeof(FileType)))
                Assert.False(string.IsNullOrWhiteSpace(type.GetFileMediaType()));
            Assert.Throws<NotImplementedException>(() => ((FileType)999).GetFileMediaType());
        }

        [Fact]
        public void FileContent_Dispose_DisposesTheStream_TwiceIsHarmless()
        {
            var stream = new MemoryStream(new byte[] { 1 });
            var content = new FileContent(stream, FileContentType.Pdf, "a.pdf");

            content.Dispose();
            content.Dispose();

            Assert.False(stream.CanRead);
            Assert.Throws<ArgumentNullException>(() => new FileContent(null, FileContentType.Pdf, "a.pdf"));
            Assert.Throws<ArgumentNullException>(() => new FileContent(new MemoryStream(), null, "a.pdf"));
            Assert.Throws<ArgumentNullException>(() => new FileContent(new MemoryStream(), FileContentType.Pdf, null));
        }
    }
}
