using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowRepairer
{
    public sealed partial class WorkshopHud
    {
        private bool whale;
        private RectTransform eyePanel, instrumentPanel, pupil, sightBadge, endBadge;
        private readonly Button[] arrows = new Button[4];
        private readonly Image[][] chevrons = new Image[4][];
        private readonly Text[] readouts = new Text[4];
        private readonly RectTransform[] pointers = new RectTransform[4];
        private readonly Vector2Int[] directions = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
        private Action<Vector2Int> moveView;
        private Vector2 eyePosition;
        private int lampMoves;
        private Image pupilImage;
        private Text eyeLabel, debugTitle;

        // At the observation window the diagnostic tiles fit the right-hand
        // column so even a 4:3 viewport keeps the complete silhouette visible.
        private void FitDebug(float width)
        {
            bool column = whale && width>=1120;
            debugTitle.gameObject.SetActive(!column);
            debugPanel.localScale = Vector3.one;
            if (!column)
            {
                StretchAt(debugIou.rectTransform,1,1,150,-42,15,31);
                debugIou.alignment=TextAnchor.MiddleRight;
                return;
            }
            float space=(width-760)*.5f;
            float scale=Mathf.Clamp((space-22)/232,.68f,1.02f);
            float edge=Mathf.Max(6,(space-232*scale)*.5f);
            debugPanel.localScale=Vector3.one*scale;
            Place(debugPanel,new Vector2(1,.5f),-edge-232*scale,-321*scale,232,642);
            Place(debugIou.rectTransform,Vector2.zero,10,598,212,32);
            debugIou.alignment=TextAnchor.MiddleCenter;
            for(int i=0;i<3;i++)
            {
                float y=414-198*i;
                Place(previewLabels[i].rectTransform,Vector2.zero,8,y+157,87,29);
                Place(metrics[i].rectTransform,Vector2.zero,95,y+157,129,29);
                Place(previewFrames[i],Vector2.zero,39,y,154,154);
            }
        }

        private RectTransform StarBadge(Transform parent)
        {
            var t = Rect("Star emblem",parent);
            Place(t,new Vector2(0,.5f),13,-22,44,44);
            DrawOutline(t,new Vector2[]{new(0,19),new(19,0),new(0,-19),new(-19,0),new(0,19)},BrassStroke,1);
            DrawOutline(t,new Vector2[]{new(0,12),new(3,3),new(11,0),new(3,-3),new(0,-12),new(-3,-3),
                new(-11,0),new(-3,3),new(0,12)},Brass,1.7f);
            return t;
        }

        private void BuildObservation()
        {
            sightBadge=StarBadge(brand);
            eyePanel=Panel("Observation controls",root,Ink,BrassStroke);
            instrumentPanel=Panel("Mechanisms",root,Ink,Stroke);
            Text Caption(RectTransform parent,string value,float y,int size,Color color)
            {
                var t=Label("Readout",parent,value,size,color,TextAnchor.MiddleCenter,12,true);
                Place(t.rectTransform,Vector2.zero,8,y,216,34);
                return t;
            }
            eyeLabel=Caption(eyePanel,Copy("观察位置","Viewpoint"),366,22,Brass);
            Caption(instrumentPanel,Copy("机关刻度","Mechanisms"),366,22,Brass);
            foreach(var panel in new[]{eyePanel,instrumentPanel})
                Place(Block("Divider",panel,BrassStroke).rectTransform,Vector2.zero,19,354,194,1);

            // The marker interpolates with the physical eye and never previews the solution.
            for (int i=-2; i<=2; i++)
            {
                Place(Block("Meridian",eyePanel,Stroke).rectTransform,Vector2.zero,115.5f+i*30,207,1,120);
                Place(Block("Parallel",eyePanel,Stroke).rectTransform,Vector2.zero,56,266.5f+i*30,120,1);
                for(int j=-2;j<=2;j++)
                    Place(Block("Stop",eyePanel,Muted,true).rectTransform,Vector2.zero,113+i*30,264+j*30,6,6);
            }
            pupilImage=Block("Observer",eyePanel,Brass);
            pupil=pupilImage.rectTransform;
            Place(pupil,Vector2.zero,116,267,16,16);
            pupil.pivot=Vector2.one*.5f;
            pupil.localRotation=Quaternion.Euler(0,0,45);

            string[] names={"Left","Right","Up","Down"};
            string[] labels={Copy("鲸身 · 深度","Whale depth"),Copy("尾鳍 · 角度","Tail angle"),
                Copy("潮浪 · 角度","Tide angle"),Copy("引航灯 · 横轨","Lamp rail")};
            for(int i=0;i<4;i++)
            {
                int n=i;
                var dir=directions[i];
                var key=Panel("Look "+names[i],eyePanel,Tile,Stroke,out var edge,out var face);
                Place(key,Vector2.zero,88+dir.x*65,65+dir.y*53,56,47);
                edge.raycastTarget=true;
                var button=arrows[i]=key.gameObject.AddComponent<Button>();
                button.targetGraphic=face;
                button.navigation=new Navigation{mode=Navigation.Mode.None};
                button.onClick.AddListener(()=>moveView(directions[n]));
                Vector2 d=dir;
                Vector2 side=new Vector2(d.y,-d.x)*9;
                DrawOutline(key,new[]{side-d*4,d*6,-side-d*4},Cream,3);
                chevrons[i]=new[]{key.GetChild(1).GetComponent<Image>(),key.GetChild(2).GetComponent<Image>()};
                float y=294-i*83;
                var name=Label("Mechanism",instrumentPanel,labels[i],17,PieceColors[i],TextAnchor.MiddleLeft,12,true);
                Place(name.rectTransform,Vector2.zero,17,y,136,31);
                readouts[i]=Label("Value",instrumentPanel,"",18,Cream,TextAnchor.MiddleRight,11,true);
                Place(readouts[i].rectTransform,Vector2.zero,150,y,65,31);
                Place(Block("Axis",instrumentPanel,Stroke).rectTransform,Vector2.zero,23,y-19,186,2);
                int stops=i==1 ? 12 : 8;
                for(int j=0;j<=stops;j++)
                    Place(Block("Tick",instrumentPanel,Muted).rectTransform,Vector2.zero,22+186f*j/stops,y-22,2,9);
                var pin=pointers[i]=Block("Index",instrumentPanel,PieceColors[i]).rectTransform;
                Place(pin,Vector2.zero,23,y-18,11,11);
                pin.pivot=Vector2.one*.5f;
                pin.localRotation=Quaternion.Euler(0,0,45);
            }
            Caption(eyePanel,Copy("视角","View"),71,15,Muted);
        }

        private void LayoutObservation(float width,bool badge)
        {
            if(!endBadge) endBadge=StarBadge(finishPanel);
            sightBadge.gameObject.SetActive(whale && badge);
            endBadge.gameObject.SetActive(whale && width>=500);
            float room=(width-760)*.5f;
            float scale=Mathf.Clamp((room-22)/232,.64f,1.1f);
            float edge=Mathf.Max(6,(room-232*scale)*.5f);
            eyePanel.localScale=instrumentPanel.localScale=Vector3.one*scale;
            Place(eyePanel,new Vector2(0,.5f),edge,-206*scale,232,412);
            Place(instrumentPanel,new Vector2(1,.5f),-edge-232*scale,-206*scale,232,412);
            instrumentPanel.gameObject.SetActive(whale && !unlocking && !complete && !debug && width>=1120);
        }

        public void ShowEye(Vector2 pos,int moves)
        {
            eyePosition=pos;
            lampMoves=moves;
            pupil.anchoredPosition=new Vector2(116,267)+pos*30;
            bool aligned=Vector2.Distance(pos,new Vector2(-2,-2))<.001f;
            pupilImage.color=aligned ? PieceColors[1] : Brass;
            eyeLabel.text=aligned ? Copy("星标已对齐","Stars aligned") : Copy("观察位置","Viewpoint");
            for(int i=0;i<4;i++)
            {
                bool enabled=Vector2.Dot(directions[i],pos)<1.999f;
                arrows[i].interactable=enabled;
                arrows[i].GetComponent<Image>().color=enabled ? Stroke : Navy;
                foreach(var mark in chevrons[i]) mark.color=enabled?Cream:Stroke;
            }
        }

        public void ShowInstruments()
        {
            for(int i=0;i<4;i++)
            {
                var p=activePieces[i];
                int step=Mathf.RoundToInt(p.DisplayStep);
                readouts[i].text=p.Slides ? (step+1)+" / 9" : p.IsLamp ? (step-4).ToString("+0;-0;0")
                    : Mathf.RoundToInt(p.Angle).ToString("+0;-0;0")+"°";
                pointers[i].anchoredPosition=new Vector2(23+186*p.DisplayStep/p.LastStep,276-83*i);
                pointers[i].localScale=Vector3.one*(selected==i ? 1.32f : 1);
            }
        }

        private string ObservationHint()
        {
            if (Vector2.Distance(eyePosition,new Vector2(-2,-2))>.01f)
                return lampMoves>=4 ? Copy("灯能移鲸影，怎样才能移动星影？","The lamp moves the whale. What moves the stars?")
                    : Copy("用方向键移动视角，让三颗星套进金线","Move with the arrow keys to align the three stars.");
            if (selected==3) return Copy("左右移灯，观察尾根与鲸身的距离","Shift the lamp to join the tail and body.");
            if (selected==2) return Copy("转动潮浪，对齐浪尖和水滴","Turn the tide to match the crests and spray.");
            if (selected==1) return Copy("转动尾鳍，对齐两片尾尖","Turn the tail to align both tips.");
            return Copy("推拉鲸身，让眼孔贴合金圈","Slide the whale until its eye meets the ring.");
        }
    }
}
