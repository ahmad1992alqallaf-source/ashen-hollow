// Ashen Hollow: the look of the picture. A global post-processing volume built in code: a neutral tone curve (so
// bright skies and spells roll off softly instead of clipping), a gentle bloom on things that really glow, a little
// more contrast and colour, cooler shadows and warmer highlights, and a soft vignette. Lands can tint it (a dungeon
// colder, the ember lands warmer). It follows the "Glow and colour" setting (off on the lowest quality).
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class AHGrade
{
    public static Volume V;
    static VolumeProfile prof; static ColorAdjustments ca; static ShadowsMidtonesHighlights smh; static Bloom bloom; static Vignette vig; static LiftGammaGain lgg;

    public static void Setup(AHGame g)
    {
        if (V == null)
        {
            var go = new GameObject("AH Grade"); Object.DontDestroyOnLoad(go);
            V = go.AddComponent<Volume>(); V.isGlobal = true; V.priority = 50f;
            prof = ScriptableObject.CreateInstance<VolumeProfile>(); V.sharedProfile = prof;
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            bloom = prof.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.5f); bloom.scatter.Override(0.6f); bloom.highQualityFiltering.Override(false);
            ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.12f); ca.contrast.Override(16f); ca.saturation.Override(14f);
            smh = prof.Add<ShadowsMidtonesHighlights>(true);
            lgg = prof.Add<LiftGammaGain>(true); lgg.lift.Override(new Vector4(1f, 1f, 1.02f, -0.02f)); lgg.gamma.Override(new Vector4(1f, 1f, 1f, 0f));   // a touch deeper blacks
            vig = prof.Add<Vignette>(true); vig.intensity.Override(0.24f); vig.smoothness.Override(0.42f); vig.color.Override(new Color(0.05f, 0.03f, 0.06f));
        }
        Mood(AHGame.AreaId);
        V.weight = 1f;
    }

    // a land's own light: cool and dim below ground, warm in the ember lands, crisp in the frost
    static void Mood(string area)
    {
        if (smh == null) return;
        Vector4 sh = new Vector4(0.96f, 0.98f, 1.06f, -0.03f), hi = new Vector4(1.05f, 1.01f, 0.95f, 0.02f);   // cool shadows, warm highlights
        // (gentle now: the strong grade was there to fight a pale film over the ground, which was the ground's fog)
        float sat = 4f, con = 12f, exp = 0.12f;
        // every land its own colour, so a screenshot says where it was taken
        string[] lush = { "meadow", "vale", "silkwood", "mill", "fenwick", "kingsroad", "whitepine", "causeway", "homestead" };
        if (AHDungeon.IsDungeon(area) || area == AHDeep.Area) { sh = new Vector4(0.94f, 0.96f, 1.1f, -0.05f); hi = new Vector4(1.08f, 1f, 0.9f, 0.03f); sat = 6f; con = 20f; exp = 0.25f; }   // cold stone, warm torchlight
        else if (area == "ember" || area == "ashfall") { sh = new Vector4(1f, 0.94f, 0.96f, -0.03f); hi = new Vector4(1.14f, 0.98f, 0.86f, 0.04f); sat = 14f; con = 16f; }        // fire red
        else if (area == "frost" || area == "hc_city") { sh = new Vector4(0.93f, 1f, 1.12f, -0.02f); hi = new Vector4(0.98f, 1.02f, 1.08f, 0.03f); sat = 2f; con = 14f; exp = 0.16f; }   // icy blue
        else if (area == "sands" || area == "scorchwind" || area == "ss_city" || area == "ch_city") { sh = new Vector4(0.98f, 0.97f, 1.04f, -0.02f); hi = new Vector4(1.12f, 1.04f, 0.86f, 0.04f); sat = 12f; con = 14f; exp = 0.14f; }   // golden desert
        else if (area == "mire") { sh = new Vector4(0.94f, 1.03f, 1f, -0.04f); hi = new Vector4(1.02f, 1.04f, 0.94f, 0f); sat = -4f; con = 16f; }   // murky green
        else if (area == "fossil") { sh = new Vector4(0.98f, 0.96f, 1.02f, -0.03f); hi = new Vector4(1.1f, 1.02f, 0.88f, 0.03f); sat = 6f; con = 16f; }   // dusty ochre
        else if (area == "tide" || area == "isle") { hi = new Vector4(1.04f, 1.03f, 0.98f, 0.03f); sat = 16f; con = 12f; }   // bright tropical
        else if (area == AHAbyss.Area) { sh = new Vector4(1f, 0.92f, 1.12f, -0.04f); hi = new Vector4(1.06f, 0.98f, 1.1f, 0.03f); sat = 12f; con = 18f; }   // violet void
        else if (System.Array.IndexOf(lush, area) >= 0) { hi = new Vector4(1.07f, 1.03f, 0.92f, 0.03f); sat = 12f; con = 13f; }   // lush green, warm sun
        smh.shadows.Override(sh); smh.highlights.Override(hi);
        ca.saturation.Override(sat); ca.contrast.Override(con); ca.postExposure.Override(exp);
    }

    // test tools: switch the whole look off and on (to compare)
    public static void Enable(bool on) { if (V != null) V.weight = on ? 1f : 0f; }

    // ambient occlusion (soft contact shadows in creases, under eaves and round feet): a renderer feature added once by
    // Ashen Hollow → Tools: Graphics Upgrade; switched with the quality setting here (it costs too much on the lowest)
    public static void AO(bool on)
    {
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (urp == null) return;
        var f = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var list = f != null ? f.GetValue(urp) as ScriptableRendererData[] : null; if (list == null) return;
        foreach (var d in list) if (d != null) foreach (var rf in d.rendererFeatures) if (rf != null && rf.GetType().Name == "ScreenSpaceAmbientOcclusion") rf.SetActive(on);
    }
}
