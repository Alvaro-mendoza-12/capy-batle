using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CapyMergeDefense.Auth
{
    [Serializable]
    public sealed class StoredAuthTokens
    {
        public string accessToken = "";
        public string refreshToken = "";
        public string novvinAccountId = "";
        public long accessTokenExpiresAtUnixUtc;
        public string savedAtUtc = "";
    }

    /// <summary>
    /// OS-backed encrypted token vault for CAPY-BATTLE game-scoped credentials (cba_ / cbr_).
    /// - Windows: native Windows DPAPI (CryptProtectData / CryptUnprotectData, CurrentUser scope).
    /// - Android: AndroidKeyStore AES-256-GCM hardware-backed key via AndroidJavaObject.
    /// - Fallback: MemoryOnly (never writes tokens to disk with weak/derivable keys or PlayerPrefs).
    /// Never writes tokens to PlayerPrefs or Unity logs.
    /// </summary>
    public sealed class SecureTokenStorage
    {
        private readonly string _vaultFilePath;
        private readonly byte[] _entropyBytes;
        private StoredAuthTokens _memoryOnlyTokens;

        public string BackendName { get; private set; } = "Uninitialized";
        public bool IsPersistedSecurely { get; private set; }

        public SecureTokenStorage(string storageNamespace = "capybattle_default")
        {
            string safeName = SanitizeFileName(storageNamespace);
            string baseDir = Application.persistentDataPath;
            if (string.IsNullOrWhiteSpace(baseDir)) baseDir = Path.GetTempPath();
            Directory.CreateDirectory(baseDir);
            _vaultFilePath = Path.Combine(baseDir, $"cb_vault_{safeName}.bin");
            using (var sha = SHA256.Create())
                _entropyBytes = sha.ComputeHash(Encoding.UTF8.GetBytes($"CAPY_BATTLE_VAULT_V2|{safeName}|{Application.identifier}"));
        }

        public bool Save(StoredAuthTokens tokens)
        {
            if (tokens == null) return false;
            tokens.savedAtUtc = DateTime.UtcNow.ToString("O");
            byte[] plain = Encoding.UTF8.GetBytes(JsonUtility.ToJson(tokens));
            try
            {
                if (TryProtectOsVault(plain, out byte[] protectedBlob))
                {
                    string tmp = _vaultFilePath + ".tmp";
                    File.WriteAllBytes(tmp, protectedBlob);
                    if (File.Exists(_vaultFilePath)) File.Delete(_vaultFilePath);
                    File.Move(tmp, _vaultFilePath);
                    _memoryOnlyTokens = Clone(tokens);
                    IsPersistedSecurely = true;
                    return true;
                }

                // OS secure vault unavailable: keep session in volatile memory only (never write unprotected/weak ciphertext to disk).
                DeleteVaultFiles();
                _memoryOnlyTokens = Clone(tokens);
                BackendName = "MemoryOnly";
                IsPersistedSecurely = false;
                return true;
            }
            catch
            {
                DeleteVaultFiles();
                _memoryOnlyTokens = Clone(tokens);
                BackendName = "MemoryOnly";
                IsPersistedSecurely = false;
                return false;
            }
            finally
            {
                Array.Clear(plain, 0, plain.Length);
            }
        }

        public StoredAuthTokens Load()
        {
            try
            {
                if (File.Exists(_vaultFilePath))
                {
                    byte[] blob = File.ReadAllBytes(_vaultFilePath);
                    if (blob != null && blob.Length >= 8)
                    {
                        byte[] plain = UnprotectOsVault(blob);
                        if (plain != null && plain.Length > 0)
                        {
                            string json = Encoding.UTF8.GetString(plain);
                            Array.Clear(plain, 0, plain.Length);
                            var loaded = JsonUtility.FromJson<StoredAuthTokens>(json);
                            if (loaded != null)
                            {
                                IsPersistedSecurely = true;
                                _memoryOnlyTokens = Clone(loaded);
                                return loaded;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Corrupt or unreadable vault falls through to memory-only check or clean re-auth.
            }

            if (_memoryOnlyTokens != null)
            {
                BackendName = "MemoryOnly";
                IsPersistedSecurely = false;
                return Clone(_memoryOnlyTokens);
            }
            return null;
        }

        public void Clear()
        {
            _memoryOnlyTokens = null;
            IsPersistedSecurely = false;
            DeleteVaultFiles();
        }

        private void DeleteVaultFiles()
        {
            try
            {
                if (File.Exists(_vaultFilePath)) File.Delete(_vaultFilePath);
                string tmp = _vaultFilePath + ".tmp";
                if (File.Exists(tmp)) File.Delete(tmp);
            }
            catch { }
        }

        private static StoredAuthTokens Clone(StoredAuthTokens src) => src == null ? null : new StoredAuthTokens
        {
            accessToken = src.accessToken ?? "",
            refreshToken = src.refreshToken ?? "",
            novvinAccountId = src.novvinAccountId ?? "",
            accessTokenExpiresAtUnixUtc = src.accessTokenExpiresAtUnixUtc,
            savedAtUtc = src.savedAtUtc ?? ""
        };

        private bool TryProtectOsVault(byte[] plain, out byte[] wrapped)
        {
            wrapped = null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (TryDpapiProtect(plain, _entropyBytes, out byte[] dpapi))
            {
                BackendName = "WindowsDPAPI";
                wrapped = WrapEnvelope(1, dpapi);
                return true;
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (TryAndroidKeystoreEncrypt(plain, out byte[] ksBlob))
            {
                BackendName = "AndroidKeyStore";
                wrapped = WrapEnvelope(2, ksBlob);
                return true;
            }
#endif
            return false;
        }

        private byte[] UnprotectOsVault(byte[] envelope)
        {
            if (envelope.Length < 5 || envelope[0] != (byte)'C' || envelope[1] != (byte)'B' || envelope[2] != (byte)'V')
                return null;
            byte version = envelope[3];
            byte[] payload = new byte[envelope.Length - 4];
            Buffer.BlockCopy(envelope, 4, payload, 0, payload.Length);

            switch (version)
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                case 1:
                    BackendName = "WindowsDPAPI";
                    return TryDpapiUnprotect(payload, _entropyBytes, out byte[] plain) ? plain : null;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
                case 2:
                    BackendName = "AndroidKeyStore";
                    return TryAndroidKeystoreDecrypt(payload, out byte[] ksPlain) ? ksPlain : null;
#endif
                default:
                    return null;
            }
        }

        private static byte[] WrapEnvelope(byte version, byte[] payload)
        {
            byte[] wrapped = new byte[payload.Length + 4];
            wrapped[0] = (byte)'C';
            wrapped[1] = (byte)'B';
            wrapped[2] = (byte)'V';
            wrapped[3] = version;
            Buffer.BlockCopy(payload, 0, wrapped, 4, payload.Length);
            return wrapped;
        }

        private static string SanitizeFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "default";
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return sb.ToString();
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DATA_BLOB
        {
            public int cbData;
            public IntPtr pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(
            ref DATA_BLOB pDataIn,
            string szDataDescr,
            ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            ref DATA_BLOB pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(
            ref DATA_BLOB pDataIn,
            IntPtr ppszDataDescr,
            ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            ref DATA_BLOB pDataOut);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LocalFree(IntPtr hMem);

        private static bool TryDpapiProtect(byte[] plain, byte[] entropy, out byte[] output)
        {
            output = null;
            var inBlob = default(DATA_BLOB);
            var entBlob = default(DATA_BLOB);
            var outBlob = default(DATA_BLOB);
            try
            {
                inBlob.cbData = plain.Length;
                inBlob.pbData = Marshal.AllocHGlobal(plain.Length);
                Marshal.Copy(plain, 0, inBlob.pbData, plain.Length);

                entBlob.cbData = entropy.Length;
                entBlob.pbData = Marshal.AllocHGlobal(entropy.Length);
                Marshal.Copy(entropy, 0, entBlob.pbData, entropy.Length);

                const int CRYPTPROTECT_UI_FORBIDDEN = 0x1;
                if (!CryptProtectData(ref inBlob, "CAPY-BATTLE-AUTH", ref entBlob, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, ref outBlob))
                    return false;

                output = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, output, 0, outBlob.cbData);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (inBlob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(inBlob.pbData);
                if (entBlob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(entBlob.pbData);
                if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
            }
        }

        private static bool TryDpapiUnprotect(byte[] cipher, byte[] entropy, out byte[] output)
        {
            output = null;
            var inBlob = default(DATA_BLOB);
            var entBlob = default(DATA_BLOB);
            var outBlob = default(DATA_BLOB);
            try
            {
                inBlob.cbData = cipher.Length;
                inBlob.pbData = Marshal.AllocHGlobal(cipher.Length);
                Marshal.Copy(cipher, 0, inBlob.pbData, cipher.Length);

                entBlob.cbData = entropy.Length;
                entBlob.pbData = Marshal.AllocHGlobal(entropy.Length);
                Marshal.Copy(entropy, 0, entBlob.pbData, entropy.Length);

                const int CRYPTPROTECT_UI_FORBIDDEN = 0x1;
                if (!CryptUnprotectData(ref inBlob, IntPtr.Zero, ref entBlob, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, ref outBlob))
                    return false;

                output = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, output, 0, outBlob.cbData);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (inBlob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(inBlob.pbData);
                if (entBlob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(entBlob.pbData);
                if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
            }
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private const string AndroidKeyAlias = "capy_battle_auth_aes_key_v1";

        private static AndroidJavaObject GetOrCreateAndroidSecretKey()
        {
            using (var keyStoreClass = new AndroidJavaClass("java.security.KeyStore"))
            using (var keyStore = keyStoreClass.CallStatic<AndroidJavaObject>("getInstance", "AndroidKeyStore"))
            {
                keyStore.Call("load", (AndroidJavaObject)null);
                if (keyStore.Call<bool>("containsAlias", AndroidKeyAlias))
                {
                    return keyStore.Call<AndroidJavaObject>("getKey", AndroidKeyAlias, (char[])null);
                }

                using (var keyGenClass = new AndroidJavaClass("javax.crypto.KeyGenerator"))
                using (var keyGen = keyGenClass.CallStatic<AndroidJavaObject>("getInstance", "AES", "AndroidKeyStore"))
                using (var specBuilder = new AndroidJavaObject("android.security.keystore.KeyGenParameterSpec$Builder", AndroidKeyAlias, 3))
                {
                    specBuilder.Call<AndroidJavaObject>("setBlockModes", new[] { "GCM" });
                    specBuilder.Call<AndroidJavaObject>("setEncryptionPaddings", new[] { "NoPadding" });
                    specBuilder.Call<AndroidJavaObject>("setKeySize", 256);
                    using (var spec = specBuilder.Call<AndroidJavaObject>("build"))
                    {
                        keyGen.Call("init", spec);
                        return keyGen.Call<AndroidJavaObject>("generateKey");
                    }
                }
            }
        }

        private static bool TryAndroidKeystoreEncrypt(byte[] plain, out byte[] blob)
        {
            blob = null;
            try
            {
                using (var key = GetOrCreateAndroidSecretKey())
                using (var cipherClass = new AndroidJavaClass("javax.crypto.Cipher"))
                using (var cipher = cipherClass.CallStatic<AndroidJavaObject>("getInstance", "AES/GCM/NoPadding"))
                {
                    cipher.Call("init", 1, key);
                    byte[] iv = cipher.Call<byte[]>("getIV");
                    byte[] encrypted = cipher.Call<byte[]>("doFinal", plain);
                    blob = new byte[1 + iv.Length + encrypted.Length];
                    blob[0] = (byte)iv.Length;
                    Buffer.BlockCopy(iv, 0, blob, 1, iv.Length);
                    Buffer.BlockCopy(encrypted, 0, blob, 1 + iv.Length, encrypted.Length);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool TryAndroidKeystoreDecrypt(byte[] blob, out byte[] plain)
        {
            plain = null;
            try
            {
                if (blob == null || blob.Length < 14) return false;
                int ivLen = blob[0];
                if (ivLen < 8 || 1 + ivLen >= blob.Length) return false;
                byte[] iv = new byte[ivLen];
                Buffer.BlockCopy(blob, 1, iv, 0, ivLen);
                byte[] encrypted = new byte[blob.Length - 1 - ivLen];
                Buffer.BlockCopy(blob, 1 + ivLen, encrypted, 0, encrypted.Length);

                using (var key = GetOrCreateAndroidSecretKey())
                using (var cipherClass = new AndroidJavaClass("javax.crypto.Cipher"))
                using (var cipher = cipherClass.CallStatic<AndroidJavaObject>("getInstance", "AES/GCM/NoPadding"))
                using (var gcmSpec = new AndroidJavaObject("javax.crypto.spec.GCMParameterSpec", 128, iv))
                {
                    cipher.Call("init", 2, key, gcmSpec);
                    plain = cipher.Call<byte[]>("doFinal", encrypted);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
#endif
    }
}
