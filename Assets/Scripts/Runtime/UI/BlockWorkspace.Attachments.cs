using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed partial class BlockWorkspace
    {
        private DirectionAttachment highlightedAttachment;
        private ProgramCommand dragCandidate;
        private void DrawAngle(RectTransform parent,ProgramCommand direction,string commandId)
        {
            var arrow=UiFactory.Rect("DirectionArrow",parent); Width(arrow.gameObject,24); UiFactory.Height(arrow.gameObject,26);
            var icon=arrow.gameObject.AddComponent<ControlIcon>(); icon.Kind=IconKind.Direction; icon.color=new Color(.12f,.14f,.16f); icon.raycastTarget=false;
            var binding=arrow.gameObject.AddComponent<DirectionArrow>(); binding.Input=direction.Value; binding.Icon=icon;
            DrawInput(parent,direction.Value,new InputDefinition("angle",Dimension.Angle,"0"),null,commandId,false);
            MathText(parent,"DegreesUnit","degrees");
        }
        private DirectionAttachment Dock(RectTransform rect,ProgramCommand target,bool direction,Color color)
        {
            var image=rect.GetComponent<Image>()??rect.gameObject.AddComponent<Image>(); image.color=color;
            var dock=rect.gameObject.AddComponent<DirectionAttachment>(); dock.Workspace=this; dock.Target=target; dock.AcceptDirection=direction; dock.Highlight=image; dock.RestingColor=color;
            return dock;
        }
        private void MissingDock(BlockCard card,ProgramCommand target,bool direction)
        {
            var rect=UiFactory.Rect(direction?"DirectionDock":"EquationDock",card.Background.transform);
            if(direction) rect.SetAsFirstSibling();
            UiFactory.Height(rect.gameObject,30);
            Dock(rect,target,direction,new Color(.87f,.93f,.99f));
            var outline=rect.gameObject.AddComponent<Outline>(); outline.effectColor=new Color(.4f,.6f,.8f); outline.effectDistance=new Vector2(1,-1);
            var label=UiFactory.Text("DockLabel",rect,Font,direction?"Direction":"Equation",14); UiFactory.Stretch(label.rectTransform); label.alignment=TextAnchor.MiddleCenter;
        }
        private void AttachCap(BlockCard card,ProgramCommand direction,ProgramCommand equation)
        {
            var color=PaletteColor(FormulaId.Force,CommandKind.Direction);
            card.Header.GetComponent<Image>().color=card.BaseColor;
            card.BaseColor=color; card.Background.color=color;
            card.Background.GetComponent<VerticalLayoutGroup>().spacing=0;
            var cap=UiFactory.Rect("DirectionCap",card.Background.transform); cap.SetAsFirstSibling();
            UiFactory.Height(cap.gameObject,32); var row=UiFactory.Horizontal(cap,2); row.childForceExpandHeight=false; row.childAlignment=TextAnchor.MiddleLeft;
            Dock(cap,equation,true,color); DrawAngle(cap,direction,direction.Id);
            var unlink=UiFactory.Button("RemoveDirection",cap,Font,"",()=> { if(session.Editable && ProgramEditing.Unlink(session.Program,equation)) { rebuild=true; Emit(FeedbackCue.BlockRemoved); } });
            unlink.GetComponent<ButtonFeedback>().SuppressDefault();
            Width(unlink.gameObject,26); UiFactory.Height(unlink.gameObject,28);
            var icon=UiFactory.Rect("UnlinkIcon",unlink.transform); UiFactory.Stretch(icon); icon.gameObject.AddComponent<ControlIcon>().Kind=IconKind.Unlink;
            var tooltip=unlink.gameObject.AddComponent<DirectionTooltip>(); tooltip.Layer=dragLayer; tooltip.Font=Font;
            AddDrag(cap,new DragPayload{Command=equation},equation.Kind.ToString());
        }
        private ProgramCommand AttachmentCandidate()
        {
            if(drag==null || drag.Expression!=null) return null;
            var command=dragCandidate;
            if(command==null || drag.Command!=null && ProgramEditing.GroupFor(session.Program,command)?.Count!=1) return null;
            return command;
        }
        private bool Compatible(DirectionAttachment dock,ProgramCommand command)
        {
            if(command==null || dock.Target==command) return false;
            if(dock.AcceptDirection) return command.Kind==CommandKind.Direction;
            return EquationCommands.RequiresDirection(command.Kind) && ProgramEditing.GroupFor(session.Program,dock.Target)?.Count==1;
        }
        public void DropAttachment(DirectionAttachment dock)
        {
            if(!session.Editable) return;
            var command=AttachmentCandidate();
            if(!Compatible(dock,command)) { notice.text="Invalid placement"; return; }
            bool applied=dock.AcceptDirection?ProgramEditing.AttachDirection(session.Program,command,dock.Target):ProgramEditing.AttachEquation(session.Program,command,dock.Target);
            if(applied) { rebuild=true; notice.text=""; Emit(FeedbackCue.BlockPlaced); } else notice.text="Invalid placement";
        }
        private void ClearAttachmentHighlight()
        { if(highlightedAttachment) highlightedAttachment.Highlight.color=highlightedAttachment.RestingColor; highlightedAttachment=null; }
    }
}
