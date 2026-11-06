import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { cancelarPedidoExpedicao, criarPedidoExpedicao, expedirPedido, listarPedidosExpedicao, obterPedidoExpedicao } from "./pedidosExpedicao";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/pedidosExpedicao", () => {
  it("listarPedidosExpedicao usa a paginação padrão", async () => {
    await listarPedidosExpedicao();
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-expedicao?pagina=1&tamanhoPagina=20");
  });

  it("listarPedidosExpedicao repassa a paginação informada", async () => {
    await listarPedidosExpedicao(2, 10);
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-expedicao?pagina=2&tamanhoPagina=10");
  });

  it("obterPedidoExpedicao chama /api/pedidos-expedicao/e1", async () => {
    await obterPedidoExpedicao("e1");
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-expedicao/e1");
  });

  it("criarPedidoExpedicao chama /api/pedidos-expedicao", async () => {
    await criarPedidoExpedicao({ clienteId: "c1", dataPrevista: "2026-01-01", itens: [{ produtoId: "p1", quantidadeSolicitada: 2 }] });
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-expedicao", { method: "POST", body: { clienteId: "c1", dataPrevista: "2026-01-01", itens: [{ produtoId: "p1", quantidadeSolicitada: 2 }] } });
  });

  it("expedirPedido chama /api/pedidos-expedicao/e1/expedir", async () => {
    await expedirPedido("e1", { itens: [{ itemId: "i1", localizacaoId: "l1" }], usuarioId: "u1" });
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-expedicao/e1/expedir", { method: "POST", body: { itens: [{ itemId: "i1", localizacaoId: "l1" }], usuarioId: "u1" } });
  });

  it("cancelarPedidoExpedicao chama /api/pedidos-expedicao/e1/cancelar", async () => {
    await cancelarPedidoExpedicao("e1");
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-expedicao/e1/cancelar", { method: "POST" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarPedidosExpedicao()).resolves.toBe("resposta");
  });
});
