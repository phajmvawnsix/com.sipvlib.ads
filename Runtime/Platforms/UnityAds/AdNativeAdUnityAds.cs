using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.UnityAds
{
    public class AdNativeAdUnityAds : INativeAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.UnityAds;

        public string Currency => "USD";
        public double Revenue => 0;
        public string AdUnitId => _adUnitId;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            await UniTask.Delay(50);
            _isReady = true;
            return true;
        }

        public AdsPlatform GetPlatform() => Platform;
        public AdsGroup GetAdsGroup() => AdsGroup.Passive;
        public async UniTask<bool> LoadAd() { await UniTask.Delay(100); _isReady = true; return true; }
        public bool IsAdReady() => _isReady;

        public void ShowAd(string id, TextAnchor anchor, Vector2 position, float aspectRatio, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            onDisplayed?.Invoke();
        }

        public long GetShowDuration() => 0;
        public void HideAd() { }
        public void DestroyAd() { _isReady = false; }
    }
}

