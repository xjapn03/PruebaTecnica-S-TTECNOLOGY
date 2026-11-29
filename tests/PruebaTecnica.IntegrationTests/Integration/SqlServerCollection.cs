namespace PruebaTecnica.IntegrationTests.Integration;

public static class SqlServerCollection
{
    public const string Name = "SqlServer";
}

[CollectionDefinition(SqlServerCollection.Name)]
public sealed class SqlServerCollectionDefinition : ICollectionFixture<SqlServerFixture>
{
}
