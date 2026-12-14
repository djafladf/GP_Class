using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

// One dynamic mesh per equipped staff. Only visual effects, no gameplay events.
public class Staff1 : ItemEffect
{
    [SerializeField] float RSpeed = 1;
    [SerializeField] Shader lattice;
    [SerializeField] Texture2D dial, flare, glow;
    [SerializeField, Range(0,2)] float brightness = 1;
    [SerializeField] Vector3 releaseSeconds = new Vector3(1.4f, 14f/30, .8f);
    readonly Transform[] cubes = new Transform[4];
    readonly Quaternion[] spin = new Quaternion[4];
    readonly Vector3[] rates = {Vector3.right*50,Vector3.up*75,Vector3.forward*100,Vector3.one*200};
    readonly List<AnimatorClipInfo> info = new List<AnimatorClipInfo>(4);
    readonly List<Vector3> vertices = new List<Vector3>(1024), uv = new List<Vector3>(1024);
    readonly List<Color> colors = new List<Color>(1024);
    readonly List<int> indices = new List<int>(1536);
    static readonly Color Rose = new Color(1,.041f,.23f);
    static readonly Color Light = new Color(1,.45f,.65f);
    static readonly Color Pearl = new Color(1,.89f,.92f);
    static readonly Color Violet = new Color(.58f,.13f,1);
    const float Tau = Mathf.PI*2;
    struct Sample { public Vector3 point; public float time; }
    readonly List<Sample> trail = new List<Sample>(48);
    struct Pulse { public Vector3 center; public float time, size; public int stage; }
    readonly Pulse[] pulses = new Pulse[4];
    int cursor, stage;
    float clock, elapsed, release, energy;
    bool active, fired, synced;
    Animator animator;
    Mesh mesh;
    Material material;
    Transform origin;
    Vector3 right,up,center;
    float unit;

    void Awake()
    {
        for(int j=0;j<4;j++){
            cubes[j]=transform.GetChild(j);
            spin[j]=cubes[j].localRotation;
        }
        if(!lattice) return;
        var go=new GameObject("Rose Lattice",typeof(MeshFilter),typeof(MeshRenderer));
        go.layer=gameObject.layer;
        origin=go.transform;
        origin.SetParent(transform,false);
        origin.localPosition=cubes[3].localPosition;
        mesh=new Mesh { name="Staff light geometry" };
        mesh.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        material=new Material(lattice);
        material.SetTexture("_Dial",dial);
        material.SetTexture("_Glow",glow);
        material.SetTexture("_Flare",flare);
        var mr=go.GetComponent<MeshRenderer>();
        mr.sharedMaterial=material;
        mr.shadowCastingMode=ShadowCastingMode.Off;
        mr.receiveShadows=false;
        mr.lightProbeUsage=LightProbeUsage.Off;
        mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    public override void EffectOn(int i)
    {
        stage=Mathf.Clamp(i,0,2);
        release=Mathf.Max(.05f,releaseSeconds[stage]);
        elapsed=0;
        active=true; fired=synced=false;
        animator=GetComponentInParent<Animator>();
        trail.Clear();
    }
    public override void EffectOff(int i) { active=false; }
    void OnDisable()
    {
        active=false; energy=0;
        trail.Clear();
        System.Array.Clear(pulses,0,pulses.Length);
        if(mesh) mesh.Clear();
    }
    void OnDestroy()
    {
        if(mesh) Destroy(mesh);
        if(material) Destroy(material);
    }

    // Match the active override clip, including transitions and playback speed changes.
    float Progress(float dt)
    {
        elapsed+=dt;
        if(animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController){
            bool next=animator.IsInTransition(0);
            if(next) animator.GetNextAnimatorClipInfo(0,info);
            else animator.GetCurrentAnimatorClipInfo(0,info);
            if(info.Count>0 && info[0].clip){
                var clip=info[0].clip;
                string n=clip.name;
                bool baked=n.EndsWith(stage==0?"01_Charge_Attack_1":stage==1?"02_Attack_2":"03_Attack_1");
                if(baked || n==(stage==0?"Charging":stage==1?"Attack2":"Attack1")){
                    float nt=(next?animator.GetNextAnimatorStateInfo(0):animator.GetCurrentAnimatorStateInfo(0)).normalizedTime;
                    if(!synced && nt>.45f && elapsed<.12f) return 0;
                    synced=true;
                    release=baked ? (stage==0?39f:stage==1?12f:13f)/30 : releaseSeconds[stage];
                    elapsed=Mathf.Max(0,nt*clip.length);
                }
            }
        }
        return Mathf.Clamp01(elapsed/Mathf.Max(.05f,release));
    }
    void LateUpdate() { Tick(Time.deltaTime,Camera.main); }

    void Tick(float dt,Camera cam)
    {
        clock+=dt;
        float p=active&&!fired?Progress(dt):0;
        float charge=active&&!fired?Mathf.SmoothStep(.12f,1,p):0;
        energy=Mathf.MoveTowards(energy,charge,dt*(active&&!fired?9:5));
        float align=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,.93f,p));
        for(int j=0;j<4;j++){
            spin[j]*=Quaternion.Euler(rates[j]*(dt*RSpeed*(1+3.8f*energy)*(stage==1 && active?-1:1)));
            cubes[j].localRotation=Quaternion.Slerp(spin[j],Quaternion.Euler(0,0,45),align);
            if(align>=.999f) spin[j]=cubes[j].localRotation;
        }
        if(!mesh) return;
        center=origin.position;
        unit=transform.TransformVector(Vector3.up).magnitude;
        right=cam?cam.transform.right:transform.right;
        up=cam?cam.transform.up:transform.up;
        if(active&&!fired && release-elapsed<.19f){
            if(trail.Count>0 && (trail[trail.Count-1].point-center).sqrMagnitude>9*unit*unit) trail.Clear();
            if(trail.Count==0 || (trail[trail.Count-1].point-center).sqrMagnitude>.00001f)
                trail.Add(new Sample{point=center,time=clock});
        }
        if(active&&!fired && p>=1){
            fired=true;
            pulses[cursor]=new Pulse{center=center,time=clock,size=stage==2?1.35f:stage==1?.88f:1,stage=stage};
            cursor=(cursor+1)%pulses.Length;
        }
        vertices.Clear();uv.Clear();colors.Clear();indices.Clear();
        Ribbon();
        Core(energy);
        foreach(var pulse in pulses) if(pulse.size>0 && clock-pulse.time<.36f) Burst(pulse);
        mesh.Clear();
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);
        mesh.SetTriangles(indices,0,true);
    }

    void Vertex(Vector3 pt,float u,float v,float mode,Color c,float strength)
    {
        vertices.Add(origin.InverseTransformPoint(pt));
        uv.Add(new Vector3(u,v,mode));
        c.a=strength*brightness;
        colors.Add(c);
    }
    void Face()
    {
        int i=vertices.Count-4;
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        indices.Add(i);indices.Add(i+2);indices.Add(i+3);
    }
    void Sprite(Vector3 pt,float size,float ang,int mode,Color tint,float power,float aspect=1)
    {
        if(power<.002f) return;
        Vector3 x=right*Mathf.Cos(ang)+up*Mathf.Sin(ang),y=up*Mathf.Cos(ang)-right*Mathf.Sin(ang);
        x*=size*.5f*unit;y*=size*.5f*unit*aspect;
        Vertex(pt-x-y,0,0,mode,tint,power);Vertex(pt+x-y,1,0,mode,tint,power);
        Vertex(pt+x+y,1,1,mode,tint,power);Vertex(pt-x+y,0,1,mode,tint,power);
        Face();
    }
    Vector3 Offset(float a,float r) => (right*Mathf.Cos(a)+up*Mathf.Sin(a))*r*unit;
    // Thin emissive accents rotate with the existing open cube frames.
    void Edges(Transform cube, float radius, Color color, float strength)
    {
        for(int axis=0;axis<3;axis++){
            Vector3 u=cube.right, v=cube.up, w=cube.forward;
            Vector3 along=axis==0?u:axis==1?v:w;
            Vector3 off1=axis==0?v:w, off2=axis==0?w:u;
            if(axis==2){ off1=u; off2=v; }
            Vector3 side=(up*Vector3.Dot(right,along)-right*Vector3.Dot(up,along)).normalized*(.0025f*unit);
            for(int j=0;j<4;j++){
                Vector3 mid=center+(off1*((j&1)==0?1:-1)+off2*(j<2?1:-1))*radius;
                Vector3 a=mid-along*radius,b=mid+along*radius;
                Vertex(a-side,0,0,5,color,strength); Vertex(a+side,0,1,5,color,strength);
                Vertex(b+side,1,1,5,color,strength); Vertex(b-side,1,0,5,color,strength);
                Face();
            }
        }
    }
    void Core(float e)
    {
        Edges(cubes[0],.044f*unit,Light,.78f);
        Edges(cubes[1],.033f*unit,Rose,.68f);
        Edges(cubes[2],.022f*unit,Violet,.54f);
        float pulse=.5f+.5f*Mathf.Sin(3*clock);
        Sprite(center,.21f+.16f*e,0,0,Rose,.28f+.1f*pulse+.5f*e);
        Sprite(center,.065f+.04f*e,0,0,Pearl,.62f+.55f*e);
        float radius=.24f+.19f*e;
        Sprite(center,radius*1.38f,clock*.77f,1,Rose,.62f*e);
        Sprite(center,radius,clock*1.21f,3,Light,.74f*e);
        Sprite(center,radius*.75f,-clock*1.45f,3,Violet,.75f*e);
        for(int j=0;j<4;j++){
            float a=j*Tau/4+clock*1.21f+Tau/8;
            Vector3 pt=center+Offset(a,radius*.62f);
            Sprite(pt,.027f,a,6,Pearl,e);
            Sprite(pt,.078f,a,0,Rose,.8f*e);
        }
        for(int j=0;j<26;j++){
            float k=Mathf.Repeat(clock*(.64f+.09f*(j%5))+j*.618034f,1);
            float a=j*2.39996f+k*(j%2==0?1:-1);
            float r=.048f+(.12f+.055f*(j%6))*(1-k*k);
            Vector3 pt=center+Offset(a,r);
            float b=Mathf.Sin(Mathf.PI*k)*(j<4?.15f+e:e);
            Sprite(pt,.009f+.004f*(j%4),a+Tau/8,6,j%3==0?Violet:Light,b);
            Sprite(pt,.052f,a,0,Rose,.38f*b);
        }
    }
    void Ribbon()
    {
        const float life=.124f;
        while(trail.Count>0 && clock-trail[0].time>=life) trail.RemoveAt(0);
        if(trail.Count<2) return;
        Vector3 last=Vector3.zero;
        for(int i=0;i<trail.Count;i++){
            Vector3 d=trail[Mathf.Min(i+1,trail.Count-1)].point-trail[Mathf.Max(i-1,0)].point;
            Vector3 side=(up*Vector3.Dot(right,d)-right*Vector3.Dot(up,d)).normalized;
            if(Vector3.Dot(last,side)<0) side=-side;
            last=side;
            float t=1-(clock-trail[i].time)/life;
            Vector3 w=side*unit*t*(stage==2?.105f:.068f);
            Color c=Color.Lerp(Violet,Rose,t);
            Vertex(trail[i].point-w,0,0,5,c,t*.75f);
            Vertex(trail[i].point+w,0,1,5,c,t*.75f);
            if(i>0){
                int n=vertices.Count-4;
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                indices.Add(n+1);indices.Add(n+3);indices.Add(n+2);
            }
        }
    }
    void Burst(Pulse hit)
    {
        float t=(clock-hit.time)/.36f,fade=(1-t)*(1-t),r=1-fade;
        float f=Mathf.Clamp01(1-3.5f*t);
        Vector3 o=hit.center;
        float s=hit.size;
        Sprite(o,.75f*s,0,0,Rose,1.5f*fade);
        Sprite(o,1.14f*s,.11f,2,Pearl,2*f,.54f);
        Sprite(o,.74f*s,1.68f,2,Light,1.7f*f,.47f);
        Sprite(o,(.12f+.94f*r)*s,0,4,Light,fade*1.45f);
        Sprite(o,(.1f+.78f*r)*s,.78f+t*.42f,3,Rose,fade);
        if(hit.stage==2) Sprite(o,(.1f+1.12f*r)*s,-t*.85f,1,Violet,fade);
        for(int j=0;j<(hit.stage==2?28:16);j++){
            float a=j*2.4f+hit.time,dist=(.24f+.08f*(j%6))*s*r;
            Vector3 pt=o+Offset(a,dist)-up*(t*t*.09f*unit);
            Sprite(pt,(.038f+.02f*(j%4))*s,a,6,j%2==0?Light:Rose,fade*1.6f,.24f);
            Sprite(pt,.081f*s,a,0,Rose,fade);
        }
    }
}
