using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace GestaoArmazem.IntegrationTests;

/// <summary>CRUD dos cadastros contra o SQL Server real: controller → service → Dapper → banco.</summary>
[Collection("Integracao")]
public class CadastrosApiTests
{
    private readonly IntegrationTestFixture _fixture;

    public CadastrosApiTests(IntegrationTestFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Categoria_CriarListarAtualizarExcluir()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var criada = await c.CriarCategoriaAsync();

        var lista = await c.GetFromJsonAsync<List<CategoriaApi>>("/api/categorias");
        Assert.Contains(lista!, x => x.Id == criada.Id && x.Nome == criada.Nome);

        var atualizada = await c.PutAsJsonAsync($"/api/categorias/{criada.Id}", new { nome = "Nome alterado" });
        Assert.Equal(HttpStatusCode.OK, atualizada.StatusCode);
        Assert.Equal("Nome alterado", (await atualizada.LerAsync<CategoriaApi>()).Nome);

        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/categorias/{criada.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync($"/api/categorias/{criada.Id}")).StatusCode);
    }

    [Fact]
    public async Task Categoria_ComProdutoAssociado_NaoPodeSerExcluida()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var categoria = await c.CriarCategoriaAsync();
        await c.CriarProdutoAsync(categoriaId: categoria.Id);

        var resposta = await c.DeleteAsync($"/api/categorias/{categoria.Id}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Contains("não pode ser excluída", await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Fornecedor_CriarAtualizarExcluir()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var fornecedor = await c.CriarFornecedorAsync();

        var atualizado = await c.PutAsJsonAsync($"/api/fornecedores/{fornecedor.Id}",
            new { nome = "Fornecedor renomeado", cnpj = "12.345.678/0001-90", contato = "contato@x.com" });
        Assert.Equal(HttpStatusCode.OK, atualizado.StatusCode);
        var corpo = await atualizado.LerAsync<FornecedorApi>();
        Assert.Equal("Fornecedor renomeado", corpo.Nome);
        Assert.Equal("12.345.678/0001-90", corpo.CNPJ);

        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/fornecedores/{fornecedor.Id}")).StatusCode);
    }

    [Fact]
    public async Task Cliente_CriarAtualizarExcluir()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var cliente = await c.CriarClienteApiAsync();

        var atualizado = await c.PutAsJsonAsync($"/api/clientes/{cliente.Id}",
            new { nome = "Cliente renomeado", documento = "123.456.789-00", contato = (string?)null });
        Assert.Equal(HttpStatusCode.OK, atualizado.StatusCode);
        Assert.Equal("123.456.789-00", (await atualizado.LerAsync<ClienteApi>()).Documento);

        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/clientes/{cliente.Id}")).StatusCode);
    }

    [Fact]
    public async Task Armazem_ComLocalizacoes_NaoPodeSerExcluido_ESemLocalizacoesPode()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var armazem = await c.CriarArmazemAsync();
        var localizacao = await c.CriarLocalizacaoAsync(armazem.Id);

        var bloqueado = await c.DeleteAsync($"/api/armazens/{armazem.Id}");
        Assert.Equal(HttpStatusCode.Conflict, bloqueado.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/localizacoes/{localizacao.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/armazens/{armazem.Id}")).StatusCode);
    }

    [Fact]
    public async Task Localizacao_CodigoRepetidoNoMesmoArmazem_Retorna409_MasEmOutroArmazemEhPermitido_RN04()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var armazemA = await c.CriarArmazemAsync();
        var armazemB = await c.CriarArmazemAsync();
        var codigo = ApiTeste.Unico("COD");
        await c.CriarLocalizacaoAsync(armazemA.Id, codigo);

        var duplicada = await c.PostAsJsonAsync("/api/localizacoes",
            new { armazemId = armazemA.Id, corredor = "A", prateleira = "1", nivel = "1", codigo = codigo.ToLowerInvariant() });
        Assert.Equal(HttpStatusCode.Conflict, duplicada.StatusCode);

        var emOutroArmazem = await c.CriarLocalizacaoAsync(armazemB.Id, codigo);
        Assert.Equal(armazemB.Id, emOutroArmazem.ArmazemId);
    }

    [Fact]
    public async Task Localizacao_Atualizar_NaoMudaOArmazem_E_ComEstoqueNaoPodeSerExcluida()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var armazem = await c.CriarArmazemAsync();
        var localizacao = await c.CriarLocalizacaoAsync(armazem.Id);

        var atualizada = await c.PutAsJsonAsync($"/api/localizacoes/{localizacao.Id}",
            new { corredor = "C9", prateleira = "P8", nivel = "N7", codigo = localizacao.Codigo });
        Assert.Equal(HttpStatusCode.OK, atualizada.StatusCode);
        var corpo = await atualizada.LerAsync<LocalizacaoApi>();
        Assert.Equal("C9", corpo.Corredor);
        Assert.Equal(armazem.Id, corpo.ArmazemId);

        var produto = await c.CriarProdutoAsync();
        await c.EntradaAsync(produto.Id, localizacao.Id, 3, await c.AdminIdAsync());

        Assert.Equal(HttpStatusCode.Conflict, (await c.DeleteAsync($"/api/localizacoes/{localizacao.Id}")).StatusCode);
    }

    [Fact]
    public async Task Localizacao_EmArmazemInexistente_Retorna409()
    {
        var c = await _fixture.CriarClienteAdminAsync();

        var resposta = await c.PostAsJsonAsync("/api/localizacoes",
            new { armazemId = Guid.NewGuid(), corredor = "A", prateleira = "1", nivel = "1", codigo = ApiTeste.Unico("X") });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Produto_CicloCompleto_ComSkuImutavel()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();

        var obtido = await c.GetAsync($"/api/produtos/{produto.Id}");
        Assert.Equal(HttpStatusCode.OK, obtido.StatusCode);

        var atualizado = await c.PutAsJsonAsync($"/api/produtos/{produto.Id}", new
        {
            nome = "Nome novo",
            descricao = "Descrição nova",
            categoriaId = produto.CategoriaId,
            unidadeMedida = "KG",
            codigoBarras = "789",
            estoqueMinimo = 20
        });
        Assert.Equal(HttpStatusCode.OK, atualizado.StatusCode);
        var corpo = await atualizado.LerAsync<ProdutoApi>();
        Assert.Equal(produto.SKU, corpo.SKU); // RN03: o SKU não muda na edição
        Assert.Equal("Nome novo", corpo.Nome);
        Assert.Equal(20, corpo.EstoqueMinimo);

        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/produtos/{produto.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/produtos/{produto.Id}")).StatusCode);
    }

    [Fact]
    public async Task Produto_SkuDuplicado_Retorna409_RN03()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var original = await c.CriarProdutoAsync();

        var resposta = await c.PostAsJsonAsync("/api/produtos", new
        {
            sku = original.SKU,
            nome = "Outro produto",
            descricao = (string?)null,
            categoriaId = original.CategoriaId,
            unidadeMedida = "UN",
            codigoBarras = (string?)null,
            estoqueMinimo = 1
        });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Contains(original.SKU, await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Produto_Inexistente_Retorna404()
    {
        var c = await _fixture.CriarClienteAdminAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/produtos/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync($"/api/produtos/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Produto_ComEstoque_NaoPodeSerExcluido()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        await c.EntradaAsync(produto.Id, (await c.LocalizacaoSeedAsync()).Id, 2, await c.AdminIdAsync());

        var resposta = await c.DeleteAsync($"/api/produtos/{produto.Id}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Contains("não pode ser excluído", await resposta.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Produto_Listagem_RespeitaAPaginacao()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        for (var i = 0; i < 3; i++) await c.CriarProdutoAsync();

        var primeira = await c.GetFromJsonAsync<List<ProdutoApi>>("/api/produtos?pagina=1&tamanhoPagina=2");
        var segunda = await c.GetFromJsonAsync<List<ProdutoApi>>("/api/produtos?pagina=2&tamanhoPagina=2");

        Assert.Equal(2, primeira!.Count);
        Assert.NotEmpty(segunda!);
        Assert.Empty(primeira.Select(p => p.Id).Intersect(segunda!.Select(p => p.Id)));
    }
}
