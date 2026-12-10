Shader "TopDownGame/Hero Technique Mesh"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            struct Attributes { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float3 surface : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.surface = float3(input.position.xy, input.uv.x);
                return output;
            }

            float Grain(float2 position)
            {
                return frac(sin(dot(floor(position), float2(127.1, 311.7))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = input.color;
                if (input.surface.z > 0.5)
                {
                    float2 rockPosition = input.surface.xy;
                    float grain = 0.34 * Grain(rockPosition * 34.0) + 0.66 * Grain(rockPosition * float2(10.0, 17.0));
                    float seams = smoothstep(0.14, 0.26, abs(frac((rockPosition.y - rockPosition.x * 0.36) * 7.0) - 0.5));
                    color.rgb *= 0.74 + grain * 0.30 + seams * 0.12;
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = GammaToLinearSpace(color.rgb);
                #endif
                return color;
            }
            ENDHLSL
        }
    }
}
