using System.Linq;
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Parameters;
using SiPVLib.Ads.Platforms;
using SiPVLib.Config;
using SiPVLib.Debugging;
using SiPVLib.Utilities;

namespace SiPVLib.Ads.Platforms.Max
{
    public class AdsPlatformControllerMax : AdsPlatformController
    {
        protected override AdsPlatform PlatformType => AdsPlatform.Max;

        protected override async UniTask<bool> OnInitializeAsync()
        {
#if SIPV_ADS_MAX
            try
            {
                var configPlatform = ConfigManager.GetAll<ConfigAdsPlatform>().FirstOrDefault(c => c.PlatformType == PlatformType);
                if (configPlatform != null && !string.IsNullOrEmpty(configPlatform.AppId))
                    MaxSdk.SetSdkKey(configPlatform.AppId);

                var tcs = new UniTaskCompletionSource<bool>();
                MaxSdkCallbacks.OnSdkInitializedEvent += _ => tcs.TrySetResult(true);
                MaxSdk.InitializeSdk();
                return await tcs.Task;
            }
            catch (System.Exception ex)
            {
                CustomLog.LogException(ex);
                return false;
            }
#else
            CustomLog.LogWarning("SIPV_ADS_MAX not defined — AppLovin MAX SDK not installed. Add com.applovin.max.unity package to enable.");
            await UniTask.Delay(100);
            return true;
#endif
        }

        protected override IAd CreateAdInstance(AdsType adsType)
        {
            return adsType switch
            {
                AdsType.Rewarded => new AdRewardedMax(),
                AdsType.Banner => new AdBannerMax(),
                AdsType.Interstitial => new AdInterstitialMax(),
                AdsType.AppOpen => new AdAppOpenAdMax(),
                AdsType.Native => new AdNativeAdMax(),
                _ => null
            };
        }

        protected override void ShowAdWithCallbacks(IAd ad, AdsShowParameters parameters)
        {
            AdsCallbackWrapper.ShowAdWithCallbacks(this, ad, parameters);
        }
    }
}

