using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using Xunit;
using PhotoRename.ClassLib;

namespace PhotoRename.Test
{
    public class UnitTest
    {
        private const string expected = "20181227_165708";

        [Fact]
        public void TestGetDateTakenFromImage()
        {
            var result = string.Format("{0:yyyyMMdd_HHmmss}", PhotoMetadata.GetDateTakenFromImage(TestImageFixture.GetPath(), 0));
            //Assert  
            Assert.Equal(expected, result);

        }
        [Fact]
        public void TestGetFileNameTakenFromImage()
        {
            var result = PhotoMetadata.GetFileNameTakenFromImage(TestImageFixture.GetPath(), 0);
            //Assert  
            Assert.Equal(expected, result);

        }

#pragma warning disable CS0618
        [Fact]
        public void TestUtilsCompatibilityFacade()
        {
            Assert.Equal(expected, Utils.GetFileNameTakenFromImage(TestImageFixture.GetPath(), 0));
            Assert.Equal(
                new DateTime(2018, 12, 27, 16, 57, 8),
                Utils.GetDateTakenFromImage(TestImageFixture.GetPath(), 0));
        }
#pragma warning restore CS0618

        [Fact]
        public void TestGetFileNameTakenFromImageAddsFixedHourOffset()
        {
            var result = PhotoMetadata.GetFileNameTakenFromImage(TestImageFixture.GetPath(), 2);

            Assert.Equal("20181227_185708", result);
        }

        [Fact]
        public void TestGetFileNameTakenFromImageUsesInvariantCulture()
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");

                var result = PhotoMetadata.GetFileNameTakenFromImage(TestImageFixture.GetPath(), 0);

                Assert.Equal(expected, result);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Fact]
        public void TestGetFileNameTakenFromImageAddsPositiveOffsetAcrossYearBoundary()
        {
            var imagePath = TestImageFixture.CopyTo(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".jpg", "2019:12:31 23:30:00");
            try
            {
                Assert.Equal("20200101_003000", PhotoMetadata.GetFileNameTakenFromImage(imagePath, 1));
            }
            finally
            {
                DeleteFileIfPresent(imagePath);
            }
        }

        [Fact]
        public void TestGetFileNameTakenFromImageAddsNegativeOffsetAcrossLeapDay()
        {
            var imagePath = TestImageFixture.CopyTo(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".jpg", "2020:03:01 00:30:00");
            try
            {
                Assert.Equal("20200229_233000", PhotoMetadata.GetFileNameTakenFromImage(imagePath, -1));
            }
            finally
            {
                DeleteFileIfPresent(imagePath);
            }
        }

        [Theory]
        [InlineData(int.MinValue)]
        [InlineData(int.MaxValue)]
        public void TestGetDateTakenFromImageRejectsOffsetsOutsideDateTimeRange(int offset)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PhotoMetadata.GetDateTakenFromImage(TestImageFixture.GetPath(), offset));
        }

        [Fact]
        public void TestGetDateTakenFromImageRejectsWhitespacePath()
        {
            Assert.Throws<ArgumentException>(() => PhotoMetadata.GetDateTakenFromImage(" ", 0));
        }

        [Fact]
        public void TestGetDateTakenFromImagePreservesMissingFileException()
        {
            var imagePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".jpg");

            Assert.Throws<FileNotFoundException>(() => PhotoMetadata.GetDateTakenFromImage(imagePath, 0));
        }

        [Fact]
        public void TestGetDateTakenFromImageRejectsImageWithoutCaptureDate()
        {
            var imagePath = GetTemporaryImagePath();
            try
            {
                using (var image = new Bitmap(1, 1))
                {
                    image.Save(imagePath, ImageFormat.Jpeg);
                }

                Assert.Throws<InvalidDataException>(() => PhotoMetadata.GetDateTakenFromImage(imagePath, 0));
            }
            finally
            {
                DeleteFileIfPresent(imagePath);
            }
        }

        [Fact]
        public void TestGetDateTakenFromImageRejectsMalformedCaptureDate()
        {
            var imagePath = GetTemporaryImagePath();
            try
            {
                var imageBytes = File.ReadAllBytes(TestImageFixture.GetPath());
                var originalDate = Encoding.ASCII.GetBytes("2018:12:27 16:57:08");
                var invalidDate = Encoding.ASCII.GetBytes("2018:99:99 16:57:08");
                var imageContents = Encoding.ASCII.GetString(imageBytes);
                var dateIndex = imageContents.IndexOf("2018:12:27 16:57:08", StringComparison.Ordinal);
                var replacementCount = 0;

                Assert.Equal(originalDate.Length, invalidDate.Length);
                while (dateIndex >= 0)
                {
                    Array.Copy(invalidDate, 0, imageBytes, dateIndex, originalDate.Length);
                    replacementCount++;
                    dateIndex = imageContents.IndexOf("2018:12:27 16:57:08", dateIndex + originalDate.Length, StringComparison.Ordinal);
                }

                Assert.True(replacementCount > 0);
                File.WriteAllBytes(imagePath, imageBytes);

                Assert.Throws<InvalidDataException>(() => PhotoMetadata.GetDateTakenFromImage(imagePath, 0));
            }
            finally
            {
                DeleteFileIfPresent(imagePath);
            }
        }

        [Fact]
        public void TestGetDateTakenFromImageRejectsInvalidImage()
        {
            var imagePath = GetTemporaryImagePath();
            try
            {
                File.WriteAllText(imagePath, "not an image");

                Assert.Throws<InvalidDataException>(() => PhotoMetadata.GetDateTakenFromImage(imagePath, 0));
            }
            finally
            {
                DeleteFileIfPresent(imagePath);
            }
        }

        private static string GetTemporaryImagePath()
        {
            return Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".jpg");
        }

        private static void DeleteFileIfPresent(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

    }
}
