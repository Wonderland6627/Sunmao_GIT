Shader "Custom/StandardTransparent"
{
	Properties
	{
		_Color ("Color", Color) = (1,1,1,1)
		_MainTex ("Albedo (RGB)", 2D) = "white" {}
		_Glossiness ("Smoothness", Range(0,1)) = 0.5
		_Metallic ("Metallic", Range(0,1)) = 0.0
		_Alpha ("Alpha", Range(0,1)) = 1.0
	}

	SubShader
	{
		Tags 
		{ 
			"RenderType"="Transparent" 
			"Queue"="Transparent"
			"IgnoreProjector"="True"
		}
		LOD 200

		CGPROGRAM
		// 使用物理光照模型，启用阴影和透明度
		#pragma surface surf Standard alpha:fade fullforwardshadows
		#pragma target 3.0

		// 兼容Windows和WebGL平台
		#pragma multi_compile_fog
		#pragma multi_compile_fwdbase

		sampler2D _MainTex;

		struct Input
		{
			float2 uv_MainTex;
		};

		half _Glossiness;
		half _Metallic;
		fixed4 _Color;
		half _Alpha;

		void surf (Input IN, inout SurfaceOutputStandard o)
		{
			// 采样主贴图
			fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
			
			// 设置输出颜色
			o.Albedo = c.rgb;
			
			// 设置金属度和光滑度
			o.Metallic = _Metallic;
			o.Smoothness = _Glossiness;
			
			// 设置透明度：使用贴图的alpha通道和_Color的alpha通道，以及_Alpha参数
			o.Alpha = c.a * _Alpha;
		}
		ENDCG
	}
	
	// 降级shader，用于不支持Standard shader的平台
	FallBack "Transparent/Diffuse"
}
