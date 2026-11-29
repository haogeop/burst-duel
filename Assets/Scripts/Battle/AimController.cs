using System;
using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class AimController : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private float maxDragDistance = 3.5f;
        [SerializeField] private float minLaunchSpeed = 5f;
        [SerializeField] private float maxLaunchSpeed = 16f;

        public event Action<Vector2, float> AimChanged;
        public event Action<Vector2> LaunchRequested;
        public event Action<Vector2> DragStarted;
        public event Action DragEnded;

        public float MinLaunchSpeed => minLaunchSpeed;
        public float MaxLaunchSpeed => maxLaunchSpeed;
        public Func<Vector2, bool> InputBlocker { get; set; }

        private bool isDragging;
        private Vector2 dragStartWorld;

        private Camera ActiveCamera => worldCamera != null ? worldCamera : Camera.main;

        public void ConfigureCamera(Camera camera)
        {
            worldCamera = camera;
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (InputBlocker != null && InputBlocker.Invoke(Input.mousePosition))
                {
                    isDragging = false;
                    return;
                }

                isDragging = true;
                dragStartWorld = ScreenToWorld(Input.mousePosition);
                DragStarted?.Invoke(dragStartWorld);
            }

            if (isDragging && Input.GetMouseButton(0))
            {
                Vector2 currentWorld = ScreenToWorld(Input.mousePosition);
                Vector2 drag = Vector2.ClampMagnitude(dragStartWorld - currentWorld, maxDragDistance);
                AimChanged?.Invoke(drag.normalized, CalculateSpeed(drag.magnitude));
            }

            if (isDragging && Input.GetMouseButtonUp(0))
            {
                isDragging = false;
                Vector2 endWorld = ScreenToWorld(Input.mousePosition);
                Vector2 drag = Vector2.ClampMagnitude(dragStartWorld - endWorld, maxDragDistance);
                DragEnded?.Invoke();

                if (drag.sqrMagnitude > 0.01f)
                {
                    LaunchRequested?.Invoke(drag.normalized * CalculateSpeed(drag.magnitude));
                }
            }
        }

        private float CalculateSpeed(float dragDistance)
        {
            float t = Mathf.Clamp01(dragDistance / maxDragDistance);
            return Mathf.Lerp(minLaunchSpeed, maxLaunchSpeed, t);
        }

        private Vector2 ScreenToWorld(Vector3 screenPosition)
        {
            Camera camera = ActiveCamera;
            if (camera == null) return Vector2.zero;
            return camera.ScreenToWorldPoint(screenPosition);
        }
    }
}
