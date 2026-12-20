using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShadowRepairer.Editor
{
    public static partial class WorkshopBuilder
    {
        private static ShadowPuzzle.Level CreateStarWhale(ShadowPuzzle puzzle, Material metal, Material brass, Material signal)
        {
            var root=Group("05  Star Whale", null, Vector3.zero);
            var rig=puzzle.whale=root.gameObject.AddComponent<StarWhaleRig>();
            var sampler=puzzle.sampler;
            int layer=LayerMask.NameToLayer("ObserverMask");
            var eye=rig.eye=sampler.observer=Group("Sight camera",root,Vector3.zero).gameObject.AddComponent<Camera>();
            eye.CopyFrom(sampler.maskCamera);
            eye.depth=-5;
            eye.cullingMask=1<<layer;
            eye.backgroundColor=Color.black;
            eye.GetUniversalAdditionalCameraData().renderShadows=false;
            eye.farClipPlane=6;
            eye.aspect=1;
            string path=MaskPath+"RT_Observer.renderTexture";
            var rt=AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (!rt)
            {
                rt=new RenderTexture(sampler.shadowMask) { name="RT_Observer" };
                AssetDatabase.CreateAsset(rt,path);
            }
            eye.targetTexture=rt;
            rig.align=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Stars.wav");
            Material LayerMaterial(string name,Vector4 channels)
            {
                var mat=MakeMaterial("Whale "+name,"ShadowRepairer/ObserverMask");
                mat.SetVector("_Channel",channels);
                return mat;
            }
            var paper=LayerMaterial("paper",Vector4.zero);
            paper.SetFloat("_Paper",1);
            paper.SetTexture("_LampMask",sampler.shadowMask);
            Geometry("Projected shadow",root,PrimitiveType.Quad,new Vector3(0,2.5f,5),
                new Vector3(4,4,1),paper).gameObject.layer=layer;

            var body=Piece(root,"1  Whale",StarWhaleGeometry.Point(new Vector2(138,111),-.88f),Vector3.forward,8);
            var tail=Piece(root,"2  Flukes",StarWhaleGeometry.Point(new Vector2(70,135),.6f),Vector3.forward,11);
            var wave=Piece(root,"3  Tide",StarWhaleGeometry.Point(new Vector2(127,188),3.4f),Vector3.forward,0);
            var lamp=Piece(root,"4  Guide lamp",new Vector3(0,2.5f,-5),Vector3.forward,8);
            var stars=Group("Polaris",root,StarWhaleGeometry.Point(new Vector2(76,54),3.4f));
            body.motion=RotatablePiece.Motion.Slide;body.railStart=-1.2f;body.railPitch=.16f;
            tail.motion=RotatablePiece.Motion.LimitedSpin;tail.limit=12;tail.degrees=10;
            wave.motion=RotatablePiece.Motion.LimitedSpin;wave.limit=8;
            lamp.motion=RotatablePiece.Motion.Lamp;lamp.railStart=-.125f;lamp.railPitch=.03125f;
            lamp.surfaces=System.Array.Empty<Renderer>();
            MeshCollider Cutout(string id,Transform parent,int drawLayer,Vector4 channels,RotatablePiece piece)
            {
                var go=Group(id,parent,Vector3.zero).gameObject;
                go.layer=drawLayer;
                var mesh=StarWhaleGeometry.Create(id,parent.position);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var surface=go.AddComponent<MeshRenderer>();
                surface.sharedMaterial=LayerMaterial(id,channels);
                surface.shadowCastingMode=ShadowCastingMode.Off;
                surface.receiveShadows=false;
                if (!piece) return null;
                piece.surfaces=new Renderer[]{surface};
                var collider=go.AddComponent<MeshCollider>();
                collider.sharedMesh=mesh;
                return collider;
            }
            int caster=LayerMask.NameToLayer("MaskCaster");
            rig.body=Cutout("body",body.transform,caster,new Vector4(1,1,0,1),body);
            rig.flukes=Cutout("flukes",tail.transform,caster,new Vector4(1,.54f,0,1),tail);
            rig.wave=Cutout("tide",wave.transform,layer,new Vector4(1,0,0,1),wave);
            Cutout("polaris",stars,layer,new Vector4(1,0,1,1),null);
            MakeObservationFrame(root,metal,brass,signal);

            var pieces=new[]{body,tail,wave,lamp};
            rig.SetView(new Vector2Int(-2,-2));
            var camera=sampler.maskCamera;
            Vector3 rest=camera.transform.position;
            StarWhaleRig.Frustum(camera,new Vector3(-.0625f,2.5f,-5),5,2,2);
            var target=BakeTarget(sampler,"StarWhale",pieces,2,6,4,2);
            camera.transform.position=rest;
            camera.ResetProjectionMatrix();
            rig.SetView(Vector2Int.zero);
            return new ShadowPuzzle.Level { root=root.gameObject,pieces=pieces,target=target,threshold=.96f };
        }

        private static void MakeObservationFrame(Transform root,Material metal,Material brass,Material signal)
        {
            var frame=Group("Brass observation window",root,new Vector3(0,2.5f,4));
            var wood=Surface("Rosewood","#75442D",.09f,.42f);
            void Bar(float x,float y,float z,float w,float h,float d,Material mat)
                => Geometry("Inlay",frame,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),mat);
            foreach(float s in new[]{-1f,1f})
            {
                void Border(float radius,float width,float z,float depth,Material mat)
                {
                    Bar(radius*s,0,z,width,2*radius+width,depth,mat);
                    Bar(0,radius*s,z,2*radius-width,width,depth,mat);
                }
                Border(1.61f,.24f,.10f,.15f,wood);
                Border(1.523f,.048f,0,.038f,brass);
                Border(1.616f,.14f,-.014f,.074f,metal);
                Border(1.695f,.03f,-.049f,.035f,brass);
                Border(1.572f,.012f,-.06f,.012f,brass);
                foreach(float t in new[]{-1f,1f})
                {
                    var mount=Geometry("Corner",frame,PrimitiveType.Cube,new Vector3(s*1.621f,t*1.621f,-.083f),
                        new Vector3(.145f,.145f,.044f),brass);
                    mount.transform.localRotation=Quaternion.Euler(0,0,45);
                    Geometry("Stud",frame,PrimitiveType.Sphere,new Vector3(s*1.621f,t*1.621f,-.112f),
                        new Vector3(.08f,.08f,.05f),metal);
                    Geometry("Star bolt",frame,PrimitiveType.Sphere,new Vector3(s*1.621f,t*1.621f,-.14f),
                        new Vector3(.029f,.029f,.02f),signal);
                }
                for(int j=-12;j<=12;j++)
                {
                    float w=j%4==0 ? .065f : .024f;
                    Bar(s*1.625f,j*.119f,-.055f,w,.008f,.009f,brass);
                    Bar(j*.119f,s*1.625f,-.055f,.008f,w,.009f,brass);
                }
            }
        }
    }
}
