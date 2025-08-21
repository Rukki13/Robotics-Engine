// Pcx - Point cloud importer & renderer for Unity
// https://github.com/keijiro/Pcx

Shader "Point Cloud/Point"
{
    Properties
    {
        _Tint("Tint", Color) = (0.5, 0.5, 0.5, 1)
        _PointSize("Point Size", Float) = 0.05
        [Toggle] _Distance("Apply Distance", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" }
        
        Pass
        {
Cull Off

ZTest LEqual

Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
                
            #pragma vertex Vertex
            #pragma fragment Fragment


            #include "UnityCG.cginc"
            #include "Common.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_Position;
                half4 color : COLOR;
                half psize : PSIZE;
            };

            half4 _Tint;
            float4x4 _Transform;
            half _PointSize;

      
            Varyings Vertex(Attributes input)
            {
            
                float4 pos = input.position;
    half4 col = input.color * _Tint;

                Varyings o;
                o.position = UnityObjectToClipPos(pos);
                o.color = col;
        
                o.psize = _PointSize;
                return o;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
    half4 c = input.color * _Tint;
                return c;
            }

            ENDCG
        }
    }
    CustomEditor "Pcx.PointMaterialInspector"
}
