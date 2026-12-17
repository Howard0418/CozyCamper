Shader "CozyCamper/RealisticTerrainURP"
{
    Properties
    {
        _SplatMap ("Splat Control (RGBA)", 2D) = "red" {}
        _GrassAlbedo ("Grass Albedo", 2D) = "white" {}
        _GrassNormal ("Grass Normal", 2D) = "bump" {}
        _DirtAlbedo ("Dirt Albedo", 2D) = "white" {}
        _DirtNormal ("Dirt Normal", 2D) = "bump" {}
        _AsphaltAlbedo ("Asphalt Albedo", 2D) = "white" {}
        _AsphaltNormal ("Asphalt Normal", 2D) = "bump" {}
        _RockAlbedo ("Rock Albedo", 2D) = "white" {}
        _RockNormal ("Rock Normal", 2D) = "bump" {}
        _TileScale ("World Tile Scale", Float) = 48.0
        _BumpStrength ("Normal Strength", Range(0, 2)) = 0.85
        _Smoothness ("Base Smoothness", Range(0, 1)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 tangentWS : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
                float fogCoord : TEXCOORD5;
            };

            TEXTURE2D(_SplatMap);      SAMPLER(sampler_SplatMap);
            TEXTURE2D(_GrassAlbedo);   SAMPLER(sampler_GrassAlbedo);
            TEXTURE2D(_GrassNormal);   SAMPLER(sampler_GrassNormal);
            TEXTURE2D(_DirtAlbedo);    SAMPLER(sampler_DirtAlbedo);
            TEXTURE2D(_DirtNormal);    SAMPLER(sampler_DirtNormal);
            TEXTURE2D(_AsphaltAlbedo); SAMPLER(sampler_AsphaltAlbedo);
            TEXTURE2D(_AsphaltNormal); SAMPLER(sampler_AsphaltNormal);
            TEXTURE2D(_RockAlbedo);    SAMPLER(sampler_RockAlbedo);
            TEXTURE2D(_RockNormal);    SAMPLER(sampler_RockNormal);

            CBUFFER_START(UnityPerMaterial)
                float _TileScale;
                float _BumpStrength;
                float _Smoothness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = normInputs.tangentWS;
                OUT.bitangentWS = normInputs.bitangentWS;
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 splat = SAMPLE_TEXTURE2D(_SplatMap, sampler_SplatMap, IN.uv);
                half weightSum = max(0.001h, splat.r + splat.g + splat.b + splat.a);
                splat /= weightSum;

                float2 tileUV = IN.uv * _TileScale;

                half3 cGrass   = SAMPLE_TEXTURE2D(_GrassAlbedo,   sampler_GrassAlbedo,   tileUV).rgb;
                half3 cDirt    = SAMPLE_TEXTURE2D(_DirtAlbedo,    sampler_DirtAlbedo,    tileUV).rgb;
                half3 cAsphalt = SAMPLE_TEXTURE2D(_AsphaltAlbedo, sampler_AsphaltAlbedo, tileUV * 1.15).rgb;
                half3 cRock    = SAMPLE_TEXTURE2D(_RockAlbedo,    sampler_RockAlbedo,    tileUV * 0.75).rgb;

                half3 albedo = cGrass * splat.r + cDirt * splat.g + cAsphalt * splat.b + cRock * splat.a;

                half3 nGrass   = UnpackNormalScale(SAMPLE_TEXTURE2D(_GrassNormal,   sampler_GrassNormal,   tileUV), _BumpStrength);
                half3 nDirt    = UnpackNormalScale(SAMPLE_TEXTURE2D(_DirtNormal,    sampler_DirtNormal,    tileUV), _BumpStrength);
                half3 nAsphalt = UnpackNormalScale(SAMPLE_TEXTURE2D(_AsphaltNormal, sampler_AsphaltNormal, tileUV * 1.15), _BumpStrength * 0.65);
                half3 nRock    = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal,    sampler_RockNormal,    tileUV * 0.75), _BumpStrength * 1.15);

                half3 normalTS = normalize(nGrass * splat.r + nDirt * splat.g + nAsphalt * splat.b + nRock * splat.a);
                half3x3 tbn = half3x3(normalize(IN.tangentWS), normalize(IN.bitangentWS), normalize(IN.normalWS));
                half3 normalWS = normalize(mul(normalTS, tbn));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half3 diffuse = mainLight.color * (ndotl * mainLight.shadowAttenuation);

                // Subtle PBR specular highlight (stronger on asphalt & damp rock)
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half3 halfDir = normalize(mainLight.direction + viewDirWS);
                half specPower = lerp(16.0h, 48.0h, saturate(splat.b + splat.a * 0.5h));
                half spec = pow(saturate(dot(normalWS, halfDir)), specPower) * _Smoothness * mainLight.shadowAttenuation;

                half3 ambient = SampleSH(normalWS);
                half3 color = albedo * (ambient + diffuse) + mainLight.color * spec * 0.35h;

                color = MixFog(color, IN.fogCoord);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
