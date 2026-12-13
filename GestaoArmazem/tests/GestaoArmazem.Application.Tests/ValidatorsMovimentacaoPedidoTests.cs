using FluentValidation.TestHelper;
using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Validators;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class ValidatorsMovimentacaoPedidoTests
{
    private static readonly Guid Produto = Guid.NewGuid();
    private static readonly Guid LocA = Guid.NewGuid();
    private static readonly Guid LocB = Guid.NewGuid();
    private static readonly Guid Usuario = Guid.NewGuid();

    // ---------- Entrada / Saída ----------

    [Fact]
    public void Entrada_Valida_NaoDeveTerErros()
        => new MovimentacaoEntradaDtoValidator().TestValidate(new MovimentacaoEntradaDto(Produto, LocA, 1, Usuario)).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Entrada_QuantidadeNaoPositiva_DeveTerErro(int quantidade)
        => new MovimentacaoEntradaDtoValidator().TestValidate(new MovimentacaoEntradaDto(Produto, LocA, quantidade, Usuario))
            .ShouldHaveValidationErrorFor(m => m.Quantidade);

    [Fact]
    public void Entrada_SemProdutoOuLocalizacao_DeveTerErros()
    {
        var resultado = new MovimentacaoEntradaDtoValidator().TestValidate(new MovimentacaoEntradaDto(Guid.Empty, Guid.Empty, 1, Usuario));
        resultado.ShouldHaveValidationErrorFor(m => m.ProdutoId);
        resultado.ShouldHaveValidationErrorFor(m => m.LocalizacaoId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Saida_QuantidadeNaoPositiva_DeveTerErro(int quantidade)
        => new MovimentacaoSaidaDtoValidator().TestValidate(new MovimentacaoSaidaDto(Produto, LocA, quantidade, Usuario))
            .ShouldHaveValidationErrorFor(m => m.Quantidade);

    [Fact]
    public void Saida_Valida_NaoDeveTerErros()
        => new MovimentacaoSaidaDtoValidator().TestValidate(new MovimentacaoSaidaDto(Produto, LocA, 5, Usuario)).ShouldNotHaveAnyValidationErrors();

    // ---------- Transferência ----------

    [Fact]
    public void Transferencia_Valida_NaoDeveTerErros()
        => new MovimentacaoTransferenciaDtoValidator().TestValidate(new MovimentacaoTransferenciaDto(Produto, LocA, LocB, 2, Usuario))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Transferencia_OrigemIgualAoDestino_DeveTerErro()
    {
        var resultado = new MovimentacaoTransferenciaDtoValidator().TestValidate(new MovimentacaoTransferenciaDto(Produto, LocA, LocA, 2, Usuario));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.ErrorMessage.Contains("diferente"));
    }

    [Fact]
    public void Transferencia_QuantidadeZero_DeveTerErro()
        => new MovimentacaoTransferenciaDtoValidator().TestValidate(new MovimentacaoTransferenciaDto(Produto, LocA, LocB, 0, Usuario))
            .ShouldHaveValidationErrorFor(m => m.Quantidade);

    // ---------- Ajuste ----------

    [Fact]
    public void Ajuste_ContagemZero_EhValida()
        => new AjusteEstoqueDtoValidator().TestValidate(new AjusteEstoqueDto(Produto, LocA, 0, Usuario, "Inventário"))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Ajuste_ContagemNegativa_DeveTerErro()
        => new AjusteEstoqueDtoValidator().TestValidate(new AjusteEstoqueDto(Produto, LocA, -1, Usuario))
            .ShouldHaveValidationErrorFor(a => a.QuantidadeContada);

    [Fact]
    public void Ajuste_SemMotivo_EhValido()
        => new AjusteEstoqueDtoValidator().TestValidate(new AjusteEstoqueDto(Produto, LocA, 3, Usuario, null)).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Ajuste_MotivoComMaisDe300Caracteres_DeveTerErro()
        => new AjusteEstoqueDtoValidator().TestValidate(new AjusteEstoqueDto(Produto, LocA, 3, Usuario, new string('m', 301)))
            .ShouldHaveValidationErrorFor(a => a.Motivo);

    // ---------- Pedido de recebimento ----------

    [Fact]
    public void PedidoRecebimento_Valido_NaoDeveTerErros()
    {
        var dto = new CriarPedidoRecebimentoDto(Guid.NewGuid(), DateTime.UtcNow.AddDays(1),
            new() { new ItemPedidoRecebimentoInputDto(Produto, 10) });
        new CriarPedidoRecebimentoDtoValidator().TestValidate(dto).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void PedidoRecebimento_SemItens_DeveTerErro()
    {
        var dto = new CriarPedidoRecebimentoDto(Guid.NewGuid(), DateTime.UtcNow, new());
        new CriarPedidoRecebimentoDtoValidator().TestValidate(dto).ShouldHaveValidationErrorFor(p => p.Itens);
    }

    [Fact]
    public void PedidoRecebimento_SemFornecedor_DeveTerErro()
    {
        var dto = new CriarPedidoRecebimentoDto(Guid.Empty, DateTime.UtcNow, new() { new ItemPedidoRecebimentoInputDto(Produto, 1) });
        new CriarPedidoRecebimentoDtoValidator().TestValidate(dto).ShouldHaveValidationErrorFor(p => p.FornecedorId);
    }

    [Fact]
    public void PedidoRecebimento_ItemComQuantidadeZero_DeveTerErro()
    {
        var dto = new CriarPedidoRecebimentoDto(Guid.NewGuid(), DateTime.UtcNow, new() { new ItemPedidoRecebimentoInputDto(Produto, 0) });
        Assert.False(new CriarPedidoRecebimentoDtoValidator().TestValidate(dto).IsValid);
    }

    [Fact]
    public void PedidoRecebimento_ItemSemProduto_DeveTerErro()
    {
        var dto = new CriarPedidoRecebimentoDto(Guid.NewGuid(), DateTime.UtcNow, new() { new ItemPedidoRecebimentoInputDto(Guid.Empty, 2) });
        Assert.False(new CriarPedidoRecebimentoDtoValidator().TestValidate(dto).IsValid);
    }

    [Fact]
    public void ConfirmarRecebimento_Valido_NaoDeveTerErros()
        => new ConfirmarRecebimentoItemDtoValidator().TestValidate(new ConfirmarRecebimentoItemDto(3, LocA, Usuario)).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void ConfirmarRecebimento_QuantidadeZeroESemLocalizacao_DeveTerErros()
    {
        var resultado = new ConfirmarRecebimentoItemDtoValidator().TestValidate(new ConfirmarRecebimentoItemDto(0, Guid.Empty, Guid.Empty));
        resultado.ShouldHaveValidationErrorFor(c => c.QuantidadeRecebida);
        resultado.ShouldHaveValidationErrorFor(c => c.LocalizacaoId);
        resultado.ShouldHaveValidationErrorFor(c => c.UsuarioId);
    }

    // ---------- Pedido de expedição ----------

    [Fact]
    public void PedidoExpedicao_Valido_NaoDeveTerErros()
    {
        var dto = new CriarPedidoExpedicaoDto(Guid.NewGuid(), DateTime.UtcNow.AddDays(1),
            new() { new ItemPedidoExpedicaoInputDto(Produto, 4) });
        new CriarPedidoExpedicaoDtoValidator().TestValidate(dto).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void PedidoExpedicao_SemItens_DeveTerErro()
        => new CriarPedidoExpedicaoDtoValidator().TestValidate(new CriarPedidoExpedicaoDto(Guid.NewGuid(), DateTime.UtcNow, new()))
            .ShouldHaveValidationErrorFor(p => p.Itens);

    [Fact]
    public void PedidoExpedicao_SemCliente_DeveTerErro()
        => new CriarPedidoExpedicaoDtoValidator().TestValidate(new CriarPedidoExpedicaoDto(Guid.Empty, DateTime.UtcNow, new() { new ItemPedidoExpedicaoInputDto(Produto, 1) }))
            .ShouldHaveValidationErrorFor(p => p.ClienteId);

    [Fact]
    public void PedidoExpedicao_ItemComQuantidadeNegativa_DeveTerErro()
    {
        var dto = new CriarPedidoExpedicaoDto(Guid.NewGuid(), DateTime.UtcNow, new() { new ItemPedidoExpedicaoInputDto(Produto, -2) });
        Assert.False(new CriarPedidoExpedicaoDtoValidator().TestValidate(dto).IsValid);
    }

    [Fact]
    public void ExpedirPedido_Valido_NaoDeveTerErros()
        => new ExpedirPedidoDtoValidator().TestValidate(new ExpedirPedidoDto(new() { new ItemExpedicaoLocalizacaoDto(Guid.NewGuid(), LocA) }, Usuario))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void ExpedirPedido_SemItens_DeveTerErro()
        => new ExpedirPedidoDtoValidator().TestValidate(new ExpedirPedidoDto(new(), Usuario)).ShouldHaveValidationErrorFor(e => e.Itens);

    [Fact]
    public void ExpedirPedido_ItemSemLocalizacao_DeveTerErro()
        => Assert.False(new ExpedirPedidoDtoValidator()
            .TestValidate(new ExpedirPedidoDto(new() { new ItemExpedicaoLocalizacaoDto(Guid.NewGuid(), Guid.Empty) }, Usuario)).IsValid);

    [Fact]
    public void ExpedirPedido_SemUsuario_DeveTerErro()
        => new ExpedirPedidoDtoValidator().TestValidate(new ExpedirPedidoDto(new() { new ItemExpedicaoLocalizacaoDto(Guid.NewGuid(), LocA) }, Guid.Empty))
            .ShouldHaveValidationErrorFor(e => e.UsuarioId);
}
