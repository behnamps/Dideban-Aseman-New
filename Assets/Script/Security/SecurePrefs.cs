using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class SecurePrefs
{
    // راز اختصاصی بازی؛ قبل از انتشار جایگزین شود.
    // پس از انتشار هرگز تغییر نکند.
    private const string AppSecret = "9043cf10739c971f70a71a7ea9ccaa97f0d5e42a06926fab522e31409b96951b";

    private const string Prefix = "SP6_";

    // ------------------------------------------------------------
    // محدودیت‌ها
    // ------------------------------------------------------------

    private const int MaxKeyLength = 128;

    // حداکثر اندازه رشته بر حسب بایت UTF-8
    private const int MaxStringBytes = 1024 * 1024;

    // یک بایت اضافه برای تگ نوع داده
    private const int MaxPlainBytes = MaxStringBytes + 1;

    private const int IvSize = 16;
    private const int MacSize = 32;

    private const int MaxCipherBytes =
        (MaxPlainBytes / 16 + 1) * 16;

    private const int MaxValueEncodedChars =
        ((IvSize + MaxCipherBytes + MacSize + 2) / 3) * 4;

    // حداکثر اندازه اطلاعات عددی
    private const int MaxNumberEncodedChars = 128;

    // ------------------------------------------------------------
    // تگ نوع داده
    // ------------------------------------------------------------

    private const char TagInt = 'i';
    private const char TagLong = 'l';
    private const char TagFloat = 'f';
    private const char TagDouble = 'd';
    private const char TagBool = 'b';
    private const char TagString = 's';

    // ------------------------------------------------------------
    // کلیدهای امنیتی
    // ------------------------------------------------------------

    private static byte[] _encKey;
    private static byte[] _macKey;
    private static byte[] _nameKey;

    private static bool _initialized;

    private static void Initialize()
    {
        if (_initialized)
            return;

        string material =
            Application.identifier + "|" + AppSecret;

        byte[] masterKey = Sha256(
            Encoding.UTF8.GetBytes(material)
        );

        _encKey = DeriveKey(masterKey, "encryption");
        _macKey = DeriveKey(masterKey, "authentication");
        _nameKey = DeriveKey(masterKey, "key-names");

#if UNITY_EDITOR
        if (AppSecret.StartsWith(
            "REPLACE_WITH", StringComparison.Ordinal))
        {
            Debug.LogWarning(
                "SecurePrefs: AppSecret must be replaced before release."
            );
        }
#endif

        _initialized = true;
    }

    // ------------------------------------------------------------
    // Key Derivation
    // ------------------------------------------------------------

    private static byte[] Sha256(byte[] data)
    {
        using (SHA256 sha = SHA256.Create())
        {
            return sha.ComputeHash(data);
        }
    }

    private static byte[] DeriveKey(
        byte[] masterKey, string purpose)
    {
        using (HMACSHA256 hmac =
               new HMACSHA256(masterKey))
        {
            return hmac.ComputeHash(
                Encoding.UTF8.GetBytes(
                    "SecurePrefs|" + purpose
                )
            );
        }
    }

    // ------------------------------------------------------------
    // Key Management
    // ------------------------------------------------------------

    private static void ValidateKey(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentException(
                "SecurePrefs key cannot be null or empty.",
                nameof(key)
            );
        }

        if (key.Length > MaxKeyLength)
        {
            throw new ArgumentException(
                "SecurePrefs key cannot exceed 128 characters.",
                nameof(key)
            );
        }
    }

    private static string MakePrefsKey(string key)
    {
        ValidateKey(key);
        Initialize();

        using (HMACSHA256 hmac =
               new HMACSHA256(_nameKey))
        {
            byte[] hash = hmac.ComputeHash(
                Encoding.UTF8.GetBytes("name|" + key)
            );

            return Prefix + ToHex(hash);
        }
    }

    private static string ToHex(byte[] data)
    {
        const string hex = "0123456789ABCDEF";

        char[] chars = new char[data.Length * 2];

        for (int i = 0; i < data.Length; i++)
        {
            chars[i * 2] = hex[data[i] >> 4];
            chars[i * 2 + 1] = hex[data[i] & 0x0F];
        }

        return new string(chars);
    }

    // ------------------------------------------------------------
    // Authentication
    // ------------------------------------------------------------

    private static byte[] ComputeMac(
        string prefsKey, byte[] payload)
    {
        byte[] context = Encoding.UTF8.GetBytes(
            "record|" + prefsKey
        );

        byte[] data = new byte[
            context.Length + 1 + payload.Length
        ];

        Buffer.BlockCopy(
            context, 0,
            data, 0,
            context.Length
        );

        data[context.Length] = 0;

        Buffer.BlockCopy(
            payload, 0,
            data, context.Length + 1,
            payload.Length
        );

        using (HMACSHA256 hmac =
               new HMACSHA256(_macKey))
        {
            return hmac.ComputeHash(data);
        }
    }

    private static bool FixedTimeEquals(
        byte[] a, byte[] b)
    {
        if (a == null || b == null ||
            a.Length != b.Length)
            return false;

        int difference = 0;

        for (int i = 0; i < a.Length; i++)
            difference |= a[i] ^ b[i];

        return difference == 0;
    }

    // ------------------------------------------------------------
    // Encryption
    // ------------------------------------------------------------

    private static string Encrypt(
        string prefsKey, string plainText)
    {
        Initialize();

        byte[] plain = Encoding.UTF8.GetBytes(
            plainText ?? string.Empty
        );

        byte[] iv = new byte[IvSize];

        using (RandomNumberGenerator rng =
               RandomNumberGenerator.Create())
        {
            rng.GetBytes(iv);
        }

        byte[] cipher;

        using (Aes aes = Aes.Create())
        {
            aes.KeySize = 256;
            aes.BlockSize = 128;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            aes.Key = _encKey;
            aes.IV = iv;

            using (ICryptoTransform encryptor =
                   aes.CreateEncryptor())
            {
                cipher = encryptor.TransformFinalBlock(
                    plain, 0, plain.Length
                );
            }
        }

        // IV + CipherText
        byte[] payload = new byte[
            IvSize + cipher.Length
        ];

        Buffer.BlockCopy(
            iv, 0,
            payload, 0,
            IvSize
        );

        Buffer.BlockCopy(
            cipher, 0,
            payload, IvSize,
            cipher.Length
        );

        // HMAC
        byte[] mac = ComputeMac(prefsKey, payload);

        // Final = Payload + MAC
        byte[] result = new byte[
            payload.Length + MacSize
        ];

        Buffer.BlockCopy(
            payload, 0,
            result, 0,
            payload.Length
        );

        Buffer.BlockCopy(
            mac, 0,
            result, payload.Length,
            MacSize
        );

        return Convert.ToBase64String(result);
    }

    // ------------------------------------------------------------
    // Decryption
    // ------------------------------------------------------------

    private static bool TryDecrypt(
        string prefsKey,
        string encoded,
        int maxEncodedChars,
        out string plainText)
    {
        plainText = null;

        if (string.IsNullOrEmpty(encoded) ||
            encoded.Length > maxEncodedChars)
            return false;

        try
        {
            Initialize();

            byte[] all =
                Convert.FromBase64String(encoded);

            if (all.Length < IvSize + 16 + MacSize)
                return false;

            int payloadLength = all.Length - MacSize;
            int cipherLength = payloadLength - IvSize;

            if (cipherLength <= 0 ||
                cipherLength % 16 != 0)
                return false;

            byte[] payload = new byte[payloadLength];
            byte[] storedMac = new byte[MacSize];

            Buffer.BlockCopy(
                all, 0,
                payload, 0,
                payloadLength
            );

            Buffer.BlockCopy(
                all, payloadLength,
                storedMac, 0,
                MacSize
            );

            // بررسی امضا قبل از رمزگشایی
            byte[] calculatedMac =
                ComputeMac(prefsKey, payload);

            if (!FixedTimeEquals(
                calculatedMac, storedMac))
                return false;

            byte[] iv = new byte[IvSize];

            Buffer.BlockCopy(
                payload, 0,
                iv, 0,
                IvSize
            );

            byte[] plain;

            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                aes.Key = _encKey;
                aes.IV = iv;

                using (ICryptoTransform decryptor =
                       aes.CreateDecryptor())
                {
                    plain = decryptor.TransformFinalBlock(
                        payload,
                        IvSize,
                        cipherLength
                    );
                }
            }

            plainText = Encoding.UTF8.GetString(plain);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // ------------------------------------------------------------
    // Typed Storage
    // ------------------------------------------------------------

    private static void SetTyped(
        string key, char tag, string value)
    {
        string prefsKey = MakePrefsKey(key);

        string plain = tag.ToString() +
            (value ?? string.Empty);

        if (Encoding.UTF8.GetByteCount(plain) >
            MaxPlainBytes)
        {
            Debug.LogError(
                "SecurePrefs: Value exceeds 1 MiB: " + key
            );

            return;
        }

        string encrypted = Encrypt(prefsKey, plain);

        PlayerPrefs.SetString(prefsKey, encrypted);
    }

    private static bool TryGetTyped(
        string key,
        char tag,
        int maxEncodedChars,
        out string value)
    {
        value = null;

        string prefsKey = MakePrefsKey(key);

        if (!PlayerPrefs.HasKey(prefsKey))
            return false;

        string encoded = PlayerPrefs.GetString(
            prefsKey, string.Empty
        );

        string plain;

        if (!TryDecrypt(
            prefsKey,
            encoded,
            maxEncodedChars,
            out plain))
            return false;

        if (plain.Length == 0 || plain[0] != tag)
            return false;

        if (Encoding.UTF8.GetByteCount(plain) >
            MaxPlainBytes)
            return false;

        value = plain.Substring(1);
        return true;
    }

    // ------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------

    // فقط وجود کلید را بررسی می‌کند.
    // اعتبارسنجی واقعی هنگام Get انجام می‌شود.

    public static bool HasKey(string key)
    {
        return PlayerPrefs.HasKey(
            MakePrefsKey(key)
        );
    }

    public static void DeleteKey(string key)
    {
        PlayerPrefs.DeleteKey(
            MakePrefsKey(key)
        );
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------
    // Int
    // ------------------------------------------------------------

    public static void SetInt(string key, int value)
    {
        SetTyped(
            key,
            TagInt,
            value.ToString(CultureInfo.InvariantCulture)
        );
    }

    public static int GetInt(
        string key, int defaultValue = 0)
    {
        string value;
        int result;

        return TryGetTyped(
            key, TagInt,
            MaxNumberEncodedChars,
            out value
        )
        && int.TryParse(
            value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out result)
            ? result : defaultValue;
    }

    // ------------------------------------------------------------
    // Long
    // ------------------------------------------------------------

    public static void SetLong(string key, long value)
    {
        SetTyped(
            key,
            TagLong,
            value.ToString(CultureInfo.InvariantCulture)
        );
    }

    public static long GetLong(
        string key, long defaultValue = 0L)
    {
        string value;
        long result;

        return TryGetTyped(
            key, TagLong,
            MaxNumberEncodedChars,
            out value
        )
        && long.TryParse(
            value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out result)
            ? result : defaultValue;
    }

    // ------------------------------------------------------------
    // Float
    // ------------------------------------------------------------

    public static void SetFloat(string key, float value)
    {
        if (float.IsNaN(value) ||
            float.IsInfinity(value))
        {
            Debug.LogWarning(
                "SecurePrefs: Invalid Float was not saved: " + key
            );

            return;
        }

        SetTyped(
            key,
            TagFloat,
            value.ToString("R", CultureInfo.InvariantCulture)
        );
    }

    public static float GetFloat(
        string key, float defaultValue = 0f)
    {
        string value;
        float result;

        if (!TryGetTyped(
                key, TagFloat,
                MaxNumberEncodedChars,
                out value)
            || !float.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out result)
            || float.IsNaN(result)
            || float.IsInfinity(result))
        {
            return defaultValue;
        }

        return result;
    }

    // ------------------------------------------------------------
    // Double
    // ------------------------------------------------------------

    public static void SetDouble(string key, double value)
    {
        if (double.IsNaN(value) ||
            double.IsInfinity(value))
        {
            Debug.LogWarning(
                "SecurePrefs: Invalid Double was not saved: " + key
            );

            return;
        }

        SetTyped(
            key,
            TagDouble,
            value.ToString("R", CultureInfo.InvariantCulture)
        );
    }

    public static double GetDouble(
        string key, double defaultValue = 0d)
    {
        string value;
        double result;

        if (!TryGetTyped(
                key, TagDouble,
                MaxNumberEncodedChars,
                out value)
            || !double.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out result)
            || double.IsNaN(result)
            || double.IsInfinity(result))
        {
            return defaultValue;
        }

        return result;
    }

    // ------------------------------------------------------------
    // Bool
    // ------------------------------------------------------------

    public static void SetBool(string key, bool value)
    {
        SetTyped(
            key,
            TagBool,
            value ? "1" : "0"
        );
    }

    public static bool GetBool(
        string key, bool defaultValue = false)
    {
        string value;

        if (!TryGetTyped(
            key, TagBool,
            MaxNumberEncodedChars,
            out value))
            return defaultValue;

        if (value == "1") return true;
        if (value == "0") return false;

        return defaultValue;
    }

    // ------------------------------------------------------------
    // String
    // ------------------------------------------------------------

    public static void SetString(string key, string value)
    {
        value = value ?? string.Empty;

        if (Encoding.UTF8.GetByteCount(value) >
            MaxStringBytes)
        {
            Debug.LogError(
                "SecurePrefs: String exceeds 1 MiB: " + key
            );

            return;
        }

        SetTyped(key, TagString, value);
    }

    public static string GetString(
        string key, string defaultValue = "")
    {
        string value;

        return TryGetTyped(
            key,
            TagString,
            MaxValueEncodedChars,
            out value)
            ? value : defaultValue;
    }
}