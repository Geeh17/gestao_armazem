using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class PerfilServiceTests
{
    private readonly Mock<IPerfilRepository> _repository = new();
    private readonly PerfilService _sut;

    public PerfilServiceTests()
    {
        _sut = new PerfilService(_repository.Object);
    }

    [Fact]
    public async Task ListarAsync_DeveMapearOsPerfisParaDto()
    {
        var admin = new Perfil { Id = Guid.NewGuid(), Nome = "Administrador" };
        var operador = new Perfil { Id = Guid.NewGuid(), Nome = "Operador de Armazem" };
        _repository.Setup(r => r.ListarAsync()).ReturnsAsync(new[] { admin, operador });

        var resultado = (await _sut.ListarAsync()).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(new PerfilDto(admin.Id, "Administrador"), resultado[0]);
        Assert.Equal(new PerfilDto(operador.Id, "Operador de Armazem"), resultado[1]);
    }

    [Fact]
    public async Task CriarAsync_DeveGerarIdEPersistirOPerfil()
    {
        var resultado = await _sut.CriarAsync(new CriarPerfilDto("Conferente"));

        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal("Conferente", resultado.Nome);
        _repository.Verify(r => r.CriarAsync(It.Is<Perfil>(p => p.Id == resultado.Id && p.Nome == "Conferente")), Times.Once);
    }
}
