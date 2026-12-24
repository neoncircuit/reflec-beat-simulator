using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Finds out if a touch is on a button, so that it does not also count as a tap on a note or a beat.</summary>
    public static class ButtonTouch
    {
        private static readonly List<RaycastResult> _hits = new List<RaycastResult>();

        /// <summary>True if there is a button at the screen position, also if the button is disabled.</summary>
        public static bool IsOnButton(Vector2 screenPosition)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
                return false;

            _hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, _hits);
            foreach (RaycastResult hit in _hits)
            {
                if (hit.gameObject.GetComponentInParent<Button>() != null)
                    return true;
            }

            return false;
        }
    }
}
