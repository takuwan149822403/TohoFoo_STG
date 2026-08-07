Shader "Game/BulletDestroyTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment FragmentTint
            #pragma target 2.0
            #pragma multi_compile _ PIXELSNAP_ON
            #include "UnitySprites.cginc"

            fixed4 FragmentTint(v2f IN) : SV_Target
            {
                fixed4 source = SampleSpriteTexture(IN.texcoord);
                fixed intensity = max(source.r, max(source.g, source.b));
                fixed sparkle = saturate((intensity - 0.62) * 2.63);
                fixed3 tint = IN.color.rgb;
                fixed3 tintedGlow = tint * intensity * 1.25;
                fixed3 highlight = sparkle * (1.0 - tint) * 0.72;
                return fixed4(saturate(tintedGlow + highlight), source.a * IN.color.a);
            }
            ENDCG
        }
    }
}
