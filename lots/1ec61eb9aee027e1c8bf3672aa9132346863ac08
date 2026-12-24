using UnityEditor;
using UnityEditor.SceneManagement;

namespace BlightedHorizon.EditorTools
{
    /// <summary>
    /// Vérification du rendu sans construire le jeu : ouvre l'île et passe en mode Jeu.
    /// Unity -batchmode -force-vulkan -projectPath . -executeMethod BlightedHorizon.EditorTools.PlayCapture.Run -solo -captures &lt;dossier&gt; …
    /// (CaptureAuto ferme l'éditeur après les captures)
    /// </summary>
    public static class PlayCapture
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/BlightedHorizon/Scenes/Ile.unity");
            EditorApplication.isPlaying = true;
        }
    }
}
