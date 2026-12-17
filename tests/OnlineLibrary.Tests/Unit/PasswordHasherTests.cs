using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Tests.Unit;

[TestClass]
public sealed class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [TestMethod]
    public void HashAndVerify_ValidPasswordReturnsTrueAndWrongPasswordReturnsFalse()
    {
        const string password = "Str0ng!Password#2026";

        var hash = _hasher.HashPassword(password);

        Assert.StartsWith("pbkdf2-sha256$", hash);
        Assert.IsTrue(_hasher.VerifyPassword(password, hash));
        Assert.IsFalse(_hasher.VerifyPassword("Wrong!Password#2026", hash));
        Assert.IsFalse(_hasher.VerifyPassword(string.Empty, hash));
    }

    [TestMethod]
    public void HashPassword_UsesUniqueRandomSaltForIdenticalPasswords()
    {
        const string password = "SamePassword!123";

        var firstHash = _hasher.HashPassword(password);
        var secondHash = _hasher.HashPassword(password);

        Assert.AreNotEqual(firstHash, secondHash);
        Assert.IsTrue(_hasher.VerifyPassword(password, firstHash));
        Assert.IsTrue(_hasher.VerifyPassword(password, secondHash));
    }

    [TestMethod]
    public void HashPassword_EmptyOrWhitespace_ThrowsArgumentException()
    {
        string[] invalidPasswords = [string.Empty, "   ", "\t\r\n", null!];

        foreach (var invalid in invalidPasswords)
        {
            Assert.Throws<ArgumentException>(() => _hasher.HashPassword(invalid));
        }
    }

    [TestMethod]
    public void VerifyPassword_MalformedHashStrings_ReturnsFalse()
    {
        string[] malformedHashes =
        [
            string.Empty,
            "   ",
            "not-a-valid-hash",
            "sha256$100000$AAAA$BBBB",
            "pbkdf2-sha256$100000$only-three-parts",
            "pbkdf2-sha256$0$AAAA$BBBB",
            "pbkdf2-sha256$-10$AAAA$BBBB",
            "pbkdf2-sha256$abc$AAAA$BBBB",
            "pbkdf2-sha256$100000$not_base64!$also_not_base64!"
        ];

        foreach (var malformedHash in malformedHashes)
        {
            Assert.IsFalse(
                _hasher.VerifyPassword("Str0ng!Password#2026", malformedHash),
                $"Очікувалося false для некоректного хешу: '{malformedHash}'.");
        }
    }
}
