using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// Snapshot-only view: it cannot apply hits or mutate an encounter.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHEnemyView : UdonSharpBehaviour
{
    public SLHGame game;
    public int enemyIndex;
    public GameObject model;
    public Transform telegraph;
    public Renderer bodyRenderer;
    public Text label;
    public GameObject solidMarker;
    public GameObject brokenMarker;
    public GameObject[] chapterModels = new GameObject[7];
    public GameObject telegraphLine;
    public GameObject telegraphFan;
    public GameObject telegraphCircle;
    public GameObject telegraphRing;
    public GameObject telegraphCross;
    public LineRenderer rangedTrail;
    private bool wasActive;
    private Material bodyMaterial;
    private int lastCastSerial;
    private float trailUntil;

    private void Start()
    {
        if (bodyRenderer != null) bodyMaterial = bodyRenderer.material;
    }

    private void Update()
    {
        if (game == null || enemyIndex < 0 || enemyIndex > 6) return;
        int e = enemyIndex;
        VRCPlayerApi local = Networking.LocalPlayer;
        bool active = game.enemyActive[e] && Utilities.IsValid(local) && game.FindSlot(local.playerId) >= 0 && game.IsCombat();
        if (model != null) model.SetActive(active);
        if (!active)
        {
            if (telegraph != null) telegraph.gameObject.SetActive(false);
            if (label != null) label.text = "";
            if (solidMarker != null) solidMarker.SetActive(false);
            if (brokenMarker != null) brokenMarker.SetActive(false);
            if (rangedTrail != null) rangedTrail.enabled = false;
            wasActive = false; return;
        }
        transform.position = !wasActive ? game.enemyPositions[e] : Vector3.Lerp(transform.position, game.enemyPositions[e], Mathf.Clamp01(Time.deltaTime * 18));
        Vector3 forward = game.enemyForwards[e]; forward.y = 0;
        if (forward.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(forward);
        wasActive = true;
        for (int c = 0; c < chapterModels.Length; c++) if (chapterModels[c] != null) chapterModels[c].SetActive(c == game.chapter - 1);
        double now = Networking.GetServerTimeInSeconds();
        bool broken = game.enemyBreakUntil[e] > now;
        bool marked = game.enemyMarkedUntil[e] > now;
        bool illusion = game.enemyKinds[e] == 6;
        if (solidMarker != null) solidMarker.SetActive(!illusion);
        if (brokenMarker != null) brokenMarker.SetActive(illusion);
        Color color = broken ? new Color(1f, 0.87f, 0.25f) : marked ? Color.white : illusion ? new Color(0.55f, 0.35f, 0.85f) : RegionColor(game.chapter);
        if (bodyMaterial != null) bodyMaterial.color = color;
        // Tint actual chapter silhouettes as well as the optional common body.
        int modelIndex = game.chapter - 1;
        if (modelIndex >= 0 && modelIndex < chapterModels.Length && chapterModels[modelIndex] != null)
        {
            Renderer silhouette = chapterModels[modelIndex].GetComponent<Renderer>();
            if (silhouette != null) silhouette.material.color = color;
        }
        int shape = game.enemyShapes[e];
        bool casting = shape != 0 && game.enemyCastEnds[e] > now;
        if (telegraph != null)
        {
            telegraph.gameObject.SetActive(casting);
            if (casting)
            {
                telegraph.position = game.enemyOrigins[e] + Vector3.up * 0.04f;
                telegraph.rotation = Quaternion.LookRotation(forward.sqrMagnitude > 0.01f ? forward : Vector3.forward);
            }
        }
        if (telegraphLine != null) telegraphLine.SetActive(casting && (shape == 1 || shape == 7));
        if (telegraphFan != null) telegraphFan.SetActive(casting && shape == 2);
        if (telegraphCircle != null)
        {
            telegraphCircle.SetActive(casting && (shape == 3 || shape == 6));
            if (casting && (shape == 3 || shape == 6))
            {
                telegraphCircle.transform.position = game.enemyAims[e] + Vector3.up * 0.045f;
                float diameter = shape == 6 ? 6.4f : 5f;
                telegraphCircle.transform.localScale = new Vector3(diameter, 0.045f, diameter);
            }
        }
        if (telegraphRing != null) telegraphRing.SetActive(casting && shape == 4);
        // The builder may put both ring and cross under the fan if optional refs
        // are unavailable, but distinct prebuilt shapes are strongly preferred.
        if (telegraphCross != null) telegraphCross.SetActive(casting && shape == 5);
        if (rangedTrail != null)
        {
            if (lastCastSerial != game.enemyCastSerials[e])
            {
                lastCastSerial = game.enemyCastSerials[e]; trailUntil = Time.time + 0.4f;
                rangedTrail.positionCount = 2;
                rangedTrail.SetPosition(0, game.enemyOrigins[e] + Vector3.up * 1.4f);
                rangedTrail.SetPosition(1, game.enemyAims[e] + Vector3.up * 0.1f);
            }
            rangedTrail.enabled = Time.time < trailUntil && game.enemyKinds[e] == 2;
        }
        if (label != null)
        {
            string text = EnemyName() + "　" + Mathf.CeilToInt(game.enemyHealth[e]) + "/" + Mathf.CeilToInt(game.enemyMaxHealth[e]);
            if (illusion) text = "断裂环印 · 虚影";
            else text += "\n架势 " + Mathf.FloorToInt(game.enemyPosture[e]) + (e == 6 ? "/120" : game.enemyKinds[e] == 3 ? "/85" : "/55");
            if (broken) text += "\n◆ 灯核暴露 " + Mathf.CeilToInt((float)(game.enemyBreakUntil[e] - now)) + "秒";
            else if (casting)
            {
                string tell = shape == 1 ? "长条：侧移" : shape == 2 ? "扇形：后退/绕侧" : shape == 3 ? "圆形落点：离开标记" : shape == 4 ? "环波：内圈或缺口安全" : shape == 5 ? "交叉斩：走向四角" : shape == 6 ? "过热区：转移到另一条路" : "单翼假动作 · 安全虚线";
                text += "\n" + tell + " " + Mathf.CeilToInt((float)(game.enemyCastEnds[e] - now));
            }
            if (e == 6 && game.chapter == 7 && game.bossPhase == 3 && game.bossChargeUntil > now)
                text += "\n熄灯冲击 " + Mathf.CeilToInt((float)(game.bossChargeUntil - now)) + "秒";
            label.text = text;
            if (Utilities.IsValid(local))
            {
                Vector3 head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                Vector3 away = label.transform.position - head;
                if (away.sqrMagnitude > 0.01f) label.transform.rotation = Quaternion.LookRotation(away);
            }
        }
    }

    public Color RegionColor(int c)
    {
        if (c == 1) return new Color(0.3f, 0.65f, 0.3f);
        if (c == 2) return new Color(0.75f, 0.65f, 0.4f);
        if (c == 3) return new Color(0.2f, 0.65f, 0.8f);
        if (c == 4) return new Color(0.85f, 0.35f, 0.18f);
        if (c == 5) return new Color(0.55f, 0.4f, 0.8f);
        if (c == 6) return new Color(0.8f, 0.75f, 0.2f);
        return new Color(0.85f, 0.8f, 0.65f);
    }
    public string EnemyName()
    {
        if (enemyIndex == 6)
        {
            if (game.chapter == 1) return "缠根鹿王"; if (game.chapter == 2) return "裂翼石鹫";
            if (game.chapter == 3) return "深铃水母"; if (game.chapter == 4) return "废炉巨匠";
            if (game.chapter == 5) return "无面舞者·完整环印"; if (game.chapter == 6) return "断翼雷使";
            return "最后的守灯人·阶段" + game.bossPhase;
        }
        if (game.enemyKinds[enemyIndex] == 3) return "必经精英 · " + game.ChapterName(game.chapter);
        if (game.enemyKinds[enemyIndex] == 2) return "远程守卫（落点预警）";
        if (game.enemyKinds[enemyIndex] == 1) return "重甲守卫（绕到侧后）";
        return "侵蚀守卫";
    }
}
