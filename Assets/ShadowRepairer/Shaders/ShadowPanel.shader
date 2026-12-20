Shader "ShadowRepairer/ShadowPanel"
{
    Properties
    {
        _CurrentMask ("Current Mask", 2D) = "black" {}
        _TargetMask ("Target Mask", 2D) = "black" {}
        [HideInInspector] _Whale ("Whale cutout", 2D) = "black" {}
        [HideInInspector] _Key ("Key cutout", 2D) = "black" {}
        [HideInInspector] _Beacon ("Beacon cutout", 2D) = "black" {}
        [HideInInspector] _Part ("Selected plate", Float) = 0
        [HideInInspector] _Trail ("Star trail", Vector) = (0,0,0,0)
        [HideInInspector] _Boat ("Returning vessel", 2D) = "black" {}
        [HideInInspector] _Swallow ("Returning bird", 2D) = "black" {}
        [HideInInspector] _SlideRim ("Moving edge", Range(0, 1)) = 0
        [HideInInspector] _Depart ("Departure", Range(0, 1)) = 0
        _Unlock ("Unlock Progress", Range(0, 1)) = 0
        _Glow ("Lock Glow", Range(0, 1)) = 0
        [HideInInspector] _Level ("Puzzle Level", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Projection Panel"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

            TEXTURE2D(_Whale);
            TEXTURE2D(_Key);
            TEXTURE2D(_Beacon);
            TEXTURE2D(_Boat);
            TEXTURE2D(_Swallow);
            TEXTURE2D(_CurrentMask);
            TEXTURE2D(_TargetMask);

            CBUFFER_START(UnityPerMaterial)
                float4 _TargetMask_TexelSize;
                float _Unlock;
                float _Glow;
                float _Level;
                float _Depart;
                float _SlideRim;
                float _Part;
                float4 _Trail;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float Stroke(float distance, float width, float pixelWidth)
            {
                return 1.0 - smoothstep(max(0.0, width - pixelWidth * 0.5), width + pixelWidth * 0.5, abs(distance));
            }

            float2 RepeatDistance(float2 uv, float divisions)
            {
                return abs(frac(uv * divisions + 0.5) - 0.5) / divisions;
            }

            float PaperGrain(float2 position)
            {
                float3 hash = frac(float3(position.xyx) * 0.1031);
                hash += dot(hash, hash.yzx + 33.33);
                return frac((hash.x + hash.y) * hash.z);
            }

            half3 DraftingPaper(float2 uv)
            {
                const half3 ink = half3(0.23, 0.105, 0.044);
                float2 pixelWidth = max(fwidth(uv), 0.0001);
                float2 centered = (uv - 0.5) * 2.0;
                float2 edge = min(uv, 1.0 - uv);
                float borderDistance = min(edge.x, edge.y);

                float pool = exp(-dot(centered * float2(0.82, 0.94), centered) * 1.32);
                half3 paper = lerp(half3(0.49, 0.29, 0.125), half3(1.0, 0.83, 0.55), pool * 0.62 + 0.27);
                float grainVisibility = 1.0 - smoothstep(0.002, 0.007, max(pixelWidth.x, pixelWidth.y));
                float grain = PaperGrain(floor(uv * float2(490.0, 660.0))) - 0.5;
                float fibers = PaperGrain(floor(uv * float2(355.0, 175.0)) + 21.0) - 0.5;
                paper *= 1.0 + (grain * 0.053 + fibers * 0.026) * grainVisibility;

                float2 gridDistance = RepeatDistance(uv, 24.0);
                float grid = max(Stroke(gridDistance.x, 0.00065, pixelWidth.x),
                    Stroke(gridDistance.y, 0.00065, pixelWidth.y));
                float gridFade = smoothstep(0.055, 0.135, borderDistance);
                paper = lerp(paper, ink, grid * gridFade * 0.105);

                float2 crossDistance = RepeatDistance(uv - 0.5, 6.0);
                float crossX = Stroke(crossDistance.x, 0.0012, pixelWidth.x)
                    * (1.0 - smoothstep(0.010, 0.013, crossDistance.y));
                float crossY = Stroke(crossDistance.y, 0.0012, pixelWidth.y)
                    * (1.0 - smoothstep(0.010, 0.013, crossDistance.x));
                paper = lerp(paper, ink, max(crossX, crossY) * gridFade * 0.22);

                float frameWidth = max(pixelWidth.x, pixelWidth.y);
                float margin = Stroke(borderDistance - 0.018, 0.0015, frameWidth);
                margin += Stroke(borderDistance - 0.027, 0.00055, frameWidth) * 0.65;
                paper = lerp(paper, ink, saturate(margin) * 0.56);

                float2 tickDistance = RepeatDistance(uv, 48.0);
                float2 majorDistance = RepeatDistance(uv, 12.0);
                float2 major = float2(Stroke(majorDistance.x, 0.0011, pixelWidth.x),
                    Stroke(majorDistance.y, 0.0011, pixelWidth.y));
                float2 tickLength = lerp(float2(0.035, 0.035), float2(0.043, 0.043), major);
                float topTick = Stroke(tickDistance.x, 0.0008, pixelWidth.x)
                    * smoothstep(0.026, 0.028, edge.y) * (1.0 - smoothstep(tickLength.x, tickLength.x + 0.003, edge.y))
                    * smoothstep(0.09, 0.11, edge.x);
                float sideTick = Stroke(tickDistance.y, 0.0008, pixelWidth.y)
                    * smoothstep(0.026, 0.028, edge.x) * (1.0 - smoothstep(tickLength.y, tickLength.y + 0.003, edge.x))
                    * smoothstep(0.09, 0.11, edge.y);
                paper = lerp(paper, ink, max(topTick, sideTick) * 0.56);

                float2 cornerStart = smoothstep(0.043, 0.046, edge);
                float2 cornerEnd = 1.0 - smoothstep(0.078, 0.082, edge);
                float corner = Stroke(edge.x - 0.045, 0.0017, pixelWidth.x) * cornerStart.y * cornerEnd.y;
                corner = max(corner, Stroke(edge.y - 0.045, 0.0017, pixelWidth.y) * cornerStart.x * cornerEnd.x);
                return lerp(paper, ink, corner * 0.72);
            }

            float TargetSample(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_TargetMask, sampler_LinearClamp, uv).r;
            }

            // The restored dial is drawn on the paper only after the key enters the lock.
            half3 RestoredDial(float2 pointOnPaper, half3 paper)
            {
                float radius = length(pointOnPaper);
                float aa = max(fwidth(radius), 0.0005);
                float phase = atan2(pointOnPaper.y, pointOnPaper.x + 1e-6);
                float rays = pow(abs(cos(phase * 8 + _Time.y * 0.35)), 4);
                float major = cos(phase * 4 + _Time.y * 0.175);
                float star = 0.075 + rays * (0.07 + 0.055 * major * major);
                float sun = 1 - smoothstep(star - aa, star + aa, radius);
                float inner = Stroke(radius - 0.052, 0.004, aa);
                float circles = Stroke(radius - 0.223, 0.0015, aa)
                    + Stroke(radius - 0.258, 0.0028, aa) + Stroke(radius - 0.272, 0.0012, aa);
                float tickEnd = 0.24 + 0.008 * cos(phase * 12);
                float ticks = step(tickEnd, radius) * step(radius, 0.258)
                    * (1 - smoothstep(0.08, 0.23, abs(sin(phase * 30))));
                float glow = exp(-radius * radius * 12.0);
                paper += half3(0.35, 0.14, 0.02) * glow;
                half3 engraving = half3(0.36, 0.117, 0.017);
                paper = lerp(paper, engraving, saturate(circles + ticks) * 0.85);
                paper = lerp(paper, half3(0.8, 0.245, 0.02), sun);
                return lerp(paper, half3(3.6, 2.2, 0.6), saturate(inner + step(radius, 0.041)));
            }

            float TargetDilation(float2 uv, float2 offset, float center)
            {
                float expanded = max(TargetSample(uv - float2(offset.x, 0)), TargetSample(uv + float2(offset.x, 0)));
                expanded = max(expanded, TargetSample(uv - float2(0, offset.y)));
                expanded = max(expanded, TargetSample(uv + float2(0, offset.y)));
                float2 diagonal = offset * 0.7071;
                expanded = max(expanded, TargetSample(uv - diagonal));
                expanded = max(expanded, TargetSample(uv + diagonal));
                expanded = max(expanded, TargetSample(uv + float2(-diagonal.x, diagonal.y)));
                expanded = max(expanded, TargetSample(uv + float2(diagonal.x, -diagonal.y)));
                return max(center, expanded);
            }

            half3 DrawTargetOutline(float2 uv, half3 color, float visibility)
            {
                float target = TargetSample(uv);
                float2 targetTexel = abs(_TargetMask_TexelSize.xy);
                float dilation = TargetDilation(uv, targetTexel * 2.3, target);
                float outside = 1.0 - smoothstep(0.22, 0.73, target);
                float outline = smoothstep(0.24, 0.80, dilation) * outside * visibility;
                float lineBase = smoothstep(0.03, 0.34, dilation) * outside * visibility;
                color = lerp(color, half3(0.23, 0.053, 0.008), lineBase * 0.73);
                return lerp(color, half3(1.0, 0.39, 0.035), outline);
            }

            float2 RotatePoint(float2 position, float angle)
            {
                float sine, cosine;
                sincos(angle, sine, cosine);
                return float2(cosine * position.x - sine * position.y, sine * position.x + cosine * position.y);
            }

            float FlightTravel(float progress)
            {
                float departure = saturate((progress - 0.18) / 0.73);
                return departure * departure;
            }

            float2 FlightPosition(float travel)
            {
                const float2 body = float2(0.50, 0.535);
                const float2 bend = float2(0.48, 0.72);
                const float2 exit = float2(0.81, 1.17);
                return lerp(lerp(body, bend, travel), lerp(bend, exit, travel), travel);
            }

            float2 FlyingSwallowUV(float2 uv, float progress, float travel)
            {
                const float2 body = float2(0.50, 0.535);
                float size = lerp(1.0, 0.43, travel);
                float bank = smoothstep(0.0, 0.75, travel) * 0.32;
                float2 shape = body + RotatePoint((uv - FlightPosition(travel)) / size, bank);

                float phase = (progress - 0.12) * 29.6566;
                float flap = smoothstep(0.13, 0.25, progress);
                float side = shape.x < body.x ? -1.0 : 1.0;
                float2 wingRoot = float2(body.x + side * 0.045, 0.541);
                float movement = smoothstep(0.052, 0.152, abs(shape.x - body.x))
                    * smoothstep(0.36, 0.49, shape.y) * flap;
                float2 wing = RotatePoint(shape - wingRoot, -side * sin(phase) * 0.48 * movement);
                wing.x /= 1.0 - (1.0 - abs(cos(phase))) * 0.15 * movement;
                shape = wingRoot + wing;

                // The wing deformation leaves the head and forked tail connected to the body.
                shape.x += sin(phase * 0.76 + 0.7) * 0.016 * flap * (1.0 - smoothstep(0.23, 0.48, shape.y));
                return shape;
            }

            float Sparkle(float2 uv, float progress, float index)
            {
                float birth = 0.29 + index * 0.054;
                float age = max(0.0, progress - birth);
                float seed = frac(index * 0.618034 + 0.16);
                float side = fmod(index, 2.0) < 0.5 ? -1.0 : 1.0;
                float2 offset = float2(side * lerp(0.04, 0.13, seed), (seed - 0.5) * 0.125);
                float2 drift = float2(side * 0.12, -0.17) * age;
                float2 fromSpark = uv - (FlightPosition(FlightTravel(birth)) + offset + drift);
                float scale = lerp(0.010, 0.022, seed) * (1.0 - age * 0.55);
                float2 arms = abs(RotatePoint(fromSpark, index * 0.56)) / scale;
                float starDistance = max(arms.x, arms.y) + 3.4 * min(arms.x, arms.y);
                float core = 1.0 - smoothstep(0.58, 1.1, starDistance);
                float halo = exp(-dot(fromSpark, fromSpark) / (scale * scale * 1.5));
                float life = smoothstep(birth, birth + 0.042, progress)
                    * (1.0 - smoothstep(0.18, 0.43, age));
                return (core * 0.90 + halo * 0.27) * life;
            }

            float MedallionStar(float2 offset, float size)
            {
                float2 arms = abs(offset) / size;
                float distance = max(arms.x, arms.y) + 2.8 * min(arms.x, arms.y);
                return 1.0 - smoothstep(0.62, 1.13, distance);
            }

            half3 FlightMedallion(float2 uv, half3 paper, float progress)
            {
                float reveal = smoothstep(0.76, 0.98, progress);
                float2 offset = (uv - float2(0.50, 0.52)) / lerp(0.91, 1.0, reveal);
                float radius = length(offset);
                float aa = max(fwidth(radius), 0.0005);
                float angle = atan2(offset.y, offset.x + 1e-6);
                const half3 bronze = half3(0.28, 0.093, 0.020);
                const half3 gold = half3(1.24, 0.66, 0.18);

                float litPaper = exp(-radius * radius * 17.0);
                half3 print = paper + half3(0.18, 0.071, 0.014) * litPaper;
                float disk = 1.0 - smoothstep(0.213 - aa, 0.213 + aa, radius);
                half3 glaze = lerp(half3(0.71, 0.372, 0.106), half3(1.20, 0.89, 0.45), litPaper);
                print = lerp(print, glaze, disk * 0.88);

                float rays = pow(abs(cos(angle * 9.0)), 10.0);
                float flame = 0.084 + rays * 0.056 + 0.012 * pow(abs(cos(angle * 2.0)), 6.0);
                float sun = (1.0 - smoothstep(flame - aa, flame + aa, radius)) * disk;
                print += half3(0.30, 0.19, 0.055) * sun;
                float innerCircles = Stroke(radius - 0.152, 0.0008, aa) + Stroke(radius - 0.174, 0.0008, aa);
                print = lerp(print, bronze, saturate(innerCircles) * 0.32);

                float frame = Stroke(radius - 0.236, 0.0026, aa) + Stroke(radius - 0.213, 0.0018, aa);
                float glint = Stroke(radius - 0.229, 0.0012, aa) * (0.69 + 0.31 * cos(angle - 1.9));
                float tick = (1.0 - smoothstep(0.07, 0.25, abs(sin(angle * 30.0))))
                    * smoothstep(0.2165, 0.2195, radius) * (1.0 - smoothstep(0.224, 0.227, radius));
                print = lerp(print, bronze, saturate(frame + tick * 0.60));
                print = lerp(print, gold, glint * 0.88);

                float cardinal = MedallionStar(offset - float2(0.0, 0.244), 0.017)
                    + MedallionStar(offset + float2(0.0, 0.244), 0.017)
                    + MedallionStar(offset - float2(0.244, 0.0), 0.013)
                    + MedallionStar(offset + float2(0.244, 0.0), 0.013);
                print = lerp(print, bronze, saturate(cardinal));

                // During departure the bird is drawn separately above the stamp.
                float stamp = 1.0 - smoothstep(0.0, 0.08, _Depart);
                float2 birdUV = float2(0.50, 0.465) + offset / 0.37;
                float2 insideTexture = step(0.0, birdUV) * step(birdUV, 1.0);
                float bird = TargetSample(birdUV) * insideTexture.x * insideTexture.y;
                float birdRim = TargetDilation(birdUV, abs(_TargetMask_TexelSize.xy) * 2.6, bird)
                    * insideTexture.x * insideTexture.y;
                print = lerp(print, half3(0.18, 0.050, 0.009), smoothstep(0.20, 0.78, birdRim) * stamp);
                half3 birdGold = lerp(half3(0.34, 0.112, 0.021), half3(0.95, 0.45, 0.07),
                    smoothstep(-0.08, 0.13, offset.y - offset.x * 0.31));
                print = lerp(print, birdGold, smoothstep(0.18, 0.83, bird) * stamp);

                float stars = MedallionStar(offset - float2(-0.302, 0.102), 0.015)
                    + MedallionStar(offset - float2(-0.258, 0.168), 0.008)
                    + MedallionStar(offset - float2(0.294, -0.096), 0.018)
                    + MedallionStar(offset - float2(0.249, -0.162), 0.008)
                    + MedallionStar(offset - float2(0.181, 0.209), 0.007);
                print = lerp(print, bronze, saturate(stars) * 0.56);
                print += half3(0.96, 0.46, 0.09) * stars * stars;
                return lerp(paper, print, reveal);
            }

            half3 ShadeFlight(float2 uv, half3 paper, half3 shadow, float progress)
            {
                const float2 body = float2(0.50, 0.535);
                float reveal = smoothstep(0.015, 0.19, progress);
                float travel = FlightTravel(progress);
                float2 position = FlightPosition(travel);
                float2 shapeUV = FlyingSwallowUV(uv, progress, travel);
                float2 insideTexture = step(0.0, shapeUV) * step(shapeUV, 1.0);
                float shape = smoothstep(0.18, 0.82, TargetSample(shapeUV)) * insideTexture.x * insideTexture.y;

                float live = SAMPLE_TEXTURE2D(_CurrentMask, sampler_LinearClamp, uv).r;
                live = smoothstep(0.20, 0.80, live) * (1.0 - reveal);
                float2 lightPosition = lerp(body, position, 0.65);
                float2 glowOffset = (uv - lightPosition) * float2(0.85, 1.0);
                float light = exp(-dot(glowOffset, glowOffset) * 16.0);
                paper += half3(0.23, 0.105, 0.024) * light * (reveal * 0.40 + _Glow * 0.60);

                float wake = smoothstep(0.025, 0.11, progress) * (1.0 - smoothstep(0.15, 0.33, progress));
                float radius = length((uv - body) * float2(1.0, 1.10));
                float ripple = Stroke(radius - lerp(0.06, 0.57, progress / 0.33), 0.0025, max(fwidth(radius), 0.001));
                paper += half3(0.34, 0.16, 0.035) * ripple * wake;

                half3 color = lerp(paper, shadow, live);
                if (progress < 0.23)
                    color = DrawTargetOutline(uv, color, 1.0 - smoothstep(0.04, 0.23, progress));
                if (progress > 0.76)
                    color = FlightMedallion(uv, color, progress);

                float sparkle = 0.0;
                if (progress < 1.0)
                {
                    [unroll]
                    for (int i = 0; i < 9; i++)
                        sparkle += Sparkle(uv, progress, (float)i);
                }
                color = lerp(color, half3(0.99, 0.48, 0.060), saturate(sparkle * 0.72));
                color += half3(1.45, 0.89, 0.28) * sparkle * sparkle;

                // Keep the tips legible against the bright centre of the projection.
                float visible = (1.0 - smoothstep(0.70, 0.90, progress)) * reveal;
                float rim = TargetDilation(shapeUV, abs(_TargetMask_TexelSize.xy) * 1.4, shape);
                color = lerp(color, half3(0.57, 0.165, 0.014), visible * saturate(rim - shape));
                float2 birdLight = (shapeUV - body) * float2(3.4, 4.1);
                float inner = exp(-dot(birdLight, birdLight));
                float sweep = exp(-abs(shapeUV.y - lerp(0.18, 0.83, smoothstep(0.04, 0.29, progress))) * 18.0);
                half3 feather = lerp(half3(0.74, 0.23, 0.018), half3(1.74, 0.98, 0.21), inner);
                feather += half3(0.49, 0.30, 0.070) * sweep * wake;
                return lerp(color, feather, visible * shape);
            }

            #include "MoonlitHarbor.hlsl"
            #include "BeaconFinale.hlsl"
            #include "StarWhale.hlsl"

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                const float2 center = float2(0.5, 0.5);
                const float2 socket = float2(0.80, 0.25);
                float progress = saturate(_Unlock);
                half3 paper = DraftingPaper(uv);
                half3 shadow = half3(0.013, 0.026, 0.057);
                shadow += half3(0.026, 0.032, 0.047) * (1.0 - uv.y);
                if (_Level > 3.5 && progress <= 0)
                    return half4(SightGlass(uv,paper,shadow),1);
                if (_Level > 3.5)
                    return half4(StarWhale(uv,paper,shadow,progress),1);
                if (_Level > 2.5 && _Depart > 0.0)
                    return half4(IntoTheDeep(uv,BeaconFinale(uv,paper,shadow,1),_Depart),1);
                if (_Level > 2.5 && progress > 0.0)
                    return half4(BeaconFinale(uv, paper, shadow, progress), 1.0);
                if (_Level > 1.5 && progress > 0.0)
                    return half4(Harbor(uv, paper, shadow, progress), 1.0);
                if (_Depart > 0.0 && _Level == 1.0)
                    return half4(LeaveWorkshop(uv, paper, _Depart), 1.0);
                if (_Level > 0.5 && progress > 0.0)
                    return half4(ShadeFlight(uv, paper, shadow, progress), 1.0);

                float travel = smoothstep(0.15, 0.81, progress);
                float2 shadowPosition = lerp(center, socket, travel);
                float scale = lerp(1.0, 0.2, travel);
                float2 shadowUV = center + (uv - shadowPosition) / scale;
                float2 within = step(0.0, shadowUV) * step(shadowUV, 1.0);
                float current = SAMPLE_TEXTURE2D(_CurrentMask, sampler_LinearClamp, shadowUV).r;
                current = smoothstep(0.20, 0.80, current) * within.x * within.y;
                current *= 1.0 - smoothstep(0.66, 0.83, progress);

                float2 fromSocket = uv - socket;
                float socketLight = exp(-dot(fromSocket, fromSocket) * 66.0) * saturate(_Glow);
                float flicker = sin(min(progress * 6.283185, 6.283185));
                paper += half3(0.28, 0.115, 0.021) * (socketLight + max(0.0, flicker) * 0.13);
                half3 color = lerp(paper, shadow, current);

                if (_SlideRim > 0.0)
                {
                    float2 gap = abs(_TargetMask_TexelSize.xy) * 1.25;
                    float rim = max(max(SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv+float2(gap.x,0)).r,
                                        SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv-float2(gap.x,0)).r),
                                    max(SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv+float2(0,gap.y)).r,
                                        SAMPLE_TEXTURE2D(_CurrentMask,sampler_LinearClamp,uv-float2(0,gap.y)).r));
                    color += half3(.95,.37,.065) * saturate(rim-current) * _SlideRim;
                }
                float targetVisibility = 1.0 - smoothstep(0.0, 0.17, progress);
                color = DrawTargetOutline(uv, color, targetVisibility);
                if (_Glow > 0.0)
                    color = lerp(color, RestoredDial(uv - center, paper), _Glow);

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
