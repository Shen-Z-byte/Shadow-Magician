// Transition from the live projection to the restored paper cutout.
// All scenery is confined to the display material and never enters the score.
half3 BeaconFinale(float2 uv, half3 paper, half3 shadow, float p)
{
    float t = _Time.y;
    float wake = smoothstep(0,.15,p);
    float dusk = smoothstep(.10,.38,p);
    float2 d = uv - float2(.5,.72266);
    float x = abs(d.x);
    float y = uv.y;
    float light = exp(-dot(d,d)*78);
    float travel = smoothstep(.375,.84,p);
    float ripple = .003*sin(uv.x*29+t*2.1)+.002*sin(uv.x*49-t);
    float surface = .295+ripple;
    float depth = max(0,surface-y);
    float chop = .6*sin(y*375+sin(uv.x*22+t)*2+t*2.1)+.4*cos(y*192+uv.x*38-t*2.6);

    half3 sky = lerp(half3(.51,.244,.128),half3(.013,.045,.122),smoothstep(.29,.73,y));
    sky *= .75+.42*paper.g;
    float2 grid = uv*float2(16,14);
    float seed = PaperGrain(floor(grid));
    float sparkle = MedallionStar((frac(grid)-.5)*.063,.0054);
    sky += half3(1,.78,.48)*sparkle*step(.69,seed)*smoothstep(.4,.7,y)*(.67+.33*sin(t*2+seed*41));
    float hills = .39+.039*sin(uv.x*20+1)+.021*cos(uv.x*53)+.006*sin(uv.x*152);
    float cliffs = .31+.026*cos(uv.x*19)+.013*sin(uv.x*64)+.05*x;
    sky = lerp(sky,half3(.111,.127,.199),1-smoothstep(hills-.004,hills+.004,y));
    sky = lerp(sky,half3(.029,.064,.112),1-smoothstep(cliffs-.003,cliffs+.003,y));
    half3 sea = lerp(half3(.045,.17,.26),half3(.006,.025,.07),saturate(depth*3.7))*(.84+.31*chop);
    sea += half3(.11,.22,.26)*smoothstep(.59,.95,chop);
    sea += half3(.88,.41,.1)*exp(-depth*240);
    float path = exp(-abs(d.x+chop*(.015+depth*.18))*19);
    sea += half3(1.8,.92,.24)*path*(.12+.88*smoothstep(-.25,.74,chop))*smoothstep(.33,.72,p);
    half3 scene = lerp(sky,sea,1-smoothstep(surface-.002,surface+.002,y));

    // Reuse the actual sail target, excluding the moon. The reef occludes the bow.
    float2 centre = float2(-.115+.38*travel,.262+.004*sin(t*2.8));
    float2 boatUV = float2(.5,.14)+RotatePoint(uv-centre,.026*sin(t*2.2))/.32;
    float boat = SAMPLE_TEXTURE2D(_Boat,sampler_LinearClamp,boatUV).r*(1-MoonRegion(boatUV));
    float rim = SAMPLE_TEXTURE2D(_Boat,sampler_LinearClamp,boatUV+float2(-.013,-.012)).r*(1-MoonRegion(boatUV+float2(-.013,-.012)));
    scene += half3(1.6,.87,.25)*saturate(rim-boat);
    scene = lerp(scene,half3(.008,.018,.049),boat);
    scene += half3(.9,.58,.25)*exp(-abs(y-centre.y)*260)*saturate(1-abs(uv.x-centre.x)*6);

    float target = TargetSample(uv);
    float live = SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv).r;
    float shape = smoothstep(.2,.8,lerp(live,target,wake));
    half3 color = lerp(paper,scene,dusk);
    float lantern = step(x,.060)*step(abs(d.y),.05);
    float window = step(x,.072)*step(.44,y)*step(y,.58);
    float door = step(x,.041)*step(.267,y)*step(y,.373);
    color = lerp(color,half3(1.9,1.05,.24),wake*saturate(lantern+window+door));
    color = lerp(color,lerp(shadow,half3(.006,.016,.045),dusk),shape);

    float wing = step(.125,x)*step(abs(d.y),.027+.165*x)*shape;
    float flare = smoothstep(.15,.375,p);
    float sweep = 1-smoothstep(.072+.37*flare,.12+.37*flare,x);
    float shaft = abs(d.y+.006*sin(t*.9)*d.x)/max(x,.09);
    half3 gold = lerp(half3(1.7,.96,.23),half3(.64,.255,.058),smoothstep(.12,.42,x));
    gold += half3(.82,.55,.2)*exp(-shaft*13);
    color = lerp(color,gold,wing*sweep);
    color += half3(.55,.27,.06)*exp(-shaft*5)*flare*saturate(x*6);
    color += half3(1.2,.56,.095)*wake*(light*.56+exp(-length(d)*23));
    color += half3(1.7,1.18,.59)*MedallionStar(d,.084)*wake;
    float edge = TargetDilation(uv,abs(_TargetMask_TexelSize.xy)*1.18,target);
    color += half3(.81,.43,.11)*saturate(edge-target)*dusk*(.25+light);
    if (p < .15) color = DrawTargetOutline(uv,color,1-wake);
    return color;
}
