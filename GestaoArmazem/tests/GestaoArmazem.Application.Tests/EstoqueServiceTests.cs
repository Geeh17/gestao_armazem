using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class EstoqueServiceTests
{
    private readonly Mock<IEstoqueRepository> _repository = new();
    private readonly EstoqueService _sut;

    public EstoqueServiceTests()
    {
        _sut = new EstoqueService(_repository.Object);
    }

    [Fact]
    public async Task ConsultarPorProdutoAsync_DeveRetornarUmSaldoPorLocalizacao()
    {
        var produtoId = Guid.NewGuid();
        var loc1 = Guid.NewGuid();
        var loc2 = Guid.NewGuid();
        _repository.Setup(r => r.ConsultarPorProdutoAsync(produtoId)).ReturnsAsync(new[]
        {
            new Estoque { ProdutoId = produtoId, LocalizacaoId = loc1, Quantidade = 10 },
            new Estoque { ProdutoId = produtoId, LocalizacaoId = loc2, Quantidade = 4 },
        });

        var resultado = (await _sut.ConsultarPorProdutoAsync(produtoId)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(loc1, resultado[0].LocalizacaoId);
        Assert.Equal(10, resultado[0].Quantidade);
        Assert.Equal(loc2, resultado[1].LocalizacaoId);
        Assert.Equal(4, resultado[1].Quantidade);
        Assert.All(resultado, e => Assert.Equal(produtoId, e.ProdutoId));
    }

    [Fact]
    public async Task ConsultarPorProdutoAsync_SemSaldo_DeveRetornarVazio()
    {
        var produtoId = Guid.NewGuid();
        _repository.Setup(r => r.ConsultarPorProdutoAsync(produtoId)).ReturnsAsync(Array.Empty<Estoque>());

        var resultado = await _sut.ConsultarPorProdutoAsync(produtoId);

        Assert.Empty(resultado);
    }
}
