using UnityEngine;
using UnityEngine.Events;
using static ProgressManager;

/// <summary>
/// E키로 상호작용했을 때, 진행도(ActionType)에 따라 이벤트를 실행하는 컴포넌트.
///
/// 사용법 (코드 수정 없이 Inspector에서 설정):
/// 1) E키로 상호작용할 오브젝트에 이 컴포넌트를 붙인다. (ActiveObject 레이어여야 함)
/// 2) Complete Action : 이 이벤트가 끝나면 "완료"로 기록할 진행도
///                      → 이미 완료된 진행도면 다시 실행되지 않음 (= 한 번만 실행)
/// 3) 조건이 필요하면 Use Required Action 체크 후 Required Action 선택
///                      → 그 진행도가 완료된 뒤에만 실행됨
/// 4) On Event        : 실행할 함수 연결 (대사, 타임라인, 오브젝트 켜기 등)
///
/// 한 오브젝트에 여러 개 붙여도 됩니다. 조건이 맞는 것만 실행됩니다.
/// </summary>
public class ActionEvent : MonoBehaviour
{
    [Header("조건 (선택)")]
    [Tooltip("체크하면 Required Action이 완료된 뒤에만 실행됩니다.")]
    public bool useRequiredAction = false;
    public ActionType requiredAction;

    [Header("실행 후 완료 처리할 진행도")]
    [Tooltip("이미 완료된 진행도면 이벤트는 실행되지 않습니다.")]
    public ActionType completeAction;

    [Header("실행할 내용")]
    public UnityEvent onEvent;

    public bool test = false;

    // RayCast_Aim에서 E키를 눌렀을 때 호출합니다.
    public void TryRun()
    {
        Debug.Log("TryRun() 호출됨");
        if (test)
        {
            Debug.Log($"[ActionEvent] {name} → {completeAction} 실행");
            onEvent?.Invoke();
            return;
        }

        if (ProgressManager.Instance == null)
            return;

        // 이미 완료된 이벤트면 실행 안 함
        if (ProgressManager.Instance.IsActionCompleted(completeAction))
            return;

        // 조건 진행도가 아직이면 실행 안 함
        if (useRequiredAction && !ProgressManager.Instance.IsActionCompleted(requiredAction))
            return;

        Debug.Log($"[ActionEvent] {name} → {completeAction} 실행");
        ProgressManager.Instance.CompletedAction(completeAction);
        onEvent?.Invoke();
    }
}
