#if SIPV_ADS_ADMOB
using GoogleMobileAds.Api;
#endif
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using SiPVLib.Debugging;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.AdMob
{
    public class AdRewardedAdMob : IRewardedAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.AdMob;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_ADMOB
        private RewardedAd _ad;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            return await LoadAd();
        }

        public async UniTask<bool> LoadAd()
        {
            _isReady = false;
            var tcs = new UniTaskCompletionSource<bool>();
            RewardedAd.Load(_adUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    CustomLog.LogWarning($"AdMob rewarded load failed: {error?.GetMessage()}");
                    tcs.TrySetResult(false);
                    return;
                }

                _ad = ad;
                _isReady = true;
                _ad.OnAdFullScreenContentClosed += OnAdClosedReload;
                tcs.TrySetResult(true);
            });
            return await tcs.Task;
        }

        private void OnAdClosedReload()
        {
            _isReady = false;
            LoadAd().Forget();
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Voluntary;
        public bool IsAdReady() => _isReady && _ad != null && _ad.CanShowAd();

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction<AdsEventRewarded> onRewardedSuccess,
            UnityAction<string> onRewardedFailed, UnityAction onRewardedClosed, UnityAction<string, double> onPaid)
        {
            if (_ad == null || !_ad.CanShowAd())
            {
                onRewardedFailed?.Invoke("Ad not ready");
                return;
            }

            _ad.OnAdFullScreenContentOpened += () => onDisplayed?.Invoke();
            _ad.OnAdFullScreenContentFailed += error => onRewardedFailed?.Invoke(error.GetMessage());
            _ad.OnAdFullScreenContentClosed += () => onRewardedClosed?.Invoke();
            _ad.OnAdPaid += value => onPaid?.Invoke(value.CurrencyCode, value.Value / 1_000_000d);

            _ad.Show(reward =>
            {
                Revenue = reward.Amount;
                onRewardedSuccess?.Invoke(new AdsEventRewarded(
                    Platform, GetAdsGroup(), AdsType.Rewarded, _adUnitId, AdsEventType.Rewarded, null));
            });
        }

        public void HideAd() { }

        public void DestroyAd()
        {
            _ad?.Destroy();
            _ad = null;
            _isReady = false;
        }
#else
        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            CustomLog.LogWarning("SIPV_ADS_ADMOB not defined — AdMob SDK not installed. Add com.google.ads.mobile package to enable.");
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
