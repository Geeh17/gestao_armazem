import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { registrarAjuste, registrarEntrada, registrarSaida, registrarTransferencia } from "./movimentacoes";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/movimentacoes", () => {
  it("registrarEntrada chama /api/movimentacoes/entrada", async () => {
    await registrarEntrada({ produtoId: "p", localizacaoId: "l", quantidade: 5, usuarioId: "u" });
    expect(apiFetch).toHaveBeenCalledWith("/api/movimentacoes/entrada", { method: "POST", body: { produtoId: "p", localizacaoId: "l", quantidade: 5, usuarioId: "u" } });
  });

  it("registrarSaida chama /api/movimentacoes/saida", async () => {
    await registrarSaida({ produtoId: "p", localizacaoId: "l", quantidade: 5, usuarioId: "u" });
    expect(apiFetch).toHaveBeenCalledWith("/api/movimentacoes/saida", { method: "POST", body: { produtoId: "p", localizacaoId: "l", quantidade: 5, usuarioId: "u" } });
  });

  it("registrarTransferencia chama /api/movimentacoes/transferencia", async () => {
    await registrarTransferencia({ produtoId: "p", localizacaoOrigemId: "o", localizacaoDestinoId: "d", quantidade: 5, usuarioId: "u" });
    expect(apiFetch).toHaveBeenCalledWith("/api/movimentacoes/transferencia", { method: "POST", body: { produtoId: "p", localizacaoOrigemId: "o", localizacaoDestinoId: "d", quantidade: 5, usuarioId: "u" } });
  });

  it("registrarAjuste chama /api/movimentacoes/ajuste", async () => {
    await registrarAjuste({ produtoId: "p", localizacaoId: "l", quantidadeContada: 7, usuarioId: "u", motivo: "contagem" });
    expect(apiFetch).toHaveBeenCalledWith("/api/movimentacoes/ajuste", { method: "POST", body: { produtoId: "p", localizacaoId: "l", quantidadeContada: 7, usuarioId: "u", motivo: "contagem" } });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(registrarEntrada({ produtoId: "p", localizacaoId: "l", quantidade: 5, usuarioId: "u" })).resolves.toBe("resposta");
  });
});
