using UnityEngine;

public partial class Tavern {
    void ApplyMobileProfile(int quality){
        bool low=quality==0, high=quality==2;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=high?60:30;
        QualitySettings.pixelLightCount=quality+1;
        QualitySettings.shadows=ShadowQuality.Disable;
        QualitySettings.antiAliasing=high?2:0;
        QualitySettings.anisotropicFiltering=low?AnisotropicFiltering.Disable:AnisotropicFiltering.Enable;
        QualitySettings.lodBias=low?.6f:high?1.25f:1;
        QualitySettings.realtimeReflectionProbes=false;
        cam.allowHDR=false;
        cam.allowMSAA=high;
        cam.farClipPlane=25;
        if(low)Shader.EnableKeyword("MELODY_LOW");else Shader.DisableKeyword("MELODY_LOW");
        if(high)Shader.EnableKeyword("MELODY_HIGH");else Shader.DisableKeyword("MELODY_HIGH");
        // No physics-driven gameplay. Keep four-bone skinning at every level.
        Time.fixedDeltaTime=1f/(high?60:30);
        QualitySettings.skinWeights=SkinWeights.FourBones;
#if DEVELOPMENT_BUILD
        frameCount=0;
        warmup=60;
#endif
    }
#if DEVELOPMENT_BUILD
    readonly float[] intervals=new float[300];
    int frameCount,warmup;
    // Unscaled frame intervals include target frame pacing, CPU and GPU stalls.
    void OnPostRender(){
        if(m.paused||hallPaused||!Application.isFocused){frameCount=0;warmup=60;return;}
        if(warmup>0){warmup--;return;}
        intervals[frameCount++]=1000*Time.unscaledDeltaTime;
        if(frameCount<intervals.Length)return;
        System.Array.Sort(intervals);
        Debug.LogFormat("Melody profile {0}, {1}x{2}, interval ms p50 {3:F2}, p95 {4:F2}, p99 {5:F2}, max {6:F2}",
            m.profile.quality,Screen.width,Screen.height,intervals[149],intervals[284],intervals[296],intervals[299]);
        frameCount=0;
    }
#endif
}
