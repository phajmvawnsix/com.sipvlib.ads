using SiPVLib.Ads.Platforms;
using SiPVLib.Config.Configs;
using UnityEngine;

namespace SiPVLib.Ads.Configs
{
    public class ConfigAdsPlatform : GameConfig
    {
        [SerializeField] private AdsPlatform _platformType;
        [SerializeField] private string _appId;
        [SerializeField] private string _adUnitRewarded;
        [SerializeField] private string _adUnitInterstitial;
        [SerializeField] private string _adUnitBanner;  
        [SerializeField] private string _adUnitAppOpen;
        [SerializeField] private string _adUnitNative;
        
        public AdsPlatform PlatformType => _platformType;
        public string AppId => _appId;
        public string AdUnitRewarded => _adUnitRewarded;
        public string AdUnitInterstitial => _adUnitInterstitial;
        public string AdUnitBanner => _adUnitBanner;
        public string AdUnitAppOpen => _adUnitAppOpen;
        public string AdUnitNative => _adUnitNative;
    }
}