using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Camera rieng (CarCamera) bam theo o to de lai, tach biet hoan toan voi Main Camera (toan canh).
/// - Phim [1]: Xem toan canh bang Main Camera (co FreeFlyCamera bay tu do)
/// - Phim [2]: Chuyen sang CarCamera de lai o to (WASD / Mui ten)
/// - Phim [C]: Chuyen nhanh qua lai giua 2 camera
/// </summary>
public class CarFollowCamera : MonoBehaviour
{
    [Header("Lien ket doi tuong")]
    public Camera overviewCamera;
    public Camera carCamera;
    public Transform carTarget;
    public SimpleCarDrive carDrive;

    [Header("Che do khoi dong")]
    [Tooltip("False = mo Game View o Main Camera toan canh truoc; True = vao thang CarCamera lai xe")]
    public bool startInCarCamera = false;

    [Header("Goc nhin bam sau xe")]
    public Vector3 followOffset = new Vector3(0f, 3.8f, -8.5f);
    public float lookAheadHeight = 1.6f;
    public float positionSmooth = 7f;
    public float rotationSmooth = 8f;

    private bool _usingCarCamera;
    private Behaviour _overviewFreeFly;

    private void Start()
    {
        if (carCamera == null) carCamera = GetComponent<Camera>();
        if (overviewCamera == null)
        {
            GameObject mainCamObj = GameObject.Find("Main Camera");
            if (mainCamObj != null) overviewCamera = mainCamObj.GetComponent<Camera>();
        }
        if (carDrive == null && carTarget != null)
            carDrive = carTarget.GetComponent<SimpleCarDrive>();
        if (carTarget == null && carDrive != null)
            carTarget = carDrive.transform;

        if (overviewCamera != null)
            _overviewFreeFly = overviewCamera.GetComponent("FreeFlyCamera") as Behaviour;

        SetCameraMode(startInCarCamera);
        SnapToCar();
    }

    private void Update()
    {
        if (WasKeyPressed(KeyCode.Alpha1))
        {
            SetCameraMode(false);
        }
        else if (WasKeyPressed(KeyCode.Alpha2))
        {
            SetCameraMode(true);
            SnapToCar();
        }
        else if (WasKeyPressed(KeyCode.C))
        {
            SetCameraMode(!_usingCarCamera);
            if (_usingCarCamera) SnapToCar();
        }
    }

    private void LateUpdate()
    {
        if (!_usingCarCamera || carTarget == null) return;

        Vector3 desiredPos = carTarget.TransformPoint(followOffset);

        // Khong de CarCamera chui xuong duoi mat dat Terrain
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            float minY = t.SampleHeight(desiredPos) + t.transform.position.y + 1.3f;
            if (desiredPos.y < minY) desiredPos.y = minY;
        }

        float posT = 1f - Mathf.Exp(-positionSmooth * Time.deltaTime);
        float rotT = 1f - Mathf.Exp(-rotationSmooth * Time.deltaTime);

        transform.position = Vector3.Lerp(transform.position, desiredPos, posT);

        Vector3 lookPoint = carTarget.position + Vector3.up * lookAheadHeight;
        Quaternion targetRot = Quaternion.LookRotation(lookPoint - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotT);
    }

    public void SetCameraMode(bool useCarCam)
    {
        _usingCarCamera = useCarCam;

        if (overviewCamera != null)
        {
            overviewCamera.enabled = !useCarCam;
            AudioListener al = overviewCamera.GetComponent<AudioListener>();
            if (al != null) al.enabled = !useCarCam;
        }

        if (_overviewFreeFly != null)
        {
            _overviewFreeFly.enabled = !useCarCam;
        }

        if (carCamera != null)
        {
            carCamera.enabled = useCarCam;
            AudioListener al = carCamera.GetComponent<AudioListener>();
            if (al != null) al.enabled = useCarCam;
        }

        if (carDrive != null)
        {
            carDrive.controlEnabled = useCarCam;
        }

        // Giai phong con tro chuot neu dang bi khoa o che do FreeFlyCamera
        if (useCarCam)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void SnapToCar()
    {
        if (carTarget == null) return;
        Vector3 desiredPos = carTarget.TransformPoint(followOffset);
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            float minY = t.SampleHeight(desiredPos) + t.transform.position.y + 1.3f;
            if (desiredPos.y < minY) desiredPos.y = minY;
        }
        transform.position = desiredPos;
        transform.LookAt(carTarget.position + Vector3.up * lookAheadHeight);
    }

    private bool WasKeyPressed(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            return key switch
            {
                KeyCode.Alpha1 => kb.digit1Key.wasPressedThisFrame,
                KeyCode.Alpha2 => kb.digit2Key.wasPressedThisFrame,
                KeyCode.C => kb.cKey.wasPressedThisFrame,
                _ => false
            };
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(key);
#else
        return false;
#endif
    }
}
