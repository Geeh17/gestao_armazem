import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { atualizarCliente, criarCliente, excluirCliente, listarClientes } from "./clientes";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/clientes", () => {
  it("listarClientes chama /api/clientes", async () => {
    await listarClientes();
    expect(apiFetch).toHaveBeenCalledWith("/api/clientes");
  });

  it("criarCliente chama /api/clientes", async () => {
    await criarCliente({ nome: "Loja X", documento: null, contato: null });
    expect(apiFetch).toHaveBeenCalledWith("/api/clientes", { method: "POST", body: { nome: "Loja X", documento: null, contato: null } });
  });

  it("atualizarCliente chama /api/clientes/x1", async () => {
    await atualizarCliente("x1", { nome: "Loja X", documento: null, contato: null });
    expect(apiFetch).toHaveBeenCalledWith("/api/clientes/x1", { method: "PUT", body: { nome: "Loja X", documento: null, contato: null } });
  });

  it("excluirCliente chama /api/clientes/x1", async () => {
    await excluirCliente("x1");
    expect(apiFetch).toHaveBeenCalledWith("/api/clientes/x1", { method: "DELETE" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarClientes()).resolves.toBe("resposta");
  });
});
