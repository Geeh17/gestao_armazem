using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Interfaces;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Enums;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class PedidoRecebimentoServiceCasosExtraTests
{
    private readonly Mock<IPedidoRecebimentoRepository> _pedidoRepository = new();
    private readonly Mock<IMovimentacaoService> _movimentacaoService = new();
    private readonly PedidoRecebimentoService _sut;

    private readonly Guid _pedidoId = Guid.NewGuid();
    private readonly Guid _localizacaoId = Guid.NewGuid();
    private readonly Guid _usuarioId = Guid.NewGuid();

    public PedidoRecebimentoServiceCasosExtraTests()
    {
        _sut = new PedidoRecebimentoService(_pedidoRepository.Object, _movimentacaoService.Object);
    }

    private void PedidoComStatus(StatusPedido status)
        => _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId))
            .ReturnsAsync(new PedidoRecebimento { Id = _pedidoId, Status = status });

    private ItemPedidoRecebimento Item(int esperada, int recebida, Guid? pedidoId = null) => new()
    {
        Id = Guid.NewGuid(),
        PedidoRecebimentoId = pedidoId ?? _pedidoId,
        ProdutoId = Guid.NewGuid(),
        QuantidadeEsperada = esperada,
        QuantidadeRecebida = recebida,
    };

    private ConfirmarRecebimentoItemDto Confirmar(int quantidade) => new(quantidade, _localizacaoId, _usuarioId);

    // ---------- Consultas ----------

    [Fact]
    public async Task ObterPorIdAsync_Inexistente_DeveRetornarNull()
    {
        _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId)).ReturnsAsync((PedidoRecebimento?)null);

        Assert.Null(await _sut.ObterPorIdAsync(_pedidoId));
    }

    [Fact]
    public async Task ObterPorIdAsync_Existente_DeveTrazerOsItens()
    {
        PedidoComStatus(StatusPedido.EmAndamento);
        var item = Item(10, 4);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { item });

        var dto = await _sut.ObterPorIdAsync(_pedidoId);

        Assert.NotNull(dto);
        Assert.Equal("EmAndamento", dto!.Status);
        var itemDto = Assert.Single(dto.Itens);
        Assert.Equal(10, itemDto.QuantidadeEsperada);
        Assert.Equal(4, itemDto.QuantidadeRecebida);
    }

    [Fact]
    public async Task ListarAsync_DeveCarregarOsItensDeCadaPedido()
    {
        var p1 = new PedidoRecebimento { Id = Guid.NewGuid(), Status = StatusPedido.Pendente };
        var p2 = new PedidoRecebimento { Id = Guid.NewGuid(), Status = StatusPedido.Concluido };
        _pedidoRepository.Setup(r => r.ListarAsync(1, 20)).ReturnsAsync(new[] { p1, p2 });
        _pedidoRepository.Setup(r => r.ObterItensAsync(p1.Id)).ReturnsAsync(new[] { Item(5, 0, p1.Id) });
        _pedidoRepository.Setup(r => r.ObterItensAsync(p2.Id)).ReturnsAsync(new[] { Item(2, 2, p2.Id), Item(3, 3, p2.Id) });

        var resultado = (await _sut.ListarAsync(1, 20)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Single(resultado[0].Itens);
        Assert.Equal(2, resultado[1].Itens.Count);
    }

    [Fact]
    public async Task CriarAsync_DeveCriarItensComQuantidadeRecebidaZero()
    {
        var produtoId = Guid.NewGuid();
        var dto = new CriarPedidoRecebimentoDto(Guid.NewGuid(), DateTime.UtcNow,
            new List<ItemPedidoRecebimentoInputDto> { new(produtoId, 8) });

        var resultado = await _sut.CriarAsync(dto);

        var item = Assert.Single(resultado.Itens);
        Assert.Equal(produtoId, item.ProdutoId);
        Assert.Equal(8, item.QuantidadeEsperada);
        Assert.Equal(0, item.QuantidadeRecebida);
        Assert.Null(resultado.DataRecebimento);
    }

    // ---------- Confirmar recebimento ----------

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_PedidoInexistente_DeveLancarNotFoundException()
    {
        _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId)).ReturnsAsync((PedidoRecebimento?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ConfirmarRecebimentoItemAsync(_pedidoId, Guid.NewGuid(), Confirmar(1)));
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_PedidoCancelado_DeveLancarInvalidOperationException()
    {
        PedidoComStatus(StatusPedido.Cancelado);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ConfirmarRecebimentoItemAsync(_pedidoId, Guid.NewGuid(), Confirmar(1)));

        _movimentacaoService.Verify(m => m.RegistrarEntradaAsync(It.IsAny<MovimentacaoEntradaDto>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_ItemInexistente_DeveLancarNotFoundException()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var itemId = Guid.NewGuid();
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(itemId)).ReturnsAsync((ItemPedidoRecebimento?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ConfirmarRecebimentoItemAsync(_pedidoId, itemId, Confirmar(1)));
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_ItemDeOutroPedido_DeveLancarInvalidOperationException()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var itemDeOutro = Item(5, 0, pedidoId: Guid.NewGuid());
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(itemDeOutro.Id)).ReturnsAsync(itemDeOutro);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ConfirmarRecebimentoItemAsync(_pedidoId, itemDeOutro.Id, Confirmar(1)));

        _movimentacaoService.Verify(m => m.RegistrarEntradaAsync(It.IsAny<MovimentacaoEntradaDto>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ConfirmarRecebimentoItemAsync_QuantidadeNaoPositiva_DeveLancarInvalidOperationException(int quantidade)
    {
        PedidoComStatus(StatusPedido.Pendente);
        var item = Item(5, 0);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(item.Id)).ReturnsAsync(item);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ConfirmarRecebimentoItemAsync(_pedidoId, item.Id, Confirmar(quantidade)));

        _movimentacaoService.Verify(m => m.RegistrarEntradaAsync(It.IsAny<MovimentacaoEntradaDto>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_DeveDarEntradaNoEstoqueNaLocalizacaoInformada()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var item = Item(10, 0);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(item.Id)).ReturnsAsync(item);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { item });

        await _sut.ConfirmarRecebimentoItemAsync(_pedidoId, item.Id, Confirmar(4));

        _movimentacaoService.Verify(m => m.RegistrarEntradaAsync(It.Is<MovimentacaoEntradaDto>(e =>
            e.ProdutoId == item.ProdutoId && e.LocalizacaoId == _localizacaoId &&
            e.Quantidade == 4 && e.UsuarioId == _usuarioId)), Times.Once);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_PrimeiroRecebimentoParcial_DeveMudarPedidoDePendenteParaEmAndamento()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var item = Item(10, 0);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(item.Id)).ReturnsAsync(item);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { item });

        await _sut.ConfirmarRecebimentoItemAsync(_pedidoId, item.Id, Confirmar(3));

        _pedidoRepository.Verify(r => r.AtualizarQuantidadeRecebidaAsync(item.Id, 3), Times.Once);
        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(_pedidoId, StatusPedido.EmAndamento, null), Times.Once);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_PedidoJaEmAndamentoENaoCompleto_NaoDeveReescreverOStatus()
    {
        PedidoComStatus(StatusPedido.EmAndamento);
        var item = Item(10, 2);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(item.Id)).ReturnsAsync(item);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { item });

        await _sut.ConfirmarRecebimentoItemAsync(_pedidoId, item.Id, Confirmar(3));

        _pedidoRepository.Verify(r => r.AtualizarQuantidadeRecebidaAsync(item.Id, 5), Times.Once);
        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(It.IsAny<Guid>(), It.IsAny<StatusPedido>(), It.IsAny<DateTime?>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_AcumulaQuantidadeEConcluiQuandoCompletaOItem()
    {
        PedidoComStatus(StatusPedido.EmAndamento);
        var item = Item(10, 4);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(item.Id)).ReturnsAsync(item);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { item });

        await _sut.ConfirmarRecebimentoItemAsync(_pedidoId, item.Id, Confirmar(6));

        _pedidoRepository.Verify(r => r.AtualizarQuantidadeRecebidaAsync(item.Id, 10), Times.Once);
        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(_pedidoId, StatusPedido.Concluido, It.Is<DateTime?>(d => d.HasValue)), Times.Once);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_RecebimentoAcimaDoEsperado_TambemConclui()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var item = Item(10, 0);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(item.Id)).ReturnsAsync(item);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { item });

        await _sut.ConfirmarRecebimentoItemAsync(_pedidoId, item.Id, Confirmar(12));

        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(_pedidoId, StatusPedido.Concluido, It.IsAny<DateTime?>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_ComOutroItemPendente_NaoDeveConcluirOPedido()
    {
        // RN05: o pedido só fecha quando TODOS os itens estiverem completos.
        PedidoComStatus(StatusPedido.EmAndamento);
        var itemA = Item(5, 0);
        var itemB = Item(5, 1);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(itemA.Id)).ReturnsAsync(itemA);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { itemA, itemB });

        await _sut.ConfirmarRecebimentoItemAsync(_pedidoId, itemA.Id, Confirmar(5));

        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(_pedidoId, StatusPedido.Concluido, It.IsAny<DateTime?>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmarRecebimentoItemAsync_ComTodosOsOutrosItensCompletos_DeveConcluirOPedido()
    {
        PedidoComStatus(StatusPedido.EmAndamento);
        var itemA = Item(5, 0);
        var itemB = Item(5, 5);
        _pedidoRepository.Setup(r => r.ObterItemPorIdAsync(itemA.Id)).ReturnsAsync(itemA);
        _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(new[] { itemA, itemB });

        await _sut.ConfirmarRecebimentoItemAsync(_pedidoId, itemA.Id, Confirmar(5));

        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(_pedidoId, StatusPedido.Concluido, It.IsAny<DateTime?>()), Times.Once);
    }

    // ---------- Cancelamento (RN09) ----------

    [Fact]
    public async Task CancelarAsync_PedidoInexistente_DeveLancarNotFoundException()
    {
        _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId)).ReturnsAsync((PedidoRecebimento?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CancelarAsync(_pedidoId));
    }

    [Fact]
    public async Task CancelarAsync_PedidoEmAndamento_DeveCancelar()
    {
        PedidoComStatus(StatusPedido.EmAndamento);

        await _sut.CancelarAsync(_pedidoId);

        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(_pedidoId, StatusPedido.Cancelado, null), Times.Once);
    }

    [Fact]
    public async Task CancelarAsync_PedidoJaCancelado_DeveLancarInvalidOperationException()
    {
        PedidoComStatus(StatusPedido.Cancelado);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CancelarAsync(_pedidoId));

        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(It.IsAny<Guid>(), It.IsAny<StatusPedido>(), It.IsAny<DateTime?>()), Times.Never);
    }
}
