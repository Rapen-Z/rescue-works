using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace RescueWorks
{
    public sealed class TouchHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action<bool> OnHold;
        public Image Target;

        public void OnPointerDown(PointerEventData eventData)
        {
            SetHeld(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            SetHeld(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetHeld(false);
        }

        private void SetHeld(bool held)
        {
            if (Target != null)
            {
                Target.color = held ? new Color(1f, 0.78f, 0.42f) : Color.white;
            }
            if (OnHold != null)
            {
                OnHold(held);
            }
        }
    }
}
