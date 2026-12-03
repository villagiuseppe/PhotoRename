namespace PhotoRename.ClassLib
{
    /// <summary>
    /// Describes the current outcome for one image in a directory rename operation.
    /// </summary>
    public enum DirectoryRenameStatus
    {
        /// <summary>The image is ready to be renamed.</summary>
        Ready,
        /// <summary>The image was skipped because its metadata or destination is unsuitable.</summary>
        Skipped,
        /// <summary>The image could not be processed because an error occurred.</summary>
        Failed,
        /// <summary>The image already has its destination name.</summary>
        Unchanged,
        /// <summary>The image was renamed successfully.</summary>
        Renamed,
        /// <summary>The image was not renamed because the operation was cancelled.</summary>
        Cancelled
    }

    /// <summary>
    /// Contains the preview and final status for one image file.
    /// </summary>
    public sealed class DirectoryRenameItem
    {
        internal DirectoryRenameItem(string sourcePath, string destinationPath, DirectoryRenameStatus status, string message)
        {
            SourcePath = sourcePath;
            DestinationPath = destinationPath;
            Status = status;
            Message = message;
        }

        /// <summary>Gets the full path of the source image.</summary>
        public string SourcePath { get; private set; }

        /// <summary>Gets the proposed full destination path, or <see langword="null" /> when one could not be created.</summary>
        public string DestinationPath { get; private set; }

        /// <summary>Gets the current processing status.</summary>
        public DirectoryRenameStatus Status { get; private set; }

        /// <summary>Gets the reason for a skipped or failed operation, if any.</summary>
        public string Message { get; private set; }

        internal void SetStatus(DirectoryRenameStatus status, string message)
        {
            Status = status;
            Message = message;
        }
    }
}
