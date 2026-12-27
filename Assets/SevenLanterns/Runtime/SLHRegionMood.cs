using UdonSharp;
using UnityEngine;

// Local-only atmosphere. It follows the authority's chapter and eases the sky, fog and
// sun toward that region's palette, and shows each chapter's boundary lamp burning for as long
// as someone in the party has lit it. Nothing here is synchronized or affects play.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHRegionMood : UdonSharpBehaviour
{
    public SLHGame game;
    public Material skybox;
    public Light sun;
    // Each chapter's boundary lamp two ways: its cold crystal, and its flame with the halo, the embers and the pool of
    // light about it. One of the two stands at a time (LightLamps).
    public GameObject[] unlitLamps = new GameObject[7];
    public GameObject[] litLamps = new GameObject[7];
    public Color[] top = new Color[8];
    public Color[] horizon = new Color[8];
    public Color[] bottom = new Color[8];
    public Color[] ridgeNear = new Color[8];
    public Color[] ridgeFar = new Color[8];
    public Color[] fog = new Color[8];
    public Color[] ambientSky = new Color[8];
    public Color[] ambientGround = new Color[8];
    public Color[] sunColor = new Color[8];
    public float[] fogDensity = new float[8];
    public float[] sunIntensity = new float[8];
    private int shown = -1;
    private float blend = 1f;
    private Color currentTop, currentHorizon, currentBottom, currentRidgeNear, currentRidgeFar;
    private Color currentFog, currentSky, currentGround, currentSun;
    private float currentDensity, currentIntensity;
    private float nextLamps;

    private void Start()
    {
        Snap(0);
        LightLamps();
    }

    private void Update()
    {
        if (game == null) return;
        LightLamps();
        int target = game.chapter;
        if (target < 0 || target > 7) target = 0;
        if (target != shown)
        {
            shown = target;
            blend = 0f;
        }
        if (blend >= 1f) return;
        blend = Mathf.Min(1f, blend + Time.deltaTime * 0.8f);
        if (blend >= 1f) { Snap(target); return; }
        float ease = Mathf.Clamp01(Time.deltaTime * 2.2f);
        currentTop = Color.Lerp(currentTop, top[target], ease);
        currentHorizon = Color.Lerp(currentHorizon, horizon[target], ease);
        currentBottom = Color.Lerp(currentBottom, bottom[target], ease);
        currentRidgeNear = Color.Lerp(currentRidgeNear, ridgeNear[target], ease);
        currentRidgeFar = Color.Lerp(currentRidgeFar, ridgeFar[target], ease);
        currentFog = Color.Lerp(currentFog, fog[target], ease);
        currentSky = Color.Lerp(currentSky, ambientSky[target], ease);
        currentGround = Color.Lerp(currentGround, ambientGround[target], ease);
        currentSun = Color.Lerp(currentSun, sunColor[target], ease);
        currentDensity = Mathf.Lerp(currentDensity, fogDensity[target], ease);
        currentIntensity = Mathf.Lerp(currentIntensity, sunIntensity[target], ease);
        Apply();
    }

    private void Snap(int index)
    {
        shown = index;
        blend = 1f;
        currentTop = top[index];
        currentHorizon = horizon[index];
        currentBottom = bottom[index];
        currentRidgeNear = ridgeNear[index];
        currentRidgeFar = ridgeFar[index];
        currentFog = fog[index];
        currentSky = ambientSky[index];
        currentGround = ambientGround[index];
        currentSun = sunColor[index];
        currentDensity = fogDensity[index];
        currentIntensity = sunIntensity[index];
        Apply();
    }

    private void Apply()
    {
        RenderSettings.fogColor = currentFog;
        RenderSettings.fogDensity = currentDensity;
        RenderSettings.ambientSkyColor = currentSky;
        RenderSettings.ambientGroundColor = currentGround;
        RenderSettings.ambientEquatorColor = Color.Lerp(currentSky, currentGround, 0.5f);
        if (skybox != null)
        {
            skybox.SetColor("_Top", currentTop);
            skybox.SetColor("_Horizon", currentHorizon);
            skybox.SetColor("_Bottom", currentBottom);
            skybox.SetColor("_RidgeNear", currentRidgeNear);
            skybox.SetColor("_RidgeFar", currentRidgeFar);
        }
        if (sun != null)
        {
            sun.color = currentSun;
            sun.intensity = currentIntensity;
        }
    }

    // A lamp burns once someone in the party has lit it, and goes on burning for this visit whoever else comes: the
    // authority keeps each traveller's cleared chapters, and the one lit in the chapter the party stands in is lit
    // from the moment it is repaired. Before, a repaired lamp looked exactly the cold one (2026-12-26). Looked at
    // four times a second, which is often enough for a lamp.
    public bool LampLit(int chapter)
    {
        if (game == null || chapter < 1 || chapter > 7) return false;
        int c = chapter - 1;
        if (game.lampLit && game.chapter == chapter) return true;
        for (int s = 0; s < 4 && game.clearMasks != null && s < game.clearMasks.Length; s++)
            if ((game.clearMasks[s] & (1 << c)) != 0) return true;
        return false;
    }

    private void LightLamps()
    {
        if (game == null || litLamps == null || Time.time < nextLamps) return;
        nextLamps = Time.time + 0.25f;
        for (int c = 0; c < 7 && c < litLamps.Length; c++)
        {
            bool lit = LampLit(c + 1);
            if (litLamps[c] != null && litLamps[c].activeSelf != lit) litLamps[c].SetActive(lit);
            if (unlitLamps != null && c < unlitLamps.Length && unlitLamps[c] != null && unlitLamps[c].activeSelf == lit) unlitLamps[c].SetActive(!lit);
        }
    }
}
