using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace OreNoYomeKoreanPatcher
{
    /// <summary>
    /// The Assets folder next to the exe (built by tools/export_patcher_assets.py).
    /// It contains only translations, redrawn images and changed bytes; original
    /// game data is referenced by SHA1 prefixes only.
    /// </summary>
    internal sealed class PatchAssets
    {
        private Dictionary<string, string> toolHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string Root { get; private set; }
        public string Version { get; private set; }

        /// <summary>File offset of the XEX data area (same before and after xextool).</summary>
        public int XexDataOffset { get; private set; }

        /// <summary>SHA1 prefix of the data area of the original / patched (no intro skip) decrypted default.xex.</summary>
        public string XexDataHash { get; private set; }
        public string XexPatchedDataHash { get; private set; }

        public string ExisoPath { get { return ToolPath("exiso.exe"); } }
        public string Iso2GodPath { get { return ToolPath("iso2god.exe"); } }
        public string XexToolPath { get { return ToolPath("xextool.exe"); } }
        public string TitleFontPath { get { return Path.Combine(Root, "Fonts", "title_Medium.ttf"); } }
        public string CharmapPath { get { return Path.Combine(Root, "Text", "charmap.tsv"); } }
        public string ScriptPath { get { return Path.Combine(Root, "Text", "script_ko.jsonl"); } }
        public string TablePath { get { return Path.Combine(Root, "Text", "table_ko.jsonl"); } }
        public string DlcPath { get { return Path.Combine(Root, "Text", "dlc_ko.jsonl"); } }
        public string XexPatchPath { get { return Path.Combine(Root, "Exe", "xex_patch.bin"); } }
        public string IntroSkipPath { get { return Path.Combine(Root, "Exe", "intro_skip.jsonl"); } }
        public string ImagesDir { get { return Path.Combine(Root, "Images"); } }
        public string ImageListPath { get { return Path.Combine(ImagesDir, "images.jsonl"); } }

        public static PatchAssets Load()
        {
            string root = FindRoot();
            string manifestPath = Path.Combine(root, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                throw new FileNotFoundException("Assets 폴더를 찾을 수 없습니다. 프로그램 폴더의 Assets 폴더를 확인해 주세요.", manifestPath);
            }

            Dictionary<string, object> m = new JavaScriptSerializer()
                .Deserialize<Dictionary<string, object>>(File.ReadAllText(manifestPath, Encoding.UTF8));

            PatchAssets a = new PatchAssets();
            a.Root = root;
            a.Version = JsonLines.Str(m, "version");
            a.XexDataOffset = m.ContainsKey("xex_data_offset") ? JsonLines.Int(m, "xex_data_offset") : 0;
            a.XexDataHash = JsonLines.Str(m, "xex_data_h");
            a.XexPatchedDataHash = JsonLines.Str(m, "xex_patched_data_h");
            object tools;
            if (m.TryGetValue("tools", out tools) && tools is Dictionary<string, object>)
            {
                foreach (KeyValuePair<string, object> pair in (Dictionary<string, object>)tools)
                {
                    a.toolHashes[pair.Key] = Convert.ToString(pair.Value);
                }
            }

            if (a.XexDataOffset <= 0 || String.IsNullOrEmpty(a.XexDataHash))
            {
                throw new InvalidDataException("manifest.json 형식이 잘못되었습니다.");
            }

            string[] required =
            {
                a.CharmapPath, a.ScriptPath, a.TablePath, a.DlcPath,
                a.XexPatchPath, a.IntroSkipPath, a.ImageListPath,
            };
            foreach (string path in required)
            {
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException("패치 데이터가 없습니다: " + path.Substring(root.Length + 1), path);
                }
            }

            return a;
        }

        /// <summary>Only checks that the tool file exists (its version / hash is not checked before running).</summary>
        public void RequireTool(string fileName)
        {
            string path = ToolPath(fileName);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException(fileName + "을(를) 찾을 수 없습니다. 프로그램 폴더의 Assets\\Tools 폴더를 확인해 주세요.", path);
            }
        }

        /// <summary>After a tool failed: a note if the tool differs from the shipped one, otherwise null.</summary>
        public string ToolNote(string fileName)
        {
            string expected;
            string path = ToolPath(fileName);
            if (!toolHashes.TryGetValue(fileName, out expected) || !File.Exists(path))
            {
                return null;
            }

            try
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream stream = File.OpenRead(path))
                {
                    string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                    return String.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)
                        ? null
                        : "참고: Assets\\Tools\\" + fileName + "가 배포본과 다릅니다.";
                }
            }
            catch (IOException)
            {
                return null;
            }
        }

        /// <summary>The Assets folder next to the exe, or the nearest parent that has one (running from the project folder).</summary>
        public static string FindRoot()
        {
            DirectoryInfo dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "Assets");
                if (File.Exists(Path.Combine(candidate, "manifest.json")))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
        }

        private string ToolPath(string fileName)
        {
            return Path.Combine(Root, "Tools", fileName);
        }
    }
}
