using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Exceptions;
using GestaoArmazem.Application.Services;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Domain.Interfaces;
using Moq;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class ProdutoServiceCasosExtraTests
{
    private readonly Mock<IProdutoRepository> _repository = new();
    private readonly ProdutoService _sut;

    public ProdutoServiceCasosExtraTests()
    {
        _sut = new ProdutoService(_repository.Object);
    }

    private static Produto ProdutoExistente(Guid id) => new()
    {
        Id = id,
        SKU = "SKU-ORIGINAL",
        Nome = "Antigo",
        Descricao = "Desc antiga",
        CategoriaId = Guid.NewGuid(),
        UnidadeMedida = "UN",
        CodigoBarras = "111",
        EstoqueMinimo = 1,
    };

    [Fact]
    public async Task ObterPorIdAsync_Inexistente_DeveRetornarNull()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Produto?)null);

        Assert.Null(await _sut.ObterPorIdAsync(id));
    }

    [Fact]
    public async Task ObterPorIdAsync_Existente_DeveMapearTodosOsCampos()
    {
        var id = Guid.NewGuid();
        var produto = ProdutoExistente(id);
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(produto);

        var dto = await _sut.ObterPorIdAsync(id);

        Assert.NotNull(dto);
        Assert.Equal(id, dto!.Id);
        Assert.Equal("SKU-ORIGINAL", dto.SKU);
        Assert.Equal("Antigo", dto.Nome);
        Assert.Equal("Desc antiga", dto.Descricao);
        Assert.Equal(produto.CategoriaId, dto.CategoriaId);
        Assert.Equal("UN", dto.UnidadeMedida);
        Assert.Equal("111", dto.CodigoBarras);
        Assert.Equal(1, dto.EstoqueMinimo);
    }

    [Fact]
    public async Task ListarAsync_DeveRepassarAPaginacaoAoRepositorio()
    {
        _repository.Setup(r => r.ListarAsync(3, 25)).ReturnsAsync(new[] { ProdutoExistente(Guid.NewGuid()) });

        var resultado = (await _sut.ListarAsync(3, 25)).ToList();

        Assert.Single(resultado);
        _repository.Verify(r => r.ListarAsync(3, 25), Times.Once);
    }

    [Fact]
    public async Task CriarAsync_DeveCopiarTodosOsCamposDoDto()
    {
        var categoriaId = Guid.NewGuid();
        var dto = new CriarProdutoDto("NOVO-1", "Parafuso", "Aço inox", categoriaId, "CX", "789", 12);
        _repository.Setup(r => r.ObterPorSkuAsync("NOVO-1")).ReturnsAsync((Produto?)null);

        var resultado = await _sut.CriarAsync(dto);

        Assert.NotEqual(Guid.Empty, resultado.Id);
        _repository.Verify(r => r.CriarAsync(It.Is<Produto>(p =>
            p.Id == resultado.Id && p.SKU == "NOVO-1" && p.Nome == "Parafuso" && p.Descricao == "Aço inox" &&
            p.CategoriaId == categoriaId && p.UnidadeMedida == "CX" && p.CodigoBarras == "789" && p.EstoqueMinimo == 12)),
            Times.Once);
    }

    [Fact]
    public async Task AtualizarAsync_Inexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Produto?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.AtualizarAsync(id, new AtualizarProdutoDto("N", null, Guid.NewGuid(), "UN", null, 0)));

        _repository.Verify(r => r.AtualizarAsync(It.IsAny<Produto>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarAsync_DeveAlterarOsCamposEManterOSku()
    {
        var id = Guid.NewGuid();
        var novaCategoria = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(ProdutoExistente(id));

        var resultado = await _sut.AtualizarAsync(id, new AtualizarProdutoDto("Novo nome", "Nova desc", novaCategoria, "KG", "999", 20));

        Assert.Equal("SKU-ORIGINAL", resultado.SKU); // RN03: SKU é o identificador estável
        Assert.Equal("Novo nome", resultado.Nome);
        Assert.Equal("Nova desc", resultado.Descricao);
        Assert.Equal(novaCategoria, resultado.CategoriaId);
        Assert.Equal("KG", resultado.UnidadeMedida);
        Assert.Equal("999", resultado.CodigoBarras);
        Assert.Equal(20, resultado.EstoqueMinimo);
        _repository.Verify(r => r.AtualizarAsync(It.Is<Produto>(p => p.Id == id && p.SKU == "SKU-ORIGINAL")), Times.Once);
    }

    [Fact]
    public async Task ExcluirAsync_Inexistente_DeveLancarNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Produto?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ExcluirAsync(id));

        _repository.Verify(r => r.ExcluirAsync(It.IsAny<Guid>()), Times.Never);
    }
}
