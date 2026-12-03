using System;
using System.Globalization;
using System.IO;
using PhotoRename.ConsoleApp;
using Xunit;

namespace PhotoRename.Test
{
    public class ConsoleProgramTests
    {
        [Fact]
        public void MainValidatesArgumentsAndRequiresConfirmationBeforeRenaming()
        {
            var directoryPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directoryPath);

            try
            {
                string output;
                var invalidArgumentsExitCode = RunProgram(new[] { directoryPath, "--offset", "invalid" }, string.Empty, out output);
                Assert.Equal(2, invalidArgumentsExitCode);
                Assert.Contains("Usage:", output);

                var sourcePath = TestImageFixture.CopyTo(directoryPath, "original.jpg");
                var destinationPath = Path.Combine(directoryPath, "20181227_175708.jpg");

                var declinedExitCode = RunProgram(new[] { directoryPath }, "n" + Environment.NewLine, out output);
                Assert.Equal(0, declinedExitCode);
                Assert.Contains("No files were changed.", output);
                Assert.True(File.Exists(sourcePath));
                Assert.False(File.Exists(destinationPath));

                var confirmedExitCode = RunProgram(
                    new[] { directoryPath, "--offset", "1" },
                    "y" + Environment.NewLine,
                    out output);
                Assert.Equal(0, confirmedExitCode);
                Assert.False(File.Exists(sourcePath));
                Assert.True(File.Exists(destinationPath));
            }
            finally
            {
                if (Directory.Exists(directoryPath))
                {
                    Directory.Delete(directoryPath, true);
                }
            }
        }

        private static int RunProgram(string[] args, string input, out string output)
        {
            var originalInput = Console.In;
            var originalOutput = Console.Out;
            using (var inputReader = new StringReader(input))
            using (var outputWriter = new StringWriter(CultureInfo.InvariantCulture))
            {
                try
                {
                    Console.SetIn(inputReader);
                    Console.SetOut(outputWriter);
                    var exitCode = Program.Main(args);
                    output = outputWriter.ToString();
                    return exitCode;
                }
                finally
                {
                    Console.SetIn(originalInput);
                    Console.SetOut(originalOutput);
                }
            }
        }
    }
}
