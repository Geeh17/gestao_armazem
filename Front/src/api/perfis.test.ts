import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { criarPerfil, listarPerfis } from "./perfis";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/perfis", () => {
  it("listarPerfis chama /api/perfis", async () => {
    await listarPerfis();
    expect(apiFetch).toHaveBeenCalledWith("/api/perfis");
  });

  it("criarPerfil chama /api/perfis", async () => {
    await criarPerfil({ nome: "Operador" });
    expect(apiFetch).toHaveBeenCalledWith("/api/perfis", { method: "POST", body: { nome: "Operador" } });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarPerfis()).resolves.toBe("resposta");
  });
});
