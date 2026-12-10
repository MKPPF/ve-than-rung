using NUnit.Framework;
using TopDownGame.Online;

namespace TopDownGame.Tests.EditMode
{
    public sealed class OnlineEndpointTests
    {
        [TestCase(" https://game.example.com/ ", "https://game.example.com")]
        [TestCase("https://game.example.com/pvp/", "https://game.example.com/pvp")]
        [TestCase("http://127.0.0.1:8765", "http://127.0.0.1:8765")]
        [TestCase("http://192.168.1.20:8765", "http://192.168.1.20:8765")]
        public void NormalizesAddressesForTheCurrentEditor(string input, string expected)
        {
            Assert.That(OnlineSession.TryNormalizeServerUrl(input, out string address), Is.True);
            Assert.That(address, Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase("file:///C:/")]
        [TestCase("http://game.example.com")]
        [TestCase("http://192.168.1.20.example.com")]
        [TestCase("https://user:password@game.example.com")]
        [TestCase("https://game.example.com/?token=secret")]
        [TestCase("https://game.example.com/#other")]
        public void RejectsUnusableOrInsecureAddresses(string input)
        {
            Assert.That(OnlineSession.TryNormalizeServerUrl(input, out _), Is.False);
        }
    }
}
