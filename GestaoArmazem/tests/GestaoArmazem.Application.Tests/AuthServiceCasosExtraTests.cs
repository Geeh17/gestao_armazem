using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Interfaces;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class AuthServiceCasosExtraTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IPerfilRepository> _perfilRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IJwtTokenGenerator> _tokenGenerator = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepository = new();
    private readonly AuthService _sut;

    public AuthServiceCasosExtraTests()
    {
        _sut = new AuthService(
            _usuarioRepository.Object, _perfilRepository.Object, _passwordHasher.Object,
            _tokenGenerator.Object, _refreshTokenRepository.Object);

        _tokenGenerator.Setup(t => t.GerarRefreshToken()).Returns(("novo-refresh", DateTime.UtcNow.AddDays(7)));
    }

    private Usuario UsuarioLogavel(Guid? perfilId = null)
    {
        var u = new Usuario { Id = Guid.NewGuid(), Nome = "Ana", Email = "ana@x.com", SenhaHash = "HASH", PerfilId = perfilId ?? Guid.NewGuid() };
        _usuarioRepository.Setup(r => r.ObterPorEmailAsync(u.Email)).ReturnsAsync(u);
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(u.Id)).ReturnsAsync(u);
        _passwordHasher.Setup(p => p.Verificar("senha", "HASH")).Returns(true);
        return u;
    }

    [Fact]
    public async Task LoginAsync_UsuarioSemPerfilCadastrado_DeveUsarSemPerfilNoToken()
    {
        var u = UsuarioLogavel();
        _perfilRepository.Setup(r => r.ObterPorIdAsync(u.PerfilId)).ReturnsAsync((Perfil?)null);
        _tokenGenerator.Setup(t => t.GerarToken(u, "Sem Perfil")).Returns(("jwt", DateTime.UtcNow.AddHours(1)));

        var resultado = await _sut.LoginAsync(new LoginDto(u.Email, "senha"));

        Assert.Equal("jwt", resultado.Token);
    }

    [Fact]
    public async Task LoginAsync_DeveUsarONomeDoPerfilNoToken()
    {
        var perfil = new Perfil { Id = Guid.NewGuid(), Nome = "Administrador" };
        var u = UsuarioLogavel(perfil.Id);
        _perfilRepository.Setup(r => r.ObterPorIdAsync(perfil.Id)).ReturnsAsync(perfil);
        _tokenGenerator.Setup(t => t.GerarToken(u, "Administrador")).Returns(("jwt-admin", DateTime.UtcNow.AddHours(1)));

        var resultado = await _sut.LoginAsync(new LoginDto(u.Email, "senha"));

        Assert.Equal("jwt-admin", resultado.Token);
        Assert.Equal("novo-refresh", resultado.RefreshToken);
    }

    [Fact]
    public async Task LoginAsync_DevePersistirORefreshTokenDoUsuarioNaoRevogado()
    {
        var u = UsuarioLogavel();
        _tokenGenerator.Setup(t => t.GerarToken(It.IsAny<Usuario>(), It.IsAny<string>())).Returns(("jwt", DateTime.UtcNow.AddHours(1)));

        await _sut.LoginAsync(new LoginDto(u.Email, "senha"));

        _refreshTokenRepository.Verify(r => r.CriarAsync(It.Is<RefreshToken>(t =>
            t.UsuarioId == u.Id && t.Token == "novo-refresh" && !t.Revogado && t.Id != Guid.Empty && t.ExpiraEm > DateTime.UtcNow)), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ComSenhaIncorreta_NaoDeveEmitirRefreshToken()
    {
        var u = UsuarioLogavel();
        _passwordHasher.Setup(p => p.Verificar("errada", "HASH")).Returns(false);

        await Assert.ThrowsAsync<CredenciaisInvalidasException>(() => _sut.LoginAsync(new LoginDto(u.Email, "errada")));

        _refreshTokenRepository.Verify(r => r.CriarAsync(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshAsync_UsuarioDoTokenNaoExisteMais_DeveLancarRefreshTokenInvalidoENaoRotacionar()
    {
        var token = new RefreshToken { Id = Guid.NewGuid(), UsuarioId = Guid.NewGuid(), Token = "t", ExpiraEm = DateTime.UtcNow.AddDays(1) };
        _refreshTokenRepository.Setup(r => r.ObterPorTokenAsync("t")).ReturnsAsync(token);
        _usuarioRepository.Setup(r => r.ObterPorIdAsync(token.UsuarioId)).ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<RefreshTokenInvalidoException>(() => _sut.RefreshAsync(new RefreshTokenRequestDto("t")));

        _refreshTokenRepository.Verify(r => r.RevogarAsync(It.IsAny<Guid>()), Times.Never);
        _refreshTokenRepository.Verify(r => r.CriarAsync(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshAsync_TokenInvalido_NaoDeveEmitirNemRevogarNada()
    {
        _refreshTokenRepository.Setup(r => r.ObterPorTokenAsync("inexistente")).ReturnsAsync((RefreshToken?)null);

        await Assert.ThrowsAsync<RefreshTokenInvalidoException>(() => _sut.RefreshAsync(new RefreshTokenRequestDto("inexistente")));

        _tokenGenerator.Verify(t => t.GerarToken(It.IsAny<Usuario>(), It.IsAny<string>()), Times.Never);
        _refreshTokenRepository.Verify(r => r.RevogarAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task LogoutAsync_TokenJaRevogado_NaoDeveRevogarDeNovo()
    {
        var token = new RefreshToken { Id = Guid.NewGuid(), Token = "t", Revogado = true };
        _refreshTokenRepository.Setup(r => r.ObterPorTokenAsync("t")).ReturnsAsync(token);

        await _sut.LogoutAsync(new RefreshTokenRequestDto("t"));

        _refreshTokenRepository.Verify(r => r.RevogarAsync(It.IsAny<Guid>()), Times.Never);
    }
}
