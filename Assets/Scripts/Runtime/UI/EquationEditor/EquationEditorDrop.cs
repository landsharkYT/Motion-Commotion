using System;
using System.Linq;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class EquationEditorDrop : MonoBehaviour, IDropHandler
    {
        private EquationEditor editor;
        private bool output;
        internal void Bind(EquationEditor editor, bool output = false)
        {
            this.editor = editor;
            this.output = output;
        }
        public void OnDrop(PointerEventData data)
        {
            editor.Drop(data, output);
            data.Use();
        }
    }
}
