using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Dieu khien o to su dung vat ly that (Rigidbody co trong luc + chan dia hinh doc & vat can).
/// - W/S hoac Mui ten Len/Xuong: chay tien / lui
/// - A/D hoac Mui ten Trai/Phai: re trai / phai
/// - Space: phanh | Shift: tang toc
/// - Tu dong dong bo toc do quay 4 banh xe voi Animator parameter "WheelSpeed".
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class SimpleCarDrive : MonoBehaviour
{
    [Header("Thong so lai xe")]
    public float maxSpeed = 20f;
    public float reverseSpeed = 9f;
    public float acceleration = 22f;
    public float deceleration = 16f;
    public float brakeDeceleration = 40f;
    public float boostMultiplier = 1.45f;
    public float turnSpeed = 95f;

    [Header("Trong luc & chan dia hinh / vat can")]
    [Tooltip("Bat/tat quyen lai xe (tu dong bat khi chuyen sang CarCamera)")]
    public bool controlEnabled = false;

    [Tooltip("Goc doc dia hinh toi da xe leo duoc (do). Doc hon goc nay xe se bi chan!")]
    public float maxClimbSlope = 32f;

    [Tooltip("Luc hut bam mat dat nhe de xe chay muot khong nay khi xuong doc")]
    public float extraGravity = 14f;

    [Tooltip("Khoang cach do vat can / vach dia hinh phia truoc dau xe")]
    public float obstacleCheckDistance = 0.65f;

    [Header("Animation quay banh xe")]
    public string wheelSpeedParam = "WheelSpeed";
    public float wheelAnimMultiplier = 3.5f;

    private Rigidbody _rb;
    private BoxCollider _boxCol;
    private Animator _animator;

    private float _throttleInput;
    private float _steerInput;
    private bool _brakeHeld;
    private bool _boostHeld;

    private float _targetSpeed;
    private bool _isGrounded;
    private Vector3 _groundNormal = Vector3.up;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _boxCol = GetComponent<BoxCollider>();
        _animator = GetComponent<Animator>();

        ConfigurePhysics();
    }

    private void ConfigurePhysics()
    {
        if (_rb == null) return;
        _rb.useGravity = true;
        _rb.isKinematic = false;
        _rb.mass = 1200f;
        _rb.linearDamping = 0.25f;
        _rb.angularDamping = 5f;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Giu xe thang dung khong bi lat ngua nhung van chiu trong luc roi & va cham vat ly that
        _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    private void Update()
    {
        if (controlEnabled)
        {
            _throttleInput = GetVerticalInput();
            _steerInput = GetHorizontalInput();
            _brakeHeld = IsBrakeHeld();
            _boostHeld = IsBoostHeld();
        }
        else
        {
            _throttleInput = 0f;
            _steerInput = 0f;
            _brakeHeld = true;
            _boostHeld = false;
        }

        UpdateWheelAnimation();
    }

    private void FixedUpdate()
    {
        if (_rb == null) return;

        CheckGround();

        // Them trong luc phu de xe bam mat dat chan thuc (khong bay lo lung)
        _rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);

        float currentForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);

        if (_isGrounded)
        {
            float topSpeed = maxSpeed * (_boostHeld ? boostMultiplier : 1f);

            if (_brakeHeld)
            {
                _targetSpeed = Mathf.MoveTowards(currentForwardSpeed, 0f, brakeDeceleration * Time.fixedDeltaTime);
            }
            else if (_throttleInput > 0.01f)
            {
                _targetSpeed = Mathf.MoveTowards(currentForwardSpeed, topSpeed * _throttleInput, acceleration * Time.fixedDeltaTime);
            }
            else if (_throttleInput < -0.01f)
            {
                _targetSpeed = Mathf.MoveTowards(currentForwardSpeed, reverseSpeed * _throttleInput, acceleration * Time.fixedDeltaTime);
            }
            else
            {
                _targetSpeed = Mathf.MoveTowards(currentForwardSpeed, 0f, deceleration * Time.fixedDeltaTime);
            }

            // 1. Kiem tra doc dia hinh: neu dang co leo doc qua cao (> maxClimbSlope) thi chan lai!
            float slopeAngle = Vector3.Angle(_groundNormal, Vector3.up);
            Vector3 uphillDir = Vector3.ProjectOnPlane(Vector3.up, _groundNormal).normalized;
            Vector3 moveDir = _targetSpeed >= 0f ? transform.forward : -transform.forward;

            if (slopeAngle > maxClimbSlope && Vector3.Dot(moveDir, uphillDir) > 0.15f)
            {
                _targetSpeed = 0f;
            }

            // 2. Kiem tra vat can / vach nui / tuong nha ngay phia truoc huong chay
            if (Mathf.Abs(_targetSpeed) > 0.05f && IsBlockedAhead(moveDir))
            {
                _targetSpeed = 0f;
            }

            // 3. Re trai / phai khi xe dang co van toc
            if (Mathf.Abs(currentForwardSpeed) > 0.25f && Mathf.Abs(_steerInput) > 0.01f)
            {
                float dirSign = currentForwardSpeed >= 0f ? 1f : -1f;
                float speedFactor = Mathf.Clamp01(Mathf.Abs(currentForwardSpeed) / 4f);
                float yawDelta = _steerInput * turnSpeed * speedFactor * dirSign * Time.fixedDeltaTime;
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
            }

            // 4. Ap dung van toc theo mat phang dia hinh (giu nguyen van toc Y cua trong luc khi roi xuong doc)
            Vector3 slopeForward = Vector3.ProjectOnPlane(transform.forward, _groundNormal).normalized;
            Vector3 desiredVel = slopeForward * _targetSpeed;

            // Khong day xe bay len khoi mat dat; giu trong luc tu nhien
            float velY = _rb.linearVelocity.y;
            if (desiredVel.y < velY)
                velY = desiredVel.y;
            else if (slopeAngle <= maxClimbSlope && desiredVel.y > 0f)
                velY = Mathf.Max(velY, desiredVel.y);

            _rb.linearVelocity = new Vector3(desiredVel.x, velY, desiredVel.z);
        }
    }

    private void CheckGround()
    {
        Vector3 origin = transform.position + Vector3.up * 0.85f;
        float maxDist = 1.45f;

        RaycastHit[] hits = Physics.SphereCastAll(origin, 0.35f, Vector3.down, maxDist);
        bool found = false;
        float bestDist = float.MaxValue;
        Vector3 bestNormal = Vector3.up;

        foreach (var hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (hit.collider.isTrigger) continue;
            if (hit.distance < bestDist)
            {
                bestDist = hit.distance;
                bestNormal = hit.normal;
                found = true;
            }
        }

        _isGrounded = found;
        _groundNormal = found ? bestNormal : Vector3.up;
    }

    private bool IsBlockedAhead(Vector3 moveDir)
    {
        Vector3 halfExtents = _boxCol != null
            ? Vector3.Scale(_boxCol.size * 0.44f, transform.lossyScale)
            : new Vector3(0.95f, 0.55f, 2.0f);

        // Nang hop quet len mot chut de khong vuong vao mep dat phang duoi banh xe
        Vector3 center = _boxCol != null
            ? transform.TransformPoint(_boxCol.center + Vector3.up * 0.28f)
            : transform.position + Vector3.up * 1.0f;

        RaycastHit[] hits = Physics.BoxCastAll(center, new Vector3(halfExtents.x, halfExtents.y * 0.65f, 0.25f), moveDir, transform.rotation, halfExtents.z + obstacleCheckDistance);
        foreach (var hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (hit.collider.isTrigger) continue;

            // Neu cham tuong dung hoac suon dia hinh doc hon maxClimbSlope thi CHAN!
            float hitSlope = Vector3.Angle(hit.normal, Vector3.up);
            if (hitSlope > maxClimbSlope)
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateWheelAnimation()
    {
        if (_animator == null || _rb == null || string.IsNullOrEmpty(wheelSpeedParam)) return;
        float actualForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
        if (Mathf.Abs(actualForwardSpeed) < 0.1f) actualForwardSpeed = 0f;
        float wheelVal = maxSpeed > 0.01f ? (actualForwardSpeed / maxSpeed) * wheelAnimMultiplier : 0f;
        _animator.SetFloat(wheelSpeedParam, wheelVal);
    }

    // ==================== DOC BAN PHIM (NEW INPUT SYSTEM + LEGACY) ====================

    private float GetVerticalInput()
    {
        float v = 0f;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            return v;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
#endif
        return v;
    }

    private float GetHorizontalInput()
    {
        float h = 0f;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            return h;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
#endif
        return h;
    }

    private bool IsBrakeHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null) return kb.spaceKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.Space);
#else
        return false;
#endif
    }

    private bool IsBoostHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null) return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
        return false;
#endif
    }
}
