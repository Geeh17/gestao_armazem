using GestaoArmazem.Infrastructure.Security;
using Xunit;

namespace GestaoArmazem.Infrastructure.Tests;

public class BCryptPasswordHasherTests
{
    private readonly BCryptPasswordHasher _sut = new();

    [Fact]
    public void Hash_NaoDeveGuardarASenhaEmTextoPuro()
    {
        var hash = _sut.Hash("Senha@123");

        Assert.NotEqual("Senha@123", hash);
        Assert.StartsWith("$2", hash); // formato bcrypt
    }

    [Fact]
    public void Hash_DaMesmaSenhaDuasVezes_GeraHashesDiferentes()
    {
        // O salt é aleatório — dois hashes iguais indicariam salt fixo.
        Assert.NotEqual(_sut.Hash("Senha@123"), _sut.Hash("Senha@123"));
    }

    [Fact]
    public void Verificar_ComSenhaCorreta_RetornaTrue()
    {
        var hash = _sut.Hash("Senha@123");

        Assert.True(_sut.Verificar("Senha@123", hash));
    }

    [Theory]
    [InlineData("senha@123")]
    [InlineData("Senha@124")]
    [InlineData("")]
    public void Verificar_ComSenhaErrada_RetornaFalse(string tentativa)
    {
        var hash = _sut.Hash("Senha@123");

        Assert.False(_sut.Verificar(tentativa, hash));
    }

    [Fact]
    public void Verificar_FuncionaComSenhaComAcentos()
    {
        var hash = _sut.Hash("Açaí#2026");

        Assert.True(_sut.Verificar("Açaí#2026", hash));
    }
}
