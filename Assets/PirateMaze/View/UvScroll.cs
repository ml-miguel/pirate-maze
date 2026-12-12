using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>Прокрутка UV материала — даёт ощущение движения воды и пены.</summary>
    public sealed class UvScroll : MonoBehaviour
    {
        [SerializeField] private Vector2 _speed = new Vector2(0.02f, 0.01f);

        private Material _material;
        private Vector2 _offset;

        public void Configure(Vector2 speed)
        {
            _speed = speed;
        }

        private void Awake()
        {
            var renderer = GetComponentInChildren<Renderer>();
            if (renderer != null) _material = renderer.material;
        }

        private void Update()
        {
            if (_material == null) return;

            _offset += _speed * Time.deltaTime;
            _material.SetTextureOffset("_BaseMap", _offset);
        }
    }
}
