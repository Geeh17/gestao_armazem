using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace GestaoArmazem.IntegrationTests;

/// <summary>
/// Garante que os validators (FluentValidation) são realmente executados nas requisições HTTP —
/// retornando 400 com a mensagem — e não apenas registrados no DI.
/// Dependem do ValidacaoActionFilter estar registrado em AddControllers (ver README do pacote).
/// </summary>
[Collection("Integracao")]
public class ValidacaoApiTests
{
    private readonly IntegrationTestFixture _fixture;

    public ValidacaoApiTests(IntegrationTestFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Categoria_SemNome_Retorna400()
    {
        var c = await _fixture.CriarClienteAdminAsync();

        var resposta = await c.PostAsJsonAsync("/api/categorias", new { nome = "" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Produto_ComEstoqueMinimoNegativo_Retorna400ComMensagem()
    {
        var c = await _fixture.CriarClienteAdminAsync();

        var resposta = await c.PostAsJsonAsync("/api/produtos", new
        {
            sku = ApiTeste.Unico("SKU"),
            nome = "Produto",
            descricao = (string?)null,
            categoriaId = await c.CategoriaSeedAsync(),
            unidadeMedida = "UN",
            codigoBarras = (string?)null,
            estoqueMinimo = -1
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("estoque mínimo não pode ser negativo", await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Produto_SemSku_Retorna400()
    {
        var c = await _fixture.CriarClienteAdminAsync();

        var resposta = await c.PostAsJsonAsync("/api/produtos", new
        {
            sku = "",
            nome = "Produto",
            descricao = (string?)null,
            categoriaId = await c.CategoriaSeedAsync(),
            unidadeMedida = "UN",
            codigoBarras = (string?)null,
            estoqueMinimo = 0
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("SKU", await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Entrada_ComQuantidadeZero_Retorna400()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();

        var resposta = await c.PostAsJsonAsync("/api/movimentacoes/entrada", new
        {
            produtoId = produto.Id,
            localizacaoId = (await c.LocalizacaoSeedAsync()).Id,
            quantidade = 0,
            usuarioId = await c.AdminIdAsync()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Transferencia_ComOrigemIgualAoDestino_Retorna400()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();

        var resposta = await c.PostAsJsonAsync("/api/movimentacoes/transferencia", new
        {
            produtoId = produto.Id,
            localizacaoOrigemId = localizacao.Id,
            localizacaoDestinoId = localizacao.Id,
            quantidade = 1,
            usuarioId = await c.AdminIdAsync()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("diferente", await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Ajuste_ComContagemNegativa_Retorna400()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();

        var resposta = await c.PostAsJsonAsync("/api/movimentacoes/ajuste", new
        {
            produtoId = produto.Id,
            localizacaoId = (await c.LocalizacaoSeedAsync()).Id,
            quantidadeContada = -4,
            usuarioId = await c.AdminIdAsync()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task PedidoRecebimento_SemItens_Retorna400()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var fornecedor = await c.CriarFornecedorAsync();

        var resposta = await c.PostAsJsonAsync("/api/pedidos-recebimento", new
        {
            fornecedorId = fornecedor.Id,
            dataPrevista = DateTime.UtcNow.AddDays(1),
            itens = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("ao menos um item", await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Usuario_ComSenhaCurta_Retorna400()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var perfil = (await c.GetFromJsonAsync<List<PerfilApi>>("/api/perfis"))!.First();

        var resposta = await c.PostAsJsonAsync("/api/usuarios", new
        {
            nome = "Fulano",
            email = $"{ApiTeste.Unico("u")}@teste.com",
            senha = "curta",
            perfilId = perfil.Id
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("ao menos 8 caracteres", await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Login_ComEmailMalFormado_Retorna400()
    {
        var c = _fixture.CriarCliente();

        var resposta = await c.PostAsJsonAsync("/api/auth/login", new { email = "isso-nao-e-email", senha = "qualquer" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
