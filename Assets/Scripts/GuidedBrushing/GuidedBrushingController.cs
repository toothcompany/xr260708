using System.Collections.Generic;
using UnityEngine;

public sealed class GuidedBrushingController : MonoBehaviour
{
    [SerializeField] Transform toothbrush;
    [SerializeField] float distanceThreshold = 0.12f;
    [SerializeField] float angleThreshold = 30f;
    [SerializeField] float holdDuration = 0.75f;

    readonly List<Zone> zones = new List<Zone>();
    int activeZoneIndex;
    float correctHoldTime;
    bool loggedGoodAngle;

    void Awake()
    {
        zones.Clear();

        foreach (Transform child in transform)
        {
            Transform targetPose = child.Find("Target Pose");
            if (targetPose == null)
                continue;

            zones.Add(new Zone
            {
                TargetPose = targetPose,
                Renderers = child.GetComponentsInChildren<Renderer>(true)
            });
        }

        RefreshZoneVisuals();
    }

    void Update()
    {
        if (toothbrush == null || activeZoneIndex >= zones.Count)
            return;

        Zone activeZone = zones[activeZoneIndex];
        float distance = Vector3.Distance(toothbrush.position, activeZone.TargetPose.position);
        float angle = Quaternion.Angle(toothbrush.rotation, activeZone.TargetPose.rotation);
        bool correct = distance <= distanceThreshold && angle <= angleThreshold;

        if (!correct)
        {
            correctHoldTime = 0f;
            loggedGoodAngle = false;
            RefreshZoneVisuals();
            return;
        }

        if (!loggedGoodAngle)
        {
            Debug.Log("Good angle");
            loggedGoodAngle = true;
        }

        correctHoldTime += Time.deltaTime;
        SetZoneColor(activeZone, Color.green);

        if (correctHoldTime < holdDuration)
            return;

        activeZoneIndex++;
        correctHoldTime = 0f;
        loggedGoodAngle = false;
        RefreshZoneVisuals();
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
                SetZoneColor(zones[i], new Color(0.45f, 0.65f, 1f));
        }
    }

    static void SetZoneColor(Zone zone, Color color)
    {
        foreach (Renderer zoneRenderer in zone.Renderers)
            zoneRenderer.material.color = color;
    }

    sealed class Zone
    {
        public Transform TargetPose;
        public Renderer[] Renderers;
    }
}
