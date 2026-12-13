using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace GestaoArmazem.IntegrationTests;

/// <summary>Pedidos de recebimento e expedição ponta a ponta (RN05, RN06, RN09).</summary>
[Collection("Integracao")]
public class PedidosApiTests
{
    private readonly IntegrationTestFixture _fixture;

    public PedidosApiTests(IntegrationTestFixture fixture) => _fixture = fixture;

    private static async Task<PedidoRecebimentoApi> CriarPedidoRecebimentoAsync(HttpClient c, Guid fornecedorId, params (Guid produtoId, int quantidade)[] itens)
    {
        var resposta = await c.PostAsJsonAsync("/api/pedidos-recebimento", new
        {
            fornecedorId,
            dataPrevista = DateTime.UtcNow.AddDays(3),
            itens = itens.Select(i => new { produtoId = i.produtoId, quantidadeEsperada = i.quantidade }).ToArray()
        });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<PedidoRecebimentoApi>();
    }

    private static async Task<PedidoExpedicaoApi> CriarPedidoExpedicaoAsync(HttpClient c, Guid clienteId, params (Guid produtoId, int quantidade)[] itens)
    {
        var resposta = await c.PostAsJsonAsync("/api/pedidos-expedicao", new
        {
            clienteId,
            dataPrevista = DateTime.UtcNow.AddDays(3),
            itens = itens.Select(i => new { produtoId = i.produtoId, quantidadeSolicitada = i.quantidade }).ToArray()
        });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<PedidoExpedicaoApi>();
    }

    private static Task<HttpResponseMessage> ConfirmarAsync(HttpClient c, Guid pedidoId, Guid itemId, int quantidade, Guid localizacaoId, Guid usuarioId)
        => c.PostAsJsonAsync($"/api/pedidos-recebimento/{pedidoId}/itens/{itemId}/confirmar-recebimento",
            new { quantidadeRecebida = quantidade, localizacaoId, usuarioId });

    private static Task<PedidoRecebimentoApi> ObterRecebimentoAsync(HttpClient c, Guid id)
        => c.GetFromJsonAsync<PedidoRecebimentoApi>($"/api/pedidos-recebimento/{id}")!;

    private static Task<PedidoExpedicaoApi> ObterExpedicaoAsync(HttpClient c, Guid id)
        => c.GetFromJsonAsync<PedidoExpedicaoApi>($"/api/pedidos-expedicao/{id}")!;

    // ---------- Recebimento ----------

    [Fact]
    public async Task Recebimento_Parcial_DepoisTotal_ConcluiOPedidoEAtualizaOEstoque_RN05()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var fornecedor = await c.CriarFornecedorAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();

        var pedido = await CriarPedidoRecebimentoAsync(c, fornecedor.Id, (produto.Id, 10));
        Assert.Equal("Pendente", pedido.Status);
        var itemId = pedido.Itens.Single().Id;

        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmarAsync(c, pedido.Id, itemId, 4, localizacao.Id, usuarioId)).StatusCode);
        var aposParcial = await ObterRecebimentoAsync(c, pedido.Id);
        Assert.Equal("EmAndamento", aposParcial.Status);
        Assert.Equal(4, aposParcial.Itens.Single().QuantidadeRecebida);
        Assert.Equal(4, await c.SaldoAsync(produto.Id, localizacao.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmarAsync(c, pedido.Id, itemId, 6, localizacao.Id, usuarioId)).StatusCode);
        var aposTotal = await ObterRecebimentoAsync(c, pedido.Id);
        Assert.Equal("Concluido", aposTotal.Status);
        Assert.NotNull(aposTotal.DataRecebimento);
        Assert.Equal(10, await c.SaldoAsync(produto.Id, localizacao.Id));

        // Pedido concluído não aceita novas confirmações nem cancelamento (RN09).
        Assert.Equal(HttpStatusCode.Conflict, (await ConfirmarAsync(c, pedido.Id, itemId, 1, localizacao.Id, usuarioId)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/pedidos-recebimento/{pedido.Id}/cancelar", null)).StatusCode);
    }

    [Fact]
    public async Task Recebimento_ComDoisItens_SoConcluiQuandoTodosEstaoCompletos_RN05()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var fornecedor = await c.CriarFornecedorAsync();
        var produtoA = await c.CriarProdutoAsync();
        var produtoB = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();

        var pedido = await CriarPedidoRecebimentoAsync(c, fornecedor.Id, (produtoA.Id, 3), (produtoB.Id, 2));
        var itemA = pedido.Itens.Single(i => i.ProdutoId == produtoA.Id).Id;
        var itemB = pedido.Itens.Single(i => i.ProdutoId == produtoB.Id).Id;

        await ConfirmarAsync(c, pedido.Id, itemA, 3, localizacao.Id, usuarioId);
        Assert.Equal("EmAndamento", (await ObterRecebimentoAsync(c, pedido.Id)).Status);

        await ConfirmarAsync(c, pedido.Id, itemB, 2, localizacao.Id, usuarioId);
        Assert.Equal("Concluido", (await ObterRecebimentoAsync(c, pedido.Id)).Status);
    }

    [Fact]
    public async Task Recebimento_ItemDeOutroPedido_Retorna409_ESemMexerNoEstoque()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var fornecedor = await c.CriarFornecedorAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var pedido1 = await CriarPedidoRecebimentoAsync(c, fornecedor.Id, (produto.Id, 5));
        var pedido2 = await CriarPedidoRecebimentoAsync(c, fornecedor.Id, (produto.Id, 5));

        var resposta = await ConfirmarAsync(c, pedido1.Id, pedido2.Itens.Single().Id, 1, localizacao.Id, await c.AdminIdAsync());

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal(0, await c.SaldoAsync(produto.Id, localizacao.Id));
    }

    [Fact]
    public async Task Recebimento_Cancelar_SoEnquantoEstiverEmAberto_RN09()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var fornecedor = await c.CriarFornecedorAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var pedido = await CriarPedidoRecebimentoAsync(c, fornecedor.Id, (produto.Id, 5));

        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync($"/api/pedidos-recebimento/{pedido.Id}/cancelar", null)).StatusCode);
        Assert.Equal("Cancelado", (await ObterRecebimentoAsync(c, pedido.Id)).Status);

        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/pedidos-recebimento/{pedido.Id}/cancelar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await ConfirmarAsync(c, pedido.Id, pedido.Itens.Single().Id, 1, localizacao.Id, await c.AdminIdAsync())).StatusCode);
    }

    [Fact]
    public async Task Recebimento_Inexistente_Retorna404()
    {
        var c = await _fixture.CriarClienteAdminAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/pedidos-recebimento/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync($"/api/pedidos-recebimento/{Guid.NewGuid()}/cancelar", null)).StatusCode);
    }

    [Fact]
    public async Task Recebimento_AparecerNaListagem_E_FornecedorComPedidoNaoPodeSerExcluido()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var fornecedor = await c.CriarFornecedorAsync();
        var produto = await c.CriarProdutoAsync();
        var pedido = await CriarPedidoRecebimentoAsync(c, fornecedor.Id, (produto.Id, 1));

        var lista = await c.GetFromJsonAsync<List<PedidoRecebimentoApi>>("/api/pedidos-recebimento?pagina=1&tamanhoPagina=200");
        Assert.Contains(lista!, p => p.Id == pedido.Id);

        Assert.Equal(HttpStatusCode.Conflict, (await c.DeleteAsync($"/api/fornecedores/{fornecedor.Id}")).StatusCode);
    }

    // ---------- Expedição ----------

    [Fact]
    public async Task Expedicao_ComSaldoSuficiente_BaixaOEstoqueEConcluiOPedido()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var cliente = await c.CriarClienteApiAsync();
        var produto = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(produto.Id, localizacao.Id, 10, usuarioId);

        var pedido = await CriarPedidoExpedicaoAsync(c, cliente.Id, (produto.Id, 4));
        Assert.Equal("Pendente", pedido.Status);

        var resposta = await c.PostAsJsonAsync($"/api/pedidos-expedicao/{pedido.Id}/expedir", new
        {
            itens = new[] { new { itemId = pedido.Itens.Single().Id, localizacaoId = localizacao.Id } },
            usuarioId
        });

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(6, await c.SaldoAsync(produto.Id, localizacao.Id));
        var depois = await ObterExpedicaoAsync(c, pedido.Id);
        Assert.Equal("Concluido", depois.Status);
        Assert.NotNull(depois.DataExpedicao);
        Assert.Equal(4, depois.Itens.Single().QuantidadeExpedida);

        // Já expedido: não expede de novo nem cancela.
        var denovo = await c.PostAsJsonAsync($"/api/pedidos-expedicao/{pedido.Id}/expedir", new
        {
            itens = new[] { new { itemId = pedido.Itens.Single().Id, localizacaoId = localizacao.Id } },
            usuarioId
        });
        Assert.Equal(HttpStatusCode.Conflict, denovo.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/pedidos-expedicao/{pedido.Id}/cancelar", null)).StatusCode);
        Assert.Equal(6, await c.SaldoAsync(produto.Id, localizacao.Id));
    }

    [Fact]
    public async Task Expedicao_FaltandoSaldoEmUmItem_NaoBaixaNenhum_TudoOuNada_RN06()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var cliente = await c.CriarClienteApiAsync();
        var comSaldo = await c.CriarProdutoAsync();
        var semSaldo = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var usuarioId = await c.AdminIdAsync();
        await c.EntradaAsync(comSaldo.Id, localizacao.Id, 10, usuarioId);

        var pedido = await CriarPedidoExpedicaoAsync(c, cliente.Id, (comSaldo.Id, 3), (semSaldo.Id, 2));

        var resposta = await c.PostAsJsonAsync($"/api/pedidos-expedicao/{pedido.Id}/expedir", new
        {
            itens = pedido.Itens.Select(i => new { itemId = i.Id, localizacaoId = localizacao.Id }).ToArray(),
            usuarioId
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        Assert.Equal(10, await c.SaldoAsync(comSaldo.Id, localizacao.Id)); // o item com saldo NÃO foi baixado
        var depois = await ObterExpedicaoAsync(c, pedido.Id);
        Assert.Equal("Pendente", depois.Status);
        Assert.All(depois.Itens, i => Assert.Equal(0, i.QuantidadeExpedida));
    }

    [Fact]
    public async Task Expedicao_SemInformarLocalizacaoDeTodosOsItens_Retorna409()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var cliente = await c.CriarClienteApiAsync();
        var produtoA = await c.CriarProdutoAsync();
        var produtoB = await c.CriarProdutoAsync();
        var localizacao = await c.LocalizacaoSeedAsync();
        var pedido = await CriarPedidoExpedicaoAsync(c, cliente.Id, (produtoA.Id, 1), (produtoB.Id, 1));

        var resposta = await c.PostAsJsonAsync($"/api/pedidos-expedicao/{pedido.Id}/expedir", new
        {
            itens = new[] { new { itemId = pedido.Itens.First().Id, localizacaoId = localizacao.Id } },
            usuarioId = await c.AdminIdAsync()
        });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Expedicao_Cancelar_SoEnquantoEstiverEmAberto_RN09()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        var cliente = await c.CriarClienteApiAsync();
        var produto = await c.CriarProdutoAsync();
        var pedido = await CriarPedidoExpedicaoAsync(c, cliente.Id, (produto.Id, 1));

        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync($"/api/pedidos-expedicao/{pedido.Id}/cancelar", null)).StatusCode);
        Assert.Equal("Cancelado", (await ObterExpedicaoAsync(c, pedido.Id)).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/pedidos-expedicao/{pedido.Id}/cancelar", null)).StatusCode);
    }

    [Fact]
    public async Task Expedicao_Inexistente_Retorna404_E_ClienteComPedidoNaoPodeSerExcluido()
    {
        var c = await _fixture.CriarClienteAdminAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/pedidos-expedicao/{Guid.NewGuid()}")).StatusCode);

        var cliente = await c.CriarClienteApiAsync();
        var produto = await c.CriarProdutoAsync();
        var pedido = await CriarPedidoExpedicaoAsync(c, cliente.Id, (produto.Id, 1));

        var lista = await c.GetFromJsonAsync<List<PedidoExpedicaoApi>>("/api/pedidos-expedicao?pagina=1&tamanhoPagina=200");
        Assert.Contains(lista!, p => p.Id == pedido.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await c.DeleteAsync($"/api/clientes/{cliente.Id}")).StatusCode);
    }
}
