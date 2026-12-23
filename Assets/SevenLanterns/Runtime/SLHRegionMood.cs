using UdonSharp;
using UnityEngine;

// Local-only atmosphere. It follows the authority's chapter and eases the sky, fog and
// sun toward that region's palette. Nothing here is synchronized or affects play.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHRegionMood : UdonSharpBehaviour
{
    public SLHGame game;
    public Material skybox;
    public Light sun;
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

    private void Start()
    {
        Snap(0);
    }

    private void Update()
    {
        if (game == null) return;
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
}
