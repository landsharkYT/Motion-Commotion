using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion.Editor
{
    public static class StaticUIAuthoring
    {
        public static string Run()
        {
            var templates=AssetDatabase.LoadAssetAtPath<UiTemplates>("Assets/Settings/Gameplay/UITemplates.asset");
            var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/DejaVuSans.ttf");
            if(!templates.Tooltip)
            {
                var tooltip=UiFactory.Rect("DirectionTooltip",null); tooltip.pivot=Vector2.one; tooltip.sizeDelta=new Vector2(130,26);
                var image=tooltip.gameObject.AddComponent<Image>(); image.color=Color.white; image.raycastTarget=false;
                var label=UiFactory.Text("TooltipText",tooltip,font,"Remove Direction",13); UiFactory.Stretch(label.rectTransform); label.alignment=TextAnchor.MiddleCenter;
                tooltip.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
                templates.Tooltip=PrefabUtility.SaveAsPrefabAsset(tooltip.gameObject,"Assets/Prefabs/UI/DirectionTooltip.prefab").GetComponent<RectTransform>();
                Object.DestroyImmediate(tooltip.gameObject); EditorUtility.SetDirty(templates);
            }
            const string path="Assets/Prefabs/UI/GameplayUI.prefab";
            var ui=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var palette=ui.transform.Find("GameplayContent/BlocksPanel/Palette/Viewport/Content");
                var sections=new Text[3]; string[] names={"Direction Blocks","Equation Blocks","Wait Blocks"};
                for(int i=0;i<names.Length;i++)
                {
                    var existing=palette.Find(names[i].Replace(" ",""));
                    sections[i]=existing?existing.GetComponent<Text>():UiFactory.Text(names[i].Replace(" ",""),palette,font,names[i],16);
                    UiFactory.Height(sections[i].gameObject,28);
                }
                SceneHierarchyMigration.SetArray(ui.GetComponentInChildren<BlockWorkspace>(true),"sections",sections);
                PrefabUtility.SaveAsPrefabAsset(ui,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(ui); }
            AssetDatabase.SaveAssets(); return "Static palette headings and tooltip authored";
        }
    }
}
