using System.Globalization;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class DirectionAttachment : MonoBehaviour, IDropHandler
    {
        private WorkspaceDragDrop gestures;
        public ProgramCommand Target { get; private set; }
        public bool AcceptDirection { get; private set; }
        public Image Highlight { get; private set; }
        public Color RestingColor { get; private set; }
        internal void Bind(WorkspaceDragDrop gestures, ProgramCommand target, bool acceptDirection,
                           Image highlight, Color restingColor)
        {
            this.gestures = gestures;
            Target = target;
            AcceptDirection = acceptDirection;
            Highlight = highlight;
            RestingColor = restingColor;
        }
        public void OnDrop(PointerEventData data)
        {
            gestures.DropCommand(data);
            data.Use();
        }
    }

}
