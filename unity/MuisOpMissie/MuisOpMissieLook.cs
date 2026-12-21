// Muis op Missie in Unity: het beeld. Nabewerking (gloed, kleur, vignet), gladde randen en echte spiegeling op glanzende dingen.
// Hoort bij MuisOpMissieSpel.cs (zelfde klasse). Gebruikt de Universal Render Pipeline van het project.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class MuisOpMissieSpel
{
    Volume lookVol;
    void SetupLookURP()
    {
        if (GraphicsSettings.currentRenderPipeline == null || cam == null) return;
        cam.allowHDR = true; cam.allowMSAA = true;
        var cd = cam.GetUniversalAdditionalCameraData();
        if (cd != null) { cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.antialiasingQuality = AntialiasingQuality.High; cd.renderShadows = true; }
        var go = new GameObject("Beeld"); go.transform.SetParent(transform, false); lookVol = go.AddComponent<Volume>(); lookVol.isGlobal = true; lookVol.priority = 50f;
        var pr = ScriptableObject.CreateInstance<VolumeProfile>(); lookVol.profile = pr;
        var tm = pr.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
        var bl = pr.Add<Bloom>(true); bl.threshold.Override(0.95f); bl.intensity.Override(0.45f); bl.scatter.Override(0.68f);
        var ca = pr.Add<ColorAdjustments>(true); ca.postExposure.Override(0.25f); ca.contrast.Override(12f); ca.saturation.Override(12f);
        var vg = pr.Add<Vignette>(true); vg.intensity.Override(0.24f); vg.smoothness.Override(0.45f);
    }
}
