using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class LocalizacaoServiceCasosExtraTests
{
    private readonly Mock<ILocalizacaoRepository> _localizacaoRepository = new();
    private readonly Mock<IArmazemRepository> _armazemRepository = new();
    private readonly LocalizacaoService _sut;

    public LocalizacaoServiceCasosExtraTests()
    {
        _sut = new LocalizacaoService(_localizacaoRepository.Object, _armazemRepository.Object);
    }

    private static Localizacao Loc(Guid armazemId, string codigo, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        ArmazemId = armazemId,
        Corredor = "A",
        Prateleira = "1",
        Nivel = "1",
        Codigo = codigo,
    };

    [Fact]
    public async Task ListarAsync_DeveMapearTodasAsLocalizacoes()
    {
        var armazemId = Guid.NewGuid();
        var l1 = Loc(armazemId, "A-1-1");
        var l2 = Loc(armazemId, "A-1-2");
        _localizacaoRepository.Setup(r => r.ListarTodasAsync()).ReturnsAsync(new[] { l1, l2 });

        var resultado = (await _sut.ListarAsync()).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(l1.Id, resultado[0].Id);
        Assert.Equal(armazemId, resultado[0].ArmazemId);
        Assert.Equal("A-1-2", resultado[1].Codigo);
    }

    [Fact]
    public async Task CriarAsync_CodigoRepetidoComCaixaDiferente_DeveLancarInvalidOperationException()
    {
        var armazemId = Guid.NewGuid();
        _armazemRepository.Setup(r => r.ObterPorIdAsync(armazemId)).ReturnsAsync(new Armazem { Id = armazemId });
        _localizacaoRepository.Setup(r => r.ListarPorArmazemAsync(armazemId)).ReturnsAsync(new[] { Loc(armazemId, "a-1-1") });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.CriarAsync(new CriarLocalizacaoDto(armazemId, "A", "1", "1", "A-1-1")));

        _localizacaoRepository.Verify(r => r.CriarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Fact]
    public async Task CriarAsync_MesmoCodigoEmOutroArmazem_EhPermitido()
    {
        // RN04: o código é único POR armazém, não globalmente.
        var armazemA = Guid.NewGuid();
        var armazemB = Guid.NewGuid();
        _armazemRepository.Setup(r => r.ObterPorIdAsync(armazemB)).ReturnsAsync(new Armazem { Id = armazemB });
        _localizacaoRepository.Setup(r => r.ListarPorArmazemAsync(armazemA)).ReturnsAsync(new[] { Loc(armazemA, "A-1-1") });
        _localizacaoRepository.Setup(r => r.ListarPorArmazemAsync(armazemB)).ReturnsAsync(Array.Empty<Localizacao>());

        var resultado = await _sut.CriarAsync(new CriarLocalizacaoDto(armazemB, "A", "1", "1", "A-1-1"));

        Assert.Equal(armazemB, resultado.ArmazemId);
        _localizacaoRepository.Verify(r => r.CriarAsync(It.Is<Localizacao>(l => l.ArmazemId == armazemB && l.Codigo == "A-1-1")), Times.Once);
    }

    [Fact]
    public async Task AtualizarAsync_Inexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _localizacaoRepository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Localizacao?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AtualizarAsync(id, new AtualizarLocalizacaoDto("A", "1", "1", "X")));
    }

    [Fact]
    public async Task AtualizarAsync_CodigoUsadoPorOutraLocalizacaoDoArmazem_DeveLancarInvalidOperationException()
    {
        var armazemId = Guid.NewGuid();
        var atual = Loc(armazemId, "A-1-1");
        var outra = Loc(armazemId, "B-2-2");
        _localizacaoRepository.Setup(r => r.ObterPorIdAsync(atual.Id)).ReturnsAsync(atual);
        _localizacaoRepository.Setup(r => r.ListarPorArmazemAsync(armazemId)).ReturnsAsync(new[] { atual, outra });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.AtualizarAsync(atual.Id, new AtualizarLocalizacaoDto("B", "2", "2", "b-2-2")));

        _localizacaoRepository.Verify(r => r.AtualizarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarAsync_MantendoOProprioCodigo_NaoDeveLancarErro()
    {
        var armazemId = Guid.NewGuid();
        var atual = Loc(armazemId, "A-1-1");
        _localizacaoRepository.Setup(r => r.ObterPorIdAsync(atual.Id)).ReturnsAsync(atual);
        _localizacaoRepository.Setup(r => r.ListarPorArmazemAsync(armazemId)).ReturnsAsync(new[] { atual });

        var resultado = await _sut.AtualizarAsync(atual.Id, new AtualizarLocalizacaoDto("C", "3", "4", "A-1-1"));

        Assert.Equal("C", resultado.Corredor);
        Assert.Equal("3", resultado.Prateleira);
        Assert.Equal("4", resultado.Nivel);
        Assert.Equal(armazemId, resultado.ArmazemId); // armazém não muda na edição
        _localizacaoRepository.Verify(r => r.AtualizarAsync(It.Is<Localizacao>(l => l.Id == atual.Id && l.Corredor == "C")), Times.Once);
    }

    [Fact]
    public async Task ExcluirAsync_Inexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _localizacaoRepository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Localizacao?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ExcluirAsync(id));
    }

    [Fact]
    public async Task ExcluirAsync_ComEstoqueOuMovimentacoes_DeveLancarInvalidOperationException()
    {
        var l = Loc(Guid.NewGuid(), "A-1-1");
        _localizacaoRepository.Setup(r => r.ObterPorIdAsync(l.Id)).ReturnsAsync(l);
        _localizacaoRepository.Setup(r => r.PossuiReferenciasAsync(l.Id)).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ExcluirAsync(l.Id));

        _localizacaoRepository.Verify(r => r.ExcluirAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task ExcluirAsync_SemReferencias_DeveExcluir()
    {
        var l = Loc(Guid.NewGuid(), "A-1-1");
        _localizacaoRepository.Setup(r => r.ObterPorIdAsync(l.Id)).ReturnsAsync(l);
        _localizacaoRepository.Setup(r => r.PossuiReferenciasAsync(l.Id)).ReturnsAsync(false);

        await _sut.ExcluirAsync(l.Id);

        _localizacaoRepository.Verify(r => r.ExcluirAsync(l.Id), Times.Once);
    }
}
