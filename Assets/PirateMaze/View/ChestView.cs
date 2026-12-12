using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Открывает крышку сундука. Шарнир строится на лету по задней кромке,
    /// потому что у модели пивот меша в центре и вращение вокруг него выглядит
    /// как подбрасывание, а не как открывание.
    /// </summary>
    public sealed class ChestView : MonoBehaviour
    {
        [SerializeField] private float _openAngle = -95f;
        [SerializeField] private float _degreesPerSecond = 220f;

        private Transform _pivot;
        private float _current;
        private float _target;

        private void Awake()
        {
            Transform lid = transform.Find("chest_lid");
            if (lid == null) return;

            _pivot = new GameObject("LidPivot").transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = new Vector3(0f, 0.35f, -0.48f);
            _pivot.localRotation = Quaternion.identity;

            lid.SetParent(_pivot, true);
        }

        public void Open()
        {
            _target = _openAngle;
        }

        public bool IsOpen
        {
            get { return Mathf.Approximately(_current, _openAngle); }
        }

        private void Update()
        {
            if (_pivot == null) return;
            if (Mathf.Approximately(_current, _target)) return;

            _current = Mathf.MoveTowards(_current, _target, _degreesPerSecond * Time.deltaTime);
            _pivot.localRotation = Quaternion.Euler(_current, 0f, 0f);
        }
    }
}
