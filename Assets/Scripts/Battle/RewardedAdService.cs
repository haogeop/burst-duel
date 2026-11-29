using System;
using System.Collections;
using UnityEngine;

namespace BurstDuel.Battle
{
    public interface IRewardedAdService
    {
        IEnumerator ShowRewardedVideo(Action<RewardedAdResult> completed);
    }

    public readonly struct RewardedAdResult
    {
        public RewardedAdResult(bool completed, string message, int errorCode = 0, int rewardCount = 1)
        {
            Completed = completed;
            Message = message;
            ErrorCode = errorCode;
            RewardCount = Mathf.Max(0, rewardCount);
        }

        public bool Completed { get; }
        public string Message { get; }
        public int ErrorCode { get; }
        public int RewardCount { get; }

        public static RewardedAdResult Success(int rewardCount = 1)
        {
            return new RewardedAdResult(true, string.Empty, 0, rewardCount);
        }

        public static RewardedAdResult Failed(string message, int errorCode = 0)
        {
            return new RewardedAdResult(false, message, errorCode, 0);
        }
    }

    public static class RewardedAdServiceFactory
    {
        public static IRewardedAdService Create(RewardedAdServiceConfig config)
        {
            RewardedAdServiceConfig safeConfig = config ?? new RewardedAdServiceConfig();

            if (safeConfig.mode == RewardedAdServiceMode.DouyinRewardedVideo)
            {
                return new DouyinRewardedAdService(safeConfig);
            }

            return new EditorMockRewardedAdService(safeConfig);
        }
    }

    public sealed class EditorMockRewardedAdService : IRewardedAdService
    {
        private readonly RewardedAdServiceConfig config;

        public EditorMockRewardedAdService(RewardedAdServiceConfig serviceConfig)
        {
            config = serviceConfig ?? new RewardedAdServiceConfig();
        }

        public IEnumerator ShowRewardedVideo(Action<RewardedAdResult> completed)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, config.editorMockDelaySeconds));
            completed?.Invoke(RewardedAdResult.Success());
        }
    }

    public sealed class DouyinRewardedAdService : IRewardedAdService
    {
        private readonly RewardedAdServiceConfig config;

        public DouyinRewardedAdService(RewardedAdServiceConfig serviceConfig)
        {
            config = serviceConfig ?? new RewardedAdServiceConfig();
        }

        public IEnumerator ShowRewardedVideo(Action<RewardedAdResult> completed)
        {
            if (string.IsNullOrWhiteSpace(config.rewardedVideoAdUnitId))
            {
                completed?.Invoke(RewardedAdResult.Failed("缺少激励视频广告位 ID"));
                yield break;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            bool callbackReceived = false;
            RewardedAdResult result = RewardedAdResult.Failed("广告未完成");

            try
            {
                TTSDK.TT.CreateRewardedVideoAd(
                    config.rewardedVideoAdUnitId.Trim(),
                    (isComplete, rewardCount) =>
                    {
                        callbackReceived = true;
                        result = isComplete
                            ? RewardedAdResult.Success(rewardCount)
                            : RewardedAdResult.Failed("广告未看完");
                    },
                    (errCode, errMsg) =>
                    {
                        callbackReceived = true;
                        result = RewardedAdResult.Failed(
                            string.IsNullOrEmpty(errMsg) ? "激励视频暂不可用" : errMsg,
                            errCode);
                    },
                    false,
                    Array.Empty<string>(),
                    0,
                    false);
            }
            catch (Exception exception)
            {
                completed?.Invoke(RewardedAdResult.Failed(exception.Message));
                yield break;
            }

            float deadline = Time.realtimeSinceStartup + Mathf.Max(3f, config.timeoutSeconds);
            while (!callbackReceived && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (!callbackReceived)
            {
                completed?.Invoke(RewardedAdResult.Failed("激励视频响应超时"));
                yield break;
            }

            completed?.Invoke(result);
#else
            completed?.Invoke(RewardedAdResult.Failed("当前不是抖音小游戏运行环境"));
            yield break;
#endif
        }
    }
}
