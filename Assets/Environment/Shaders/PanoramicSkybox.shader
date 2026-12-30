Shader "MotoVlog/PanoramicSkybox"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (0.5, 0.5, 0.5, 1)
        _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _MainTex ("Spherical (HDR)", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Exposure;
                float _Rotation;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 texcoord : TEXCOORD0;
            };

            float3 RotateAroundY(float3 vertex, float degrees)
            {
                float rad = degrees * (3.14159265 / 180.0);
                float s, c;
                sincos(rad, s, c);
                return float3(vertex.x * c - vertex.z * s, vertex.y, vertex.x * s + vertex.z * c);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 rotated = RotateAroundY(IN.positionOS.xyz, _Rotation);
                OUT.positionHCS = TransformObjectToHClip(rotated);
                OUT.texcoord = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.texcoord);
                float u = atan2(dir.x, -dir.z) / (2.0 * 3.14159265) + 0.5;
                float v = asin(clamp(dir.y, -1.0, 1.0)) / 3.14159265 + 0.5;
                half3 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(u, v)).rgb;
                return half4(tex * _Tint.rgb * _Exposure * 2.0, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
