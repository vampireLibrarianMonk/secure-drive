using System.Text;
using EmergencyArchive.Crypto.Kdbx;
using Xunit;

namespace EmergencyArchive.Crypto.Tests;

/// <summary>
/// Audit pass (post-0.5.0): hostile or malformed KDBX input must surface as
/// <see cref="KdbxException"/> (never an arbitrary framework exception), unsafe
/// XML must be refused, and export must not fail on characters XML 1.0 forbids.
/// </summary>
public sealed class KdbxAuditHardeningTests
{
    [Fact]
    public void Reader_LengthThatOverflowsPositionPlusCount_IsRejectedCleanly()
    {
        var reader = new KdbxReader(new byte[16], position: 8);
        Assert.Throws<KdbxFormatException>(() => reader.ReadBytes(int.MaxValue));
    }

    [Fact]
    public void Xml_DoctypeWithExternalEntity_IsRefused()
    {
        const string xml =
            "<?xml version=\"1.0\"?><!DOCTYPE KeePassFile [<!ENTITY x SYSTEM \"file:///etc/passwd\">]>" +
            "<KeePassFile><Root><Entry><String><Key>Title</Key><Value>&x;</Value></String></Entry></Root></KeePassFile>";
        Assert.Throws<KdbxFormatException>(() => KdbxXml.Parse(Encoding.UTF8.GetBytes(xml), b => b));
    }

    [Fact]
    public void Xml_EntityExpansionBomb_IsRefused()
    {
        const string xml =
            "<?xml version=\"1.0\"?><!DOCTYPE KeePassFile [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]>" +
            "<KeePassFile><Root><Entry><String><Key>Title</Key><Value>&b;</Value></String></Entry></Root></KeePassFile>";
        Assert.Throws<KdbxFormatException>(() => KdbxXml.Parse(Encoding.UTF8.GetBytes(xml), b => b));
    }

    [Fact]
    public void Xml_ProtectedValueThatIsNotBase64_IsAFormatError()
    {
        const string xml =
            "<KeePassFile><Root><Entry><String><Key>Password</Key><Value Protected=\"True\">***not base64***</Value></String></Entry></Root></KeePassFile>";
        Assert.Throws<KdbxFormatException>(() => KdbxXml.Parse(Encoding.UTF8.GetBytes(xml), b => b));
    }

    [Fact]
    public void Header_EncryptionIvOfWrongLength_IsAFormatError()
    {
        var w = new KdbxWriter();
        w.WriteUInt32(KdbxFormat.Signature1);
        w.WriteUInt32(KdbxFormat.Signature2);
        w.WriteUInt16(1);
        w.WriteUInt16((ushort)KdbxFormat.FileVersion3Major);
        w.WriteByte((byte)KdbxFormat.HeaderFieldId.EncryptionIv);
        w.WriteUInt16(3);
        w.WriteBytes([1, 2, 3]);
        Assert.Throws<KdbxFormatException>(() => KdbxCodec.Read(w.ToArray(), "pw"));
    }

    [Fact]
    public void Export_WithCharactersXmlForbids_StillWritesAndRoundTrips()
    {
        var db = new KdbxDatabase();
        db.Entries.Add(new KdbxEntry
        {
            Title = "Bank\u0001",
            UserName = "me\u0000",
            Password = "pa\u0008ss",
            Notes = "lone \ud800 surrogate, ok \ud83d\ude00 pair, tab\tkept",
        });

        byte[] file = KdbxCodec.Write(db, "export-pw", new Argon2Cost(8UL * 1024 * 1024, 1, 1));
        KdbxEntry entry = Assert.Single(KdbxCodec.Read(file, "export-pw").Entries);

        Assert.Equal("Bank", entry.Title);
        Assert.Equal("me", entry.UserName);
        Assert.Equal("pass", entry.Password);
        Assert.Equal("lone  surrogate, ok \ud83d\ude00 pair, tab\tkept", entry.Notes);
    }
}
