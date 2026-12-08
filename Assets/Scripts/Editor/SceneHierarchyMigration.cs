using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MotionCommotion.Editor
{
    // One-time, versioned migration. Existing migrated assets are never reconstructed.
    public static class SceneHierarchyMigration
    {
        private const string GameplayPath="Assets/Prefabs/Gameplay/Gameplay.prefab";
        public static string Run()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode before migrating scene assets.");
            var prefab=PrefabUtility.LoadPrefabContents(GameplayPath);
            try
            {
                if(!prefab.GetComponent<GameplayScene>())
                { MigrateGameplay(prefab); PrefabUtility.SaveAsPrefabAsset(prefab,GameplayPath); }
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            MigrateTitle();
            var sandbox=EditorSceneManager.OpenScene("Assets/Scenes/Testing/Sandbox.unity");
            var attempt=sandbox.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<LevelAttempt>(true)).Single();
            SetBool(attempt,"useLevel",false); PrefabUtility.RecordPrefabInstancePropertyModifications(attempt); EditorSceneManager.SaveScene(sandbox);
            EditorSceneManager.OpenScene("Assets/Scenes/Application/InGame.unity");
            AssetDatabase.SaveAssets(); return "Scene hierarchy migration complete";
        }
        private static Transform Group(string name,Transform parent)
        { var go=new GameObject(name); go.transform.SetParent(parent,false); return go.transform; }
        private static T At<T>(Transform root,string path) where T:Component=>root.Find(path).GetComponent<T>();
        private static void MigrateGameplay(GameObject root)
        {
            var canvas=root.transform.Find("Canvas"); var content=canvas.Find("GameplayContent");
            var world=content.Find("WorldHUD"); var toolbar=world.Find("Controls");
            var oldScreen=root.GetComponent<UIManager>(); var session=root.GetComponent<MotionCommotionSession>();
            var workspace=root.GetComponent<BlockWorkspace>(); var hud=root.GetComponent<SimulationHUD>();
            var attempt=root.GetComponent<LevelAttempt>(); var camera=root.GetComponent<OrbCamera>(); var nav=root.GetComponent<SceneNavigator>();
            var settings=canvas.Find("SettingsModal").gameObject.AddComponent<SettingsPanel>();
            var hint=canvas.Find("HintModal").gameObject.AddComponent<HintPanel>();
            var outcome=canvas.Find("OutcomeModal").gameObject.AddComponent<OutcomePanel>();
            var layout=content.gameObject.AddComponent<GameplayLayout>(); var warnings=world.gameObject.AddComponent<GameplayWarnings>();
            var cameraToolbar=toolbar.gameObject.AddComponent<CameraToolbar>();
            var controls=At<ControlsReference>(canvas,"ControlsModal"); var editor=At<EquationEditor>(canvas,"EquationEditorModal");
            new ControlsAuthoring().Build(controls); EquationAuthoring.Build(editor);
            var font=session.Settings.Font;
            var timer=UiFactory.Rect("SimulationTimer",toolbar); UiFactory.Horizontal(timer,5).childAlignment=TextAnchor.MiddleCenter;
            var size=timer.gameObject.AddComponent<LayoutElement>(); size.preferredWidth=100; size.preferredHeight=44;
            var clock=UiFactory.Rect("Clock",timer); var clockSize=clock.gameObject.AddComponent<LayoutElement>(); clockSize.preferredWidth=24; clockSize.preferredHeight=24;
            var clockIcon=clock.gameObject.AddComponent<ControlIcon>(); clockIcon.Kind=IconKind.Clock; clockIcon.color=new Color(.12f,.14f,.16f); clockIcon.raycastTarget=false;
            var remaining=UiFactory.Text("RemainingTime",timer,font,"",16); UiFactory.Height(remaining.gameObject,30); remaining.alignment=TextAnchor.MiddleCenter; timer.gameObject.SetActive(false);
            Set(hud,"timer",timer); Set(hud,"remaining",remaining); Set(hud,"activePlay",At<Button>(content,"ActivePanel/ActivePlay"));
            var warning=UiFactory.Text("SpeedWarning",world,font,"",15); var warningRect=warning.rectTransform;
            warningRect.anchorMin=new Vector2(0,1); warningRect.anchorMax=Vector2.one; warningRect.pivot=new Vector2(.5f,1); warningRect.offsetMin=new Vector2(20,-160); warningRect.offsetMax=new Vector2(-20,-108);
            warning.alignment=TextAnchor.UpperCenter; warning.color=new Color(.8f,.06f,.06f);
            Set(warnings,"session",session); Set(warnings,"runtimeError",At<Text>(world,"RuntimeError")); Set(warnings,"speedWarning",warning);
            foreach(var pair in new[]{("blocks","BlocksPanel"),("active","ActivePanel"),("world","WorldHUD")}) Set(layout,pair.Item1,content.Find(pair.Item2));
            Set(layout,"visibilityMenu",world.Find("VisibilityMenu").gameObject); Set(layout,"workspace",workspace); Set(layout,"cameraFollow",camera);
            Set(layout,"menu",At<Button>(toolbar,"Menu")); Set(layout,"closeBlocks",At<Button>(content,"BlocksPanel/CollapseBlocks")); Set(layout,"closeActive",At<Button>(content,"ActivePanel/CollapseActive"));
            Set(layout,"toggleBlocks",At<Button>(world,"VisibilityMenu/ToggleBlocks")); Set(layout,"toggleActive",At<Button>(world,"VisibilityMenu/ToggleActive"));
            Set(settings,"ui",oldScreen); Set(settings,"navigation",nav); Set(settings,"close",At<Button>(settings.transform,"Body/Close")); Set(settings,"controlsOpen",At<Button>(settings.transform,"Body/ControlsOpen")); Set(settings,"returnTitle",At<Button>(settings.transform,"Body/ReturnTitle"));
            Set(hint,"ui",oldScreen); Set(hint,"attempt",attempt); Set(hint,"close",At<Button>(hint.transform,"Body/Close")); Set(hint,"content",At<Text>(hint.transform,"Body/HintContent"));
            Set(outcome,"ui",oldScreen); Set(outcome,"session",session); Set(outcome,"workspace",workspace); Set(outcome,"cameraFollow",camera); Set(outcome,"navigation",nav);
            Set(outcome,"heading",At<Text>(outcome.transform,"Body/Heading")); Set(outcome,"retry",At<Button>(outcome.transform,"Body/OutcomeActions/Retry")); Set(outcome,"levelSelect",At<Button>(outcome.transform,"Body/OutcomeActions/LevelSelect"));
            Set(oldScreen,"layout",layout); Set(oldScreen,"settings",settings); Set(oldScreen,"hint",hint); Set(oldScreen,"outcome",outcome);
            Set(workspace,"ui",oldScreen); Set(session,"attempt",attempt); Set(camera,"ui",oldScreen); Set(camera,"workspace",workspace);
            Set(cameraToolbar,"ui",oldScreen); Set(cameraToolbar,"workspace",workspace); Set(cameraToolbar,"cameraFollow",camera); Set(cameraToolbar,"centerCamera",At<Button>(toolbar,"CenterCamera"));
            var systems=Group("Systems",root.transform); var worldRoot=Group("World",root.transform); var cameras=Group("Cameras",root.transform); var ui=Group("UI",root.transform); var input=Group("Input",root.transform); var diagnostics=Group("Diagnostics",root.transform);
            root.transform.Find("GrayBall").SetParent(worldRoot,false); var environment=Group("LevelRoot",worldRoot);
            root.transform.Find("HarnessGeometry").SetParent(worldRoot,false); Set(attempt,"environmentRoot",environment);
            var physicsCamera=root.transform.Find("PhysicsCamera"); physicsCamera.SetParent(cameras,false); root.transform.Find("BackgroundCamera").SetParent(cameras,false);
            root.transform.Find("EventSystem").SetParent(input,false); canvas.SetParent(ui,false);
            var modals=UiFactory.Rect("Modals",canvas); UiFactory.Stretch(modals);
            foreach(var item in new Component[]{settings,hint,outcome,controls,editor}) item.transform.SetParent(modals,false);
            Move(session,Group("Session",systems)); Move(root.GetComponent<SimulationController>(),Group("Simulation",systems)); Move(attempt,Group("Attempt",systems)); Move(nav,Group("Navigation",systems));
            Move(camera,physicsCamera); Move(workspace,content); Move(hud,toolbar); Move(oldScreen,canvas);
            Move(root.GetComponent<VerificationTelemetry>(),diagnostics);
            var composition=root.AddComponent<GameplayScene>();
            composition.Session=root.GetComponentInChildren<MotionCommotionSession>(true); composition.Simulation=root.GetComponentInChildren<SimulationController>(true); composition.Attempt=root.GetComponentInChildren<LevelAttempt>(true); composition.Navigation=root.GetComponentInChildren<SceneNavigator>(true);
            composition.Camera=root.GetComponentInChildren<OrbCamera>(true); composition.Workspace=root.GetComponentInChildren<BlockWorkspace>(true); composition.Toolbar=root.GetComponentInChildren<SimulationHUD>(true); composition.UI=root.GetComponentInChildren<UIManager>(true);
            var audio=CreateAudio(root.transform,composition.Session,composition.Workspace); composition.Audio=audio;
            var scope=canvas.gameObject.AddComponent<UiTemplateScope>(); scope.Templates=CreateTemplates(); scope.Audio=audio;
            AddButtonFeedback(root,audio);
            if(!physicsCamera.GetComponent<AudioListener>()) physicsCamera.gameObject.AddComponent<AudioListener>();
            var qa=root.GetComponentInChildren<VerificationTelemetry>(true);
            Set(qa,"sceneRoot",root.transform); Set(qa,"session",composition.Session); Set(qa,"screen",composition.UI); Set(qa,"layout",layout); Set(qa,"warnings",warnings); Set(qa,"attempt",composition.Attempt); Set(qa,"cameraController",composition.Camera); Set(qa,"worldCamera",physicsCamera.GetComponent<Camera>()); Set(qa,"workspace",composition.Workspace); Set(qa,"equationEditor",editor); Set(qa,"hud",composition.Toolbar);
        }
        private static void Move(Component source,Transform target)
        {
            var replacement=target.gameObject.AddComponent(source.GetType()); EditorUtility.CopySerialized(source,replacement);
            Remap(source.transform.root.gameObject,new Dictionary<Object,Object>{{source,replacement}});
            Object.DestroyImmediate(source);
        }
        private static void Remap(GameObject root,Dictionary<Object,Object> map)
        {
            foreach(var component in root.GetComponentsInChildren<Component>(true))
            {
                if(!component) continue;
                var serialized=new SerializedObject(component); var iterator=serialized.GetIterator();
                while(iterator.Next(true)) if(iterator.propertyType==SerializedPropertyType.ObjectReference && iterator.objectReferenceValue && map.TryGetValue(iterator.objectReferenceValue,out var value)) iterator.objectReferenceValue=value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        private static FeedbackAudio CreateAudio(Transform root,MotionCommotionSession session,BlockWorkspace workspace)
        {
            var audioRoot=Group("Audio",root); var audio=audioRoot.gameObject.AddComponent<FeedbackAudio>();
            var ui=Group("UIAudio",audioRoot).gameObject.AddComponent<AudioSource>(); var gameplay=Group("GameplayAudio",audioRoot).gameObject.AddComponent<AudioSource>();
            foreach(var source in new[]{ui,gameplay}) { source.playOnAwake=false; source.spatialBlend=0; }
            Set(audio,"session",session); Set(audio,"workspace",workspace); Set(audio,"uiSource",ui); Set(audio,"gameplaySource",gameplay);
            var serialized=new SerializedObject(audio); var cues=serialized.FindProperty("sounds"); var values=Enum.GetValues(typeof(FeedbackCue)).Cast<FeedbackCue>().Where(x=>x!=FeedbackCue.None).ToArray(); cues.arraySize=values.Length;
            for(int i=0;i<values.Length;i++) { var entry=cues.GetArrayElementAtIndex(i); entry.FindPropertyRelative("Cue").enumValueIndex=(int)values[i]; entry.FindPropertyRelative("Volume").floatValue=1; }
            serialized.ApplyModifiedPropertiesWithoutUndo(); return audio;
        }
        private static void AddButtonFeedback(GameObject root,FeedbackAudio audio)
        {
            var semantic=new HashSet<string>{"Run","Pause","Reset","Clear","ActivePlay","Retry","ConfirmEquation","Remove","RemoveDirection","OperationShield"};
            foreach(var button in root.GetComponentsInChildren<Button>(true))
            {
                var binding=button.GetComponent<ButtonFeedback>()??button.gameObject.AddComponent<ButtonFeedback>();
                Set(binding,"audioFeedback",audio);
                if(semantic.Contains(button.name)) SetEnum(binding,"cue",(int)FeedbackCue.None);
            }
        }
        private static UiTemplates CreateTemplates()
        {
            const string assetPath="Assets/Settings/Gameplay/UITemplates.asset";
            var existing=AssetDatabase.LoadAssetAtPath<UiTemplates>(assetPath); if(existing) return existing;
            var templates=ScriptableObject.CreateInstance<UiTemplates>(); AssetDatabase.CreateAsset(templates,assetPath);
            var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/DejaVuSans.ttf");
            var rect=UiFactory.Rect("Container",null); templates.Container=SaveTemplate(rect.gameObject,"Container").GetComponent<RectTransform>(); Object.DestroyImmediate(rect.gameObject);
            var label=UiFactory.Text("Label",null,font,"",15); templates.Label=SaveTemplate(label.gameObject,"Label").GetComponent<Text>(); Object.DestroyImmediate(label.gameObject);
            var button=UiFactory.Button("Button",null,font,"",null); button.gameObject.AddComponent<ButtonFeedback>(); templates.Button=SaveTemplate(button.gameObject,"Button").GetComponent<Button>(); Object.DestroyImmediate(button.gameObject);
            var input=UiFactory.Input("NumericInput",null,font,"0",_=>{}); templates.Input=SaveTemplate(input.gameObject,"NumericInput").GetComponent<DecimalInputField>(); Object.DestroyImmediate(input.gameObject);
            EditorUtility.SetDirty(templates);
            const string cardPath="Assets/Prefabs/UI/BlockCard.prefab";
            var card=PrefabUtility.LoadPrefabContents(cardPath);
            try { AddButtonFeedback(card,null); PrefabUtility.SaveAsPrefabAsset(card,cardPath); }
            finally { PrefabUtility.UnloadPrefabContents(card); }
            return templates;
        }
        private static GameObject SaveTemplate(GameObject root,string name)
        { return PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/"+name+".prefab"); }
        private static void MigrateTitle()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Application/Title.unity"); var root=scene.GetRootGameObjects().Single(x=>x.name=="Title");
            if(root.transform.Find("Systems")) return;
            var systems=Group("Systems",root.transform); var ui=Group("UI",root.transform); var input=Group("Input",root.transform); var diagnostics=Group("Diagnostics",root.transform);
            var canvas=root.transform.Find("Canvas"); canvas.SetParent(ui,false); root.transform.Find("EventSystem").SetParent(input,false);
            Move(root.GetComponent<SceneNavigator>(),Group("Navigation",systems)); Move(root.GetComponent<TitleScreen>(),canvas); Move(root.GetComponent<VerificationTelemetry>(),diagnostics);
            var audio=CreateAudio(root.transform,null,null); AddButtonFeedback(root,audio); audio.gameObject.AddComponent<AudioListener>();
            var qa=root.GetComponentInChildren<VerificationTelemetry>(true); Set(qa,"sceneRoot",root.transform); Set(qa,"title",root.GetComponentInChildren<TitleScreen>(true));
            EditorSceneManager.SaveScene(scene);
        }
        internal static T Get<T>(Object target,string name) where T:Object=>new SerializedObject(target).FindProperty(name).objectReferenceValue as T;
        internal static void Set(Object target,string name,Object value)
        { var data=new SerializedObject(target); var property=data.FindProperty(name)??throw new InvalidOperationException(target.name+" missing "+name); property.objectReferenceValue=value; data.ApplyModifiedPropertiesWithoutUndo(); }
        internal static void SetArray(Object target,string name,Object[] values)
        { var data=new SerializedObject(target); var property=data.FindProperty(name); property.arraySize=values.Length; for(int i=0;i<values.Length;i++) property.GetArrayElementAtIndex(i).objectReferenceValue=values[i]; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetBool(Object target,string name,bool value)
        { var data=new SerializedObject(target); data.FindProperty(name).boolValue=value; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetEnum(Object target,string name,int value)
        { var data=new SerializedObject(target); data.FindProperty(name).enumValueIndex=value; data.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
