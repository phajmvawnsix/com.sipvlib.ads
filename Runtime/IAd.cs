using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;

namespace SiPVLib.Ads
{
    public interface IAd
    {
        public string Currency { get; }
        public double Revenue { get; }
        public string AdUnitId { get; }
        
        public UniTask<bool> Initialize(ConfigAdsType config, string adUnitId);
        public AdsPlatform GetPlatform();
        public AdsGroup GetAdsGroup();
        public UniTask<bool> LoadAd();
        public bool IsAdReady();
        public void HideAd();
        public void DestroyAd();
    }
}