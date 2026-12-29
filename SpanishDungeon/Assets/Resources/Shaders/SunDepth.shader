// Dibuja solo la profundidad vista desde el sol: con ella PostFx sabe qué trozos de aire están en sombra.
Shader "Hidden/SpanishDungeon/SunDepth"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Entrada { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (Entrada i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return UnityObjectToClipPos(i.v); }
            fixed4 frag () : SV_Target { return 0; }
            ENDCG
        }
    }
}
