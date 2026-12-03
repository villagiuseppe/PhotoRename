using System;
using System.IO;

namespace PhotoRename.ClassLib
{
    /// <summary>
    /// Provides backward-compatible access to <see cref="PhotoMetadata"/>.
    /// </summary>
    [Obsolete("Use PhotoMetadata instead.")]
    public class Utils
    {
        /// <summary>
        /// Initializes the compatibility facade.
        /// </summary>
        public Utils()
        {
        }

        /// <summary>
        /// Gets the EXIF capture date formatted as a filename timestamp.
        /// </summary>
        /// <param name="fullPath">The path to the image file.</param>
        /// <param name="offset">The fixed number of hours to add to the EXIF capture date.</param>
        /// <returns>The capture date formatted as <c>yyyyMMdd_HHmmss</c>.</returns>
        /// <exception cref="ArgumentException">The path is null, empty, or whitespace.</exception>
        /// <exception cref="InvalidDataException">The image is invalid, unsupported, or has missing or malformed capture-date metadata.</exception>
        /// <exception cref="IOException">A file-system error occurs while opening the image.</exception>
        /// <exception cref="UnauthorizedAccessException">Access to the image is denied.</exception>
        public static string GetFileNameTakenFromImage(string fullPath, Int32 offset)
        {
            return PhotoMetadata.GetFileNameTakenFromImage(fullPath, offset);
        }

        /// <summary>
        /// Gets the EXIF DateTime Original value with a fixed-hour offset applied.
        /// </summary>
        /// <param name="fullPath">The path to the image file.</param>
        /// <param name="offset">The fixed number of hours to add to the EXIF capture date.</param>
        /// <returns>The adjusted capture date.</returns>
        /// <exception cref="ArgumentException">The path is null, empty, or whitespace.</exception>
        /// <exception cref="InvalidDataException">The image is invalid, unsupported, or has missing or malformed capture-date metadata.</exception>
        /// <exception cref="IOException">A file-system error occurs while opening the image.</exception>
        /// <exception cref="UnauthorizedAccessException">Access to the image is denied.</exception>
        public static DateTime GetDateTakenFromImage(string fullPath, Int32 offset)
        {
            return PhotoMetadata.GetDateTakenFromImage(fullPath, offset);
        }
    }
}
