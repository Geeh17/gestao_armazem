import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { cancelarPedidoRecebimento, confirmarRecebimentoItem, criarPedidoRecebimento, listarPedidosRecebimento, obterPedidoRecebimento } from "./pedidosRecebimento";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/pedidosRecebimento", () => {
  it("listarPedidosRecebimento usa a paginação padrão", async () => {
    await listarPedidosRecebimento();
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-recebimento?pagina=1&tamanhoPagina=20");
  });

  it("listarPedidosRecebimento repassa a paginação informada", async () => {
    await listarPedidosRecebimento(2, 10);
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-recebimento?pagina=2&tamanhoPagina=10");
  });

  it("obterPedidoRecebimento chama /api/pedidos-recebimento/r1", async () => {
    await obterPedidoRecebimento("r1");
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-recebimento/r1");
  });

  it("criarPedidoRecebimento chama /api/pedidos-recebimento", async () => {
    await criarPedidoRecebimento({ fornecedorId: "f1", dataPrevista: "2026-01-01", itens: [{ produtoId: "p1", quantidadeEsperada: 3 }] });
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-recebimento", { method: "POST", body: { fornecedorId: "f1", dataPrevista: "2026-01-01", itens: [{ produtoId: "p1", quantidadeEsperada: 3 }] } });
  });

  it("confirmarRecebimentoItem chama /api/pedidos-recebimento/r1/itens/i1/confirmar-recebimento", async () => {
    await confirmarRecebimentoItem("r1", "i1", { quantidadeRecebida: 3, localizacaoId: "l1", usuarioId: "u1" });
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-recebimento/r1/itens/i1/confirmar-recebimento", { method: "POST", body: { quantidadeRecebida: 3, localizacaoId: "l1", usuarioId: "u1" } });
  });

  it("cancelarPedidoRecebimento chama /api/pedidos-recebimento/r1/cancelar", async () => {
    await cancelarPedidoRecebimento("r1");
    expect(apiFetch).toHaveBeenCalledWith("/api/pedidos-recebimento/r1/cancelar", { method: "POST" });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarPedidosRecebimento()).resolves.toBe("resposta");
  });
});
