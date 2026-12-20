// Both mask passes agree on R = occupied. Auxiliary channels identify the
// moving silhouettes so the finale can start on exactly the solved pixels.
float3 WhaleInk(float2 p)
{
    return SAMPLE_TEXTURE2D(_Whale,sampler_LinearClamp,p).rgb;
}

half3 IntoTheDeep(float2 uv, half3 color, float p)
{
    float t=smoothstep(0,1,p);
    float2 tail=float2(.27,.47)+RotatePoint(uv-float2(.67-.58*t,.055+.061*sin(p*3.14159)),1.34-.65*t)/.56;
    float3 ink=WhaleInk(tail);
    float fin=step(.25,ink.g)*step(ink.g,.75);
    float halo=WhaleInk(tail+float2(.009,.01)).g;
    color+=half3(.55,1.02,1.48)*step(.27,halo)*step(halo,.72)*(1-fin)*sin(p*3.14159);
    color=lerp(color,half3(.003,.009,.03),fin*sin(3.14159*p));
    color*=1-.64*t;
    float2 lamp=float2(.5,.72266);
    float2 star=lerp(lamp,float2(.297,.789),t);
    color+=half3(1.65,1.02,.48)*(MedallionStar(uv-star,.046)+
        MedallionStar(uv-lerp(lamp,float2(.188,.715),t),.025)+
        MedallionStar(uv-lerp(lamp,float2(.426,.813),t),.019))*t;
    return color;
}

half3 SightGlass(float2 uv,half3 paper,half3 shadow)
{
    float3 m=SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv).rgb;
    float rear=step(.26,m.g);
    float head=step(.77,m.g);
    float sel=_Part<.5 ? head : _Part<1.5 ? rear-head : _Part<2.5 ? (1-rear)*(1-step(.2,m.b)) : rear;
    float r=length(uv-.5);
    float circle=Stroke(r-.37,.0006,.001)+Stroke(r-.402,.0006,.001);
    paper*=1-.13*circle;
    half3 color=lerp(paper,lerp(shadow,half3(.016,.087,.131),sel),smoothstep(.2,.8,m.r));
    float star=SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv-_Trail.xy).b;
    color+=half3(1.1,.58,.105)*star*saturate(length(_Trail.xy)*35);
    return DrawTargetOutline(uv,color,1);
}

float2 SwimUV(float2 uv,float p,float time)
{
    float dive=smoothstep(.16,.34,p);
    float arc=smoothstep(.29,.77,p);
    float lift=4*arc*(1-arc);
    float settle=smoothstep(.66,.92,p);
    float2 pivot=float2(.48,.54);
    float2 delta=float2(-.096*dive+.137*arc,-.085*dive+.188*lift+.051*arc);
    delta.y+=settle*.009*sin(time*1.78);
    float pitch=.22*lift-.21*smoothstep(.5,.72,p)+.13*settle;
    float2 q=RotatePoint(uv-pivot-delta,-pitch)/(1-.235*dive);
    // Bend about the spine, with a travelling pulse lagging toward the flukes.
    float tail=1-smoothstep(-.26,.015,q.x);
    float beat=sin(p*14+q.x*6)*(.13+.87*lift)+.14*settle*sin(time*2.1);
    q.y-=tail*dive*(beat*.061+.033*(1-arc));
    float fin=(1-smoothstep(-.11,-.018,q.y))*smoothstep(-.21,-.08,q.x)*(1-smoothstep(.02,.12,q.x));
    q.x+=fin*.036*lift;
    return q+pivot;
}

float WhaleShape(float2 p)
{
    float3 m=WhaleInk(p);
    return smoothstep(.18,.72,m.r)*smoothstep(.12,.42,m.g);
}

half3 StarWhale(float2 uv,half3 paper,half3 shadow,float p)
{
    float time=_Time.y;
    float night=smoothstep(.09,.33,p);
    float leap=smoothstep(.29,.77,p);
    float settled=smoothstep(.68,.98,p);
    float2 q=SwimUV(uv,p,time);
    float whale=WhaleShape(q);
    float2 e=float2(.0046,0);
    float rim=saturate(max(max(WhaleShape(q+e),WhaleShape(q-e)),
        max(WhaleShape(q+e.yx),WhaleShape(q-e.yx)))-whale);
    float y=uv.y;
    float2 grid=uv*float2(19,16);
    float seed=PaperGrain(floor(grid));
    float2 local=frac(grid)-.26-.4*float2(seed,frac(seed*53));
    float stars=MedallionStar(local*.059,.0037)*step(.49,seed)
        *smoothstep(.40,.72,y)*(.6+.4*sin(time*1.7+seed*47));

    // A band of polar light behind the whale and a warm horizon at the port.
    half3 sky=lerp(half3(.83,.35,.131),half3(.021,.151,.22),smoothstep(.25,.51,y));
    sky=lerp(sky,half3(.006,.014,.067),smoothstep(.48,.94,y));
    float curtain=.64+.091*sin(uv.x*6+time*.32)+.063*cos(uv.x*12-time*.29);
    float silk=.69+.21*sin(uv.x*79+y*4+time)+.1*sin(uv.x*165+y*14);
    sky+=half3(.021,.262,.204)*exp(-abs(y-curtain)*9)*silk;
    sky+=half3(1.2,.96,.52)*stars;
    float hill=.294+.034*cos(uv.x*16)+.014*sin(uv.x*42)+.008*cos(uv.x*94);
    sky=lerp(sky,half3(.028,.049,.122),.84*(1-smoothstep(hill-.002,hill+.002,y)));
    float horizon=.255+.004*sin(uv.x*22+time*2);
    float depth=max(0,horizon-y);
    float chop=.55*sin(y*316+time*2.5+sin(uv.x*17+time)*3)+.45*cos(y*443-uv.x*37+time*3.2);
    float2 reflection=float2(uv.x+chop*(.012+depth*.21),horizon+depth*2.9+.013*chop);
    float echo=WhaleShape(SwimUV(reflection,p,time));
    half3 sea=lerp(half3(.039,.176,.261),half3(.006,.02,.068),saturate(depth*4.2));
    sea*=.9+.32*chop-.51*echo;
    sea+=half3(.88,.434,.129)*exp(-depth*171);
    sea+=half3(.17,.53,.57)*smoothstep(.63,1,chop);
    sea+=half3(1.42,.71,.18)*exp(-abs(reflection.x-.85)*22)*smoothstep(-.26,.7,chop);
    half3 scene=lerp(sky,sea,1-smoothstep(horizon-.002,horizon+.002,y));
    scene*=.86+.24*paper.g;

    // The three silhouettes from the voyage return in the distance.
    float2 towerUV=(uv-float2(.85,.308))/.245+float2(.5,.4);
    float tower=SAMPLE_TEXTURE2D(_Beacon,sampler_LinearClamp,towerUV).r;
    float fan=step(.125,abs(towerUV.x-.5))*step(abs(towerUV.y-.723),.09);
    scene=lerp(scene,half3(.007,.016,.049),tower*(1-fan)*settled);
    float2 beacon=uv-float2(.85,.387);
    float lineY=beacon.y+beacon.x*(.17*sin(time*.93));
    scene+=half3(1.7,.96,.28)*settled*(exp(-length(beacon)*54)+.4*exp(-abs(lineY)*100-abs(beacon.x)*8));
    float2 boatUV=(uv-float2(.09+.107*settled,.257+.003*sin(time*2.4)))/.18+float2(.5,.14);
    float vessel=SAMPLE_TEXTURE2D(_Boat,sampler_LinearClamp,boatUV).r*(1-MoonRegion(boatUV));
    scene=lerp(scene,half3(.008,.024,.056),vessel*settled);
    float bird=ReturningBird(uv,float2(.01+.21*settled,.64+.11*settled+.055*sin(settled*3.14)),
        .147,.83,time*7);
    scene=lerp(scene,half3(1.15,.72,.28),bird*settled);

    // Waves keep their original cut edges and roll beneath the leaping silhouette.
    float2 tideUV=uv+night*float2(.014*sin(time*1.85),.012*sin(uv.x*16+time*2.3)+.049);
    float3 tide=WhaleInk(tideUV);
    float foam=saturate(tide.r-step(.1,tide.g+tide.b));
    float band=.54+.33*sin(tideUV.x*18+tideUV.y*24+time);
    scene=lerp(scene,half3(.021,.195,.261)+half3(.16,.44,.41)*smoothstep(.13,.23,y),foam*(.53+.29*band));
    float3 crest=WhaleInk(tideUV+float2(0,.0065));
    scene+=half3(.27,.58,.61)*foam*(1-crest.r);
    float spray=0;
    [unroll] for(int i=0;i<12;i++)
    {
        float h=frac(i*.381966);
        float life=saturate((p-.275-h*.09)/.39);
        float2 drop=float2(.38+.37*(h-.5)*(1+life),.219+4*life*(1-life)*(.125+.17*frac(i*.71)));
        spray+=(1-smoothstep(.002,.006,length((uv-drop)*float2(1,.68))))*sin(3.14159*life);
    }
    scene+=half3(.46,1.0,1.17)*spray;
    half3 color=lerp(paper,scene,night);
    color=lerp(color,shadow,foam*(1-night));
    color=lerp(color,lerp(shadow,half3(.004,.014,.044)+half3(.013,.048,.061)*smoothstep(.38,.64,q.y),night),whale);
    float sweep=exp(-abs(q.x-lerp(.03,.99,smoothstep(.107,.35,p)))*25);
    color+=rim*half3(1.62,.91,.23)*(.42*night+1.6*sweep);
    float2 eye=q-float2(.6504,.629);
    color+=half3(1.43,.72,.128)*smoothstep(.07,.135,p)*exp(-length(eye)*59);
    float3 stamp=WhaleInk(uv);
    float star=stamp.b;
    float on=smoothstep(0,.054,p-.036*step(.235,uv.x)-.037*step(.37,uv.x));
    color=lerp(color,lerp(shadow,half3(2,1.25,.36),on),star*(1-smoothstep(.21,.32,p)));
    // The star in the whale's eye sends three sparks into the key at the top.
    float2 keyUV=(uv-float2(.54,.853))/.366+float2(.45,.5);
    float key=SAMPLE_TEXTURE2D(_Key,sampler_LinearClamp,keyUV).r;
    float gleam=smoothstep(.82,.98,p);
    float keyRim=SAMPLE_TEXTURE2D(_Key,sampler_LinearClamp,keyUV+float2(0,-.012)).r;
    color+=half3(.96,.54,.102)*(key+.25*keyRim)*gleam;
    [unroll] for(int j=0;j<3;j++)
    {
        float2 start=j==0?float2(.188,.715):j==1?float2(.297,.789):float2(.426,.813);
        float2 sparkPos=lerp(start,float2(.461+.089*j,.862),smoothstep(.18,.93,p));
        sparkPos.y+=sin(leap*3.14159)*.113;
        float2 d=uv-sparkPos;
        color+=half3(1.82,1.28,.55)*smoothstep(.04,.21,p)*(MedallionStar(d,.032)+.42*exp(-length(d)*49));
    }
    if(p<.165) color=lerp(SightGlass(uv,paper,shadow),color,smoothstep(0,.06,p));
    if(p<.17) color=DrawTargetOutline(uv,color,1-smoothstep(.025,.17,p));
    return color;
}
