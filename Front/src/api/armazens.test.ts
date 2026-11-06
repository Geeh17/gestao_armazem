import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { atualizarArmazem, criarArmazem, excluirArmazem, listarArmazens } from "./armazens";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/armazens", () => {
  it("listarArmazens chama /api/armazens", async () => {
    await listarArmazens();
    expect(apiFetch).toHaveBeenCalledWith("/api/armazens");
  });

  it("criarArmazem chama /api/armazens", async () => {
    await criarArmazem({ nome: "Central", endereco: null });
    expect(apiFetch).toHaveBeenCalledWith("/api/armazens", { method: "POST", body: { nome: "Central", endereco: null } });
  });

  it("atualizarArmazem chama /api/armazens/x1", async () => {
    await atualizarArmazem("x1", { nome: "Central", endereco: null });
    expect(apiFetch).toHaveBeenCalledWith("/api/armazens/x1", { method: "PUT", body: { nome: "Central", endereco: null } });
  });

  it("excluirArmazem chama /api/armazens/x1", async () => {
    await excluirArmazem("x1");
    expect(apiFetch).toHaveBeenCalledWith("/api/armazens/x1", { method: "DELETE" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarArmazens()).resolves.toBe("resposta");
  });
});
