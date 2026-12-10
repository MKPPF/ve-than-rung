using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TopDownGame.Save
{
    /// <summary>Transfers a versioned save without giving the game an Adafruit IO account key.</summary>
    public sealed class CloudSaveClient
    {
        public const int MaxSaveBytes = 128 * 1024;
        private const int MaxResponseBytes = 512 * 1024;

        [Serializable]
        public sealed class Record
        {
            public int version;
            public string revision;
            public string savedAtUtc;
            public string storage;

            public string StorageLabel => storage == "adafruit" ? "Adafruit IO" :
                storage == "file" ? "Docker cục bộ" : "máy chủ";
            public string snapshot;
        }

        private readonly string address;
        private readonly string token;

        private CloudSaveClient(Uri serviceAddress, string accessToken)
        {
            address = serviceAddress.AbsoluteUri.TrimEnd('/') + "/v1/save";
            token = accessToken;
        }

        public static bool TryCreate(string endpoint, string accessToken, out CloudSaveClient client)
        {
            client = null;
            if (!Uri.TryCreate(endpoint?.Trim(), UriKind.Absolute, out Uri serviceAddress) ||
                string.IsNullOrEmpty(serviceAddress.Host) ||
                !string.IsNullOrEmpty(serviceAddress.UserInfo) || !string.IsNullOrEmpty(serviceAddress.Query) ||
                !string.IsNullOrEmpty(serviceAddress.Fragment)) return false;

            bool allowedScheme = serviceAddress.Scheme == Uri.UriSchemeHttps;
#if UNITY_EDITOR || DEVELOPMENT_BUILD || TOPDOWN_LAN_BUILD
            allowedScheme |= serviceAddress.Scheme == Uri.UriSchemeHttp && serviceAddress.IsLoopback;
#endif
            string trimmedToken = accessToken?.Trim();
            if (!allowedScheme || trimmedToken == null || trimmedToken.Length != 64) return false;
            foreach (char character in trimmedToken)
                if (!Uri.IsHexDigit(character)) return false;

            client = new CloudSaveClient(serviceAddress, trimmedToken);
            return true;
        }

        public UnityWebRequest Download() => CreateRequest(UnityWebRequest.kHttpVerbGET);

        public UnityWebRequest Upload(string snapshot, Record current)
        {
            var request = CreateRequest(UnityWebRequest.kHttpVerbPUT);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(snapshot)) { contentType = "application/json" };
            request.SetRequestHeader(current == null ? "If-None-Match" : "If-Match", current?.revision ?? "*");
            return request;
        }

        private UnityWebRequest CreateRequest(string method)
        {
            var request = new UnityWebRequest(address, method, new BoundedDownload(), null)
            {
                timeout = 30,
                redirectLimit = 0
            };
            request.SetRequestHeader("Authorization", "Bearer " + token);
            return request;
        }

        public static bool TryRead(UnityWebRequest request, out Record record, out ProgressSnapshot snapshot)
        {
            record = null;
            snapshot = null;
            if (request.result != UnityWebRequest.Result.Success) return false;

            Record candidate;
            try { candidate = JsonUtility.FromJson<Record>(request.downloadHandler.text); }
            catch (ArgumentException) { return false; }
            if (candidate == null || candidate.version != 1 ||
                string.IsNullOrEmpty(candidate.revision) || candidate.revision.Length != 38 ||
                candidate.revision[0] != '"' || candidate.revision[37] != '"' ||
                !Guid.TryParseExact(candidate.revision.Substring(1, 36), "D", out _) ||
                !DateTimeOffset.TryParse(candidate.savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _) ||
                candidate.snapshot == null || Encoding.UTF8.GetByteCount(candidate.snapshot) > MaxSaveBytes ||
                !ProgressSnapshot.TryDeserialize(candidate.snapshot, out snapshot)) return false;
            record = candidate;
            return true;
        }

        private sealed class BoundedDownload : DownloadHandlerScript
        {
            private readonly MemoryStream body = new MemoryStream();

            public BoundedDownload() : base(new byte[8192]) { }

            protected override bool ReceiveData(byte[] data, int dataLength)
            {
                if (dataLength == 0) return true;
                if (data == null || body.Length + dataLength > MaxResponseBytes) return false;
                body.Write(data, 0, dataLength);
                return true;
            }

            protected override string GetText() => Encoding.UTF8.GetString(body.GetBuffer(), 0, (int)body.Length);
        }
    }
}
