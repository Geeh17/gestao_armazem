using Xunit;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace GestaoArmazem.IntegrationTests;

// ---------- Modelos de resposta usados pelos testes ----------
public record TokenApi(string Token, DateTime ExpiraEm, string RefreshToken);
public record ErroApi(string Erro);
public record CategoriaApi(Guid Id, string Nome);
public record ProdutoApi(Guid Id, string SKU, string Nome, string? Descricao, Guid CategoriaId, string UnidadeMedida, string? CodigoBarras, int EstoqueMinimo);
public record FornecedorApi(Guid Id, string Nome, string? CNPJ, string? Contato);
public record ClienteApi(Guid Id, string Nome, string? Documento, string? Contato);
public record ArmazemApi(Guid Id, string Nome, string? Endereco);
public record LocalizacaoApi(Guid Id, Guid ArmazemId, string Corredor, string Prateleira, string Nivel, string Codigo);
public record EstoqueApi(Guid ProdutoId, Guid LocalizacaoId, int Quantidade);
public record UsuarioApi(Guid Id, string Nome, string Email, Guid PerfilId, string PerfilNome);
public record PerfilApi(Guid Id, string Nome);
public record ItemRecebimentoApi(Guid Id, Guid ProdutoId, int QuantidadeEsperada, int QuantidadeRecebida);
public record PedidoRecebimentoApi(Guid Id, Guid FornecedorId, string Status, DateTime DataPrevista, DateTime? DataRecebimento, List<ItemRecebimentoApi> Itens);
public record ItemExpedicaoApi(Guid Id, Guid ProdutoId, int QuantidadeSolicitada, int QuantidadeExpedida);
public record PedidoExpedicaoApi(Guid Id, Guid ClienteId, string Status, DateTime DataPrevista, DateTime? DataExpedicao, List<ItemExpedicaoApi> Itens);
public record EstoqueBaixoApi(Guid ProdutoId, string Sku, string Nome, int SaldoTotal, int EstoqueMinimo);
public record MovimentacaoRelatorioApi(Guid Id, Guid ProdutoId, Guid? LocalizacaoOrigemId, Guid? LocalizacaoDestinoId, int Quantidade, string Tipo, DateTime Data, Guid UsuarioId);

/// <summary>Atalhos para montar cenários nos testes de integração sem repetir boilerplate HTTP.</summary>
public static class ApiTeste
{
    public static string Unico(string prefixo) => $"{prefixo}-{Guid.NewGuid():N}"[..Math.Min(40, prefixo.Length + 9)];

    public static async Task<T> LerAsync<T>(this HttpResponseMessage resposta)
    {
        var valor = await resposta.Content.ReadFromJsonAsync<T>();
        return valor ?? throw new InvalidOperationException($"Resposta vazia ({(int)resposta.StatusCode}).");
    }

    public static async Task<string> MensagemDeErroAsync(this HttpResponseMessage resposta)
        => (await resposta.Content.ReadFromJsonAsync<ErroApi>())?.Erro ?? string.Empty;

    public static async Task<TokenApi> AutenticarComoAsync(this HttpClient cliente, string email, string senha)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/auth/login", new { email, senha });
        resposta.EnsureSuccessStatusCode();
        var token = await resposta.LerAsync<TokenApi>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return token;
    }

    // ---------- Cadastros ----------

    public static async Task<CategoriaApi> CriarCategoriaAsync(this HttpClient c, string? nome = null)
    {
        var r = await c.PostAsJsonAsync("/api/categorias", new { nome = nome ?? Unico("Cat") });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LerAsync<CategoriaApi>();
    }

    public static async Task<Guid> CategoriaSeedAsync(this HttpClient c)
        => (await c.GetFromJsonAsync<List<CategoriaApi>>("/api/categorias"))!.First().Id;

    public static async Task<ProdutoApi> CriarProdutoAsync(this HttpClient c, int estoqueMinimo = 5, Guid? categoriaId = null, string? sku = null)
    {
        var r = await c.PostAsJsonAsync("/api/produtos", new
        {
            sku = sku ?? Unico("SKU"),
            nome = Unico("Produto"),
            descricao = (string?)null,
            categoriaId = categoriaId ?? await c.CategoriaSeedAsync(),
            unidadeMedida = "UN",
            codigoBarras = (string?)null,
            estoqueMinimo
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LerAsync<ProdutoApi>();
    }

    public static async Task<FornecedorApi> CriarFornecedorAsync(this HttpClient c)
    {
        var r = await c.PostAsJsonAsync("/api/fornecedores", new { nome = Unico("Forn"), cnpj = (string?)null, contato = (string?)null });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LerAsync<FornecedorApi>();
    }

    public static async Task<ClienteApi> CriarClienteApiAsync(this HttpClient c)
    {
        var r = await c.PostAsJsonAsync("/api/clientes", new { nome = Unico("Cli"), documento = (string?)null, contato = (string?)null });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LerAsync<ClienteApi>();
    }

    public static async Task<ArmazemApi> CriarArmazemAsync(this HttpClient c)
    {
        var r = await c.PostAsJsonAsync("/api/armazens", new { nome = Unico("Arm"), endereco = (string?)null });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LerAsync<ArmazemApi>();
    }

    public static async Task<LocalizacaoApi> LocalizacaoSeedAsync(this HttpClient c)
        => (await c.GetFromJsonAsync<List<LocalizacaoApi>>("/api/localizacoes"))!.First(l => l.Codigo == "A1-P1-N1");

    public static async Task<LocalizacaoApi> CriarLocalizacaoAsync(this HttpClient c, Guid armazemId, string? codigo = null)
    {
        var r = await c.PostAsJsonAsync("/api/localizacoes", new
        {
            armazemId,
            corredor = "Z1",
            prateleira = "P9",
            nivel = "N9",
            codigo = codigo ?? Unico("LOC")
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LerAsync<LocalizacaoApi>();
    }

    public static async Task<Guid> AdminIdAsync(this HttpClient c)
        => (await c.GetFromJsonAsync<List<UsuarioApi>>("/api/usuarios"))!.First(u => u.Email == "admin@gestaoarmazem.local").Id;

    // ---------- Estoque ----------

    public static async Task<int> SaldoAsync(this HttpClient c, Guid produtoId, Guid localizacaoId)
    {
        var saldos = await c.GetFromJsonAsync<List<EstoqueApi>>($"/api/estoque?produtoId={produtoId}");
        return saldos!.FirstOrDefault(s => s.LocalizacaoId == localizacaoId)?.Quantidade ?? 0;
    }

    public static async Task EntradaAsync(this HttpClient c, Guid produtoId, Guid localizacaoId, int quantidade, Guid usuarioId)
    {
        var r = await c.PostAsJsonAsync("/api/movimentacoes/entrada", new { produtoId, localizacaoId, quantidade, usuarioId });
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
    }
}
