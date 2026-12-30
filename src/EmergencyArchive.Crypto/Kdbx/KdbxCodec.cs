using System.Security.Cryptography;

namespace EmergencyArchive.Crypto.Kdbx;

/// <summary>
/// Public entry point for KeePass KDBX import/export. Reads KDBX 3.1 and 4.x
/// (password only) and writes KDBX 4. This layer works in the neutral
/// <see cref="KdbxDatabase"/> shape; mapping to the app's credential model is
/// done by the caller. MIT-clean, built on BouncyCastle (no GPL code).
/// </summary>
public static class KdbxCodec
{
    /// <summary>
    /// Decrypts and parses a KDBX file. Throws <see cref="KdbxAuthenticationException"/>
    /// for a wrong password and <see cref="KdbxFormatException"/> for a file that
    /// is not a supported/valid KDBX database.
    /// </summary>
    public static KdbxDatabase Read(byte[] fileBytes, string password)
    {
        ArgumentNullException.ThrowIfNull(fileBytes);
        ArgumentNullException.ThrowIfNull(password);

        try
        {
            var reader = new KdbxReader(fileBytes);
            KdbxHeader header = KdbxHeader.Parse(reader);

            if (header.IsVersion4)
            {
                return Kdbx4Reader.Read(reader, header, password);
            }

            if (header.IsVersion3)
            {
                return Kdbx3Reader.Read(reader, header, password);
            }

            throw new KdbxFormatException($"Unsupported KDBX major version {header.MajorVersion}.");
        }
        catch (Exception e) when (e is ArgumentException or FormatException or InvalidDataException
            or CryptographicException or OverflowException or IndexOutOfRangeException
            or Org.BouncyCastle.Crypto.CryptoException)
        {
            // Hostile or corrupt input (wrong-length IV/seed/key, bad base64,
            // corrupt gzip) must surface as the documented exception type, not
            // as an arbitrary framework exception the caller does not expect.
            throw new KdbxFormatException("The KeePass file is corrupt or malformed.", e);
        }
        catch (OutOfMemoryException e)
        {
            throw new KdbxFormatException("Not enough memory to open this KeePass file (its key-derivation settings are very large).", e);
        }
    }

    /// <summary>Encrypts a database as a KDBX 4 file (Argon2id + AES-256-CBC + GZip).
    /// The optional cost lets the credential exporter pin its own KDF posture.</summary>
    public static byte[] Write(KdbxDatabase database, string password, Argon2Cost? cost = null, DateTime? nowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(password);
        return Kdbx4Writer.Write(database, password, cost, nowUtc);
    }
}
