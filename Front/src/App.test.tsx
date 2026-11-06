import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter, Outlet } from "react-router-dom";
import App from "./App";
import { setToken } from "@/api/client";
import { montarTokenFake } from "@/test/token";

// Páginas e AppShell são substituídos por marcadores: aqui só importa o roteamento e os guards.
vi.mock("@/components/layout/AppShell", () => ({ AppShell: () => <Outlet /> }));
vi.mock("@/pages/LoginPage", () => ({ LoginPage: () => <div>pagina:Login</div> }));
vi.mock("@/pages/DashboardPage", () => ({ DashboardPage: () => <div>pagina:Dashboard</div> }));
vi.mock("@/pages/ProdutosListPage", () => ({ ProdutosListPage: () => <div>pagina:ProdutosList</div> }));
vi.mock("@/pages/ProdutoFormPage", () => ({ ProdutoFormPage: () => <div>pagina:ProdutoForm</div> }));
vi.mock("@/pages/CategoriasPage", () => ({ CategoriasPage: () => <div>pagina:Categorias</div> }));
vi.mock("@/pages/EstoquePage", () => ({ EstoquePage: () => <div>pagina:Estoque</div> }));
vi.mock("@/pages/MovimentacoesPage", () => ({ MovimentacoesPage: () => <div>pagina:Movimentacoes</div> }));
vi.mock("@/pages/FornecedoresPage", () => ({ FornecedoresPage: () => <div>pagina:Fornecedores</div> }));
vi.mock("@/pages/ClientesPage", () => ({ ClientesPage: () => <div>pagina:Clientes</div> }));
vi.mock("@/pages/PedidosRecebimentoListPage", () => ({ PedidosRecebimentoListPage: () => <div>pagina:PedidosRecebimentoList</div> }));
vi.mock("@/pages/PedidoRecebimentoFormPage", () => ({ PedidoRecebimentoFormPage: () => <div>pagina:PedidoRecebimentoForm</div> }));
vi.mock("@/pages/PedidoRecebimentoDetailPage", () => ({ PedidoRecebimentoDetailPage: () => <div>pagina:PedidoRecebimentoDetail</div> }));
vi.mock("@/pages/PedidosExpedicaoListPage", () => ({ PedidosExpedicaoListPage: () => <div>pagina:PedidosExpedicaoList</div> }));
vi.mock("@/pages/PedidoExpedicaoFormPage", () => ({ PedidoExpedicaoFormPage: () => <div>pagina:PedidoExpedicaoForm</div> }));
vi.mock("@/pages/PedidoExpedicaoDetailPage", () => ({ PedidoExpedicaoDetailPage: () => <div>pagina:PedidoExpedicaoDetail</div> }));
vi.mock("@/pages/RelatoriosPage", () => ({ RelatoriosPage: () => <div>pagina:Relatorios</div> }));
vi.mock("@/pages/ArmazensPage", () => ({ ArmazensPage: () => <div>pagina:Armazens</div> }));
vi.mock("@/pages/LocalizacoesPage", () => ({ LocalizacoesPage: () => <div>pagina:Localizacoes</div> }));
vi.mock("@/pages/UsuariosPage", () => ({ UsuariosPage: () => <div>pagina:Usuarios</div> }));
vi.mock("@/pages/PerfisPage", () => ({ PerfisPage: () => <div>pagina:Perfis</div> }));
vi.mock("@/pages/TrocarSenhaPage", () => ({ TrocarSenhaPage: () => <div>pagina:TrocarSenha</div> }));

function renderEm(caminho: string) {
  return render(<MemoryRouter initialEntries={[caminho]}><App /></MemoryRouter>);
}

function logarComo(role: string) {
  setToken(montarTokenFake({ sub: "u1", role }));
}

describe("App (roteamento)", () => {
  it("sem sessão, qualquer rota protegida vai para o login", () => {
    renderEm("/produtos");
    expect(screen.getByText("pagina:Login")).toBeInTheDocument();
  });

  it("a rota /login é pública", () => {
    renderEm("/login");
    expect(screen.getByText("pagina:Login")).toBeInTheDocument();
  });

  it("com sessão, / abre o dashboard", () => {
    logarComo("Operador de Armazem");
    renderEm("/");
    expect(screen.getByText("pagina:Dashboard")).toBeInTheDocument();
  });

  it.each([
    ["/produtos", "ProdutosList"],
    ["/produtos/novo", "ProdutoForm"],
    ["/produtos/abc/editar", "ProdutoForm"],
    ["/categorias", "Categorias"],
    ["/estoque", "Estoque"],
    ["/movimentacoes", "Movimentacoes"],
    ["/fornecedores", "Fornecedores"],
    ["/clientes", "Clientes"],
    ["/pedidos-recebimento", "PedidosRecebimentoList"],
    ["/pedidos-recebimento/novo", "PedidoRecebimentoForm"],
    ["/pedidos-recebimento/123", "PedidoRecebimentoDetail"],
    ["/pedidos-expedicao", "PedidosExpedicaoList"],
    ["/pedidos-expedicao/novo", "PedidoExpedicaoForm"],
    ["/pedidos-expedicao/123", "PedidoExpedicaoDetail"],
    ["/relatorios", "Relatorios"],
    ["/armazens", "Armazens"],
    ["/localizacoes", "Localizacoes"],
    ["/trocar-senha", "TrocarSenha"],
  ])("com sessão, %s abre a página correta", (caminho, pagina) => {
    logarComo("Operador de Armazem");
    renderEm(caminho);
    expect(screen.getByText(`pagina:${pagina}`)).toBeInTheDocument();
  });

  it.each(["/usuarios", "/perfis"])("%s é bloqueada para quem não é Administrador", (caminho) => {
    logarComo("Operador de Armazem");
    renderEm(caminho);
    expect(screen.getByText("pagina:Dashboard")).toBeInTheDocument();
  });

  it.each([["/usuarios", "Usuarios"], ["/perfis", "Perfis"]])("%s abre para o Administrador", (caminho, pagina) => {
    logarComo("Administrador");
    renderEm(caminho);
    expect(screen.getByText(`pagina:${pagina}`)).toBeInTheDocument();
  });

  it("rota desconhecida volta para o dashboard", () => {
    logarComo("Administrador");
    renderEm("/nao-existe");
    expect(screen.getByText("pagina:Dashboard")).toBeInTheDocument();
  });
});
