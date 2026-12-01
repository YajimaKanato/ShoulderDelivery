using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShoulderDelivery.Infrastructure
{
    [DisallowMultipleComponent]
    internal sealed class ButtonNavigationSound : MonoBehaviour, ISelectHandler
    {
        public static void Attach(Selectable selectable)
        {
            if (selectable != null && !selectable.TryGetComponent<ButtonNavigationSound>(out _))
                selectable.gameObject.AddComponent<ButtonNavigationSound>();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (eventData is AxisEventData)
                AudioPublisher.PlayEffect("MoveButton");
        }
    }
}
