Shader "TMT/Framework/Tutorial Path"
{
    Properties
    {
        [MainTexture] _BaseMap("Arrow Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _ScrollSpeed("Scroll Speed (tiles/second)", Float) = 0.9
        _Opacity("Opacity", Range(0, 1)) = 1
        _PulseAmount("Pulse Amount", Range(0, 0.2)) = 0.04
        _PulseSpeed("Pulse Speed (cycles/second)", Float) = 0.65
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "TutorialPath"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _ScrollSpeed;
                float _Opacity;
                float _PulseAmount;
                float _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                // UV giảm làm hoa văn tiến theo chiều Player -> target.
                // GPU tự cuộn texture, không cần sửa material trong Update mỗi frame.
                output.uv.x -= frac(_Time.y * _ScrollSpeed);
                output.color = input.color * _BaseColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Giữ alpha của texture để các dấu > tách rời, không có nền chữ nhật.
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * input.color;
                // Subtle brightness motion without extra textures or a Bloom dependency.
                half pulse = 1.0h + _PulseAmount * sin(_Time.y * _PulseSpeed * 6.2831853);
                color.rgb *= pulse;
                color.a *= saturate(_Opacity);
                return color;
            }
            ENDHLSL
        }
    }
}
