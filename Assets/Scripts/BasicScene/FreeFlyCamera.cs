using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif


public class FreeFlyCamera : MonoBehaviour
{
    [Header("Toc do di chuyen")]
    [Tooltip("Toc do bay co ban (m/s)")]
    public float moveSpeed = 35f;

    [Tooltip("He so tang toc khi giu phim Shift")]
    public float fastMultiplier = 2.5f;

    [Tooltip("Toc do bay toi thieu / toi da khi chinh bang con lan chuot")]
    public float minMoveSpeed = 5f;
    public float maxMoveSpeed = 120f;
    public float scrollSpeedStep = 5f;

    [Header("Xoay goc nhin (Giu chuot phai)")]
    [Tooltip("Do nhay chuot khi xoay camera")]
    public float mouseSensitivity = 0.18f;

    [Tooltip("Gioi han goc ngang / cui de khong bi lat camera")]
    public float minPitch = -85f;
    public float maxPitch = 85f;

    [Tooltip("An va khoa con tro chuot trong luc giu chuot phai")]
    public bool lockCursorWhileRotating = true;

    [Header("Do muot")]
    [Tooltip("Do muot chuyen dong (cang cao phan hoi cang nhanh, 0 = khong lam muot)")]
    public float moveSmoothness = 12f;

    [Header("Chong xuyen dat & Gioi han ban do")]
    public bool clampToTerrain = true;

    [Tooltip("Khoang cach toi thieu cao hon mat dat Terrain va mat nuoc")]
    public float minHeightAboveGround = 2.5f;

    [Tooltip("Muc mat nuoc trong BasicScene (m)")]
    public float waterLevel = 14.2f;

    [Tooltip("Do cao bay toi da (m)")]
    public float maxHeight = 180f;

    [Tooltip("Khoang le an toan tinh tu mep Terrain vao trong (m)")]
    public float mapEdgeMargin = 15f;

    private float _yaw;
    private float _pitch;
    private Vector3 _targetPosition;

    private Vector3 _initialPosition;
    private float _initialYaw;
    private float _initialPitch;

    private void Start()
    {
        Vector3 euler = transform.eulerAngles;
        _yaw = euler.y;
        _pitch = euler.x > 180f ? euler.x - 360f : euler.x;
        _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

        _targetPosition = transform.position;

        // Luu vi tri & goc nhin ban dau de reset bang phim R
        _initialPosition = _targetPosition;
        _initialYaw = _yaw;
        _initialPitch = _pitch;
    }

    private void Update()
    {
        HandleReset();
        HandleRotation();
        HandleSpeedScroll();
        HandleMovement();
    }

    private void OnDisable()
    {
        ReleaseCursor();
    }

    private void HandleReset()
    {
        if (WasResetPressed())
        {
            _targetPosition = _initialPosition;
            _yaw = _initialYaw;
            _pitch = _initialPitch;
            transform.position = _initialPosition;
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }
    }

    private void HandleRotation()
    {
        bool rotating = IsRightMouseHeld();

        if (lockCursorWhileRotating)
        {
            if (rotating && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else if (!rotating && Cursor.lockState == CursorLockMode.Locked)
            {
                ReleaseCursor();
            }
        }

        if (!rotating) return;

        Vector2 delta = GetMouseDelta();
        _yaw += delta.x * mouseSensitivity;
        _pitch -= delta.y * mouseSensitivity;
        _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
    }

    private void HandleSpeedScroll()
    {
        float scroll = GetMouseScrollNotches();
        if (Mathf.Abs(scroll) > 0.001f)
        {
            moveSpeed = Mathf.Clamp(moveSpeed + scroll * scrollSpeedStep, minMoveSpeed, maxMoveSpeed);
        }
    }

    private void HandleMovement()
    {
        Vector3 input = GetMoveInput();
        float speed = moveSpeed * (IsFastHeld() ? fastMultiplier : 1f);

        if (input.sqrMagnitude > 0.0001f)
        {
            Vector3 moveDir =
                transform.forward * input.z +
                transform.right * input.x +
                Vector3.up * input.y;

            if (moveDir.sqrMagnitude > 1f)
                moveDir.Normalize();

            _targetPosition += moveDir * (speed * Time.deltaTime);
        }

        if (clampToTerrain)
        {
            _targetPosition = ClampPositionToLandscape(_targetPosition);
        }

        if (moveSmoothness > 0f)
        {
            float t = 1f - Mathf.Exp(-moveSmoothness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, _targetPosition, t);
        }
        else
        {
            transform.position = _targetPosition;
        }
    }

    private Vector3 ClampPositionToLandscape(Vector3 pos)
    {
        Terrain terrain = Terrain.activeTerrain;
        float minY = waterLevel + minHeightAboveGround;

        if (terrain != null && terrain.terrainData != null)
        {
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = terrain.terrainData.size;

            pos.x = Mathf.Clamp(pos.x, tPos.x + mapEdgeMargin, tPos.x + tSize.x - mapEdgeMargin);
            pos.z = Mathf.Clamp(pos.z, tPos.z + mapEdgeMargin, tPos.z + tSize.z - mapEdgeMargin);

            float terrainY = terrain.SampleHeight(pos) + tPos.y;
            minY = Mathf.Max(minY, terrainY + minHeightAboveGround);
        }

        pos.y = Mathf.Clamp(pos.y, minY, maxHeight);
        return pos;
    }

    private void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }



    private Vector3 GetMoveInput()
    {
        float x = 0f, y = 0f, z = 0f;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) z -= 1f;
            if (kb.eKey.isPressed || kb.spaceKey.isPressed) y += 1f;
            if (kb.qKey.isPressed || kb.leftCtrlKey.isPressed) y -= 1f;
            return new Vector3(x, y, z);
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) z += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) z -= 1f;
        if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)) y += 1f;
        if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftControl)) y -= 1f;
#endif
        return new Vector3(x, y, z);
    }

    private bool IsFastHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
            return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
        return false;
#endif
    }

    private bool WasResetPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
            return kb.rKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.R);
#else
        return false;
#endif
    }

    private bool IsRightMouseHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null)
            return mouse.rightButton.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(1);
#else
        return false;
#endif
    }

    private Vector2 GetMouseDelta()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null)
            return mouse.delta.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 15f;
#else
        return Vector2.zero;
#endif
    }

    private float GetMouseScrollNotches()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null)
            return mouse.scroll.ReadValue().y / 120f;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mouseScrollDelta.y;
#else
        return 0f;
#endif
    }
}