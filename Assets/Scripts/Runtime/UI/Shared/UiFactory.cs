using System;
using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public static class UiFactory
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var rect = UnityEngine.Object.Instantiate(Scope(parent).Templates.Container, parent);
            rect.name = name;
            return rect;
        }
        private static UiTemplateScope Scope(Transform parent)
        {
            return parent.GetComponentInParent<UiTemplateScope>(true) ??
                throw new InvalidOperationException("Dynamic UI requires an authored UiTemplateScope.");
        }
        public static Text Text(string name, Transform parent, Font font, string text, int size = 15)
        {
            var label = UnityEngine.Object.Instantiate(Scope(parent).Templates.Label, parent);
            label.name = name;
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = Presentation(parent).Ink;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }
        public static EquationPresentationSettings Presentation(Transform parent) =>
            Scope(parent).Presentation;
        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        public static void Height(GameObject go, float height)
        {
            var layout = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
        }
        public static VerticalLayoutGroup Vertical(RectTransform rect, int padding = 8, float spacing = 6)
        {
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.spacing = spacing;
            group.childControlWidth = true;
            group.childForceExpandWidth = true;
            group.childControlHeight = true;
            group.childForceExpandHeight = false;
            return group;
        }
        public static HorizontalLayoutGroup Horizontal(RectTransform rect, float spacing = 6)
        {
            var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.childControlHeight = true;
            group.childForceExpandHeight = true;
            group.childControlWidth = true;
            group.childForceExpandWidth = false;
            return group;
        }
        public static Button Button(string name, Transform parent, Font font, string text, Action action)
        {
            var scope = Scope(parent);
            var instance = UnityEngine.Object.Instantiate(scope.Templates.Button, parent);
            instance.name = name;
            var label = instance.GetComponentInChildren<Text>();
            label.name = name + "Label";
            label.font = font;
            label.text = text;
            instance.GetComponent<ButtonFeedback>().Bind(scope.Audio);
            if (action != null)
                instance.onClick.AddListener(() => action());
            return instance;
        }

        public static InputField Input(string name, Transform parent, Font font, string value,
                                       Action<string> change)
        {
            var instance = UnityEngine.Object.Instantiate(Scope(parent).Templates.Input, parent);
            instance.name = name;
            instance.textComponent.font = font;
            instance.text = value;
            instance.onValueChanged.AddListener(text => change(text));
            return instance;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
    }
}
