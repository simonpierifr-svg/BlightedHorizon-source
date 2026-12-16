using System.Collections.Generic;

namespace BlightedHorizon
{
	public static class HeldOrient
	{
		public static readonly Dictionary<string, (bool flip, float roll)> Table = new Dictionary<string, (bool, float)>
		{
			{
				"hachette",
				(false, 180f)
			},
			{
				"pioche",
				(false, -89f)
			},
			{
				"marteau",
				(false, -91f)
			},
			{
				"pied_de_biche",
				(false, 180f)
			},
			{
				"machette",
				(false, -180f)
			},
			{
				"batte",
				(false, 0f)
			},
			{
				"masse",
				(false, -90f)
			},
			{
				"hache_pierre",
				(false, -85f)
			},
			{
				"pioche_pierre",
				(false, -90f)
			},
			{
				"couteau_os",
				(false, -180f)
			},
			{
				"massue_os",
				(false, 6f)
			},
			{
				"couteau",
				(false, 90f)
			},
			{
				"epee",
				(false, -180f)
			}
		};
	}
}
