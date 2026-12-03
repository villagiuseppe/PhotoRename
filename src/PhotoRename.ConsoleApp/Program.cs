using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using PhotoRename.ClassLib;

namespace PhotoRename.ConsoleApp
{
    internal class Program
    {
        internal static int Main(string[] args)
        {
            if (args.Length == 1 && string.Equals(args[0], "--help", StringComparison.Ordinal))
            {
                PrintUsage();
                return 0;
            }

            string directoryPath;
            int offset;
            if (!TryParseArguments(args, out directoryPath, out offset))
            {
                PrintUsage();
                return 2;
            }

            if (directoryPath == null)
            {
                Console.Write("Directory path: ");
                directoryPath = Console.ReadLine();
            }

            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                Console.Error.WriteLine("A directory path is required.");
                return 2;
            }

            var service = new DirectoryRenameService();
            IList<DirectoryRenameItem> preview;
            try
            {
                preview = service.CreatePreview(directoryPath, offset);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine("Invalid directory path: " + ex.Message);
                return 2;
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine("Could not read the directory: " + ex.Message);
                return 1;
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.Error.WriteLine("Access to the directory was denied: " + ex.Message);
                return 1;
            }

            if (preview.Count == 0)
            {
                Console.WriteLine("No .jpg or .jpeg files found in the selected directory.");
                return 0;
            }

            PrintItems(preview);
            var readyCount = CountStatus(preview, DirectoryRenameStatus.Ready);
            if (readyCount == 0)
            {
                PrintSummary(preview);
                return CountStatus(preview, DirectoryRenameStatus.Failed) == 0 ? 0 : 1;
            }

            Console.Write("Rename {0} file(s)? [y/N]: ", readyCount);
            var confirmation = Console.ReadLine();
            if (!string.Equals(confirmation, "y", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("No files were changed.");
                return 0;
            }

            using (var cancellation = new CancellationTokenSource())
            {
                ConsoleCancelEventHandler cancelHandler = (sender, eventArgs) =>
                {
                    eventArgs.Cancel = true;
                    cancellation.Cancel();
                };

                Console.CancelKeyPress += cancelHandler;
                try
                {
                    service.ApplyPreview(preview, cancellation.Token);
                }
                finally
                {
                    Console.CancelKeyPress -= cancelHandler;
                }
            }

            PrintItems(preview);
            PrintSummary(preview);
            if (CountStatus(preview, DirectoryRenameStatus.Failed) > 0)
            {
                return 1;
            }

            return CountStatus(preview, DirectoryRenameStatus.Cancelled) > 0 ? 2 : 0;
        }

        private static bool TryParseArguments(string[] args, out string directoryPath, out int offset)
        {
            directoryPath = null;
            offset = 0;

            for (var index = 0; index < args.Length; index++)
            {
                if (string.Equals(args[index], "--offset", StringComparison.Ordinal))
                {
                    if (index + 1 >= args.Length
                        || !int.TryParse(args[index + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out offset))
                    {
                        return false;
                    }

                    index++;
                }
                else if (args[index].StartsWith("--", StringComparison.Ordinal))
                {
                    return false;
                }
                else if (directoryPath == null)
                {
                    directoryPath = args[index];
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        private static void PrintItems(IList<DirectoryRenameItem> items)
        {
            foreach (var item in items)
            {
                switch (item.Status)
                {
                    case DirectoryRenameStatus.Ready:
                        Console.WriteLine("[PREVIEW] {0} -> {1}", item.SourcePath, item.DestinationPath);
                        break;
                    case DirectoryRenameStatus.Renamed:
                        Console.WriteLine("[RENAMED] {0} -> {1}", item.SourcePath, item.DestinationPath);
                        break;
                    case DirectoryRenameStatus.Unchanged:
                        Console.WriteLine("[UNCHANGED] {0}: {1}", item.SourcePath, item.Message);
                        break;
                    case DirectoryRenameStatus.Skipped:
                        Console.WriteLine("[SKIPPED] {0}: {1}", item.SourcePath, item.Message);
                        break;
                    case DirectoryRenameStatus.Failed:
                        Console.WriteLine("[FAILED] {0}: {1}", item.SourcePath, item.Message);
                        break;
                    case DirectoryRenameStatus.Cancelled:
                        Console.WriteLine("[CANCELLED] {0}: {1}", item.SourcePath, item.Message);
                        break;
                }
            }
        }

        private static int CountStatus(IList<DirectoryRenameItem> items, DirectoryRenameStatus status)
        {
            var count = 0;
            foreach (var item in items)
            {
                if (item.Status == status)
                {
                    count++;
                }
            }

            return count;
        }

        private static void PrintSummary(IList<DirectoryRenameItem> items)
        {
            Console.WriteLine(
                "Renamed: {0}; skipped: {1}; unchanged: {2}; failed: {3}; cancelled: {4}.",
                CountStatus(items, DirectoryRenameStatus.Renamed),
                CountStatus(items, DirectoryRenameStatus.Skipped),
                CountStatus(items, DirectoryRenameStatus.Unchanged),
                CountStatus(items, DirectoryRenameStatus.Failed),
                CountStatus(items, DirectoryRenameStatus.Cancelled));
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Usage: PhotoRename.ConsoleApp [<directory>] [--offset <hours>]");
            Console.WriteLine("If directory is omitted, the application prompts for it.");
        }
    }
}
