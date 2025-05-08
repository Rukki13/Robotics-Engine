Shader "Hidden/OutlineCombine"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {

        // No culling or depth
        Cull Off ZWrite Off ZTest Always
			Blend SrcAlpha OneMinusSrcAlpha


        Pass
        {

            CGPROGRAM
        #pragma target 4.0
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

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            fixed4 frag (v2f i) : SV_Target
            {

                if(tex2D(_MainTex, i.uv).r > 0){
                    float2 coords = i.uv * _MainTex_TexelSize.zw;
                    if(coords.x < 2 || coords.x >=_MainTex_TexelSize.z -2 || coords.y < 2 || coords.y >=_MainTex_TexelSize.w -2){
                        return float4(1,0.5,0,1);

                    }else{
                        return float4(0,0,0,0);
                    }

                }else{
                    float s = 0;
                   
                    for (float x = -3; x <= 3; x++){
                        for (float y = -3; y <= 3; y++){
                            float mask = tex2D(_MainTex, (i.uv * _MainTex_TexelSize.zw + float2(x,y))/ _MainTex_TexelSize.zw).r;
                            if(mask > 0){
                                s = max(s, ((4.5-length(float2(x,y)))/ 3) * mask);
                            }
                        }
                    }

                    return float4(1,0.5,0,s);
                }
            }
            ENDCG
        }
    }
}
