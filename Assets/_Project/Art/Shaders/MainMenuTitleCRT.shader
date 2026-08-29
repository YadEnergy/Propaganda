Shader "ProjectTruth/TextMeshPro/Main Menu Title CRT"
{
    Properties
    {
        _FaceColor ("Face Color", Color) = (1,1,1,1)
        _FaceDilate ("Face Dilate", Range(-1,1)) = 0.06
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        _OutlineWidth ("Outline Thickness", Range(0,1)) = 0
        _OutlineSoftness ("Outline Softness", Range(0,1)) = 0
        [HDR] _CRTTint ("CRT Tint", Color) = (0.92,1.04,0.92,1)
        _GlowIntensity ("Glow Intensity", Range(0,2)) = 0.82
        _GlowWidth ("Glow Width", Range(0,0.35)) = 0.14
        _ScanlineStrength ("Scanline Strength", Range(0,0.5)) = 0.28
        _ScanlineDensity ("Scanline Density", Range(1,12)) = 3.2
        _FlickerStrength ("Flicker Strength", Range(0,0.15)) = 0.012
        _NoiseStrength ("Noise Strength", Range(0,0.2)) = 0.035
        _JitterStrength ("Jitter Strength", Range(0,1)) = 0.025
        _WeightNormal ("Weight Normal", Float) = 0
        _WeightBold ("Weight Bold", Float) = 0.75
        _ScaleRatioA ("Scale Ratio A", Float) = 1
        _MainTex ("Font Atlas", 2D) = "white" {}
        _TextureWidth ("Texture Width", Float) = 1024
        _TextureHeight ("Texture Height", Float) = 1024
        _GradientScale ("Gradient Scale", Float) = 10
        _ScaleX ("Scale X", Float) = 1
        _ScaleY ("Scale Y", Float) = 1
        _PerspectiveFilter ("Perspective Correction", Range(0,1)) = 0.875
        _Sharpness ("Sharpness", Range(-1,1)) = 0
        _VertexOffsetX ("Vertex Offset X", Float) = 0
        _VertexOffsetY ("Vertex Offset Y", Float) = 0
        _ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
        _MaskSoftnessX ("Mask Softness X", Float) = 0
        _MaskSoftnessY ("Mask Softness Y", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _CullMode ("Cull Mode", Float) = 0
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull [_CullMode]
        ZWrite Off
        Lighting Off
        Fog { Mode Off }
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "TitleCRT"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex VertShader
            #pragma fragment PixShader
            #pragma multi_compile __ UNITY_UI_CLIP_RECT
            #pragma multi_compile __ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct vertex_t
            {
                UNITY_VERTEX_INPUT_INSTANCE_ID
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float4 texcoord0 : TEXCOORD0;
            };

            struct pixel_t
            {
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 atlas : TEXCOORD0;
                half2 sdf : TEXCOORD1;
                half4 mask : TEXCOORD2;
            };

            sampler2D _MainTex;
            float4 _FaceColor;
            float4 _ClipRect;
            float _FaceDilate;
            float _WeightNormal;
            float _WeightBold;
            float _ScaleRatioA;
            float _GradientScale;
            float _ScaleX;
            float _ScaleY;
            float _PerspectiveFilter;
            float _Sharpness;
            float _VertexOffsetX;
            float _VertexOffsetY;
            float _MaskSoftnessX;
            float _MaskSoftnessY;
            float4 _CRTTint;
            float _GlowIntensity;
            float _GlowWidth;
            float _ScanlineStrength;
            float _ScanlineDensity;
            float _FlickerStrength;
            float _NoiseStrength;
            float _JitterStrength;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;

            float Hash21(float2 value)
            {
                value = frac(value * float2(123.34, 456.21));
                value += dot(value, value + 45.32);
                return frac(value.x * value.y);
            }

            pixel_t VertShader(vertex_t input)
            {
                pixel_t output;
                UNITY_INITIALIZE_OUTPUT(pixel_t, output);
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float bold = step(input.texcoord0.w, 0);
                float4 vert = input.vertex;
                vert.x += _VertexOffsetX + sin(_Time.y * 11.7) * _JitterStrength;
                vert.y += _VertexOffsetY;
                float4 clipPosition = UnityObjectToClipPos(vert);
                float2 pixelSize = clipPosition.w;
                pixelSize /= float2(_ScaleX, _ScaleY) * abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float scale = rsqrt(dot(pixelSize, pixelSize));
                scale *= abs(input.texcoord0.w) * _GradientScale * (_Sharpness + 1);
                if (UNITY_MATRIX_P[3][3] == 0)
                {
                    float facing = abs(dot(UnityObjectToWorldNormal(input.normal), normalize(WorldSpaceViewDir(vert))));
                    scale = lerp(abs(scale) * (1 - _PerspectiveFilter), scale, facing);
                }
                float weight = lerp(_WeightNormal, _WeightBold, bold) / 4.0;
                weight = (weight + _FaceDilate) * _ScaleRatioA * 0.5;
                float bias = (0.5 - weight) * scale - 0.5;
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace())
                    input.color.rgb = UIGammaToLinear(input.color.rgb);
                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                half2 maskSoftness = half2(max(_UIMaskSoftnessX, _MaskSoftnessX), max(_UIMaskSoftnessY, _MaskSoftnessY));
                output.vertex = clipPosition;
                output.color = input.color * _FaceColor;
                output.atlas = input.texcoord0.xy;
                output.sdf = half2(scale, bias);
                output.mask = half4(vert.xy * 2 - clampedRect.xy - clampedRect.zw,
                    0.25 / (0.25 * maskSoftness + pixelSize.xy));
                return output;
            }

            fixed4 PixShader(pixel_t input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half distance = tex2D(_MainTex, input.atlas).a * input.sdf.x;
                half fill = saturate(distance - input.sdf.y);
                half glowCoverage = saturate(distance - (input.sdf.y - _GlowWidth * input.sdf.x * 0.12));
                half glowRing = max(glowCoverage - fill, 0);
                float scanPhase = 6.2831853 * input.vertex.y / max(_ScanlineDensity, 1);
                float scanline = 0.5 + 0.5 * sin(scanPhase);
                float intensity = 1 - _ScanlineStrength * scanline;
                float noiseFrame = floor(_Time.y * 18);
                float noise = Hash21(floor(input.vertex.xy * 0.5) + noiseFrame) * 2 - 1;
                float flicker = sin(_Time.y * 7.3 + sin(_Time.y * 1.91));
                intensity *= 1 + noise * _NoiseStrength;
                intensity *= 1 + flicker * _FlickerStrength;
                half4 color;
                color.a = saturate((fill + glowRing * _GlowIntensity) * input.color.a * _CRTTint.a);
                color.rgb = input.color.rgb * _CRTTint.rgb * fill * intensity;
                color.rgb += _CRTTint.rgb * glowRing * _GlowIntensity * intensity;
                #if UNITY_UI_CLIP_RECT
                half2 mask = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
                color *= mask.x * mask.y;
                #endif
                #if UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
    Fallback "TextMeshPro/Mobile/Distance Field"
}
