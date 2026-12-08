using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Domain.Files
{
    /// <summary>
    /// Extension methods for handling files.
    /// </summary>
    public static class Extensions
    {
        // the usual extensions of each type, the alternative ones included (any case, without the dot)
        private static readonly Dictionary<string, FileType> FileTypesByExtension
            = new Dictionary<string, FileType>(StringComparer.OrdinalIgnoreCase)
            {
                ["xml"] = FileType.Xml,
                ["pdf"] = FileType.Pdf,
                ["doc"] = FileType.Doc,
                ["docx"] = FileType.Docx,
                ["xls"] = FileType.Xls,
                ["xlsx"] = FileType.Xlsx,
                ["json"] = FileType.Json,
                ["png"] = FileType.Png,
                ["tif"] = FileType.Tiff,
                ["tiff"] = FileType.Tiff,
                ["htm"] = FileType.Html,
                ["html"] = FileType.Html,
                ["csv"] = FileType.Csv,
                ["rtf"] = FileType.Rtf,
                ["txt"] = FileType.Txt,
                ["zip"] = FileType.Zip,
                ["gz"] = FileType.GZip,
                ["gzip"] = FileType.GZip,
                ["adoc"] = FileType.Adoc
            };

        /// <summary>
        /// Gets a type of the file for the file extension specified.
        /// </summary>
        /// <param name="fileExtension">a file extension to get a file type for, with or without the dot, any case
        /// (alternative extensions included: .tif, .htm, .gz)</param>
        /// <returns>a type of the file; <see cref="FileType.Unknown"/> for none or an unknown extension</returns>
        /// <remarks>Tells the type a name claims, not what a file holds: a server checks the content itself.</remarks>
        public static FileType GetFileType(this string fileExtension)
        {
            if (fileExtension.IsNullOrWhiteSpace()) return FileType.Unknown;

            var ext = fileExtension.Trim().TrimStart('.');
            if (FileTypesByExtension.TryGetValue(ext, out var result)) return result;

            // a type added later without a table entry: by its name (never by a number)
            if (ext.Length > 0 && char.IsLetter(ext[0]) && Enum.TryParse(ext, true, out FileType byName)
                && Enum.IsDefined(typeof(FileType), byName)) return byName;

            return FileType.Unknown;
        }

        /// <summary>
        /// Gets a file media (MIME) type.
        /// </summary>
        /// <param name="fileType">a type of the file to get the media (MIME) type for</param>
        /// <returns>file media (MIME) type</returns>
        public static string GetFileMediaType(this FileType fileType)
        {
            switch (fileType)
            {
                case FileType.Adoc:
                    return FileContentType.Adoc;
                case FileType.Csv:
                    return FileContentType.Csv;
                case FileType.Doc:
                    return FileContentType.MsWord;
                case FileType.Docx:
                    return FileContentType.OpenXmlWord;
                case FileType.GZip:
                    return FileContentType.GZip;
                case FileType.Html:
                    return FileContentType.Html;
                case FileType.Json:
                    return FileContentType.Json;
                case FileType.Pdf:
                    return FileContentType.Pdf;
                case FileType.Png:
                    return FileContentType.Png;
                case FileType.Rtf:
                    return FileContentType.Rtf;
                case FileType.Tiff:
                    return FileContentType.Tiff;
                case FileType.Txt:
                    return FileContentType.PlainText;
                case FileType.Unknown:
                    return FileContentType.Binary;
                case FileType.Xls:
                    return FileContentType.MsExcel;
                case FileType.Xlsx:
                    return FileContentType.OpenXmlExcel;
                case FileType.Zip:
                    return FileContentType.Zip;
                case FileType.Xml:
                    return FileContentType.Xml;
                default:
                    throw new NotImplementedException($"File type {fileType.ToString()} is not implemented in method {nameof(GetFileMediaType)}.");
            }
        }

        /// <summary>
        /// Gets an extension for the file of the specified type.
        /// </summary>
        /// <param name="fileType">a type of the file to get an extension for</param>
        /// <returns>an extension for the file (prefixed with ., lower case); empty for
        /// <see cref="FileType.Unknown"/></returns>
        public static string GetFileExtension(this FileType fileType)
        {
            switch (fileType)
            {
                case FileType.Unknown: return string.Empty;
                case FileType.GZip: return ".gz";
                default: return $".{fileType.ToString().ToLowerInvariant()}";
            }
        }
    }
}
