Shader "HoneyPaws/Menu Foliage"
{
    Properties
    {
        _BaseMap("Маска травы",2D)="white"{}
        _BaseColor("Основание",Color)=(.32,.46,.17,1)
        _TipColor("Кончики",Color)=(.65,.78,.31,1)
        _Cutoff("Обрезка маски",Range(0,1))=.36
        _BendHeight("Высота травинки",Float)=.2
        _WindStrength("Ветер",Range(0,.2))=.045
    }
    SubShader
    {
        Tags{"RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline"}
        Cull Off
        Pass
        {
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST,_BaseColor,_TipColor;
                float _Cutoff,_BendHeight,_WindStrength;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half height:TEXCOORD3;half fog:TEXCOORD4;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
            Varyings vert(Attributes input)
            {
                Varyings output;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,output);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float height=saturate(input.positionOS.y/max(.01,_BendHeight));
                float3 world=TransformObjectToWorld(input.positionOS.xyz);
                float phase=_Time.y*1.5+world.x*.8+world.z*.6;
                float wind=(sin(phase)+.35*sin(phase*1.7+2))*_WindStrength*height*height;
                world.xz+=float2(wind,wind*.4);
                output.positionWS=world;output.positionCS=TransformWorldToHClip(world);
                output.normalWS=TransformObjectToWorldNormal(input.normalOS);
                output.uv=TRANSFORM_TEX(input.uv,_BaseMap);output.height=height;
                output.fog=ComputeFogFactor(output.positionCS.z);return output;
            }
            half3 Illuminate(Light light,half3 normal)
            {
                // Мягкий свет с обратной стороны сохраняет ощущение тонких листьев.
                half wrapped=saturate((dot(normal,light.direction)+.45)/1.45);
                half back=pow(saturate(dot(-normal,light.direction)),2)*.18;
                return light.color*(wrapped+back)*light.distanceAttenuation*lerp(.45,1.0,light.shadowAttenuation);
            }
            half4 frag(Varyings input,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 texel=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv);clip(texel.a-_Cutoff);
                half3 normal=normalize(input.normalWS);normal=IS_FRONT_VFACE(facing,normal,-normal);
                half3 baseColor=lerp(_BaseColor.rgb,_TipColor.rgb,input.height)*texel.rgb;
                half3 lighting=SampleSH(normal)*.9;
                lighting+=Illuminate(GetMainLight(TransformWorldToShadowCoord(input.positionWS)),normal);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                InputData inputData=(InputData)0;
                inputData.positionWS=input.positionWS;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                for(uint i=0;i<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);i++)
                    lighting+=Illuminate(GetAdditionalLight(i,input.positionWS),normal);
                #endif
                uint lights=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lights)
                    lighting+=Illuminate(GetAdditionalLight(lightIndex,input.positionWS),normal);
                LIGHT_LOOP_END
                #endif
                return half4(MixFog(baseColor*lighting,input.fog),1);
            }
            ENDHLSL
        }
    }
}
