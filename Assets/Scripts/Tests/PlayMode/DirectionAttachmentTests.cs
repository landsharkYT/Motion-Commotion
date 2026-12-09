using System.Collections;
using System.Linq;
using MotionCommotion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    public sealed class DirectionAttachmentTests
    {
        private MotionCommotionSession session;
        private BlockWorkspace workspace;
        [UnitySetUp] public IEnumerator SetUp()
        { yield return SceneManager.LoadSceneAsync("InGame"); yield return null; session=Object.FindAnyObjectByType<MotionCommotionSession>(); session.enabled=false; workspace=session.GetComponentInParent<GameplayScene>().GetComponentInChildren<BlockWorkspace>(true); yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { yield return SceneManager.LoadSceneAsync("LevelEditor"); }
        private BlockCard Palette(string name)=>session.GetComponentInParent<GameplayScene>().GetComponentsInChildren<BlockCard>().Single(x=>x.name=="Palette_"+name);
        private BlockCard Root()=>workspace.ProgramContainer.GetComponentsInChildren<BlockCard>().Single(x=>x.name.StartsWith("Command_"));
        private PointerEventData Begin(BlockDrag source)
        {
            var rect=(RectTransform)source.transform;
            var data=new PointerEventData(EventSystem.current) { pointerDrag=source.gameObject,position=rect.TransformPoint(new Vector2(rect.rect.xMin+6,rect.rect.center.y)) };
            workspace.Gestures.BeginDrag(source.Payload,data); Canvas.ForceUpdateCanvases(); return data;
        }
        private IEnumerator Append(string name)
        {
            var data=Begin(Palette(name).Header.GetComponent<BlockDrag>());
            var ghost=session.GetComponentInParent<GameplayScene>().GetComponentsInChildren<BlockCard>().Single(x=>x.name=="DragGhost");
            var rect=(RectTransform)workspace.ProgramContainer.Find("StartConnector");
            Vector2 Edge(RectTransform r)=>r.TransformPoint(new Vector2(r.rect.xMin+49,r.rect.yMax));
            data.position+=Edge(rect)-Edge(ghost.Background.rectTransform); workspace.Gestures.DropCommand(data); workspace.EndDrag();
            yield return null; yield return null; Canvas.ForceUpdateCanvases();
        }
        private IEnumerator Drop(string name,DirectionAttachment target)
        {
            var data=Begin(Palette(name).Header.GetComponent<BlockDrag>()); var rect=(RectTransform)target.transform;
            data.position=rect.TransformPoint(rect.rect.center);
            Assert.That(ExecuteEvents.ExecuteHierarchy(target.gameObject,data,ExecuteEvents.dropHandler),Is.Not.Null); workspace.EndDrag();
            yield return null; yield return null; Canvas.ForceUpdateCanvases();
        }
        [UnityTest] public IEnumerator BothOrdersUseDocksAndKeepEquationWidthAndTwoInstructionBudget()
        {
            foreach(bool equationFirst in new[]{true,false})
            {
                session.Clear(); workspace.Rebuild(); yield return null; yield return null;
                yield return Append(equationFirst?"Force":"Direction");
                Assert.That(session.Validation.Valid,Is.False); var dock=Root().GetComponentInChildren<DirectionAttachment>();
                Assert.That(dock.AcceptDirection,Is.EqualTo(equationFirst));
                yield return Drop(equationFirst?"Direction":"Force",dock);
                Assert.That(session.Program.Commands.Count,Is.EqualTo(2)); Assert.That(session.Validation.Valid,Is.True);
                Assert.That(Root().GetComponentsInChildren<DirectionAttachment>().Single().name,Is.EqualTo("DirectionCap"));
                Assert.That(Root().GetComponentsInChildren<InputField>().Count(x=>x.name=="Input_angle"),Is.EqualTo(1));
                Assert.That(session.Run(),Is.True); Assert.That(session.TimeBudget,Is.EqualTo(7)); Assert.That(session.Time,Is.Zero);
                session.ResetExperiment(); workspace.Rebuild(); yield return null;
            }
        }
        [UnityTest] public IEnumerator ReplacementUnlinkAndResetPreserveNestedEquationContent()
        {
            var direction=new ProgramCommand(CommandKind.Direction); var force=new ProgramCommand(CommandKind.Force);
            force.Value.Expression.Inputs[1].Expression=new FormulaExpression(FormulaId.AverageAcceleration); var expression=force.Value.Expression;
            session.Program.Commands.Add(direction); session.Program.Commands.Add(force); workspace.Rebuild(); yield return null; yield return null;
            var field=Palette("Direction").GetComponentsInChildren<InputField>().Single(x=>x.name=="Input_angle"); field.text="45"; field.onEndEdit.Invoke("45");
            yield return Drop("Direction",Root().GetComponentInChildren<DirectionAttachment>());
            Assert.That(session.Program.Commands[0].Value.Text,Is.EqualTo("45")); Assert.That(force.Value.Expression,Is.SameAs(expression));
            var arrow=Root().GetComponentInChildren<DirectionArrow>(); yield return null; Assert.That(arrow.Angle,Is.EqualTo(45));
            Root().GetComponentsInChildren<Button>().Single(x=>x.name=="RemoveDirection").onClick.Invoke(); yield return null; yield return null;
            Assert.That(session.Program.Commands.Single(),Is.SameAs(force)); Assert.That(session.Validation.Valid,Is.False);
            Assert.That(Root().GetComponentInChildren<DirectionAttachment>().name,Is.EqualTo("DirectionDock"));
            yield return Drop("Direction",Root().GetComponentInChildren<DirectionAttachment>());
            Assert.That(session.Run(),Is.True); session.TogglePause();
            Root().GetComponentsInChildren<Button>().Single(x=>x.name=="RemoveDirection").onClick.Invoke(); Assert.That(session.Program.Commands.Count,Is.EqualTo(2));
            session.ResetExperiment(); workspace.Rebuild(); Assert.That(session.Program.Commands[1].Value.Expression,Is.SameAs(expression)); yield return null;
        }
        [UnityTest] public IEnumerator CapDragReturnsBothPiecesAndRejectedReplacementPreservesProgram()
        {
            session.Program.Commands.Add(new ProgramCommand(CommandKind.Direction)); session.Program.Commands.Add(new ProgramCommand(CommandKind.Force)); workspace.Rebuild(); yield return null; yield return null;
            var root=Root(); yield return Drop("MotionPosition",root.GetComponentInChildren<DirectionAttachment>());
            Assert.That(session.Program.Commands.Count,Is.EqualTo(2)); Assert.That(workspace.Notice,Is.EqualTo("Invalid placement"));
            var cap=root.GetComponentInChildren<DirectionAttachment>(); var data=Begin(cap.GetComponent<BlockDrag>());
            Assert.That(session.GetComponentInParent<GameplayScene>().GetComponentsInChildren<BlockCard>().Single(x=>x.name=="DragGhost").GetComponentInChildren<DirectionArrow>(),Is.Not.Null);
            workspace.Gestures.DropOnPalette(); workspace.EndDrag(); yield return null; yield return null;
            Assert.That(session.Program.Commands,Is.Empty); Assert.That(session.Time,Is.Zero);
        }
        [UnityTest] public IEnumerator AllDirectedVariantsGetExactlyOneCapAndNestedValuesNeverGetOne()
        {
            foreach(var formula in System.Enum.GetValues(typeof(FormulaId)).Cast<FormulaId>().Where(x=>!FormulaVariants.IsPure(x)))
            {
                session.Program.Commands.Clear(); var kind=EquationCommands.ForFormula(formula); var command=new ProgramCommand(kind); command.Value.Expression=new FormulaExpression(formula);
                if(EquationCommands.RequiresDirection(kind)) session.Program.Commands.Add(new ProgramCommand(CommandKind.Direction));
                session.Program.Commands.Add(command); workspace.Rebuild(); yield return null;
                Assert.That(Root().GetComponentsInChildren<DirectionArrow>().Length,Is.EqualTo(EquationCommands.RequiresDirection(kind)?1:0));
                Assert.That(Root().GetComponentsInChildren<DirectionAttachment>().Length,Is.EqualTo(EquationCommands.RequiresDirection(kind)?1:0));
            }
        }
        [UnityTest] public IEnumerator UnlinkTooltipStaysOnscreenWithBlocksCollapsed()
        {
            session.Program.Commands.Add(new ProgramCommand(CommandKind.Direction)); session.Program.Commands.Add(new ProgramCommand(CommandKind.Force)); workspace.Rebuild();
            session.GetComponentInParent<GameplayScene>().GetComponentInChildren<GameplayLayout>(true).SetPanels(false,true); yield return null; yield return null; Canvas.ForceUpdateCanvases();
            var button=Root().GetComponentsInChildren<Button>().Single(x=>x.name=="RemoveDirection");
            ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerEnterHandler); yield return null;
            var label=session.GetComponentInParent<GameplayScene>().GetComponentsInChildren<Text>().Single(x=>x.name=="TooltipText"); Assert.That(label.text,Is.EqualTo("Remove Direction"));
            var corners=new Vector3[4]; label.rectTransform.GetWorldCorners(corners);
            Assert.That(corners[0].x,Is.GreaterThanOrEqualTo(0)); Assert.That(corners[2].x,Is.LessThanOrEqualTo(Screen.width));
            Assert.That(corners[0].y,Is.GreaterThanOrEqualTo(0)); Assert.That(corners[2].y,Is.LessThanOrEqualTo(Screen.height));
            ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerExitHandler); yield return null;
            Assert.That(session.GetComponentInParent<GameplayScene>().GetComponentsInChildren<Text>().Any(x=>x.name=="TooltipText"),Is.False);
        }
    }
}
