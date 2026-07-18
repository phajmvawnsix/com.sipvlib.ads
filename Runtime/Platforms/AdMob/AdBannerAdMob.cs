#if SIPV_ADS_ADMOB
using GoogleMobileAds.Api;
#endif
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Debugging;
using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.AdMob
{
    public class AdBannerAdMob : IBannerAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.AdMob;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_ADMOB
        private BannerView _bannerView;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            return await LoadAd();
        }

        public async UniTask<bool> LoadAd()
        {
            _isReady = false;
            var tcs = new UniTaskCompletionSource<bool>();

            _bannerView?.Destroy();
            _bannerView = new BannerView(_adUnitId, AdSize.Banner, AdPosition.Bottom);
            _bannerView.OnBannerAdLoaded += () =>
            {
                _isReady = true;
                tcs.TrySetResult(true);
            };
            _bannerView.OnBannerAdLoadFailed += error =>
            {
                CustomLog.LogWarning($"AdMob banner load failed: {error.GetMessage()}");
                tcs.TrySetResult(false);
            };

            _bannerView.LoadAd(new AdRequest());
            return await tcs.Task;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Passive;
        public bool IsAdReady() => _isReady && _bannerView != null;

        public void ShowAd(string id, TextAnchor anchor, Vector2 position, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            if (_bannerView == null || !_isReady)
            {
                onDisplayFailed?.Invoke("Ad not ready");
                return;
            }

            _bannerView.SetPosition(ToAdPosition(anchor));
            _bannerView.OnAdPaid += value =>
            {
                Revenue = value.Value / 1_000_000d;
                onPaid?.Invoke(value.CurrencyCode, Revenue);
            };

            _bannerView.Show();
            onDisplayed?.Invoke();
        }

        public long GetShowDuration() => 0; // Banner ads are persistent

        public void HideAd() => _bannerView?.Hide();

        public void DestroyAd()
        {
            _bannerView?.Destroy();
            _bannerView = null;
            _isReady = false;
        }

        private static AdPosition ToAdPosition(TextAnchor anchor) => anchor switch
        {
            TextAnchor.UpperLeft => AdPosition.TopLeft,
            TextAnchor.UpperCenter => AdPosition.Top,
            TextAnchor.UpperRight => AdPosition.TopRight,
            TextAnchor.MiddleLeft => AdPosition.Center,
            TextAnchor.MiddleCenter => AdPosition.Center,
            TextAnchor.MiddleRight => AdPosition.Center,
            TextAnchor.LowerLeft => AdPosition.BottomLeft,
            TextAnchor.LowerCenter => AdPosition.Bottom,
            TextAnchor.LowerRight => AdPosition.BottomRight,
            _ => AdPosition.Bottom
        };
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
