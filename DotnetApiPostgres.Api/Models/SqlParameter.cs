namespace DotnetApiPostgres.Api
{
    internal class SqlParameter
    {
        private string v;
        private object name;

        public SqlParameter(string v, object name)
        {
            this.v = v;
            this.name = name;
        }
    }
}