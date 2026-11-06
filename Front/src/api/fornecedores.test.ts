import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { atualizarFornecedor, criarFornecedor, excluirFornecedor, listarFornecedores } from "./fornecedores";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/fornecedores", () => {
  it("listarFornecedores chama /api/fornecedores", async () => {
    await listarFornecedores();
    expect(apiFetch).toHaveBeenCalledWith("/api/fornecedores");
  });

  it("criarFornecedor chama /api/fornecedores", async () => {
    await criarFornecedor({ nome: "ACME", cnpj: null, contato: null });
    expect(apiFetch).toHaveBeenCalledWith("/api/fornecedores", { method: "POST", body: { nome: "ACME", cnpj: null, contato: null } });
  });

  it("atualizarFornecedor chama /api/fornecedores/x1", async () => {
    await atualizarFornecedor("x1", { nome: "ACME", cnpj: null, contato: null });
    expect(apiFetch).toHaveBeenCalledWith("/api/fornecedores/x1", { method: "PUT", body: { nome: "ACME", cnpj: null, contato: null } });
  });

  it("excluirFornecedor chama /api/fornecedores/x1", async () => {
    await excluirFornecedor("x1");
    expect(apiFetch).toHaveBeenCalledWith("/api/fornecedores/x1", { method: "DELETE" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarFornecedores()).resolves.toBe("resposta");
  });
});
