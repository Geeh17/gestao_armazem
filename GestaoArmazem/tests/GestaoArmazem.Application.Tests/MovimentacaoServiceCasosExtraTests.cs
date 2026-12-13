using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Enums;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class MovimentacaoServiceCasosExtraTests
{
    private readonly Mock<IEstoqueRepository> _estoqueRepository = new();
    private readonly Mock<IMovimentacaoEstoqueRepository> _movimentacaoRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly MovimentacaoService _sut;

    private readonly Guid _produtoId = Guid.NewGuid();
    private readonly Guid _locA = Guid.NewGuid();
    private readonly Guid _locB = Guid.NewGuid();
    private readonly Guid _usuarioId = Guid.NewGuid();

    public MovimentacaoServiceCasosExtraTests()
    {
        _sut = new MovimentacaoService(_estoqueRepository.Object, _movimentacaoRepository.Object, _unitOfWork.Object);
    }

    // ---------- Entrada ----------

    [Fact]
    public async Task RegistrarEntradaAsync_DeveRegistrarMovimentacaoSomenteComDestino()
    {
        await _sut.RegistrarEntradaAsync(new MovimentacaoEntradaDto(_produtoId, _locA, 9, _usuarioId));

        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.Is<MovimentacaoEstoque>(x =>
            x.Tipo == TipoMovimentacao.Entrada && x.ProdutoId == _produtoId && x.LocalizacaoDestinoId == _locA &&
            x.LocalizacaoOrigemId == null && x.Quantidade == 9 && x.UsuarioId == _usuarioId && x.Id != Guid.Empty)), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Once);
        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaAsync_FalhaAoIncrementar_DeveDesfazerENaoRegistrarMovimentacao()
    {
        _estoqueRepository.Setup(e => e.IncrementarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>()))
            .ThrowsAsync(new InvalidOperationException("falha no banco"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.RegistrarEntradaAsync(new MovimentacaoEntradaDto(_produtoId, _locA, 5, _usuarioId)));

        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Never);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaAsync_FalhaAoRegistrarMovimentacao_DeveDesfazer()
    {
        _movimentacaoRepository.Setup(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()))
            .ThrowsAsync(new InvalidOperationException("falha no log"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.RegistrarEntradaAsync(new MovimentacaoEntradaDto(_produtoId, _locA, 5, _usuarioId)));

        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Never);
    }

    // ---------- Saída (RN01) ----------

    [Fact]
    public async Task RegistrarSaidaAsync_DeveRegistrarMovimentacaoSomenteComOrigem()
    {
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(_produtoId, _locA, 3)).ReturnsAsync(true);

        await _sut.RegistrarSaidaAsync(new MovimentacaoSaidaDto(_produtoId, _locA, 3, _usuarioId));

        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.Is<MovimentacaoEstoque>(x =>
            x.Tipo == TipoMovimentacao.Saida && x.LocalizacaoOrigemId == _locA && x.LocalizacaoDestinoId == null && x.Quantidade == 3)), Times.Once);
    }

    [Fact]
    public async Task RegistrarSaidaAsync_SaldoInsuficiente_NaoDeveRegistrarMovimentacao()
    {
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(_produtoId, _locA, 100)).ReturnsAsync(false);

        var ex = await Assert.ThrowsAsync<SaldoInsuficienteException>(() =>
            _sut.RegistrarSaidaAsync(new MovimentacaoSaidaDto(_produtoId, _locA, 100, _usuarioId)));

        Assert.Contains("100", ex.Message);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()), Times.Never);
    }

    // ---------- Transferência (RN08) ----------

    [Fact]
    public async Task RegistrarTransferenciaAsync_DeveCreditarODestinoComAMesmaQuantidadeDebitada()
    {
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(_produtoId, _locA, 4)).ReturnsAsync(true);

        await _sut.RegistrarTransferenciaAsync(new MovimentacaoTransferenciaDto(_produtoId, _locA, _locB, 4, _usuarioId));

        _estoqueRepository.Verify(e => e.TentarDecrementarAsync(_produtoId, _locA, 4), Times.Once);
        _estoqueRepository.Verify(e => e.IncrementarAsync(_produtoId, _locB, 4), Times.Once);
    }

    [Fact]
    public async Task RegistrarTransferenciaAsync_DeveGerarUmaUnicaMovimentacaoComOrigemEDestino()
    {
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(_produtoId, _locA, 4)).ReturnsAsync(true);

        await _sut.RegistrarTransferenciaAsync(new MovimentacaoTransferenciaDto(_produtoId, _locA, _locB, 4, _usuarioId));

        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.Is<MovimentacaoEstoque>(x =>
            x.Tipo == TipoMovimentacao.Transferencia && x.LocalizacaoOrigemId == _locA &&
            x.LocalizacaoDestinoId == _locB && x.Quantidade == 4)), Times.Once);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Once);
    }

    [Fact]
    public async Task RegistrarTransferenciaAsync_FalhaAoCreditarDestino_DeveDesfazerADebitoDaOrigem()
    {
        _estoqueRepository.Setup(e => e.TentarDecrementarAsync(_produtoId, _locA, 4)).ReturnsAsync(true);
        _estoqueRepository.Setup(e => e.IncrementarAsync(_produtoId, _locB, 4)).ThrowsAsync(new InvalidOperationException("falha"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.RegistrarTransferenciaAsync(new MovimentacaoTransferenciaDto(_produtoId, _locA, _locB, 4, _usuarioId)));

        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Never);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()), Times.Never);
    }

    // ---------- Ajuste de inventário ----------

    [Fact]
    public async Task RegistrarAjusteAsync_Aumento_DeveRegistrarMovimentacaoDeAjusteComDestinoEMotivo()
    {
        _estoqueRepository.Setup(e => e.ObterAsync(_produtoId, _locA))
            .ReturnsAsync(new Estoque { ProdutoId = _produtoId, LocalizacaoId = _locA, Quantidade = 5 });

        await _sut.RegistrarAjusteAsync(new AjusteEstoqueDto(_produtoId, _locA, 12, _usuarioId, "Achado na contagem"));

        _estoqueRepository.Verify(e => e.IncrementarAsync(_produtoId, _locA, 7), Times.Once);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.Is<MovimentacaoEstoque>(x =>
            x.Tipo == TipoMovimentacao.Ajuste && x.Quantidade == 7 && x.LocalizacaoDestinoId == _locA &&
            x.LocalizacaoOrigemId == null && x.Motivo == "Achado na contagem")), Times.Once);
    }

    [Fact]
    public async Task RegistrarAjusteAsync_Reducao_DeveRegistrarMovimentacaoDeAjusteComOrigem()
    {
        _estoqueRepository.Setup(e => e.ObterAsync(_produtoId, _locA))
            .ReturnsAsync(new Estoque { ProdutoId = _produtoId, LocalizacaoId = _locA, Quantidade = 10 });

        await _sut.RegistrarAjusteAsync(new AjusteEstoqueDto(_produtoId, _locA, 4, _usuarioId));

        _estoqueRepository.Verify(e => e.TentarDecrementarAsync(_produtoId, _locA, 6), Times.Once);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.Is<MovimentacaoEstoque>(x =>
            x.Tipo == TipoMovimentacao.Ajuste && x.Quantidade == 6 && x.LocalizacaoOrigemId == _locA &&
            x.LocalizacaoDestinoId == null && x.Motivo == null)), Times.Once);
    }

    [Fact]
    public async Task RegistrarAjusteAsync_ContagemIgualAoSaldo_DeveConfirmarSemMovimentarNemRegistrar()
    {
        _estoqueRepository.Setup(e => e.ObterAsync(_produtoId, _locA))
            .ReturnsAsync(new Estoque { ProdutoId = _produtoId, LocalizacaoId = _locA, Quantidade = 8 });

        await _sut.RegistrarAjusteAsync(new AjusteEstoqueDto(_produtoId, _locA, 8, _usuarioId));

        _estoqueRepository.Verify(e => e.IncrementarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>()), Times.Never);
        _estoqueRepository.Verify(e => e.TentarDecrementarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>()), Times.Never);
        _movimentacaoRepository.Verify(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()), Times.Never);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Once);
    }

    [Fact]
    public async Task RegistrarAjusteAsync_ZerarEstoque_DeveDebitarTodoOSaldo()
    {
        _estoqueRepository.Setup(e => e.ObterAsync(_produtoId, _locA))
            .ReturnsAsync(new Estoque { ProdutoId = _produtoId, LocalizacaoId = _locA, Quantidade = 15 });

        await _sut.RegistrarAjusteAsync(new AjusteEstoqueDto(_produtoId, _locA, 0, _usuarioId, "Perda total"));

        _estoqueRepository.Verify(e => e.TentarDecrementarAsync(_produtoId, _locA, 15), Times.Once);
    }

    [Fact]
    public async Task RegistrarAjusteAsync_FalhaAoRegistrarMovimentacao_DeveDesfazer()
    {
        _estoqueRepository.Setup(e => e.ObterAsync(_produtoId, _locA)).ReturnsAsync((Estoque?)null);
        _movimentacaoRepository.Setup(m => m.RegistrarAsync(It.IsAny<MovimentacaoEstoque>()))
            .ThrowsAsync(new InvalidOperationException("falha no log"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.RegistrarAjusteAsync(new AjusteEstoqueDto(_produtoId, _locA, 3, _usuarioId)));

        _unitOfWork.Verify(u => u.DesfazerAsync(), Times.Once);
        _unitOfWork.Verify(u => u.ConfirmarAsync(), Times.Never);
    }
}
