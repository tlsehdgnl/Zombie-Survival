Shader "Custom/ZombieGirl_Cutout_Dissolve"
{
    Properties
    {
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        
        // 투명도를 잘라낼 기준점 (이 수치 조절로 찢어진 옷자락 디테일 변경 가능)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5 
        
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _BumpMap ("Normal Map", 2D) = "bump" {}

        _DissolveAmount ("Dissolve Amount", Range(0, 1)) = 0
    }
    SubShader
    {
        // 렌더링 방식을 투명(Transparent)이 아닌 Cutout(AlphaTest)으로 변경
        Tags { "Queue"="AlphaTest" "IgnoreProjector"="True" "RenderType"="TransparentCutout" }
        LOD 200

        CGPROGRAM
        // alphatest:_Cutoff를 사용해 깊이(Z-Depth)가 꼬이는 현상 방지
        #pragma surface surf Standard alphatest:_Cutoff addshadow

        sampler2D _MainTex;
        float4 _Color;
        float _DissolveAmount;
        
        sampler2D _BumpMap;
        half _Metallic;
        half _Glossiness;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float noise = frac(sin(dot(IN.uv_MainTex, float2(12.9898, 78.233))) * 43758.5453);

            if (noise < _DissolveAmount) discard;

            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a; 
            
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/VertexLit"
}