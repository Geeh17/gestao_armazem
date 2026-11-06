import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { atualizarLocalizacao, criarLocalizacao, excluirLocalizacao, listarLocalizacoes } from "./localizacoes";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/localizacoes", () => {
  it("listarLocalizacoes chama /api/localizacoes", async () => {
    await listarLocalizacoes();
    expect(apiFetch).toHaveBeenCalledWith("/api/localizacoes");
  });

  it("criarLocalizacao chama /api/localizacoes", async () => {
    await criarLocalizacao({ armazemId: "a1", corredor: "A", prateleira: "1", nivel: "2", codigo: "A-1-2" });
    expect(apiFetch).toHaveBeenCalledWith("/api/localizacoes", { method: "POST", body: { armazemId: "a1", corredor: "A", prateleira: "1", nivel: "2", codigo: "A-1-2" } });
  });

  it("atualizarLocalizacao chama /api/localizacoes/l1", async () => {
    await atualizarLocalizacao("l1", { corredor: "A", prateleira: "1", nivel: "2", codigo: "A-1-2" });
    expect(apiFetch).toHaveBeenCalledWith("/api/localizacoes/l1", { method: "PUT", body: { corredor: "A", prateleira: "1", nivel: "2", codigo: "A-1-2" } });
  });

  it("excluirLocalizacao chama /api/localizacoes/l1", async () => {
    await excluirLocalizacao("l1");
    expect(apiFetch).toHaveBeenCalledWith("/api/localizacoes/l1", { method: "DELETE" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarLocalizacoes()).resolves.toBe("resposta");
  });
});
