Shader "SLH/TwilightSky"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.05, 0.10, 0.20, 1)
        _Horizon ("Horizon", Color) = (0.95, 0.62, 0.38, 1)
        _Bottom ("Ground", Color) = (0.06, 0.08, 0.10, 1)
        _RidgeNear ("Ridge near", Color) = (0.04, 0.06, 0.09, 1)
        _RidgeFar ("Ridge far", Color) = (0.13, 0.16, 0.22, 1)
        _SunDirection ("Sun direction", Vector) = (0.4, 0.25, 0.6, 0)
        _SunColor ("Sun color", Color) = (1, 0.82, 0.55, 1)
        _SunGlow ("Sun glow", Range(0, 1)) = 0.55
        _Stars ("Stars", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Top, _Horizon, _Bottom, _RidgeNear, _RidgeFar, _SunColor;
            float4 _SunDirection;
            float _SunGlow, _Stars;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 vertex : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos (v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash31 (float3 p)
            {
                p = frac (p * 0.1031);
                p += dot (p, p.yzx + 33.33);
                return frac ((p.x + p.y) * p.z);
            }

            // Periodic ridge lines, so the horizon has no seam behind the viewer.
            float ridge (float a, float s)
            {
                float x = a * 6.2831853;
                return 0.5 + 0.5 * (
                    0.42 * sin (x * 3 + s) + 0.26 * sin (x * 7 + s * 2.3 + 1.1) +
                    0.18 * sin (x * 13 + s * 4.1 + 2.4) + 0.09 * sin (x * 29 + s * 7.7 + 0.6) +
                    0.05 * sin (x * 53 + s * 3.3 + 4.0));
            }

            // Stars: one point in each cell of the sky that holds one, the cells taken from the view direction itself, so
            // that they never smear near the horizon. Each is a round dot with a breath of halo about it; most are small
            // and a few, one in eight, are large; each twinkles at its own pace and has its own brightness. (The whole
            // cell used to be lit, which made every star a square the eye could count the corners of: 2026-12-26.)
            float Stars (float3 d, float y)
            {
                const float cells = 96.0;
                float3 cell = floor (d * cells);
                if (hash31 (cell + 17.3) < 0.968) return 0;
                float3 jitter = float3 (hash31 (cell + 1.1), hash31 (cell + 2.7), hash31 (cell + 4.3)) - 0.5;
                float3 at = normalize ((cell + 0.5 + jitter * 0.6) / cells);
                // The angle between the way the eye looks and the star, in radians: the star's own size is an angle too.
                float r = acos (saturate (dot (d, at)));
                float size = lerp (0.0011, 0.0030, pow (hash31 (cell + 9.1), 8.0));
                float core = 1.0 - smoothstep (0.0, size, r);
                float halo = exp (-r * r / (size * size * 7.0)) * 0.30;
                float twinkle = 0.78 + 0.22 * sin (_Time.y * (0.9 + hash31 (cell + 5.9) * 2.2) + hash31 (cell + 3.3) * 6.2832);
                float bright = 0.5 + 0.5 * hash31 (cell + 12.7);
                return (core * core + halo) * twinkle * bright * smoothstep (0.03, 0.30, y) * 0.9;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize (i.dir);
                float y = d.y;
                float rise = pow (saturate (y * 1.15), 0.55);
                float3 sky = y >= 0 ? lerp (_Horizon.rgb, _Top.rgb, rise) : lerp (_Horizon.rgb, _Bottom.rgb, saturate (-y * 6));
                float sd = max (0, dot (d, normalize (_SunDirection.xyz)));
                float disc = smoothstep (0.9984, 0.9993, sd);
                float halo = pow (sd, 22) * _SunGlow + pow (sd, 5) * _SunGlow * 0.18;
                sky += _SunColor.rgb * (halo + disc * 1.6);
                sky += Stars (d, y) * _Stars;
                float azimuth = atan2 (d.x, d.z) / 6.2831853;
                float far = 0.028 + 0.11 * ridge (azimuth + 0.37, 7.0);
                float near = 0.004 + 0.052 * ridge (azimuth, 1.0);
                float3 color = lerp (_RidgeFar.rgb, sky, smoothstep (far - 0.004, far + 0.004, y));
                color = lerp (_RidgeNear.rgb, color, smoothstep (near - 0.003, near + 0.003, y));
                return fixed4 (color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
