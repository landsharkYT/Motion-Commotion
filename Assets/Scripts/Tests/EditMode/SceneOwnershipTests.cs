using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    public sealed class SceneOwnershipTests
    {
        private GameObject root;
        [SetUp] public void Load()=>root=PrefabUtility.LoadPrefabContents("Assets/Prefabs/Gameplay/Gameplay.prefab");
        [TearDown] public void Unload()=>PrefabUtility.UnloadPrefabContents(root);
        [Test] public void ControllersHaveMeaningfulOwnersAndCompleteComposition()
        {
            var scene=root.GetComponent<GameplayScene>(); Assert.That(scene,Is.Not.Null);
            Assert.That(root.GetComponents<MonoBehaviour>().Length,Is.EqualTo(1));
            foreach(string name in new[]{"Systems","World","Cameras","UI","Input","Diagnostics","Audio"}) Assert.That(root.transform.Find(name),Is.Not.Null,name);
            Assert.That(scene.Session.transform.parent.name,Is.EqualTo("Systems"));
            Assert.That(scene.Camera.name,Is.EqualTo("PhysicsCamera"));
            Assert.That(scene.Workspace.name,Is.EqualTo("GameplayContent"));
            Assert.That(scene.Toolbar.name,Is.EqualTo("Controls")); Assert.That(scene.UI.name,Is.EqualTo("Canvas"));
            foreach(var reference in new Object[]{scene.Session,scene.Simulation,scene.Attempt,scene.Navigation,scene.Camera,scene.Workspace,scene.Toolbar,scene.UI,scene.Audio}) Assert.That(reference,Is.Not.Null);
            Assert.That(root.GetComponentsInChildren<AudioListener>(true).Length,Is.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true).Length,Is.EqualTo(1));
        }
        [Test] public void FixedControlsAndAllReferencePagesExistBeforePlay()
        {
            var buttons=root.GetComponentsInChildren<Button>(true);
            foreach(string name in new[]{"SwapSides","Undo","ResetEquation","EarlierTime","LaterTime","ConfirmEquation","ControlsTab0","ControlsTab1","ControlsTab2","Operation_Add","Operation_Subtract","Operation_Multiply","Operation_Divide"})
                Assert.That(buttons.Count(x=>x.name==name),Is.EqualTo(1),name);
            var rects=root.GetComponentsInChildren<RectTransform>(true);
            foreach(string name in new[]{"SimulationTimer","SpeedWarning","MouseKeyboardPage","TrackpadPage","TouchPage"}) Assert.That(rects.Count(x=>x.name==name),Is.EqualTo(1),name);
        }
        [Test] public void SerializedDependenciesSurvivePrefabExtraction()
        {
            foreach(var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Assert.That(component,Is.Not.Null,"Missing script");
                if(component.GetType().Namespace!="MotionCommotion") continue;
                var data=new SerializedObject(component); var property=data.GetIterator();
                while(property.Next(true))
                {
                    if(property.propertyType!=SerializedPropertyType.ObjectReference || property.name=="m_Script") continue;
                    if(component.GetType().GetField(property.propertyPath.Split('.')[0],System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.DeclaredOnly)==null) continue;
                    if(property.propertyPath=="title" || (component is FeedbackAudio && property.name=="clip") || property.propertyPath.Contains("OnTriggered") || property.propertyPath.Contains("m_OnClick") || property.propertyPath.Contains("m_Target")) continue;
                    Assert.That(property.objectReferenceValue,Is.Not.Null,component.GetType().Name+"."+property.propertyPath);
                }
            }
        }
        [Test] public void FixedSectionsUseAuthoredNestedPrefabsAndAudioStartsSilent()
        {
            foreach(string path in new[]{"UI/Canvas","UI/Canvas/Modals/SettingsModal","UI/Canvas/Modals/HintModal","UI/Canvas/Modals/OutcomeModal","UI/Canvas/Modals/ControlsModal","UI/Canvas/Modals/EquationEditorModal","UI/Canvas/GameplayContent/WorldHUD"})
                Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(root.transform.Find(path).gameObject),Is.True,path);
            foreach(var source in root.GetComponentsInChildren<AudioSource>(true)) { Assert.That(source.clip,Is.Null); Assert.That(source.playOnAwake,Is.False); }
            var scope=root.GetComponentInChildren<UiTemplateScope>(true);
            Assert.That(scope.Templates.Container,Is.Not.Null); Assert.That(scope.Templates.Label,Is.Not.Null); Assert.That(scope.Templates.Input,Is.Not.Null); Assert.That(scope.Templates.Button,Is.Not.Null);
        }
        [Test] public void TitleUsesLocalViewNavigationAndAudioOwners()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Application/Title.unity",OpenSceneMode.Additive);
            try
            {
                var title=scene.GetRootGameObjects().Single(x=>x.name=="Title");
                Assert.That(title.GetComponents<MonoBehaviour>(),Is.Empty);
                Assert.That(title.GetComponentInChildren<TitleScreen>(true).name,Is.EqualTo("Canvas"));
                Assert.That(title.GetComponentInChildren<SceneNavigator>(true).transform.parent.name,Is.EqualTo("Systems"));
                Assert.That(title.GetComponentsInChildren<AudioListener>(true).Length,Is.EqualTo(1));
                Assert.That(title.transform.Find("UI/Canvas/SelectionView/OpenLevelEditorMenu"),Is.Not.Null);
            }
            finally { EditorSceneManager.CloseScene(scene,true); }
        }
        [TestCase("InGame",61,2)]
        [TestCase("Sandbox",54,2)]
        public void AuthoredSceneOverridesRemainLiveWithTheirOriginalValues(string sceneName,int expectedCount,int expectedCameraComponents)
        {
            string path=sceneName=="Sandbox"?"Assets/Scenes/Testing/Sandbox.unity":"Assets/Scenes/Application/InGame.unity";
            var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool opened=!scene.IsValid() || !scene.isLoaded;
            if(opened) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                var instance=scene.GetRootGameObjects().Single(x=>x.GetComponent<GameplayScene>());
                var modifications=PrefabUtility.GetPropertyModifications(instance);
                Assert.That(modifications.Length,Is.EqualTo(expectedCount));
                foreach(var modification in modifications)
                {
                    Assert.That(modification.target,Is.Not.Null,"Orphaned override: "+modification.propertyPath);
                    string expected=modification.propertyPath=="m_Name"?"Gameplay":modification.propertyPath=="m_LocalRotation.w"?"1":"0";
                    Assert.That(modification.value,Is.EqualTo(expected),modification.propertyPath);
                    Assert.That(modification.objectReference,Is.Null);
                }
                Assert.That(instance.GetComponentsInChildren<MonoBehaviour>(true).Count(x=>x && x.GetType().Name=="UniversalAdditionalCameraData"),Is.EqualTo(expectedCameraComponents));
            }
            finally { if(opened) EditorSceneManager.CloseScene(scene,true); }
        }
    }
}
