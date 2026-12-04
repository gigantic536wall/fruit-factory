using System;
using System.Text;
using UnityEngine;

namespace FruitFactory.Gameplay.Save
{
    /// <summary>
    /// Запись в хранилище: {formatVersion, checksum, payload}, payload — JSON GameProgress, checksum — CRC32 от него.
    /// Несовпадение означает повреждение (обрезанную запись), а не защиту от читеров.
    /// </summary>
    [Serializable]
    public sealed class SaveEnvelope
    {
        public const int FormatVersion = 1;

        public int formatVersion = FormatVersion;
        public uint checksum;
        public string payload = string.Empty;

        public static string Pack(GameProgress progress)
        {
            var payload = JsonUtility.ToJson(progress);
            var envelope = new SaveEnvelope { payload = payload, checksum = Crc32.Compute(payload) };
            return JsonUtility.ToJson(envelope);
        }

        /// <summary>Прогресс из записи; null — записи нет, она не JSON или контрольная сумма не сошлась.</summary>
        public static GameProgress Unpack(string data)
        {
            if (string.IsNullOrEmpty(data))
                return null;
            try
            {
                var envelope = JsonUtility.FromJson<SaveEnvelope>(data);
                if (envelope == null || string.IsNullOrEmpty(envelope.payload))
                    return null;
                if (Crc32.Compute(envelope.payload) != envelope.checksum)
                    return null;
                return JsonUtility.FromJson<GameProgress>(envelope.payload);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }

    /// <summary>CRC-32 (IEEE 802.3) от UTF-8 строки.</summary>
    public static class Crc32
    {
        private static readonly uint[] Table = BuildTable();

        public static uint Compute(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            var crc = 0xFFFFFFFFu;
            foreach (var b in bytes)
                crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
            return ~crc;
        }

        private static uint[] BuildTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                var c = i;
                for (var k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                table[i] = c;
            }

            return table;
        }
    }
}
