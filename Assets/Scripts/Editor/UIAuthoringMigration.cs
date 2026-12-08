using System;
using System.Collections.Generic;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MotionCommotion.Editor
{
    internal sealed class ControlsAuthoring
    {
        private Font font;
        private RectTransform body,content;
        private ScrollRect scroll;
        private Button[] tabs=new Button[3];
        public void Build(ControlsReference target)
        {
            font=SceneHierarchyMigration.Get<Font>(target,"font"); body=SceneHierarchyMigration.Get<RectTransform>(target,"body");

            var strip=UiFactory.Rect("Tabs",body); Anchor(strip,new Vector2(.04f,.76f),new Vector2(.96f,.84f));
            var layout=UiFactory.Horizontal(strip,8); layout.childForceExpandWidth=true;
            string[] names={"Mouse & Keyboard","Trackpad","Touch"};
            for(int i=0;i<tabs.Length;i++)
            {
                int index=i; tabs[i]=UiFactory.Button("ControlsTab"+i,strip,font,names[i],null);
                tabs[i].GetComponentInChildren<Text>().fontSize=17;
            }
            var view=UiFactory.Rect("ReferenceScroll",body); Anchor(view,new Vector2(.05f,.15f),new Vector2(.95f,.72f));
            view.gameObject.AddComponent<Image>().color=Color.white;
            scroll=view.gameObject.AddComponent<ScrollRect>(); scroll.horizontal=false; scroll.vertical=true;
            scroll.movementType=ScrollRect.MovementType.Clamped; scroll.scrollSensitivity=35;
            var viewport=UiFactory.Rect("Viewport",view); UiFactory.Stretch(viewport); viewport.gameObject.AddComponent<RectMask2D>();
            content=UiFactory.Rect("Content",viewport); content.anchorMin=new Vector2(0,1); content.anchorMax=Vector2.one; content.pivot=new Vector2(.5f,1); content.sizeDelta=Vector2.zero;
            UiFactory.Vertical(content,4,8);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport; scroll.content=content;
            viewport.offsetMax=new Vector2(-20,0);
            var rail=UiFactory.Rect("VerticalScrollbar",view); Anchor(rail,new Vector2(1,0),Vector2.one); rail.sizeDelta=new Vector2(12,0); rail.anchoredPosition=new Vector2(-6,0);
            rail.gameObject.AddComponent<Image>().color=new Color(.94f,.94f,.94f);
            var handle=UiFactory.Rect("Handle",rail); UiFactory.Stretch(handle); var handleImage=handle.gameObject.AddComponent<Image>(); handleImage.color=new Color(.65f,.68f,.7f);
            var scrollbar=rail.gameObject.AddComponent<Scrollbar>(); scrollbar.handleRect=handle; scrollbar.targetGraphic=handleImage; scrollbar.direction=Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar=scrollbar; scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;


        
            var pages=new RectTransform[3];
            for(int index=0;index<3;index++)
            {
                if(index>0) { content=UiFactory.Rect("Content",scroll.viewport); content.anchorMin=new Vector2(0,1); content.anchorMax=Vector2.one; content.pivot=new Vector2(.5f,1); content.sizeDelta=Vector2.zero; UiFactory.Vertical(content,4,8); content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize; }
                content.name=new[]{"MouseKeyboardPage","TrackpadPage","TouchPage"}[index];
            Heading("Blocks");
            Row("Add block","Drag Blocks → Active"); Row("Reorder","Drag to a connector");
            Row("Remove block","× or drag back to Blocks"); Row("Nest equation","Drag to a matching input");
            Row("Edit number",index==2?"Tap a white input":"Click a white input");
            Row("Apply edit",index==2?"Tap outside":"Enter or click outside"); if(index!=2) Row("Cancel edit","Esc");
            var editRow=Row("Edit equation","");
            var pencil=UiFactory.Rect("PencilWithSparkles",editRow); pencil.anchorMin=pencil.anchorMax=new Vector2(.35f,.5f); pencil.sizeDelta=new Vector2(26,26); pencil.anchoredPosition=new Vector2(15,0);
            var graphic=pencil.gameObject.AddComponent<EquationEditIcon>(); graphic.color=new Color(.12f,.14f,.16f); graphic.raycastTarget=false;
            Row("Rearrange","Drag a variable or term"); IconRow("Swap sides",IconKind.Swap);
            Heading("Camera"); Row("Map only","");
            Row("Pan",index==0?"Middle-drag or Space + left-drag":index==1?"Space + click-drag":"One-finger drag");
            Row("Zoom",index==0?"Mouse wheel":index==1?"Two-finger scroll":"Two-finger pinch");
            if(index==2) Row("Pan + zoom","Drag and pinch");
            IconRow("Center camera",IconKind.Center);
            Heading("Playback & menus"); IconRow("Run",IconKind.Play); IconRow("Pause / resume",IconKind.Pause,IconKind.Play);
            IconRow("Reset attempt",IconKind.Reset); IconRow("Clear program",IconKind.Clear);
            IconRow("Hide panel",IconKind.Chevron); IconRow("Show panels",IconKind.Menu);
            if(index!=2) { Row("Select button","Arrow keys"); Row("Activate button","Enter"); Row("Back / close","Esc"); }

                pages[index]=content; content.gameObject.SetActive(index==0);
            }
            scroll.content=pages[0];
            SceneHierarchyMigration.SetArray(target,"tabs",tabs); SceneHierarchyMigration.SetArray(target,"pages",pages); SceneHierarchyMigration.Set(target,"scroll",scroll);
        }
        private void Heading(string text)
        {
            var label=UiFactory.Text(text,content,font,text,21); label.fontStyle=FontStyle.Bold; UiFactory.Height(label.gameObject,36);
        }
        private RectTransform Row(string label,string input)
        {
            var row=UiFactory.Rect(label,content); UiFactory.Height(row.gameObject,44);
            var left=UiFactory.Text("Action",row,font,label,17); Anchor(left.rectTransform,Vector2.zero,new Vector2(.34f,1)); left.alignment=TextAnchor.MiddleLeft;
            var right=UiFactory.Text("Input",row,font,input,17); Anchor(right.rectTransform,new Vector2(.35f,0),Vector2.one); right.alignment=TextAnchor.MiddleLeft;
            return row;
        }
        private void IconRow(string label,IconKind kind,IconKind? second=null)
        {
            var row=Row(label,""); Icon(row,kind,0); if(second.HasValue) Icon(row,second.Value,44);
        }
        private static void Icon(RectTransform row,IconKind kind,float offset)
        {
            var rect=UiFactory.Rect(kind.ToString(),row); rect.anchorMin=rect.anchorMax=new Vector2(.35f,.5f);
            rect.sizeDelta=new Vector2(26,26); rect.anchoredPosition=new Vector2(15+offset,0);
            var icon=rect.gameObject.AddComponent<ControlIcon>(); icon.Kind=kind; icon.color=new Color(.12f,.14f,.16f); icon.raycastTarget=false;
        }
        private static void Anchor(RectTransform rect,Vector2 min,Vector2 max)
        { rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero; }
    }
    internal static class EquationAuthoring
    {
        internal static void Build(EquationEditor target)
        {
            var body=SceneHierarchyMigration.Get<RectTransform>(target,"body"); var font=SceneHierarchyMigration.Get<Font>(target,"font");
            Button swap,undo,reset,earlier,later,confirm; RectTransform viewport,content; Text feedback;
            var toolbar=UiFactory.Rect("EditorToolbar",body); Anchor(toolbar,new Vector2(.05f,.78f),new Vector2(.95f,.85f)); UiFactory.Horizontal(toolbar,10).childForceExpandHeight=false;
            swap=UiFactory.Button("SwapSides",toolbar,font,"",null); Size(swap.gameObject,48,44);
            var icon=UiFactory.Rect("Icon",swap.transform); UiFactory.Stretch(icon); icon.offsetMin=new Vector2(9,9); icon.offsetMax=new Vector2(-9,-9); icon.gameObject.AddComponent<ControlIcon>().Kind=IconKind.Swap;
            undo=UiFactory.Button("Undo",toolbar,font,"Undo",null); Size(undo.gameObject,90,44);
            reset=UiFactory.Button("ResetEquation",toolbar,font,"Reset",null); Size(reset.gameObject,90,44);
            var scrollRect=UiFactory.Rect("EquationScroll",body); Anchor(scrollRect,new Vector2(.04f,.26f),new Vector2(.96f,.76f));
            scrollRect.gameObject.AddComponent<Image>().color=Color.white;
            var scroll=scrollRect.gameObject.AddComponent<ScrollRect>(); scroll.horizontal=false; scroll.movementType=ScrollRect.MovementType.Clamped; scroll.scrollSensitivity=30;
            viewport=UiFactory.Rect("Viewport",scrollRect); UiFactory.Stretch(viewport); viewport.gameObject.AddComponent<RectMask2D>();
            content=UiFactory.Rect("Content",viewport); content.anchorMin=new Vector2(0,1); content.anchorMax=Vector2.one; content.pivot=new Vector2(.5f,1); content.sizeDelta=Vector2.zero;
            var contentLayout=UiFactory.Vertical(content,12,8); contentLayout.childForceExpandWidth=false; contentLayout.childAlignment=TextAnchor.UpperCenter; content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize; scroll.content=content; scroll.viewport=viewport;
            var choices=UiFactory.Rect("TimeChoices",body); Anchor(choices,new Vector2(.16f,.16f),new Vector2(.84f,.24f)); UiFactory.Horizontal(choices,12).childForceExpandWidth=true;
            earlier=UiFactory.Button("EarlierTime",choices,font,"Earlier time",null);
            later=UiFactory.Button("LaterTime",choices,font,"Later time",null);
            feedback=UiFactory.Text("EditorFeedback",body,font,"",16); feedback.alignment=TextAnchor.MiddleCenter; feedback.color=new Color(.8f,.06f,.06f); Anchor(feedback.rectTransform,new Vector2(.04f,.09f),new Vector2(.96f,.15f));
            confirm=UiFactory.Button("ConfirmEquation",body,font,"Confirm new equation",null); Anchor((RectTransform)confirm.transform,new Vector2(.28f,.015f),new Vector2(.72f,.085f));
        
            var shield=UiFactory.Rect("OperationShield",target.transform); UiFactory.Stretch(shield); shield.gameObject.AddComponent<Image>().color=Color.clear; shield.gameObject.AddComponent<Button>();
            var popup=UiFactory.Rect("OperationMenu",shield); popup.anchorMin=popup.anchorMax=new Vector2(.5f,.5f); popup.pivot=new Vector2(0,1); popup.sizeDelta=new Vector2(170,192); popup.gameObject.AddComponent<Image>().color=Color.white; UiFactory.Vertical(popup,6,4);
            var operations=new List<Button>();
            foreach(EquationOperation operation in Enum.GetValues(typeof(EquationOperation))) { var button=UiFactory.Button("Operation_"+operation,popup,font,operation.ToString(),null); UiFactory.Height(button.gameObject,42); operations.Add(button); }
            shield.gameObject.SetActive(false);
            SceneHierarchyMigration.SetArray(target,"operations",operations.ToArray());
            Object[] values={swap,undo,reset,earlier,later,confirm,viewport,content,feedback,shield,popup};
            string[] names={"swap","undo","reset","earlier","later","confirm","viewport","content","feedback","shield","popup"};
            for(int i=0;i<names.Length;i++) SceneHierarchyMigration.Set(target,names[i],values[i]);
        }
        private static void Size(GameObject go,float width,float height) { var size=go.GetComponent<LayoutElement>()??go.AddComponent<LayoutElement>(); size.minWidth=size.preferredWidth=width; size.minHeight=size.preferredHeight=height; }
        private static void Anchor(RectTransform rect,Vector2 min,Vector2 max) { rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero; }
    }
}
