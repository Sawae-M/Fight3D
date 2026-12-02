using System.Collections.Generic;
using LitMotion;
using UnityEngine;

namespace Fight3D
{
    /// <summary>
    /// 技・スキルごとの演出(見た目だけ)。何の技を出したかが分かるように、技ごとに形を変え、
    /// キャラごとに色を分ける(カゲツ = 紫、ゴウガ = 琥珀色)。プレイの邪魔にならないよう、薄く・短く。
    ///
    /// | 技             | 出る演出                                         |
    /// | 影穿ち         | 前へ伸びる細い紫の光の筋                         |
    /// | 三日月払い     | 体のまわりに広がる三日月形の弧                   |
    /// | 仮面解放       | 足元から広がる赤い輪と、頭の赤い光               |
    /// | 冥月斬         | 光の柱(ウルトの合図)+ 前へ伸びる筋 + 大きな弧 |
    /// | 冥月斬・連斬   | 一太刀ごとに小さな弧                             |
    /// | 岩砕き         | こぶしを落とした所から広がる琥珀色の輪           |
    /// | 剛腕引き       | 前へ伸びる太い琥珀色の筋                         |
    /// | 受け止め       | 構えている間、体を包む薄い光 / 反撃で白い光      |
    /// | 大地崩し       | 光の柱(ウルトの合図)+ 前へ伸びる筋 + 輪       |
    ///
    /// キャラ(FighterController)の状態を毎フレーム見て、技が始まった瞬間と、当たり始める瞬間に出す。
    /// 見た目だけの数値なので、Tuning.cs ではなくこのファイルの上にまとめている。すべて [仮]。
    /// </summary>
    public class MoveFx : MonoBehaviour
    {
        // ---- 色 ----
        static readonly Color KagetsuColor = new Color(0.65f, 0.4f, 1f, 0.55f);   // カゲツ: 紫
        static readonly Color KamenColor = new Color(1f, 0.2f, 0.25f, 0.6f);      // 仮面解放: 赤
        static readonly Color GougaColor = new Color(1f, 0.65f, 0.25f, 0.55f);    // ゴウガ: 琥珀色
        static readonly Color CounterColor = new Color(1f, 0.95f, 0.8f, 0.7f);    // 受け止めの反撃: 白っぽい金

        const float ChestHeight = 1.15f;  // 筋や弧を出す高さ(m)

        FighterController fighter;
        int lastSerial = -1;          // 最後に見た技の番号
        string moveName;              // 今の技の名前
        bool activeShown;             // 今の技の「当たり始め」の演出を出したか
        int nextScriptedHit;          // 連続攻撃の、次に演出を出すヒットの番号
        GameObject aura;              // 受け止めの構えの光(出ていなければ null)
        Material auraMat;

        /// <summary>キャラに付ける</summary>
        public static MoveFx Attach(FighterController fighter)
        {
            var fx = fighter.gameObject.AddComponent<MoveFx>();
            fx.fighter = fighter;
            return fx;
        }

        /// <summary>毎フレームの最後に呼ばれる。技の始まり・当たり始めを見つけて演出を出す</summary>
        void LateUpdate()
        {
            if (fighter == null) return;
            var move = fighter.CurrentMove;
            if (move == null)
            {
                SetAura(false);
                moveName = null;
                return;
            }

            if (fighter.MoveSerial != lastSerial || move.Name != moveName)
            {
                lastSerial = fighter.MoveSerial;
                moveName = move.Name;
                activeShown = false;
                nextScriptedHit = 0;
                OnMoveStart(moveName);
            }

            if (!activeShown && fighter.AttackFrameNow > fighter.CurrentStartup)
            {
                activeShown = true;
                OnMoveActive(moveName);
            }

            // 連続攻撃(ウルトの後半): 一撃ごとに小さな弧
            if (move.ScriptedHits != null && nextScriptedHit < move.ScriptedHits.Length &&
                fighter.AttackFrameNow >= move.ScriptedHits[nextScriptedHit].Frame)
            {
                bool last = nextScriptedHit == move.ScriptedHits.Length - 1;
                bool flip = nextScriptedHit % 2 == 1;
                Arc(last ? 140f : 90f, last ? 1.6f : 1.2f, flip, last ? 0.2f : 0.12f, ThemeColor);
                nextScriptedHit++;
            }

            SetAura(moveName == "受け止め");
        }

        Color ThemeColor => fighter.Kit is GougaSkills ? GougaColor : KagetsuColor;

        /// <summary>技が始まった瞬間の演出</summary>
        void OnMoveStart(string name)
        {
            switch (name)
            {
                case "冥月斬":
                case "大地崩し":
                    Pillar(ThemeColor);  // ウルトの合図
                    break;
                case "仮面解放":
                    GroundRing(transform.position, 0.3f, 1.6f, 0.35f, KamenColor);
                    HitFx.Spark(transform.position + Vector3.up * 1.8f, KamenColor, 1.2f);
                    break;
                case "受け止め・反撃":
                    HitFx.Spark(Chest + transform.forward * 0.4f, CounterColor, 1.5f);
                    break;
            }
        }

        /// <summary>技が当たり始める瞬間の演出</summary>
        void OnMoveActive(string name)
        {
            switch (name)
            {
                case "影穿ち":
                case "影穿ち(3)":
                    Streak(3.5f, name == "影穿ち(3)" ? 0.12f : 0.08f, 0.15f, KagetsuColor);
                    break;
                case "三日月払い":
                    Arc(120f, 2.5f, false, 0.22f, KagetsuColor);
                    break;
                case "冥月斬":
                    Streak(2.5f, 0.14f, 0.2f, KagetsuColor);
                    Arc(170f, 1.8f, false, 0.22f, KagetsuColor);
                    break;
                case "岩砕き":
                    GroundRing(transform.position + transform.forward * 0.9f, 0.2f, 1.3f, 0.3f, GougaColor);
                    break;
                case "剛腕引き":
                    Streak(4f, 0.16f, 0.18f, GougaColor);
                    break;
                case "大地崩し":
                    Streak(2.5f, 0.18f, 0.2f, GougaColor);
                    GroundRing(transform.position + transform.forward * 0.8f, 0.3f, 1.4f, 0.3f, GougaColor);
                    break;
            }
        }

        Vector3 Chest => transform.position + Vector3.up * ChestHeight;

        // ================================================================
        //  演出の形
        // ================================================================

        /// <summary>前へ伸びる光の筋(突き・つかみ・踏み込み)</summary>
        void Streak(float length, float width, float time, Color color)
        {
            var mat = HitFx.NewFxMaterial(color);
            if (mat == null) return;
            var go = HitFx.MakeFxPart(PrimitiveType.Cube, null, mat);
            Vector3 dir = transform.forward;
            Vector3 start = Chest + dir * 0.3f;
            go.transform.rotation = Quaternion.LookRotation(dir);
            LMotion.Create(0f, 1f, time)
                .WithEase(Ease.OutCubic)
                .WithOnComplete(() => { Object.Destroy(go); Object.Destroy(mat); })
                .Bind(go.transform, (k, t) =>
                {
                    if (t == null) return;
                    float len = length * Mathf.Min(1f, k * 1.8f);  // すっと伸びる
                    t.position = start + dir * (len * 0.5f);
                    t.localScale = new Vector3(width * (1f - k * 0.7f), width * 0.25f, Mathf.Max(0.01f, len));
                    mat.color = new Color(color.r, color.g, color.b, color.a * (1f - k));
                })
                .AddTo(go);
        }

        /// <summary>体のまわりに広がる弧(なぎ払い・斬り)。flip で左右の向きを変える</summary>
        void Arc(float degrees, float radius, bool flip, float time, Color color)
        {
            var mat = HitFx.NewFxMaterial(color);
            if (mat == null) return;
            var go = new GameObject("ArcFx");
            go.AddComponent<MeshFilter>().sharedMesh = ArcMesh(degrees, 0.18f);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.position = Chest;
            // 少し傾けて、斬った向きが分かるようにする
            go.transform.rotation = Quaternion.LookRotation(transform.forward) * Quaternion.Euler(0f, 0f, flip ? -18f : 18f);
            LMotion.Create(0f, 1f, time)
                .WithEase(Ease.OutCubic)
                .WithOnComplete(() => { Object.Destroy(go); Object.Destroy(mat); })
                .Bind(go.transform, (k, t) =>
                {
                    if (t == null) return;
                    t.localScale = Vector3.one * (radius * (0.55f + 0.45f * k));
                    mat.color = new Color(color.r, color.g, color.b, color.a * (1f - k * k));
                })
                .AddTo(go);
        }

        /// <summary>地面に広がる輪(地面を叩く・気を放つ)</summary>
        void GroundRing(Vector3 center, float fromRadius, float toRadius, float time, Color color)
        {
            var mat = HitFx.NewFxMaterial(color);
            if (mat == null) return;
            var go = new GameObject("RingFx");
            go.AddComponent<MeshFilter>().sharedMesh = ArcMesh(360f, 0.12f);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.position = new Vector3(center.x, 0.04f, center.z);
            LMotion.Create(0f, 1f, time)
                .WithEase(Ease.OutCubic)
                .WithOnComplete(() => { Object.Destroy(go); Object.Destroy(mat); })
                .Bind(go.transform, (k, t) =>
                {
                    if (t == null) return;
                    t.localScale = Vector3.one * Mathf.Lerp(fromRadius, toRadius, k);
                    mat.color = new Color(color.r, color.g, color.b, color.a * (1f - k));
                })
                .AddTo(go);
        }

        /// <summary>キャラを包む光の柱(ウルトを出した合図)</summary>
        void Pillar(Color color)
        {
            var mat = HitFx.NewFxMaterial(color);
            if (mat == null) return;
            var go = HitFx.MakeFxPart(PrimitiveType.Cylinder, transform, mat);
            const float height = 2.6f, time = 0.35f;
            go.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            LMotion.Create(0f, 1f, time)
                .WithEase(Ease.OutQuad)
                .WithOnComplete(() => { Object.Destroy(go); Object.Destroy(mat); })
                .Bind(go.transform, (k, t) =>
                {
                    if (t == null) return;
                    float w = Mathf.Lerp(0.3f, 1.1f, k);
                    t.localScale = new Vector3(w, height * 0.5f, w);
                    mat.color = new Color(color.r, color.g, color.b, color.a * 0.6f * (1f - k));
                })
                .AddTo(go);
        }

        /// <summary>受け止めの構えの間、体を薄い光で包む</summary>
        void SetAura(bool on)
        {
            if (on && aura == null)
            {
                auraMat = HitFx.NewFxMaterial(new Color(GougaColor.r, GougaColor.g, GougaColor.b, 0.18f));
                if (auraMat == null) return;
                aura = HitFx.MakeFxPart(PrimitiveType.Sphere, transform, auraMat);
                aura.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                aura.transform.localScale = new Vector3(1.5f, 2.3f, 1.5f);
            }
            else if (!on && aura != null)
            {
                Destroy(aura);
                Destroy(auraMat);
                aura = null;
            }
            if (aura != null)
            {
                float pulse = 0.12f + 0.08f * Mathf.Sin(Time.time * 18f);  // 細かく脈打つ
                auraMat.color = new Color(GougaColor.r, GougaColor.g, GougaColor.b, pulse);
            }
        }

        /// <summary>消えるときに、出しっぱなしの光を片付ける</summary>
        void OnDestroy()
        {
            if (aura != null) Destroy(aura);
            if (auraMat != null) Destroy(auraMat);
        }

        // ================================================================
        //  弧の形(半径 1 の平たい帯。前 = +Z を中心に左右へ広がる)
        // ================================================================
        static readonly Dictionary<int, Mesh> arcCache = new Dictionary<int, Mesh>();

        /// <summary>degrees 度の弧の帯のメッシュ(半径 1、帯の幅 width)。両端は薄くなる(頂点の色)</summary>
        static Mesh ArcMesh(float degrees, float width)
        {
            int key = Mathf.RoundToInt(degrees * 10f) * 1000 + Mathf.RoundToInt(width * 100f);
            if (arcCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int seg = Mathf.Max(8, Mathf.RoundToInt(degrees / 6f));
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            bool full = degrees >= 359f;
            for (int i = 0; i <= seg; i++)
            {
                float t = (float)i / seg;
                float a = Mathf.Deg2Rad * (-degrees * 0.5f + degrees * t);
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float fade = full ? 1f : Mathf.Sin(t * Mathf.PI);  // 両端は消えていく
                verts.Add(dir * (1f - width));
                verts.Add(dir);
                colors.Add(new Color(1f, 1f, 1f, fade * 0.4f));  // 内側は薄く
                colors.Add(new Color(1f, 1f, 1f, fade));
                if (i < seg)
                {
                    int v = i * 2;
                    tris.AddRange(new[] { v, v + 1, v + 2, v + 1, v + 3, v + 2 });
                }
            }
            var mesh = new Mesh { name = "ArcFx" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            arcCache[key] = mesh;
            return mesh;
        }
    }
}
