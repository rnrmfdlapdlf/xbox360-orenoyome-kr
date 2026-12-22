using System;
using System.Collections.Generic;
using System.IO;

namespace OreNoYomeKoreanPatcher
{
    /// <summary>
    /// Cheat "인트로 스킵": the boot movies end on their own after a few frames
    /// (instruction words in the decrypted default.xex, verified).
    /// </summary>
    internal static class IntroSkipPatcher
    {
        /// <summary>Exe/intro_skip.jsonl: {"off","orig","new"} file offsets in the decrypted default.xex.</summary>
        public static int Apply(byte[] xex, string path, int dataOffset)
        {
            List<Dictionary<string, object>> rows = JsonLines.Read(path);
            foreach (Dictionary<string, object> row in rows)
            {
                int off = JsonLines.Int(row, "off");
                if (off < dataOffset || off + 4 > xex.Length)
                {
                    throw new InvalidDataException("intro_skip.jsonl 범위 오류");
                }

                uint orig = Convert.ToUInt32(JsonLines.Str(row, "orig"), 16);
                if (Bin.U32BE(xex, off) != orig)
                {
                    throw new InvalidDataException(String.Format("인트로 스킵 위치(0x{0:x})의 원본 명령어가 다릅니다.", off));
                }
            }

            foreach (Dictionary<string, object> row in rows)
            {
                Bin.PutU32BE(xex, JsonLines.Int(row, "off"), Convert.ToUInt32(JsonLines.Str(row, "new"), 16));
            }

            return rows.Count;
        }
    }
}
