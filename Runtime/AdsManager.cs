using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using SiPVLib.Ads.Parameters;
using SiPVLib.Ads.Platforms.AdMob;
using SiPVLib.Ads.Platforms.AppLovin;
using SiPVLib.Ads.Platforms.Max;
using SiPVLib.Ads.Platforms.UnityAds;
using SiPVLib.Config;
using SiPVLib.Debugging;
using SiPVLib.Event;
using SiPVLib.Utilities;
using UnityEngine;

namespace SiPVLib.Ads
{
    public class AdsManager : MonoSingleton<AdsManager>
    {
        public const string LastAdsWatchedTimePrefix = "ads.lastwatchedtime.";
        public const string LastAdsTypeWatchedTimePrefix = "ads.type.lastwatchedtime.";
        public const string AdsTypeDailyCounterPrefix = "ads.type.counter.daily.";

        public const string EventAdsInitialized = "Ads.Initialized";
        public const string EventAdsInitializeFailed = "Ads.InitializeFailed";
        public const string EventAdsAdLoaded = "Ads.AdLoaded";
        public const string EventAdsAdLoadFailed = "Ads.AdLoadFailed";
        public const string EventAdsDisplayed = "Ads.Displayed";
        public const string EventAdsDisplayFailed = "Ads.DisplayFailed";
        public const string EventAdsClose = "Ads.Close";
        public const string EventAdsRewarded = "Ads.Rewarded";
        public const string EventAdsPaid = "Ads.Paid";

        [SerializeField] private AdsPlatform _preferredPlatform = AdsPlatform.AdMob;
        [SerializeField] private bool _enableLogging;

        private Dictionary<AdsPlatform, AdsPlatformController> _platformControllers = new();
        private AdsPlatformController _activePlatformController;
        private bool _isInitialized;
        private string _initError;

        // ── Initialization ───────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            InitializeAsync().Forget();
        }

        private async UniTaskVoid InitializeAsync()
        {
            var result = await Init();
            if (!result && _enableLogging)
                CustomLog.LogWarning($"AdsManager initialization failed: {_initError}");
        }

        public async UniTask<bool> Init(Action onSuccess = null, Action<string> onError = null)
        {
            if (_isInitialized)
            {
                onSuccess?.Invoke();
                return true;
            }

            try
            {
                // Load ads configs from ConfigManager
                var adsConfigs = ConfigManager.GetAll<ConfigAdsType>();
                if (adsConfigs == null || adsConfigs.Length == 0)
                {
                    _initError = "No ConfigAdsType found in ConfigManager";
                    if (_enableLogging) CustomLog.LogWarning(_initError);
                    
                    // Dispatch initialization failed event
                    DispatchAdsInitializeFailed(new AdsEventFailed(
                        AdsPlatform.None, AdsGroup.Passive, AdsType.Rewarded, "", 
                        AdsEventType.DisplayFail, -1, _initError
                    ));
                    
                    onError?.Invoke(_initError);
                    return false;
                }

                // Group configs by platform
                var configsByPlatform = GroupConfigsByPlatform(adsConfigs);

                // Initialize platform controllers
                foreach (var kvp in configsByPlatform)
                {
                    var platform = kvp.Key;
                    var configs = kvp.Value.ToArray();

                    if (!TryCreatePlatformController(platform, out var controller))
                        continue;

                    var initSuccess = await controller.Initialize(configs);
                    if (initSuccess)
                    {
                        _platformControllers[platform] = controller;
                        if (_activePlatformController == null || platform == _preferredPlatform)
                            _activePlatformController = controller;

                        if (_enableLogging)
                            CustomLog.Log($"Platform {platform} initialized successfully");
                        
                        // Dispatch platform initialized event
                        DispatchAdsInitialized(new AdsEvent(
                            platform, AdsGroup.Passive, AdsType.Rewarded, "", AdsEventType.DisplaySuccess
                        ));
                    }
                    else if (_enableLogging)
                    {
                        CustomLog.LogWarning($"Failed to initialize platform {platform}");
                        
                        // Dispatch platform initialization failed event
                        DispatchAdsInitializeFailed(new AdsEventFailed(
                            platform, AdsGroup.Passive, AdsType.Rewarded, "", 
                            AdsEventType.DisplayFail, -1, $"Failed to initialize platform {platform}"
                        ));
                    }
                }

                if (_activePlatformController == null)
                {
                    _initError = "No platform controller was successfully initialized";
                    if (_enableLogging) CustomLog.LogWarning(_initError);
                    
                    // Dispatch initialization failed event
                    DispatchAdsInitializeFailed(new AdsEventFailed(
                        AdsPlatform.None, AdsGroup.Passive, AdsType.Rewarded, "", 
                        AdsEventType.DisplayFail, -1, _initError
                    ));
                    
                    onError?.Invoke(_initError);
                    return false;
                }

                _isInitialized = true;
                onSuccess?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                _initError = ex.Message;
                if (_enableLogging) CustomLog.LogException(ex);
                
                // Dispatch initialization failed event
                DispatchAdsInitializeFailed(new AdsEventFailed(
                    AdsPlatform.None, AdsGroup.Passive, AdsType.Rewarded, "", 
                    AdsEventType.DisplayFail, -1, ex.Message
                ));
                
                onError?.Invoke(_initError);
                return false;
            }
        }

        // ── Public API ───────────────────────────────────────────────────────

        public void ShowRewardedAd(RewardedAdsShowParameters parameters)
        {
            if (!ValidateInitialization()) return;
            _activePlatformController.ShowRewardedAd(parameters);
        }

        public void ShowInterstitialAd(AdsShowParameters parameters)
        {
            if (!ValidateInitialization()) return;
            _activePlatformController.ShowInterstitialAd(parameters);
        }

        public void ShowAppOpenAd(AdsShowParameters parameters)
        {
            if (!ValidateInitialization()) return;
            _activePlatformController.ShowAppOpenAd(parameters);
        }

        public void ShowBannerAd(BannerAdsShowParameters parameters)
        {
            if (!ValidateInitialization()) return;
            _activePlatformController.ShowBannerAd(parameters);
        }

        public void ShowNativeAd(NativeAdsShowParameters parameters)
        {
            if (!ValidateInitialization()) return;
            _activePlatformController.ShowNativeAd(parameters);
        }

        public void HideBannerAd()
        {
            if (!ValidateInitialization()) return;
            _activePlatformController.HideBannerAd();
        }

        public void HideNativeAd()
        {
            if (!ValidateInitialization()) return;
            _activePlatformController.HideNativeAd();
        }

        public AdsPlatformController GetPlatformController(AdsPlatform platform) 
            => _platformControllers.TryGetValue(platform, out var controller) ? controller : null;

        public bool IsInitialized => _isInitialized;

        // ── Internal Helpers ────────────────────────────────────────────────

        private bool ValidateInitialization()
        {
            if (_isInitialized) return true;
            if (_enableLogging) CustomLog.LogWarning("AdsManager is not initialized");
            return false;
        }

        private Dictionary<AdsPlatform, List<ConfigAdsType>> GroupConfigsByPlatform(ConfigAdsType[] configs)
        {
            var result = new Dictionary<AdsPlatform, List<ConfigAdsType>>();
            foreach (var config in configs)
            {
                if (config.Platform == AdsPlatform.None)
                    continue;

                if (!result.TryGetValue(config.Platform, out var list))
                {
                    list = new List<ConfigAdsType>();
                    result[config.Platform] = list;
                }
                list.Add(config);
            }
            return result;
        }

        private bool TryCreatePlatformController(AdsPlatform platform, out AdsPlatformController controller)
        {
            controller = platform switch
            {
                AdsPlatform.AdMob => new AdsPlatformControllerAdMob(),
                AdsPlatform.Max => new AdsPlatformControllerMax(),
                AdsPlatform.UnityAds => new AdsPlatformControllerUnityAds(),
                AdsPlatform.AppLovin => new AdsPlatformControllerAppLovin(),
                _ => null
            };

            if (controller == null && _enableLogging)
                CustomLog.LogWarning($"No controller implementation found for platform {platform}");

            return controller != null;
        }

        // ── Event Dispatching ───────────────────────────────────────────────

        internal static void DispatchAdsInitialized(AdsEvent adsEvent)
        {
            EventManager.Invoke(EventAdsInitialized, adsEvent);
        }

        internal static void DispatchAdsInitializeFailed(AdsEventFailed adsEvent)
        {
            EventManager.Invoke(EventAdsInitializeFailed, adsEvent);
        }

        internal static void DispatchAdsAdLoaded(AdsEvent adsEvent)
        {
            EventManager.Invoke(EventAdsAdLoaded, adsEvent);
        }

        internal static void DispatchAdsAdLoadFailed(AdsEventFailed adsEvent)
        {
            EventManager.Invoke(EventAdsAdLoadFailed, adsEvent);
        }

        internal static void DispatchAdsDisplayed(AdsEvent adsEvent)
        {
            EventManager.Invoke(EventAdsDisplayed, adsEvent);
        }

        internal static void DispatchAdsDisplayFailed(AdsEventFailed adsEvent)
        {
            EventManager.Invoke(EventAdsDisplayFailed, adsEvent);
        }

        internal static void DispatchAdsClose(AdsEvent adsEvent)
        {
            EventManager.Invoke(EventAdsClose, adsEvent);
        }

        internal static void DispatchAdsRewarded(AdsEventRewarded adsEvent)
        {
            EventManager.Invoke(EventAdsRewarded, adsEvent);
        }

        internal static void DispatchAdsPaid(AdsEventPaid adsEvent)
        {
            EventManager.Invoke(EventAdsPaid, adsEvent);
        }

        // ── Lifecycle ───────────────────────────────────────────────────────

        protected override void OnDestroy()
        {
            foreach (var controller in _platformControllers.Values)
                controller?.Cleanup();

            base.OnDestroy();
        }
    }
}


