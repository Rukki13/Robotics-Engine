Shader "TruPhysics/FuturisticPointCloud"
{
    // Procedural point-cloud shader. Driven by Graphics.RenderPrimitives:
    //   - positions live in a StructuredBuffer (local space), 1 float3 per point;
    //   - the quad for each point is built from SV_VertexID (6 verts/point), so there
    //     is no vertex or index buffer to upload;
    //   - local->world is applied here via _ObjectToWorld, not on the CPU.
    Properties
    {
        [Header(Color Gradient)]
        _NearColor      ("Near Color", Color)        = (0.20, 1.00, 0.95, 1.0) // electric cyan
        _FarColor       ("Far Color", Color)         = (0.35, 0.10, 0.85, 1.0) // deep violet
        _ColorRange     ("Color Distance Range", Float) = 6.0

        [Header(Scan Sweep)]
        _ScanColor      ("Scan Color", Color)        = (0.85, 1.00, 1.00, 1.0)
        _ScanSpeed      ("Scan Speed", Float)        = 1.2
        _ScanWidth      ("Scan Band Width", Range(0.01, 1.0)) = 0.12
        _ScanFrequency  ("Scan Spatial Frequency", Float) = 0.35
        _ScanBoost      ("Scan Brightness Boost", Float) = 3.0

        [Header(Sparkle)]
        _TwinkleSpeed   ("Twinkle Speed", Float)     = 4.0
        _TwinkleAmount  ("Twinkle Amount", Range(0,1)) = 0.35

        [Header(Appearance)]
        _PointSize      ("Point Size (world metres)", Range(0.002, 0.5)) = 0.035
        _SoftEdge       ("Dot Soft Edge", Range(0.01, 1.0)) = 0.35
        _Brightness     ("Overall Brightness", Float) = 1.6
        _FadeDistance   ("Far Fade Distance", Float)  = 12.0
    }

    SubShader
    {
        Tags
        {
            "RenderType"     = "Transparent"
            "Queue"          = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector"= "True"
        }

        Pass
        {
            Name "FuturisticPoints"
            // Additive glow — looks great against dark scenes and stacks for density.
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // StructuredBuffer in the vertex stage needs SM 4.5 (DX11/12, Vulkan, Metal).
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            StructuredBuffer<float3> _Positions; // point centres, local space
            float4x4 _ObjectToWorld;

            CBUFFER_START(UnityPerMaterial)
                half4  _NearColor;
                half4  _FarColor;
                float  _ColorRange;
                half4  _ScanColor;
                float  _ScanSpeed;
                float  _ScanWidth;
                float  _ScanFrequency;
                float  _ScanBoost;
                float  _TwinkleSpeed;
                float  _TwinkleAmount;
                float  _PointSize;
                float  _SoftEdge;
                float  _Brightness;
                float  _FadeDistance;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR0;
                float2 uv         : TEXCOORD0; // billboard corner in [-1,1], for round mask
            };

            // Two triangles -> one quad. Cull Off, so winding doesn't matter.
            static const float2 kCorners[6] =
            {
                float2(-1, -1), float2( 1, -1), float2(-1,  1),
                float2(-1,  1), float2( 1, -1), float2( 1,  1)
            };

            // Cheap hash for per-point variation (stable across frames per position).
            float hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            Varyings vert(uint vertexID : SV_VertexID)
            {
                Varyings OUT = (Varyings)0;

                uint pointIndex = vertexID / 6u;
                uint cornerId   = vertexID % 6u;
                float2 corner   = kCorners[cornerId];

                float3 localPos = _Positions[pointIndex];
                float3 centerWS = mul(_ObjectToWorld, float4(localPos, 1.0)).xyz;

                // --- Billboard: offset along the camera's world-space axes ---
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up    = UNITY_MATRIX_V[1].xyz;
                float  half_ = _PointSize * 0.5;
                float3 posWS = centerWS + (right * corner.x + up * corner.y) * half_;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = corner;

                float t = _Time.y;

                // --- Depth gradient: near vs far from the camera ---
                float camDist = distance(centerWS, _WorldSpaceCameraPos);
                float grad    = saturate(camDist / max(_ColorRange, 0.0001));
                half3 baseCol = lerp(_NearColor.rgb, _FarColor.rgb, grad);

                // --- Sweeping scan band along world height ---
                float wave    = frac(centerWS.y * _ScanFrequency - t * _ScanSpeed);
                float band    = abs(wave - 0.5) * 2.0;        // 0 at crest, 1 at trough
                float scan    = smoothstep(_ScanWidth, 0.0, band) * _ScanBoost;
                half3 litCol  = baseCol + _ScanColor.rgb * scan;

                // --- Per-point twinkle ---
                float seed    = hash13(floor(centerWS * 50.0));
                float tw      = 0.5 + 0.5 * sin(t * _TwinkleSpeed + seed * 6.2831853);
                float twinkle = lerp(1.0, tw, _TwinkleAmount);

                // --- Distance fade (alpha) ---
                float fade    = saturate(1.0 - camDist / max(_FadeDistance, 0.0001));

                OUT.color = half4(litCol * _Brightness * twinkle, fade);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Round, soft-edged dot with a hot glowing core.
                float r = length(IN.uv);                     // 0 at centre, 1 at edge
                clip(1.0 - r);                               // discard outside the circle
                float mask = 1.0 - smoothstep(1.0 - _SoftEdge, 1.0, r);
                float core = saturate(1.0 - r);
                float glow = core * core;

                half3 rgb   = IN.color.rgb * (0.4 + glow);   // brighter towards the centre
                half  alpha = IN.color.a * mask;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
