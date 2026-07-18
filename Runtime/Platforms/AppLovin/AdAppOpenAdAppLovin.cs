using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Debugging;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.AppLovin
{
    // Reuses the MaxSdk API — see AdsPlatformControllerAppLovin for why.
    // AppLovin MAX has no dedicated app-open ad format — loaded/shown as an interstitial.
    public class AdAppOpenAdAppLovin : IAppOpenAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.AppLovin;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_APPLOVIN
        private UnityAction _onDisplayed;
        private UnityAction _onClosed;
        private UnityAction<string> _onFailed;
        private UnityAction<string, double> _onPaid;
        private bool _subscribed;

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

            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += (unitId, _) =>
            {
                if (unitId == _adUnitId) _isReady = true;
            };
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += (unitId, error) =>
            {
                if (unitId == _adUnitId) CustomLog.LogWarning($"AppLovin app open (interstitial) load failed: {error.Message}");
            };
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += (unitId, _) =>
            {
                if (unitId == _adUnitId) _onDisplayed?.Invoke();
            };
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += (unitId, error, _) =>
            {
                if (unitId == _adUnitId) _onFailed?.Invoke(error.Message);
            };
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += (unitId, _) =>
            {
                if (unitId != _adUnitId) return;
                _isReady = false;
                _onClosed?.Invoke();
                LoadAd().Forget();
            };
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += (unitId, info) =>
            {
                if (unitId != _adUnitId) return;
                Revenue = info.Revenue;
                _onPaid?.Invoke("USD", info.Revenue);
            };
        }

        public async UniTask<bool> LoadAd()
        {
            _isReady = false;
            var tcs = new UniTaskCompletionSource<bool>();

            void OnLoaded(string unitId, MaxSdkBase.AdInfo info)
            {
                if (unitId != _adUnitId) return;
                MaxSdkCallbacks.Interstitial.OnAdLoadedEvent -= OnLoaded;
                MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent -= OnLoadFailed;
                tcs.TrySetResult(true);
            }

            void OnLoadFailed(string unitId, MaxSdkBase.ErrorInfo error)
            {
                if (unitId != _adUnitId) return;
                MaxSdkCallbacks.Interstitial.OnAdLoadedEvent -= OnLoaded;
                MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent -= OnLoadFailed;
                tcs.TrySetResult(false);
            }

            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += OnLoaded;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnLoadFailed;
            MaxSdk.LoadInterstitial(_adUnitId);
            return await tcs.Task;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Passive;
        public bool IsAdReady() => _isReady && MaxSdk.IsInterstitialReady(_adUnitId);

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            if (!MaxSdk.IsInterstitialReady(_adUnitId))
            {
                onDisplayFailed?.Invoke("Ad not ready");
                return;
            }

            _onDisplayed = onDisplayed;
            _onClosed = onClosed;
            _onFailed = onDisplayFailed;
            _onPaid = onPaid;

            MaxSdk.ShowInterstitial(_adUnitId);
        }

        public void HideAd() { }

        public void DestroyAd()
        {
            _isReady = false;
        }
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

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            onDisplayed?.Invoke();
            onClosed?.Invoke();
        }

        public void HideAd() { }
        public void DestroyAd() { _isReady = false; }
#endif
    }
}
