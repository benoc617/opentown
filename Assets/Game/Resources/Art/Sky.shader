// A gradient sky with a sun and drifting clouds. Only sky pixels pay for it.
Shader "OpenTown/Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.2, 0.42, 0.78, 1)
        _Horizon ("Horizon", Color) = (0.7, 0.8, 0.9, 1)
        _Ground ("Ground", Color) = (0.42, 0.42, 0.4, 1)
        _Cloud ("Cloud", Color) = (1, 0.98, 0.96, 1)
        _Sun ("Sun direction", Vector) = (0.4, 0.75, -0.5, 0)
        _Clouds ("Cloud amount", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Ground, _Cloud;
                float4 _Sun;
                half _Clouds;
            CBUFFER_END

            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };

            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(vertex);
                o.ray = vertex;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float up = saturate(ray.y);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(up, 0.55));
                float toward = saturate(dot(ray, normalize(_Sun.xyz)));
                sky += half3(1, 0.85, 0.6) * (pow(toward, 12) * 0.18 + pow(toward, 900) * 4);
                if (_Clouds > 0 && ray.y > 0.02)
                {
                    float2 p = ray.xz / (ray.y + 0.14) * 1.3 + _Time.y * 0.006;
                    float cover = Noise(p) * 0.5 + Noise(p * 2.1) * 0.28 + Noise(p * 4.3) * 0.15 + Noise(p * 9.1) * 0.07;
                    float cloud = smoothstep(0.5, 0.78, cover) * smoothstep(0.02, 0.16, ray.y) * _Clouds;
                    half3 lit = _Cloud.rgb * (0.86 + 0.3 * smoothstep(0.55, 0.9, cover)) + half3(0.3, 0.22, 0.1) * pow(toward, 4);
                    sky = lerp(sky, lit, cloud * 0.92);
                }
                half3 colour = ray.y < 0 ? lerp(_Horizon.rgb, _Ground.rgb, saturate(-ray.y * 8)) : sky;
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
