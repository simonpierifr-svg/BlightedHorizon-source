namespace BlightedHorizon
{
	public class Recipe
	{
		public string result;

		public string tab;

		public int amount = 1;

		public float time;

		public bool bench;

		public int tier;

		public (string id, int n)[] cost;
	}
}
