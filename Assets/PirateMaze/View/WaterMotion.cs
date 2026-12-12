using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>Лёгкое дыхание моря: плоскость воды покачивается по высоте.</summary>
    public sealed class WaterMotion : MonoBehaviour
    {
        [SerializeField] private float _amplitude = 0.02f;
        [SerializeField] private float _speed = 0.55f;

        private float _baseY;

        private void Awake()
        {
            _baseY = transform.position.y;
        }

        private void Update()
        {
            Vector3 position = transform.position;
            position.y = _baseY + Mathf.Sin(Time.time * _speed) * _amplitude;
            transform.position = position;
        }
    }
}
