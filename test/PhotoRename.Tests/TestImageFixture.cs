using System;
using System.IO;
using System.Text;

namespace PhotoRename.Test
{
    internal static class TestImageFixture
    {
        private const string OriginalCaptureDate = "2018:12:27 16:57:08";

        internal static string GetPath()
        {
            return Path.Combine(AppContext.BaseDirectory, "data", "TestImage.jpg");
        }

        internal static string CopyTo(string directoryPath, string fileName, string captureDate = null)
        {
            var path = Path.Combine(directoryPath, fileName);
            File.Copy(GetPath(), path);

            if (captureDate != null)
            {
                var image = File.ReadAllBytes(path);
                ReplaceCaptureDate(image, captureDate);
                File.WriteAllBytes(path, image);
            }

            return path;
        }

        private static void ReplaceCaptureDate(byte[] image, string captureDate)
        {
            var original = Encoding.ASCII.GetBytes(OriginalCaptureDate);
            var replacement = Encoding.ASCII.GetBytes(captureDate);
            if (original.Length != replacement.Length)
            {
                throw new ArgumentException("The replacement EXIF date must have the same length.", nameof(captureDate));
            }

            var replacements = 0;
            for (var index = 0; index <= image.Length - original.Length; index++)
            {
                var matches = true;
                for (var dateIndex = 0; dateIndex < original.Length; dateIndex++)
                {
                    if (image[index + dateIndex] != original[dateIndex])
                    {
                        matches = false;
                        break;
                    }
                }

                if (!matches)
                {
                    continue;
                }

                Buffer.BlockCopy(replacement, 0, image, index, replacement.Length);
                replacements++;
                index += original.Length - 1;
            }

            if (replacements == 0)
            {
                throw new InvalidDataException("The test image does not contain the expected EXIF date.");
            }
        }
    }
}
