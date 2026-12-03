using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;

namespace PhotoRename.ClassLib
{
    /// <summary>
    /// Reads photo capture metadata and derives filename timestamps.
    /// </summary>
    public static class PhotoMetadata
    {
        private const int DateTimeOriginalPropertyId = 0x9003;
        private const string ExifDateTimeFormat = "yyyy':'MM':'dd HH':'mm':'ss";
        private const string FileNameDateTimeFormat = "yyyyMMdd_HHmmss";

        /// <summary>
        /// Gets the EXIF capture date formatted as a filename timestamp.
        /// </summary>
        /// <param name="fullPath">The path to the image file.</param>
        /// <param name="offset">The fixed number of hours to add to the EXIF capture date.</param>
        /// <returns>The capture date formatted as <c>yyyyMMdd_HHmmss</c>.</returns>
        /// <exception cref="ArgumentException">The path is null, empty, or whitespace.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The adjusted capture date is outside the supported date range.</exception>
        /// <exception cref="InvalidDataException">The image is invalid, unsupported, or has missing or malformed capture-date metadata.</exception>
        /// <exception cref="IOException">A file-system error occurs while opening the image.</exception>
        /// <exception cref="UnauthorizedAccessException">Access to the image is denied.</exception>
        public static string GetFileNameTakenFromImage(string fullPath, int offset)
        {
            return GetDateTakenFromImage(fullPath, offset).ToString(FileNameDateTimeFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Gets the EXIF DateTime Original value with a fixed-hour offset applied.
        /// </summary>
        /// <param name="fullPath">The path to the image file.</param>
        /// <param name="offset">The fixed number of hours to add to the EXIF capture date.</param>
        /// <returns>The adjusted capture date.</returns>
        /// <exception cref="ArgumentException">The path is null, empty, or whitespace.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The adjusted capture date is outside the supported date range.</exception>
        /// <exception cref="InvalidDataException">The image is invalid, unsupported, or has missing or malformed capture-date metadata.</exception>
        /// <exception cref="IOException">A file-system error occurs while opening the image.</exception>
        /// <exception cref="UnauthorizedAccessException">Access to the image is denied.</exception>
        public static DateTime GetDateTakenFromImage(string fullPath, int offset)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
            {
                throw new ArgumentException("A non-empty image path is required.", nameof(fullPath));
            }

            using (FileStream fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
            {
                Image image;
                try
                {
                    image = Image.FromStream(fs, false, false);
                }
                catch (ArgumentException ex)
                {
                    throw new InvalidDataException("The file is not a valid or supported image.", ex);
                }

                using (image)
                {
                    PropertyItem propertyItem;
                    try
                    {
                        propertyItem = image.GetPropertyItem(DateTimeOriginalPropertyId);
                    }
                    catch (ArgumentException ex)
                    {
                        throw new InvalidDataException("The image does not contain EXIF DateTime Original metadata.", ex);
                    }

                    if (propertyItem == null || propertyItem.Value == null || propertyItem.Value.Length == 0)
                    {
                        throw new InvalidDataException("The image does not contain EXIF DateTime Original metadata.");
                    }

                    string dateTaken = Encoding.ASCII.GetString(propertyItem.Value).Trim('\0', ' ', '\t', '\r', '\n');
                    DateTime date;
                    if (!DateTime.TryParseExact(dateTaken, ExifDateTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                    {
                        throw new InvalidDataException("The image contains an invalid EXIF DateTime Original value.");
                    }

                    return date.AddHours(offset);
                }
            }
        }
    }
}
