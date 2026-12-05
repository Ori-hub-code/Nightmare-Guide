using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityStandardAssets.Characters.FirstPerson;

/// <summary>
/// 문(Staff Room Door 등)과 E키로 상호작용하여 타임라인(PlayableDirector)을 재생하고,
/// 재생 중에는 플레이어의 이동 및 시선 회전을 잠그며 종료 시 다시 해제하는 트리거 스크립트입니다.
/// </summary>
public class DoorTimelineTrigger : MonoBehaviour
{
    [Header("타임라인 설정")]
    [Tooltip("재생할 타임라인 PlayableDirector (미지정 시 이 오브젝트에서 자동으로 가져옵니다)")]
    [SerializeField] private PlayableDirector playableDirector;

    [Tooltip("타임라인을 1회만 재생할지 여부")]
    [SerializeField] private bool playOnce = true;

    [Header("상호작용 설정")]
    [Tooltip("트리거 영역 내에서 직접 E키 입력으로 상호작용할 수 있도록 허용할지 여부")]
    [SerializeField] private bool allowTriggerInteraction = true;

    [Tooltip("상호작용 키")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("플레이어 참조 (비어있으면 자동 탐색)")]
    [SerializeField] private PlayerController playerController;

    [Header("이벤트")]
    public UnityEvent onTimelineStarted;
    public UnityEvent onTimelineStopped;

    private bool isPlaying = false;
    private bool hasPlayed = false;
    private bool isPlayerInRange = false;

    private void Awake()
    {
        if (playableDirector == null)
        {
            playableDirector = GetComponent<PlayableDirector>();
        }

        FindPlayerComponents();
    }

    private void OnEnable()
    {
        if (playableDirector != null)
        {
            playableDirector.stopped += OnDirectorStopped;
        }
    }

    private void OnDisable()
    {
        if (playableDirector != null)
        {
            playableDirector.stopped -= OnDirectorStopped;
        }

        // 재생 도중 비활성화될 경우 플레이어 조작 복구
        if (isPlaying)
        {
            UnlockPlayer();
        }
    }

    private void Update()
    {
        // 트리거 영역 내에서 E키를 직접 누를 경우 상호작용
        if (allowTriggerInteraction && isPlayerInRange && !isPlaying)
        {
            if (Input.GetKeyDown(interactKey))
            {
                TriggerTimeline();
            }
        }
    }

    /// <summary>
    /// 타임라인 재생 및 플레이어 조작 잠금을 시작합니다.
    /// E키 조준으로 실행하려면 ActionEvent의 On Event에 이 함수를 연결하세요.
    /// </summary>
    public void TriggerTimeline()
    {
        if (isPlaying)
            return;

        if (playOnce && hasPlayed)
            return;

        if (playableDirector == null)
        {
            Debug.LogWarning($"[DoorTimelineTrigger] {gameObject.name}에 할당된 PlayableDirector가 없습니다.", this);
            return;
        }

        isPlaying = true;
        hasPlayed = true;

        // 플레이어 조작 잠금 (이동 및 시선 회전)
        LockPlayer();

        // 타임라인 재생
        playableDirector.time = 0;
        playableDirector.Play();

        onTimelineStarted?.Invoke();
    }

    /// <summary>
    /// 타임라인 재생이 종료되었을 때(director.stopped) 호출됩니다.
    /// </summary>
    private void OnDirectorStopped(PlayableDirector director)
    {
        if (director != playableDirector)
            return;

        UnlockPlayer();

        onTimelineStopped?.Invoke();
    }

    /// <summary>
    /// 플레이어 이동(PlayerController)과 시선 회전(Camera_Rt)을 잠급니다.
    /// </summary>
    private void LockPlayer()
    {
        EnsurePlayerComponents();

        // 1. 이동 잠금 (CharacterController 비활성화 및 PlayerController 컴포넌트 비활성화)
        if (playerController != null)
        {
            playerController.Close_PlayerController();
            playerController.enabled = false;
        }

        // 2. 시선 회전(마우스 룩) 잠금
        if (Camera_Rt.instance != null)
        {
            Camera_Rt.instance.Close_Camera();
        }
    }

    /// <summary>
    /// 플레이어 이동 및 시선 회전 잠금을 해제합니다.
    /// </summary>
    private void UnlockPlayer()
    {
        isPlaying = false;

        EnsurePlayerComponents();

        // 1. 이동 잠금 해제 (PlayerController 컴포넌트 활성화 및 CharacterController 활성화)
        if (playerController != null)
        {
            playerController.enabled = true;
            playerController.Open_PlayerController();
        }

        // 2. 시선 회전(마우스 룩) 잠금 해제
        if (Camera_Rt.instance != null)
        {
            Camera_Rt.instance.Open_Camera();
        }
    }

    private void FindPlayerComponents()
    {
        if (playerController == null)
        {
            playerController = PlayerController.instance != null
                ? PlayerController.instance
                : UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        }
    }

    private void EnsurePlayerComponents()
    {
        if (playerController == null)
        {
            FindPlayerComponents();
        }
    }

    #region 트리거 콜라이더 감지 (선택적 근접 상호작용 지원)
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
        {
            isPlayerInRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
        {
            isPlayerInRange = false;
        }
    }
    #endregion
}
