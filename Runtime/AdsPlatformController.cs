using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using SiPVLib.Ads.Parameters;
using SiPVLib.Ads.Platforms;
using SiPVLib.AntiCheat;
using SiPVLib.Config;
using SiPVLib.Debugging;
using SiPVLib.UserData;
using SiPVLib.UserData.Utilities;
using SiPVLib.Utilities;

namespace SiPVLib.Ads
{
    public abstract class AdsPlatformController
    {
        protected Dictionary<AdsType, ConfigAdsType> _configs = new();
        protected Dictionary<AdsType, IAd> _adInstances = new();

        protected bool _isInitialized;
        protected string _initializeError;
        
        protected abstract AdsPlatform PlatformType { get; }

        // ── Initialization ───────────────────────────────────────────────────

        public async UniTask<bool> Initialize(params ConfigAdsType[] configArray)
        {
            if (configArray == null || configArray.Length == 0)
                return false;

            try
            {
                // Store configs
                foreach (var config in configArray)
                {
                    if (config != null)
                        _configs[config.AdsType] = config;
                }

                // Initialize SDK
                var initSuccess = await OnInitializeAsync();
                if (!initSuccess)
                    return false;

                // Initialize ad units
                await InitializeAdsUnitsAsync();

                _isInitialized = true;
                return true;
            }
            catch (Exception ex)
            {
                _initializeError = ex.Message;
                CustomLog.LogException(ex);
                return false;
            }
        }

        protected abstract UniTask<bool> OnInitializeAsync();

        protected virtual async UniTask InitializeAdsUnitsAsync()
        {
            var configPlatform = ConfigManager.GetAll<ConfigAdsPlatform>().FirstOrDefault(c => c.PlatformType == PlatformType);
            if (configPlatform == null)
            {
                CustomLog.LogError("ConfigAdsPlatform not found");
                return;
            }
            
            foreach (var kvp in _configs)
            {
                var adType = kvp.Key;
                var config = kvp.Value;

                var ad = CreateAdInstance(adType);
                if (ad == null)
                    continue;

                string adUnitId;

                switch (adType)
                {
                    case AdsType.Rewarded:
                        adUnitId = configPlatform.AdUnitRewarded;
                        break;
                    case AdsType.Banner:
                        adUnitId = configPlatform.AdUnitBanner;
                        break;
                    case AdsType.Interstitial:
                        adUnitId = configPlatform.AdUnitInterstitial;
                        break;
                    case AdsType.AppOpen:
                        adUnitId = configPlatform.AdUnitAppOpen;
                        break;
                    case AdsType.Native:
                        adUnitId = configPlatform.AdUnitNative;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                // Dispatch ad load start event
                DispatchAdLoadStarted(ad.GetPlatform(), ad.GetAdsGroup(), adType, adUnitId);

                var initSuccess = await ad.Initialize(config, adUnitId);
                if (initSuccess)
                {
                    _adInstances[adType] = ad;
                    
                    // Dispatch ad loaded successfully event
                    DispatchAdLoadSucceeded(ad.GetPlatform(), ad.GetAdsGroup(), adType, adUnitId);
                }
                else
                {
                    CustomLog.LogWarning($"Failed to initialize {adType} ad unit");
                    
                    // Dispatch ad load failed event
                    DispatchAdLoadFailed(ad.GetPlatform(), ad.GetAdsGroup(), adType, adUnitId, 
                        "Failed to initialize ad unit");
                }
            }
        }

        protected abstract IAd CreateAdInstance(AdsType adsType);

        // ── Show Logics ──────────────────────────────────────────────────────

        public void ShowRewardedAd(RewardedAdsShowParameters parameters)
        {
            if (!CanShowAd(AdsType.Rewarded, parameters.adsPlacement, out var ad))
                return;

            ShowAdInternal(ad, parameters);
        }

        public void ShowInterstitialAd(AdsShowParameters parameters)
        {
            if (!CanShowAd(AdsType.Interstitial, parameters.adsPlacement, out var ad))
                return;

            ShowAdInternal(ad, parameters);
        }

        public void ShowAppOpenAd(AdsShowParameters parameters)
        {
            if (!CanShowAd(AdsType.AppOpen, parameters.adsPlacement, out var ad))
                return;

            ShowAdInternal(ad, parameters);
        }

        public void ShowBannerAd(BannerAdsShowParameters parameters)
        {
            if (!CanShowAd(AdsType.Banner, parameters.adsPlacement, out var ad))
                return;

            ShowAdInternal(ad, parameters);
        }

        public void ShowNativeAd(NativeAdsShowParameters parameters)
        {
            if (!CanShowAd(AdsType.Native, parameters.adsPlacement, out var ad))
                return;

            ShowAdInternal(ad, parameters);
        }

        protected virtual void ShowAdInternal(IAd ad, AdsShowParameters parameters)
        {
            if (!ad.IsAdReady())
            {
                var failedEvent = new AdsEventFailed(
                    ad.GetPlatform(), ad.GetAdsGroup(), GetAdsTypeFromAd(ad),
                    "", AdsEventType.DisplayFail, -1, "Ad not ready"
                );
                parameters.onDisplayFailed?.Invoke(failedEvent);
                AdsManager.DispatchAdsDisplayFailed(failedEvent);
                return;
            }

            if (ad is IRewardedAd && IntegrityChecker.IsCompromised)
            {
                var failedEvent = new AdsEventFailed(
                    ad.GetPlatform(), ad.GetAdsGroup(), GetAdsTypeFromAd(ad),
                    "", AdsEventType.DisplayFail, -1, "Device integrity compromised, reward blocked"
                );
                parameters.onDisplayFailed?.Invoke(failedEvent);
                AdsManager.DispatchAdsDisplayFailed(failedEvent);
                return;
            }

            // Record ad show time
            var now = GetTrustedUtcSeconds();
            UserDataManager.Instance.Set(AdsManager.LastAdsWatchedTimePrefix + parameters.adsPlacement, now);
            UserDataManager.Instance.Set(AdsManager.LastAdsTypeWatchedTimePrefix + GetAdsTypeFromAd(ad), now);

            // Show the ad with callbacks
            ShowAdWithCallbacks(ad, parameters);
        }

        // Uses server-trusted time when available so cooldown/rate-limit checks can't be
        // bypassed by changing the device clock; falls back to the device clock only if
        // GameTime hasn't finished its first fetch yet.
        private static long GetTrustedUtcSeconds()
        {
            var utcNow = GameTime.IsInitialized ? GameTime.UtcNow : DateTime.UtcNow;
            if (!GameTime.IsInitialized)
                CustomLog.LogWarning("GameTime not initialized, falling back to device clock for ads cooldown");

            return utcNow.Ticks / 10000000;
        }

        protected abstract void ShowAdWithCallbacks(IAd ad, AdsShowParameters parameters);

        // ── Hide Logics ──────────────────────────────────────────────────────

        public void HideBannerAd()
        {
            if (!_adInstances.TryGetValue(AdsType.Banner, out var ad))
                return;

            ad.HideAd();
        }

        public void HideNativeAd()
        {
            if (!_adInstances.TryGetValue(AdsType.Native, out var ad))
                return;

            ad.HideAd();
        }

        // ── Event Dispatching ────────────────────────────────────────────────

        protected void DispatchAdLoadStarted(AdsPlatform platform, AdsGroup group, AdsType type, string adsUnitId)
        {
            AdsManager.DispatchAdsAdLoaded(new AdsEvent(platform, group, type, adsUnitId, AdsEventType.Load));
        }

        protected void DispatchAdLoadSucceeded(AdsPlatform platform, AdsGroup group, AdsType type, string adsUnitId)
        {
            AdsManager.DispatchAdsAdLoaded(new AdsEvent(platform, group, type, adsUnitId, AdsEventType.LoadSuccess));
        }

        protected void DispatchAdLoadFailed(AdsPlatform platform, AdsGroup group, AdsType type, string adsUnitId, string message)
        {
            AdsManager.DispatchAdsAdLoadFailed(new AdsEventFailed(
                platform, group, type, adsUnitId, AdsEventType.LoadFail, -1, message
            ));
        }

        // ── Validation ───────────────────────────────────────────────────────

        protected bool CanShowAd(AdsType adsType, string placement, out IAd ad)
        {
            ad = null;

            // Check if ad instance exists and is ready
            if (!_adInstances.TryGetValue(adsType, out ad) || ad == null)
            {
                CustomLog.LogWarning($"No ad instance for {adsType}");
                return false;
            }

            if (!ad.IsAdReady())
            {
                CustomLog.LogWarning($"{adsType} ad is not ready");
                return false;
            }

            // Check if config exists
            if (!_configs.TryGetValue(adsType, out var config) || config == null)
            {
                CustomLog.LogWarning($"No config for {adsType}");
                return false;
            }

            // Check max amount
            if (config.ReachedMaxAmount())
            {
                CustomLog.Log($"Reached max amount for {adsType}");
                return false;
            }

            // Check interval/cooldown
            var lastWatchedKey = AdsManager.LastAdsTypeWatchedTimePrefix + adsType;
            var lastWatchedTicks = UserDataManager.Instance.Get<long>(lastWatchedKey);
            if (lastWatchedTicks > 0)
            {
                var elapsed = GetTrustedUtcSeconds() - lastWatchedTicks;
                if (elapsed < config.Interval)
                {
                    CustomLog.Log($"{adsType} is in cooldown. Remaining: {config.Interval - elapsed}s");
                    return false;
                }
            }

            // Check unlock conditions
            if (!config.UnlockConditions.IsMet())
            {
                CustomLog.Log($"Unlock conditions not met for {adsType}");
                return false;
            }

            return true;
        }

        protected ConfigAdsType GetConfig(AdsType adsType) 
            => _configs.TryGetValue(adsType, out var config) ? config : null;

        internal AdsType GetAdsTypeFromAd(IAd ad)
        {
            return ad switch
            {
                IRewardedAd => AdsType.Rewarded,
                IInterstitialAd => AdsType.Interstitial,
                IAppOpenAd => AdsType.AppOpen,
                IBannerAd when ad is not INativeAd => AdsType.Banner,
                INativeAd => AdsType.Native,
                _ => AdsType.Rewarded
            };
        }

        // ── Cleanup ──────────────────────────────────────────────────────────

        public virtual void Cleanup()
        {
            foreach (var ad in _adInstances.Values)
                ad?.DestroyAd();

            _adInstances.Clear();
            _configs.Clear();
        }
    }
}

