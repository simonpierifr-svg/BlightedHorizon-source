using UnityEngine;

namespace BlightedHorizon
{
	public class WaterScroll : MonoBehaviour
	{
		private Material m;

		private void Start()
		{
			m = GetComponent<MeshRenderer>().material;
		}

		private void Update()
		{
			if (m != null)
			{
				m.SetTextureOffset("_BaseColorMap", new Vector2(Time.time * 0.012f, Time.time * 0.007f));
			}
		}
	}
}
