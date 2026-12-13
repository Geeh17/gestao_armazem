using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Enums;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class PedidoExpedicaoServiceCasosExtraTests
{
    private readonly Mock<IPedidoExpedicaoRepository> _pedidoRepository = new();
    private readonly Mock<IEstoqueRepository> _estoqueRepository = new();
    private readonly Mock<IMovimentacaoEstoqueRepository> _movimentacaoRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly PedidoExpedicaoService _sut;

    private readonly Guid _pedidoId = Guid.NewGuid();
    private readonly Guid _usuarioId = Guid.NewGuid();

    public PedidoExpedicaoServiceCasosExtraTests()
    {
        _sut = new PedidoExpedicaoService(
            _pedidoRepository.Object, _estoqueRepository.Object, _movimentacaoRepository.Object, _unitOfWork.Object);
    }

    private void PedidoComStatus(StatusPedido status)
        => _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId))
            .ReturnsAsync(new PedidoExpedicao { Id = _pedidoId, Status = status });

    private ItemPedidoExpedicao Item(int solicitada, int expedida = 0) => new()
    {
        Id = Guid.NewGuid(),
        PedidoExpedicaoId = _pedidoId,
        ProdutoId = Guid.NewGuid(),
        QuantidadeSolicitada = solicitada,
        QuantidadeExpedida = expedida,
    };

    private void Itens(params ItemPedidoExpedicao[] itens)
        => _pedidoRepository.Setup(r => r.ObterItensAsync(_pedidoId)).ReturnsAsync(itens);

    // ---------- Consultas / criação ----------

    [Fact]
    public async Task ObterPorIdAsync_Inexistente_DeveRetornarNull()
    {
        _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId)).ReturnsAsync((PedidoExpedicao?)null);

        Assert.Null(await _sut.ObterPorIdAsync(_pedidoId));
    }

    [Fact]
    public async Task ObterPorIdAsync_Existente_DeveTrazerOsItens()
    {
        PedidoComStatus(StatusPedido.Pendente);
        Itens(Item(6, 2));

        var dto = await _sut.ObterPorIdAsync(_pedidoId);

        Assert.NotNull(dto);
        var item = Assert.Single(dto!.Itens);
        Assert.Equal(6, item.QuantidadeSolicitada);
        Assert.Equal(2, item.QuantidadeExpedida);
    }

    [Fact]
    public async Task ListarAsync_DeveCarregarOsItensDeCadaPedido()
    {
        var p1 = new PedidoExpedicao { Id = Guid.NewGuid() };
        var p2 = new PedidoExpedicao { Id = Guid.NewGuid() };
        _pedidoRepository.Setup(r => r.ListarAsync(2, 10)).ReturnsAsync(new[] { p1, p2 });
        _pedidoRepository.Setup(r => r.ObterItensAsync(p1.Id)).ReturnsAsync(new[] { Item(1) });
        _pedidoRepository.Setup(r => r.ObterItensAsync(p2.Id)).ReturnsAsync(new[] { Item(1), Item(2) });

        var resultado = (await _sut.ListarAsync(2, 10)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Single(resultado[0].Itens);
        Assert.Equal(2, resultado[1].Itens.Count);
    }

    [Fact]
    public async Task CriarAsync_DeveCriarPedidoPendenteComItensSemNadaExpedido()
    {
        var produtoId = Guid.NewGuid();
        var clienteId = Guid.NewGuid();
        var dto = new CriarPedidoExpedicaoDto(clienteId, DateTime.UtcNow,
            new List<ItemPedidoExpedicaoInputDto> { new(produtoId, 7) });

        var resultado = await _sut.CriarAsync(dto);

        Assert.Equal("Pendente", resultado.Status);
        Assert.Equal(clienteId, resultado.ClienteId);
        Assert.Null(resultado.DataExpedicao);
        var item = Assert.Single(resultado.Itens);
        Assert.Equal(7, item.QuantidadeSolicitada);
        Assert.Equal(0, item.QuantidadeExpedida);
    }

    // ---------- Expedição (RN06) ----------

    [Fact]
    public async Task ExpedirAsync_PedidoInexistente_DeveLancarNotFoundException()
    {
        _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId)).ReturnsAsync((PedidoExpedicao?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new(), _usuarioId)));

        _unitOfWork.Verify(u => u.IniciarTransacaoAsync(), Times.Never);
    }

    [Fact]
    public async Task ExpedirAsync_PedidoCancelado_DeveLancarInvalidOperationException()
    {
        PedidoComStatus(StatusPedido.Cancelado);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new(), _usuarioId)));

        _unitOfWork.Verify(u => u.IniciarTransacaoAsync(), Times.Never);
    }

    [Fact]
    public async Task ExpedirAsync_PedidoSemItens_DeveLancarInvalidOperationException()
    {
        PedidoComStatus(StatusPedido.Pendente);
        Itens();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new(), _usuarioId)));

        _unitOfWork.Verify(u => u.IniciarTransacaoAsync(), Times.Never);
    }

    [Fact]
    public async Task ExpedirAsync_DeveBaixarSomenteOQueFaltaExpedirDeCadaItem()
    {
        PedidoComStatus(StatusPedido.EmAndamento);
        var item = Item(solicitada: 10, expedida: 3);
        Itens(item);
        var localizacaoId = Guid.NewGuid();
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(item.ProdutoId, localizacaoId, 7)).ReturnsAsync(true);

        await _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new() { new(item.Id, localizacaoId) }, _usuarioId));

        _estoqueRepository.Verify(e => e.TentarDecrementarAsync(item.ProdutoId, localizacaoId, 7), Times.Once);
        _pedidoRepository.Verify(r => r.AtualizarQuantidadeExpedidaAsync(item.Id, 10), Times.Once);
    }

    [Fact]
    public async Task ExpedirAsync_DeveRegistrarUmaMovimentacaoDeSaidaPorItem()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var itemA = Item(4);
        var itemB = Item(6);
        Itens(itemA, itemB);
        var locA = Guid.NewGuid();
        var locB = Guid.NewGuid();
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>())).ReturnsAsync(true);

        await _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new() { new(itemA.Id, locA), new(itemB.Id, locB) }, _usuarioId));

        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.Is<MovimentacaoEstoque>(x =>
            x.Tipo == TipoMovimentacao.Saida && x.ProdutoId == itemA.ProdutoId && x.LocalizacaoOrigemId == locA &&
            x.Quantidade == 4 && x.UsuarioId == _usuarioId && x.LocalizacaoDestinoId == null)), Times.Once);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.Is<MovimentacaoEstoque>(x =>
            x.Tipo == TipoMovimentacao.Saida && x.ProdutoId == itemB.ProdutoId && x.LocalizacaoOrigemId == locB && x.Quantidade == 6)), Times.Once);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ExpedirAsync_Sucesso_DeveConcluirOPedidoEConfirmarATransacaoUmaVez()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var item = Item(2);
        Itens(item);
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>())).ReturnsAsync(true);

        await _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new() { new(item.Id, Guid.NewGuid()) }, _usuarioId));

        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(_pedidoId, StatusPedido.Concluido, It.Is<DateTime?>(d => d.HasValue)), Times.Once);
        _unitOfWork.Verify(u => u.IniciarTransacaoAsync(), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Once);
        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Never);
    }

    [Fact]
    public async Task ExpedirAsync_SaldoInsuficiente_DeveLancarSaldoInsuficienteExceptionEDesfazer()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var item = Item(5);
        Itens(item);
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<SaldoInsuficienteException>(() =>
            _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new() { new(item.Id, Guid.NewGuid()) }, _usuarioId)));

        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Never);
        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(It.IsAny<Guid>(), It.IsAny<StatusPedido>(), It.IsAny<DateTime?>()), Times.Never);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()), Times.Never);
    }

    [Fact]
    public async Task ExpedirAsync_FalhaInesperadaNoMeioDoProcesso_DeveDesfazerEPropagarOErro()
    {
        PedidoComStatus(StatusPedido.Pendente);
        var item = Item(5);
        Itens(item);
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>())).ReturnsAsync(true);
        _movimentacaoRepository.Setup(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>())).ThrowsAsync(new TimeoutException("banco fora"));

        await Assert.ThrowsAsync<TimeoutException>(() =>
            _sut.ExpedirAsync(_pedidoId, new ExpedirPedidoDto(new() { new(item.Id, Guid.NewGuid()) }, _usuarioId)));

        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Never);
    }

    // ---------- Cancelamento (RN09) ----------

    [Fact]
    public async Task CancelarAsync_PedidoInexistente_DeveLancarNotFoundException()
    {
        _pedidoRepository.Setup(r => r.ObterPorIdAsync(_pedidoId)).ReturnsAsync((PedidoExpedicao?)null);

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
    public async Task CancelarAsync_PedidoConcluido_DeveLancarInvalidOperationException()
    {
        PedidoComStatus(StatusPedido.Concluido);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CancelarAsync(_pedidoId));

        _pedidoRepository.Verify(r => r.AtualizarStatusAsync(It.IsAny<Guid>(), It.IsAny<StatusPedido>(), It.IsAny<DateTime?>()), Times.Never);
    }
}
