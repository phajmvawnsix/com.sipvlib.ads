using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using SiPVLib.Debugging;
using UnityEngine.Events;
#if SIPV_ADS_LEVELPLAY
using Unity.Services.LevelPlay;
#endif

namespace SiPVLib.Ads.Platforms.UnityAds
{
    public class AdRewardedUnityAds : IRewardedAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.UnityAds;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_LEVELPLAY
        private LevelPlayRewardedAd _ad;
        private UnityAction _onDisplayed;
        private UnityAction<string> _onFailed;
        private UnityAction _onClosed;
        private UnityAction<string, double> _onPaid;
        private UnityAction<AdsEventRewarded> _onRewarded;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            _ad = new LevelPlayRewardedAd(_adUnitId);
            _ad.OnAdDisplayed += _ => _onDisplayed?.Invoke();
            _ad.OnAdDisplayFailed += (_, error) => _onFailed?.Invoke(error.ErrorMessage);
            _ad.OnAdRewarded += (_, _) => _onRewarded?.Invoke(new AdsEventRewarded(
                Platform, GetAdsGroup(), AdsType.Rewarded, _adUnitId, AdsEventType.Rewarded, null));
            _ad.OnAdImpressionDataReady += data =>
            {
                Revenue = data.Revenue ?? 0;
                _onPaid?.Invoke("USD", Revenue);
            };
            _ad.OnAdClosed += _ =>
            {
                _isReady = false;
                _onClosed?.Invoke();
                LoadAd().Forget();
            };
            return await LoadAd();
        }

        public async UniTask<bool> LoadAd()
        {
            _isReady = false;
            var tcs = new UniTaskCompletionSource<bool>();

            void OnLoaded(LevelPlayAdInfo info)
            {
                _ad.OnAdLoaded -= OnLoaded;
                _ad.OnAdLoadFailed -= OnLoadFailed;
                _isReady = true;
                tcs.TrySetResult(true);
            }

            void OnLoadFailed(LevelPlayAdError error)
            {
                _ad.OnAdLoaded -= OnLoaded;
                _ad.OnAdLoadFailed -= OnLoadFailed;
                CustomLog.LogWarning($"LevelPlay rewarded load failed: {error.ErrorMessage}");
                tcs.TrySetResult(false);
            }

            _ad.OnAdLoaded += OnLoaded;
            _ad.OnAdLoadFailed += OnLoadFailed;
            _ad.LoadAd();
            return await tcs.Task;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Voluntary;
        public bool IsAdReady() => _isReady && (_ad?.IsAdReady() ?? false);

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction<AdsEventRewarded> onRewardedSuccess,
            UnityAction<string> onRewardedFailed, UnityAction onRewardedClosed, UnityAction<string, double> onPaid)
        {
            if (_ad == null || !_ad.IsAdReady())
            {
                onRewardedFailed?.Invoke("Ad not ready");
                return;
            }

            _onDisplayed = onDisplayed;
            _onFailed = onRewardedFailed;
            _onClosed = onRewardedClosed;
            _onPaid = onPaid;
            _onRewarded = onRewardedSuccess;

            _ad.ShowAd(id);
        }

        public void HideAd() { }

        public void DestroyAd()
        {
            _ad?.DestroyAd();
            _ad = null;
            _isReady = false;
        }
#else
        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            CustomLog.LogWarning("SIPV_ADS_LEVELPLAY not defined — Unity LevelPlay SDK not installed. Add com.unity.services.levelplay package to enable.");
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
