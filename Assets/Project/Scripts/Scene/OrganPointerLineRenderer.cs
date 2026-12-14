using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HerbalGarden.Mixing
{
    /// <summary>
    /// Presents a thin diagnostic line from the remedy dock to a configured organ anchor.
    /// The line color is independent of the remedy tint used by the particle beam.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class OrganPointerLineRenderer : MonoBehaviour
    {
        [Header("Line Renderer Reference")]
        [SerializeField] private LineRenderer pointerLine;
        [Tooltip("Optional start point. Defaults to this object's position.")]
        [SerializeField] private Transform originPoint;

        [Header("Organ Anchors")]
        [SerializeField] private SingleMeshOrganAnchor[] organAnchors = Array.Empty<SingleMeshOrganAnchor>();

        [Header("Appearance")]
        [Tooltip("Line width in meters.")]
        [Range(0.001f, 0.05f)]
        [SerializeField] private float lineThickness = 0.004f;
        [Range(0.1f, 1f)]
        [SerializeField] private float endTaperRatio = 0.75f;
        [Tooltip("Fixed diagnostic tint. This is not replaced with the remedy liquid color.")]
        [SerializeField] private Color beamColor = new Color(1f, 0.12f, 0.1f, 0.92f);

        [Header("Behavior")]
        [SerializeField] private bool showOnStart;
        [SerializeField] private string defaultOrganId = "Lungs";
        [SerializeField] private bool trackTargetContinuously = true;

        private readonly Dictionary<string, Transform> _anchorMap =
            new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
        private Transform _activeTarget;
        private bool _isVisible;

        private void Reset()
        {
            pointerLine = GetComponent<LineRenderer>();
            ConfigureLine();
            ApplyVisualStyle();
        }

        private void Awake()
        {
            if (pointerLine == null)
                pointerLine = GetComponent<LineRenderer>();

            RebuildAnchorLookup();
            ConfigureLine();
            ApplyVisualStyle();

            if (showOnStart && !string.IsNullOrWhiteSpace(defaultOrganId))
                PointAtOrgan(defaultOrganId);
            else
                HidePointer();
        }

        private void OnValidate()
        {
            lineThickness = Mathf.Clamp(lineThickness, 0.001f, 0.05f);
            endTaperRatio = Mathf.Clamp01(endTaperRatio);

            if (pointerLine == null)
                pointerLine = GetComponent<LineRenderer>();

            if (pointerLine != null)
            {
                ConfigureLine();
                ApplyVisualStyle();
            }
        }

        private void LateUpdate()
        {
            if (!_isVisible || !trackTargetContinuously || _activeTarget == null || pointerLine == null)
                return;

            UpdateEndpoints(_activeTarget.position);
        }

        /// <summary>Displays the line to the configured organ anchor with this ID.</summary>
        public bool PointAtOrgan(string organId)
        {
            if (_anchorMap.Count == 0)
                RebuildAnchorLookup();

            if (string.IsNullOrWhiteSpace(organId) ||
                !_anchorMap.TryGetValue(organId.Trim(), out Transform target) || target == null)
            {
                HidePointer();
                Debug.LogWarning($"[OrganPointerLine] No organ anchor registered for '{organId}'.", this);
                return false;
            }

            _activeTarget = target;
            _isVisible = true;
            ApplyVisualStyle();
            UpdateEndpoints(target.position);
            pointerLine.enabled = true;
            return true;
        }

        /// <summary>Hides the line and releases its target reference.</summary>
        public void HidePointer()
        {
            _isVisible = false;
            _activeTarget = null;

            if (pointerLine != null)
                pointerLine.enabled = false;
        }

        /// <summary>Sets line thickness in meters, clamped to the Inspector range.</summary>
        public void SetThickness(float newThickness)
        {
            lineThickness = Mathf.Clamp(newThickness, 0.001f, 0.05f);
            ApplyVisualStyle();
        }

        private void UpdateEndpoints(Vector3 targetWorldPosition)
        {
            Vector3 start = originPoint != null ? originPoint.position : transform.position;
            pointerLine.SetPosition(0, start);
            pointerLine.SetPosition(1, targetWorldPosition);
        }

        private void ConfigureLine()
        {
            if (pointerLine == null)
                return;

            pointerLine.positionCount = 2;
            pointerLine.useWorldSpace = true;
            pointerLine.numCapVertices = 2;
            pointerLine.shadowCastingMode = ShadowCastingMode.Off;
            pointerLine.receiveShadows = false;
        }

        private void ApplyVisualStyle()
        {
            if (pointerLine == null)
                return;

            pointerLine.startWidth = lineThickness;
            pointerLine.endWidth = lineThickness * endTaperRatio;
            pointerLine.startColor = beamColor;
            pointerLine.endColor = beamColor;
        }

        private void RebuildAnchorLookup()
        {
            _anchorMap.Clear();
            if (organAnchors == null)
                return;

            for (int i = 0; i < organAnchors.Length; i++)
            {
                string id = organAnchors[i].organId;
                Transform anchor = organAnchors[i].anchorTransform;
                if (!string.IsNullOrWhiteSpace(id) && anchor != null)
                    _anchorMap[id.Trim()] = anchor;
            }
        }
    }
}
