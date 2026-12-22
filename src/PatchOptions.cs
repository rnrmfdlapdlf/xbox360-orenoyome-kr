namespace OreNoYomeKoreanPatcher
{
    /// <summary>What to patch and how (set by the window or the command line test mode).</summary>
    internal sealed class PatchOptions
    {
        /// <summary>Original game: ISO file, XEX folder or GOD (null when only DLC is patched).</summary>
        public GameSource Source;

        /// <summary>Folder with the DLC packages (optional).</summary>
        public string DlcFolder;

        // 치트
        public bool IntroSkip;
        public bool DeveloperMode;

        // 출력 형식 (여러 개 선택 가능)
        public bool OutputIso = true;
        public bool OutputGod;
        public bool OutputXex;

        /// <summary>Keep the extracted work folder (test mode only).</summary>
        public bool KeepWork;

        public bool HasOutput
        {
            get { return OutputIso || OutputGod || OutputXex; }
        }
    }
}
