using Billiards.Online;
using NUnit.Framework;

namespace Billiards.Tests.Online
{
    /// <summary>One field takes codes and addresses, so the game has to tell them apart.</summary>
    public class JoinCodeTests
    {
        [TestCase("AB12CD", "AB12CD")]
        [TestCase(" ab1 2cd ", "AB12CD")]
        [TestCase("abc-123", "ABC123")]
        public void CodesAreRecognised(string typed, string code)
        {
            Assert.That(RelayLink.TryReadCode(typed, out string read), Is.True);
            Assert.That(read, Is.EqualTo(code));
        }

        [TestCase("127.0.0.1")]
        [TestCase("192.168.1.5:8000")]
        [TestCase("localhost")]
        [TestCase("my-pc:7787")]
        [TestCase("")]
        public void AddressesAreNoCodes(string typed)
        {
            Assert.That(RelayLink.TryReadCode(typed, out _), Is.False);
        }
    }
}
