using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MotionCommotion.Editor
{
    public static class ScenePrefabExtraction
    {
        private sealed class Reference
        { public Component Target; public string Property; public Object Value; }
        public static string Run()
        {
            const string path="Assets/Prefabs/Gameplay/Gameplay.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var canvas=root.transform.Find("UI/Canvas");
                foreach(var name in new[]{"SettingsModal","HintModal","OutcomeModal","ControlsModal","EquationEditorModal"}) Extract(root,canvas.Find("Modals/"+name),name);
                Extract(root,canvas.Find("GameplayContent/WorldHUD"),"WorldHUD");
                Extract(root,canvas,"GameplayUI");
                BindGameplay(root);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Application/Title.unity");
            var title=scene.GetRootGameObjects().Single(x=>x.name=="Title");
            Extract(title,title.transform.Find("UI/Canvas"),"TitleUI");
            BindAudio(title);
            var navigation=title.GetComponentInChildren<SceneNavigator>(true);
            foreach(var button in title.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                var data=new SerializedObject(button); var calls=data.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                for(int i=0;i<calls.arraySize;i++)
                {
                    var target=calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target");
                    string method=calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_MethodName").stringValue;
                    if(!target.objectReferenceValue && (method=="OpenDemo" || method=="OpenLevelEditorMenu")) target.objectReferenceValue=navigation;
                }
                data.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.RecordPrefabInstancePropertyModifications(button);
            }
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.OpenScene("Assets/Scenes/Application/InGame.unity");
            return "Authored UI prefabs extracted with reference overrides preserved";
        }
        private static void BindGameplay(GameObject root)
        {
            var scene=root.GetComponent<GameplayScene>();
            Bind(root.GetComponentInChildren<GameplayWarnings>(true),"session",scene.Session);
            Bind(scene.Toolbar,"session",scene.Session);
            Bind(root.GetComponentInChildren<CameraToolbar>(true),"cameraFollow",scene.Camera);
            Bind(root.GetComponentInChildren<SettingsPanel>(true),"navigation",scene.Navigation);
            Bind(root.GetComponentInChildren<HintPanel>(true),"attempt",scene.Attempt);
            var outcome=root.GetComponentInChildren<OutcomePanel>(true);
            Bind(outcome,"session",scene.Session); Bind(outcome,"cameraFollow",scene.Camera); Bind(outcome,"navigation",scene.Navigation);
            BindAudio(root);
        }
        private static void BindAudio(GameObject root)
        {
            var audio=root.GetComponentInChildren<FeedbackAudio>(true);
            foreach(var button in root.GetComponentsInChildren<ButtonFeedback>(true)) Bind(button,"audioFeedback",audio);
        }
        private static void Bind(Object target,string name,Object value)
        {
            if(SceneHierarchyMigration.Get<Object>(target,name)) return;
            SceneHierarchyMigration.Set(target,name,value); PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
        private static void Extract(GameObject sceneRoot,Transform source,string name)
        {
            string path="Assets/Prefabs/UI/"+name+".prefab";
            if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(source)==path) return;
            var references=new List<Reference>();
            foreach(var component in sceneRoot.GetComponentsInChildren<Component>(true))
            {
                if(!component || component is Transform) continue;
                var data=new SerializedObject(component); var property=data.GetIterator();
                while(property.Next(true))
                    if(property.propertyType==SerializedPropertyType.ObjectReference && property.objectReferenceValue && !new[]{"m_GameObject","m_Script","m_CorrespondingSourceObject","m_PrefabInstance","m_PrefabAsset"}.Contains(property.name))
                        references.Add(new Reference {Target=component,Property=property.propertyPath,Value=property.objectReferenceValue});
            }
            var asset=PrefabUtility.SaveAsPrefabAsset(source.gameObject,path);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(asset,source.parent); instance.name=source.name; instance.transform.SetSiblingIndex(source.GetSiblingIndex());
            var map=new Dictionary<Object,Object>();
            foreach(var oldTransform in source.GetComponentsInChildren<Transform>(true))
            {
                var indices=new Stack<int>();
                for(var cursor=oldTransform;cursor!=source;cursor=cursor.parent) indices.Push(cursor.GetSiblingIndex());
                var target=instance.transform;
                foreach(int index in indices) target=target.GetChild(index);
                map[oldTransform.gameObject]=target.gameObject;
                foreach(var component in oldTransform.GetComponents<Component>())
                {
                    var siblings=oldTransform.GetComponents(component.GetType()); int index=System.Array.IndexOf(siblings,component);
                    map[component]=target.GetComponents(component.GetType())[index];
                }
            }
            foreach(var reference in references)
            {
                bool targetChanged=map.TryGetValue(reference.Target,out var replacement);
                bool valueChanged=map.TryGetValue(reference.Value,out var value);
                if(!targetChanged && !valueChanged) continue;
                var target=targetChanged?replacement:reference.Target;
                var data=new SerializedObject(target); data.FindProperty(reference.Property).objectReferenceValue=valueChanged?value:reference.Value; data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
            Object.DestroyImmediate(source.gameObject);
        }
    }
}
