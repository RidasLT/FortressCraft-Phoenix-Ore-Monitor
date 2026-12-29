#ifndef RIDAS_OREMONITOR_DISPLAY
#define RIDAS_OREMONITOR_DISPLAY

// Stock HDRP/Lit surface. Only the emission of the information display is our own.
#define GetSurfaceAndBuiltinData LitSurfaceAndBuiltinData
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData

// Shader globals, set once by the plugin from OreMonitorSettings. Zero (unset) means a dark display.
// Selected Phoenix player eye in the same rebased Unity coordinates as the panel.
float4 _OreMonitorEye;
float4 _OreMonitorCentre;
float4 _OreMonitorDistance; // x: fully clear up to (m), y: completely dark from (m), z: exponent of the light, w: exponent of the blur
float4 _OreMonitorPanel;    // x: emission, y: blur width reached at the dark distance (m), zw: panel size (m)
float4 _OreMonitorMotion;   // xy: direction of the long hand, z: telemetry phase, w: slow scan phase

float OreHand(float2 p, float2 dir, float span, float aa)
{
    float d = length(p - dir * clamp(dot(p, dir), 0, span));
    return 1 - smoothstep(3.0-aa, 3.0+aa, d);
}

// The stock emissive contribution is replaced below. Its unused material channels
// carry the clock and telemetry enables, shared by all devices reading the same screen.
float3 OreIndicators(float3 baseLight, float2 uv, float metres)
{
    float2 px = float2(uv.x, 1-uv.y) * float2(1152,704);
    float aa = max(0.55, 0.5 * max(fwidth(px.x), fwidth(px.y)));
    float blend = 1 - smoothstep(8, 12, metres);
    if (blend <= 0) return baseLight;
    float2 p = px - float2(667.5,555.5);
    if (_EmissiveColor.r > 0.5 && dot(p,p) < 39*39)
    {
        float hand = max(OreHand(p, _OreMonitorMotion.xy, 30, aa), OreHand(p, float2(.966,.259), 24, aa));
        return lerp(baseLight, float3(.462,.565,.624) * hand, blend);
    }
    // Nine equal ticks centred on the existing divider. No height or count represents ore.
    p = px - float2(566.5,455);
    if (_EmissiveColor.g > 0 && abs(p.x)<58 && abs(p.y)<13)
    {
        float i=round(p.x/11);
        float dist=max(abs(p.x-11*i)-3, abs(p.y)-8);
        float ink=abs(i)<=4 ? 1-smoothstep(-aa,aa,dist) : 0;
        float phase=_EmissiveColor.b > 0.5 ? _OreMonitorMotion.w : _OreMonitorMotion.z;
        float pulse=1-smoothstep(0,2.5,abs(i-lerp(-7,7,phase)));
        float3 colour=lerp(float3(.02122,.05448,.08650),float3(.00972,.66539,.52712),pulse);
        float border=1-smoothstep(53,57,abs(p.x));
        return lerp(baseLight, colour*ink, blend*border);
    }
    return baseLight;
}

// Stage V, owner-approved flat 2D icons (docs/design/references): the D3 analysis ring around the static ore icon and the
// G1 drill in place of the pickaxe. One shared texture each, set once by the plugin. The ore icon itself stays in the readout.
TEXTURE2D(_OreMonitorRing);  SAMPLER(sampler_OreMonitorRing);
TEXTURE2D(_OreMonitorDrill); SAMPLER(sampler_OreMonitorDrill);
float4 _OreMonitorSpin; // x: turns of every running ring (0..1), y: frame of every running drill (0..15)
// Per screen, in a Lit constant this panel never uses (iridescence is not enabled on it):
// x: the ring turns, y: turns at which a stopped ring holds, z: the drill runs.
#define _OreMonitorAnim _IridescenceThicknessRemap
// Readout pixels, origin top left. Same centre as the dev.5 icon (Atlas.IconLeft/IconTop + 72).
static const float2 OreRingCentre = float2(168, 201);
static const float OreRingRadius = 140;
// Centred on the dev.5 pickaxe across, on the clock's centre line down. 0.7 of the 128 x 192 frame.
static const float2 OreDrillCentre = float2(131, 555.5);
static const float2 OreDrillSize = float2(128, 192) * 0.7;

float3 OreOver(float3 below, float4 layer) { return lerp(below, layer.rgb, layer.a); }

float3 OreMonitorSample(float2 uv, float2 dx, float2 dy)
{
    float3 c = PLATFORM_SAMPLE_TEXTURE2D_GRAD(_EmissiveColorMap, sampler_EmissiveColorMap, uv, dx, dy).rgb;
    // Readout pixels and their footprint. dx and dy already include the distance blur, so both icons blur like the rest.
    float2 px = float2(uv.x, 1 - uv.y) * float2(1152, 704);
    float2 gx = float2(dx.x, -dx.y) * float2(1152, 704), gy = float2(dy.x, -dy.y) * float2(1152, 704);

    float2 p = px - OreRingCentre;
    if (all(abs(p) < OreRingRadius))
    {
        // Clockwise on the screen: sample the unrotated ring at the inverse rotation. The ore icon below never moves.
        float turns = _OreMonitorAnim.x > 0.5 ? _OreMonitorSpin.x : _OreMonitorAnim.y;
        float s, k;
        sincos(turns * TWO_PI, s, k);
        float2x2 back = float2x2(k, s, -s, k);
        float2 flip = float2(1, -1) / (2 * OreRingRadius);
        float2 at = 0.5 + mul(back, p) * flip;
        c = OreOver(c, PLATFORM_SAMPLE_TEXTURE2D_GRAD(_OreMonitorRing, sampler_OreMonitorRing, at, mul(back, gx) * flip, mul(back, gy) * flip));
    }

    float2 d = (px - OreDrillCentre) / OreDrillSize + 0.5; // 0..1 across one frame, y down
    if (all(abs(d - 0.5) < 0.5))
    {
        // Frame 0 is the approved idle pose. Only the stripes inside the bit differ between frames.
        float frame = _OreMonitorAnim.z > 0.5 ? floor(_OreMonitorSpin.y + 0.5) : 0;
        float column = frame - 4 * floor(frame / 4), row = floor(frame / 4);
        float2 cell = float2(1, -1) / (4 * OreDrillSize);
        float2 at = float2((column + d.x) / 4, 1 - (row + d.y) / 4);
        c = OreOver(c, PLATFORM_SAMPLE_TEXTURE2D_GRAD(_OreMonitorDrill, sampler_OreMonitorDrill, at, gx * cell, gy * cell));
    }
    return c;
}

float3 OreMonitorPanel(float2 uv, float metres)
{
    // The game renders at a lower resolution and upscales. HDRP then samples textures for the output resolution. Its own macro would also shrink
    // the blur added below and show overlaid copies of the text, so the factor is applied here, to the view alone.
    float2 dx = ddx(uv) * _GlobalMipBiasPow2, dy = ddy(uv) * _GlobalMipBiasPow2;
    float t = saturate((metres - _OreMonitorDistance.x) / max(_OreMonitorDistance.y - _OreMonitorDistance.x, 0.001));
    // The exponent undoes the tone curve of the game, so the brightness seen on the screen falls in a straight line.
    float light = _OreMonitorPanel.x * pow(saturate(1.0 - t), max(_OreMonitorDistance.z, 0.01));
    if (light <= 0.0)
        return 0.0;

    // Blur by widening the texture footprint, so the mip chain does the filtering. At t = 0 this is plain anisotropic sampling.
    float2 size = max(_OreMonitorPanel.zw, 0.001);
    float blur = t > 0.0 ? _OreMonitorPanel.y * pow(t, max(_OreMonitorDistance.w, 0.01)) : 0.0, tap = 0.5 * blur;
    float2 wide = sqrt(1.0 + tap * tap / max(float2(dot(dx * size, dx * size), dot(dy * size, dy * size)), 1e-12));
    dx *= wide.x; dy *= wide.y;

    if (blur <= 0.0)
        return light * OreIndicators(OreMonitorSample(uv, dx, dy), uv, metres);
    // Four samples on a rotated grid: no two share a row or a column, so letter strokes cannot line up again.
    float2 a = float2(0.11, 0.33) * blur / size, b = float2(0.33, -0.11) * blur / size;
    float3 filtered=0.25 * (OreMonitorSample(uv + a, dx, dy) + OreMonitorSample(uv - a, dx, dy) + OreMonitorSample(uv + b, dx, dy) + OreMonitorSample(uv - b, dx, dy));
    return light * OreIndicators(filtered, uv, metres);
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
    // Same as an HDRP/Lit emission with exposure weight 0: the readout stays equally bright by day and underground.
    float3 centre = GetAbsolutePositionWS(TransformObjectToWorld(_OreMonitorCentre.xyz));
    float metres = _OreMonitorEye.w > 0.0 ? distance(centre, _OreMonitorEye.xyz)
        : length(posInput.positionWS - GetPrimaryCameraPosition());
    // Only this path can emit display content. Do not accumulate an unattenuated stock emission.
    float3 eyeDir = _OreMonitorEye.w > 0 ? (_OreMonitorEye.xyz-centre) / max(metres,.001) : V;
    float cosine = saturate(dot(TransformObjectToWorldDir(float3(0,0,1)),eyeDir));
    float lcd = lerp(.035,1.0,smoothstep(0,.96,cosine));
    builtinData.emissiveColor = OreMonitorPanel(input.texCoord0.xy, metres) * lcd * GetInverseCurrentExposureMultiplier();
}

#endif
