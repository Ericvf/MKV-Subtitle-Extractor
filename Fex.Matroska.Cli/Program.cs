using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;

namespace Fex.Matroska.Cli
{
    class Program
    {
        private const string RegistryPath = @"Software\Classes\SystemFileAssociations\.mkv\shell\ExtractSubtitles";

        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: Fex.Matroska.Cli --filename <filename> [--trackNo <trackNo>]");
                Console.WriteLine("       Fex.Matroska.Cli -f <filename> [-t <trackNo>]");
                Console.WriteLine();
                Console.WriteLine("Options:");
                Console.WriteLine("  --filename, -f   The full path to the Matroska file");
                Console.WriteLine("  --trackNo, -t    The track number to extract (default: All)");

                if (IsContextMenuInstalled())
                {
                    UninstallContextMenu();
                    Console.WriteLine();
                    Console.WriteLine("Context menu successfully removed.");
                    Console.ReadLine();
                }
                else
                {
                    InstallContextMenu();
                    Console.WriteLine();
                    Console.WriteLine("Context menu successfully installed.");
                    Console.ReadLine();
                }

                return;
            }
            else if (args.Length == 1)
            {
                args = ["--filename", args[0]];
            }

            var arguments = new Arguments(args);
            string fullName = arguments["filename"] ?? arguments["f"];
            string trackNo = arguments["trackNo"] ?? arguments["t"] ?? "All";

            Console.WriteLine("Using file: {0}", fullName);
            Console.WriteLine("Exporting subtitle track(s): {0}", trackNo);

            string filePath = new FileInfo(fullName).Directory.FullName;
            string fileName = Path.GetFileName(fullName);

            Matroska mkv = new Matroska();
            var tracks = mkv.GetMatroskaSubtitleTracks(fullName);

            Console.WriteLine("Tracks found in file: {0}", tracks.Count());

            if (trackNo.Equals("All"))
            {
                var orderedTracks = tracks.OrderBy(t => t.TrackNumber).ToArray();
                var extractions = new (Subtitle Subtitle, bool IsValid)[orderedTracks.Length];

                foreach (var track in orderedTracks)
                {
                    PrintExtractionInfo(track);
                }

                System.Threading.Tasks.Parallel.For(0, orderedTracks.Length, index =>
                {
                    extractions[index] = ExtractSubtitle(fullName, mkv, orderedTracks[index]);
                });

                for (int index = 0; index < orderedTracks.Length; index++)
                {
                    SaveSubtitleAndReport(filePath, fileName, orderedTracks[index], extractions[index].Subtitle, extractions[index].IsValid);
                }
            }
            else if (!int.TryParse(trackNo, out int trackNoInt1) || trackNoInt1 < 1)
            {
                var track = tracks.SingleOrDefault(t => t.Language.Equals(trackNo, StringComparison.OrdinalIgnoreCase));
                if (track == null)
                {
                    Console.WriteLine("Track {0} not found", trackNo);
                }
                else
                {
                    ExtractSubtitleAndSave(fullName, filePath, fileName, mkv, track);
                }
            }
            else
            {
                int trackNoInt;
                var parsedInt = int.TryParse(trackNo, out trackNoInt);

                if (!parsedInt)
                {
                    Console.WriteLine("Invalid track number: {0}", trackNo);
                }
                else
                {
                    var track = tracks.SingleOrDefault(t => t.TrackNumber.Equals(int.Parse(trackNo)));
                    if (track == null)
                    {
                        Console.WriteLine("Track {0} not found", trackNo);
                    }
                    else
                    {
                        ExtractSubtitleAndSave(fullName, filePath, fileName, mkv, track);
                    }
                }
            }
        }

        private static void ExtractSubtitleAndSave(string fullName, string filePath, string fileName, Matroska mkv, MatroskaSubtitleInfo track)
        {
            PrintExtractionInfo(track);
            var extraction = ExtractSubtitle(fullName, mkv, track);
            SaveSubtitleAndReport(filePath, fileName, track, extraction.Subtitle, extraction.IsValid);
        }

        private static void PrintExtractionInfo(MatroskaSubtitleInfo track)
        {
            Console.WriteLine("Extracting subtitle track: {0}", track.TrackNumber);
            Console.WriteLine(" - Language: {0}", track.Language);
            Console.WriteLine(" - Name: {0}", track.Name);
        }

        private static (Subtitle Subtitle, bool IsValid) ExtractSubtitle(string fullName, Matroska mkv, MatroskaSubtitleInfo track)
        {
            var subtitle = mkv.GetMatroskaSubtitle(fullName, track.TrackNumber, out bool isValid);
            return (subtitle, isValid);
        }

        private static void SaveSubtitleAndReport(string filePath, string fileName, MatroskaSubtitleInfo track, Subtitle subtitle, bool isSubtitleValid)
        {
            if (isSubtitleValid)
            {
                var subtitleFileName = Path.Combine(filePath, fileName + "." + track.Language.ToString() + ".srt");
                var srtText = subtitle.ToSrtFormat();

                File.WriteAllText(subtitleFileName, srtText);

                Console.WriteLine("Finished extracting, written to file:");
                Console.WriteLine(subtitleFileName);
            }
            else
            {
                Console.WriteLine("Failed extracting");
            }

            Console.WriteLine();
        }

        private static void InstallContextMenu()
        {
            string? exePath = Environment.ProcessPath;

            if (string.IsNullOrEmpty(exePath))
                throw new InvalidOperationException("Cannot determine executable path.");

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
            {
                key.SetValue("", "Extract subtitles");
                key.SetValue("Icon", exePath);

                using (RegistryKey command = key.CreateSubKey("command"))
                {
                    command.SetValue(
                        "",
                        $"\"{exePath}\" --filename \"%1\"");
                }
            }
        }

        private static void UninstallContextMenu()
        {
            Registry.CurrentUser.DeleteSubKeyTree(
                RegistryPath,
                throwOnMissingSubKey: false);
        }

        private static bool IsContextMenuInstalled()
        {
            string? exePath = Environment.ProcessPath;

            if (string.IsNullOrEmpty(exePath))
                return false;

            using RegistryKey? key =
                Registry.CurrentUser.OpenSubKey(RegistryPath + @"\command");

            if (key == null)
                return false;

            string? command = key.GetValue("") as string;

            if (string.IsNullOrEmpty(command))
                return false;

            string expectedCommand = $"\"{exePath}\" --filename \"%1\"";

            return string.Equals(
                command,
                expectedCommand,
                StringComparison.OrdinalIgnoreCase);
        }

    }
}
