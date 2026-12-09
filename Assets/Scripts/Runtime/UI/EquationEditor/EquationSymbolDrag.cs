using System;
using System.Linq;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class EquationSymbolDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private EquationEditor editor;
        public string Token { get; private set; }
        internal void Bind(EquationEditor editor, string token)
        {
            this.editor = editor;
            Token = token;
        }
        public void OnBeginDrag(PointerEventData data) => editor.BeginDrag(Token, (RectTransform)transform,
                                                                           data);
        public void OnDrag(PointerEventData data) => editor.MoveDrag(data);
        public void OnEndDrag(PointerEventData data) => editor.EndDrag();
    }
}
