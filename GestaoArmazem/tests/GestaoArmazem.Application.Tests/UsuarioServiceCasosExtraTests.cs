using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Interfaces;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class UsuarioServiceCasosExtraTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IPerfilRepository> _perfilRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly UsuarioService _sut;

    public UsuarioServiceCasosExtraTests()
    {
        _sut = new UsuarioService(_usuarioRepository.Object, _perfilRepository.Object, _passwordHasher.Object);
    }

    [Fact]
    public async Task ListarAsync_DeveTraduzirOPerfilIdParaONomeDoPerfil()
    {
        var admin = new Perfil { Id = Guid.NewGuid(), Nome = "Administrador" };
        var u = new Usuario { Id = Guid.NewGuid(), Nome = "Ana", Email = "ana@x.com", PerfilId = admin.Id };
        _usuarioRepository.Setup(r => r.ListarAsync()).ReturnsAsync(new[] { u });
        _perfilRepository.Setup(r => r.ListarAsync()).ReturnsAsync(new[] { admin });

        var resultado = Assert.Single(await _sut.ListarAsync());

        Assert.Equal("Administrador", resultado.PerfilNome);
        Assert.Equal("ana@x.com", resultado.Email);
    }

    [Fact]
    public async Task ListarAsync_ComPerfilQueNaoExisteMais_DeveMostrarDesconhecido()
    {
        var u = new Usuario { Id = Guid.NewGuid(), Nome = "Bia", Email = "bia@x.com", PerfilId = Guid.NewGuid() };
        _usuarioRepository.Setup(r => r.ListarAsync()).ReturnsAsync(new[] { u });
        _perfilRepository.Setup(r => r.ListarAsync()).ReturnsAsync(Array.Empty<Perfil>());

        var resultado = Assert.Single(await _sut.ListarAsync());

        Assert.Equal("Desconhecido", resultado.PerfilNome);
    }

    [Fact]
    public async Task CriarAsync_NaoDeveGuardarASenhaEmTextoPuro()
    {
        var perfil = new Perfil { Id = Guid.NewGuid(), Nome = "Operador" };
        _usuarioRepository.Setup(r => r.ObterPorEmailAsync("novo@x.com")).ReturnsAsync((Usuario?)null);
        _perfilRepository.Setup(r => r.ObterPorIdAsync(perfil.Id)).ReturnsAsync(perfil);
        _passwordHasher.Setup(h => h.Hash("Senha@123")).Returns("HASH");

        var resultado = await _sut.CriarAsync(new CriarUsuarioDto("Novo", "novo@x.com", "Senha@123", perfil.Id));

        Assert.Equal("Operador", resultado.PerfilNome);
        _usuarioRepository.Verify(r => r.CriarAsync(It.Is<Usuario>(x => x.SenhaHash == "HASH" && x.Email == "novo@x.com")), Times.Once);
        _usuarioRepository.Verify(r => r.CriarAsync(It.Is<Usuario>(x => x.SenhaHash == "Senha@123")), Times.Never);
    }

    [Fact]
    public async Task AtualizarAsync_UsuarioInexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.AtualizarAsync(id, new AtualizarUsuarioDto("X", "x@x.com", Guid.NewGuid())));
    }

    [Fact]
    public async Task AtualizarAsync_PerfilInexistente_DeveLancarNotFoundExceptionENaoGravar()
    {
        var u = new Usuario { Id = Guid.NewGuid(), Email = "a@x.com" };
        var perfilId = Guid.NewGuid();
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(u.Id)).ReturnsAsync(u);
        _usuarioRepository.Setup(r => r.ObterPorEmailAsync("a@x.com")).ReturnsAsync(u);
        _perfilRepository.Setup(r => r.ObterPorIdAsync(perfilId)).ReturnsAsync((Perfil?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AtualizarAsync(u.Id, new AtualizarUsuarioDto("A", "a@x.com", perfilId)));

        _usuarioRepository.Verify(r => r.AtualizarAsync(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarAsync_DeveAplicarNomeEmailEPerfil_SemTocarNaSenha()
    {
        var perfil = new Perfil { Id = Guid.NewGuid(), Nome = "Conferente" };
        var u = new Usuario { Id = Guid.NewGuid(), Nome = "Antigo", Email = "antigo@x.com", SenhaHash = "HASH-ORIGINAL", PerfilId = Guid.NewGuid() };
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(u.Id)).ReturnsAsync(u);
        _usuarioRepository.Setup(r => r.ObterPorEmailAsync("novo@x.com")).ReturnsAsync((Usuario?)null);
        _perfilRepository.Setup(r => r.ObterPorIdAsync(perfil.Id)).ReturnsAsync(perfil);

        var resultado = await _sut.AtualizarAsync(u.Id, new AtualizarUsuarioDto("Novo", "novo@x.com", perfil.Id));

        Assert.Equal("Conferente", resultado.PerfilNome);
        _usuarioRepository.Verify(r => r.AtualizarAsync(It.Is<Usuario>(x =>
            x.Nome == "Novo" && x.Email == "novo@x.com" && x.PerfilId == perfil.Id && x.SenhaHash == "HASH-ORIGINAL")), Times.Once);
        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ExcluirAsync_UsuarioInexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ExcluirAsync(id));
    }

    [Fact]
    public async Task ResetarSenhaAsync_UsuarioInexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ResetarSenhaAsync(id, new ResetarSenhaDto("NovaSenha@1")));

        _usuarioRepository.Verify(r => r.AtualizarSenhaHashAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AlterarSenhaAsync_UsuarioInexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AlterarSenhaAsync(id, new AlterarSenhaDto("a", "b")));
    }

    [Fact]
    public async Task AlterarSenhaAsync_SenhaAtualIncorreta_NaoDeveGravarNada()
    {
        var u = new Usuario { Id = Guid.NewGuid(), SenhaHash = "HASH" };
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(u.Id)).ReturnsAsync(u);
        _passwordHasher.Setup(h => h.Verificar("errada", "HASH")).Returns(false);

        await Assert.ThrowsAsync<CredenciaisInvalidasException>(() => _sut.AlterarSenhaAsync(u.Id, new AlterarSenhaDto("errada", "NovaSenha@1")));

        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
        _usuarioRepository.Verify(r => r.AtualizarSenhaHashAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }
}
