Shader "Hidden/MapAreas"
{
    Properties
    {
    }
    SubShader
    {
        // No culling or depth
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _Buffer;
            int _PointsCount;
            float4 _Points[1000];
            float2 _Offset;
            float2 _Size;
            int _BitValue;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }


            bool GetLineIntersection(float2 p0, float2 direction, float2 p2, float2 p3)
            {
                //return length(p0 - float2(1, 1)) < 1;

                float2 P = p2;
                float2 R = p3 - p2;
                float2 Q = p0;
                float2 S = direction;

                float2 N = float2(S.y, -S.x);
                float t = dot(Q - P, N) / dot(R, N);

                if (t >= 0.0 && t <= 1.0) {
                    return dot((P + R * t) - p0, direction) > 0;
                    //return P + R * t;
                }
                return false;
                //return float2(-1.0);
            }

            float4 frag(v2f i) : SV_Target
            {

                int bufferVal = round(tex2D(_Buffer, i.uv).b * 255);

                int intersectionsCount = 0;
                float2 pos = i.uv * _Size + _Offset;

                
                for (int i = 0; i < _PointsCount; i++) {
                    float2 p0 = _Points[i];
                    float2 p1 = _Points[(i + 1) % _PointsCount];
                    if (GetLineIntersection(pos, float2(0, 1), p0, p1)) {
                        intersectionsCount++;
                    }
                }
                bool inside = intersectionsCount % 2 == 1;


                return  inside && (_BitValue & bufferVal == 0) ? float4(0, 0, _BitValue / 255.0f, 0) : float4(0, 0, 0, 0);

              
            }
            ENDCG
        }


        Pass
        {
                Blend One One


            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;


            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            sampler2D _Area;

            float4 frag(v2f i) : SV_Target
            {


                return tex2D(_Area, i.uv);

            }
            ENDCG
        }
            }
}
