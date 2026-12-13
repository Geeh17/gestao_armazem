using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class ClienteServiceTests
{
    private readonly Mock<IClienteRepository> _repository = new();
    private readonly ClienteService _sut;

    public ClienteServiceTests()
    {
        _sut = new ClienteService(_repository.Object);
    }

    [Fact]
    public async Task ListarAsync_DeveMapearTodosOsRegistrosParaDto()
    {
        var a = new Cliente { Id = Guid.NewGuid(), Nome = "A", Documento = "123.456.789-00" };
        var b = new Cliente { Id = Guid.NewGuid(), Nome = "B" };
        _repository.Setup(r => r.ListarAsync()).ReturnsAsync(new[] { a, b });

        var resultado = (await _sut.ListarAsync()).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(a.Id, resultado[0].Id);
        Assert.Equal("A", resultado[0].Nome);
        Assert.Equal("B", resultado[1].Nome);
    }

    [Fact]
    public async Task ListarAsync_SemRegistros_DeveRetornarListaVazia()
    {
        _repository.Setup(r => r.ListarAsync()).ReturnsAsync(Array.Empty<Cliente>());

        var resultado = await _sut.ListarAsync();

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task CriarAsync_DeveGerarIdEPersistir()
    {
        var dto = new CriarClienteDto("Nome Novo", "123.456.789-00", "contato@x.com");

        var resultado = await _sut.CriarAsync(dto);

        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal("Nome Novo", resultado.Nome);
        _repository.Verify(r => r.CriarAsync(It.Is<Cliente>(e => e.Nome == "Nome Novo" && e.Id == resultado.Id)), Times.Once);
    }

    [Fact]
    public async Task AtualizarAsync_Inexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Cliente?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AtualizarAsync(id, new AtualizarClienteDto("X", "123.456.789-00", "contato@x.com")));

        _repository.Verify(r => r.AtualizarAsync(It.IsAny<Cliente>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarAsync_Existente_DeveAplicarOsNovosDados()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(new Cliente { Id = id, Nome = "Antigo" });

        var resultado = await _sut.AtualizarAsync(id, new AtualizarClienteDto("Novo", "123.456.789-00", "contato@x.com"));

        Assert.Equal(id, resultado.Id);
        Assert.Equal("Novo", resultado.Nome);
        _repository.Verify(r => r.AtualizarAsync(It.Is<Cliente>(e => e.Id == id && e.Nome == "Novo")), Times.Once);
    }

    [Fact]
    public async Task ExcluirAsync_Inexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Cliente?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ExcluirAsync(id));

        _repository.Verify(r => r.ExcluirAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task ExcluirAsync_ComReferencias_DeveLancarInvalidOperationException()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(new Cliente { Id = id, Nome = "Em uso" });
        _repository.Setup(r => r.PossuiReferenciasAsync(id)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ExcluirAsync(id));

        Assert.Contains("não pode ser excluído", ex.Message);
        _repository.Verify(r => r.ExcluirAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task ExcluirAsync_SemReferencias_DeveExcluir()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(new Cliente { Id = id, Nome = "Livre" });
        _repository.Setup(r => r.PossuiReferenciasAsync(id)).ReturnsAsync(false);

        await _sut.ExcluirAsync(id);

        _repository.Verify(r => r.ExcluirAsync(id), Times.Once);
    }
}
