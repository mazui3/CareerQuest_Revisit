using UnityEngine;

namespace CareerQuest
{
    /// <summary>Moves a decorative layer relative to the final camera position.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)] // After the project's CinemachineBrain LateUpdate.
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("Screen scrolling relative to the level: 0 = screen-fixed, 1 = normal, >1 = faster.")]
        [SerializeField, Min(0f)] private float _horizontalScrollFactor = 0.4f;
        [Tooltip("Keep 1 to retain normal vertical movement when the camera moves up or down.")]
        [SerializeField, Min(0f)] private float _verticalScrollFactor = 1f;

        private Vector3 _cameraOrigin;
        private Vector3 _layerOrigin;
        private bool _hasOrigin;

        private void OnEnable() => _hasOrigin = false;

        private void LateUpdate()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                _hasOrigin = false;
            }
            if (_camera == null) return;

            // Capture after Cinemachine's first update so initial camera placement
            // does not offset the layer away from its authored scene position.
            if (!_hasOrigin)
            {
                _cameraOrigin = _camera.transform.position;
                _layerOrigin = transform.position;
                _hasOrigin = true;
            }

            var delta = _camera.transform.position - _cameraOrigin;
            transform.position = new Vector3(
                _layerOrigin.x + delta.x * (1f - _horizontalScrollFactor),
                _layerOrigin.y + delta.y * (1f - _verticalScrollFactor),
                _layerOrigin.z);
        }
    }
}
