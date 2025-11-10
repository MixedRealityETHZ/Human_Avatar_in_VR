Shader "Custom/DottedBackground"
{
    Properties
    {
        _DotDensity ("Dot Density", Float) = 60
        _DotSize ("Base Dot Size", Float) = 0.2
        _SizeVariation ("Size Variation", Float) = 0.3
        _Speed ("Move Speed", Float) = 0.05
        _Angle ("Move Angle (degrees)", Float) = 45
        _Color ("Dot Color", Color) = (1,1,1,1)
        _StarTex("Star Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Front


        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float _DotDensity;
            float _DotSize;
            float _SizeVariation;
            float _Speed;
            float _Angle;
            float4 _Color;
            TEXTURE2D(_StarTex);
            SAMPLER(sampler_StarTex);

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // Move UVs diagonally over time
                float2 dir = float2(cos(radians(_Angle)), sin(radians(_Angle)));
                float2 uv = IN.uv * _DotDensity + dir * (_Time.y * _Speed);

                // Calculate grid and distance
                float2 grid = frac(uv) - 0.5;
                float dist = length(grid);

                // Variation by grid position (no swirl, just per-dot randomness)
                float2 gridId = floor(uv);
                float variation = frac(sin(dot(gridId, float2(12.9898, 78.233))) * 43758.5453) * _SizeVariation;
                float size = _DotSize + variation;

                // Generate local UV per dot - centered at 0.5, 0.5
                // Use the varied size for UV mapping so stars scale differently
                // Scale up the sampling area to prevent clipping star points
                float2 starUV = (grid / _DotSize) * 0.5 + 0.5;

                // Sample the star texture alpha with extended bounds
                float starAlpha = 0.0;
                if (dist < size * 0.75)
                {
                    starAlpha = SAMPLE_TEXTURE2D(_StarTex, sampler_StarTex, starUV).a;
                }

                // Optional brightness tweak
                float brightness = 0.8 + variation * 0.4;
                float alpha = starAlpha * brightness;

                // Colored stars, transparent background
                return half4(_Color.rgb, alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}