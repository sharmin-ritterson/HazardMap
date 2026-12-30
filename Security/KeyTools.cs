using System.Security.Cryptography;
using System.Text;

namespace HazardMap.Security;

public static class KeyTools
{
    // Turns a text into its SHA-256 fingerprint (64 letters and digits).
    public static string Hash(string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    // Makes a new random key: 32 letters and digits.
    public static string NewKey()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToHexString(bytes);
    }

    // True when the key's fingerprint is on our list.
    public static bool IsValid(string? key, string[] validHashes)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;   // no key sent
        if (key.Length > 64)
            return false;                  // much too long, do not even hash it
        string hash = Hash(key);                            // grind the key
        return validHashes.Contains(hash);                  // is the fingerprint on the list?
    }
}