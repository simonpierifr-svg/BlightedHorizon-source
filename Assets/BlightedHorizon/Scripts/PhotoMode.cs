using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	// Photo 8K (F11) : l'image est rendue plusieurs fois à la définition de l'écran, décalée à chaque fois d'une
	// fraction de pixel, puis les pixels sont entrelacés. Une carte de 8 Go n'a donc jamais à tenir une image 8K
	// complète en mémoire vidéo, et il n'y a ni tuiles ni raccords visibles. Maj + F11 : sans les mains.
	public class PhotoMode : MonoBehaviour
	{
		public const int TargetWidth = 7680;
		private const int FramesPerShift = 3;
		private const int WarmUp = 8;

		public static bool Busy { get; private set; }

		public static string LastPath { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Install()
		{
			GameObject go = new GameObject("Photo 8K");
			DontDestroyOnLoad(go);
			go.AddComponent<PhotoMode>();
		}

		private void Update()
		{
			Keyboard k = Keyboard.current;
			if (!Busy && k != null && k[Key.F11].wasPressedThisFrame && GameManager.I != null && GameManager.I.LocalPlayer != null)
			{
				StartCoroutine(Shoot(TargetWidth, k.shiftKey.isPressed, null));
			}
		}

		public static string Folder()
		{
			string root = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
			if (string.IsNullOrEmpty(root))
			{
				root = Application.persistentDataPath;
			}
			return Path.Combine(root, "Blighted Horizon");
		}

		public IEnumerator Shoot(int target, bool hideHands, string file)
		{
			Camera cam = Camera.main;
			if (Busy || cam == null)
			{
				yield break;
			}
			Busy = true;
			int w = Screen.width;
			int h = Screen.height;
			int n = PhotoGrid.Passes(w, target);
			float oldScale = Time.timeScale;
			CursorLockMode oldLock = Cursor.lockState;
			HDAdditionalCameraData hd = cam.GetComponent<HDAdditionalCameraData>();
			bool oldDyn = hd != null && hd.allowDynamicResolution;
			float oldBias = (hd != null) ? hd.materialMipBias : 0f;
			HDAdditionalCameraData.AntialiasingMode oldAa = (hd != null) ? hd.antialiasing : HDAdditionalCameraData.AntialiasingMode.None;
			Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
			bool[] shown = new bool[canvases.Length];
			ViewModel hands = hideHands ? FindFirstObjectByType<ViewModel>() : null;
			string error = null;
			Color32[] image = null;
			// le monde s'arrête et la souris ne tourne plus la caméra pendant la pose
			Time.timeScale = 0f;
			Cursor.lockState = CursorLockMode.None;
			for (int i = 0; i < canvases.Length; i++)
			{
				shown[i] = canvases[i].enabled;
				canvases[i].enabled = false;
			}
			if (hands != null)
			{
				hands.gameObject.SetActive(value: false);
			}
			if (hd != null)
			{
				hd.allowDynamicResolution = false;
				hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
				hd.materialMipBias = oldBias - Mathf.Log(n, 2f);
			}
			try
			{
				image = new Color32[w * n * h * n];
			}
			catch (OutOfMemoryException)
			{
				error = "mémoire insuffisante";
			}
			for (int f = 0; f < WarmUp && error == null; f++)
			{
				yield return null;
			}
			for (int b = 0; b < n && error == null; b++)
			{
				for (int a = 0; a < n && error == null; a++)
				{
					if (cam == null)
					{
						error = "partie quittée pendant la pose";
						break;
					}
					cam.ResetProjectionMatrix();
					Matrix4x4 p = cam.projectionMatrix;
					p.m02 += 2f * PhotoGrid.Shift(a, n) / w;
					p.m12 += 2f * PhotoGrid.Shift(b, n) / h;
					cam.projectionMatrix = p;
					for (int f = 0; f < FramesPerShift; f++)
					{
						yield return null;
					}
					yield return new WaitForEndOfFrame();
					Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
					if (shot == null || shot.width != w || shot.height != h)
					{
						error = "définition de l'écran modifiée pendant la pose";
					}
					else
					{
						Color32[] px = shot.GetPixels32();
						for (int y = 0; y < h; y++)
						{
							int row = (y * n + b) * w * n + a;
							int src = y * w;
							for (int x = 0; x < w; x++)
							{
								image[row + x * n] = px[src + x];
							}
						}
					}
					if (shot != null)
					{
						Destroy(shot);
					}
				}
			}
			if (cam != null)
			{
				cam.ResetProjectionMatrix();
			}
			if (hd != null)
			{
				hd.allowDynamicResolution = oldDyn;
				hd.antialiasing = oldAa;
				hd.materialMipBias = oldBias;
			}
			if (hands != null)
			{
				hands.gameObject.SetActive(value: true);
			}
			for (int i = 0; i < canvases.Length; i++)
			{
				if (canvases[i] != null)
				{
					canvases[i].enabled = shown[i];
				}
			}
			Time.timeScale = oldScale;
			Cursor.lockState = oldLock;
			if (error == null)
			{
				Notice("Photo prise, enregistrement…");
				string path = file ?? Path.Combine(Folder(), "Photo " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png");
				// compression hors du fil principal : le jeu reprend tout de suite
				Task write = Task.Run(delegate
				{
					for (int i = 0; i < image.Length; i++)
					{
						image[i].a = 255;
					}
					Directory.CreateDirectory(Path.GetDirectoryName(path));
					File.WriteAllBytes(path, ImageConversion.EncodeArrayToPNG(image, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, (uint)(w * n), (uint)(h * n)));
				});
				while (!write.IsCompleted)
				{
					yield return null;
				}
				if (write.IsFaulted)
				{
					error = write.Exception.GetBaseException().Message;
				}
				else
				{
					LastPath = path;
					Notice("Photo " + w * n + " × " + h * n + " enregistrée dans Images / Blighted Horizon");
				}
			}
			if (error != null)
			{
				Debug.LogWarning("Photo 8K : " + error);
				Notice("Photo impossible : " + error);
			}
			Busy = false;
		}

		private static void Notice(string msg)
		{
			if (GameHud.I != null)
			{
				GameHud.I.Toast(msg);
			}
		}
	}
}
