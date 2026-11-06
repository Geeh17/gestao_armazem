import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { listarEstoqueBaixo, listarMovimentacoesRelatorio } from "./relatorios";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue([]);
});

describe("api/relatorios", () => {
  it("listarEstoqueBaixo chama /api/relatorios/estoque-baixo", async () => {
    await listarEstoqueBaixo();
    expect(apiFetch).toHaveBeenCalledWith("/api/relatorios/estoque-baixo");
  });

  it("listarMovimentacoesRelatorio usa página 1 e 50 itens por padrão", async () => {
    await listarMovimentacoesRelatorio({});
    expect(apiFetch).toHaveBeenCalledWith("/api/relatorios/movimentacoes?pagina=1&tamanhoPagina=50");
  });

  it("listarMovimentacoesRelatorio envia todos os filtros informados", async () => {
    await listarMovimentacoesRelatorio({
      produtoId: "p1",
      tipo: "Entrada",
      dataInicio: "2026-01-01",
      dataFim: "2026-01-31",
      pagina: 2,
      tamanhoPagina: 21,
    });

    const url = vi.mocked(apiFetch).mock.calls[0][0] as string;
    const params = new URLSearchParams(url.split("?")[1]);
    expect(url.startsWith("/api/relatorios/movimentacoes?")).toBe(true);
    expect(Object.fromEntries(params)).toEqual({
      produtoId: "p1",
      tipo: "Entrada",
      dataInicio: "2026-01-01",
      dataFim: "2026-01-31",
      pagina: "2",
      tamanhoPagina: "21",
    });
  });

  it("listarMovimentacoesRelatorio omite filtros vazios", async () => {
    await listarMovimentacoesRelatorio({ produtoId: "", dataInicio: undefined });
    const url = vi.mocked(apiFetch).mock.calls[0][0] as string;
    expect(url).not.toContain("produtoId");
    expect(url).not.toContain("dataInicio");
  });
});
