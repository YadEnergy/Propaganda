Shader "ProjectTruth/UI/Subtle CRT Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _TintColor ("Tint", Color) = (0.12, 0.18, 0.15, 1)
        _BaseOpacity ("Base Opacity", Range(0, 0.1)) = 0.008
        _ScanlineStrength ("Scanline Strength", Range(0, 0.15)) = 0.035
        _ScanlineSpacing ("Scanline Spacing", Range(1, 8)) = 3
        _NoiseStrength ("Noise Strength", Range(0, 0.08)) = 0.012
        _NoiseScale ("Noise Pixel Size", Range(1, 8)) = 2
        _NoiseSpeed ("Noise Speed", Range(0, 30)) = 12
        _VignetteStrength ("Vignette Strength", Range(0, 0.3)) = 0.11
        _VignetteStart ("Vignette Start", Range(0, 1)) = 0.45
        _VignetteEnd ("Vignette End", Range(0, 1)) = 0.78
        _FlickerStrength ("Flicker Strength", Range(0, 0.04)) = 0.006
        _FlickerSpeed ("Flicker Speed", Range(0, 20)) = 6.5

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "SubtleCRT"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
            };

            float4 _TintColor;
            float _BaseOpacity;
            float _ScanlineStrength;
            float _ScanlineSpacing;
            float _NoiseStrength;
            float _NoiseScale;
            float _NoiseSpeed;
            float _VignetteStrength;
            float _VignetteStart;
            float _VignetteEnd;
            float _FlickerStrength;
            float _FlickerSpeed;

            v2f vert(appdata_t input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.texcoord = input.texcoord;
                output.color = input.color;
                return output;
            }

            float Hash21(float2 value)
            {
                value = frac(value * float2(123.34, 456.21));
                value += dot(value, value + 45.32);
                return frac(value.x * value.y);
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 pixel = input.texcoord * _ScreenParams.xy;

                float scanPhase = 6.2831853 * pixel.y / max(_ScanlineSpacing, 1.0);
                float scanline = pow(saturate(0.5 + 0.5 * sin(scanPhase)), 8.0);

                float noiseFrame = floor(_Time.y * _NoiseSpeed);
                float noise = Hash21(floor(pixel / max(_NoiseScale, 1.0)) + noiseFrame);

                float2 centered = (input.texcoord - 0.5) * float2(1.0, 1.55);
                float vignetteDistance = length(centered);
                float vignette = smoothstep(_VignetteStart, _VignetteEnd, vignetteDistance);

                float flicker = 0.5 + 0.5 * sin(_Time.y * _FlickerSpeed + sin(_Time.y * 1.73));
                float opacity = _BaseOpacity;
                opacity += scanline * _ScanlineStrength;
                opacity += noise * _NoiseStrength;
                opacity += vignette * _VignetteStrength;
                opacity += flicker * _FlickerStrength;

                return fixed4(_TintColor.rgb * input.color.rgb, saturate(opacity) * input.color.a);
            }
            ENDCG
        }
    }
}
