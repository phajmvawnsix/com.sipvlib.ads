using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using SiPVLib.Debugging;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.AppLovin
{
    // Reuses the MaxSdk API — see AdsPlatformControllerAppLovin for why.
    public class AdRewardedAppLovin : IRewardedAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.AppLovin;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_APPLOVIN
        private UnityAction _onDisplayed;
        private UnityAction<string> _onFailed;
        private UnityAction _onClosed;
        private UnityAction<string, double> _onPaid;
        private UnityAction<AdsEventRewarded> _onRewarded;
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

            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += (unitId, _) =>
            {
                if (unitId == _adUnitId) _isReady = true;
            };
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += (unitId, error) =>
            {
                if (unitId == _adUnitId) CustomLog.LogWarning($"AppLovin rewarded load failed: {error.Message}");
            };
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += (unitId, _) =>
            {
                if (unitId == _adUnitId) _onDisplayed?.Invoke();
            };
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += (unitId, error, _) =>
            {
                if (unitId == _adUnitId) _onFailed?.Invoke(error.Message);
            };
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += (unitId, _) =>
            {
                if (unitId != _adUnitId) return;
                _isReady = false;
                _onClosed?.Invoke();
                LoadAd().Forget();
            };
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += (unitId, info) =>
            {
                if (unitId != _adUnitId) return;
                Revenue = info.Revenue;
                _onPaid?.Invoke("USD", info.Revenue);
            };
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += (unitId, _, _) =>
            {
                if (unitId != _adUnitId) return;
                _onRewarded?.Invoke(new AdsEventRewarded(
                    Platform, GetAdsGroup(), AdsType.Rewarded, _adUnitId, AdsEventType.Rewarded, null));
            };
        }

        public async UniTask<bool> LoadAd()
        {
            _isReady = false;
            var tcs = new UniTaskCompletionSource<bool>();

            void OnLoaded(string unitId, MaxSdkBase.AdInfo info)
            {
                if (unitId != _adUnitId) return;
                MaxSdkCallbacks.Rewarded.OnAdLoadedEvent -= OnLoaded;
                MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent -= OnLoadFailed;
                tcs.TrySetResult(true);
            }

            void OnLoadFailed(string unitId, MaxSdkBase.ErrorInfo error)
            {
                if (unitId != _adUnitId) return;
                MaxSdkCallbacks.Rewarded.OnAdLoadedEvent -= OnLoaded;
                MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent -= OnLoadFailed;
                tcs.TrySetResult(false);
            }

            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnLoaded;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnLoadFailed;
            MaxSdk.LoadRewardedAd(_adUnitId);
            return await tcs.Task;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Voluntary;
        public bool IsAdReady() => _isReady && MaxSdk.IsRewardedAdReady(_adUnitId);

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction<AdsEventRewarded> onRewardedSuccess,
            UnityAction<string> onRewardedFailed, UnityAction onRewardedClosed, UnityAction<string, double> onPaid)
        {
            if (!MaxSdk.IsRewardedAdReady(_adUnitId))
            {
                onRewardedFailed?.Invoke("Ad not ready");
                return;
            }

            _onDisplayed = onDisplayed;
            _onFailed = onRewardedFailed;
            _onClosed = onRewardedClosed;
            _onPaid = onPaid;
            _onRewarded = onRewardedSuccess;

            MaxSdk.ShowRewardedAd(_adUnitId);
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
        public AdsGroup GetAdsGroup() => AdsGroup.Voluntary;

        public async UniTask<bool> LoadAd()
        {
            await UniTask.Delay(100);
            _isReady = true;
            return true;
        }

        public bool IsAdReady() => _isReady;

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction<AdsEventRewarded> onRewardedSuccess,
            UnityAction<string> onRewardedFailed, UnityAction onRewardedClosed, UnityAction<string, double> onPaid)
        {
            onDisplayed?.Invoke();
            onRewardedSuccess?.Invoke(new AdsEventRewarded(
                Platform, GetAdsGroup(), AdsType.Rewarded, _adUnitId, AdsEventType.Rewarded, null));
            onRewardedClosed?.Invoke();
        }

        public void HideAd() { }
        public void DestroyAd() { _isReady = false; }
#endif
    }
}
