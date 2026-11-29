namespace dfs_country_search.Entities
{
    public sealed class Countries
    {
        public required int Id { get; set; }
        public string? Name { get; set; }
        public string? OfficialName { get; set; }
        public string? Capital { get; set; }
        public string? Region { get; set; }
        public string? Subregion { get; set; }
        public List<string> Languages { get; set; } = [];
        public Currency Currency { get; set; } = new();
        public List<string> Landmarks { get; set; } = [];
        public string? Description { get; set; }
    }

    public sealed class Currency
    {
        public string? Name { get; set; }
        public string? Code { get; set; }
    }
}
