using GestaoArmazem.Application.Exceptions;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class ExceptionsTests
{
    [Fact]
    public void NotFoundException_DeveCitarAEntidadeEAChave()
    {
        var id = Guid.NewGuid();

        var ex = new NotFoundException("Produto", id);

        Assert.Contains("Produto", ex.Message);
        Assert.Contains(id.ToString(), ex.Message);
        Assert.Contains("não foi encontrado", ex.Message);
    }

    [Fact]
    public void CredenciaisInvalidasException_NaoRevelaSeOEmailExiste()
    {
        var ex = new CredenciaisInvalidasException();

        Assert.Equal("Email ou senha inválidos.", ex.Message);
    }

    [Fact]
    public void RefreshTokenInvalidoException_PedeNovoLogin()
    {
        var ex = new RefreshTokenInvalidoException();

        Assert.Contains("login", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SaldoInsuficienteException_DeveCitarProdutoLocalizacaoEQuantidade()
    {
        var produto = Guid.NewGuid();
        var localizacao = Guid.NewGuid();

        var ex = new SaldoInsuficienteException(produto, localizacao, 42);

        Assert.Contains(produto.ToString(), ex.Message);
        Assert.Contains(localizacao.ToString(), ex.Message);
        Assert.Contains("42", ex.Message);
    }
}
