using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Debugging;
using UnityEngine.Events;
#if SIPV_ADS_LEVELPLAY
using Unity.Services.LevelPlay;
#endif

namespace SiPVLib.Ads.Platforms.UnityAds
{
    // LevelPlay has no dedicated app-open ad format — loaded/shown as an interstitial,
    // same workaround used for the Max platform's AdAppOpenAdMax.
    public class AdAppOpenAdUnityAds : IAppOpenAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.UnityAds;

        public string Currency => "USD";
        public double Revenue { get; private set; }
        public string AdUnitId => _adUnitId;

#if SIPV_ADS_LEVELPLAY
        private LevelPlayInterstitialAd _ad;
        private UnityAction _onDisplayed;
        private UnityAction _onClosed;
        private UnityAction<string> _onFailed;
        private UnityAction<string, double> _onPaid;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            _ad = new LevelPlayInterstitialAd(_adUnitId);
            _ad.OnAdDisplayed += _ => _onDisplayed?.Invoke();
            _ad.OnAdDisplayFailed += (_, error) => _onFailed?.Invoke(error.ErrorMessage);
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
                CustomLog.LogWarning($"LevelPlay app open (interstitial) load failed: {error.ErrorMessage}");
                tcs.TrySetResult(false);
            }

            _ad.OnAdLoaded += OnLoaded;
            _ad.OnAdLoadFailed += OnLoadFailed;
            _ad.LoadAd();
            return await tcs.Task;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Passive;
        public bool IsAdReady() => _isReady && (_ad?.IsAdReady() ?? false);

        public void ShowAd(string id, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            if (_ad == null || !_ad.IsAdReady())
            {
                onDisplayFailed?.Invoke("Ad not ready");
                return;
            }

            _onDisplayed = onDisplayed;
            _onClosed = onClosed;
            _onFailed = onDisplayFailed;
            _onPaid = onPaid;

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
