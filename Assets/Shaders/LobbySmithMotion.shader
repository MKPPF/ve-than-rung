Shader "TopDownGame/LobbySmithMotion"
{
    Properties
    {
        [PerRendererData] _MainTex("Lobby art", 2D) = "white" {}
        _SmithTorso("Torso position and radii", Vector) = (0, 0, 1, 1)
        _SmithSwing("Torso offset in UV", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _SmithTorso;
            float4 _SmithSwing;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 torso : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings result;
                result.vertex = UnityObjectToClipPos(input.vertex);
                result.uv = input.uv;
                result.color = input.color;
                float2 worldPosition = mul(unity_ObjectToWorld, input.vertex).xy;
                result.torso = (worldPosition - _SmithTorso.xy) / _SmithTorso.zw;
                return result;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Smooth optical deformation only around the painted upper body.
                float influence = 1.0 - smoothstep(0.23, 1.0, dot(input.torso, input.torso));
                return tex2D(_MainTex, input.uv - influence * _SmithSwing.xy) * input.color;
            }
            ENDHLSL
        }
    }
}
