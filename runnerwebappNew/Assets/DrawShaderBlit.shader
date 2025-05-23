Shader "Hidden/DrawShaderBlit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            float _Value;
            float4 _Color;
            int _DrawChannel;
            int _DrawBit;
            sampler2D _MainTex;
            float2 _Pos;
            float2 _Pos2;
            float _Radius;
            float2 _Dim;


            float sdCapsuleSegment(float2 p, float2 a, float2 b, float r)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = saturate(dot(pa, ba) / dot(ba, ba));
                float2 closest = a + h * ba;
                return length(p - closest) - r;
            }
            
            fixed4 frag (v2f i) : SV_Target
            {
                float4 col = tex2D(_MainTex, i.uv);

                int2 id = _Dim * i.uv;
                if (all(id.xy < _Dim.xy)) {

                    if(sdCapsuleSegment((id.xy + 0.5f), _Pos, _Pos2, _Radius) <= 0){
                            col.rgb = _Value;

                    //}
                    //
                    //if (length((id.xy + 0.5f) - _Pos) < _Radius) {
                        //if (_DrawChannel == 0) {
                        //    col.r = _Value;
                        //} else if(_DrawChannel == 2) {
                        //    uint srcBits = col.b * 255;
                        //    uint destBits = 0;
                        //
                        //    if (_Value > 0.5f) {
                        //        destBits = srcBits | (uint)_DrawBit;
                        //    }
                        //    else {
                        //        destBits = srcBits & ~(uint)_DrawBit;
                        //    }
                        //   
                        //    col.b = destBits / 255.0f;
                        //}
                    }
                }
                return col;
            }
            ENDCG
        }
    }
}
