using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace OreNoYomeKoreanPatcher
{
    /// <summary>Runs a bundled command line tool (exiso, iso2god, xextool) and collects its output.</summary>
    internal static class ExternalToolRunner
    {
        public static string Run(string fileName, string arguments, string workingDirectory, string displayName)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = fileName;
            startInfo.Arguments = arguments;
            startInfo.WorkingDirectory = workingDirectory;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            StringBuilder output = new StringBuilder();
            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                process.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) { lock (output) { output.AppendLine(e.Data); } } };
                process.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) { lock (output) { output.AppendLine(e.Data); } } };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    string message = output.ToString().Trim();
                    if (message.Length > 600)
                    {
                        message = message.Substring(message.Length - 600);
                    }

                    if (message.Length == 0)
                    {
                        message = "exit code " + process.ExitCode;
                    }

                    throw new InvalidOperationException(displayName + " 실행 실패: " + message);
                }
            }

            return output.ToString();
        }

        /// <summary>
        /// Runs a tool from Assets\Tools. The version / hash is not checked before
        /// running (the user may swap a tool); when it fails, a note is added if the
        /// tool differs from the shipped one.
        /// </summary>
        public static void RunBundled(PatchAssets assets, string toolName, string arguments, string workingDirectory)
        {
            try
            {
                Run(Path.Combine(assets.Root, "Tools", toolName), arguments, workingDirectory, toolName);
            }
            catch (InvalidOperationException ex)
            {
                string note = assets.ToolNote(toolName);
                if (note == null)
                {
                    throw;
                }

                throw new InvalidOperationException(ex.Message + Environment.NewLine + note, ex);
            }
        }

        public static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }
}
