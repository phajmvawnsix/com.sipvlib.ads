using System;
using SiPVLib.Config.Configs;
using UnityEngine;

namespace SiPVLib.Ads.Configs
{
    public class ConfigAdsTestDevices : GameConfig
    {
        [SerializeField] private string[] _testDevicesId = Array.Empty<string>();
        
        public string[] TestDevicesId => _testDevicesId;
    }
}