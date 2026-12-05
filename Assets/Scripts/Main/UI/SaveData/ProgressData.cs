using System.Collections.Generic;
using System;
using UnityEngine;

using static SchoolUIManager;
using static CommonUIManager;
using static TimeLineManager;


[CreateAssetMenu(fileName = "ProgressData", menuName = "Game/ProgressData")]
public class ProgressData : ScriptableObject
{

    [Header("새 게임인지 판별")]
    public bool newGame = true;
    [Header("진행 씬")]
    public string scene;
    [Header("진행도 예: 챕터_서브_노드 형식")]
    public string storyProgress = "0_0_0";
    [Header("완료한 Action 목록 (목록에 없으면 미완료)")]
    public List<ProgressManager.ActionType> completedActions = new List<ProgressManager.ActionType>();

    // 조회용 캐시 (저장되지 않음). completedActions 와 항상 같은 내용을 유지
    [NonSerialized] private HashSet<ProgressManager.ActionType> completedSet;

    [Header("플레이어 위치")]
    public Vector3 playerPosition = new Vector3(-550, -67, 278);
    public Vector3 playerEulerAngles;
    public List<PlayerTr> playerTr;

    [Header("Player")]
    public int sanchi = 0;
    public string postProcessingName;
    public string fogName;
    public bool hideInLocker;
    [Header("MainUIManager")]
    public List<String> mainInventoryDatas;
    [Header("SchoolUIManager")]
    public List<String> schoolInventoryDatas;
    [Header("CommonUIManager")]
    public List<SavePhoneData> phoneDatas;
    public float bgVolume = 0.5f;
    public float effectVolume = 0.5f;
    public float characterVolume= 0.5f;
    public bool isFullScreen = true;
    public string language = "en";
    [Header("CSVRoad_Story")]
    public string quest;
    [Header("TimeLine")]
    public List<TimelineEntry> timelineWatchedList;

    // 초기화 기능
    public void ResetProgress()
    {
        storyProgress = "0_0_0";
        playerPosition = Vector3.zero;
    }

    public bool IsActionCompleted(ProgressManager.ActionType type)
    {
        return CompletedSet.Contains(type);
    }

    public void CompleteAction(ProgressManager.ActionType type)
    {
        if (CompletedSet.Add(type))
            completedActions.Add(type);
    }

    // 완료 목록 전체 교체 (로드 / 새 게임). null 이면 빈 목록
    public void SetCompletedActions(IEnumerable<ProgressManager.ActionType> actions)
    {
        completedSet = actions != null
            ? new HashSet<ProgressManager.ActionType>(actions)
            : new HashSet<ProgressManager.ActionType>();
        completedActions = new List<ProgressManager.ActionType>(completedSet);
    }

    // 인스펙터 수정 등으로 리스트가 직접 바뀐 경우를 대비해 개수가 다르면 다시 만듦
    private HashSet<ProgressManager.ActionType> CompletedSet
    {
        get
        {
            if (completedActions == null)
                completedActions = new List<ProgressManager.ActionType>();

            if (completedSet == null || completedSet.Count != completedActions.Count)
                SetCompletedActions(completedActions);

            return completedSet;
        }
    }
}
