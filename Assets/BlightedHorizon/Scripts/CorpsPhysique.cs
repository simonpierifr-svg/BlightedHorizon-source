using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Corps qui tombe : onze solides reliés par des articulations, fabriqués à la mort puis détruits une fois le corps immobile.
    /// Les solides vivent à côté du squelette (enfants de l'infecté, échelle 1) et les os les suivent : l'échelle du modèle
    /// (millimètres, FitHeight) et les membres réduits à zéro n'entrent donc jamais dans la physique.
    /// Tout est local à chaque ordinateur, rien ne passe par le réseau.
    /// </summary>
    public sealed class CorpsPhysique : MonoBehaviour
    {
        // --- réglages ---
        public static bool Actif = true;
        public static int Max = 10;                 // corps en mouvement à la fois ; au-delà, animation de mort
        public static float Portee = 60f;           // plus loin de la caméra : animation de mort
        public static float Duree = 6f;             // figé après ce temps (10 s s'il tombe encore)
        const float VitesseMax = 12f;
        const int Couche = 2;                       // « Ignore Raycast » : les appuis au sol des joueurs, soldats et véhicules l'ignorent déjà

        /// Nombre de corps en mouvement.
        public static int EnCours { get; private set; }

        const int Bassin = 0, Torse = 1, Tete = 2, BrasG = 3, AvantBrasG = 4, BrasD = 5, AvantBrasD = 6, CuisseG = 7, JambeG = 8, CuisseD = 9, JambeD = 10, N = 11;
        static readonly int[] Parent = { -1, 0, 1, 1, 3, 1, 5, 0, 7, 0, 9 };
        static readonly float[] Masses = { 20f, 22f, 5.5f, 2.3f, 1.8f, 2.3f, 1.8f, 8.5f, 4.7f, 8.5f, 4.7f };   // environ 82 kg pour 1,75 m
        static readonly Collider[] proches = new Collider[96];

        readonly Transform[] os = new Transform[N];
        readonly Rigidbody[] solides = new Rigidbody[N];
        readonly Quaternion[] decalage = new Quaternion[N];
        readonly Vector3[] posAvant = new Vector3[N], posApres = new Vector3[N];
        readonly Quaternion[] rotAvant = new Quaternion[N], rotApres = new Quaternion[N];
        readonly Vector3[] posDepart = new Vector3[N];
        readonly Quaternion[] rotDepart = new Quaternion[N];
        readonly List<Collider> formes = new List<Collider>(N + 2);
        readonly HashSet<Collider> vus = new HashSet<Collider>();
        readonly List<Collider> vivants = new List<Collider>(8);
        SkinnedMeshRenderer peau;
        Bounds bornesDepart;
        float k, age, calme, scrute;
        bool auDessusDuSol, compte;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparer()
        {
            EnCours = 0;
            // deux corps empilés, ou un corps et une douille, ne se poussent pas : c'est là que les articulations s'affolent
            Physics.IgnoreLayerCollision(Couche, Couche, true);
            Physics.IgnoreLayerCollision(Couche, 8, true);   // petits décors que les joueurs traversent aussi
        }

        /// Fabrique le corps, ou rend null (trop de corps, trop loin, squelette incomplet) : l'appelant garde alors l'animation.
        public static CorpsPhysique Creer(CharacterRig rig, Transform racine, Vector3 vitesse)
        {
            if (!Actif || EnCours >= Max || rig == null || racine == null || rig.skin == null) return null;
            Camera cam = Camera.main;
            if (cam != null && (cam.transform.position - racine.position).sqrMagnitude > Portee * Portee) return null;
            Transform cuisseG = Os(rig.hips, "LeftUpLeg", "UpperLeg.L"), cuisseD = Os(rig.hips, "RightUpLeg", "UpperLeg.R");
            Transform jambeG = Os(cuisseG, "LeftLeg", "LowerLeg.L"), jambeD = Os(cuisseD, "RightLeg", "LowerLeg.R");
            Transform piedG = Os(jambeG, "LeftFoot", "Foot.L"), piedD = Os(jambeD, "RightFoot", "Foot.R");
            if (piedG == null || piedD == null || !Sous(rig.torso, rig.hips) || !Sous(rig.head, rig.torso) || !Sous(rig.armL, rig.torso) || !Sous(rig.armR, rig.torso)
                || !Sous(rig.foreArmL, rig.armL) || !Sous(rig.foreArmR, rig.armR)) return null;

            var go = new GameObject("Corps physique");
            go.transform.SetParent(racine, false);
            var c = go.AddComponent<CorpsPhysique>();
            c.os[Bassin] = rig.hips; c.os[Torse] = rig.torso; c.os[Tete] = rig.head;
            c.os[BrasG] = rig.armL; c.os[AvantBrasG] = rig.foreArmL; c.os[BrasD] = rig.armR; c.os[AvantBrasD] = rig.foreArmR;
            c.os[CuisseG] = cuisseG; c.os[JambeG] = jambeG; c.os[CuisseD] = cuisseD; c.os[JambeD] = jambeD;
            c.peau = rig.skin; c.bornesDepart = rig.skin.localBounds;
            c.Batir(rig, piedG, piedD, Vector3.ClampMagnitude(vitesse, 8f));
            EnCours++; c.compte = true;
            return c;
        }

        static bool Sous(Transform a, Transform b) => a != null && b != null && a != b && a.IsChildOf(b);

        /// Premier os sous « de » dont le nom contient l'un des deux, l'os le plus proche du haut d'abord.
        static Transform Os(Transform de, string a, string b)
        {
            if (de == null) return null;
            for (int i = 0; i < de.childCount; i++)
            {
                Transform t = de.GetChild(i);
                if (t.name.Contains(a) || t.name == b) return t;
            }
            return null;
        }

        void Batir(CharacterRig rig, Transform piedG, Transform piedD, Vector3 vitesse)
        {
            Transform r = rig.transform;
            Vector3 droite = r.right, avant = r.forward, haut = r.up, bas = -haut;
            Vector3 hanches = os[Bassin].position, poitrine = os[Torse].position, crane = os[Tete].position;
            Vector3 cou = rig.neck != null ? rig.neck.position : Vector3.Lerp(poitrine, crane, 0.85f);
            // taille réelle : jambe, buste et cou mis bout à bout font environ 1,5 m sur un corps de 1,75 m
            float taille = (crane - poitrine).magnitude + (poitrine - hanches).magnitude + (os[CuisseG].position - os[JambeG].position).magnitude + (os[JambeG].position - piedG.position).magnitude;
            k = Mathf.Clamp(taille / 1.5f, 0.6f, 1.6f);

            float l = (poitrine - hanches).magnitude;
            Boite(Bassin, poitrine - hanches, avant, new Vector3(0.3f * k, 0.2f * k, l + 0.05f * k), l * 0.5f - 0.05f * k);
            l = (cou - poitrine).magnitude;
            Boite(Torse, cou - poitrine, avant, new Vector3(0.34f * k, 0.22f * k, l), l * 0.5f);
            if (!rig.IsSevered(os[Tete]))
            {
                Rigidbody t = Solide(Tete, crane - cou, avant);
                var s = t.gameObject.AddComponent<SphereCollider>();
                s.radius = 0.1f * k; s.center = new Vector3(0f, 0f, 0.1f * k);
                formes.Add(s);
            }
            Bras(rig, BrasG, AvantBrasG, avant);
            Bras(rig, BrasD, AvantBrasD, avant);
            Jambe(CuisseG, JambeG, piedG, avant);
            Jambe(CuisseD, JambeD, piedD, avant);

            // --- articulations : les limites partent de la pose au moment de la mort. Sens de « twist » : positif = le membre part vers l'avant.
            float penche = Avance(poitrine - hanches, haut, droite);   // buste déjà penché vers l'avant (> 0)
            Relier(Torse, droite, avant, -50f + penche, 20f + penche, 20f, 20f);
            Relier(Tete, droite, avant, -45f, 35f, 28f, 40f);
            Epaule(BrasG, droite, avant, bas);
            Epaule(BrasD, droite, avant, bas);
            Charniere(AvantBrasG, BrasG, -droite, avant, haut, 140f);
            Charniere(AvantBrasD, BrasD, -droite, avant, haut, 140f);
            Hanche(CuisseG, JambeG, droite, avant, bas);
            Hanche(CuisseD, JambeD, droite, avant, bas);
            Charniere(JambeG, CuisseG, droite, avant, haut, 135f);
            Charniere(JambeD, CuisseD, droite, avant, haut, 135f);

            for (int i = 0; i < N; i++)
            {
                posDepart[i] = os[i].localPosition; rotDepart[i] = os[i].localRotation;
                if (solides[i] == null) continue;
                solides[i].linearVelocity = vitesse;
                posAvant[i] = posApres[i] = solides[i].transform.position;
                rotAvant[i] = rotApres[i] = solides[i].transform.rotation;
            }
            GameManager gm = GameManager.I;
            auDessusDuSol = gm != null && gm.world != null && hanches.y > gm.world.HeightAt(hanches.x, hanches.z) - 0.2f;
            Ecarter();
        }

        Rigidbody Solide(int i, Vector3 axe, Vector3 dos)
        {
            var go = new GameObject(os[i].name);
            go.layer = Couche;
            Quaternion q = axe.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(axe, dos) : os[i].rotation;
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(os[i].position, q);
            decalage[i] = Quaternion.Inverse(q) * os[i].rotation;
            var b = go.AddComponent<Rigidbody>();
            b.mass = Masses[i] * k * k * k;
            b.linearDamping = 0.08f; b.angularDamping = 0.8f;
            b.maxAngularVelocity = 14f; b.maxLinearVelocity = VitesseMax;
            b.maxDepenetrationVelocity = 1.5f;      // un pied un peu enfoncé au départ ne fait pas sauter le corps
            b.solverIterations = 14; b.solverVelocityIterations = 4;
            b.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            solides[i] = b;
            return b;
        }

        void Boite(int i, Vector3 axe, Vector3 dos, Vector3 dim, float centre)
        {
            var b = Solide(i, axe, dos).gameObject.AddComponent<BoxCollider>();
            b.size = dim; b.center = new Vector3(0f, 0f, centre);
            formes.Add(b);
        }

        void Capsule(GameObject go, float rayon, float longueur)
        {
            var c = go.AddComponent<CapsuleCollider>();
            c.direction = 2; c.radius = rayon; c.height = Mathf.Max(longueur, rayon * 2f); c.center = new Vector3(0f, 0f, longueur * 0.5f);
            formes.Add(c);
        }

        void Bras(CharacterRig rig, int bras, int avantBras, Vector3 dos)
        {
            if (rig.IsSevered(os[bras])) return;
            Vector3 v = os[avantBras].position - os[bras].position;
            Capsule(Solide(bras, v, dos).gameObject, 0.052f * k, v.magnitude);
            if (rig.IsSevered(os[avantBras])) return;
            Vector3 w = os[avantBras].childCount > 0 ? os[avantBras].GetChild(0).position - os[avantBras].position : v;
            Capsule(Solide(avantBras, w, dos).gameObject, 0.042f * k, w.magnitude + 0.14f * k);   // main comprise
        }

        void Jambe(int cuisse, int jambe, Transform pied, Vector3 dos)
        {
            Vector3 v = os[jambe].position - os[cuisse].position, w = pied.position - os[jambe].position;
            Capsule(Solide(cuisse, v, dos).gameObject, 0.075f * k, v.magnitude);
            Rigidbody b = Solide(jambe, w, dos);
            Capsule(b.gameObject, 0.05f * k, w.magnitude + 0.02f * k);
            Transform bout = Os(pied, "Toe", "Toe");
            if (bout == null) return;
            var go = new GameObject("Pied"); go.layer = Couche;
            Vector3 u = bout.position + Vector3.up * 0.03f * k - pied.position;
            go.transform.SetParent(b.transform, false);
            go.transform.SetPositionAndRotation(pied.position, Quaternion.LookRotation(u.sqrMagnitude > 1e-6f ? u : dos, Vector3.up));
            Capsule(go, 0.038f * k, u.magnitude + 0.06f * k);
        }

        /// Angle dont « v » est parti vers l'avant depuis « repos », vu de côté.
        static float Avance(Vector3 v, Vector3 repos, Vector3 droite)
        {
            Vector3 p = Vector3.ProjectOnPlane(v, droite);
            if (p.sqrMagnitude < 1e-6f) return 0f;
            float a = Vector3.SignedAngle(repos, p, droite);
            // tourner autour de la droite envoie le haut vers l'avant et le bas vers l'arrière
            return Vector3.Dot(repos, Vector3.up) > 0f ? a : -a;
        }

        void Epaule(int bras, Vector3 droite, Vector3 avant, Vector3 bas)
        {
            if (solides[bras] == null) return;
            float a = Avance(solides[bras].transform.forward, bas, droite);
            Relier(bras, droite, avant, -55f - a, 150f - a, 70f, 35f);
        }

        void Hanche(int cuisse, int jambe, Vector3 droite, Vector3 avant, Vector3 bas)
        {
            float a = Avance(os[jambe].position - os[cuisse].position, bas, droite);
            Relier(cuisse, droite, avant, -22f - a, 95f - a, 30f, 15f);
        }

        /// Coude ou genou : ne plie que dans un sens. « axe » sert quand le membre est presque tendu.
        void Charniere(int i, int parent, Vector3 axe, Vector3 avant, Vector3 haut, float plieMax)
        {
            if (solides[i] == null || solides[parent] == null) return;
            Vector3 u = solides[parent].transform.forward, v = solides[i].transform.forward;
            Vector3 repli = Vector3.ProjectOnPlane(axe, u);
            repli = repli.sqrMagnitude > 0.04f ? repli.normalized : Vector3.Cross(u, Mathf.Abs(Vector3.Dot(u, avant)) < 0.8f ? avant : haut).normalized;
            float plie = Vector3.SignedAngle(u, v, repli);
            Vector3 x = Vector3.Cross(u, v);
            if (Vector3.Angle(u, v) > 15f && Vector3.Dot(x.normalized, repli) > 0.3f) { repli = x.normalized; plie = Vector3.Angle(u, v); }
            Relier(i, repli, u, -(plieMax - plie), plie, 5f, 5f);
        }

        void Relier(int i, Vector3 axe, Vector3 balance, float mini, float maxi, float cone1, float cone2)
        {
            if (solides[i] == null) return;
            Rigidbody p = solides[Parent[i]];
            var j = solides[i].gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = p;
            j.anchor = Vector3.zero;
            j.axis = solides[i].transform.InverseTransformDirection(axe);
            j.swingAxis = solides[i].transform.InverseTransformDirection(Vector3.ProjectOnPlane(balance, axe).normalized);
            j.lowTwistLimit = new SoftJointLimit { limit = Mathf.Clamp(mini, -170f, -4f) };
            j.highTwistLimit = new SoftJointLimit { limit = Mathf.Clamp(maxi, 4f, 170f) };
            j.swing1Limit = new SoftJointLimit { limit = cone1 };
            j.swing2Limit = new SoftJointLimit { limit = cone2 };
            j.enableProjection = true; j.projectionDistance = 0.05f; j.projectionAngle = 20f;
            j.enablePreprocessing = false;
        }

        /// Coup reçu : « elan » est la vitesse donnée au corps (m/s), une part de plus va au solide touché.
        public void Elan(Vector3 point, Vector3 elan)
        {
            float f = elan.magnitude;
            if (f < 0.01f || float.IsNaN(f)) return;
            if (f > VitesseMax) { elan *= VitesseMax / f; f = VitesseMax; }
            bool souffle = f > 4.5f;                // explosion : tout le corps part, en tournant
            int touche = -1; float d = float.MaxValue, masse = 0f;
            for (int i = 0; i < N; i++)
            {
                if (solides[i] == null) continue;
                masse += solides[i].mass;
                float e = (solides[i].worldCenterOfMass - point).sqrMagnitude;
                if (e < d) { d = e; touche = i; }
            }
            for (int i = 0; i < N; i++)
            {
                if (solides[i] == null) continue;
                solides[i].AddForce(elan * (souffle ? Random.Range(0.75f, 1f) : 0.55f), ForceMode.VelocityChange);
                if (souffle) solides[i].AddTorque(Random.insideUnitSphere * 3f, ForceMode.VelocityChange);
            }
            if (!souffle && touche >= 0)
            {
                float m = solides[touche].mass;
                Vector3 centre = solides[touche].worldCenterOfMass;
                solides[touche].AddForceAtPosition(elan / f * Mathf.Min(masse * f * 0.45f, m * 5f), centre + Vector3.ClampMagnitude(point - centre, 0.12f * k), ForceMode.Impulse);
            }
            calme = 0f;
        }

        /// Membre arraché en cours de chute : son solide et ceux qui en dépendent disparaissent.
        public void Retirer(Transform o)
        {
            for (int i = Tete; i < CuisseG; i++)
            {
                if (solides[i] == null || (os[i] != o && !(Parent[i] >= Tete && os[Parent[i]] == o))) continue;
                Liberer(solides[i].transform);
                Destroy(solides[i].gameObject);
                solides[i] = null;
            }
        }

        void FixedUpdate()
        {
            age += Time.fixedDeltaTime;
            float vite = 0f, tourne = 0f;
            for (int i = 0; i < N; i++)
            {
                if (solides[i] == null) continue;
                Vector3 p = solides[i].position;
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) { age = 999f; return; }
                posAvant[i] = posApres[i]; rotAvant[i] = rotApres[i];
                posApres[i] = p; rotApres[i] = solides[i].rotation;
                vite = Mathf.Max(vite, solides[i].linearVelocity.sqrMagnitude);
                tourne = Mathf.Max(tourne, solides[i].angularVelocity.sqrMagnitude);
                if (age > Duree - 2f) { solides[i].linearDamping = 1.5f; solides[i].angularDamping = 5f; }   // s'apaise avant d'être figé
            }
            calme = vite < 0.02f && tourne < 0.3f ? calme + Time.fixedDeltaTime : 0f;
            scrute -= Time.fixedDeltaTime;
            if (scrute <= 0f) { scrute = 0.12f; Ecarter(); Sol(); }
        }

        /// Joueurs, infectés vivants, soldats, animaux et véhicules passent au travers du corps.
        void Ecarter()
        {
            int n = Physics.OverlapSphereNonAlloc(solides[Bassin].position, 4.5f * k, proches, ~((1 << Couche) | (1 << 1) | (1 << 8)), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = proches[i];
                proches[i] = null;
                if (!vus.Add(c)) continue;
                if (c is CharacterController || c.attachedRigidbody != null || c.GetComponentInParent<Vehicle>() != null || c.GetComponentInParent<Infected>() != null
                    || c.GetComponentInParent<Soldier>() != null || c.GetComponentInParent<Animal>() != null || c.GetComponentInParent<PlayerController>() != null) vivants.Add(c);
            }
            // redit à chaque passage : couper puis rallumer un collisionneur efface l'exception
            for (int i = vivants.Count - 1; i >= 0; i--)
            {
                Collider v = vivants[i];
                if (v == null) { vivants.RemoveAt(i); continue; }
                if (!v.enabled || !v.gameObject.activeInHierarchy) continue;
                for (int j = 0; j < formes.Count; j++) if (formes[j] != null) Physics.IgnoreCollision(formes[j], v, true);
            }
        }

        /// Filet de sécurité : un corps passé sous le terrain est remonté ; dans l'eau il est freiné.
        void Sol()
        {
            GameManager gm = GameManager.I;
            if (gm == null || gm.world == null) return;
            Vector3 p = solides[Bassin].position;
            if (p.y < -0.3f && age < Duree - 2f)
                for (int i = 0; i < N; i++) if (solides[i] != null) solides[i].linearDamping = 3f;
            if (!auDessusDuSol) return;
            float manque = gm.world.HeightAt(p.x, p.z) - p.y;
            if (manque < 0.35f) return;
            for (int i = 0; i < N; i++)
            {
                if (solides[i] == null) continue;
                solides[i].position += Vector3.up * (manque + 0.2f * k);
                solides[i].linearVelocity = Vector3.zero;
            }
        }

        /// Pose les os sur les solides. Faux quand le corps est figé : les os gardent leur dernière pose et la physique disparaît.
        public bool Appliquer()
        {
            float a = Mathf.Clamp01((Time.time - Time.fixedTime) / Mathf.Max(Time.fixedDeltaTime, 0.0001f));
            Transform repere = peau.rootBone != null ? peau.rootBone : peau.transform;
            os[Bassin].position = Vector3.Lerp(posAvant[Bassin], posApres[Bassin], a);
            for (int i = 0; i < N; i++)
                if (solides[i] != null) os[i].rotation = Quaternion.Slerp(rotAvant[i], rotApres[i], a) * decalage[i];
            // zone visible : elle suit le corps, sinon il s'efface dès que son point de départ sort de l'écran
            var b = new Bounds(repere.InverseTransformPoint(os[Bassin].position), Vector3.zero);
            for (int i = 1; i < N; i++) b.Encapsulate(repere.InverseTransformPoint(os[i].position));
            b.Expand(1.1f * k / Mathf.Max(Mathf.Abs(repere.lossyScale.x), 1e-6f));
            peau.localBounds = b;
            bool tombe = age < Duree + 4f && solides[Bassin].linearVelocity.y < -1.5f;
            if ((age > 0.8f && calme > 0.6f) || (age > Duree && !tombe))
            {
                Finir();
                return false;
            }
            return true;
        }

        /// Une charge ou une flèche plantée dans le corps ne disparaît pas avec lui : la mèche continue.
        void Liberer(Transform de)
        {
            Transform hote = os[0] != null ? os[0] : transform.parent;
            foreach (var t in de.GetComponentsInChildren<Thrown>()) t.transform.SetParent(hote, true);
            foreach (var p in de.GetComponentsInChildren<Projectile>()) p.transform.SetParent(hote, true);
        }

        /// Retire la physique ; les os restent où ils sont.
        public void Finir()
        {
            Decompter();
            Liberer(transform);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        /// Rend au squelette sa pose d'avant la chute (réapparition).
        public void Annuler()
        {
            for (int i = 0; i < N; i++) if (os[i] != null) { os[i].localPosition = posDepart[i]; os[i].localRotation = rotDepart[i]; }
            if (peau != null) peau.localBounds = bornesDepart;
            Finir();
        }

        void Decompter()
        {
            if (compte) { compte = false; EnCours = Mathf.Max(0, EnCours - 1); }
        }

        void OnDestroy() => Decompter();
    }
}
