namespace DotnetApiPostgres.Api.Helpers
{
    public class AppSettings
    {
        public string Secret { get; set; }
        public int TokenExpiryMinutes { get; set; }
    }
}
