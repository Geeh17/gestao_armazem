import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { atualizarProduto, criarProduto, excluirProduto, listarProdutos, obterProduto } from "./produtos";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/produtos", () => {
  it("listarProdutos usa a paginação padrão", async () => {
    await listarProdutos();
    expect(apiFetch).toHaveBeenCalledWith("/api/produtos?pagina=1&tamanhoPagina=20");
  });

  it("listarProdutos repassa a paginação informada", async () => {
    await listarProdutos(3, 50);
    expect(apiFetch).toHaveBeenCalledWith("/api/produtos?pagina=3&tamanhoPagina=50");
  });

  it("obterProduto chama /api/produtos/p1", async () => {
    await obterProduto("p1");
    expect(apiFetch).toHaveBeenCalledWith("/api/produtos/p1");
  });

  it("criarProduto chama /api/produtos", async () => {
    await criarProduto({ sku: "S1" } as never);
    expect(apiFetch).toHaveBeenCalledWith("/api/produtos", { method: "POST", body: { sku: "S1" } });
  });

  it("atualizarProduto chama /api/produtos/p1", async () => {
    await atualizarProduto("p1", { sku: "S2" } as never);
    expect(apiFetch).toHaveBeenCalledWith("/api/produtos/p1", { method: "PUT", body: { sku: "S2" } });
  });

  it("excluirProduto chama /api/produtos/p1", async () => {
    await excluirProduto("p1");
    expect(apiFetch).toHaveBeenCalledWith("/api/produtos/p1", { method: "DELETE" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarProdutos()).resolves.toBe("resposta");
  });
});
