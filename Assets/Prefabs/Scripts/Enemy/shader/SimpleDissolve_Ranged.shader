Shader "Custom/SimpleDissolve_Ranged"
{
    Properties
    {
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        
        // PBR 질감 속성
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _BumpMap ("Normal Map", 2D) = "bump" {}

        // 디졸브 효과 속성
        _DissolveAmount ("Dissolve Amount", Range(0, 1)) = 0
    }
    SubShader
    {
        // 렌더링 큐와 타입을 투명(Transparent)에 맞게 변경
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200

        CGPROGRAM
        // alpha:fade 를 추가하여 텍스처의 알파(투명도) 채널을 인식하도록 설정
        #pragma surface surf Standard alpha:fade addshadow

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
            // 노이즈 패턴 생성 (디졸브용)
            float noise = frac(sin(dot(IN.uv_MainTex, float2(12.9898, 78.233))) * 43758.5453);

            // 사라지는 정도 조절
            if (noise < _DissolveAmount) discard;

            // 알베도 컬러 및 투명도(Alpha) 적용
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a; // 알베도 텍스처의 투명한 부분을 그대로 투명하게 만듦
            
            // 노말 맵, 메탈릭, 스무스니스 적용
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
     FallBack "Transparent/Cutout/VertexLit"
}