Shader "Unishape/Vector"
{
    Properties
    {
        [PerRendererData] _MainTex("Texture", 2D) = "white" {}
        [HideInInspector] _Cull("Cull", Float) = 0
        [HideInInspector] _Test("Depth", Float) = 4
        [HideInInspector] _Write("Depth write", Float) = 0
        [HideInInspector] _Src("Source blend", Float) = 5
        [HideInInspector] _Dst("Destination blend", Float) = 10
        [HideInInspector] _Op("Operation", Float) = 0
        [HideInInspector] _Mode("Mode", Float) = 0
        [HideInInspector] _Ref("Stencil reference", Float) = 0
        [HideInInspector] _HDRef("HDRP stencil reference", Float) = 0
        [HideInInspector] _Cmp("Stencil comparison", Float) = 8
        [HideInInspector] _Action("Stencil operation", Float) = 0
    }

    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal": "17.7.0" }
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Name "Vector"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull [_Cull]
            ZTest [_Test]
            ZWrite [_Write]
            Blend [_Src] [_Dst], One OneMinusSrcAlpha
            BlendOp [_Op], Add
            Stencil { Ref [_Ref] ReadMask 15 WriteMask 15 Comp [_Cmp] Pass [_Action] }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShapeVert
            #pragma fragment ShapeFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ US_VOLUME
            #pragma multi_compile_local_fragment _ US_MASK
            #pragma instancing_options maxcount:64 nolightprobe nolightmap
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../Shaders/Vector.hlsl"
            ENDHLSL
        }
    }

    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.high-definition": "17.7.0" }
        Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Name "Vector"
            Tags { "LightMode"="ForwardOnly" }
            Cull [_Cull]
            ZTest [_Test]
            ZWrite [_Write]
            Blend [_Src] [_Dst], One OneMinusSrcAlpha
            BlendOp [_Op], Add
            Stencil { Ref [_HDRef] ReadMask 192 WriteMask 192 Comp [_Cmp] Pass [_Action] }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShapeVert
            #pragma fragment ShapeFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ US_VOLUME
            #pragma multi_compile_local_fragment _ US_MASK
            #pragma instancing_options maxcount:64 nolightprobe nolightmap
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "../../Shaders/Vector.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
