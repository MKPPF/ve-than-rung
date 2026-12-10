using System.Collections;
using NUnit.Framework;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Save;
using UnityEngine;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    public sealed partial class SaveRecoveryFlowTests
    {
        [UnityTest]
        public IEnumerator CloudRestoreRejectsStaleAndInvalidSavesAndKeepsPreviousProgress()
        {
            string original = Progress.LocalSaveRevision;
            Assert.That(ProgressSnapshot.TryDeserialize(original, out ProgressSnapshot snapshot), Is.True);
            snapshot.gold += 600;
            string remote = JsonUtility.ToJson(snapshot);

            Assert.That(Progress.TryRestoreCloudSave("{}", original), Is.False);
            Assert.That(Progress.TryRestoreCloudSave(remote, "stale revision"), Is.False);
            Assert.That(Progress.LocalSaveRevision, Is.EqualTo(original));
            Assert.That(Progress.TryRestoreCloudSave(remote, original), Is.True);
            Assert.That(Progress.Gold, Is.EqualTo(snapshot.gold));
            Assert.That(PlayerPrefs.GetString(Key + ".Backup"), Is.EqualTo(original));
            Assert.That(Progress.LoadProgress(), Is.True);
            Assert.That(Progress.Gold, Is.EqualTo(snapshot.gold));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CloudMenuUploadsAndRestoresWhenTestServiceIsConfigured()
        {
            string endpoint = System.Environment.GetEnvironmentVariable("CLOUD_TEST_ENDPOINT");
            string token = System.Environment.GetEnvironmentVariable("CLOUD_TEST_TOKEN");
            if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(token))
                Assert.Ignore("Set CLOUD_TEST_ENDPOINT and CLOUD_TEST_TOKEN for a disposable service.");

            string endpointKey = GamePreferences.Key("TopDownGame.CloudSave.Endpoint");
            records[endpointKey] = (PlayerPrefs.HasKey(endpointKey), PlayerPrefs.GetString(endpointKey));
            int savedGold = Progress.Gold;
            Button("CloudSaveButton").onClick.Invoke();
            GameObject.Find("CloudEndpoint").GetComponent<TMP_InputField>().text = endpoint;
            GameObject.Find("CloudToken").GetComponent<TMP_InputField>().text = token;
            Button("UploadCloudSave").onClick.Invoke();
            yield return AwaitCloudUi(true);
            if (GameObject.Find("ConfirmCloudSave") != null)
            {
                Button("ConfirmCloudSave").onClick.Invoke();
                yield return AwaitCloudUi(false);
            }

            Progress.AddGold(137);
            Progress.SaveProgress();
            string beforeRestore = Progress.LocalSaveRevision;
            Button("DownloadCloudSave").onClick.Invoke();
            yield return AwaitCloudUi(true);
            Assert.That(Progress.Gold, Is.EqualTo(savedGold + 137));
            GameObject.Find("CloudToken").GetComponent<TMP_InputField>().text = string.Empty;
            Button("ConfirmCloudSave").onClick.Invoke();
            Assert.That(Progress.Gold, Is.EqualTo(savedGold));
            Assert.That(PlayerPrefs.GetString(Key + ".Backup"), Is.EqualTo(beforeRestore));
            Button("CloseDialog").onClick.Invoke();
            Assert.That(Button("ContinueButton").interactable, Is.True);
        }

        private static IEnumerator AwaitCloudUi(bool allowConfirmation)
        {
            var status = GameObject.Find("CloudStatus").GetComponent<TMP_Text>();
            float deadline = Time.realtimeSinceStartup + 34f;
            do
            {
                if (allowConfirmation && GameObject.Find("ConfirmCloudSave") != null) yield break;
                if (status.text.StartsWith("Đã lưu tiến trình lên ") ||
                    status.text.Contains("trùng với bản trên máy chủ")) yield break;
                if (Button("UploadCloudSave").interactable)
                    Assert.Fail(status.text);
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.Fail(status.text);
        }
    }
}
