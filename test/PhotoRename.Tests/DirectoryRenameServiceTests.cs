using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using PhotoRename.ClassLib;
using Xunit;

namespace PhotoRename.Test
{
    public class DirectoryRenameServiceTests
    {
        private readonly DirectoryRenameService service = new DirectoryRenameService();

        [Fact]
        public void CreatePreviewIncludesOnlyTopLevelJpegFiles()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                CopyFixture(directoryPath, "first.jpg");
                CopyFixture(directoryPath, "second.JPEG");
                File.WriteAllText(Path.Combine(directoryPath, "ignored.png"), "not a photo");
                var subdirectory = Directory.CreateDirectory(Path.Combine(directoryPath, "nested")).FullName;
                CopyFixture(subdirectory, "nested.jpg");

                var preview = service.CreatePreview(directoryPath, 0);

                Assert.Equal(2, preview.Count);
                Assert.Equal(Path.Combine(directoryPath, "first.jpg"), preview[0].SourcePath);
                Assert.Equal(Path.Combine(directoryPath, "second.JPEG"), preview[1].SourcePath);
                Assert.All(preview, item => Assert.Equal(DirectoryRenameStatus.Ready, item.Status));
                Assert.Equal(".JPEG", Path.GetExtension(preview[1].DestinationPath));
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        [Fact]
        public void CreatePreviewSkipsAllFilesWithDuplicateDestinations()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                CopyFixture(directoryPath, "first.jpg");
                CopyFixture(directoryPath, "second.jpg");

                var preview = service.CreatePreview(directoryPath, 0);

                Assert.Equal(2, preview.Count);
                Assert.All(preview, item => Assert.Equal(DirectoryRenameStatus.Skipped, item.Status));
                Assert.All(preview, item => Assert.Contains("same destination", item.Message));
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        [Fact]
        public void CreatePreviewSkipsExistingDestinationWithoutOverwritingIt()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                CopyFixture(directoryPath, "original.jpg");
                var destinationPath = Path.Combine(directoryPath, "20181227_165708.jpg");
                File.WriteAllText(destinationPath, "keep existing file");

                var preview = service.CreatePreview(directoryPath, 0);

                Assert.Equal(2, preview.Count);
                Assert.All(preview, item => Assert.Equal(DirectoryRenameStatus.Skipped, item.Status));
                service.ApplyPreview(preview, CancellationToken.None);

                Assert.True(File.Exists(Path.Combine(directoryPath, "original.jpg")));
                Assert.Equal("keep existing file", File.ReadAllText(destinationPath));
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        [Fact]
        public void ApplyPreviewRenamesOnlyAfterThePreviewIsApplied()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                var sourcePath = CopyFixture(directoryPath, "original.jpg");
                var preview = service.CreatePreview(directoryPath, 0);
                var destinationPath = Path.Combine(directoryPath, "20181227_165708.jpg");

                Assert.Equal(DirectoryRenameStatus.Ready, preview[0].Status);
                Assert.True(File.Exists(sourcePath));
                Assert.False(File.Exists(destinationPath));

                service.ApplyPreview(preview, CancellationToken.None);

                Assert.Equal(DirectoryRenameStatus.Renamed, preview[0].Status);
                Assert.False(File.Exists(sourcePath));
                Assert.True(File.Exists(destinationPath));
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        [Fact]
        public void ApplyPreviewLeavesFilesUntouchedWhenCancelled()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                var sourcePath = CopyFixture(directoryPath, "original.jpg");
                var preview = service.CreatePreview(directoryPath, 0);
                var destinationPath = Path.Combine(directoryPath, "20181227_165708.jpg");

                using (var cancellation = new CancellationTokenSource())
                {
                    cancellation.Cancel();
                    service.ApplyPreview(preview, cancellation.Token);
                }

                Assert.Equal(DirectoryRenameStatus.Cancelled, preview[0].Status);
                Assert.True(File.Exists(sourcePath));
                Assert.False(File.Exists(destinationPath));
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        [Fact]
        public void ApplyPreviewReportsFileSystemFailureAndContinuesWithRemainingFiles()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                CopyFixture(directoryPath, "first.jpg", "2019:12:31 23:30:00");
                CopyFixture(directoryPath, "second.jpg", "2020:01:01 12:00:00");
                var preview = service.CreatePreview(directoryPath, 0);
                var failedSourcePath = preview[0].SourcePath;
                var successfulSourcePath = preview[1].SourcePath;
                var successfulDestinationPath = preview[1].DestinationPath;

                File.Delete(failedSourcePath);
                service.ApplyPreview(preview, CancellationToken.None);

                Assert.Equal(DirectoryRenameStatus.Failed, preview[0].Status);
                Assert.False(string.IsNullOrWhiteSpace(preview[0].Message));
                Assert.Equal(DirectoryRenameStatus.Renamed, preview[1].Status);
                Assert.False(File.Exists(successfulSourcePath));
                Assert.True(File.Exists(successfulDestinationPath));
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        [Fact]
        public void ApplyPreviewSkipsDestinationCreatedAfterPreview()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                var sourcePath = CopyFixture(directoryPath, "original.jpg");
                var preview = service.CreatePreview(directoryPath, 0);
                var destinationPath = preview[0].DestinationPath;
                File.WriteAllText(destinationPath, "keep existing file");

                service.ApplyPreview(preview, CancellationToken.None);

                Assert.Equal(DirectoryRenameStatus.Skipped, preview[0].Status);
                Assert.True(File.Exists(sourcePath));
                Assert.Equal("keep existing file", File.ReadAllText(destinationPath));
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        [Fact]
        public void CreatePreviewSkipsImagesWithoutCaptureDate()
        {
            var directoryPath = CreateTemporaryDirectory();
            try
            {
                var imagePath = Path.Combine(directoryPath, "no-date.jpg");
                using (var image = new Bitmap(1, 1))
                {
                    image.Save(imagePath, ImageFormat.Jpeg);
                }

                var preview = service.CreatePreview(directoryPath, 0);

                Assert.Single(preview);
                Assert.Equal(DirectoryRenameStatus.Skipped, preview[0].Status);
                Assert.Contains("DateTime Original", preview[0].Message);
            }
            finally
            {
                DeleteDirectoryIfPresent(directoryPath);
            }
        }

        private static string CreateTemporaryDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static string CopyFixture(string directoryPath, string fileName, string captureDate = null)
        {
            return TestImageFixture.CopyTo(directoryPath, fileName, captureDate);
        }

        private static void DeleteDirectoryIfPresent(string path)
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }
    }
}
