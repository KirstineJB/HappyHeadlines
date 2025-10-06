namespace ArticleService.Sharding
{

    public static class Regions
    {
        public static readonly string[] Allowed = new[]
        {
        "Global","Europe","Africa","Asia","NorthAmerica","SouthAmerica","Oceania","Antarctica"
    };

        public static string Normalize(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "Global";
            var s = input.Trim().Replace("-", "").Replace("_", "").ToLowerInvariant();
            return s switch
            {
                "global" => "Global",
                "europe" => "Europe",
                "africa" => "Africa",
                "asia" => "Asia",
                "northamerica" or "na" => "NorthAmerica",
                "southamerica" or "sa" => "SouthAmerica",
                "oceania" or "australia" => "Oceania",
                "antarctica" => "Antarctica",
                _ => throw new ArgumentException($"Unsupported region '{input}'. Allowed: {string.Join(", ", Allowed)}")
            };
        }
    }
}
