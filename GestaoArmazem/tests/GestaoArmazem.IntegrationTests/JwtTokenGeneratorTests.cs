using System.IdentityModel.Tokens.Jwt;
using GestaoArmazem.Domain.Entities;
using GestaoArmazem.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Xunit;

namespace GestaoArmazem.Infrastructure.Tests;

public class JwtTokenGeneratorTests
{
    private const string ChaveDeTeste = "chave-de-teste-com-mais-de-32-caracteres-123456";

    private static JwtSettings Config(int minutos = 60, int diasRefresh = 7) => new()
    {
        Issuer = "GestaoArmazem.Tests",
        Audience = "GestaoArmazem.Tests.Clients",
        SecretKey = ChaveDeTeste,
        ExpiryMinutes = minutos,
        RefreshTokenExpiryDays = diasRefresh,
    };

    private static JwtTokenGenerator Criar(JwtSettings? settings = null)
        => new(Options.Create(settings ?? Config()));

    private static Usuario UsuarioDeTeste() => new()
    {
        Id = Guid.NewGuid(),
        Nome = "João da Conceição",
        Email = "joao@empresa.com",
        PerfilId = Guid.NewGuid(),
    };

    [Fact]
    public void GerarToken_DeveIncluirOsClaimsEsperados()
    {
        var usuario = UsuarioDeTeste();

        var (token, _) = Criar().GerarToken(usuario, "Administrador");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(usuario.Id.ToString(), jwt.Subject);
        Assert.Equal("joao@empresa.com", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("João da Conceição", jwt.Claims.First(c => c.Type == "name").Value);
        Assert.Equal("Administrador", jwt.Claims.First(c => c.Type == "role").Value);
    }

    [Fact]
    public void GerarToken_DeveUsarIssuerEAudienceDaConfiguracao()
    {
        var (token, _) = Criar().GerarToken(UsuarioDeTeste(), "Administrador");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("GestaoArmazem.Tests", jwt.Issuer);
        Assert.Contains("GestaoArmazem.Tests.Clients", jwt.Audiences);
    }

    [Fact]
    public void GerarToken_ExpiraEmAcordoComAConfiguracao()
    {
        var antes = DateTime.UtcNow;

        var (_, expiraEm) = Criar(Config(minutos: 15)).GerarToken(UsuarioDeTeste(), "Administrador");

        Assert.InRange(expiraEm, antes.AddMinutes(15).AddSeconds(-5), DateTime.UtcNow.AddMinutes(15).AddSeconds(5));
    }

    [Fact]
    public void GerarToken_CadaChamadaTemUmJtiDiferente()
    {
        var gerador = Criar();
        var usuario = UsuarioDeTeste();

        var jti1 = new JwtSecurityTokenHandler().ReadJwtToken(gerador.GerarToken(usuario, "Administrador").Token).Id;
        var jti2 = new JwtSecurityTokenHandler().ReadJwtToken(gerador.GerarToken(usuario, "Administrador").Token).Id;

        Assert.NotEqual(jti1, jti2);
    }

    [Fact]
    public void GerarToken_AssinaturaValidaComAChaveConfigurada()
    {
        var (token, _) = Criar().GerarToken(UsuarioDeTeste(), "Administrador");

        var parametros = new TokenValidationParameters
        {
            ValidIssuer = "GestaoArmazem.Tests",
            ValidAudience = "GestaoArmazem.Tests.Clients",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ChaveDeTeste)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "name",
            RoleClaimType = "role",
        };

        var principal = new JwtSecurityTokenHandler { MapInboundClaims = false }
            .ValidateToken(token, parametros, out _);

        Assert.True(principal.IsInRole("Administrador"));
        Assert.Equal("João da Conceição", principal.Identity!.Name);
    }

    [Fact]
    public void GerarToken_NaoValidaComOutraChave()
    {
        var (token, _) = Criar().GerarToken(UsuarioDeTeste(), "Administrador");

        var parametros = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("outra-chave-totalmente-diferente-0123456789")),
        };

        Assert.ThrowsAny<SecurityTokenException>(() => new JwtSecurityTokenHandler().ValidateToken(token, parametros, out _));
    }

    [Fact]
    public void GerarRefreshToken_ExpiraEmAcordoComAConfiguracao()
    {
        var antes = DateTime.UtcNow;

        var (_, expiraEm) = Criar(Config(diasRefresh: 3)).GerarRefreshToken();

        Assert.InRange(expiraEm, antes.AddDays(3).AddSeconds(-5), DateTime.UtcNow.AddDays(3).AddSeconds(5));
    }

    [Fact]
    public void GerarRefreshToken_UsaApenasCaracteresSegurosParaUrl()
    {
        var (token, _) = Criar().GerarRefreshToken();

        Assert.DoesNotContain('+', token);
        Assert.DoesNotContain('/', token);
        Assert.DoesNotContain('=', token);
        Assert.Matches("^[A-Za-z0-9_-]+$", token);
    }

    [Fact]
    public void GerarRefreshToken_Tem64BytesDeEntropia()
    {
        var (token, _) = Criar().GerarRefreshToken();

        // 64 bytes em base64 sem padding = 86 caracteres.
        Assert.Equal(86, token.Length);
    }

    [Fact]
    public void GerarRefreshToken_NaoRepeteValores()
    {
        var gerador = Criar();

        var tokens = Enumerable.Range(0, 100).Select(_ => gerador.GerarRefreshToken().Token).ToHashSet();

        Assert.Equal(100, tokens.Count);
    }
}
