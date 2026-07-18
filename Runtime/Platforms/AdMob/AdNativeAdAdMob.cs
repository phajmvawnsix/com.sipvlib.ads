using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms.AdMob
{
    public class AdNativeAdAdMob : INativeAd
    {
        private string _adUnitId;
        private bool _isReady;
        private AdsPlatform Platform => AdsPlatform.AdMob;

        public string Currency => "USD";
        public double Revenue => 0; // TODO: Implement revenue tracking
        public string AdUnitId => _adUnitId;

        public async UniTask<bool> Initialize(ConfigAdsType config, string adUnitId)
        {
            _adUnitId = adUnitId;
            // TODO: Initialize AdMob Native Ad SDK with _adUnitId
            await UniTask.Delay(50);
            _isReady = true;
            return true;
        }

        public AdsPlatform GetPlatform() => Platform;

        public AdsGroup GetAdsGroup() => AdsGroup.Passive;

        public async UniTask<bool> LoadAd()
        {
            // TODO: Implement load logic
            await UniTask.Delay(100);
            _isReady = true;
            return true;
        }

        public bool IsAdReady() => _isReady;

        public void ShowAd(string id, TextAnchor anchor, Vector2 position, float aspectRatio, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid)
        {
            // TODO: Implement show logic with callbacks, positioning, and aspect ratio
            onDisplayed?.Invoke();
        }

        public long GetShowDuration() => 0; // Native ads are persistent

        public void HideAd()
        {
            // TODO: Hide native ad
        }

        public void DestroyAd()
        {
            _isReady = false;
        }
    }
}

