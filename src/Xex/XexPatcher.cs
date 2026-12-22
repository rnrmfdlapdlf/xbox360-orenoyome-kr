using System;
using System.IO;

namespace OreNoYomeKoreanPatcher
{
    /// <summary>
    /// default.xex: xextool decrypts it (the "basic" compression is kept, so the
    /// data area keeps the same file offsets), the font / system text changes
    /// (Exe/xex_patch.bin) and optionally the intro skip are applied, and the
    /// decrypted file is saved as it is, like the imas patcher (which runs on the
    /// console). It is not encrypted again: re-encrypting with xextool kept the
    /// old RSA signature value and was not verified on the console.
    ///
    /// xextool rewrites the header area, so the original is identified by the
    /// hash of the data area only (everything from the data offset on).
    /// </summary>
    internal static class XexPatcher
    {
        private const uint FileFormatInfoKey = 0x3FF;

        public static void Apply(string xexPath, string workRoot, PatchAssets assets, bool introSkip, PatchLog log)
        {
            string xexWork = Path.Combine(workRoot, "xex_patch");
            Directory.CreateDirectory(xexWork);
            string decryptedPath = Path.Combine(xexWork, "default_decrypted.xex");

            ExternalToolRunner.RunBundled(assets, "xextool.exe", "-e u -o " + ExternalToolRunner.Quote(decryptedPath) + " " + ExternalToolRunner.Quote(xexPath), xexWork);
            if (!File.Exists(decryptedPath))
            {
                throw new FileNotFoundException("xextool이 default.xex를 풀지 못했습니다.", decryptedPath);
            }

            byte[] xex = File.ReadAllBytes(decryptedPath);
            CheckFormat(xex, assets);

            byte[] patch = ReadPatch(assets.XexPatchPath);
            string dataHash = Hash.Short(xex, assets.XexDataOffset, xex.Length - assets.XexDataOffset);
            if (dataHash != assets.XexDataHash)
            {
                // 인트로 스킵을 넣은 결과도 알아보도록, 해시가 아니라 바꿀 바이트가 이미 들어 있는지로 판단한다.
                if (dataHash == assets.XexPatchedDataHash || RunsPresent(xex, patch, assets.XexDataOffset))
                {
                    throw new InvalidDataException("이미 한글 패치된 default.xex입니다. 원본 게임을 사용해 주세요.");
                }

                throw new InvalidDataException("지원되는 나의 신부 일본판 XEX를 찾지 못했습니다. 원본 게임을 사용해 주세요.");
            }

            int runs = ApplyRuns(xex, patch, assets.XexDataOffset);
            log.Info(String.Format("default.xex: 글꼴/시스템 문장 {0:N0}곳 변경", runs));

            if (introSkip)
            {
                int words = IntroSkipPatcher.Apply(xex, assets.IntroSkipPath, assets.XexDataOffset);
                log.Info(String.Format("default.xex: 인트로 스킵 ({0}개 명령어)", words));
            }

            // imas와 같이 암호화를 푼 상태 그대로 저장한다.
            File.WriteAllBytes(xexPath, xex);
            Directory.Delete(xexWork, true);
        }

        /// <summary>The decrypted file must be basic-compressed with the data at the expected offset (patch offsets are file offsets).</summary>
        private static void CheckFormat(byte[] xex, PatchAssets assets)
        {
            if (xex.Length < 24 || !Bin.StartsWith(xex, "XEX2"))
            {
                throw new InvalidDataException("default.xex 형식이 아닙니다.");
            }

            int headerCount = (int)Bin.U32BE(xex, 20);
            int formatInfo = -1;
            for (int i = 0; i < headerCount; i++)
            {
                if (Bin.U32BE(xex, 24 + i * 8) == FileFormatInfoKey)
                {
                    formatInfo = (int)Bin.U32BE(xex, 28 + i * 8);
                }
            }

            if (formatInfo < 0 || Bin.U16BE(xex, formatInfo + 4) != 0 || Bin.U16BE(xex, formatInfo + 6) != 1
                || (int)Bin.U32BE(xex, 8) != assets.XexDataOffset)
            {
                throw new InvalidDataException("지원되는 나의 신부 일본판 XEX를 찾지 못했습니다. 원본 게임을 사용해 주세요.");
            }
        }

        /// <summary>xex_patch.bin: "ONYX", u32 count, count * (u32 offset, u32 length, bytes). Offsets are in the data area.</summary>
        private static byte[] ReadPatch(string patchPath)
        {
            byte[] p = File.ReadAllBytes(patchPath);
            if (p.Length < 8 || !Bin.StartsWith(p, "ONYX"))
            {
                throw new InvalidDataException("xex_patch.bin 형식이 잘못되었습니다.");
            }

            return p;
        }

        private static int ApplyRuns(byte[] xex, byte[] p, int dataOffset)
        {
            return VisitRuns(xex, p, dataOffset, delegate(int pos, int offset, int length)
            {
                Buffer.BlockCopy(p, pos, xex, offset, length);
                return true;
            });
        }

        /// <summary>True when every run of xex_patch.bin is already in the file.</summary>
        private static bool RunsPresent(byte[] xex, byte[] p, int dataOffset)
        {
            bool all = true;
            VisitRuns(xex, p, dataOffset, delegate(int pos, int offset, int length)
            {
                for (int i = 0; i < length; i++)
                {
                    if (xex[offset + i] != p[pos + i])
                    {
                        all = false;
                        return false;
                    }
                }

                return true;
            });
            return all;
        }

        /// <summary>Calls <paramref name="visit"/>(position in patch, file offset, length) per run until it returns false.</summary>
        private static int VisitRuns(byte[] xex, byte[] p, int dataOffset, Func<int, int, int, bool> visit)
        {
            int count = (int)Bin.U32LE(p, 4);
            int pos = 8;
            for (int i = 0; i < count; i++)
            {
                int offset = (int)Bin.U32LE(p, pos);
                int length = (int)Bin.U32LE(p, pos + 4);
                pos += 8;
                if (offset < dataOffset || length < 0 || offset + length > xex.Length || pos + length > p.Length)
                {
                    throw new InvalidDataException("xex_patch.bin 범위 오류");
                }

                if (!visit(pos, offset, length))
                {
                    break;
                }

                pos += length;
            }

            return count;
        }
    }
}
