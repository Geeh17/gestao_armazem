using FluentValidation.TestHelper;
using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Validators;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class ValidatorsCadastrosTests
{
    private static string Texto(int tamanho) => new('x', tamanho);

    // ---------- Produto ----------

    private static CriarProdutoDto Produto(string sku = "SKU-1", string nome = "Parafuso", string un = "UN", int minimo = 0)
        => new(sku, nome, null, Guid.NewGuid(), un, null, minimo);

    [Fact]
    public void CriarProduto_Valido_NaoDeveTerErros()
        => new CriarProdutoDtoValidator().TestValidate(Produto()).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CriarProduto_SkuVazio_DeveTerErro(string sku)
        => new CriarProdutoDtoValidator().TestValidate(Produto(sku: sku)).ShouldHaveValidationErrorFor(p => p.SKU);

    [Fact]
    public void CriarProduto_SkuComMaisDe50Caracteres_DeveTerErro()
        => new CriarProdutoDtoValidator().TestValidate(Produto(sku: Texto(51))).ShouldHaveValidationErrorFor(p => p.SKU);

    [Fact]
    public void CriarProduto_SkuComExatamente50Caracteres_EhValido()
        => new CriarProdutoDtoValidator().TestValidate(Produto(sku: Texto(50))).ShouldNotHaveValidationErrorFor(p => p.SKU);

    [Fact]
    public void CriarProduto_NomeVazio_DeveTerErro()
        => new CriarProdutoDtoValidator().TestValidate(Produto(nome: "")).ShouldHaveValidationErrorFor(p => p.Nome);

    [Fact]
    public void CriarProduto_NomeComMaisDe200Caracteres_DeveTerErro()
        => new CriarProdutoDtoValidator().TestValidate(Produto(nome: Texto(201))).ShouldHaveValidationErrorFor(p => p.Nome);

    [Fact]
    public void CriarProduto_UnidadeMedidaComMaisDe10Caracteres_DeveTerErro()
        => new CriarProdutoDtoValidator().TestValidate(Produto(un: Texto(11))).ShouldHaveValidationErrorFor(p => p.UnidadeMedida);

    [Fact]
    public void CriarProduto_EstoqueMinimoNegativo_DeveTerErro()
        => new CriarProdutoDtoValidator().TestValidate(Produto(minimo: -1)).ShouldHaveValidationErrorFor(p => p.EstoqueMinimo);

    [Fact]
    public void AtualizarProduto_EstoqueMinimoNegativo_DeveTerErro()
    {
        var dto = new AtualizarProdutoDto("Nome", null, Guid.NewGuid(), "UN", null, -5);
        new AtualizarProdutoDtoValidator().TestValidate(dto).ShouldHaveValidationErrorFor(p => p.EstoqueMinimo);
    }

    [Fact]
    public void AtualizarProduto_Valido_NaoDeveTerErros()
    {
        var dto = new AtualizarProdutoDto("Nome", null, Guid.NewGuid(), "UN", null, 0);
        new AtualizarProdutoDtoValidator().TestValidate(dto).ShouldNotHaveAnyValidationErrors();
    }

    // ---------- Categoria ----------

    [Theory]
    [InlineData("", false)]
    [InlineData("Ferramentas", true)]
    public void Categoria_NomeObrigatorio(string nome, bool valido)
    {
        Assert.Equal(valido, new CriarCategoriaDtoValidator().TestValidate(new CriarCategoriaDto(nome)).IsValid);
        Assert.Equal(valido, new AtualizarCategoriaDtoValidator().TestValidate(new AtualizarCategoriaDto(nome)).IsValid);
    }

    [Fact]
    public void Categoria_NomeComMaisDe100Caracteres_DeveTerErro()
    {
        new CriarCategoriaDtoValidator().TestValidate(new CriarCategoriaDto(Texto(101))).ShouldHaveValidationErrorFor(c => c.Nome);
        new AtualizarCategoriaDtoValidator().TestValidate(new AtualizarCategoriaDto(Texto(101))).ShouldHaveValidationErrorFor(c => c.Nome);
    }

    // ---------- Fornecedor / Cliente / Armazém (nome obrigatório) ----------

    [Fact]
    public void Fornecedor_NomeVazio_DeveTerErro()
    {
        new CriarFornecedorDtoValidator().TestValidate(new CriarFornecedorDto("", null, null)).ShouldHaveValidationErrorFor(f => f.Nome);
        new AtualizarFornecedorDtoValidator().TestValidate(new AtualizarFornecedorDto("", null, null)).ShouldHaveValidationErrorFor(f => f.Nome);
    }

    [Fact]
    public void Fornecedor_NomeComMaisDe200Caracteres_DeveTerErro()
        => new CriarFornecedorDtoValidator().TestValidate(new CriarFornecedorDto(Texto(201), null, null)).ShouldHaveValidationErrorFor(f => f.Nome);

    [Fact]
    public void Fornecedor_Valido_NaoDeveTerErros()
        => new CriarFornecedorDtoValidator().TestValidate(new CriarFornecedorDto("ACME", null, null)).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Cliente_NomeVazio_DeveTerErro()
    {
        new CriarClienteDtoValidator().TestValidate(new CriarClienteDto("", null, null)).ShouldHaveValidationErrorFor(c => c.Nome);
        new AtualizarClienteDtoValidator().TestValidate(new AtualizarClienteDto("", null, null)).ShouldHaveValidationErrorFor(c => c.Nome);
    }

    [Fact]
    public void Cliente_NomeComMaisDe200Caracteres_DeveTerErro()
        => new CriarClienteDtoValidator().TestValidate(new CriarClienteDto(Texto(201), null, null)).ShouldHaveValidationErrorFor(c => c.Nome);

    [Fact]
    public void Armazem_NomeVazio_DeveTerErro()
    {
        new CriarArmazemDtoValidator().TestValidate(new CriarArmazemDto("", null)).ShouldHaveValidationErrorFor(a => a.Nome);
        new AtualizarArmazemDtoValidator().TestValidate(new AtualizarArmazemDto("", null)).ShouldHaveValidationErrorFor(a => a.Nome);
    }

    [Fact]
    public void Armazem_NomeComMaisDe150Caracteres_DeveTerErro()
        => new CriarArmazemDtoValidator().TestValidate(new CriarArmazemDto(Texto(151), null)).ShouldHaveValidationErrorFor(a => a.Nome);

    [Fact]
    public void Armazem_NomeComExatamente150Caracteres_EhValido()
        => new CriarArmazemDtoValidator().TestValidate(new CriarArmazemDto(Texto(150), null)).ShouldNotHaveAnyValidationErrors();

    // ---------- Localização ----------

    private static CriarLocalizacaoDto Loc(Guid? armazem = null, string corredor = "A", string prateleira = "1", string nivel = "2", string codigo = "A-1-2")
        => new(armazem ?? Guid.NewGuid(), corredor, prateleira, nivel, codigo);

    [Fact]
    public void CriarLocalizacao_Valida_NaoDeveTerErros()
        => new CriarLocalizacaoDtoValidator().TestValidate(Loc()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void CriarLocalizacao_SemArmazem_DeveTerErro()
        => new CriarLocalizacaoDtoValidator().TestValidate(Loc(armazem: Guid.Empty)).ShouldHaveValidationErrorFor(l => l.ArmazemId);

    [Theory]
    [InlineData("", "1", "2", "A-1-2", nameof(CriarLocalizacaoDto.Corredor))]
    [InlineData("A", "", "2", "A-1-2", nameof(CriarLocalizacaoDto.Prateleira))]
    [InlineData("A", "1", "", "A-1-2", nameof(CriarLocalizacaoDto.Nivel))]
    [InlineData("A", "1", "2", "", nameof(CriarLocalizacaoDto.Codigo))]
    public void CriarLocalizacao_CampoObrigatorioVazio_DeveTerErroNoCampo(string corredor, string prateleira, string nivel, string codigo, string campo)
    {
        var resultado = new CriarLocalizacaoDtoValidator().TestValidate(Loc(corredor: corredor, prateleira: prateleira, nivel: nivel, codigo: codigo));
        resultado.ShouldHaveValidationErrorFor(campo);
    }

    [Fact]
    public void CriarLocalizacao_CodigoComMaisDe50Caracteres_DeveTerErro()
        => new CriarLocalizacaoDtoValidator().TestValidate(Loc(codigo: Texto(51))).ShouldHaveValidationErrorFor(l => l.Codigo);

    [Fact]
    public void CriarLocalizacao_CorredorComMaisDe20Caracteres_DeveTerErro()
        => new CriarLocalizacaoDtoValidator().TestValidate(Loc(corredor: Texto(21))).ShouldHaveValidationErrorFor(l => l.Corredor);

    [Fact]
    public void AtualizarLocalizacao_CodigoVazio_DeveTerErro()
        => new AtualizarLocalizacaoDtoValidator().TestValidate(new AtualizarLocalizacaoDto("A", "1", "2", "")).ShouldHaveValidationErrorFor(l => l.Codigo);

    [Fact]
    public void AtualizarLocalizacao_Valida_NaoDeveTerErros()
        => new AtualizarLocalizacaoDtoValidator().TestValidate(new AtualizarLocalizacaoDto("A", "1", "2", "A-1-2")).ShouldNotHaveAnyValidationErrors();
}
