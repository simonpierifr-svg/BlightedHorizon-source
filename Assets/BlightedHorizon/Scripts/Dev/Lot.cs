using System;
using UnityEngine;

namespace BlightedHorizon
{
    /// Essais : « -lot fichier » donne la priorité aux ressources d'un lot (AssetBundle) sur celles du jeu. Sans l'option, équivaut à Resources.Load.
    public static class Lot
    {
        static AssetBundle lot; static bool cherche;

        public static T Charger<T>(string chemin) where T : UnityEngine.Object
        {
            if (!cherche)
            {
                cherche = true;
                string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-lot");
                if (i >= 0 && i + 1 < a.Length) { lot = AssetBundle.LoadFromFile(a[i + 1]); Debug.Log("LOT " + (lot != null ? string.Join(" ", lot.GetAllAssetNames()) : "illisible")); }
            }
            if (lot != null) { string n = (chemin + "|" + typeof(T).Name).ToLowerInvariant(); if (lot.Contains(n)) return lot.LoadAsset<T>(n); }
            return Resources.Load<T>(chemin);
        }
    }
}
