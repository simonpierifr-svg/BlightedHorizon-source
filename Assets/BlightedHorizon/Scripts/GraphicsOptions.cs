using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class GraphicsOptions : MonoBehaviour
	{
		public static readonly string[] QualityNames = new string[5] { "BASSE", "MOYENNE", "ÉLEVÉE", "ULTRA", "ÉPIQUE 4K" };

		public static readonly string[] ScaleNames = new string[4] { "NATIVE (100 %)", "QUALITÉ (67 %)", "ÉQUILIBRÉE (58 %)", "PERFORMANCE (50 %)" };

		// même découpage que les modes DLSS / FSR 2 (Qualité 1/1,5, Équilibré 1/1,7, Performance 1/2)
		private static readonly float[] ScalePct = new float[4] { 100f, 67f, 58f, 50f };

		// UnityEngine.NVIDIA.DLSSQuality : DLAA 4, MaximumQuality 2, Balanced 1, MaximumPerformance 0
		private static readonly uint[] DlssModes = new uint[4] { 4u, 2u, 1u, 0u };

		/// <summary>Nom de la technique de mise à l'échelle réellement disponible sur cette machine.</summary>
		public static string UpscalerName => HDDynamicResolutionPlatformCapabilities.DLSSDetected ? "DLSS" : (HDDynamicResolutionPlatformCapabilities.FSR2Detected ? "FSR 2" : "STP");

		public static readonly int[] FpsCaps = new int[6] { 30, 60, 90, 120, 144, 0 };

		public static readonly float[] Distances = new float[4] { 0.5f, 0.75f, 1f, 1.4f };

		public int quality = 2;

		public int scale = 1;

		public int fps = 1;

		public int distance = 2;

		public bool vsync;

		public float fov = 70f;

		public float sensitivity = 0.11f;

		public float volume = 1f;

		public float brightness;

		public bool motionBlur;

		// gouttes de pluie sur l'image (rue de Harlow)
		public bool lensDrops = true;

		public bool headBob = true;

		// ray tracing (voir RayTracingBoot) : 0 non, 1 reflets, 2 reflets et lumière indirecte
		public int rayTracing;

		private TMP_Text rtLabel;

		private TMP_Text arcLabel;

		private TMP_Text styleLabel;

		private TMP_Text volLabel;

		private TMP_Text briLabel;

		private TMP_Text mbLabel;

		private TMP_Text gouLabel;

		private TMP_Text hbLabel;

		private TMP_Text invLabel;

		private TMP_Text rumLabel;

		private TMP_Text fsLabel;

		private TMP_Text modeLabel;

		private Volume overrides;

		private Volume menuBlur;

		private VolumeProfile profile;

		private Canvas canvas;

		private GameObject root;

		private GameObject optionsPanel;

		private TMP_Text qLabel;

		private TMP_Text sLabel;

		private TMP_Text fLabel;

		private TMP_Text dLabel;

		private TMP_Text vLabel;

		private TMP_Text fovLabel;

		private TMP_Text mLabel;

		private TMP_Text pLabel;

		private TMP_Text titleLabel;

		public static GraphicsOptions I { get; private set; }

		public bool IsOpen { get; private set; }

		private void Awake()
		{
			I = this;
			Load();
			DynamicResolutionHandler.SetDynamicResScaler(() => ScalePct[scale], DynamicResScalePolicyType.ReturnsPercentage); gameObject.AddComponent<BudgetImages>();
		}

		private void Start()
		{
			BuildOverrides();
			BuildMenu();
			Apply();
		}

		private void Load()
		{
			int graphicsMemorySize = SystemInfo.graphicsMemorySize;
			int num;
			if (graphicsMemorySize >= 10000)
			{
				num = 3;
			}
			else
			{
				num = ((graphicsMemorySize >= 6000) ? 2 : ((graphicsMemorySize >= 3500) ? 1 : 0));
			}
			quality = Mathf.Clamp(PlayerPrefs.GetInt("gfx.qualite", num), 0, QualityNames.Length - 1);
			scale = Mathf.Clamp(PlayerPrefs.GetInt("gfx.echelle2", 1), 0, 3);
			fps = PlayerPrefs.GetInt("gfx.fps", 1);
			distance = PlayerPrefs.GetInt("gfx.distance", (num >= 3) ? 3 : 2);
			vsync = PlayerPrefs.GetInt("gfx.vsync", 1) == 1;
			fov = PlayerPrefs.GetFloat("gfx.fov", 70f);
			sensitivity = PlayerPrefs.GetFloat("souris", 0.11f);
			volume = PlayerPrefs.GetFloat("audio.volume", 1f);
			brightness = PlayerPrefs.GetFloat("gfx.luminosite", 0f);
			motionBlur = PlayerPrefs.GetInt("gfx.flou", 0) == 1;
			lensDrops = PlayerPrefs.GetInt("gfx.gouttes", 1) == 1;
			headBob = PlayerPrefs.GetInt("jeu.balancement", 1) == 1;
			// désactivé par défaut : à activer dans le menu, jamais imposé
			rayTracing = Mathf.Clamp(PlayerPrefs.GetInt(RayTracingBoot.Pref, 0), 0, 2);
		}

		private void Save()
		{
			PlayerPrefs.SetInt("gfx.qualite", quality);
			PlayerPrefs.SetInt("gfx.echelle2", scale);
			PlayerPrefs.SetInt("gfx.fps", fps);
			PlayerPrefs.SetInt("gfx.distance", distance);
			PlayerPrefs.SetInt("gfx.vsync", vsync ? 1 : 0);
			PlayerPrefs.SetFloat("gfx.fov", fov);
			PlayerPrefs.SetFloat("souris", sensitivity);
			PlayerPrefs.SetFloat("manette.sensibilite", GameInput.PadSensitivity);
			PlayerPrefs.SetFloat("audio.volume", volume);
			PlayerPrefs.SetFloat("gfx.luminosite", brightness);
			PlayerPrefs.SetInt("gfx.flou", motionBlur ? 1 : 0);
			PlayerPrefs.SetInt("gfx.gouttes", lensDrops ? 1 : 0);
			PlayerPrefs.SetInt("jeu.balancement", headBob ? 1 : 0);
			PlayerPrefs.SetInt(RayTracingBoot.Pref, rayTracing);
			PlayerPrefs.SetInt("manette.inverser", GameInput.InvertY ? 1 : 0);
			PlayerPrefs.SetInt("manette.vibrations", GameInput.RumbleOn ? 1 : 0);
			PlayerPrefs.Save();
		}

		private void BuildOverrides()
		{
			GameObject gameObject = new GameObject("Réglages graphiques (volume)");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			overrides = gameObject.AddComponent<Volume>();
			overrides.isGlobal = true;
			overrides.priority = 50f;
			VolumeProfile volumeProfile = (overrides.profile = ScriptableObject.CreateInstance<VolumeProfile>());
			profile = volumeProfile;
			profile.Add<HDShadowSettings>();
			profile.Add<ScreenSpaceAmbientOcclusion>();
			profile.Add<ContactShadows>();
			profile.Add<Fog>();
			profile.Add<ScreenSpaceReflection>();
			profile.Add<VolumetricClouds>();
			profile.Add<GlobalIllumination>();
			profile.Add<MotionBlur>();
			RayTracingSettings rt = profile.Add<RayTracingSettings>();
			rt.buildMode.Override(RTASBuildMode.Automatic);
			ColorAdjustments colorAdjustments = profile.Add<ColorAdjustments>();
			colorAdjustments.saturation.Override(3f);
			colorAdjustments.contrast.Override(6f);
			colorAdjustments.postExposure.Override(0.25f);
			WhiteBalance whiteBalance = profile.Add<WhiteBalance>();
			whiteBalance.temperature.Override(7f);
			whiteBalance.tint.Override(2f);
			if (Kenney.On)
			{
				colorAdjustments.saturation.Override(14f);
				colorAdjustments.contrast.Override(12f);
				colorAdjustments.postExposure.Override(0.35f);
				whiteBalance.temperature.Override(10f);
				whiteBalance.tint.Override(4f);
				Bloom bloom = profile.Add<Bloom>();
				bloom.intensity.Override(0.32f);
				bloom.threshold.Override(1.05f);
				bloom.scatter.Override(0.68f);
				Vignette vignette = profile.Add<Vignette>();
				vignette.intensity.Override(0.24f);
				vignette.smoothness.Override(0.5f);
			}
			else
			{
				// réaliste : image plus franche, soleil dominant, léger vignettage
				ReglagesLumiere l = ReglagesLumiere.Valeurs;
				colorAdjustments.saturation.Override(l.saturation);
				colorAdjustments.contrast.Override(l.contraste);
				whiteBalance.temperature.Override(l.temperature);
				whiteBalance.tint.Override(l.teinte);
				Vignette vignette2 = profile.Add<Vignette>();
				vignette2.intensity.Override(l.vignettage);
				vignette2.smoothness.Override(0.45f);
			}
			profile.Add<ShadowsMidtonesHighlights>().shadows.Override(Kenney.On ? new Vector4(0.96f, 0.99f, 1.06f, 0.04f) : ReglagesLumiere.Valeurs.ombres);
			// arrière-plan flou et un peu assombri quand un menu (inventaire, pause) est ouvert
			GameObject gameObject2 = new GameObject("Flou des menus (volume)");
			gameObject2.transform.SetParent(transform, worldPositionStays: false);
			menuBlur = gameObject2.AddComponent<Volume>();
			menuBlur.isGlobal = true;
			menuBlur.priority = 60f;
			menuBlur.weight = 0f;
			menuBlur.enabled = false;
			VolumeProfile volumeProfile2 = (menuBlur.profile = ScriptableObject.CreateInstance<VolumeProfile>());
			DepthOfField depthOfField = volumeProfile2.Add<DepthOfField>();
			depthOfField.focusMode.Override(DepthOfFieldMode.Manual);
			depthOfField.nearFocusStart.Override(0f);
			depthOfField.nearFocusEnd.Override(0f);
			depthOfField.farFocusStart.Override(0.6f);
			depthOfField.farFocusEnd.Override(4f);
			ColorAdjustments colorAdjustments2 = volumeProfile2.Add<ColorAdjustments>();
			colorAdjustments2.postExposure.Override(-0.3f);
			colorAdjustments2.saturation.Override(-20f);
		}

		private void UpdateMenuBlur()
		{
			if (menuBlur == null)
			{
				return;
			}
			bool flag = IsOpen || (InventoryUI.I != null && InventoryUI.I.IsOpen);
			menuBlur.weight = Mathf.MoveTowards(menuBlur.weight, flag ? 1f : 0f, Time.unscaledDeltaTime * 5f);
			menuBlur.enabled = menuBlur.weight > 0.001f;
		}

		public void Apply()
		{
			int num = quality;
			if (profile != null)
			{
				profile.TryGet<HDShadowSettings>(out var component);
				BudgetImages.OmbresVoulues = (new float[5] { 80f, 130f, 170f, 210f, 280f })[num]; BudgetImages.Ombres = component; component.maxShadowDistance.Override(BudgetImages.OmbresVoulues);
				profile.TryGet<ScreenSpaceAmbientOcclusion>(out var component2);
				component2.active = num >= 1;
				component2.quality.Override((num >= 3) ? 2 : ((num >= 2) ? 1 : 0));
				profile.TryGet<ContactShadows>(out var component3);
				component3.active = true;
				component3.enable.Override(num >= 2);
				profile.TryGet<Fog>(out var component4);
				component4.active = true;
				component4.enableVolumetricFog.Override(num >= 1);
				component4.quality.Override((num >= 3) ? 1 : 0); // « haute » : 30 millions de points et 460 Mo à 2560×1600, la moitié du temps de la carte pour le même halo
				profile.TryGet<ScreenSpaceReflection>(out var component5);
				component5.active = true;
				component5.enabled.Override(num >= 2);
				component5.quality.Override((num < 3) ? 1 : 2);
				profile.TryGet<VolumetricClouds>(out var component6);
				component6.active = num == 0;
				component6.enable.Override(num >= 1);
				profile.TryGet<GlobalIllumination>(out var component7);
				component7.active = true;
				component7.enable.Override(num >= 3);
				component7.quality.Override(1);
				component7.fullResolutionSS.Override(x: false);
				int rays = RayTracingBoot.Active ? rayTracing : 0;
				// mixte : d'abord l'image à l'écran (arbres et herbe, absents de la scène de rayons), puis les rayons
				component5.tracing.Override((rays >= 1) ? RayCastingMode.Mixed : RayCastingMode.RayMarching);
				component5.mode.Override(RayTracingMode.Performance);
				component7.tracing.Override((rays >= 2) ? RayCastingMode.Mixed : RayCastingMode.RayMarching);
				component7.mode.Override(RayTracingMode.Performance);
				if (rays >= 1)
				{
					component5.enabled.Override(x: true);
				}
				if (rays >= 2)
				{
					component7.enable.Override(x: true);
				}
				if (profile.TryGet<RayTracingSettings>(out var rt))
				{
					// seuls les objets proches entrent dans la scène de rayons : coût borné sur une carte de portable
					rt.active = rays >= 1;
					rt.cullingMode.Override(RTASCullingMode.Sphere);
					rt.cullingDistance.Override((new float[5] { 40f, 50f, 65f, 80f, 110f })[num]);
				}
			}
			if (profile != null)
			{
				if (profile.TryGet<ColorAdjustments>(out var component8))
				{
					component8.postExposure.Override((Kenney.On ? 0.35f : ReglagesLumiere.Valeurs.compensation) + brightness);
				}
				if (profile.TryGet<MotionBlur>(out var component9))
				{
					component9.active = !motionBlur;
					component9.intensity.Override(0f);
				}
			}
			AudioListener.volume = volume;
			PlayerController.HeadBob = headBob;
			Terrain terrain = ((GameManager.I != null && GameManager.I.world != null) ? GameManager.I.world.Terrain : null);
			float num2 = Distances[distance];
			if (terrain != null)
			{
				BudgetImages.HerbeVoulue = (new float[5] { 45f, 60f, 75f, 85f, 115f })[num] * Mathf.Min(1.1f, num2); terrain.detailObjectDistance = BudgetImages.HerbeVoulue * BudgetImages.FacteurHerbe;
				terrain.detailObjectDensity = (new float[5] { 0.45f, 0.65f, 0.8f, 0.9f, 1f })[num];
				terrain.treeDistance = Mathf.Min(1400f, 1000f * num2);
				terrain.heightmapPixelError = (new float[5] { 10f, 7f, 5f, 3f, 2f })[num];
			}
			QualitySettings.lodBias = (new float[5] { 0.8f, 1f, 1.25f, 1.5f, 2f })[num] * Mathf.Min(num2, 1.2f);
			Camera main = Camera.main;
			if (main != null)
			{
				main.farClipPlane = 3000f * num2;
				main.fieldOfView = fov;
				HDAdditionalCameraData component10 = main.GetComponent<HDAdditionalCameraData>();
				if (component10 != null)
				{
					// une valeur invalide (NaN) d'un pixel ne doit pas noircir l'image via l'exposition automatique et le flou lumineux
					component10.stopNaNs = true;
					if (RayTracingBoot.Active)
					{
						component10.customRenderingSettings = true;
						component10.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.RayTracing] = true;
						component10.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.RayTracing, rayTracing >= 1);
					}
					// toujours actif : DLSS (NVIDIA RTX), sinon FSR 2, sinon STP ; en NATIVE le DLSS passe en DLAA (anticrénelage à 100 %)
					component10.allowDynamicResolution = true;
					component10.allowDeepLearningSuperSampling = true;
					component10.deepLearningSuperSamplingUseCustomQualitySettings = true;
					component10.deepLearningSuperSamplingQuality = DlssModes[scale];
					component10.deepLearningSuperSamplingUseCustomAttributes = true;
					component10.deepLearningSuperSamplingUseOptimalSettings = true;
					component10.allowFidelityFX2SuperResolution = true;
					component10.fidelityFX2SuperResolutionUseCustomAttributes = true;
					component10.fidelityFX2SuperResolutionUseOptimalSettings = false;
					component10.fidelityFX2SuperResolutionEnableSharpening = true;
					component10.fidelityFX2SuperResolutionSharpening = 0.35f;
					component10.antialiasing = ((num == 0) ? HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing : HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing);
				}
			}
			Light sun = RenderSettings.sun;
			EclatSoleil.Enabled = num >= 1;
			EclatSoleil.Attach(sun);
			HDAdditionalLightData hDAdditionalLightData = ((sun != null) ? sun.GetComponent<HDAdditionalLightData>() : null);
			if (hDAdditionalLightData != null)
			{
				hDAdditionalLightData.SetShadowResolution((new int[5] { 1024, 2048, 2048, 3072, SystemInfo.graphicsMemorySize < 10000 ? 3072 : 4096 })[num]);
			}
			QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
			// mesuré sur 8 Go à 2560×1600 : mémoire de la carte pleine, la même vue passe de 60 à 18 images/s ; les textures gardent donc une part bornée
			QualitySettings.streamingMipmapsActive = true;
			QualitySettings.streamingMipmapsMemoryBudget = Mathf.Clamp((float)SystemInfo.graphicsMemorySize * 0.22f, 512f, 6000f) * (new float[5] { 0.5f, 0.7f, 0.85f, 1f, 1f })[num];
			QualitySettings.streamingMipmapsMaxLevelReduction = 3;
			QualitySettings.globalTextureMipmapLimit = Mathf.Max((num == 0) ? 1 : 0, Application.isEditor ? PlayerPrefs.GetInt("gfx.mip_test", 0) : 0);
			QualitySettings.vSyncCount = (vsync ? 1 : 0);
			int targetFrameRate;
			if (vsync)
			{
				targetFrameRate = -1;
			}
			else
			{
				targetFrameRate = ((FpsCaps[fps] == 0) ? (-1) : FpsCaps[fps]);
			}
			Application.targetFrameRate = targetFrameRate;
			PlayerController playerController = ((GameManager.I != null) ? GameManager.I.LocalPlayer : null);
			if (playerController != null)
			{
				playerController.mouseSensitivity = sensitivity;
			}
			Refresh();
		}

		private void BuildMenu()
		{
			GameObject gameObject = new GameObject("Menu pause", typeof(RectTransform));
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 60;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
			canvasScaler.matchWidthOrHeight = 0.5f;
			gameObject.AddComponent<GraphicRaycaster>();
			root = UI.Panel(gameObject.transform, "Fond", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.035f, 0.78f)).gameObject;
			RectTransform card = UI.Panel(root.transform, "Pause", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1760f, 820f), UI.PanelColor);
			UI.Panel(card, "Bandeau", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -4f), new Vector2(0f, 8f), Palette.Tape);
			titleLabel = UI.Label(card, "Titre", "PAUSE", 48f, UI.Ink, new Vector2(40f, -30f), new Vector2(820f, 60f));
			UI.Label(card, "Note", "En coop, la partie continue pendant la pause.", 18f, UI.Mute, new Vector2(40f, -88f), new Vector2(820f, 30f));
			float y = -140f;
			float x0 = 0f;
			qLabel = Row("Qualité graphique", () =>
			{
				quality = Mathf.Max(0, quality - 1);
			}, () =>
			{
				quality = Mathf.Min(QualityNames.Length - 1, quality + 1);
			});
			sLabel = Row("Mise à l'échelle (fluidité)", () =>
			{
				scale = Mathf.Max(0, scale - 1);
			}, () =>
			{
				scale = Mathf.Min(3, scale + 1);
			});
			dLabel = Row("Distance d'affichage", () =>
			{
				distance = Mathf.Max(0, distance - 1);
			}, () =>
			{
				distance = Mathf.Min(3, distance + 1);
			});
			fLabel = Row("Images par seconde (max)", () =>
			{
				fps = Mathf.Max(0, fps - 1);
			}, () =>
			{
				fps = Mathf.Min(FpsCaps.Length - 1, fps + 1);
			});
			vLabel = Row("Synchro verticale", () =>
			{
				vsync = !vsync;
			}, () =>
			{
				vsync = !vsync;
			});
			fovLabel = Row("Champ de vision", () =>
			{
				fov = Mathf.Max(55f, fov - 5f);
			}, () =>
			{
				fov = Mathf.Min(100f, fov + 5f);
			});
			mLabel = Row("Sensibilité de la souris", () =>
			{
				sensitivity = Mathf.Max(0.03f, sensitivity - 0.02f);
			}, () =>
			{
				sensitivity = Mathf.Min(0.4f, sensitivity + 0.02f);
			});
			pLabel = Row("Sensibilité de la manette", () =>
			{
				GameInput.PadSensitivity = Mathf.Max(0.3f, GameInput.PadSensitivity - 0.1f);
			}, () =>
			{
				GameInput.PadSensitivity = Mathf.Min(2.5f, GameInput.PadSensitivity + 0.1f);
			});
			styleLabel = Row("Style graphique (au relancement)", () =>
			{
				PlayerPrefs.SetString("gfx.style", (PlayerPrefs.GetString("gfx.style", Kenney.DefaultStyle) == "arcade") ? "reel" : "arcade");
			}, () =>
			{
				PlayerPrefs.SetString("gfx.style", (PlayerPrefs.GetString("gfx.style", Kenney.DefaultStyle) == "arcade") ? "reel" : "arcade");
			});
			y = -140f;
			x0 = 860f;
			volLabel = Row("Volume général", () =>
			{
				volume = Mathf.Max(0f, volume - 0.1f);
			}, () =>
			{
				volume = Mathf.Min(1f, volume + 0.1f);
			});
			briLabel = Row("Luminosité", () =>
			{
				brightness = Mathf.Max(-1f, brightness - 0.1f);
			}, () =>
			{
				brightness = Mathf.Min(1f, brightness + 0.1f);
			});
			mbLabel = Row("Flou de mouvement", () =>
			{
				motionBlur = !motionBlur;
			}, () =>
			{
				motionBlur = !motionBlur;
			});
			if (!Kenney.On)
			{
				gouLabel = Row("Gouttes sur l'écran (pluie)", () =>
				{
					lensDrops = !lensDrops;
				}, () =>
				{
					lensDrops = !lensDrops;
				});
			}
			hbLabel = Row("Balancement de la tête", () =>
			{
				headBob = !headBob;
			}, () =>
			{
				headBob = !headBob;
			});
			fsLabel = Row("Affichage", () =>
			{
				Screen.fullScreenMode = ((!Screen.fullScreen) ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
			}, () =>
			{
				Screen.fullScreenMode = ((!Screen.fullScreen) ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
			});
			invLabel = Row("Manette : axe vertical", () =>
			{
				GameInput.InvertY = !GameInput.InvertY;
			}, () =>
			{
				GameInput.InvertY = !GameInput.InvertY;
			});
			rumLabel = Row("Manette : vibrations", () =>
			{
				GameInput.RumbleOn = !GameInput.RumbleOn;
			}, () =>
			{
				GameInput.RumbleOn = !GameInput.RumbleOn;
			});
			if (!Kenney.On)
			{
				rtLabel = Row("Ray tracing (carte RTX)", () =>
				{
					rayTracing = RayTracingBoot.Capable ? Mathf.Max(0, rayTracing - 1) : 0;
				}, () =>
				{
					rayTracing = RayTracingBoot.Capable ? Mathf.Min(2, rayTracing + 1) : 0;
				});
			}
			if (Kenney.On)
			{
				arcLabel = Row("Rendu arcade (contours, aplats)", () =>
				{
					Arcade.Outlines = !Arcade.Outlines;
					PlayerPrefs.SetInt("gfx.arcade", Arcade.Outlines ? 1 : 0);
				}, () =>
				{
					Arcade.Outlines = !Arcade.Outlines;
					PlayerPrefs.SetInt("gfx.arcade", Arcade.Outlines ? 1 : 0);
				});
			}
			modeLabel = Row("Mode de jeu (touches C / S)", () =>
			{
				PlayerStats.SetCreative(on: false);
			}, () =>
			{
				PlayerStats.SetCreative(on: true);
			});
			UI.Button(card, "Reprendre", "REPRENDRE", new Vector2(40f, -720f), new Vector2(400f, 64f), primary: true, Close);
			UI.Button(card, "Quitter", "MENU PRINCIPAL", new Vector2(460f, -720f), new Vector2(400f, 64f), primary: false, () =>
			{
				bool num = GameManager.I != null && GameManager.I.LocalPlayer != null;
				Close();
				if (num && NetBoot.I != null)
				{
					NetBoot.I.LeaveToMenu();
				}
			});
			WipeButton("WIPE CARTE (CTRL+F9)", new Vector2(880f, -720f), full: false);
			WipeButton("WIPE COMPLET (CTRL+F10)", new Vector2(1300f, -720f), full: true);
			root.SetActive(value: false);
			TMP_Text Row(string label, Action prev, Action next)
			{
				UI.Label(card, "L " + label, label, 22f, UI.Mute, new Vector2(x0 + 40f, y - 12f), new Vector2(330f, 40f));
				UI.Button(card, "‹ " + label, "‹", new Vector2(x0 + 380f, y), new Vector2(56f, 52f), primary: false, () =>
				{
					prev();
					Apply();
					Save();
				});
				TMP_Text result = UI.Label(card, "V " + label, "", 22f, UI.Ink, new Vector2(x0 + 446f, y - 12f), new Vector2(340f, 40f), TextAlignmentOptions.Top);
				UI.Button(card, "› " + label, "›", new Vector2(x0 + 794f, y), new Vector2(56f, 52f), primary: false, () =>
				{
					next();
					Apply();
					Save();
				});
				y -= 59f; // dix rangées au plus au-dessus des boutons du bas
				return result;
			}
			void WipeButton(string label, Vector2 pos, bool full)
			{
				TMP_Text txt = null;
				float arm = -10f;
				Button button = UI.Button(card, "Wipe" + (full ? "Complet" : "Carte"), label, pos, new Vector2(400f, 64f), primary: false, () =>
				{
					if (!(NetworkManager.Singleton != null) || !NetworkManager.Singleton.IsServer || !(GameManager.I != null) || !GameManager.I.Ready)
					{
						if (txt != null)
						{
							txt.text = "RÉSERVÉ À L'HÔTE EN PARTIE";
						}
					}
					else if (Time.unscaledTime - arm > 4f)
					{
						arm = Time.unscaledTime;
						if (txt != null)
						{
							txt.text = "CONFIRMER ?";
						}
					}
					else
					{
						if (txt != null)
						{
							txt.text = label;
						}
						Close();
						WorldPersistenceManager.Wipe(full);
					}
				});
				txt = button.GetComponentInChildren<TMP_Text>();
			}
		}

		private void Refresh()
		{
			if (qLabel == null)
			{
				return;
			}
			qLabel.text = "<b>" + QualityNames[quality] + "</b>";
			sLabel.text = "<b>" + ScaleNames[scale] + "</b>  <size=70%><color=#8FC07A>" + ((scale == 0 && UpscalerName == "DLSS") ? "DLAA" : UpscalerName) + "</color></size>";
			dLabel.text = "<b>" + (new string[4] { "COURTE", "MOYENNE", "LONGUE", "TRÈS LONGUE" })[distance] + "</b>";
			TMP_Text tMP_Text = fLabel;
			string text;
			if (vsync)
			{
				text = "SUIT L'ÉCRAN";
			}
			else
			{
				text = ((FpsCaps[fps] == 0) ? "ILLIMITÉ" : FpsCaps[fps].ToString());
			}
			tMP_Text.text = "<b>" + text + "</b>";
			vLabel.text = "<b>" + (vsync ? "ACTIVÉE" : "DÉSACTIVÉE") + "</b>";
			fovLabel.text = "<b>" + Mathf.RoundToInt(fov) + "°</b>";
			mLabel.text = "<b>" + Mathf.RoundToInt(sensitivity * 100f) + "</b>";
			if (volLabel != null)
			{
				volLabel.text = "<b>" + Mathf.RoundToInt(volume * 100f) + " %</b>";
				briLabel.text = "<b>" + ((brightness >= 0f) ? "+" : "") + Mathf.RoundToInt(brightness * 10f) + "</b>";
				mbLabel.text = (motionBlur ? "<b>ACTIVÉ</b>" : "<b>DÉSACTIVÉ</b>");
				if (gouLabel != null)
				{
					gouLabel.text = (lensDrops ? "<b>ACTIVÉES</b>" : "<b>DÉSACTIVÉES</b>");
				}
				hbLabel.text = (headBob ? "<b>ACTIVÉ</b>" : "<b>DÉSACTIVÉ</b>");
				fsLabel.text = (Screen.fullScreen ? "<b>PLEIN ÉCRAN</b>" : "<b>FENÊTRE</b>");
				invLabel.text = (GameInput.InvertY ? "<b>INVERSÉ</b>" : "<b>NORMAL</b>");
				if (styleLabel != null)
				{
					bool flag9 = PlayerPrefs.GetString("gfx.style", Kenney.DefaultStyle) == "arcade";
					styleLabel.text = (flag9 ? "<b>ARCADE</b>" : "<b>RÉALISTE</b>") + ((flag9 != Kenney.On) ? "  <size=70%><color=#F2C53D>relancer</color></size>" : "");
				}
				if (arcLabel != null)
				{
					arcLabel.text = (Arcade.Outlines ? "<b>ACTIVÉ</b>" : "<b>DÉSACTIVÉ</b>");
				}
				if (rtLabel != null)
				{
					rtLabel.text = (!RayTracingBoot.Capable) ? "<color=#9AA6A2>NON DISPONIBLE</color>" : ("<b>" + (new string[3] { "DÉSACTIVÉ", "REFLETS", "REFLETS + LUMIÈRE" })[rayTracing] + "</b>" + ((rayTracing > 0 != RayTracingBoot.Active) ? "  <size=70%><color=#F2C53D>relancer</color></size>" : ""));
				}
				rumLabel.text = (GameInput.RumbleOn ? "<b>ACTIVÉES</b>" : "<b>DÉSACTIVÉES</b>");
				modeLabel.text = (PlayerStats.Creative ? "<b><color=#F2C53D>CRÉATIF</color></b>" : "<b>SURVIE</b>");
			}
			if (pLabel != null)
			{
				pLabel.text = "<b>" + Mathf.RoundToInt(GameInput.PadSensitivity * 100f) + " %</b>" + ((Gamepad.current != null) ? ("  <size=70%><color=#8FC07A>" + Gamepad.current.displayName + "</color></size>") : "  <size=70%><color=#9AA6A2>aucune manette</color></size>");
			}
		}

		public void Open()
		{
			IsOpen = true;
			root.SetActive(value: true);
			Refresh();
			bool flag = GameManager.I != null && GameManager.I.LocalPlayer != null;
			if (titleLabel != null)
			{
				titleLabel.text = (flag ? "PAUSE" : "PARAMÈTRES");
			}
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
		}

		public void Close()
		{
			IsOpen = false;
			root.SetActive(value: false);
			PlayerController playerController = ((GameManager.I != null) ? GameManager.I.LocalPlayer : null);
			if (playerController != null && !playerController.Stats.IsDead)
			{
				Cursor.lockState = CursorLockMode.Locked;
				Cursor.visible = false;
			}
		}

		private void Update()
		{
			UpdateMenuBlur();
			if (IsOpen && GameManager.I != null && GameManager.I.LocalPlayer != null && Keyboard.current != null)
			{
				if (Keyboard.current[Key.C].wasPressedThisFrame && !PlayerStats.Creative)
				{
					PlayerStats.SetCreative(on: true);
					Refresh();
				}
				else if (Keyboard.current[Key.S].wasPressedThisFrame && PlayerStats.Creative)
				{
					PlayerStats.SetCreative(on: false);
					Refresh();
				}
			}
			bool flag = GameInput.UsingPad && GameInput.Pad != null && GameInput.Pad.buttonEast.wasPressedThisFrame && (IsOpen || (GameHud.I != null && GameHud.I.MapOpen));
			if (!GameInput.Down(Act.Pause) && !flag)
			{
				return;
			}
			GameManager i = GameManager.I;
			if (!(i == null) && !(i.LocalPlayer == null) && (!(InventoryUI.I != null) || (!InventoryUI.I.IsOpen && InventoryUI.I.ClosedFrame != Time.frameCount)))
			{
				if (GameHud.I != null && GameHud.I.MapOpen)
				{
					GameHud.I.ToggleMap();
				}
				else if (IsOpen)
				{
					Close();
				}
				else
				{
					Open();
				}
			}
		}
	}
}
