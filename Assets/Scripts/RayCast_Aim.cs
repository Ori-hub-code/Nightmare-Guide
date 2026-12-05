using UnityEngine;
using UnityStandardAssets.Characters.FirstPerson;
using static ProgressManager;

/// <summary>
/// 플레이어 카메라에서 레이를 쏴 조준한 오브젝트와 상호작용합니다.
///
/// E키를 누르면 Interact(obj)가 실행되고, 순서는 이렇습니다.
///   ① 태그에 맞는 기본 동작 실행   (switch 문 → 아래 함수들)
///   ② ActionEvent 컴포넌트 실행    (진행도 조건에 맞으면 Inspector에 연결한 이벤트 실행)
///   ③ StoryInteractable 실행       (대사)
///
/// 새 태그 동작 추가 : switch에 case 한 줄 + 함수 하나 추가
/// 진행도 이벤트 추가 : 코드 수정 없이 오브젝트에 ActionEvent 컴포넌트 추가
/// </summary>
public class RayCast_Aim : MonoBehaviour
{
    public float maxRayDistance = 5f; // 조준 가능한 최대 거리
    public GameObject flashlight;
    public bool isProcessingInteraction = false; // NextScene 중복 이동 방지

    private OutlineObject previousOutline; // 직전에 하이라이트한 오브젝트
    private int activeObjectMask;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        activeObjectMask = LayerMask.GetMask("ActiveObject");
    }

    private void Update()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, activeObjectMask))
        {
            HandleHover(hit.collider.GetComponent<OutlineObject>());
            SetInteractionUI(true);

            if (Input.GetKeyDown(KeyCode.E))
                Interact(hit.transform.gameObject);
        }
        else
        {
            SetInteractionUI(false);

            if (previousOutline != null)
            {
                previousOutline.enabled = false;
                previousOutline = null;
            }
        }

        if (Input.GetKeyDown(KeyCode.F))
            ToggleFlashlight();
    }

    // ───────────────────────── E키 상호작용 ─────────────────────────

    void Interact(GameObject obj)
    {
        // 연타 방지: 일단 콜라이더를 끄고, 다시 써야 하는 오브젝트만 켭니다.
        Collider objCollider = obj.GetComponent<Collider>();
        if (objCollider != null)
            objCollider.enabled = false;

        bool keepColliderOn = true; // true면 처리 후 콜라이더를 다시 켬

        // ① 태그별 기본 동작
        switch (obj.tag)
        {
            case "NextScene":      GoNextScene(obj);       keepColliderOn = true;  break;
            case "GoNightMare":    GoNightmare(obj);       keepColliderOn = false; break;
            case "maze_Btn":       Chapter1_Maze(obj);     keepColliderOn = false; break;
            case "Locker":         Locker(obj);            keepColliderOn = false; break;
            case "Door":           OpenDoor(obj);          keepColliderOn = true;  break;
            case "SpecialDoor":    OpenSpecialDoor(obj);   keepColliderOn = true;  break;
            case "CellPhone":      TouchCellPhone(obj);    keepColliderOn = false; break;
            case "ElevatorButton": ElevatorButton(obj);    keepColliderOn = false; break;
            case "HintObj":        HintEvent(obj);         keepColliderOn = true;  break;
            case "DropItem":       PickUpItem(obj);        keepColliderOn = false; break;
            case "EthanLocker":    EthanLocker(obj);       keepColliderOn = false; break;
            case "Flashlight":     PickUpFlashlight(obj);  keepColliderOn = false; break;
            case "Ending":         StartEnding(obj);       keepColliderOn = false; break;
            default:               /* 태그 동작 없음 */    keepColliderOn = true;  break;
        }

        // ② 진행도 이벤트 (ActionEvent가 여러 개면 전부 검사)
        foreach (ActionEvent actionEvent in obj.GetComponents<ActionEvent>())
            actionEvent.TryRun();

        // ③ 스토리 대사
        if (StoryCheck(obj))
            keepColliderOn = true;

        if (keepColliderOn && objCollider != null)
            objCollider.enabled = true;
    }

    // ───────────────────────── 태그별 동작 ─────────────────────────

    void GoNextScene(GameObject obj)
    {
        if (isProcessingInteraction)
            return;

        NextScene next = obj.GetComponent<NextScene>();
        if (next == null)
            return;

        isProcessingInteraction = true;
        LockPlayer();
        next.Next_Scene();
    }

    void GoNightmare(GameObject obj)
    {
        NextScene next = obj.GetComponent<NextScene>();
        if (next == null)
            return;

        LockPlayer();
        next.GoNightMareTimeLine();
    }

    public void Chapter1_Maze(GameObject obj)
    {
        Maze_Button mazeButton = obj.GetComponent<Maze_Button>();
        if (mazeButton != null)
            mazeButton.Select_Btn();
    }

    public void Locker(GameObject obj)
    {
        Locker lockerObj = obj.GetComponent<Locker>();
        if (lockerObj == null || ProgressManager.Instance == null)
            return;

        if (lockerObj.isMovingToLocker || lockerObj.outMovingToLocker)
            return;

        if (!ProgressManager.Instance.progressData.hideInLocker)
        {
            lockerObj.isMovingToLocker = true; // 밖에서 누르면 들어가 숨기
            lockerObj.PlayerHide();
        }
        else
        {
            lockerObj.OpenLocker(); // 숨어 있으면 나오기
        }

        lockerObj.StartMoveToTarget();

        if (SoundManager.instance != null)
            SoundManager.instance.PlayDoorOpen();
    }

    // 일반 문: Door 컴포넌트가 꺼져 있으면 잠긴 문
    void OpenDoor(GameObject obj)
    {
        if (IsLockedDoor(obj))
            return;

        DoorCheck(obj);
    }

    // 특수 문: 문 이름으로 어떤 문인지 구분
    void OpenSpecialDoor(GameObject obj)
    {
        if (IsLockedDoor(obj))
            return;

        if (obj.name.Contains("Janitor's office"))
            JanitorOfficeDoor(obj);
        else if (obj.name.Contains("Lounge Door"))
            LoungeDoor(obj);
        else if (obj.name.Contains("Ethan's Hospital Room Door"))
            EthanHospitalDoor(obj);
        else
            DoorCheck(obj); // 이름이 목록에 없으면 일반 문처럼 열기
    }

    // 관리실 문: 열쇠가 있거나, 이미 들어간 적 있으면 열림
    void JanitorOfficeDoor(GameObject obj)
    {
        SchoolUIManager schoolUI = GetSchoolUI();
        if (schoolUI == null || schoolUI.items == null || schoolUI.items.Count <= 1 || schoolUI.items[1] == null)
            return;

        if (schoolUI.CheckItem(schoolUI.items[1].name))
        {
            if (SoundManager.instance != null) SoundManager.instance.KeySuccessSound();

            DoorCheck(obj);
            obj.tag = "Door"; // 이후에는 일반 문
            schoolUI.UseItem(schoolUI.items[1]);
            CompleteAction(ActionType.EnteredControlRoom);
        }
        else if (IsDone(ActionType.EnteredControlRoom))
        {
            DoorCheck(obj);
        }
        else if (SoundManager.instance != null)
        {
            SoundManager.instance.KeyFailSound();
        }
    }

    // 라운지 문: 진행도에 따라 포탈룸 트리거를 켜거나, 문을 닫음
    void LoungeDoor(GameObject obj)
    {
        SchoolUIManager schoolUI = GetSchoolUI();
        if (schoolUI == null)
            return;

        if (IsDone(ActionType.LeaveEthan))
        {
            if (CSVRoad_Story.instance != null)
                CSVRoad_Story.instance.OnSelectChapter("1_1_0");

            schoolUI.activeObjs[8].SetActive(true); // Portal Room 입장 트리거
            DoorCheck(obj);
        }
        else if (IsDone(ActionType.FirstMeetMonster))
        {
            Door door = obj.GetComponent<Door>();
            DoorCheck(obj);

            if (door != null && !door.doorState && schoolUI.enterLounge)
                schoolUI.CloseLoungeDoor();
        }
        else
        {
            DoorCheck(obj);
        }
    }

    // 이선 병실 문: 제임스를 만난 뒤에는 타임라인도 재생
    void EthanHospitalDoor(GameObject obj)
    {
        DoorCheck(obj);

        if (!IsDone(ActionType.FirstMeetJames))
            return;

        MainUIManager mainUI = CommonUIManager.instance != null ? CommonUIManager.instance.uiManager as MainUIManager : null;
        if (mainUI != null && TimeLineManager.instance != null)
            mainUI.StartTimeLine(TimeLineManager.instance.playableAssets[5]);
    }

    public void DoorCheck(GameObject obj)
    {
        LockerRoomDoor lockerRoomDoor = obj.GetComponent<LockerRoomDoor>();
        Door door = obj.GetComponent<Door>();

        if (lockerRoomDoor != null) // 탈의실처럼 전용 문 스크립트가 있으면 우선
        {
            lockerRoomDoor.OpenLockerDoor();
            lockerRoomDoor.Select_Door();
        }
        else if (door != null)
        {
            door.Select_Door();
        }
        else
        {
            Debug.LogWarning($"{obj.name}에 Door 컴포넌트가 없습니다.");
        }
    }

    public void TouchCellPhone(GameObject obj)
    {
        CellPhone cellPhone = obj.GetComponent<CellPhone>();
        if (cellPhone == null)
            return;

        if (obj.name.Contains("Steven"))
        {
            if (CommonUIManager.instance != null)
                CommonUIManager.instance.stevenPhone.hasPhone = true;

            if (ProgressManager.Instance != null)
            {
                ProgressManager.Instance.progressData.phoneDatas[0].hasPhone = true;
                ProgressManager.Instance.progressData.storyProgress = "clear";
                ProgressManager.Instance.progressData.newGame = false;
            }
        }
        else if (cellPhone.schoolUIManager != null)
        {
            // 오브젝트 이름에 들어 있는 인물 이름(Ethan, David)으로 휴대폰 정보를 찾음
            SchoolUIManager schoolUI = cellPhone.schoolUIManager;
            CommonUIManager.PhoneInfos phone = schoolUI.phoneInfos.Find(info => info != null && obj.name.Contains(info.name));

            if (phone != null)
            {
                phone.hasPhone = true;

                if (phone.name == "Ethan") schoolUI.GetEthanCellPhone();
                else if (phone.name == "David") schoolUI.GetDavidCellPhone();
            }

            schoolUI.GetItem(obj);
        }

        Vector3[] cameraInfo = GetCameraInfo();
        cellPhone.UpPhone(cameraInfo[0], cameraInfo[1]); // 카메라 앞으로 이동
        LockPlayer();
    }

    public void ElevatorButton(GameObject obj)
    {
        Animator buttonAnim = obj.GetComponent<Animator>();
        buttonAnim.SetTrigger("ClickButton");
        buttonAnim.SetBool("On", true);

        SchoolUIManager schoolUI = GetSchoolUI();
        if (schoolUI == null)
            return;

        if (obj.name.Contains("Elevator_ButtonClose"))
        {
            schoolUI.FinishFinalChase();
        }
        else
        {
            // 엘리베이터 양쪽 문을 함께 엽니다.
            Animator left = schoolUI.activeObjs[25].GetComponent<Animator>();
            Animator right = schoolUI.activeObjs[26].GetComponent<Animator>();
            left.SetTrigger("StartTrigger");
            right.SetTrigger("StartTrigger");
            left.SetTrigger("OpenTrigger");
            right.SetTrigger("OpenTrigger");
        }
    }

    public void HintEvent(GameObject obj)
    {
        OpenHint hint = obj.GetComponent<OpenHint>();
        if (hint != null)
            hint.HintEvent();
    }

    void PickUpItem(GameObject obj)
    {
        SchoolUIManager schoolUI = GetSchoolUI();
        if (schoolUI != null)
            schoolUI.GetItem(obj);

        obj.SetActive(false);
    }

    // 이선 락커: 열쇠 사용 → 나온 뒤 재상호작용 → 첫 만남
    void EthanLocker(GameObject obj)
    {
        SchoolUIManager schoolUI = GetSchoolUI();
        if (schoolUI == null || ProgressManager.Instance == null)
            return;

        if (schoolUI.CheckItem("Locker Key") && !IsDone(ActionType.GetOutOfLocker))
            schoolUI.UseLockerKey();
        else if (IsDone(ActionType.GetOutOfLocker))
            schoolUI.GetOutOfLoungeLocker();
        else
            schoolUI.FirstMeetEthan(IsDone(ActionType.GetFlashlight));
    }

    void PickUpFlashlight(GameObject obj)
    {
        CompleteAction(ActionType.GetFlashlight);
        obj.SetActive(false);

        SchoolUIManager schoolUI = GetSchoolUI();
        if (schoolUI != null && schoolUI.flashlightWall != null)
            schoolUI.flashlightWall.SetActive(false);

        if (SoundManager.instance != null)
            SoundManager.instance.GetItemSound();
    }

    void StartEnding(GameObject obj)
    {
        Chap1Ending ending = obj.GetComponent<Chap1Ending>();
        if (ending != null)
            ending.StartEndingSequence();

        LockPlayer();
    }

    // StoryInteractable이 붙어 있으면 대사 실행
    public bool StoryCheck(GameObject obj)
    {
        StoryInteractable story = obj.GetComponent<StoryInteractable>();
        if (story == null)
            return false;

        return story.Interact(obj);
    }

    // ───────────────────────── 손전등 (F키) ─────────────────────────

    void ToggleFlashlight()
    {
        if (flashlight == null || ProgressManager.Instance == null)
            return;

        if (ProgressManager.Instance.progressData.hideInLocker) // 락커 안에서는 사용 불가
            return;

        if (!IsDone(ActionType.GetFlashlight))
            return;

        flashlight.SetActive(!flashlight.activeInHierarchy);

        if (SoundManager.instance != null)
            SoundManager.instance.FlashlightSound();

        // 나이트메어 안개 맵에서는 손전등을 켜면 시야가 조금 더 확보됨
        if (RenderSettings.fog && ProgressManager.Instance.progressData.fogName == "Nightmare")
            RenderSettings.fogDensity = flashlight.activeInHierarchy ? 0.25f : 0.55f;
    }

    // ───────────────────────── 공용 도우미 함수 ─────────────────────────

    // 진행도 완료 여부 (ProgressManager가 없으면 false)
    bool IsDone(ActionType action)
    {
        return ProgressManager.Instance != null && ProgressManager.Instance.IsActionCompleted(action);
    }

    void CompleteAction(ActionType action)
    {
        if (ProgressManager.Instance != null)
            ProgressManager.Instance.CompletedAction(action);
    }

    // 학교 씬의 UI 매니저 (학교 씬이 아니면 null)
    SchoolUIManager GetSchoolUI()
    {
        return CommonUIManager.instance != null ? CommonUIManager.instance.uiManager as SchoolUIManager : null;
    }

    // Door 컴포넌트가 없거나 꺼져 있으면 잠긴 문 → 실패 효과음
    bool IsLockedDoor(GameObject obj)
    {
        Door door = obj.GetComponent<Door>();
        if (door != null && door.enabled)
            return false;

        if (SoundManager.instance != null)
            SoundManager.instance.KeyFailSound();
        return true;
    }

    // 플레이어 이동/카메라 회전 잠금
    void LockPlayer()
    {
        if (PlayerController.instance != null) PlayerController.instance.Close_PlayerController();
        if (Camera_Rt.instance != null) Camera_Rt.instance.Close_Camera();
    }

    void SetInteractionUI(bool active)
    {
        if (CommonUIManager.instance != null && CommonUIManager.instance.interactionUI != null)
            CommonUIManager.instance.interactionUI.SetActive(active);
    }

    void HandleHover(OutlineObject currentOutline)
    {
        if (currentOutline != null && !currentOutline.enabled)
            currentOutline.enabled = true;

        if (previousOutline != null && previousOutline != currentOutline)
            previousOutline.enabled = false;

        previousOutline = currentOutline;
    }

    // 휴대폰을 카메라 앞쪽에 붙일 위치/회전값
    public Vector3[] GetCameraInfo()
    {
        Vector3 cameraPos = transform.position;
        Vector3 cameraRotate = transform.eulerAngles;
        Vector3 cameraForward = transform.forward;

        // 위를 보면 휴대폰이 조금 내려가고, 아래를 보면 조금 올라감
        float yOffset = Mathf.Sin(cameraRotate.x * Mathf.Deg2Rad) * Mathf.Sign(cameraRotate.x) * -0.35f;

        return new Vector3[]
        {
            cameraPos + new Vector3(cameraForward.x * 0.35f, yOffset, cameraForward.z * 0.35f),
            new Vector3(-cameraRotate.x, 180 + cameraRotate.y, 180 + cameraRotate.z)
        };
    }
}
