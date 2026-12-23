// The light of skills, strikes and marks of damage: unlit, additive, and soft by its own measure. The generated
// meshes carry no texture coordinates, so each shape is faded by where its pixels lie in the shape: a disc from its
// centre out, a ring across its band, a pillar from its base up, a thin shape evenly. The alpha is the light, so
// that whatever the material's colour, the shape goes out by losing it instead of being switched off; and _Power may
// pass 1, so that the core of a blow burns past the bloom threshold.
Shader "SLH/FxGlow"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Power ("Power", Range(0, 4)) = 1.5
        // 0 a disc fading from its centre, 1 a pillar bright at its base, 2 even light, 3 a ring across its band.
        _Mode ("Mode", Range(0, 3)) = 0
        // Of a ring: where its band lies between the centre (0) and the edge (1) of the shape, and how wide it is.
        _Ring ("Ring", Range(0, 1)) = 0.81
        _Band ("Band", Range(0.01, 0.5)) = 0.2
        // A white-hot core at the centre, for the moment a blow lands.
        _Core ("Core", Range(0, 1)) = 0.5
        _Soft ("Soft", Range(0.05, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off
        Offset -1, -1
        Fog { Mode Global }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Power, _Mode, _Ring, _Band, _Core, _Soft;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 local : TEXCOORD0;
                fixed4 color : COLOR;
                float eye : TEXCOORD2;
                UNITY_FOG_COORDS(1)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xyz;
                o.eye = -UnityObjectToViewPos(v.vertex).z;
                o.color = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // The shapes are a metre across, centred on their origin: 0 at the centre, 1 at the edge.
                float d = length(i.local.xz) * 2.0;
                float a = 1.0;
                if (_Mode < 0.5)
                {
                    a = pow(saturate(1.0 - d), _Soft * 5.0 + 0.3);
                    a += _Core * pow(saturate(1.0 - d * 1.3), 12.0);
                }
                else if (_Mode < 1.5)
                {
                    // A pillar stands from its base (y 0) to its top (y 1), and goes out from the top down. It is a
                    // closed surface seen from outside, so nothing is taken from it towards its edge.
                    float h = saturate(i.local.y);
                    a = pow(1.0 - h, 1.6);
                    // A pillar's own measure is how far it stands across, from its scale. Its wall melts away as the
                    // eye comes up to it, and if the eye stands within it, the whole of it thins to a veil: a burst cast
                    // at what is two metres off would otherwise wash everything the caster sees. A ward's dome is far
                    // broader than a pillar, and keeps its breath of light for whoever stands inside it.
                    float radius = length(unity_ObjectToWorld._m00_m10_m20) * 0.5;
                    float3 eyeAt = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1.0)).xyz;
                    float inside = smoothstep(radius + 0.6, radius - 0.6, length(eyeAt.xz)) * smoothstep(3.5, 2.5, radius);
                    a *= lerp(1.0, 0.22, inside);
                    a *= smoothstep(radius - 1.0, radius - 0.1, i.eye);
                }
                else if (_Mode < 2.5)
                {
                    a = 1.0;
                }
                else
                {
                    float off = abs(d - _Ring);
                    a = 1.0 - smoothstep(_Band * (1.0 - _Soft), _Band, off);
                    a += _Core * (1.0 - smoothstep(0.0, _Band * 0.35, off)) * 0.6;
                }
                // The generated meshes carry a vertex alpha of 0: it is the wind's weight on grass, not a light. Only
                // a line's own colour is read, and never its alpha: shapes go out by their power.
                a = saturate(a) * _Color.a;
                // The alpha carries the light once: the blend adds the colour scaled by it.
                fixed4 c = fixed4(_Color.rgb * i.color.rgb * _Power, a);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0, 0, 0, 0));
                return c;
            }
            ENDCG
        }
    }
}
