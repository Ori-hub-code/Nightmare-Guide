using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static CommonUIManager;
using static SchoolUIManager;

/// <summary>
/// 게임 진행도 세이브 (save.json).
/// 설정값(음량/화면/언어)은 SettingsData(settings.json)에 따로 저장합니다.
/// </summary>
[System.Serializable]
public class GameData
{
    // 세이브 구조가 바뀔 때마다 GameDataManager.CurrentSaveVersion을 1씩 올리고,
    // UpgradeSaveData()에 옛 버전 변환 코드를 추가하세요.
    // (0 = 버전 번호가 없던 옛 세이브)
    public int saveVersion = 0;

    public bool newGame = true;
    public string scene;
    public string storyProgress = "0_0_0";
    public List<ProgressManager.ActionType> completedActions;
    // 구버전 세이브 호환용 (읽기 전용, 새로 저장하지 않음)
    public List<ActionStatus> actionStatuses;

    public Vector3 playerPosition = new Vector3(-550, -67, 278);
    public Vector3 playerEulerAngles;

    public int sanchi = 0;
    public string fogName;
    public string postProcessingName;
    public bool hideInLocker;
    public List<string> mainInventoryDatas;
    public List<SavePhoneData> phoneDatas;
    public List<string> schoolInventoryDatas;
    public string quest = "";

    public List<TimelineEntry> timelineWatchedList;
    public List<PlayerTr> playerTr;
}

/// <summary>
/// 기기별 설정값 (settings.json).
/// 진행도와 분리해 두면 스팀 클라우드로 진행도만 동기화해도 화면 설정이 다른 PC로 따라가지 않습니다.
/// </summary>
[System.Serializable]
public class SettingsData
{
    public float bgVolume = 50.0f;
    public float effectVolume = 50.0f;
    public float characterVolume = 50.0f;
    public bool isFullScreen = true;
    public string language = "en";
}

public class GameDataManager : MonoBehaviour
{
    public static GameDataManager instance;

    // 세이브 구조를 바꾸면 이 숫자를 1 올리고 UpgradeSaveData()에 변환 코드를 추가
    public const int CurrentSaveVersion = 1;

    private const string SaveFileName = "save.json";
    private const string SettingsFileName = "settings.json";

    private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
    private string SettingsPath => Path.Combine(Application.persistentDataPath, SettingsFileName);

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            LoadGame(); // 게임 시작 시 불러오기
        }
        else
        {
            // Title Scene 으로 돌아온 경우: 저장하지 않은 진행은 버리고 마지막 세이브로 복원
            instance.LoadGame();
            Destroy(gameObject);
            return;
        }
    }

#if UNITY_EDITOR
    // 테스트용 단축키 (에디터에서만 동작, 빌드에는 포함되지 않음)
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
            SaveGame();

        if (Input.GetKeyDown(KeyCode.N))
            StartNewGame();
    }
#endif

    // 본 파일이 깨져도 백업이 있으면 "이어하기" 가능
    public bool HasSaveData()
    {
        return File.Exists(SavePath) || File.Exists(BackupPath(SavePath));
    }

    // ───────────────────────── 저장 ─────────────────────────

    public void SaveGame()
    {
        if (ProgressManager.Instance == null || ProgressManager.Instance.progressData == null)
        {
            Debug.LogError("ProgressManager 인스턴스 또는 progressData가 없습니다.");
            return;
        }

        ProgressManager.Instance.SavePlayerTr();
        ProgressData data = ProgressManager.Instance.progressData;

        GameData saveData = new GameData
        {
            saveVersion = CurrentSaveVersion,
            newGame = data.newGame,
            scene = data.scene,
            storyProgress = data.storyProgress,
            completedActions = data.completedActions,
            playerPosition = data.playerPosition,
            playerEulerAngles = data.playerEulerAngles,
            sanchi = data.sanchi,
            fogName = data.fogName,
            postProcessingName = data.postProcessingName,
            hideInLocker = data.hideInLocker,

            mainInventoryDatas = data.mainInventoryDatas,
            phoneDatas = data.phoneDatas,
            schoolInventoryDatas = data.schoolInventoryDatas,
            quest = data.quest,

            timelineWatchedList = data.timelineWatchedList,
            playerTr = data.playerTr
        };

        SaveSettings();

        if (WriteFileSafely(SavePath, JsonUtility.ToJson(saveData, true)))
            Debug.Log($"게임 저장 완료: {SavePath}");
    }

    public void SaveSettings()
    {
        if (ProgressManager.Instance == null || ProgressManager.Instance.progressData == null)
            return;

        ProgressData data = ProgressManager.Instance.progressData;
        SettingsData settings = new SettingsData
        {
            bgVolume = data.bgVolume,
            effectVolume = data.effectVolume,
            characterVolume = data.characterVolume,
            isFullScreen = data.isFullScreen,
            language = data.language
        };

        WriteFileSafely(SettingsPath, JsonUtility.ToJson(settings, true));
    }

    // ───────────────────────── 불러오기 ─────────────────────────

    public void LoadGame() // 게임 실행 시 불러오는 설정값들.
    {
        if (ProgressManager.Instance == null || ProgressManager.Instance.progressData == null)
        {
            Debug.LogError("ProgressManager 인스턴스 또는 progressData가 없습니다.");
            return;
        }

        // 본 파일 → 깨졌으면 백업 파일 순서로 시도
        if (!TryReadJson(SavePath, out GameData loadData, out string saveJson))
        {
            Debug.Log("저장된 게임 데이터가 없습니다.");
            ProgressManager.Instance.InitTimeline();
            LoadSettings(null);
            return;
        }

        UpgradeSaveData(loadData);

        ProgressData data = ProgressManager.Instance.progressData;
        data.newGame = loadData.newGame;
        data.scene = loadData.scene;
        data.storyProgress = loadData.storyProgress;
        data.SetCompletedActions(loadData.completedActions ?? new List<ProgressManager.ActionType>());
        data.playerPosition = loadData.playerPosition;
        data.playerEulerAngles = loadData.playerEulerAngles;
        data.sanchi = loadData.sanchi;
        data.fogName = loadData.fogName;
        data.postProcessingName = loadData.postProcessingName;
        data.hideInLocker = loadData.hideInLocker;

        // 리스트가 비어 있는(null) 세이브여도 기존 값을 유지해 NullReference를 막음
        if (loadData.mainInventoryDatas != null) data.mainInventoryDatas = loadData.mainInventoryDatas;
        if (loadData.phoneDatas != null && loadData.phoneDatas.Count > 0) data.phoneDatas = loadData.phoneDatas;
        if (loadData.schoolInventoryDatas != null) data.schoolInventoryDatas = loadData.schoolInventoryDatas;
        data.quest = loadData.quest ?? "";

        if (loadData.timelineWatchedList != null && loadData.timelineWatchedList.Count != 0)
            ProgressManager.Instance.DeepCopy(loadData.timelineWatchedList);

        if (loadData.playerTr != null && loadData.playerTr.Count != 0)
            ProgressManager.Instance.DeepCopy(loadData.playerTr);

        LoadSettings(saveJson);
        ProgressManager.Instance.LoadProgress();
    }

    // settings.json을 읽어 progressData에 넣습니다.
    // settings.json이 없으면 옛 save.json 안에 들어 있던 설정값을 가져옵니다. (구버전 세이브 호환)
    void LoadSettings(string oldSaveJson)
    {
        SettingsData settings;

        if (!TryReadJson(SettingsPath, out settings, out _))
        {
            // 설정 파일도, 옛 세이브도 없으면 progressData에 들어 있는 기본값을 그대로 사용
            if (string.IsNullOrEmpty(oldSaveJson))
                return;

            // 옛 save.json에 같은 이름의 필드가 있으면 그 값을 사용
            settings = new SettingsData();
            try { JsonUtility.FromJsonOverwrite(oldSaveJson, settings); }
            catch (Exception e) { Debug.LogWarning($"옛 세이브에서 설정값을 읽지 못했습니다: {e.Message}"); }
        }

        ProgressData data = ProgressManager.Instance.progressData;
        data.bgVolume = settings.bgVolume;
        data.effectVolume = settings.effectVolume;
        data.characterVolume = settings.characterVolume;
        data.isFullScreen = settings.isFullScreen;
        data.language = string.IsNullOrEmpty(settings.language) ? "en" : settings.language;

        if (CommonUIManager.instance != null)
            CommonUIManager.instance.LoadSoudVolume();
    }

    // 옛 버전 세이브를 현재 구조로 변환합니다.
    // 세이브 구조를 바꿀 때: CurrentSaveVersion을 올리고 아래에 if 블록을 추가하세요.
    void UpgradeSaveData(GameData loadData)
    {
        // 0 → 1 : actionStatuses(구버전) → completedActions
        if (loadData.saveVersion < 1)
        {
            if ((loadData.completedActions == null || loadData.completedActions.Count == 0)
                && loadData.actionStatuses != null && loadData.actionStatuses.Count > 0)
            {
                loadData.completedActions = loadData.actionStatuses
                    .Where(a => a.isCompleted)
                    .Select(a => a.actionType)
                    .ToList();
            }
        }

        // 예) 1 → 2
        // if (loadData.saveVersion < 2) { ... }

        loadData.saveVersion = CurrentSaveVersion;
    }

    // ───────────────────────── 새 게임 / 기타 ─────────────────────────

    public void UpdatePlayerPosition(Vector3 newPos)
    {
        if (ProgressManager.Instance != null && ProgressManager.Instance.progressData != null)
        {
            ProgressManager.Instance.progressData.playerPosition = newPos;
            SaveGame();
        }
    }

    public bool StartNewGame()
    {
        if (ProgressManager.Instance != null && ProgressManager.Instance.defaultData != null && ProgressManager.Instance.progressData != null)
        {
            ProgressManager.Instance.ResetProgress();
            SaveGame();
            return true;
        }
        return false;
    }

    // ───────────────────────── 파일 안전하게 쓰기/읽기 ─────────────────────────

    static string BackupPath(string path) => path + ".bak";

    // 1) 임시 파일(.tmp)에 먼저 다 쓰고
    // 2) 다 써지면 본 파일과 교체 (이전 본 파일은 .bak으로 보관)
    // → 저장 도중 게임이 꺼져도 본 파일이나 백업 중 하나는 멀쩡함
    static bool WriteFileSafely(string path, string content)
    {
        string tempPath = path + ".tmp";
        string backupPath = BackupPath(path);

        try
        {
            File.WriteAllText(tempPath, content);

            if (!File.Exists(path))
            {
                File.Move(tempPath, path);
                return true;
            }

            try
            {
                File.Replace(tempPath, path, backupPath);
            }
            catch (Exception)
            {
                // 일부 환경에서 File.Replace가 안 되면 복사로 대신 처리
                File.Copy(path, backupPath, true);
                File.Copy(tempPath, path, true);
                File.Delete(tempPath);
            }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"파일 저장 실패: {path}\n{e}");
            return false;
        }
    }

    // 본 파일을 읽고, 없거나 깨졌으면 백업 파일을 읽습니다.
    static bool TryReadJson<T>(string path, out T result, out string json) where T : class
    {
        foreach (string candidate in new[] { path, BackupPath(path) })
        {
            if (!File.Exists(candidate))
                continue;

            try
            {
                json = File.ReadAllText(candidate);
                result = JsonUtility.FromJson<T>(json);

                if (result != null)
                {
                    if (candidate != path)
                        Debug.LogWarning($"본 파일이 깨져 백업에서 불러왔습니다: {candidate}");
                    return true;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"파일을 읽지 못했습니다 (깨진 파일일 수 있음): {candidate}\n{e.Message}");
            }
        }

        result = null;
        json = null;
        return false;
    }
}
