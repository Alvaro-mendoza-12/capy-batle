using System;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System.Runtime.InteropServices;
using System.Text;
#endif

namespace CapyMergeDefense.Data
{
    internal static class CapyPlayerIdentity
    {
        internal const string DefaultAvatar = "mascot";

        internal static string NewPlayerId() => "cb_" + Guid.NewGuid().ToString("N");

        internal static bool IsPlayerId(string value)
        {
            return value is { Length: 35 } && value.StartsWith("cb_", StringComparison.Ordinal) &&
                Guid.TryParseExact(value.Substring(3), "N", out var parsed) &&
                string.Equals(value, "cb_" + parsed.ToString("N"), StringComparison.Ordinal);
        }

        internal static void Normalize(PlayerSavePayload profile)
        {
            if (!IsPlayerId(profile.playerId)) profile.playerId = NewPlayerId();
            if (string.IsNullOrWhiteSpace(profile.avatarUnitId))
                profile.avatarUnitId = DefaultAvatar;
        }

        internal static string ReadPreviousWindowsValue(string key)
        {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
#if UNITY_EDITOR_WIN
            const string previousLocation = @"Software\Unity\UnityEditor\Novvin\Capy Merge Defense";
#else
            const string previousLocation = @"Software\Novvin\Capy Merge Defense";
#endif
            if (RegOpenKeyEx(new IntPtr(unchecked((int)0x80000001)), previousLocation, 0, KeyQueryValue, out var previous) != 0)
                return null;
            try
            {
                string prefix = key + "_h";
                var name = new StringBuilder(256);
                for (uint index = 0; ; index++)
                {
                    name.Clear();
                    uint length = (uint)name.Capacity;
                    int status = RegEnumValue(previous, index, name, ref length,
                        IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                    if (status == ErrorMoreData) continue;
                    if (status != 0) return null;
                    string valueName = name.ToString();
                    if (valueName == key || (valueName.StartsWith(prefix, StringComparison.Ordinal) &&
                        uint.TryParse(valueName.Substring(prefix.Length), out _)))
                        return ReadRegistrySave(previous, valueName);
                }
            }
            finally
            {
                RegCloseKey(previous);
            }
#else
            return null;
#endif
        }

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        private const int KeyQueryValue = 1;
        private const int ErrorMoreData = 234;
        private const uint RegString = 1;
        private const uint RegBinary = 3;
        private const int MaxLocalSaveBytes = 8 * 1024 * 1024;

        private static string ReadRegistrySave(IntPtr key, string name)
        {
            uint length = 0;
            if (RegQueryValueEx(key, name, IntPtr.Zero, out var type, null, ref length) != 0 ||
                (type != RegString && type != RegBinary) || length == 0 || length > MaxLocalSaveBytes)
                return null;
            var data = new byte[length];
            if (RegQueryValueEx(key, name, IntPtr.Zero, out type, data, ref length) != 0) return null;
            return (type == RegString ? Encoding.Unicode : Encoding.UTF8).GetString(data, 0, (int)length).TrimEnd('\0');
        }

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegOpenKeyExW")]
        private static extern int RegOpenKeyEx(IntPtr parent, string subKey, uint options, int access, out IntPtr result);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegEnumValueW")]
        private static extern int RegEnumValue(IntPtr key, uint index, StringBuilder name, ref uint nameLength,
            IntPtr reserved, IntPtr type, IntPtr data, IntPtr dataLength);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegQueryValueExW")]
        private static extern int RegQueryValueEx(IntPtr key, string name, IntPtr reserved, out uint type,
            [Out] byte[] data, ref uint length);

        [DllImport("advapi32.dll")]
        private static extern int RegCloseKey(IntPtr key);
#endif
    }
}
