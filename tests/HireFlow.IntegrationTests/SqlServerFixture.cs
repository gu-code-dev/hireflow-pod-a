using HireFlow.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using Testcontainers.MsSql;

namespace HireFlow.IntegrationTests;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public string CreateIsolatedConnectionString(string prefix = "HireFlowTest")
    {
        var builder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = $"{prefix}_{Guid.NewGuid():N}"
        };

        return builder.ConnectionString;
    }

    public HireFlowDbContext CreateDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<HireFlowDbContext>()
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3))
            .Options;

        return new HireFlowDbContext(options);
    }
}