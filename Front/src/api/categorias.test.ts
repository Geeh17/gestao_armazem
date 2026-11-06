import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { atualizarCategoria, criarCategoria, excluirCategoria, listarCategorias } from "./categorias";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/categorias", () => {
  it("listarCategorias chama /api/categorias", async () => {
    await listarCategorias();
    expect(apiFetch).toHaveBeenCalledWith("/api/categorias");
  });

  it("criarCategoria chama /api/categorias", async () => {
    await criarCategoria({ nome: "Bebidas" });
    expect(apiFetch).toHaveBeenCalledWith("/api/categorias", { method: "POST", body: { nome: "Bebidas" } });
  });

  it("atualizarCategoria chama /api/categorias/c1", async () => {
    await atualizarCategoria("c1", { nome: "Novo" });
    expect(apiFetch).toHaveBeenCalledWith("/api/categorias/c1", { method: "PUT", body: { nome: "Novo" } });
  });

  it("excluirCategoria chama /api/categorias/c1", async () => {
    await excluirCategoria("c1");
    expect(apiFetch).toHaveBeenCalledWith("/api/categorias/c1", { method: "DELETE" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarCategorias()).resolves.toBe("resposta");
  });
});
