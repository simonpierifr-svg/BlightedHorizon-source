using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class Vehicle : NetworkBehaviour
	{
		public static readonly List<Vehicle> All = new List<Vehicle>();

		public readonly NetworkVariable<byte> kindVar = new NetworkVariable<byte>(0);

		public readonly NetworkVariable<ulong> rider = new NetworkVariable<ulong>(ulong.MaxValue);

		private byte pendingKind;

		private Transform model;

		private Animation anim;

		private string clipIdle;

		private string clipWalk;

		private string clipTrot;

		private string clipRun;

		private float speed;

		private float lastY;

		private Vector3 lastPos;

		private AudioSource engine;

		public bool IsBoat => kindVar.Value == 0;

		public bool Free => rider.Value == ulong.MaxValue;

		public string Label
		{
			get
			{
				if (!IsBoat)
				{
					return "l'âne de bât";
				}
				return "la barque à moteur";
			}
		}

		public Vector3 Seat => transform.TransformPoint(IsBoat ? new Vector3(0f, 0.48f, -1.4f) : new Vector3(0f, 1.05f, -0.1f));

		public void Setup(byte kind)
		{
			pendingKind = kind;
		}

		public override void OnNetworkSpawn()
		{
			if (IsServer)
			{
				kindVar.Value = pendingKind;
				// un invité qui se déconnecte à la barre ne doit pas emporter la barque
				NetworkObject.DontDestroyWithOwner = true;
			}
			All.Add(this);
			Build();
			lastPos = transform.position;
		}

		public override void OnNetworkDespawn()
		{
			All.Remove(this);
			if (engine != null)
			{
				UnityEngine.Object.Destroy(engine.gameObject);
			}
		}

		private static void Habiller(GameObject ane, Texture2D[] images)
		{
			Renderer[] componentsInChildren2 = ane.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer2 in componentsInChildren2)
			{
				Material[] sharedMaterials2 = renderer2.sharedMaterials;
				for (int k = 0; k < sharedMaterials2.Length; k++)
				{
					string text = ((sharedMaterials2[k] != null) ? sharedMaterials2[k].name.ToLowerInvariant().Split(' ')[0] : "");
					Texture2D tex = null;
					Texture2D[] array3 = images;
					foreach (Texture2D texture2D in array3)
					{
						string text2 = texture2D.name.ToLowerInvariant();
						if (text.Length > 0 && text2.StartsWith("ane_" + text + "_") && text2.EndsWith("_diff"))
						{
							tex = texture2D;
						}
					}
					Material material = Mats.Lit(Color.white, 0.2f);
					Mats.Albedo(material, tex);
					material.name = "Âne " + text;
					sharedMaterials2[k] = material;
				}
				renderer2.sharedMaterials = sharedMaterials2;
				if (renderer2 is SkinnedMeshRenderer skinnedMeshRenderer2)
				{
					skinnedMeshRenderer2.updateWhenOffscreen = true;
				}
			}
		}

		/// L'âne seul, sans réseau ni animation : pour son icône.
		public static GameObject AneSeul()
		{
			GameObject source = Resources.Load<GameObject>("Animals/ane/ane");
			if (source == null) return null;
			GameObject ane = UnityEngine.Object.Instantiate(source);
			Habiller(ane, Resources.LoadAll<Texture2D>("Animals/ane"));
			return ane;
		}

		private void Build()
		{
			BoxCollider boxCollider = base.gameObject.AddComponent<BoxCollider>();
			if (IsBoat)
			{
				model = new GameObject("Barque").transform;
				model.SetParent(transform, worldPositionStays: false);
				boxCollider.size = new Vector3(2f, 1f, 5.4f);
				boxCollider.center = new Vector3(0f, 0.5f, 0.2f);
				if (PropLibrary.Has("bh_barque"))
				{
					// vraie barque à moteur : l'étrave est vers l'avant
					PropLibrary.SpawnNative("bh_barque", transform.position, transform.eulerAngles.y, model, collider: false);
					boxCollider.center = new Vector3(0f, 0.5f, 0f);
					return;
				}
				Material mat = Prim.Mat(Palette.Hex("6E3A2A"), 0.3f);
				Material mat2 = Prim.Mat(Palette.Hex("D8D4C8"), 0.35f);
				Material mat3 = Prim.Mat(Palette.Hex("2A2C2E"), 0.4f);
				Prim.Part(PrimitiveType.Cube, "Fond", new Vector3(0f, 0.08f, -0.2f), new Vector3(1.7f, 0.12f, 4.2f), mat, model);
				float[] array = new float[2] { -0.88f, 0.88f };
				foreach (float x in array)
				{
					Prim.Part(PrimitiveType.Cube, "Bordé", new Vector3(x, 0.38f, -0.2f), new Vector3(0.1f, 0.62f, 4.2f), mat, model);
					Prim.Part(PrimitiveType.Cube, "Plat-bord", new Vector3(x, 0.71f, -0.2f), new Vector3(0.16f, 0.06f, 4.25f), mat2, model);
				}
				Prim.Part(PrimitiveType.Cube, "Tableau arrière", new Vector3(0f, 0.38f, -2.28f), new Vector3(1.86f, 0.62f, 0.12f), mat, model);
				array = new float[2] { -1f, 1f };
				foreach (float num in array)
				{
					Prim.Part(PrimitiveType.Cube, "Étrave", new Vector3(num * 0.48f, 0.38f, 2.38f), new Vector3(0.1f, 0.62f, 1.25f), mat, model, new Vector3(0f, (0f - num) * 38f, 0f));
				}
				array = new float[2] { -1.4f, 0.6f };
				foreach (float z in array)
				{
					Prim.Part(PrimitiveType.Cube, "Banc", new Vector3(0f, 0.45f, z), new Vector3(1.66f, 0.06f, 0.4f), mat2, model);
				}
				Prim.Part(PrimitiveType.Cube, "Moteur", new Vector3(0f, 0.85f, -2.5f), new Vector3(0.45f, 0.7f, 0.45f), mat3, model);
				Prim.Part(PrimitiveType.Cylinder, "Arbre d'hélice", new Vector3(0f, 0.2f, -2.55f), new Vector3(0.08f, 0.4f, 0.08f), mat3, model);
				Collider[] componentsInChildren = model.GetComponentsInChildren<Collider>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					UnityEngine.Object.Destroy(componentsInChildren[i]);
				}
				return;
			}
			GameObject gameObject = (Kenney.On ? Resources.Load<GameObject>("Animals/Q/ane") : null);
			GameObject gameObject2 = ((gameObject != null) ? gameObject : Resources.Load<GameObject>("Animals/ane/ane"));
			if (gameObject2 != null)
			{
				GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject2, transform);
				model = gameObject3.transform;
				model.localPosition = Vector3.zero;
				Texture2D[] array2 = Resources.LoadAll<Texture2D>("Animals/ane");
				if (gameObject != null)
				{
					Renderer[] componentsInChildren2 = gameObject3.GetComponentsInChildren<Renderer>();
					foreach (Renderer renderer in componentsInChildren2)
					{
						Material[] sharedMaterials = renderer.sharedMaterials;
						for (int j = 0; j < sharedMaterials.Length; j++)
						{
							sharedMaterials[j] = Kenney.ColorMat("Q_Animaux", sharedMaterials[j]);
						}
						renderer.sharedMaterials = sharedMaterials;
						if (renderer is SkinnedMeshRenderer skinnedMeshRenderer)
						{
							skinnedMeshRenderer.updateWhenOffscreen = true;
						}
					}
				}
				else
				{
					Habiller(gameObject3, array2);
				}
				Renderer[] componentsInChildren3 = gameObject3.GetComponentsInChildren<Renderer>();
				Bounds bounds = CharacterRig.MeasuredBounds(componentsInChildren3);
				if (bounds.size.y > 0.001f)
				{
					model.localScale *= 1.55f / bounds.size.y;
				}
				bounds = CharacterRig.MeasuredBounds(componentsInChildren3);
				model.position += Vector3.up * (transform.position.y - bounds.min.y);
				if (bounds.size.x > bounds.size.z * 1.2f)
				{
					model.localRotation = Quaternion.Euler(0f, 90f, 0f);
				}
				anim = gameObject3.GetComponentInChildren<Animation>();
				if (anim != null)
				{
					foreach (AnimationState item in anim)
					{
						string text3 = item.name.ToLowerInvariant();
						if (text3.Contains("idle"))
						{
							clipIdle = item.name;
						}
						else if (text3.Contains("walk"))
						{
							clipWalk = item.name;
						}
						else if (text3.Contains("trot"))
						{
							clipTrot = item.name;
						}
						else if (text3.Contains("run"))
						{
							clipRun = item.name;
						}
					}
				}
				if (anim != null && clipIdle != null)
				{
					anim.Play(clipIdle);
				}
			}
			boxCollider.size = new Vector3(0.8f, 1.5f, 2f);
			boxCollider.center = new Vector3(0f, 0.9f, 0f);
		}

		[Rpc(SendTo.Server)]
		public void MountRpc(RpcParams p = default(RpcParams))
		{
			if (Free)
			{
				rider.Value = p.Receive.SenderClientId;
				NetworkObject.ChangeOwnership(p.Receive.SenderClientId);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void DismountRpc(RpcParams p = default(RpcParams))
		{
			if (rider.Value == p.Receive.SenderClientId)
			{
				rider.Value = ulong.MaxValue;
				NetworkObject.RemoveOwnership();
			}
		
		}

		public void Drive(float throttle, float steer, bool boost, float dt)
		{
			WorldGenerator worldGenerator = ((GameManager.I != null) ? GameManager.I.world : null);
			if (worldGenerator == null)
			{
				return;
			}
			float num;
			if (IsBoat)
			{
				num = (boost ? 17f : 11f);
			}
			else if (boost)
			{
				num = 10.5f;
			}
			else
			{
				num = ((throttle > 0f) ? 3.2f : 2f);
			}
			if (!IsBoat && throttle > 0f && !boost && speed > 4.5f)
			{
				num = 6.5f;
			}
			speed = Mathf.MoveTowards(speed, throttle * num, ((throttle == 0f) ? (IsBoat ? 2f : 9f) : (IsBoat ? 4f : 6f)) * dt);
			transform.Rotate(0f, steer * (IsBoat ? 55f : 95f) * dt * Mathf.Clamp01(0.35f + Mathf.Abs(speed) / 6f), 0f);
			Vector3 vector = transform.position + transform.forward * speed * dt;
			float num2 = worldGenerator.HeightAt(vector.x, vector.z);
			if (IsBoat)
			{
				if (num2 > -0.5f)
				{
					speed = 0f;
					return;
				}
				vector.y = 0.05f + Mathf.Sin(Time.time * 1.7f) * 0.06f;
			}
			else
			{
				if (num2 < -1.1f || worldGenerator.SlopeAtPublic(vector.x, vector.z) > 0.75f)
				{
					speed = 0f;
					return;
				}
				vector.y = ((Physics.Raycast(vector + Vector3.up * 3f, Vector3.down, out var hitInfo, 8f, -5, QueryTriggerInteraction.Ignore) && !hitInfo.collider.transform.IsChildOf(transform)) ? hitInfo.point.y : num2);
			}
			transform.position = vector;
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			if (IsServer && IsSpawned && !Free && !NetworkManager.ConnectedClients.ContainsKey(rider.Value))
			{
				rider.Value = ulong.MaxValue;
			}
			Vector3 vector = transform.position - lastPos;
			vector.y = 0f;
			float num = vector.magnitude / Mathf.Max(deltaTime, 0.0001f);
			lastPos = transform.position;
			if (!IsBoat && num > 2.5f && num < 20f)
			{
				DecorPhysique.Bousculer(transform.position + transform.forward * 0.8f + Vector3.up * 0.5f, vector / Mathf.Max(deltaTime, 0.0001f), 0.75f);
			}
			if (anim != null)
			{
				string text;
				if (num > 7.5f)
				{
					text = clipRun;
				}
				else if (num > 3.8f)
				{
					text = clipTrot ?? clipRun;
				}
				else
				{
					text = ((num > 0.3f) ? clipWalk : clipIdle);
				}
				if (text != null)
				{
					if (!anim.IsPlaying(text))
					{
						anim.CrossFade(text, 0.3f);
					}
					anim[text].speed = ((text == clipWalk) ? Mathf.Clamp(num / 1.6f, 0.6f, 1.6f) : 1f);
				}
			}
			if (!IsBoat || !(GameAudio.I != null))
			{
				return;
			}
			if (!Free && engine == null)
			{
				engine = GameAudio.I.Play("NightDrone", transform.position, 0.7f, 60f, 0f, 2.4f);
				if (engine != null)
				{
					engine.loop = true;
				}
			}
			if (engine != null)
			{
				engine.transform.position = transform.position;
				engine.pitch = 2f + num / 10f;
				if (Free)
				{
					engine.loop = false;
					engine.Stop();
					engine = null;
				}
			}
			if (num > 3f && UnityEngine.Random.value < deltaTime * 6f)
			{
				Fx.Dust(transform.position - transform.forward * 2.6f, 0.4f, new Color(0.85f, 0.9f, 0.92f), 2);
			}
		}





	}
}
