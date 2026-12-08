using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MotionCommotion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    public sealed class SceneAuthoringTests
    {
        private GameplayScene scene;
        private Button Button(string name)=>scene.GetComponentsInChildren<Button>(true).Single(x=>x.name==name);
        [UnitySetUp] public IEnumerator Load() { yield return SceneManager.LoadSceneAsync("InGame"); yield return null; scene=Object.FindAnyObjectByType<GameplayScene>(); }
        [UnityTearDown] public IEnumerator Unload() { yield return SceneManager.LoadSceneAsync("LevelEditor"); }
        [UnityTest] public IEnumerator StaticControlsKeepIdentityAcrossMenuAndTabChanges()
        {
            var tabs=scene.GetComponentsInChildren<Button>(true).Where(x=>x.name.StartsWith("ControlsTab")).ToArray();
            var pages=scene.GetComponentsInChildren<RectTransform>(true).Where(x=>x.name.EndsWith("Page")).ToArray();
            for(int pass=0;pass<2;pass++)
            {
                Button("SettingsOpen").onClick.Invoke(); Button("ControlsOpen").onClick.Invoke(); yield return null;
                foreach(var tab in tabs) { tab.onClick.Invoke(); yield return null; }
                Assert.That(pages.All(x=>x),Is.True); Assert.That(tabs.All(x=>x),Is.True);
                scene.UI.CloseModal(); scene.UI.CloseModal();
            }
            scene.UI.OpenEquationEditor(new FormulaExpression(FormulaId.Force)); yield return null;
            var confirm=Button("ConfirmEquation"); scene.UI.CloseModal();
            scene.UI.OpenEquationEditor(new FormulaExpression(FormulaId.Weight)); yield return null;
            Assert.That(Button("ConfirmEquation"),Is.SameAs(confirm));
        }
        [UnityTest] public IEnumerator FeedbackIsSuccessfulOnlyAndSubscriptionsDoNotDuplicate()
        {
            var cues=new List<FeedbackCue>(); scene.Audio.Triggered+=cues.Add;
            Assert.That(scene.Session.Run(),Is.False); Assert.That(cues,Is.Empty);
            scene.Audio.enabled=false; scene.Audio.enabled=true; scene.Audio.enabled=false; scene.Audio.enabled=true;
            scene.Session.Program.Commands.Add(new ProgramCommand(CommandKind.Wait)); scene.Workspace.Rebuild();
            Assert.That(cues,Is.Empty,"Building a view must be silent");
            Button("Run").onClick.Invoke(); yield return null;
            Assert.That(cues,Is.EqualTo(new[]{FeedbackCue.Run}));
            scene.Session.TogglePause(); scene.Session.TogglePause(); scene.Session.ResetExperiment();
            Assert.That(cues,Is.EqualTo(new[]{FeedbackCue.Run,FeedbackCue.Pause,FeedbackCue.Resume,FeedbackCue.Reset}));
            Assert.That(scene.GetComponentsInChildren<AudioSource>().Where(x=>x.name=="GameplayAudio" || x.name=="OutcomeAudio").All(x=>!x.isPlaying),Is.True,"Reset cancels character voices and queued outcomes");
        }
        [UnityTest] public IEnumerator ClosingReusedOperationPopupRestoresActiveKeyboardFocus()
        {
            scene.UI.OpenEquationEditor(new FormulaExpression(FormulaId.Force)); yield return null;
            var editor=scene.GetComponentInChildren<EquationEditor>(true);
            var symbol=editor.GetComponentsInChildren<EquationSymbolDrag>().First(x=>x.Token=="m");
            var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) {position=symbol.transform.position};
            editor.BeginDrag("m",(RectTransform)symbol.transform,pointer); editor.Drop(pointer,false); editor.EndDrag();
            Assert.That(editor.PopupOpen,Is.True);
            var operation=editor.GetComponentsInChildren<Button>().First(x=>x.name=="Operation_Divide");
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(operation.gameObject);
            editor.Escape(); yield return null;
            Assert.That(editor.PopupOpen,Is.False);
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject,Is.EqualTo(editor.FocusTarget.gameObject));
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.activeInHierarchy,Is.True);
        }
        [UnityTest] public IEnumerator OpeningSettingsPausesWithoutLayeringPauseAndClickCues()
        {
            scene.Session.Program.Commands.Add(new ProgramCommand(CommandKind.Wait)); scene.Workspace.Rebuild(); scene.Session.Run();
            var cues=new List<FeedbackCue>(); scene.Audio.Triggered+=cues.Add;
            Button("SettingsOpen").onClick.Invoke(); yield return null;
            Assert.That(scene.Session.State,Is.EqualTo(SessionState.Paused));
            Assert.That(cues,Is.EqualTo(new[]{FeedbackCue.Button}));
        }
        [UnityTest] public IEnumerator NestedAndWholeBlockRemovalEachEmitOneCue()
        {
            var force=new ProgramCommand(CommandKind.Force);
            force.Value.Expression.Inputs[1].Expression=new FormulaExpression(FormulaId.AverageAcceleration);
            scene.Session.Program.Commands.Add(force); scene.Workspace.Rebuild(); yield return null;
            var cues=new List<FeedbackCue>(); scene.Audio.Triggered+=cues.Add;
            var nested=scene.Workspace.ProgramContainer.GetComponentsInChildren<BlockCard>().First(x=>x.name=="Formula_"+force.Value.Expression.Inputs[1].Expression.Id && x.Remove.gameObject.activeSelf);
            nested.Remove.onClick.Invoke(); yield return null;
            Assert.That(cues,Is.EqualTo(new[]{FeedbackCue.BlockRemoved}));
            var command=scene.Workspace.ProgramContainer.GetComponentsInChildren<BlockCard>().Single(x=>x.name.StartsWith("Command_"));
            command.Remove.onClick.Invoke(); yield return null;
            Assert.That(cues,Is.EqualTo(new[]{FeedbackCue.BlockRemoved,FeedbackCue.BlockRemoved}));
            Assert.That(scene.Session.Program.Commands,Is.Empty);
        }
        [UnityTest] public IEnumerator ReenteringGameplayKeepsOneListenerAndFreshSession()
        {
            scene.Session.Program.Commands.Add(new ProgramCommand(CommandKind.Wait));
            yield return SceneManager.LoadSceneAsync("Title"); yield return null;
            Assert.That(Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));
            yield return SceneManager.LoadSceneAsync("InGame"); yield return null;
            scene=Object.FindAnyObjectByType<GameplayScene>();
            Assert.That(scene.Session.Program.Commands,Is.Empty);
            Assert.That(Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));
            Assert.That(scene.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>().Length,Is.EqualTo(1));
        }
    }
}
