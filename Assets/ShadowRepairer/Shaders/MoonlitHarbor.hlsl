// The same swallow texture travels from the second seal into the harbor scene.
float ReturningBird(float2 uv, float2 pivot, float scale, float bank, float phase)
{
    float2 q = RotatePoint(uv - pivot, bank) / scale;
    float span = smoothstep(.045, .18, abs(q.x)) * smoothstep(-.16, -.02, q.y);
    q.y -= .36 * sin(phase) * span * abs(q.x);
    q.x *= 1.0 + .24 * abs(cos(phase)) * span;
    return smoothstep(.2, .8, SAMPLE_TEXTURE2D(_Swallow, sampler_LinearClamp, q + float2(.50,.465)).r);
}

half3 LeaveWorkshop(float2 uv, half3 paper, float p)
{
    float t = smoothstep(0, 1, p);
    float2 pos = float2(.5, .52) + float2(.45*t*t,.55*t);
    half3 scene = lerp(FlightMedallion(uv,paper,1), paper, smoothstep(.26,.95,p));
    float bird = ReturningBird(uv, pos, .37-.24*t, 1.1*t, p*17);
    scene = lerp(scene,half3(.45,.16,.017),bird);
    float ripple = uv.y + .008*sin(uv.x*22 + p*8);
    return lerp(scene, half3(.03,.095,.17), (1-smoothstep(.11*t,.14*t+.003,ripple))*t);
}

// The moon and the vessel occupy disjoint regions in the baked target.
float MoonRegion(float2 q)
{
    return step(q.x,.337) * step(.65,q.y);
}

float Boat(float2 q, float wind)
{
    float aboveDeck = smoothstep(.275,.32,q.y);
    float seam = .431 + .167*q.y;
    // Billow the cloth while keeping the mast and lower edge stationary.
    q.x -= wind * aboveDeck * smoothstep(.02,.17,abs(q.x-seam)) * sin((q.y-.30)*5.15);
    return TargetSample(q) * (1-MoonRegion(q));
}

half3 Harbor(float2 uv, half3 paper, half3 shadow, float p)
{
    float seconds = p*3.6;
    float wake = smoothstep(.01,.14,p);
    float landscape = smoothstep(.12,.41,p);
    float travel = smoothstep(.38,.88,p);
    float time = _Time.y;
    float2 moon = float2(.253,.773);
    float2 delta = uv-moon;
    float dist = length(delta);
    float glow = exp(-dist*dist*17);
    float moonShape = TargetSample(uv)*MoonRegion(uv);

    // Warm rice paper with layers of mist and receding indigo hills.
    float2 q = uv;
    float sky = smoothstep(.32,1,q.y);
    half3 dusk = lerp(half3(1.12,.67,.265), half3(.58,.202,.054), sky);
    dusk += half3(.55,.38,.14)*glow;
    dusk *= .76 + .42 * paper.g;
    float ridge = .37 + .037*sin(q.x*17) + .028*sin(q.x*28+1) + .011*sin(q.x*62);
    float ridge2 = .30 + .045*cos(q.x*15) + .018*sin(q.x*34-1) + .007*cos(q.x*81);
    dusk = lerp(dusk, half3(.34,.219,.16), .49*(1-smoothstep(ridge-.005,ridge+.005,q.y)));
    dusk = lerp(dusk, half3(.09,.104,.165), .75*(1-smoothstep(ridge2-.003,ridge2+.003,q.y)));
    float2 grid = uv*float2(13,10);
    float seed = PaperGrain(floor(grid));
    float star = MedallionStar((frac(grid)-.5)*.08,.006);
    dusk += half3(1.4,.92,.38)*star*step(.73,seed)*smoothstep(.53,.82,uv.y)*(.68+.32*sin(time*2+seed*83));

    half3 color = lerp(paper,dusk,landscape);
    float seam = .431+.167*uv.y;
    float ray = exp(-abs(uv.x-seam)*82)*smoothstep(.11,.26,uv.y)*(1-smoothstep(.57,.71,uv.y));
    color += half3(1.65,.88,.26)*ray*wake*(1-travel);
    color += half3(.35,.18,.05)*glow*wake;

    float bob = (.008*sin(time*2.8)+.004*cos(time*4.2))*landscape;
    float size = 1-.22*landscape;
    float2 centre = float2(.50-.064*landscape+.131*travel+.205*smoothstep(0,1,_Depart), .14+.066*landscape+bob);
    float pitch = .052*sin(travel*3.14159)+.014*sin(time*2.8)*landscape;
    float2 origin = float2(.5,.14);
    float2 boatUV = origin + RotatePoint(uv-centre,-pitch)/size;
    float wind = landscape*(.010+.008*sin(time*3.5));
    float hull = Boat(boatUV,wind);
    float2 texel = abs(_TargetMask_TexelSize.xy)*1.4;
    float edge = max(max(Boat(boatUV+float2(texel.x,0),wind),Boat(boatUV-float2(texel.x,0),wind)),
                     max(Boat(boatUV+float2(0,texel.y),wind),Boat(boatUV-float2(0,texel.y),wind)));
    float moonEdge = TargetDilation(uv,texel,moonShape)*MoonRegion(uv);
    color += half3(1.65,.74,.12)*saturate(max(edge-hull,moonEdge-moonShape))*wake;
    float silhouette = max(moonShape,hull);
    float live = SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv).r;
    color = lerp(color, lerp(shadow,half3(.012,.018,.057),landscape),
                 smoothstep(.20,.8,lerp(live,silhouette,wake)));
    color += half3(1.7,.78,.14)*moonShape*wake*(1-landscape);

    // A broken mirror image below the waterline, sampled from the moving silhouette.
    float wave = .006*sin(uv.x*21+time*2.4)+.003*sin(uv.x*42-time*2.8);
    float surface = .214+wave;
    float depth = max(0,surface-uv.y);
    float wobble = sin(uv.y*220+sin(uv.x*10+time)*2+time*2.3);
    float noise = sin(uv.y*420+time*4+uv.x*33)*.45+wobble*.55;
    float2 mirror = float2(uv.x+noise*(.016+depth*.24), surface+depth*2.35+wave);
    float reflected = Boat(origin+RotatePoint(mirror-centre,-pitch)/size, wind);
    half3 sea = lerp(half3(.082,.17,.244),half3(.009,.028,.073),saturate(depth*5));
    sea *= .85+.23*noise;
    sea *= 1-.58*reflected;
    float path = exp(-abs(mirror.x-.50)*17);
    sea += half3(1.56,.86,.29)*path*(.12+.88*smoothstep(-.28,.64,noise));
    sea += half3(.29,.32,.33)*smoothstep(.72,.99,noise);
    sea += half3(.88,.44,.10)*exp(-depth*230);
    color = lerp(color, sea, landscape*(1-smoothstep(surface-.002,surface+.002,uv.y)));

    float fly = smoothstep(.36,.88,p);
    float2 pos = float2(.09+.695*fly, .62+.195*fly+.128*sin(3.14159*fly));
    float bird = ReturningBird(uv,pos,.17,1.20,seconds*12.0);
    color = lerp(color,shadow,bird*smoothstep(.39,.52,p));
    if (_Depart > 0)
    {
        float2 farLight = uv-float2(.917,.42);
        float pulse = sin(_Depart*3.14159);
        color *= 1-.52*_Depart;
        color += half3(2.0,1.14,.42)*pulse*pulse*(exp(-length(farLight)*43)+MedallionStar(farLight,.042));
    }
    if (p < .15) color = DrawTargetOutline(uv,color,1-smoothstep(0,.15,p));
    return color;
}
