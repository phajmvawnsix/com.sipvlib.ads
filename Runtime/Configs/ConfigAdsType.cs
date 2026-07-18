using System;
using SiPVLib.Config.Configs;
using SiPVLib.Config.GameConditions;
using SiPVLib.UserData;
using SiPVLib.Utilities;
using UnityEngine;

namespace SiPVLib.Ads.Configs
{
    [Serializable]
    public enum AdsType
    {
        Rewarded,
        Banner,
        Interstitial,
        AppOpen,
        Native,
    }

    [Serializable]
    public enum AdsGroup
    {
        Forced,
        Voluntary,
        Passive
    }
    
    [Serializable]
    public enum AdsPlatform
    {
        None = 0,
        AdMob = 2,
        Max = 3,
        UnityAds = 4,
        AppLovin = 5,
    }
    
    public class ConfigAdsType : GameConfig
    {
        [Tooltip("Ads Platform, e.g., AdMob, Max, UnityAds, AppLovin")]
        [SerializeField] private AdsPlatform _platform;
        
        [Tooltip("Ads Group, e.g., Forced, Voluntary, Passive")]
        [SerializeField] private AdsGroup _adsGroup;
        
        [Tooltip("Ads Type, e.g., Rewarded, Banner, Interstitial, AppOpen, Native")]
        [SerializeField] private AdsType _adsType;
        
        [Tooltip("Maximum amount settings for the ad type")]
        [SerializeField] private MaxAmountSettings _maxAmountSettings;
        
        [Tooltip("Interval in seconds for ad display or cooldown")]
        [SerializeField] private long _interval;
        
        [Tooltip("Conditions that must be met to unlock this ad type")]
        [SubAsset]
        [SerializeField] private GameConditionGroup _unlockConditions;
        
        public AdsPlatform Platform => _platform;
        public AdsGroup AdsGroup => _adsGroup;
        public AdsType AdsType => _adsType;
        public MaxAmountSettings MaxAmountSettings => _maxAmountSettings;
        public long Interval => _interval;
        public GameConditionGroup UnlockConditions => _unlockConditions;

        public bool ReachedMaxAmount() => UserDataManager.Instance.ReachedMaxAmount(Id, _maxAmountSettings);
    }
}