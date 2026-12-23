using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace BlobKnight
{
    [Serializable]
    public class RunProgressData
    {
        public int bestFloor;
        public int bestKills;
        public int bestCoins;
        public int totalRuns;
        public int totalClears;
        public float musicVolume = 0.45f;
        public float sfxVolume = 0.78f;
    }

    /// <summary>
    /// Live floor profile manager wiring Unity Services Authentication, Remote Config liveops_enabled
    /// kill switch (re-fetched at boot, run boundaries, and app focus), and Cloud Save slot "progress"
    /// with offline-safe PlayerPrefs fallback.
    /// </summary>
    public class LiveProfileService : MonoBehaviour
    {
        public static LiveProfileService Instance { get; private set; }

        private const string LocalSaveKey = "BlobKnight_ProgressJson";

        public RunProgressData Data { get; private set; } = new RunProgressData();
        public bool IdentityReady { get; private set; }
        public bool LiveOpsEnabled { get; private set; } = true;
        public bool LastCloudSaveOk { get; private set; }
        public bool LastCloudLoadOk { get; private set; }
        public int LiveOpsRefetchCount { get; private set; }
        public string PlayerIdShort { get; private set; } = "";

        public event Action ProfileUpdated;

        private void Awake()
        {
            Instance = this;
            LoadLocalFallback();
        }

        private async void Start()
        {
            await InitializeAndSyncAsync();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private async void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && IdentityReady)
                await RefreshLiveOpsFlagAsync();
        }

        private void OnApplicationQuit()
        {
            SyncVolumeIntoData();
            SaveLocalFallback();
            if (IdentityReady && LiveOpsEnabled)
            {
                // Fire-and-forget best-effort cloud save on quit
                _ = PlayerSave.SaveAsync(Data);
            }
        }

        public async Task InitializeAndSyncAsync()
        {
            bool signedIn = await PlayerAuthentication.SignedIn;
            IdentityReady = signedIn
                && UnityServices.State == ServicesInitializationState.Initialized
                && AuthenticationService.Instance != null
                && AuthenticationService.Instance.IsSignedIn
                && !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerId);

            if (IdentityReady)
            {
                string pid = AuthenticationService.Instance.PlayerId;
                PlayerIdShort = pid.Length > 6 ? pid.Substring(0, 6) : pid;
                await RefreshLiveOpsFlagAsync();
                if (LiveOpsEnabled)
                    await LoadFromCloudAndMergeAsync();
            }

            ProfileUpdated?.Invoke();
        }

        public async Task RefreshLiveOpsFlagAsync()
        {
            if (!IdentityReady) return;
            LiveOpsEnabled = await LiveOps.IsEnabledAsync();
            LiveOpsRefetchCount++;
        }

        public async Task LoadFromCloudAndMergeAsync()
        {
            if (!IdentityReady || !LiveOpsEnabled) return;

            RunProgressData cloud = await PlayerSave.LoadAsync<RunProgressData>(null);
            if (cloud != null)
            {
                LastCloudLoadOk = true;
                Data.bestFloor = Mathf.Max(Data.bestFloor, cloud.bestFloor);
                Data.bestKills = Mathf.Max(Data.bestKills, cloud.bestKills);
                Data.bestCoins = Mathf.Max(Data.bestCoins, cloud.bestCoins);
                Data.totalRuns = Mathf.Max(Data.totalRuns, cloud.totalRuns);
                Data.totalClears = Mathf.Max(Data.totalClears, cloud.totalClears);
                SaveLocalFallback();
                ProfileUpdated?.Invoke();
            }
        }

        public async Task RecordRunMilestoneAsync(int floor, int kills, int coins, bool clearedStage, bool countAsNewRun)
        {
            if (countAsNewRun) Data.totalRuns++;
            if (clearedStage) Data.totalClears++;
            Data.bestFloor = Mathf.Max(Data.bestFloor, floor);
            Data.bestKills = Mathf.Max(Data.bestKills, kills);
            Data.bestCoins = Mathf.Max(Data.bestCoins, coins);
            SyncVolumeIntoData();
            SaveLocalFallback();
            ProfileUpdated?.Invoke();

            if (!IdentityReady) return;
            await RefreshLiveOpsFlagAsync();
            if (!LiveOpsEnabled) return;

            LastCloudSaveOk = await PlayerSave.SaveAsync(Data);
            ProfileUpdated?.Invoke();
        }

        public async Task SaveAudioSettingsAsync()
        {
            SyncVolumeIntoData();
            SaveLocalFallback();
            if (!IdentityReady) return;
            await RefreshLiveOpsFlagAsync();
            if (!LiveOpsEnabled) return;
            LastCloudSaveOk = await PlayerSave.SaveAsync(Data);
        }

        public string BuildRecordBadgeText()
        {
            string record = Data.bestFloor > 0
                ? $"最高纪录: 第 {Data.bestFloor} 关 · 最高击杀 {Data.bestKills} · 最多金币 {Data.bestCoins}"
                : "尚无通关纪录 — 开启你的第一场黄胖团地牢冒险!";

            string syncState;
            if (!IdentityReady)
                syncState = "本地离线存档";
            else if (!LiveOpsEnabled)
                syncState = "云服务维护中 (已保本地)";
            else
                syncState = LastCloudSaveOk || LastCloudLoadOk ? "本机匿名云存档已同步" : "本机匿名云存档就绪";

            return $"{record}  |  {syncState}";
        }

        private void SyncVolumeIntoData()
        {
            Data.musicVolume = CombatAudio.MusicVolume;
            Data.sfxVolume = CombatAudio.SfxVolume;
        }

        private void LoadLocalFallback()
        {
            string json = PlayerPrefs.GetString(LocalSaveKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<RunProgressData>(json);
                    if (loaded != null) Data = loaded;
                }
                catch
                {
                    Data = new RunProgressData();
                }
            }
        }

        private void SaveLocalFallback()
        {
            PlayerPrefs.SetString(LocalSaveKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }
    }
}
