Shader "Aksara/SG_SpellShard"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.15, 0.85, 1.0, 1.0)
        [HDR] _EmissionColor ("Emission Color", Color) = (0.4, 2.6, 3.5, 1.0)
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 2.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 viewDirWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _FresnelPower;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posInputs.positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 n = normalize(IN.normalWS);
                half3 v = normalize(IN.viewDirWS);
                half fresnel = pow(1.0h - saturate(dot(n, v)), _FresnelPower);
                half3 col = _BaseColor.rgb + _EmissionColor.rgb * (0.45h + fresnel * 1.2h);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
