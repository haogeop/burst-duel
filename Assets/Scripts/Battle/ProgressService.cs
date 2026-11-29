using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BurstDuel.Battle
{
    public interface IProgressService
    {
        PrototypePlayerProgress LoadProgress(PrototypePlayerProgress fallback);
        void SaveProgress(PrototypePlayerProgress progress);
    }

    [Serializable]
    public sealed class PrototypePlayerProgressSaveData
    {
        public int version = 1;
        public PrototypePlayerProgress progress = new PrototypePlayerProgress();
    }

    [Serializable]
    public sealed class ProgressApiSaveResponse
    {
        public bool success;
        public string error;
        public PrototypePlayerProgressSaveData data;
    }

    [Serializable]
    public sealed class ProgressApiRewardClaimRequest
    {
        public string rewardType = "battle_item_bundle";
        public string placementId = "prototype-home";
    }

    [Serializable]
    public sealed class ProgressApiRewardClaimResponse
    {
        public bool success;
        public string error;
        public ProgressApiRewardClaimData data;
    }

    [Serializable]
    public sealed class ProgressApiRewardClaimData
    {
        public PrototypePlayerProgressSaveData save;
    }

    public sealed class LocalJsonProgressService : IProgressService
    {
        private const string SaveFileName = "burst-duel-prototype-progress.json";

        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public PrototypePlayerProgress LoadProgress(PrototypePlayerProgress fallback)
        {
            PrototypePlayerProgress fallbackProgress = PrototypeProgressSanitizer.Normalize(fallback);

            if (!File.Exists(SavePath))
            {
                return fallbackProgress;
            }

            try
            {
                string json = File.ReadAllText(SavePath);
                PrototypePlayerProgressSaveData saveData = JsonUtility.FromJson<PrototypePlayerProgressSaveData>(json);
                return PrototypeProgressSanitizer.Normalize(saveData?.progress, fallbackProgress);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to load local progress save: {exception.Message}");
                return fallbackProgress;
            }
        }

        public void SaveProgress(PrototypePlayerProgress progress)
        {
            try
            {
                string directory = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                PrototypePlayerProgressSaveData saveData = new PrototypePlayerProgressSaveData
                {
                    version = 1,
                    progress = PrototypeProgressSanitizer.Normalize(progress),
                };

                File.WriteAllText(SavePath, JsonUtility.ToJson(saveData, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to save local progress: {exception.Message}");
            }
        }
    }

    public sealed class HttpProgressSyncService
    {
        private readonly ProgressServiceConfig config;
        private bool douyinSessionReady;

        public HttpProgressSyncService(ProgressServiceConfig serviceConfig)
        {
            config = serviceConfig;
        }

        public bool IsEnabled =>
            config != null
            && config.mode == ProgressServiceMode.LocalJsonWithHttpSync
            && HasTransportConfig;

        private bool UsesDouyinCloud =>
            config != null && config.transport == ProgressApiTransport.DouyinCloudCallContainer;

        private bool HasTransportConfig =>
            UsesDouyinCloud
                ? !string.IsNullOrWhiteSpace(config.douyinCloudEnvId)
                  && !string.IsNullOrWhiteSpace(config.douyinCloudServiceId)
                : !string.IsNullOrWhiteSpace(config.apiBaseUrl);

        public IEnumerator LoadProgress(
            PrototypePlayerProgress fallback,
            Action<PrototypePlayerProgress, bool, string> completed)
        {
            if (!IsEnabled)
            {
                completed?.Invoke(PrototypeProgressSanitizer.Normalize(fallback), false, "HTTP sync disabled.");
                yield break;
            }

            string responseJson = string.Empty;
            bool requestSucceeded = false;
            string requestError = string.Empty;

            yield return SendApiRequest(
                UnityWebRequest.kHttpVerbGET,
                "save",
                null,
                (body, success, error) =>
                {
                    responseJson = body;
                    requestSucceeded = success;
                    requestError = error;
                });

            if (!requestSucceeded)
            {
                Debug.LogWarning($"Failed to load cloud progress: {requestError}");
                completed?.Invoke(PrototypeProgressSanitizer.Normalize(fallback), false, requestError);
                yield break;
            }

            ProgressApiSaveResponse response = JsonUtility.FromJson<ProgressApiSaveResponse>(responseJson);
            if (response == null || !response.success || response.data == null)
            {
                string error = string.IsNullOrEmpty(response?.error) ? "Invalid save response." : response.error;
                Debug.LogWarning($"Failed to parse cloud progress: {error}");
                completed?.Invoke(PrototypeProgressSanitizer.Normalize(fallback), false, error);
                yield break;
            }

            completed?.Invoke(
                PrototypeProgressSanitizer.Normalize(response.data.progress, fallback),
                true,
                string.Empty);
        }

        public IEnumerator SaveProgress(PrototypePlayerProgress progress)
        {
            if (!IsEnabled) yield break;

            PrototypePlayerProgressSaveData saveData = new PrototypePlayerProgressSaveData
            {
                version = 1,
                progress = PrototypeProgressSanitizer.Normalize(progress),
            };

            string json = JsonUtility.ToJson(saveData);
            bool requestSucceeded = false;
            string requestError = string.Empty;

            yield return SendApiRequest(
                UnityWebRequest.kHttpVerbPUT,
                "save",
                json,
                (_, success, error) =>
                {
                    requestSucceeded = success;
                    requestError = error;
                });

            if (!requestSucceeded)
            {
                Debug.LogWarning($"Failed to save cloud progress: {requestError}");
            }
        }

        public IEnumerator ClaimAdReward(
            string placementId,
            Action<PrototypePlayerProgress, bool, string> completed)
        {
            if (!IsEnabled)
            {
                completed?.Invoke(null, false, "HTTP sync disabled.");
                yield break;
            }

            ProgressApiRewardClaimRequest claimRequest = new ProgressApiRewardClaimRequest
            {
                rewardType = "battle_item_bundle",
                placementId = string.IsNullOrWhiteSpace(placementId) ? "prototype-home" : placementId,
            };

            string json = JsonUtility.ToJson(claimRequest);
            string responseJson = string.Empty;
            bool requestSucceeded = false;
            string requestError = string.Empty;

            yield return SendApiRequest(
                UnityWebRequest.kHttpVerbPOST,
                "ads/reward/claim",
                json,
                (body, success, error) =>
                {
                    responseJson = body;
                    requestSucceeded = success;
                    requestError = error;
                });

            if (!requestSucceeded)
            {
                Debug.LogWarning($"Failed to claim ad reward: {requestError}");
                completed?.Invoke(null, false, requestError);
                yield break;
            }

            ProgressApiRewardClaimResponse response = JsonUtility.FromJson<ProgressApiRewardClaimResponse>(responseJson);
            PrototypePlayerProgress claimedProgress = response?.data?.save?.progress;
            if (response == null || !response.success || claimedProgress == null)
            {
                string error = string.IsNullOrEmpty(response?.error) ? "Invalid ad reward response." : response.error;
                Debug.LogWarning($"Failed to parse ad reward claim: {error}");
                completed?.Invoke(null, false, error);
                yield break;
            }

            completed?.Invoke(PrototypeProgressSanitizer.Normalize(claimedProgress), true, string.Empty);
        }

        private void ConfigureRequest(UnityWebRequest request)
        {
            request.timeout = Mathf.Max(1, Mathf.CeilToInt(config.timeoutSeconds));
            request.SetRequestHeader("Accept", "application/json");

            if (!UsesDouyinCloud && !string.IsNullOrWhiteSpace(config.debugOpenId))
            {
                request.SetRequestHeader("X-Debug-OpenID", config.debugOpenId.Trim());
            }
        }

        private IEnumerator SendApiRequest(
            string method,
            string path,
            string bodyJson,
            Action<string, bool, string> completed)
        {
            if (!IsEnabled)
            {
                completed?.Invoke(string.Empty, false, "HTTP sync disabled.");
                yield break;
            }

            if (UsesDouyinCloud)
            {
                yield return SendDouyinCloudRequest(method, path, bodyJson, completed);
                yield break;
            }

            yield return SendUnityWebRequest(method, path, bodyJson, completed);
        }

        private IEnumerator SendUnityWebRequest(
            string method,
            string path,
            string bodyJson,
            Action<string, bool, string> completed)
        {
            using UnityWebRequest request = string.Equals(method, UnityWebRequest.kHttpVerbGET, StringComparison.OrdinalIgnoreCase)
                ? UnityWebRequest.Get(BuildUrl(path))
                : new UnityWebRequest(BuildUrl(path), method)
                {
                    uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(bodyJson ?? "{}")),
                    downloadHandler = new DownloadHandlerBuffer(),
                };

            ConfigureRequest(request);
            if (!string.Equals(method, UnityWebRequest.kHttpVerbGET, StringComparison.OrdinalIgnoreCase))
            {
                request.SetRequestHeader("Content-Type", "application/json");
            }

            yield return request.SendWebRequest();

            if (!IsSuccess(request))
            {
                completed?.Invoke(string.Empty, false, GetErrorMessage(request));
                yield break;
            }

            completed?.Invoke(request.downloadHandler.text, true, string.Empty);
        }

        private IEnumerator SendDouyinCloudRequest(
            string method,
            string path,
            string bodyJson,
            Action<string, bool, string> completed)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            bool sessionReady = false;
            string sessionError = string.Empty;
            yield return EnsureDouyinSession((success, error) =>
            {
                sessionReady = success;
                sessionError = error;
            });

            if (!sessionReady)
            {
                completed?.Invoke(string.Empty, false, sessionError);
                yield break;
            }

            bool callbackReceived = false;
            bool requestSucceeded = false;
            string responseJson = string.Empty;
            string requestError = string.Empty;

            try
            {
                StarkSDKSpace.StarkDouyinCloud.Options options = new StarkSDKSpace.StarkDouyinCloud.Options
                {
                    Method = method,
                    Data = bodyJson ?? "{}",
                };

                // TTSDK 6.9.4 still exposes the cloud container manager through the public legacy API.
#pragma warning disable CS0618
                StarkSDKSpace.StarkDouyinCloud douyinCloud = StarkSDKSpace.StarkSDK.API.GetStarkDouyinCloudManager();
#pragma warning restore CS0618
                douyinCloud.CallContainer(
                    config.douyinCloudEnvId.Trim(),
                    config.douyinCloudServiceId.Trim(),
                    BuildDouyinCloudPath(path),
                    options,
                    response =>
                    {
                        callbackReceived = true;
                        requestSucceeded = response != null && response.StatusCode >= 200 && response.StatusCode < 300;
                        responseJson = response?.Data ?? string.Empty;
                        requestError = requestSucceeded
                            ? string.Empty
                            : BuildDouyinCloudErrorMessage(response?.StatusCode ?? 0, response?.Data);
                    },
                    errorResponse =>
                    {
                        callbackReceived = true;
                        requestSucceeded = false;
                        requestError = BuildDouyinCloudErrorMessage(errorResponse?.StatusCode ?? 0, null);
                    });
            }
            catch (Exception exception)
            {
                completed?.Invoke(string.Empty, false, exception.Message);
                yield break;
            }

            float deadline = Time.realtimeSinceStartup + Mathf.Max(3f, config.timeoutSeconds);
            while (!callbackReceived && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (!callbackReceived)
            {
                completed?.Invoke(string.Empty, false, "抖音云请求超时");
                yield break;
            }

            completed?.Invoke(responseJson, requestSucceeded, requestError);
#else
            completed?.Invoke(string.Empty, false, "当前不是抖音小游戏运行环境");
            yield break;
#endif
        }

        private IEnumerator EnsureDouyinSession(Action<bool, string> completed)
        {
            if (douyinSessionReady)
            {
                completed?.Invoke(true, string.Empty);
                yield break;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            bool callbackReceived = false;
            bool success = false;
            string error = string.Empty;

            try
            {
                TTSDK.TT.CheckSession(
                    () =>
                    {
                        douyinSessionReady = true;
                        callbackReceived = true;
                        success = true;
                    },
                    _ =>
                    {
                        try
                        {
                            TTSDK.TT.Login(
                                (code, anonymousCode, isLogin) =>
                                {
                                    douyinSessionReady = true;
                                    callbackReceived = true;
                                    success = true;
                                },
                                errMsg =>
                                {
                                    callbackReceived = true;
                                    success = false;
                                    error = string.IsNullOrEmpty(errMsg) ? "抖音登录失败" : errMsg;
                                },
                                config.forceDouyinLogin);
                        }
                        catch (Exception exception)
                        {
                            callbackReceived = true;
                            success = false;
                            error = exception.Message;
                        }
                    });
            }
            catch (Exception exception)
            {
                completed?.Invoke(false, exception.Message);
                yield break;
            }

            float deadline = Time.realtimeSinceStartup + Mathf.Max(3f, config.timeoutSeconds);
            while (!callbackReceived && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (!callbackReceived)
            {
                completed?.Invoke(false, "抖音登录超时");
                yield break;
            }

            completed?.Invoke(success, error);
#else
            completed?.Invoke(false, "当前不是抖音小游戏运行环境");
            yield break;
#endif
        }

        private string BuildUrl(string path)
        {
            string baseUrl = config.apiBaseUrl.TrimEnd('/');
            string safePath = path.TrimStart('/');
            return $"{baseUrl}/{safePath}";
        }

        private string BuildDouyinCloudPath(string path)
        {
            string prefix = string.IsNullOrWhiteSpace(config.apiPathPrefix) ? "/api" : config.apiPathPrefix.Trim();
            if (!prefix.StartsWith("/"))
            {
                prefix = "/" + prefix;
            }

            return $"{prefix.TrimEnd('/')}/{path.TrimStart('/')}";
        }

        private static bool IsSuccess(UnityWebRequest request)
        {
            return request.result == UnityWebRequest.Result.Success
                && request.responseCode >= 200
                && request.responseCode < 300;
        }

        private static string GetErrorMessage(UnityWebRequest request)
        {
            if (!string.IsNullOrEmpty(request.error)) return request.error;
            return $"HTTP {request.responseCode}";
        }

        private static string BuildDouyinCloudErrorMessage(int statusCode, string body)
        {
            string status = statusCode > 0 ? $"HTTP {statusCode}" : "抖音云请求失败";
            return string.IsNullOrEmpty(body) ? status : $"{status}: {body}";
        }
    }

    public static class PrototypeProgressSanitizer
    {
        public static PrototypePlayerProgress Normalize(PrototypePlayerProgress source, PrototypePlayerProgress fallback = null)
        {
            PrototypePlayerProgress baseProgress = fallback ?? new PrototypePlayerProgress();
            PrototypePlayerProgress value = source ?? baseProgress;

            return new PrototypePlayerProgress
            {
                coins = Mathf.Max(0, value.coins),
                materials = Mathf.Max(0, value.materials),
                currentStage = Mathf.Max(1, value.currentStage),
                bestStage = Mathf.Max(Mathf.Max(1, value.bestStage), Mathf.Max(1, value.currentStage)),
                stageAttempts = Mathf.Max(0, value.stageAttempts),
                attackLevel = Mathf.Max(1, value.attackLevel),
                healthLevel = Mathf.Max(1, value.healthLevel),
                healPillCount = Mathf.Max(0, value.healPillCount),
                powerArrowCount = Mathf.Max(0, value.powerArrowCount),
                guardCharmCount = Mathf.Max(0, value.guardCharmCount),
            };
        }
    }
}
