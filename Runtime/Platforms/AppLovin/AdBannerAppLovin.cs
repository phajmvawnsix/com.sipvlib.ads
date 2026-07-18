using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Debugging;
using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.AppLovin
{
    // Reuses the MaxSdk API — see AdsPlatformControllerAppLovin for why.
    public class AdBannerAppLovin : IBannerAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.AppLovin;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_APPLOVIN
        private bool _subscribed;
        private bool _created;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            SubscribeOnce();
            return await LoadAd();
        }

        private void SubscribeOnce()
        {
            if (_subscribed) return;
            _subscribed = true;

            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += (unitId, error) =>
            {
                if (unitId == _adUnitId) CustomLog.LogWarning($"AppLovin banner load failed: {error.Message}");
            };
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += (unitId, info) =>
            {
                if (unitId == _adUnitId) Revenue = info.Revenue;
            };
        }

        public async UniTask<bool> LoadAd()
        {
            _isReady = false;
            var tcs = new UniTaskCompletionSource<bool>();

            if (!_created)
            {
                MaxSdk.CreateBanner(_adUnitId, MaxSdkBase.BannerPosition.BottomCenter);
                _created = true;
            }

            void OnLoaded(string unitId, MaxSdkBase.AdInfo info)
            {
                if (unitId != _adUnitId) return;
                MaxSdkCallbacks.Banner.OnAdLoadedEvent -= OnLoaded;
                MaxSdkCallbacks.Banner.OnAdLoadFailedEvent -= OnLoadFailed;
                _isReady = true;
                tcs.TrySetResult(true);
            }

            void OnLoadFailed(string unitId, MaxSdkBase.ErrorInfo error)
            {
                if (unitId != _adUnitId) return;
                MaxSdkCallbacks.Banner.OnAdLoadedEvent -= OnLoaded;
                MaxSdkCallbacks.Banner.OnAdLoadFailedEvent -= OnLoadFailed;
                tcs.TrySetResult(false);
            }

            MaxSdkCallbacks.Banner.OnAdLoadedEvent += OnLoaded;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += OnLoadFailed;
            MaxSdk.LoadBanner(_adUnitId);
            return await tcs.Task;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Passive;
        public bool IsAdReady() => _isReady;

        public void ShowAd(string id, TextAnchor anchor, Vector2 position, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            if (!_isReady)
            {
                onDisplayFailed?.Invoke("Ad not ready");
                return;
            }

            MaxSdk.UpdateBannerPosition(_adUnitId, ToBannerPosition(anchor));
            MaxSdk.ShowBanner(_adUnitId);
            onDisplayed?.Invoke();
        }

        public long GetShowDuration() => 0; // Banner ads are persistent

        public void HideAd() => MaxSdk.HideBanner(_adUnitId);

        public void DestroyAd()
        {
            if (_created) MaxSdk.DestroyBanner(_adUnitId);
            _created = false;
            _isReady = false;
        }

        private static MaxSdkBase.BannerPosition ToBannerPosition(TextAnchor anchor) => anchor switch
        {
            TextAnchor.UpperLeft => MaxSdkBase.BannerPosition.TopLeft,
            TextAnchor.UpperCenter => MaxSdkBase.BannerPosition.TopCenter,
            TextAnchor.UpperRight => MaxSdkBase.BannerPosition.TopRight,
            TextAnchor.MiddleLeft => MaxSdkBase.BannerPosition.CenterLeft,
            TextAnchor.MiddleCenter => MaxSdkBase.BannerPosition.Centered,
            TextAnchor.MiddleRight => MaxSdkBase.BannerPosition.CenterRight,
            TextAnchor.LowerLeft => MaxSdkBase.BannerPosition.BottomLeft,
            TextAnchor.LowerCenter => MaxSdkBase.BannerPosition.BottomCenter,
            TextAnchor.LowerRight => MaxSdkBase.BannerPosition.BottomRight,
            _ => MaxSdkBase.BannerPosition.BottomCenter
        };
#else
        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            CustomLog.LogWarning("SIPV_ADS_APPLOVIN not defined — add it in Player Settings after confirming the MAX SDK is installed.");
            await UniTask.Delay(50);
            _isReady = true;
            return true;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Passive;

        public async UniTask<bool> LoadAd()
        {
            await UniTask.Delay(100);
            _isReady = true;
            return true;
        }

        public bool IsAdReady() => _isReady;

        public void ShowAd(string id, TextAnchor anchor, Vector2 position, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            onDisplayed?.Invoke();
        }

        public long GetShowDuration() => 0;
        public void HideAd() { }
        public void DestroyAd() { _isReady = false; }
#endif
    }
}
