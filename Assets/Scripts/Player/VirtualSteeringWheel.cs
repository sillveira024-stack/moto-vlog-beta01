using UnityEngine;
using UnityEngine.EventSystems;

namespace MotoVlogBeta.Player
{
    public class VirtualSteeringWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public float SteerOutput { get; private set; }
        public RectTransform wheelGraphic;
        private readonly float _maxAngle = 95f;
        private float _currentAngle;
        private bool _dragging;
        private Vector2 _centerScreen;

        public void OnPointerDown(PointerEventData eventData)
        {
            _dragging = true;
            _centerScreen = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, transform.position);
            UpdateDrag(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging) UpdateDrag(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _dragging = false;
        }

        private void UpdateDrag(Vector2 screenPos)
        {
            float dx = Mathf.Clamp((screenPos.x - _centerScreen.x) / 110f, -1f, 1f);
            _currentAngle = -dx * _maxAngle;
            SteerOutput = dx;
        }

        private void Update()
        {
            if (!_dragging)
            {
                _currentAngle = Mathf.Lerp(_currentAngle, 0f, Time.deltaTime * 12f);
                SteerOutput = Mathf.Lerp(SteerOutput, 0f, Time.deltaTime * 12f);
            }
            if (wheelGraphic != null)
            {
                wheelGraphic.localRotation = Quaternion.Euler(0f, 0f, _currentAngle);
            }
        }
    }
}
