using UnityEngine;
using UnityEngine.Events;

public class MRCalibration : MonoBehaviour
{
    [SerializeField] private OVRCameraRig ovrCameraRig;
    [SerializeField] private OVRInput.Controller controller = OVRInput.Controller.RTouch;
    [Tooltip("Botón a mantener para calibrar. Por defecto: A (Button.One). Elegir uno que no se use para seleccionar en el menú.")]
    [SerializeField] private OVRInput.Button calibrateButton = OVRInput.Button.One;
    [SerializeField] private float holdDuration = 0.8f;
    [SerializeField] private float rayLength = 5f;
    [SerializeField] private Material rayMaterial;

    [Header("Colores del rayo")]
    [SerializeField] private Color idleColor = new(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color holdingColor = Color.yellow;
    [SerializeField] private Color doneColor = Color.green;
    [SerializeField] private float doneFeedbackDuration = 1f;

    [Header("Eventos")]
    public UnityEvent OnCalibrated;

    private enum State { Idle, Holding, Done }
    private State state = State.Idle;
    private float holdTimer;
    private float doneFeedbackTimer;
    private LineRenderer ray;

    // Buffer de muestras para promediar la dirección durante el hold
    private const int MaxSamples = 30;
    private readonly Vector3[] aimSamples = new Vector3[MaxSamples];
    private int sampleCount;

    private void Awake()
    {
        if (!ovrCameraRig)
            ovrCameraRig = FindAnyObjectByType<OVRCameraRig>();

        SetupLineRenderer();
    }

    private void Update()
    {
        UpdateRay();

        switch (state)
        {
            case State.Idle:
                if (OVRInput.GetDown(calibrateButton, controller))
                    StartHolding();
                break;

            case State.Holding:
                if (!OVRInput.Get(calibrateButton, controller))
                {
                    // Soltó antes de tiempo — cancela
                    state = State.Idle;
                    SetRayColor(idleColor);
                    break;
                }

                holdTimer += Time.deltaTime;
                if (sampleCount < MaxSamples)
                    aimSamples[sampleCount++] = GetAimForwardWorld();

                if (holdTimer >= holdDuration)
                    CompleteCalibration();
                break;

            case State.Done:
                doneFeedbackTimer -= Time.deltaTime;
                if (doneFeedbackTimer <= 0f)
                {
                    OVRInput.SetControllerVibration(0f, 0f, controller);
                    state = State.Idle;
                    SetRayColor(idleColor);
                }
                break;
        }
    }

    private void StartHolding()
    {
        state = State.Holding;
        holdTimer = 0f;
        sampleCount = 0;
        SetRayColor(holdingColor);
    }

    private void CompleteCalibration()
    {
        // Promediar las muestras acumuladas
        var avg = Vector3.zero;
        for (var i = 0; i < sampleCount; i++)
            avg += aimSamples[i];

        if (sampleCount == 0) return;
        avg /= sampleCount;

        // Proyectar al plano horizontal e ignorar pitch
        var horizontal = new Vector3(avg.x, 0f, avg.z);
        if (horizontal.sqrMagnitude < 0.001f) return; // apuntando recto arriba/abajo, ignorar

        var yaw = Vector3.SignedAngle(Vector3.forward, horizontal.normalized, Vector3.up);
        CalibrationData.Save(yaw);

        state = State.Done;
        doneFeedbackTimer = doneFeedbackDuration;
        SetRayColor(doneColor);
        OVRInput.SetControllerVibration(0.5f, 0.5f, controller);
        OnCalibrated.Invoke();

        Debug.Log($"[MRCalibration] Calibrado: yaw = {yaw:F1}°");
    }

    private Vector3 GetAimForwardWorld()
    {
        if (!ovrCameraRig) return Vector3.forward;
        var localRot = OVRInput.GetLocalControllerRotation(controller);
        var worldRot = ovrCameraRig.trackingSpace.rotation * localRot;
        return worldRot * Vector3.forward;
    }

    private void UpdateRay()
    {
        if (!ray || !ovrCameraRig) return;

        var localPos = OVRInput.GetLocalControllerPosition(controller);
        var origin = ovrCameraRig.trackingSpace.TransformPoint(localPos);
        var forward = GetAimForwardWorld();

        ray.SetPosition(0, origin);
        ray.SetPosition(1, origin + forward * rayLength);
    }

    private void SetRayColor(Color color)
    {
        if (!ray) return;
        ray.startColor = color;
        ray.endColor = new Color(color.r, color.g, color.b, 0f);
    }

    private void SetupLineRenderer()
    {
        ray = gameObject.AddComponent<LineRenderer>();
        ray.positionCount = 2;
        ray.startWidth = 0.012f;
        ray.endWidth = 0.004f;
        ray.useWorldSpace = true;
        ray.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ray.receiveShadows = false;

        if (rayMaterial)
        {
            ray.material = rayMaterial;
        }
        else
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Sprites/Default")
                         ?? Shader.Find("Unlit/Color");
            ray.material = new Material(shader);
        }

        SetRayColor(idleColor);
    }
}
