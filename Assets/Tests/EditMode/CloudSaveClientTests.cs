using System;
using System.Collections;
using NUnit.Framework;
using TopDownGame.Save;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.EditMode
{
    /// <summary>Checks that Unity and the HTTP service agree on snapshots and revision headers.</summary>
    public sealed class CloudSaveClientTests
    {
        [UnityTest]
        public IEnumerator UnityClientReadsAndWritesSnapshotsWhenTestServiceIsConfigured()
        {
            string address = Environment.GetEnvironmentVariable("CLOUD_TEST_ENDPOINT");
            string token = Environment.GetEnvironmentVariable("CLOUD_TEST_TOKEN");
            if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(token))
                Assert.Ignore("Set CLOUD_TEST_ENDPOINT and CLOUD_TEST_TOKEN for a disposable service.");

            Assert.That(CloudSaveClient.TryCreate(address, token, out CloudSaveClient client), Is.True);
            CloudSaveClient.Record prior = null;
            using (UnityWebRequest read = client.Download())
            {
                var operation = read.SendWebRequest();
                while (!operation.isDone) yield return null;
                if (read.responseCode != 404)
                    Assert.That(CloudSaveClient.TryRead(read, out prior, out _), Is.True, read.error);
            }

            const string example = "{\"currentMap\":\"Lobby\",\"maxHealth\":100,\"currentHealth\":84,\"currentMana\":50," +
                "\"gold\":4522,\"baseDamage\":12,\"armor\":0,\"cooldownRate\":1,\"playerLevel\":6}";
            string revision;
            using (UnityWebRequest write = client.Upload(example, prior))
            {
                var operation = write.SendWebRequest();
                while (!operation.isDone) yield return null;
                Assert.That(CloudSaveClient.TryRead(write, out var written, out var saved), Is.True, write.error);
                Assert.That(saved.gold, Is.EqualTo(4522));
                revision = written.revision;
            }

            using (UnityWebRequest read = client.Download())
            {
                var operation = read.SendWebRequest();
                while (!operation.isDone) yield return null;
                Assert.That(CloudSaveClient.TryRead(read, out var restored, out var snapshot), Is.True, read.error);
                Assert.That(restored.revision, Is.EqualTo(revision));
                Assert.That(snapshot.playerLevel, Is.EqualTo(6));
                Assert.That(snapshot.gold, Is.EqualTo(4522));
            }
        }
    }
}
