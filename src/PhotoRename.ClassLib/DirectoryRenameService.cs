using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace PhotoRename.ClassLib
{
    /// <summary>
    /// Creates safe previews and applies photo-file rename operations.
    /// </summary>
    public sealed class DirectoryRenameService
    {
        /// <summary>
        /// Creates a preview for JPG and JPEG files directly inside a directory.
        /// </summary>
        /// <param name="directoryPath">The directory containing the images.</param>
        /// <param name="offset">The fixed number of hours to add to each EXIF capture date.</param>
        /// <returns>A list of proposed operations and any files that must be skipped or reported.</returns>
        /// <exception cref="ArgumentException">The directory path is null, empty, or whitespace.</exception>
        /// <exception cref="DirectoryNotFoundException">The directory does not exist.</exception>
        /// <exception cref="IOException">The directory cannot be enumerated.</exception>
        /// <exception cref="UnauthorizedAccessException">The directory cannot be accessed.</exception>
        public IList<DirectoryRenameItem> CreatePreview(string directoryPath, int offset)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                throw new ArgumentException("A non-empty directory path is required.", nameof(directoryPath));
            }

            var fullDirectoryPath = Path.GetFullPath(directoryPath);
            if (!Directory.Exists(fullDirectoryPath))
            {
                throw new DirectoryNotFoundException("The directory does not exist: " + fullDirectoryPath);
            }

            var files = Directory.GetFiles(fullDirectoryPath, "*", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            var preview = new List<DirectoryRenameItem>();
            foreach (var sourcePath in files)
            {
                var extension = Path.GetExtension(sourcePath);
                if (!IsJpegExtension(extension))
                {
                    continue;
                }

                try
                {
                    var timestamp = PhotoMetadata.GetFileNameTakenFromImage(sourcePath, offset);
                    var destinationPath = Path.Combine(fullDirectoryPath, timestamp + extension);
                    preview.Add(new DirectoryRenameItem(sourcePath, destinationPath, DirectoryRenameStatus.Ready, null));
                }
                catch (InvalidDataException ex)
                {
                    preview.Add(new DirectoryRenameItem(sourcePath, null, DirectoryRenameStatus.Skipped, ex.Message));
                }
                catch (IOException ex)
                {
                    preview.Add(new DirectoryRenameItem(sourcePath, null, DirectoryRenameStatus.Failed, ex.Message));
                }
                catch (UnauthorizedAccessException ex)
                {
                    preview.Add(new DirectoryRenameItem(sourcePath, null, DirectoryRenameStatus.Failed, ex.Message));
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    preview.Add(new DirectoryRenameItem(sourcePath, null, DirectoryRenameStatus.Failed, ex.Message));
                }
            }

            MarkDuplicateDestinations(preview);
            MarkExistingDestinations(preview);
            return preview;
        }

        /// <summary>
        /// Applies the ready operations in a preview without overwriting existing files.
        /// </summary>
        /// <param name="preview">The preview created by <see cref="CreatePreview"/>.</param>
        /// <param name="cancellationToken">A token that cancels processing between file operations.</param>
        /// <exception cref="ArgumentNullException">The preview is null.</exception>
        public void ApplyPreview(IList<DirectoryRenameItem> preview, CancellationToken cancellationToken)
        {
            if (preview == null)
            {
                throw new ArgumentNullException(nameof(preview));
            }

            foreach (var item in preview)
            {
                if (item.Status != DirectoryRenameStatus.Ready)
                {
                    continue;
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    item.SetStatus(DirectoryRenameStatus.Cancelled, "Cancelled before this file was renamed.");
                    continue;
                }

                if (File.Exists(item.DestinationPath))
                {
                    item.SetStatus(DirectoryRenameStatus.Skipped, "A destination file appeared after the preview.");
                    continue;
                }

                try
                {
                    File.Move(item.SourcePath, item.DestinationPath);
                    item.SetStatus(DirectoryRenameStatus.Renamed, null);
                }
                catch (IOException ex)
                {
                    if (File.Exists(item.DestinationPath))
                    {
                        item.SetStatus(DirectoryRenameStatus.Skipped, "A destination file appeared after the preview.");
                    }
                    else
                    {
                        item.SetStatus(DirectoryRenameStatus.Failed, ex.Message);
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    item.SetStatus(DirectoryRenameStatus.Failed, ex.Message);
                }
            }
        }

        private static bool IsJpegExtension(string extension)
        {
            return string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase);
        }

        private static void MarkDuplicateDestinations(IList<DirectoryRenameItem> preview)
        {
            var destinations = new Dictionary<string, List<DirectoryRenameItem>>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in preview)
            {
                if (item.Status != DirectoryRenameStatus.Ready)
                {
                    continue;
                }

                List<DirectoryRenameItem> items;
                if (!destinations.TryGetValue(item.DestinationPath, out items))
                {
                    items = new List<DirectoryRenameItem>();
                    destinations.Add(item.DestinationPath, items);
                }

                items.Add(item);
            }

            foreach (var destination in destinations.Values)
            {
                if (destination.Count < 2)
                {
                    continue;
                }

                foreach (var item in destination)
                {
                    item.SetStatus(DirectoryRenameStatus.Skipped, "Multiple images map to the same destination.");
                }
            }
        }

        private static void MarkExistingDestinations(IList<DirectoryRenameItem> preview)
        {
            foreach (var item in preview)
            {
                if (item.Status != DirectoryRenameStatus.Ready)
                {
                    continue;
                }

                if (string.Equals(item.SourcePath, item.DestinationPath, StringComparison.OrdinalIgnoreCase))
                {
                    item.SetStatus(DirectoryRenameStatus.Unchanged, "The file already has the target name.");
                }
                else if (File.Exists(item.DestinationPath))
                {
                    item.SetStatus(DirectoryRenameStatus.Skipped, "A file with the target name already exists.");
                }
            }
        }
    }
}
