import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { consultarEstoquePorProduto } from "./estoque";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/estoque", () => {
  it("consultarEstoquePorProduto chama /api/estoque?produtoId=p1", async () => {
    await consultarEstoquePorProduto("p1");
    expect(apiFetch).toHaveBeenCalledWith("/api/estoque?produtoId=p1");
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(consultarEstoquePorProduto("p1")).resolves.toBe("resposta");
  });
});
