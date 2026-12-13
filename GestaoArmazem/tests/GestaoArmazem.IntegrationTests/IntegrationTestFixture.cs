using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GestaoArmazem.Database;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GestaoArmazem.IntegrationTests;

/// <summary>
/// Todas as classes de teste de integração participam desta coleção para compartilhar UM banco
/// de teste (o xUnit roda classes de coleções diferentes em paralelo, e dois bancos com o mesmo
/// nome colidiriam).
/// </summary>
[CollectionDefinition("Integracao")]
public class IntegracaoCollection : ICollectionFixture<IntegrationTestFixture>
{
}

/// <summary>
/// Permite que cada HttpClient de teste "venha" de um IP diferente (header X-Test-IP), para que o
/// rate limit do login (5/min por IP) não seja estourado por testes que fazem login em paralelo.
/// </summary>
internal class IpDeTesteStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, proximo) =>
        {
            if (context.Request.Headers.TryGetValue("X-Test-IP", out var valor) &&
                IPAddress.TryParse(valor.ToString(), out var ip))
            {
                context.Connection.RemoteIpAddress = ip;
            }

            await proximo();
        });
        next(app);
    };
}

/// <summary>
/// Cria um banco de dados de teste (GestaoArmazem_IntegrationTests) na mesma instância
/// de SQL Server local que você já usa para rodar a API, aplica os scripts via DbUp,
/// e expõe uma WebApplicationFactory apontando para esse banco. É apagado ao final da
/// suíte, então cada execução começa do zero.
///
/// Não depende de Docker/Testcontainers — usa a instância local (.\SQLEXPRESS por padrão).
/// Se a sua instância tiver outro nome, defina a variável de ambiente
/// GESTAOARMAZEM_TEST_CONNECTION com a connection string completa antes de rodar os testes.
/// </summary>
public class IntegrationTestFixture : IAsyncLifetime
{
    private const string NomeBancoTeste = "GestaoArmazem_IntegrationTests";

    private static readonly string MasterConnectionString =
        Environment.GetEnvironmentVariable("GESTAOARMAZEM_TEST_CONNECTION")
        ?? @"Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public string ConnectionString =>
        MasterConnectionString.Replace("Database=master", $"Database={NomeBancoTeste}");

    public async Task InitializeAsync()
    {
        // Garante um banco de teste limpo, mesmo que uma execução anterior tenha
        // sido interrompida antes do DisposeAsync.
        await ExcluirBancoDeTesteSeExistirAsync();

        DatabaseMigrator.EnsureDatabaseCreated(ConnectionString);
        DatabaseMigrator.EnsureDatabaseUpToDate(ConnectionString, logToConsole: false);

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:AutoMigrate", "false"); // já aplicamos acima
            builder.ConfigureTestServices(services => services.AddTransient<IStartupFilter, IpDeTesteStartupFilter>());
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:GestaoArmazem"] = ConnectionString
                });
            });
        });
    }

    private int _contadorIp;

    /// <summary>Cliente HTTP com IP de origem próprio (veja IpDeTesteStartupFilter) e sem autenticação.</summary>
    public HttpClient CriarCliente(string? ip = null)
    {
        var cliente = Factory.CreateClient();
        var n = Interlocked.Increment(ref _contadorIp);
        cliente.DefaultRequestHeaders.Add("X-Test-IP", ip ?? $"10.20.{n / 250}.{n % 250 + 1}");
        return cliente;
    }

    /// <summary>Cliente HTTP já autenticado como o administrador do seed.</summary>
    public async Task<HttpClient> CriarClienteAdminAsync()
    {
        var cliente = CriarCliente();
        await cliente.AutenticarComoAsync("admin@gestaoarmazem.local", "Admin@123");
        return cliente;
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await ExcluirBancoDeTesteSeExistirAsync();
    }

    private static async Task ExcluirBancoDeTesteSeExistirAsync()
    {
        await using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();

        var sql = $@"
            IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '{NomeBancoTeste}')
            BEGIN
                ALTER DATABASE [{NomeBancoTeste}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{NomeBancoTeste}];
            END";

        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
