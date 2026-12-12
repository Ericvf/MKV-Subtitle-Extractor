using Microsoft.Win32;
using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Fex.Matroska.Cli
{
    class Program
    {
        private const string RegistryPath = @"Software\Classes\SystemFileAssociations\.mkv\shell\ExtractSubtitles";

        static async Task<int> Main(string[] args)
        {
            var filenameOption = new Option<string>("--filename", "-f")
            {
                Description = "The full path to the Matroska file",
                Required = true
            };

            var trackOption = new Option<string>("--trackNo", "-t")
            {
                Description = "The track number to extract (default: All)",
                DefaultValueFactory = _ => "All"
            };

            var rootCommand = new RootCommand("Extract subtitles from Matroska (.mkv) files")
            {
                filenameOption,
                trackOption
            };

            rootCommand.SetAction(parseResult =>
            {
                ExtractSubtitles(parseResult.GetValue(filenameOption)!, parseResult.GetValue(trackOption) ?? "All");
                return 0;
            });

            if (args.Length == 0)
            {
                await rootCommand.Parse(["--help"]).InvokeAsync();

                if (IsContextMenuInstalled())
                {
                    UninstallContextMenu();
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Context menu successfully removed.");
                    Console.ReadLine();
                }
                else
                {
                    InstallContextMenu();
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("Context menu successfully installed.");
                    Console.ReadLine();
                }

                return 0;
            }

            if (args.Length == 1 && !args[0].StartsWith("-", StringComparison.Ordinal))
            {
                args = ["--filename", args[0]];
            }

            return await rootCommand.Parse(args).InvokeAsync();
        }

        private static void ExtractSubtitles(string fullName, string trackNo)
        {
            fullName = PathHelper.GetLongPath(fullName);

            Console.WriteLine("Using file: {0}", fullName);
            Console.WriteLine("Exporting subtitle track(s): {0}", trackNo);

            string filePath = new FileInfo(fullName).Directory.FullName;
            string fileName = Path.GetFileName(fullName);

            Matroska mkv = new Matroska();
            var tracks = mkv.GetMatroskaSubtitleTracks(fullName).ToArray();

            Console.WriteLine("Tracks found in file: {0}", tracks.Length);

            if (trackNo.Equals("All"))
            {
                var lang = new string[] { "nl", "nl-nl", "en", "en-us", "dut", "eng" };
                var orderedTracks = tracks
                    .Where(t => lang.Contains(t.Language, StringComparer.CurrentCultureIgnoreCase))
                    .Where(t => t.CodecId.Equals("S_TEXT/UTF8", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(t => t.TrackNumber)
                    .ToArray();

                var extractions = new (Subtitle Subtitle, bool IsValid)[orderedTracks.Length];

                foreach (var track in orderedTracks)
                {
                    PrintExtractionInfo(track);
                }

                Parallel.For(0, orderedTracks.Length, index =>
                {
                    extractions[index] = ExtractSubtitle(fullName, mkv, orderedTracks[index]);
                });

                for (int index = 0; index < orderedTracks.Length; index++)
                {
                    SaveSubtitleAndReport(filePath, fileName, tracks, orderedTracks[index], extractions[index].Subtitle, extractions[index].IsValid);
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
                    ExtractSubtitleAndSave(fullName, filePath, fileName, mkv, tracks, track);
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
                        ExtractSubtitleAndSave(fullName, filePath, fileName, mkv, tracks, track);
                    }
                }
            }
        }

        private static void ExtractSubtitleAndSave(string fullName, string filePath, string fileName, Matroska mkv, MatroskaSubtitleInfo[] tracks, MatroskaSubtitleInfo track)
        {
            PrintExtractionInfo(track);
            var extraction = ExtractSubtitle(fullName, mkv, track);
            SaveSubtitleAndReport(filePath, fileName, tracks, track, extraction.Subtitle, extraction.IsValid);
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

        private static void SaveSubtitleAndReport(string filePath, string fileName, MatroskaSubtitleInfo[] tracks, MatroskaSubtitleInfo track, Subtitle subtitle, bool isSubtitleValid)
        {
            if (isSubtitleValid)
            {
                var hasDuplicateLanguage = tracks.Count(candidate => candidate.Language.Equals(track.Language, StringComparison.OrdinalIgnoreCase)) > 1;
                var trackSuffix = hasDuplicateLanguage ? ".track" + track.TrackNumber : string.Empty;
                var subtitleFileName = Path.Combine(filePath, fileName + "." + track.Language + trackSuffix + ".srt");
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

    public class PathHelper
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetLongPathName(string shortPath,StringBuilder longPath,uint bufferLength);

        public static string GetLongPath(string path)
        {
            var buffer = new StringBuilder(32768);

            uint result = GetLongPathName(path, buffer, (uint)buffer.Capacity);

            if (result == 0)
                throw new System.ComponentModel.Win32Exception(
                    Marshal.GetLastWin32Error());

            return buffer.ToString();
        }
    }
}
