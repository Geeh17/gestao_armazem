using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace GestaoArmazem.IntegrationTests;

/// <summary>Movimentações de estoque e relatórios contra o banco real (RN01, RN02, RN08).</summary>
[Collection("Integracao")]
public class MovimentacoesApiTests
{
    private readonly IntegrationTestFixture _fixture;

    public MovimentacoesApiTests(IntegrationTestFixture fixture) => _fixture = fixture;

    private static Task<HttpResponseMessage> TransferirAsync(HttpClient c, Guid produtoId, Guid origem, Guid destino, int quantidade, Guid usuarioId)
        => c.PostAsJsonAsync("/api/movimentacoes/transferencia",
            new { produtoId, localizacaoOrigemId = origem, localizacaoDestinoId = destino, quantidade, usuarioId });

    private static Task<HttpResponseMessage> AjustarAsync(HttpClient c, Guid produtoId, Guid localizacaoId, int contada, Guid usuarioId, string? motivo = null)
        => c.PostAsJsonAsync("/api/movimentacoes/ajuste",
            new { produtoId, localizacaoId, quantidadeContada = contada, usuarioId, motivo });

    [Fact]
    public async Task Transferencia_MoveOSaldoEntreLocalizacoes_RN08()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var origem = await c.LocalizacaoSeedAsync();
        var destino = await c.CriarLocalizacaoAsync(origem.ArmazemId);
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, origem.Id, 10, usuarioId);

        var resposta = await TransferirAsync(c, produto.Id, origem.Id, destino.Id, 4, usuarioId);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(6, await c.SaldoAsync(produto.Id, origem.Id));
        Assert.Equal(4, await c.SaldoAsync(produto.Id, destino.Id));
    }

    [Fact]
    public async Task Transferencia_ComSaldoInsuficiente_Retorna422_ENaoAlteraNenhumSaldo_RN01_RN08()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var origem = await c.LocalizacaoSeedAsync();
        var destino = await c.CriarLocalizacaoAsync(origem.ArmazemId);
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, origem.Id, 3, usuarioId);

        var resposta = await TransferirAsync(c, produto.Id, origem.Id, destino.Id, 100, usuarioId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        Assert.Equal(3, await c.SaldoAsync(produto.Id, origem.Id));
        Assert.Equal(0, await c.SaldoAsync(produto.Id, destino.Id));
    }

    [Fact]
    public async Task Saida_ComSaldoExatamenteIgual_ZeraOEstoque_ESaidaSeguinteEhRecusada()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, localizacao.Id, 5, usuarioId);

        var saida = await c.PostAsJsonAsync("/api/movimentacoes/saida",
            new { produtoId = produto.Id, localizacaoId = localizacao.Id, quantidade = 5, usuarioId });
        Assert.Equal(HttpStatusCode.NoContent, saida.StatusCode);
        Assert.Equal(0, await c.SaldoAsync(produto.Id, localizacao.Id));

        var outra = await c.PostAsJsonAsync("/api/movimentacoes/saida",
            new { produtoId = produto.Id, localizacaoId = localizacao.Id, quantidade = 1, usuarioId });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, outra.StatusCode);
    }

    [Fact]
    public async Task Ajuste_CorrigeOSaldoParaAContagem_ParaCimaEParaBaixo()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, localizacao.Id, 5, usuarioId);

        Assert.Equal(HttpStatusCode.NoContent, (await AjustarAsync(c, produto.Id, localizacao.Id, 8, usuarioId, "Achado na contagem")).StatusCode);
        Assert.Equal(8, await c.SaldoAsync(produto.Id, localizacao.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await AjustarAsync(c, produto.Id, localizacao.Id, 3, usuarioId)).StatusCode);
        Assert.Equal(3, await c.SaldoAsync(produto.Id, localizacao.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await AjustarAsync(c, produto.Id, localizacao.Id, 3, usuarioId)).StatusCode);
        Assert.Equal(3, await c.SaldoAsync(produto.Id, localizacao.Id));
    }

    [Fact]
    public async Task Ajuste_SemSaldoAnterior_TrataComoZero()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();

        var resposta = await AjustarAsync(c, produto.Id, localizacao.Id, 7, await c.AdminIdAsync());

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(7, await c.SaldoAsync(produto.Id, localizacao.Id));
    }

    [Fact]
    public async Task RelatorioDeMovimentacoes_FiltraPorProdutoETipo_E_RegistraCadaOperacao_RN02()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, localizacao.Id, 10, usuarioId);
        await c.PostAsJsonAsync("/api/movimentacoes/saida",
            new { produtoId = produto.Id, localizacaoId = localizacao.Id, quantidade = 4, usuarioId });

        var todas = await c.GetFromJsonAsync<List<MovimentacaoRelatorioApi>>($"/api/relatorios/movimentacoes?produtoId={produto.Id}");
        Assert.Equal(2, todas!.Count);
        Assert.All(todas, m => Assert.Equal(produto.Id, m.ProdutoId));

        var entradas = await c.GetFromJsonAsync<List<MovimentacaoRelatorioApi>>($"/api/relatorios/movimentacoes?produtoId={produto.Id}&tipo=Entrada");
        var entrada = Assert.Single(entradas!);
        Assert.Equal("Entrada", entrada.Tipo);
        Assert.Equal(10, entrada.Quantidade);
        Assert.Equal(localizacao.Id, entrada.LocalizacaoDestinoId);
        Assert.Equal(usuarioId, entrada.UsuarioId);

        var saidas = await c.GetFromJsonAsync<List<MovimentacaoRelatorioApi>>($"/api/relatorios/movimentacoes?produtoId={produto.Id}&tipo=Saida");
        Assert.Equal(localizacao.Id, Assert.Single(saidas!).LocalizacaoOrigemId);
    }

    [Fact]
    public async Task RelatorioDeMovimentacoes_TipoInvalidoEhIgnorado_E_RespeitaAPaginacao()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, localizacao.Id, 1, usuarioId);
        await c.EntradaAsync(produto.Id, localizacao.Id, 1, usuarioId);
        await c.EntradaAsync(produto.Id, localizacao.Id, 1, usuarioId);

        var semFiltroDeTipo = await c.GetFromJsonAsync<List<MovimentacaoRelatorioApi>>($"/api/relatorios/movimentacoes?produtoId={produto.Id}&tipo=inexistente");
        Assert.Equal(3, semFiltroDeTipo!.Count);

        var pagina1 = await c.GetFromJsonAsync<List<MovimentacaoRelatorioApi>>($"/api/relatorios/movimentacoes?produtoId={produto.Id}&pagina=1&tamanhoPagina=2");
        var pagina2 = await c.GetFromJsonAsync<List<MovimentacaoRelatorioApi>>($"/api/relatorios/movimentacoes?produtoId={produto.Id}&pagina=2&tamanhoPagina=2");
        Assert.Equal(2, pagina1!.Count);
        Assert.Single(pagina2!);
    }

    [Fact]
    public async Task RelatorioDeEstoqueBaixo_ListaProdutoAbaixoDoMinimo_ESomeQuandoOSaldoSobe()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync(estoqueMinimo: 5);
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, localizacao.Id, 2, usuarioId);

        var antes = await c.GetFromJsonAsync<List<EstoqueBaixoApi>>("/api/relatorios/estoque-baixo");
        var item = Assert.Single(antes!, x => x.ProdutoId == produto.Id);
        Assert.Equal(2, item.SaldoTotal);
        Assert.Equal(5, item.EstoqueMinimo);

        await c.EntradaAsync(produto.Id, localizacao.Id, 20, usuarioId);

        var depois = await c.GetFromJsonAsync<List<EstoqueBaixoApi>>("/api/relatorios/estoque-baixo");
        Assert.DoesNotContain(depois!, x => x.ProdutoId == produto.Id);
    }

    [Fact]
    public async Task Estoque_DeProdutoSemMovimentacao_RetornaListaVazia()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var produto = await c.CriarProdutoAsync();

        var saldos = await c.GetFromJsonAsync<List<EstoqueApi>>($"/api/estoque?produtoId={produto.Id}");

        Assert.Empty(saldos!);
    }
}
