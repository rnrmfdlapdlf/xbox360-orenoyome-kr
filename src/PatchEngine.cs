using System;
using System.Collections.Generic;
using System.IO;

namespace OreNoYomeKoreanPatcher
{
    /// <summary>
    /// The whole patch: game (ISO / XEX folder / GOD -> work folder -> default.xex,
    /// scripts, tables, images -> ISO / GOD / XEX) and DLC folder.
    /// The original files are never modified; outputs are created next to them.
    /// </summary>
    internal static class PatchEngine
    {
        private const long GiB = 1024L * 1024 * 1024;
        private const long MinimumIsoBytes = 100L * 1024 * 1024;

        public static List<string> Run(PatchOptions options, PatchLog log)
        {
            List<string> outputs = new List<string>();
            log.Stage(1, "패치 데이터 확인 중...");
            PatchAssets assets = PatchAssets.Load();
            log.Info("패치 버전 v" + assets.Version);

            if (options.Source != null)
            {
                if (!options.HasOutput)
                {
                    throw new InvalidOperationException("출력 형식(ISO / GOD / XEX)을 하나 이상 선택해 주세요.");
                }

                // 도구는 파일이 있는지만 확인한다. 버전·해시는 실패했을 때만 비교한다.
                assets.RequireTool("exiso.exe");
                assets.RequireTool("xextool.exe");
                if (options.OutputGod)
                {
                    assets.RequireTool("iso2god.exe");
                }

                TextEncoder encoder = new TextEncoder(assets.CharmapPath);
                outputs.AddRange(PatchGame(options, assets, encoder, log));
            }

            if (!String.IsNullOrEmpty(options.DlcFolder))
            {
                log.Stage(96, "DLC 패치 중...");
                outputs.Add(DlcPatcher.Apply(options.DlcFolder, assets, new TextEncoder(assets.CharmapPath), log));
            }

            log.Stage(100, "완료");
            foreach (string path in outputs)
            {
                log.Info("결과: " + path);
            }

            return outputs;
        }

        private static List<string> PatchGame(PatchOptions options, PatchAssets assets, TextEncoder encoder, PatchLog log)
        {
            GameSource source = options.Source;
            log.Stage(3, "원본 게임 확인 중...");
            if (!source.Exists())
            {
                throw new FileNotFoundException("선택한 원본 게임이 없습니다.", source.Path);
            }

            if (source.Kind == GameSourceKind.Iso && new FileInfo(source.Path).Length < MinimumIsoBytes)
            {
                throw new InvalidDataException("ISO 파일이 너무 작습니다. 원본 게임 ISO인지 확인해 주세요.");
            }

            string outputDirectory = source.OutputDirectory;
            string baseName = source.BaseName;
            string debug = options.DeveloperMode ? "_debug" : "";
            CheckFreeSpace(source, options, outputDirectory);
            if (options.DeveloperMode)
            {
                log.Info("개발자 모드: 결과 이름에 _debug가 붙습니다.");
            }

            string workName = baseName + "_patcher_work";
            string workRoot = PathUtil.AvailableDirectory(Path.Combine(outputDirectory, workName));
            string extractRoot = Path.Combine(workRoot, "xiso_root");

            // ISO는 선택했을 때만 원본 옆에 남긴다. XEX 폴더로 GOD만 만들 때는 작업 폴더 안에 임시로 만들고 함께 지운다.
            string isoPath = options.OutputIso
                ? PathUtil.AvailableFile(Path.Combine(outputDirectory, baseName + "_repacked" + debug + ".iso"))
                : Path.Combine(workRoot, baseName + "_repacked.iso");
            string godDirectory = options.OutputGod
                ? PathUtil.AvailableDirectory(Path.Combine(outputDirectory, baseName + "_GOD" + debug))
                : null;
            string xexDirectory = options.OutputXex
                ? PathUtil.AvailableDirectory(Path.Combine(outputDirectory, baseName + "_XEX" + debug))
                : null;

            List<string> outputs = new List<string>();
            try
            {
                Directory.CreateDirectory(extractRoot);
                string godImage = Path.Combine(workRoot, "god_image.iso");
                string originalImage = source.Kind == GameSourceKind.God ? Path.Combine(workRoot, "source_from_god.iso") : source.Path;
                string gameRoot = PrepareGame(source, assets, workRoot, extractRoot, originalImage, options.OutputGod, log);
                string union = Path.Combine(gameRoot, "rom_root", "UNION");
                string tables = Path.Combine(gameRoot, "rom_root", "Table");

                log.Stage(30, "default.xex 패치 중...");
                XexPatcher.Apply(Path.Combine(gameRoot, "default.xex"), workRoot, assets, options.IntroSkip, log);

                log.Stage(40, "스크립트 패치 중...");
                ScriptPatcher.Apply(union, assets, encoder, options.DeveloperMode, log);

                log.Stage(55, "미니게임/퀴즈 테이블 패치 중...");
                TablePatcher.Apply(tables, assets, encoder, log);

                log.Stage(62, "이미지 패치 중...");
                ImagePatcher.Apply(union, assets, log);

                // GOD는 원본 이미지에서 앞쪽 채움 데이터를 빼고 바뀐 파일만 덮어써서 만든다(XdvdfsImage 참고).
                // XEX 폴더에는 원본 이미지가 없으므로 exiso로 만든 이미지를 쓴다.
                bool godFromOriginal = source.Kind != GameSourceKind.XexFolder;
                if (options.OutputIso || (options.OutputGod && !godFromOriginal))
                {
                    log.Stage(70, "ISO 생성 중... (몇 분 걸릴 수 있습니다)");
                    ExternalToolRunner.RunBundled(assets, "exiso.exe",
                        "-c " + ExternalToolRunner.Quote(gameRoot) + " " + ExternalToolRunner.Quote(isoPath), workRoot);
                    FileInfo info = new FileInfo(isoPath);
                    if (!info.Exists || info.Length < MinimumIsoBytes)
                    {
                        throw new InvalidOperationException("ISO 생성에 실패했습니다.");
                    }

                    if (options.OutputIso)
                    {
                        outputs.Add(isoPath);
                    }
                }

                if (options.OutputGod)
                {
                    if (godFromOriginal)
                    {
                        log.Stage(78, "GOD용 이미지 준비 중... (몇 분 걸릴 수 있습니다)");
                        long removed = XdvdfsImage.CopyWithoutPadding(originalImage, godImage);
                        log.Info(String.Format("앞쪽 채움 데이터 {0:N0}MB를 뺐습니다.", removed / 1000000));
                        if (source.Kind == GameSourceKind.God)
                        {
                            File.Delete(originalImage);   // GOD에서 복원한 임시 이미지
                        }

                        int changed = XdvdfsImage.ApplyFolder(godImage, gameRoot);
                        log.Info(String.Format("원본 이미지에 바뀐 파일 {0}개를 덮어썼습니다.", changed));
                    }

                    log.Stage(84, "GOD 생성 중... (몇 분 걸릴 수 있습니다)");
                    string gameTitle = XexTitle.Read(Path.Combine(gameRoot, "default.xex"));
                    log.Info("게임 이름: " + gameTitle);
                    Directory.CreateDirectory(godDirectory);
                    ExternalToolRunner.RunBundled(assets, "iso2god.exe",
                        "--game-title " + ExternalToolRunner.Quote(gameTitle) + " "
                        + ExternalToolRunner.Quote(godFromOriginal ? godImage : isoPath) + " " + ExternalToolRunner.Quote(godDirectory), workRoot);
                    if (Directory.GetFiles(godDirectory, "*", SearchOption.AllDirectories).Length == 0)
                    {
                        throw new InvalidOperationException("GOD 변환 결과가 비어 있습니다.");
                    }

                    outputs.Add(godDirectory);
                }

                if (options.OutputXex)
                {
                    // ISO/GOD를 다 만든 뒤 패치된 폴더를 그대로 결과 폴더로 옮긴다(같은 드라이브라 복사 없이 옮겨진다).
                    log.Stage(94, "XEX 폴더 저장 중...");
                    Directory.Move(gameRoot, xexDirectory);
                    outputs.Add(xexDirectory);
                }

                if (!options.KeepWork)
                {
                    log.Stage(95, "임시 작업 폴더 정리 중...");
                    PathUtil.DeleteWorkDirectory(workRoot, outputDirectory, workName);
                }

                return outputs;
            }
            catch
            {
                // 이번 실행에서 만든 작업 폴더와 덜 만들어진 결과물만 지우고, 원래 오류를 그대로 알린다.
                log.Stage(0, "오류가 발생해 임시 파일을 정리하는 중...");
                if (!options.KeepWork)
                {
                    TryCleanUp(delegate { PathUtil.DeleteWorkDirectory(workRoot, outputDirectory, workName); });
                }

                TryCleanUp(delegate
                {
                    if (options.OutputIso && File.Exists(isoPath))
                    {
                        File.Delete(isoPath);
                    }
                });
                TryCleanUp(delegate { PathUtil.DeleteOutputDirectory(godDirectory); });
                TryCleanUp(delegate { PathUtil.DeleteOutputDirectory(xexDirectory); });
                throw;
            }
        }

        /// <summary>
        /// Puts the original game into the work folder (the original is only read) and returns the folder with default.xex.
        /// A GOD is first restored to <paramref name="originalImage"/>; it is kept when a GOD will be made from it.
        /// </summary>
        private static string PrepareGame(GameSource source, PatchAssets assets, string workRoot, string extractRoot, string originalImage, bool keepImage, PatchLog log)
        {
            switch (source.Kind)
            {
                case GameSourceKind.XexFolder:
                    log.Stage(5, "원본 XEX 폴더 복사 중... (몇 분 걸릴 수 있습니다)");
                    PathUtil.CopyDirectory(source.Path, extractRoot);
                    break;

                case GameSourceKind.God:
                    log.Stage(5, "원본 GOD를 ISO로 복원 중... (몇 분 걸릴 수 있습니다)");
                    GodImageReader.WriteIso(source.GodDataDirectory, originalImage, delegate(int done, int total)
                    {
                        log.Stage(5 + 10 * done / total, String.Format("GOD 데이터 읽는 중... ({0}/{1})", done, total));
                    });
                    ExtractIso(assets, originalImage, workRoot, extractRoot, log);
                    if (!keepImage)
                    {
                        File.Delete(originalImage);
                    }

                    break;

                default:
                    ExtractIso(assets, source.Path, workRoot, extractRoot, log);
                    break;
            }

            return FindGameRoot(extractRoot);
        }

        private static void ExtractIso(PatchAssets assets, string isoPath, string workRoot, string extractRoot, PatchLog log)
        {
            log.Stage(16, "원본 ISO 해제 중... (몇 분 걸릴 수 있습니다)");
            ExternalToolRunner.RunBundled(assets, "exiso.exe",
                "-x -d " + ExternalToolRunner.Quote(extractRoot) + " " + ExternalToolRunner.Quote(isoPath), workRoot);
        }

        /// <summary>exiso puts the files either directly in the folder or in a sub folder named after the ISO.</summary>
        private static string FindGameRoot(string extractRoot)
        {
            if (File.Exists(Path.Combine(extractRoot, "default.xex")))
            {
                return extractRoot;
            }

            foreach (string dir in Directory.GetDirectories(extractRoot))
            {
                if (File.Exists(Path.Combine(dir, "default.xex")))
                {
                    return dir;
                }
            }

            throw new InvalidDataException("원본 게임에서 default.xex를 찾지 못했습니다. 이 게임의 원본인지 확인해 주세요.");
        }

        /// <summary>Work folder (~3GB) + temporary images + each output (~2GB, rounded up) must fit on the output drive.</summary>
        private static void CheckFreeSpace(GameSource source, PatchOptions options, string directory)
        {
            string root = Path.GetPathRoot(Path.GetFullPath(directory));
            if (String.IsNullOrEmpty(root) || root.StartsWith(@"\\"))
            {
                return;   // network path: cannot check
            }

            long needed = 3 * GiB;
            if (options.OutputIso || (options.OutputGod && source.Kind == GameSourceKind.XexFolder))
            {
                needed += 2 * GiB;
            }

            if (options.OutputGod)
            {
                needed += 3 * GiB;
                if (source.Kind != GameSourceKind.XexFolder)
                {
                    needed += 3 * GiB;   // GOD용 임시 이미지
                }
            }

            if (source.Kind == GameSourceKind.God)
            {
                foreach (string part in GodImageReader.FindDataFiles(source.GodDataDirectory))
                {
                    needed += new FileInfo(part).Length;
                }
            }

            DriveInfo drive = new DriveInfo(root);
            if (drive.AvailableFreeSpace < needed)
            {
                throw new IOException(String.Format(
                    "결과를 저장할 드라이브({0})의 여유 공간이 부족합니다. 최소 {1:N0}GB가 필요합니다.",
                    root, (needed + GiB - 1) / GiB));
            }
        }

        private static void TryCleanUp(Action cleanUp)
        {
            try
            {
                cleanUp();
            }
            catch (Exception)
            {
                // 정리 중 오류는 원래 오류를 가리지 않도록 삼킨다.
            }
        }
    }
}
