using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CapyMergeDefense.Auth
{
    [Serializable]
    public class PlayerIdentityProfile
    {
        public string playerId = "";
        public string accountMode = "none";          // "none", "guest", "novvin"
        public string sessionState = "signed_out";   // "signed_out", "active", "offline_grace", "expired", "revoked"
        public string authMethod = "";               // "guest", "novvin_pkce_sso", "novvin_direct_https"
        public string novvinAccountId = "";
        public string novvinUsername = "";
        public string novvinDisplayName = "";
        public string novvinAvatarUrl = "";
        public string linkedAtUtc = "";
        public string avatarSource = "game";         // "novvin" or "game"
        public string selectedAvatarId = "mascot";
        public long lastAvatarSyncUnixUtc;

        public bool HasPlayerId => IsValidPlayerId(playerId);
        public bool IsGuest => string.Equals(accountMode, "guest", StringComparison.OrdinalIgnoreCase);
        public bool IsNovvinLinked => string.Equals(accountMode, "novvin", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(novvinAccountId);
        public bool HasActiveSession =>
            (IsGuest && string.Equals(sessionState, "active", StringComparison.OrdinalIgnoreCase)) ||
            (IsNovvinLinked && (string.Equals(sessionState, "active", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(sessionState, "offline_grace", StringComparison.OrdinalIgnoreCase)));

        private static readonly Regex PlayerIdRegex = new Regex("^cb_[a-f0-9]{16,64}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static bool IsValidPlayerId(string value)
        {
            return !string.IsNullOrWhiteSpace(value) && PlayerIdRegex.IsMatch(value.Trim());
        }

        public static string GeneratePlayerId()
        {
            byte[] bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            var sb = new StringBuilder(35);
            sb.Append("cb_");
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        public void EnsureInitialized()
        {
            if (!IsValidPlayerId(playerId))
                playerId = GeneratePlayerId();
            if (string.IsNullOrWhiteSpace(accountMode)) accountMode = "none";
            if (string.IsNullOrWhiteSpace(sessionState)) sessionState = "signed_out";
            if (string.IsNullOrWhiteSpace(avatarSource)) avatarSource = IsNovvinLinked && !string.IsNullOrWhiteSpace(novvinAvatarUrl) ? "novvin" : "game";
            if (string.IsNullOrWhiteSpace(selectedAvatarId)) selectedAvatarId = "mascot";
        }
    }

    [Serializable]
    public class ProfileProgressSummary
    {
        public string playerId = "";
        public string displayName = "";
        public int guardianLevel = 1;
        public int chapter = 1;
        public long gold;
        public int gems;
        public int unlockedUnits = 1;
        public int stars;
        public string updatedAt = "";
    }

    [Serializable]
    public class LocalAccountLinkRecord
    {
        public string novvinAccountId = "";
        public string playerId = "";
        public string saveJson = "";
        public ProfileProgressSummary summary = new ProfileProgressSummary();
        public string updatedAtUtc = "";
    }

    [Serializable]
    internal class LocalAccountLinkRegistryPayload
    {
        public List<LocalAccountLinkRecord> records = new List<LocalAccountLinkRecord>();
    }

    /// <summary>
    /// Tracks linked NOVVIN accounts on this device so switching accounts or linking a new guest
    /// to an already-used NOVVIN account always triggers explicit conflict resolution without silent overwrite.
    /// </summary>
    public static class LocalAccountLinkRegistry
    {
        private static string RegistryKey(string storagePrefix) => (storagePrefix ?? "CAPY_MERGE_SAVE_V1") + "_NOVVIN_LINKS";

        public static LocalAccountLinkRecord FindByNovvinAccount(string storagePrefix, string novvinAccountId)
        {
            if (string.IsNullOrWhiteSpace(novvinAccountId)) return null;
            var payload = Load(storagePrefix);
            return payload.records.Find(r => r != null && string.Equals(r.novvinAccountId, novvinAccountId.Trim(), StringComparison.Ordinal));
        }

        public static void Upsert(string storagePrefix, LocalAccountLinkRecord record)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.novvinAccountId)) return;
            var payload = Load(storagePrefix);
            payload.records.RemoveAll(r => r == null || string.Equals(r.novvinAccountId, record.novvinAccountId, StringComparison.Ordinal));
            record.updatedAtUtc = DateTime.UtcNow.ToString("O");
            payload.records.Add(record);
            PlayerPrefs.SetString(RegistryKey(storagePrefix), JsonUtility.ToJson(payload));
            PlayerPrefs.Save();
        }

        public static void Clear(string storagePrefix)
        {
            PlayerPrefs.DeleteKey(RegistryKey(storagePrefix));
            PlayerPrefs.Save();
        }

        private static LocalAccountLinkRegistryPayload Load(string storagePrefix)
        {
            string raw = PlayerPrefs.GetString(RegistryKey(storagePrefix), "");
            if (string.IsNullOrWhiteSpace(raw)) return new LocalAccountLinkRegistryPayload();
            try
            {
                var parsed = JsonUtility.FromJson<LocalAccountLinkRegistryPayload>(raw);
                if (parsed?.records != null) return parsed;
            }
            catch (ArgumentException) { }
            return new LocalAccountLinkRegistryPayload();
        }
    }
}
