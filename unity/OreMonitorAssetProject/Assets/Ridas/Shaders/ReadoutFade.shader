Shader "Hidden/Ridas/OreMonitor Readout Fade"
{
    Properties { _MainTex ("New", 2D) = "black" {} _PriorTex ("Old", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCG.cginc"
            sampler2D _MainTex, _PriorTex;
            float4 _Transition; // time fraction, changed fields, old and new fill widths in pixels
            float4 frag(v2f_img i) : SV_Target
            {
                float2 pos=float2(i.uv.x,1-i.uv.y)*float2(1152,704);
                float4 current=tex2D(_MainTex,i.uv);
                float t=saturate(_Transition.x);
                uint mask=(uint)_Transition.y;
                if ((mask&32)!=0 && pos.y>=368 && pos.y<416 && pos.x>=78 && pos.x<888)
                {
                    float edge=78+lerp(_Transition.z,_Transition.w,smoothstep(0,1,t));
                    float useOld=saturate(edge-pos.x+.5);
                    if(_Transition.z<_Transition.w) useOld=1-useOld;
                    return lerp(current,tex2D(_PriorTex,i.uv),useOld);
                }
                uint field=0;
                if(pos.y>=186 && pos.y<314 && pos.x>=315 && pos.x<754) field=1;
                else if(pos.y>=221 && pos.y<296 && pos.x>=789 && pos.x<1087) field=2;
                else if(pos.y>=349 && pos.y<427 && pos.x>=917 && pos.x<1090) field=4;
                else if(pos.y>=546 && pos.y<636)
                {
                    if(pos.x>=218 && pos.x<532) field=8;
                    if(pos.x>=746 && pos.x<1084) field=16;
                }
                if ((mask&field)==0) return current;
                // Only one complete glyph set at a time. Never blend different digits.
                bool immediate=(mask&64)!=0;
                if(!immediate && t<.5) current=tex2D(_PriorTex,i.uv);
                float light=immediate ? lerp(.48,1,smoothstep(0,1,t)) : lerp(.28,1,smoothstep(0,1,abs(2*t-1)));
                return float4(current.rgb*light,1);
            }
            ENDCG
        }
    }
}
