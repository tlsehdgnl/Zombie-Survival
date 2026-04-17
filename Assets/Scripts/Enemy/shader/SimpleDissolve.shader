Shader "Custom/SimpleDissolve_Lit_PBR"
{
    Properties
    {
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        
        // PBR 질감 속성 추가
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _BumpMap ("Normal Map", 2D) = "bump" {}

        _DissolveAmount ("Dissolve Amount", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        // 'Lambert'에서 'Standard'로 변경하여 PBR 조명 모델 사용
        #pragma surface surf Standard addshadow

        sampler2D _MainTex;
        float4 _Color;
        float _DissolveAmount;
        
        // 새로 추가한 속성들을 코드와 연결
        sampler2D _BumpMap;
        half _Metallic;
        half _Glossiness;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap; // 노말맵용 UV 좌표 추가
        };

        // SurfaceOutput을 SurfaceOutputStandard로 변경
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // 노이즈 패턴 생성
            float noise = frac(sin(dot(IN.uv_MainTex, float2(12.9898, 78.233))) * 43758.5453);

            // 사라지는 정도 조절
            if (noise < _DissolveAmount) discard;

            // 원래 색깔 입히기
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            
            // 노말 맵, 메탈릭, 스무스니스 적용
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            
            o.Alpha = c.a;
        }
        ENDCG
    }
     FallBack "Standard" // 그림자 생성을 위한 FallBack도 Standard로 변경
}