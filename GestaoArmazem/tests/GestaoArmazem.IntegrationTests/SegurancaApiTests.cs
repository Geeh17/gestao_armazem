using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace GestaoArmazem.IntegrationTests;

/// <summary>Autenticação, refresh token, permissões por perfil (RN07), rate limit e health check.</summary>
[Collection("Integracao")]
public class SegurancaApiTests
{
    private const string SenhaPadrao = "Senha@12345";

    private readonly IntegrationTestFixture _fixture;

    public SegurancaApiTests(IntegrationTestFixture fixture) => _fixture = fixture;

    private static async Task<UsuarioApi> CriarUsuarioAsync(HttpClient admin, string nomePerfil, string? email = null, string senha = SenhaPadrao)
    {
        var perfis = await admin.GetFromJsonAsync<List<PerfilApi>>("/api/perfis");
        var perfil = perfis!.Single(p => p.Nome == nomePerfil);

        var resposta = await admin.PostAsJsonAsync("/api/usuarios", new
        {
            nome = "Usuário de teste",
            email = email ?? $"{ApiTeste.Unico("u")}@teste.com",
            senha,
            perfilId = perfil.Id
        });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<UsuarioApi>();
    }

    // ---------- Autenticação ----------

    [Theory]
    [InlineData("/api/produtos")]
    [InlineData("/api/categorias")]
    [InlineData("/api/fornecedores")]
    [InlineData("/api/clientes")]
    [InlineData("/api/armazens")]
    [InlineData("/api/localizacoes")]
    [InlineData("/api/pedidos-recebimento")]
    [InlineData("/api/pedidos-expedicao")]
    [InlineData("/api/relatorios/estoque-baixo")]
    [InlineData("/api/usuarios")]
    [InlineData("/api/perfis")]
    public async Task Endpoints_SemToken_Retornam401(string url)
    {
        var c = _fixture.CriarCliente();

        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Endpoint_ComTokenAdulterado_Retorna401()
    {
        var c = _fixture.CriarCliente();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/produtos")).StatusCode);
    }

    [Fact]
    public async Task Login_ComCredenciaisErradas_Retorna401ComMensagemGenerica()
    {
        var c = _fixture.CriarCliente();

        var emailInexistente = await c.PostAsJsonAsync("/api/auth/login", new { email = "ninguem@teste.com", senha = "qualquer" });
        var senhaErrada = await c.PostAsJsonAsync("/api/auth/login", new { email = "admin@gestaoarmazem.local", senha = "errada" });

        Assert.Equal(HttpStatusCode.Unauthorized, emailInexistente.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, senhaErrada.StatusCode);
        // Mesma mensagem nos dois casos: não revela se o e-mail existe.
        Assert.Equal(await emailInexistente.MensagemDeErroAsync(), await senhaErrada.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Login_ExcedendoOLimite_Retorna429_DoMesmoIp()
    {
        var c = _fixture.CriarCliente(ip: "203.0.113.77");

        for (var i = 0; i < 5; i++)
        {
            var tentativa = await c.PostAsJsonAsync("/api/auth/login", new { email = "ninguem@teste.com", senha = "errada" });
            Assert.Equal(HttpStatusCode.Unauthorized, tentativa.StatusCode);
        }

        var bloqueada = await c.PostAsJsonAsync("/api/auth/login", new { email = "ninguem@teste.com", senha = "errada" });

        Assert.Equal((HttpStatusCode)429, bloqueada.StatusCode);
        Assert.Contains("Muitas tentativas", await bloqueada.MensagemDeErroAsync());
    }

    [Fact]
    public async Task Login_DeOutroIp_NaoEhAfetadoPeloLimiteDeUmIp()
    {
        var bloqueado = _fixture.CriarCliente(ip: "203.0.113.88");
        for (var i = 0; i < 6; i++)
        {
            await bloqueado.PostAsJsonAsync("/api/auth/login", new { email = "ninguem@teste.com", senha = "errada" });
        }

        var outro = _fixture.CriarCliente(ip: "203.0.113.89");
        var resposta = await outro.PostAsJsonAsync("/api/auth/login", new { email = "admin@gestaoarmazem.local", senha = "Admin@123" });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // ---------- Refresh token ----------

    [Fact]
    public async Task Refresh_RotacionaOToken_EOAntigoPassaAserInvalido()
    {
        var c = _fixture.CriarCliente();
        var inicial = await c.AutenticarComoAsync("admin@gestaoarmazem.local", "Admin@123");

        var renovado = await c.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = inicial.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, renovado.StatusCode);
        var novo = await renovado.LerAsync<TokenApi>();
        Assert.NotEqual(inicial.RefreshToken, novo.RefreshToken);
        Assert.NotEqual(inicial.Token, novo.Token);

        // Reutilizar o refresh token antigo (rotação) deve falhar.
        var reutilizado = await c.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = inicial.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reutilizado.StatusCode);

        // O novo continua valendo.
        var segundaRenovacao = await c.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = novo.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, segundaRenovacao.StatusCode);
    }

    [Fact]
    public async Task Refresh_ComTokenInexistente_Retorna401()
    {
        var c = _fixture.CriarCliente();

        var resposta = await c.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = "token-que-nao-existe" });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Logout_RevogaOReFreshToken_EEhIdempotente()
    {
        var c = _fixture.CriarCliente();
        var token = await c.AutenticarComoAsync("admin@gestaoarmazem.local", "Admin@123");

        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsJsonAsync("/api/auth/logout", new { refreshToken = token.RefreshToken })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = token.RefreshToken })).StatusCode);

        // Repetir o logout, ou usar um token que nunca existiu, não é erro.
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsJsonAsync("/api/auth/logout", new { refreshToken = token.RefreshToken })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsJsonAsync("/api/auth/logout", new { refreshToken = "inexistente" })).StatusCode);
    }

    // ---------- Permissões por perfil (RN07) ----------

    [Fact]
    public async Task Operador_NaoAcessaUsuariosNemPerfis_MasAcessaOsDemaisCadastros()
    {
        var admin = await _fixture.CriarClienteAdminAsync();
        var email = $"{ApiTeste.Unico("op")}@teste.com";
        await CriarUsuarioAsync(admin, "Operador de Armazem", email);

        var operador = _fixture.CriarCliente();
        await operador.AutenticarComoAsync(email, SenhaPadrao);

        Assert.Equal(HttpStatusCode.Forbidden, (await operador.GetAsync("/api/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operador.GetAsync("/api/perfis")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operador.PostAsJsonAsync("/api/usuarios", new { nome = "X", email = "x@x.com", senha = SenhaPadrao, perfilId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await operador.GetAsync("/api/produtos")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await operador.GetAsync("/api/armazens")).StatusCode);
    }

    [Fact]
    public async Task Administrador_AcessaUsuariosEPerfis()
    {
        var admin = await _fixture.CriarClienteAdminAsync();

        var perfis = await admin.GetFromJsonAsync<List<PerfilApi>>("/api/perfis");
        Assert.Contains(perfis!, p => p.Nome == "Administrador");
        Assert.Contains(perfis!, p => p.Nome == "Gestor de Estoque");
        Assert.Contains(perfis!, p => p.Nome == "Operador de Armazem");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/usuarios")).StatusCode);
    }

    // ---------- Gestão de usuários ----------

    [Fact]
    public async Task Usuario_EmailDuplicado_Retorna409()
    {
        var admin = await _fixture.CriarClienteAdminAsync();
        var existente = await CriarUsuarioAsync(admin, "Operador de Armazem");
        var perfilId = existente.PerfilId;

        var resposta = await admin.PostAsJsonAsync("/api/usuarios", new { nome = "Outro", email = existente.Email, senha = SenhaPadrao, perfilId });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Usuario_AtualizarETrocarDePerfil()
    {
        var admin = await _fixture.CriarClienteAdminAsync();
        var usuario = await CriarUsuarioAsync(admin, "Operador de Armazem");
        var gestor = (await admin.GetFromJsonAsync<List<PerfilApi>>("/api/perfis"))!.Single(p => p.Nome == "Gestor de Estoque");

        var resposta = await admin.PutAsJsonAsync($"/api/usuarios/{usuario.Id}", new { nome = "Nome novo", email = usuario.Email, perfilId = gestor.Id });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.LerAsync<UsuarioApi>();
        Assert.Equal("Nome novo", corpo.Nome);
        Assert.Equal("Gestor de Estoque", corpo.PerfilNome);
    }

    [Fact]
    public async Task Usuario_ResetarSenha_PermiteLoginComANovaSenhaEBloqueiaAAntiga()
    {
        var admin = await _fixture.CriarClienteAdminAsync();
        var usuario = await CriarUsuarioAsync(admin, "Operador de Armazem");

        var reset = await admin.PostAsJsonAsync($"/api/usuarios/{usuario.Id}/resetar-senha", new { novaSenha = "NovaSenha@999" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var c = _fixture.CriarCliente();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/auth/login", new { email = usuario.Email, senha = SenhaPadrao })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/auth/login", new { email = usuario.Email, senha = "NovaSenha@999" })).StatusCode);
    }

    [Fact]
    public async Task AlterarSenha_ExigeASenhaAtualCorreta()
    {
        var admin = await _fixture.CriarClienteAdminAsync();
        var usuario = await CriarUsuarioAsync(admin, "Operador de Armazem");
        var c = _fixture.CriarCliente();
        await c.AutenticarComoAsync(usuario.Email, SenhaPadrao);

        var errada = await c.PostAsJsonAsync("/api/auth/alterar-senha", new { senhaAtual = "senha-errada", novaSenha = "OutraSenha@123" });
        Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);

        var correta = await c.PostAsJsonAsync("/api/auth/alterar-senha", new { senhaAtual = SenhaPadrao, novaSenha = "OutraSenha@123" });
        Assert.Equal(HttpStatusCode.NoContent, correta.StatusCode);

        var novoLogin = _fixture.CriarCliente();
        Assert.Equal(HttpStatusCode.OK, (await novoLogin.PostAsJsonAsync("/api/auth/login", new { email = usuario.Email, senha = "OutraSenha@123" })).StatusCode);
    }

    [Fact]
    public async Task Usuario_ComMovimentacoesRegistradas_NaoPodeSerExcluido_SemMovimentacoesPode()
    {
        var admin = await _fixture.CriarClienteAdminAsync();
        var comHistorico = await CriarUsuarioAsync(admin, "Operador de Armazem");
        var semHistorico = await CriarUsuarioAsync(admin, "Operador de Armazem");
        var produto = await admin.CriarProdutoAsync();
        await admin.EntradaAsync(produto.Id, (await admin.LocalizacaoSeedAsync()).Id, 1, comHistorico.Id);

        var bloqueado = await admin.DeleteAsync($"/api/usuarios/{comHistorico.Id}");
        Assert.Equal(HttpStatusCode.Conflict, bloqueado.StatusCode);
        Assert.Contains("não pode ser excluído", await bloqueado.MensagemDeErroAsync());

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/usuarios/{semHistorico.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/usuarios/{semHistorico.Id}")).StatusCode);
    }

    // ---------- Infra ----------

    [Fact]
    public async Task HealthCheck_NaoExigeAutenticacao_EConfirmaOBanco()
    {
        var c = _fixture.CriarCliente();

        var resposta = await c.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("Healthy", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RotaInexistente_Retorna404()
    {
        var c = await _fixture.CriarClienteAdminAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/nao-existe")).StatusCode);
    }
}
