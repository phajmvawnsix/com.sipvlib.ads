#if SIPV_ADS_ADMOB
using GoogleMobileAds.Api;
#endif
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Debugging;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.AdMob
{
    public class AdInterstitialAdMob : IInterstitialAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.AdMob;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_ADMOB
        private InterstitialAd _ad;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            return await LoadAd();
        }

        public async UniTask<bool> LoadAd()
        {
            _isReady = false;
            var tcs = new UniTaskCompletionSource<bool>();
            InterstitialAd.Load(_adUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    CustomLog.LogWarning($"AdMob interstitial load failed: {error?.GetMessage()}");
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
        public AdsGroup GetAdsGroup() => AdsGroup.Forced;
        public bool IsAdReady() => _isReady && _ad != null && _ad.CanShowAd();

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            if (_ad == null || !_ad.CanShowAd())
            {
                onDisplayFailed?.Invoke("Ad not ready");
                return;
            }

            _ad.OnAdFullScreenContentOpened += () => onDisplayed?.Invoke();
            _ad.OnAdFullScreenContentFailed += error => onDisplayFailed?.Invoke(error.GetMessage());
            _ad.OnAdFullScreenContentClosed += () => onClosed?.Invoke();
            _ad.OnAdPaid += value =>
            {
                Revenue = value.Value / 1_000_000d;
                onPaid?.Invoke(value.CurrencyCode, Revenue);
            };

            _ad.Show();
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
        public AdsGroup GetAdsGroup() => AdsGroup.Forced;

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
