using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

[RequireComponent(typeof(Animator))]
public class SensorCharacterController : MonoBehaviour
{
    [Header("Brújula")]
    [SerializeField] float headingOffset = 90f;
    [SerializeField] float rotationSpeed = 4f;

    [Header("Movimiento (acelerómetro)")]
    [SerializeField] float maxSpeed = 3f;
    [SerializeField] float deadZone = 0.1f;
    [SerializeField] float tiltGain = 2f;
    [Range(0.01f, 1f)] [SerializeField] float tiltSmoothing = 0.2f;
    [SerializeField] float calibrationDelay = 1.5f;

    [Header("Rango GPS")]
    [SerializeField] bool useRangeCheck = true;
    [SerializeField] double minLatitude = 28.4800;
    [SerializeField] double maxLatitude = 28.4900;
    [SerializeField] double minLongitude = -16.3300;
    [SerializeField] double maxLongitude = -16.3100;
    [SerializeField] float deathAfterSeconds = 5f;

    [Header("Acciones")]
    [SerializeField] float jumpThreshold = 0.6f;
    [SerializeField] float jumpCooldown = 0.8f;
    [SerializeField] float attackCooldown = 0.5f;

    Animator anim;
    Vector3 tilt, baseline, gravityEstimate;
    bool tiltInitialized;
    float startTime, outsideTimer, nextJump, nextAttack, actionLock;
    bool dead;

    IEnumerator Start()
    {
        anim = GetComponent<Animator>();
        anim.applyRootMotion = false;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        startTime = Time.time;

        if (Accelerometer.current != null && !Accelerometer.current.enabled)
            InputSystem.EnableDevice(Accelerometer.current);

        Input.compass.enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
            float t = 0f;
            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation) && t < 30f)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
#endif
        if (Input.location.isEnabledByUser)
        {
            Input.location.Start(1f, 0.5f);
            float wait = 0f;
            while (Input.location.status == LocationServiceStatus.Initializing && wait < 20f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
        }
    }

    void Update()
    {
        UpdateHeading();

        bool inRange = IsInRange();
        if (!HandleRange(inRange)) return;

        Vector3 raw;
        bool hasAccelerometer = ReadAccelerometer(out raw);

        float forward, side;
        if (hasAccelerometer)
        {
            UpdateTilt(raw);
            forward = -(tilt.z - baseline.z);
            side = tilt.x - baseline.x;
            DetectJump(raw);
        }
        else
        {
            var k = Keyboard.current;
            forward = k == null ? 0f : (k.wKey.isPressed ? 0.5f : 0f) - (k.sKey.isPressed ? 0.5f : 0f);
            side = k == null ? 0f : (k.dKey.isPressed ? 0.5f : 0f) - (k.aKey.isPressed ? 0.5f : 0f);
        }

        forward = DeadZone(forward);
        side = DeadZone(side);

        Vector3 move = new Vector3(side, 0f, forward) * tiltGain;
        move = Vector3.ClampMagnitude(move, 1f) * maxSpeed;

        DetectAttack();

        if (!Busy())
        {
            transform.Translate(move * Time.deltaTime, Space.Self);
            Play(PickAnimation(forward, side));
        }
    }

    void UpdateHeading()
    {
        float heading = Input.location.status == LocationServiceStatus.Running
            ? Input.compass.trueHeading
            : Input.compass.magneticHeading;

        Quaternion target = Quaternion.Euler(0f, -(heading + headingOffset), 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * rotationSpeed);
    }

    bool ReadAccelerometer(out Vector3 raw)
    {
        if (Accelerometer.current != null && Accelerometer.current.enabled)
        {
            raw = Accelerometer.current.acceleration.ReadValue();
            return true;
        }
        raw = Vector3.zero;
        return false;
    }

    void UpdateTilt(Vector3 raw)
    {
        if (!tiltInitialized)
        {
            tilt = raw;
            gravityEstimate = raw;
            baseline = raw;
            tiltInitialized = true;
        }
        tilt = Vector3.Lerp(tilt, raw, tiltSmoothing);
        gravityEstimate = Vector3.Lerp(gravityEstimate, raw, 0.05f);

        if (Time.time - startTime < calibrationDelay) baseline = tilt;
    }

    public void Calibrate() => baseline = tilt;

    float DeadZone(float v) => Mathf.Abs(v) < deadZone ? 0f : v;

    void DetectJump(Vector3 raw)
    {
        if (Time.time < nextJump) return;

        Vector3 linear = raw - gravityEstimate;
        Vector3 up = -gravityEstimate.normalized;
        float vertical = Vector3.Dot(linear, up);

        if (vertical > jumpThreshold)
        {
            anim.SetTrigger("Jump");
            nextJump = Time.time + jumpCooldown;
            actionLock = 0.15f;
        }
    }

    void DetectAttack()
    {
        if (Time.time < nextAttack) return;

        bool tapped = false;
        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) tapped = true;
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) tapped = true;

        if (tapped)
        {
            anim.SetTrigger("Attack");
            nextAttack = Time.time + attackCooldown;
            actionLock = 0.15f;
        }
    }

    bool IsInRange()
    {
        if (!useRangeCheck) return true;
        if (Input.location.status != LocationServiceStatus.Running) return true;

        var d = Input.location.lastData;
        return d.latitude >= minLatitude && d.latitude <= maxLatitude
            && d.longitude >= minLongitude && d.longitude <= maxLongitude;
    }

    bool HandleRange(bool inRange)
    {
        if (inRange)
        {
            if (dead)
            {
                dead = false;
                anim.ResetTrigger("Death");
                anim.CrossFade("Idle", 0.1f);
            }
            outsideTimer = 0f;
            return true;
        }

        if (dead) return false;

        outsideTimer += Time.deltaTime;
        if (outsideTimer >= deathAfterSeconds)
        {
            dead = true;
            anim.SetTrigger("Death");
            return false;
        }

        if (!Busy()) Play("Idle");
        DetectAttack();
        return false;
    }

    string PickAnimation(float forward, float side)
    {
        bool f = forward > 0f, b = forward < 0f, l = side < 0f, r = side > 0f;

        if (f && l) return "RunForwardLeft";
        if (f && r) return "RunForwardRight";
        if (f) return "RunForward";
        if (b) return "RunBackward";
        if (l) return "RunLeft";
        if (r) return "RunRight";
        return "Idle";
    }

    bool Busy()
    {
        if (actionLock > 0f)
        {
            actionLock -= Time.deltaTime;
            return true;
        }
        var s = anim.GetCurrentAnimatorStateInfo(0);
        if (IsAction(s)) return true;
        if (anim.IsInTransition(0) && IsAction(anim.GetNextAnimatorStateInfo(0))) return true;
        return false;
    }

    static bool IsAction(AnimatorStateInfo s) => s.IsName("Attack") || s.IsName("Jump") || s.IsName("Death");

    void Play(string state)
    {
        var cur = anim.GetCurrentAnimatorStateInfo(0);
        if (cur.IsName(state)) return;
        if (anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).IsName(state)) return;
        anim.CrossFade(state, 0.1f);
    }
}