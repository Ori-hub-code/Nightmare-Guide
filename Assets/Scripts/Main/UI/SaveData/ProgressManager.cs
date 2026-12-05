using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UIElements;
using UnityStandardAssets.Characters.FirstPerson;
using static CommonUIManager;
using static ProgressManager;
using static SchoolUIManager;


//게임 진행도 관리
public class ProgressManager : MonoBehaviour
{
    public static ProgressManager Instance { get; private set; }

    [Header("진행도 데이터")]
    public ProgressData progressData;
    public ProgressData defaultData;

    public enum ActionType
    {
        // 진행 분기점 -> 연속되는 동작의 끝을 기준
        // [주의] 세이브 파일에는 이름이 아니라 숫자 값이 저장됨.
        //        - 기존 항목의 숫자는 절대 바꾸지 말 것 (순서 변경/중간 삽입 금지)
        //        - 새 항목은 진행 순서와 상관없이 맨 뒤에 다음 숫자로 추가
        //        - 삭제할 항목은 지우지 말고 [Obsolete] 처리 (숫자 재사용 금지)
        StartNewDay = 0,
        FirstMeetMichael = 1,
        FirstMeetJames = 2,
        TalkWithEthanMom = 3,
        EnteredSchool = 4,
        FirstMeetEthan = 5,
        GetFlashlight = 6,
        GetJanitorsOfficeKey = 7,
        EnteredControlRoom = 8,
        GetLockerKey = 9,
        FirstMeetMonster = 10,
        UseLockerKey = 11,
        GetOutOfLocker = 12,
        LeaveEthan = 13,
        EnterPortalRoom = 14,
        GetDavidCellPhone = 15,
        EnteredBackRoom = 16,
        ClearBackRoom = 17,
        OutOfBackRoom = 18,
        EnteredEthanHouse = 19,
        GetEthanCellPhone = 20,
        ClearLockerRoom = 21,
        StartFinalChase = 22,
        FinishFinalChase = 23,
        EnterLastLounge = 24,
        TalkWarmlyToEthan = 25,
        BackToHospital = 26,
        FinishFirstWork = 27,
        FirstMeetAlex = 28,
        CompleteFirstDay = 29,
    }

    void Awake()
    {
        // 싱글톤 처리
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitAllActions();
    }

    // Action 저장값 초기화 함수
    // 완료 목록에 없는 Action은 미완료로 간주하므로, 새 게임 기본값은 빈 목록
    void InitAllActions()
    {
        defaultData.SetCompletedActions(null);
    }

    // Action 이 실행되었는 지 안되었는 지 확인하는 함수
    public bool IsActionCompleted(ActionType type)
    {
        return progressData.IsActionCompleted(type);
    }

    // Action 완료를 저장하는 함수
    public void CompletedAction(ActionType type)
    {
        progressData.CompleteAction(type);
    }

    /// <summary>
    /// PlayerPrefs에서 저장된 진행도 불러옴
    /// </summary>
    public void LoadProgress()
    {
        if (progressData == null)
        {
            Debug.LogError("ProgressData가 연결되지 않았습니다!");
            return;
        }
        // GameDataManager에서 진행도 데이터를 이미 progressData에 로드했으므로,
        // 여기서는 추가적인 로딩 로직이 필요하다면 구현합니다.
        // 예: 씬에 따른 초기 설정 등
        Debug.Log("ProgressData 로드 완료 (GameDataManager에서 데이터 로드)");
    }



    public void UpdateProgress(string newScene, string newProgress)
    {
        if (progressData != null)
        {
            progressData.scene = newScene;
            progressData.storyProgress = newProgress;
            // Debug.Log("진행도 업데이트 : " + newScene +" :: "+newProgress);
        }
    }

    /// <summary>
    /// 진행도 초기화 (새 게임 시작 등)a
    /// </summary>
    public void ResetProgress()
    {
        if (progressData != null && defaultData != null && CommonUIManager.instance != null)
        {
            progressData.newGame = defaultData.newGame;
            progressData.scene = defaultData.scene;
            progressData.storyProgress = defaultData.storyProgress;
            progressData.SetCompletedActions(defaultData.completedActions); // 액션 상태
            progressData.playerPosition = defaultData.playerPosition;
            progressData.playerEulerAngles = defaultData.playerEulerAngles;
            progressData.sanchi = defaultData.sanchi;
            progressData.fogName = defaultData.fogName;
            progressData.postProcessingName = defaultData.postProcessingName;
            progressData.hideInLocker = defaultData.hideInLocker;

            progressData.mainInventoryDatas = new List<string>(defaultData.mainInventoryDatas);
            DeepCopy(defaultData.phoneDatas); // 휴대폰 정보

            progressData.schoolInventoryDatas = new List<string>(defaultData.schoolInventoryDatas);

            progressData.bgVolume = defaultData.bgVolume;
            progressData.effectVolume = defaultData.effectVolume;
            progressData.characterVolume = defaultData.characterVolume;
            // progressData.isFullScreen = defaultData.isFullScreen;
            // progressData.language = defaultData.language;
            progressData.quest = "";

            // 타임라인
            DeepCopy(defaultData.timelineWatchedList);
            //플레이어 씬별 위치값
            DeepCopy(defaultData.playerTr);


            CommonUIManager.instance.ResetSoudVolume();
            /* Debug.Log("progressData.scene : " + progressData.scene);
             Debug.Log("progressData.storyProgress : " + progressData.storyProgress);
             if (progressData.phoneDatas != null && progressData.phoneDatas.Count > 0)
             {
                 Debug.Log("progressData.phoneDatas[0].hasPhone : " + progressData.phoneDatas[0].hasPhone);
                 Debug.Log("progressData.phoneDatas[0].isUnlocked : " + progressData.phoneDatas[0].isUnlocked);
             }*/
            //Debug.Log("진행도 초기화됨");
        }
    }

    public void InitTimeline()
    {
        progressData.timelineWatchedList = new List<TimelineEntry>();

        foreach (var playableAsset in TimeLineManager.instance.playableAssets)
        {
            progressData.timelineWatchedList.Add(new TimelineEntry { key = playableAsset.name, value = false });
        }
    }

    public void DeepCopy(List<TimelineEntry> list)
    {
        progressData.timelineWatchedList = new List<TimelineEntry>();

        foreach (var data in list)
        {
            progressData.timelineWatchedList.Add(new TimelineEntry { key = data.key, value = data.value });
        }
    }
    public void DeepCopy(List<PlayerTr> list)
    {
        progressData.playerTr = new List<PlayerTr>();

        foreach (var data in list)
        {
            progressData.playerTr.Add(new PlayerTr { scene_Name = data.scene_Name, tr = data.tr, rt = data.rt });
        }
    }
    public void DeepCopy(List<SavePhoneData> list)
    {
        progressData.phoneDatas = new List<SavePhoneData>();

        foreach (var data in list)
        {
            progressData.phoneDatas.Add(new SavePhoneData { name = data.name, hasPhone = false, isUnlocked = false }) ;
        }
    }

    //LoadPlayerPositionForScene 파츠
    public PlayerTr GetPlayerTrForScene(string sceneName)
    {
        return progressData.playerTr.FirstOrDefault(data => data.scene_Name == sceneName);
    }

    //ProgressData의 PlayerTr리스트의 씬이름과 매칭시켜 필요한 위치값 가져오기
    public void LoadPlayerPositionForScene(string sceneName)
    {
        PlayerTr playerData = GetPlayerTrForScene(sceneName);
        if (playerData != null)
        {     
            progressData.playerEulerAngles = playerData.rt;

            if (progressData.hideInLocker)
            {
                progressData.playerPosition = playerData.tr + (Quaternion.Euler(playerData.rt) * Vector3.forward); // 게임 시작 시 플레이어가 락커에 숨어있었던 상태라면 락커 밖으로 리스폰
                progressData.hideInLocker = false;
            }
            else
            {
                progressData.playerPosition = playerData.tr;
            }

            Debug.Log($"[{sceneName}] Load 플레이어 위치/회전 정보 업데이트: {playerData.tr}, {playerData.rt}");
        }
        else
        {
            Debug.LogWarning($"[{sceneName}] 저장된 플레이어 위치 정보가 없습니다.");
        }
    }
    // SavePlayerTr파츠
    public void UpdatePlayerTrForScene(string sceneName, Vector3 position, Vector3 rotation)
    {
        PlayerTr existingData = progressData.playerTr.FirstOrDefault(data => data.scene_Name == sceneName);

        if (existingData != null)
        {
            //기존 데이터 업데이트
            existingData.rt = rotation;
            existingData.tr = position;

            if(CommonUIManager.instance.uiManager is SchoolUIManager)
            {
                if (IsActionCompleted(ActionType.GetLockerKey) && !IsActionCompleted(ActionType.GetOutOfLocker))
                {
                    SchoolUIManager schoolUIManager = CommonUIManager.instance.uiManager as SchoolUIManager;
                    existingData.tr = schoolUIManager.playerRespawnPoints[0].position;
                    existingData.rt = schoolUIManager.playerRespawnPoints[0].rotation.eulerAngles;
                }
                else if (IsActionCompleted(ActionType.EnteredBackRoom) && !IsActionCompleted(ActionType.ClearBackRoom))
                {
                    SchoolUIManager schoolUIManager = CommonUIManager.instance.uiManager as SchoolUIManager;
                    existingData.tr = schoolUIManager.playerRespawnPoints[1].position;
                    existingData.rt = schoolUIManager.playerRespawnPoints[1].rotation.eulerAngles;
                }
                else if (IsActionCompleted(ActionType.ClearLockerRoom) && !IsActionCompleted(ActionType.FinishFinalChase))
                {
                    SchoolUIManager schoolUIManager = CommonUIManager.instance.uiManager as SchoolUIManager;
                    existingData.tr = schoolUIManager.playerRespawnPoints[2].position;
                    existingData.rt = schoolUIManager.playerRespawnPoints[2].rotation.eulerAngles;
                }
                else if (IsActionCompleted(ActionType.FinishFinalChase))
                {
                    SchoolUIManager schoolUIManager = CommonUIManager.instance.uiManager as SchoolUIManager;
                    existingData.tr = schoolUIManager.playerRespawnPoints[3].position;
                    existingData.rt = schoolUIManager.playerRespawnPoints[3].rotation.eulerAngles;
                    schoolUIManager.activeObjs[23].GetComponent<Collider>().enabled = true; // 엘리베이터 열기 버튼
                }
            }

            Debug.Log($"[{sceneName}] Update 플레이어 위치/회전 정보 업데이트: {position}, {rotation}");
        }
        
    }

    // ProgressData의 각 씬별 플레이어 위치값 저장
    public void SavePlayerTr()
    {
        if (PlayerController.instance != null)
        {
            string currentSceneName = progressData.scene;
            Vector3 currentPosition = PlayerController.instance.transform.position;
            Vector3 currentRotation = PlayerController.instance.transform.eulerAngles;

            UpdatePlayerTrForScene(currentSceneName, currentPosition, currentRotation);
        }
        
    }
}


[System.Serializable]
public class PlayerTr
{
    public string scene_Name;
    public Vector3 tr;
    public Vector3 rt;
}

// 구버전 세이브(save.json) 호환용. 로드 시 completedActions 로 변환할 때만 사용
[System.Serializable]
public class ActionStatus
{
    public ActionType actionType;
    public bool isCompleted;
}
