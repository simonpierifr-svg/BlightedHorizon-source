using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlightedHorizon
{
    /// <summary>Feuille laissée par quelqu'un sur une planchette : on la lit sur place, elle raconte ce qui est arrivé à l'île.</summary>
    public sealed class Document : MonoBehaviour
    {
        public Recit.Document contenu;
    }

    public sealed class Documents : MonoBehaviour
    {
        static Documents moi;
        static readonly List<Document> tous = new List<Document>();
        static Texture2D page;
        static Material papier, bois, metal;

        CanvasGroup groupe;
        TMP_Text titre, corps, pied;
        Document ouvert;

        public static bool Ouvert => moi != null && moi.ouvert != null;

        public static void Poser(WorldGenerator w)
        {
            if (moi != null) Destroy(moi.gameObject);
            tous.Clear();
            moi = new GameObject("Documents").AddComponent<Documents>();
            foreach (Recit.Document d in Recit.Lire().documents)
            {
                Poi l = null;
                foreach (Poi p in w.Pois) if (p.id == d.lieu) l = p;
                if (l != null) moi.Placer(w, l, d);
            }
        }

        void Placer(WorldGenerator w, Poi l, Recit.Document d)
        {
            // contre un mur ou une caisse, à l'abri du passage : la place libre qui a le plus d'appui autour d'elle
            int h = Mathf.Abs(Animator.StringToHash(d.id));
            Vector3 mieux = Vector3.zero; float note = -1f;
            for (int i = 0; i < 70; i++)
            {
                float a = i * 2.4f + h % 6, r = 3f + l.radius * 0.6f * Mathf.Sqrt(i / 70f);
                Vector3 p = l.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                p.y = Habitants.Sol(p);
                if (p.y < 0.8f || Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.6f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(Habitants.Sol(p + Vector3.right * 0.5f) - p.y) > 0.12f || Mathf.Abs(Habitants.Sol(p + Vector3.forward * 0.5f) - p.y) > 0.12f) continue;
                float s = 1f;
                for (int k = 0; k < 8; k++) if (Physics.Raycast(p + Vector3.up * 0.9f, Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward, 1.7f, ~0, QueryTriggerInteraction.Ignore)) s += k < 1 ? 1f : 0.8f;
                if (s > 4f) s = 1.5f;       // trop enfermé : personne ne le verrait
                if (s > note) { note = s; mieux = p; }
            }
            if (note < 0f) return;
            var go = new GameObject("Document " + d.id);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(mieux, Quaternion.Euler(0f, h % 360, 0f));
            float y = 0f;
            foreach (string id in new[] { "vintage_suitcase__a", "wooden_crate_01", "cardboard_box_01" })
            {
                if (!PropLibrary.Has(id)) continue;
                PropLibrary.SpawnNative(id, mieux, h % 360, go.transform, true);
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) y = Mathf.Max(y, r.bounds.max.y - mieux.y);
                break;
            }
            var f = new GameObject("Feuille");
            f.transform.SetParent(go.transform, false);
            f.transform.localPosition = new Vector3(0.02f, y + 0.004f, 0f);
            f.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            Matieres();
            Boite(f.transform, new Vector3(0f, 0.003f, 0f), new Vector3(0.235f, 0.006f, 0.33f), bois);
            Boite(f.transform, new Vector3(0.002f, 0.0075f, -0.008f), new Vector3(0.21f, 0.003f, 0.297f), papier);
            Boite(f.transform, new Vector3(0f, 0.012f, 0.148f), new Vector3(0.1f, 0.012f, 0.026f), metal);
            var c = f.AddComponent<BoxCollider>();
            c.center = new Vector3(0f, 0.06f, 0f); c.size = new Vector3(0.42f, 0.16f, 0.5f);
            var doc = f.AddComponent<Document>();
            doc.contenu = d;
            tous.Add(doc);
            Physics.SyncTransforms();
        }

        static void Boite(Transform t, Vector3 p, Vector3 s, Material m)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(t, false);
            g.transform.localPosition = p; g.transform.localScale = s;
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        // une page manuscrite vue de loin : lignes d'encre irrégulières, papier jauni, plis
        static void Matieres()
        {
            if (page != null) return;
            const int W = 256, H = 360;
            page = new Texture2D(W, H, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            var px = new Color[W * H];
            var r = new System.Random(5);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.018f, y * 0.018f) * 0.13f + Mathf.PerlinNoise(x * 0.3f, y * 0.3f) * 0.04f;
                    float bord = Mathf.Clamp01(1f - Mathf.Min(Mathf.Min(x, W - x), Mathf.Min(y, H - y)) / 26f) * 0.14f, pli = Mathf.Abs(y - H / 2) < 1 ? 0.12f : 0f;
                    px[y * W + x] = new Color(0.8f, 0.75f, 0.63f) * (1f - n - bord - pli);
                }
            for (int l = 0; l < 19; l++)
            {
                int y0 = H - 40 - l * 16; if (l == 1 || r.NextDouble() < 0.1) continue;
                for (int x = 24, fin = W - 24 - (int)(r.NextDouble() * (l % 5 == 4 ? 130 : 24)); x < fin; x++)
                {
                    if (Mathf.PerlinNoise(x * 0.11f, l * 9f) < 0.3f) continue;     // espaces entre les mots
                    int y = y0 + (int)(Mathf.Sin(x * 1.1f + l) * 2.2f + Mathf.PerlinNoise(x * 0.4f, l) * 4f);
                    for (int e = 0; e < 2; e++) px[(y + e) * W + x] = Color.Lerp(px[(y + e) * W + x], new Color(0.1f, 0.1f, 0.16f), 0.75f);
                }
            }
            page.SetPixels(px); page.Apply();
            papier = Mats.Lit(Color.white, 0.12f); Mats.Albedo(papier, page);
            bois = Mats.Lit(new Color(0.2f, 0.125f, 0.07f), 0.25f);
            metal = Mats.Lit(new Color(0.45f, 0.45f, 0.44f), 0.6f, 0.9f);
        }

        public static string Interagir(Document d)
        {
            if (moi == null) return null;
            if (moi.ouvert == d)
            {
                if (GameInput.Down(Act.Interact) || GameInput.Down(Act.Alt)) moi.Fermer();
                return UI.Key("E") + "  Reposer";
            }
            if (GameInput.Down(Act.Interact)) moi.Lire(d);
            return UI.Key("E") + "  Lire : " + d.contenu.titre;
        }

        void Lire(Document d)
        {
            if (groupe == null) Ecran();
            ouvert = d;
            titre.text = d.contenu.titre;
            corps.text = "<i><size=78%>" + d.contenu.auteur + "</size></i>\n\n" + d.contenu.texte;
            bool neuf = Quetes.Lu(d.contenu.id);
            int n = 0;
            foreach (Recit.Document x in Recit.Lire().documents) if (Quetes.DejaLu(x.id)) n++;
            pied.text = "Document " + n + " sur " + Recit.Lire().documents.Length + (neuf ? "  ·  nouveau" : "");
            if (GameAudio.I != null) GameAudio.I.Play2D("Pickup", 0.4f);
        }

        void Fermer() { ouvert = null; }

        void Update()
        {
            GameManager g = GameManager.I;
            if (ouvert != null && (g == null || g.LocalPlayer == null || (g.LocalPlayer.transform.position - ouvert.transform.position).magnitude > 3.2f || Cinematique.Active)) Fermer();
            if (groupe != null) groupe.alpha = Mathf.MoveTowards(groupe.alpha, ouvert != null ? 1f : 0f, Time.deltaTime * 5f);
        }

        void Ecran()
        {
            var go = new GameObject("Lecture", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 14;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 0.5f;
            groupe = go.AddComponent<CanvasGroup>(); groupe.interactable = groupe.blocksRaycasts = false; groupe.alpha = 0f;
            Vector2 m = new Vector2(0.5f, 0.5f);
            RectTransform f = UI.Panel(go.transform, "Papier", m, m, Vector2.zero, new Vector2(660f, 760f), new Color(0.84f, 0.79f, 0.67f, 0.98f));
            f.pivot = m; f.anchoredPosition = new Vector2(0f, 40f); f.localRotation = Quaternion.Euler(0f, 0f, 0.7f);
            Color encre = new Color(0.12f, 0.11f, 0.13f);
            titre = UI.Label(f, "Titre", "", 38f, encre, new Vector2(48f, -40f), new Vector2(564f, 56f));
            corps = UI.Label(f, "Corps", "", 25f, encre, new Vector2(48f, -104f), new Vector2(564f, 580f));
            corps.textWrappingMode = TextWrappingModes.Normal; corps.lineSpacing = 6f;
            pied = UI.Label(f, "Pied", "", 18f, new Color(0.35f, 0.3f, 0.24f), new Vector2(48f, -706f), new Vector2(564f, 30f));
        }
    }
}
