using FluentValidation.TestHelper;
using GestaoArmazem.Application.DTOs;
using GestaoArmazem.Application.Validators;
using Xunit;

namespace GestaoArmazem.Application.Tests;

public class ValidatorsAuthUsuarioTests
{
    // ---------- Login / refresh ----------

    [Fact]
    public void Login_Valido_NaoDeveTerErros()
        => new LoginDtoValidator().TestValidate(new LoginDto("ana@empresa.com", "senha")).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("")]
    [InlineData("nao-e-email")]
    public void Login_EmailInvalido_DeveTerErro(string email)
        => new LoginDtoValidator().TestValidate(new LoginDto(email, "senha")).ShouldHaveValidationErrorFor(l => l.Email);

    [Fact]
    public void Login_SenhaVazia_DeveTerErro()
        => new LoginDtoValidator().TestValidate(new LoginDto("ana@empresa.com", "")).ShouldHaveValidationErrorFor(l => l.Senha);

    [Theory]
    [InlineData("", false)]
    [InlineData("token-qualquer", true)]
    public void RefreshToken_Obrigatorio(string token, bool valido)
        => Assert.Equal(valido, new RefreshTokenRequestDtoValidator().TestValidate(new RefreshTokenRequestDto(token)).IsValid);

    // ---------- Perfil ----------

    [Fact]
    public void Perfil_NomeVazio_DeveTerErro()
        => new CriarPerfilDtoValidator().TestValidate(new CriarPerfilDto("")).ShouldHaveValidationErrorFor(p => p.Nome);

    [Fact]
    public void Perfil_NomeComMaisDe50Caracteres_DeveTerErro()
        => new CriarPerfilDtoValidator().TestValidate(new CriarPerfilDto(new string('p', 51))).ShouldHaveValidationErrorFor(p => p.Nome);

    [Fact]
    public void Perfil_Valido_NaoDeveTerErros()
        => new CriarPerfilDtoValidator().TestValidate(new CriarPerfilDto("Conferente")).ShouldNotHaveAnyValidationErrors();

    // ---------- Criar usuário ----------

    private static CriarUsuarioDto Usuario(string nome = "Ana", string email = "ana@empresa.com", string senha = "Senha@123")
        => new(nome, email, senha, Guid.NewGuid());

    [Fact]
    public void CriarUsuario_Valido_NaoDeveTerErros()
        => new CriarUsuarioDtoValidator().TestValidate(Usuario()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void CriarUsuario_SenhaComMenosDe8Caracteres_DeveTerErro()
        => new CriarUsuarioDtoValidator().TestValidate(Usuario(senha: "1234567")).ShouldHaveValidationErrorFor(u => u.Senha);

    [Fact]
    public void CriarUsuario_SenhaComExatamente8Caracteres_EhValida()
        => new CriarUsuarioDtoValidator().TestValidate(Usuario(senha: "12345678")).ShouldNotHaveValidationErrorFor(u => u.Senha);

    [Fact]
    public void CriarUsuario_EmailInvalido_DeveTerErro()
        => new CriarUsuarioDtoValidator().TestValidate(Usuario(email: "ana")).ShouldHaveValidationErrorFor(u => u.Email);

    [Fact]
    public void CriarUsuario_NomeVazio_DeveTerErro()
        => new CriarUsuarioDtoValidator().TestValidate(Usuario(nome: "")).ShouldHaveValidationErrorFor(u => u.Nome);

    [Fact]
    public void CriarUsuario_SemPerfil_DeveTerErro()
        => new CriarUsuarioDtoValidator().TestValidate(new CriarUsuarioDto("Ana", "ana@empresa.com", "Senha@123", Guid.Empty))
            .ShouldHaveValidationErrorFor(u => u.PerfilId);

    // ---------- Atualizar usuário ----------

    [Fact]
    public void AtualizarUsuario_Valido_NaoDeveTerErros()
        => new AtualizarUsuarioDtoValidator().TestValidate(new AtualizarUsuarioDto("Ana", "ana@empresa.com", Guid.NewGuid())).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void AtualizarUsuario_EmailInvalidoESemPerfil_DeveTerErros()
    {
        var resultado = new AtualizarUsuarioDtoValidator().TestValidate(new AtualizarUsuarioDto("Ana", "x", Guid.Empty));
        resultado.ShouldHaveValidationErrorFor(u => u.Email);
        resultado.ShouldHaveValidationErrorFor(u => u.PerfilId);
    }

    // ---------- Senhas ----------

    [Fact]
    public void ResetarSenha_Curta_DeveTerErro()
        => new ResetarSenhaDtoValidator().TestValidate(new ResetarSenhaDto("abc")).ShouldHaveValidationErrorFor(r => r.NovaSenha);

    [Fact]
    public void ResetarSenha_Valida_NaoDeveTerErros()
        => new ResetarSenhaDtoValidator().TestValidate(new ResetarSenhaDto("NovaSenha@1")).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void AlterarSenha_Valida_NaoDeveTerErros()
        => new AlterarSenhaDtoValidator().TestValidate(new AlterarSenhaDto("Antiga@123", "Nova@12345")).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void AlterarSenha_NovaIgualAAtual_DeveTerErro()
    {
        var resultado = new AlterarSenhaDtoValidator().TestValidate(new AlterarSenhaDto("MesmaSenha1", "MesmaSenha1"));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.ErrorMessage.Contains("diferente"));
    }

    [Fact]
    public void AlterarSenha_NovaCurta_DeveTerErro()
        => new AlterarSenhaDtoValidator().TestValidate(new AlterarSenhaDto("Antiga@123", "curta")).ShouldHaveValidationErrorFor(a => a.NovaSenha);

    [Fact]
    public void AlterarSenha_SenhaAtualVazia_DeveTerErro()
        => new AlterarSenhaDtoValidator().TestValidate(new AlterarSenhaDto("", "Nova@12345")).ShouldHaveValidationErrorFor(a => a.SenhaAtual);
}
