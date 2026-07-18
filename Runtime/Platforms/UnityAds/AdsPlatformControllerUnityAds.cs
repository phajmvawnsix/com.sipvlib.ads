using System.Linq;
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Parameters;
using SiPVLib.Ads.Platforms;
using SiPVLib.Config;
using SiPVLib.Debugging;
using SiPVLib.Utilities;
#if SIPV_ADS_LEVELPLAY
using Unity.Services.LevelPlay;
#endif

namespace SiPVLib.Ads.Platforms.UnityAds
{
    // Wraps Unity's LevelPlay SDK (formerly ironSource mediation, now also covers the
    // legacy Unity Ads network) — see README "Known limitations" for why this project
    // has no separate classic IronSource platform.
    public class AdsPlatformControllerUnityAds : AdsPlatformController
    {
        protected override AdsPlatform PlatformType => AdsPlatform.UnityAds;

        protected override async UniTask<bool> OnInitializeAsync()
        {
#if SIPV_ADS_LEVELPLAY
            try
            {
                var configPlatform = ConfigManager.GetAll<ConfigAdsPlatform>().FirstOrDefault(c => c.PlatformType == PlatformType);
                if (configPlatform == null || string.IsNullOrEmpty(configPlatform.AppId))
                {
                    CustomLog.LogError("ConfigAdsPlatform with AppId not found for UnityAds/LevelPlay");
                    return false;
                }

                var tcs = new UniTaskCompletionSource<bool>();
                LevelPlay.OnInitSuccess += _ => tcs.TrySetResult(true);
                LevelPlay.OnInitFailed += error =>
                {
                    CustomLog.LogWarning($"LevelPlay init failed: {error.ErrorMessage}");
                    tcs.TrySetResult(false);
                };
                LevelPlay.Init(configPlatform.AppId);
                return await tcs.Task;
            }
            catch (System.Exception ex)
            {
                CustomLog.LogException(ex);
                return false;
            }
#else
            CustomLog.LogWarning("SIPV_ADS_LEVELPLAY not defined — Unity LevelPlay SDK not installed. Add com.unity.services.levelplay package to enable.");
            await UniTask.Delay(100);
            return true;
#endif
        }

        protected override IAd CreateAdInstance(AdsType adsType)
        {
            return adsType switch
            {
                AdsType.Rewarded => new AdRewardedUnityAds(),
                AdsType.Banner => new AdBannerUnityAds(),
                AdsType.Interstitial => new AdInterstitialUnityAds(),
                AdsType.AppOpen => new AdAppOpenAdUnityAds(),
                AdsType.Native => new AdNativeAdUnityAds(),
                _ => null
            };
        }

        protected override void ShowAdWithCallbacks(IAd ad, AdsShowParameters parameters)
        {
            AdsCallbackWrapper.ShowAdWithCallbacks(this, ad, parameters);
        }
    }
}

