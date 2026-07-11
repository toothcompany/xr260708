using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GuidedBrushingController : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly Color InactiveColor = new Color(0.45f, 0.65f, 1f);

    [SerializeField] Transform toothbrush;
    [SerializeField] Transform brushTip;
    [SerializeField] float distanceThreshold = 0.12f;
    [SerializeField] float angleThreshold = 30f;
    [SerializeField] float holdDuration = 0.75f;

    readonly List<Zone> zones = new List<Zone>();
    MaterialPropertyBlock colorProperties;
    int activeZoneIndex;
    float correctHoldTime;
    bool loggedGoodAngle;
    bool isInitialized;
    bool zoneStarted;
    Transform measuredBrushTip;
    Vector3 brushTipLocalPosition;
    Quaternion brushTipLocalRotation;
    Vector3 previousBrushTipPosition;
    bool hasPreviousBrushTipPosition;

    public event Action<int> ZoneStarted;
    public event Action<int> ZoneCompleted;
    public event Action AllZonesCompleted;

    public int CurrentZoneIndex => activeZoneIndex;
    public int ZoneCount => zones.Count;
    public float Progress01 => IsCompleted
        ? 1f
        : ZoneCount == 0
            ? 0f
            : (activeZoneIndex + Mathf.Clamp01(correctHoldTime / holdDuration)) / ZoneCount;
    public bool IsCompleted { get; private set; }
    public Transform BrushTip => measuredBrushTip;
    public float CurrentDistanceMeters { get; private set; }
    public float CurrentAngleDegrees { get; private set; }
    public float CurrentBrushTipSpeedMetersPerSecond { get; private set; }

    void OnEnable()
    {
        ResetSpeedMeasurement();
    }

    void Awake()
    {
        colorProperties = new MaterialPropertyBlock();
        isInitialized = TryInitialize();

        if (isInitialized)
            RefreshZoneVisuals();
    }

    void Start()
    {
        if (isInitialized && !zoneStarted)
            BeginCurrentZone();
    }

    bool TryInitialize()
    {
        if (toothbrush == null)
        {
            Debug.LogError("Guided Brushing System requires a toothbrush reference.", this);
            return false;
        }

        measuredBrushTip = brushTip;
        if (measuredBrushTip == null)
        {
            measuredBrushTip = toothbrush;
            Debug.LogWarning("Guided Brushing System has no BrushTip reference; using the toothbrush root.", this);
        }

        brushTipLocalPosition = toothbrush.InverseTransformPoint(measuredBrushTip.position);
        brushTipLocalRotation = Quaternion.Inverse(toothbrush.rotation) * measuredBrushTip.rotation;

        foreach (Transform child in transform)
        {
            Transform targetPose = child.Find("Target Pose");
            if (targetPose == null)
            {
                Debug.LogError($"Guided Brushing zone '{child.name}' requires a Target Pose child.", child);
                zones.Clear();
                return false;
            }

            Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogError($"Guided Brushing zone '{child.name}' requires at least one Renderer.", child);
                zones.Clear();
                return false;
            }

            zones.Add(new Zone
            {
                TargetPose = targetPose,
                Renderers = renderers
            });
        }

        if (zones.Count == 0)
        {
            Debug.LogError("Guided Brushing System requires at least one valid zone.", this);
            return false;
        }

        return true;
    }

    void Update()
    {
        if (!isInitialized)
            return;

        UpdateBrushTipSpeed();
        UpdatePoseMeasurementForZone(IsCompleted ? zones.Count - 1 : activeZoneIndex);

        if (IsCompleted)
            return;

        Zone activeZone = zones[activeZoneIndex];
        bool correct = CurrentDistanceMeters <= distanceThreshold
            && CurrentAngleDegrees <= angleThreshold;

        if (!correct)
        {
            correctHoldTime = 0f;

            if (loggedGoodAngle)
            {
                loggedGoodAngle = false;
                SetZoneColor(activeZone, Color.yellow);
            }

            return;
        }

        if (!loggedGoodAngle)
        {
            Debug.Log("Good angle");
            loggedGoodAngle = true;
            SetZoneColor(activeZone, Color.green);
        }

        correctHoldTime += Time.deltaTime;

        if (correctHoldTime < holdDuration)
            return;

        CompleteCurrentZone();
    }

    void UpdateBrushTipSpeed()
    {
        Vector3 currentPosition = measuredBrushTip.position;
        float deltaTime = Time.deltaTime;

        if (hasPreviousBrushTipPosition && deltaTime > Mathf.Epsilon)
            CurrentBrushTipSpeedMetersPerSecond = Vector3.Distance(
                currentPosition, previousBrushTipPosition) / deltaTime;
        else
            CurrentBrushTipSpeedMetersPerSecond = 0f;

        previousBrushTipPosition = currentPosition;
        hasPreviousBrushTipPosition = true;
    }

    void UpdatePoseMeasurementForZone(int zoneIndex)
    {
        Transform targetPose = zones[zoneIndex].TargetPose;
        Vector3 expectedTipPosition = targetPose.TransformPoint(brushTipLocalPosition);
        Quaternion expectedTipRotation = targetPose.rotation * brushTipLocalRotation;
        CurrentDistanceMeters = Vector3.Distance(measuredBrushTip.position, expectedTipPosition);
        CurrentAngleDegrees = Quaternion.Angle(measuredBrushTip.rotation, expectedTipRotation);
    }

    void ResetSpeedMeasurement()
    {
        CurrentBrushTipSpeedMetersPerSecond = 0f;
        hasPreviousBrushTipPosition = false;
    }

    void CompleteCurrentZone()
    {
        int completedZoneIndex = activeZoneIndex;
        ZoneCompleted?.Invoke(completedZoneIndex);

        activeZoneIndex++;
        correctHoldTime = 0f;
        loggedGoodAngle = false;
        zoneStarted = false;
        RefreshZoneVisuals();

        if (activeZoneIndex < zones.Count)
        {
            BeginCurrentZone();
            return;
        }

        IsCompleted = true;
        AllZonesCompleted?.Invoke();
    }

    void BeginCurrentZone()
    {
        zoneStarted = true;
        UpdatePoseMeasurementForZone(activeZoneIndex);
        ZoneStarted?.Invoke(activeZoneIndex);
    }

    public void Restart()
    {
        if (!isInitialized)
            return;

        activeZoneIndex = 0;
        correctHoldTime = 0f;
        loggedGoodAngle = false;
        IsCompleted = false;
        zoneStarted = false;
        ResetSpeedMeasurement();
        RefreshZoneVisuals();
        BeginCurrentZone();
    }

    void RefreshZoneVisuals()
    {
        for (int i = 0; i < zones.Count; i++)
        {
            if (i < activeZoneIndex)
                SetZoneColor(zones[i], Color.gray);
            else if (i == activeZoneIndex)
                SetZoneColor(zones[i], Color.yellow);
            else
                SetZoneColor(zones[i], InactiveColor);
        }
    }

    void SetZoneColor(Zone zone, Color color)
    {
        foreach (Renderer zoneRenderer in zone.Renderers)
        {
            zoneRenderer.GetPropertyBlock(colorProperties);
            colorProperties.SetColor(BaseColorId, color);
            zoneRenderer.SetPropertyBlock(colorProperties);
        }
    }

    sealed class Zone
    {
        public Transform TargetPose;
        public Renderer[] Renderers;
    }
}
