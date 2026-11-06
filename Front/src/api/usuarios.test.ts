import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { atualizarUsuario, criarUsuario, excluirUsuario, listarUsuarios, resetarSenhaUsuario } from "./usuarios";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/usuarios", () => {
  it("listarUsuarios chama /api/usuarios", async () => {
    await listarUsuarios();
    expect(apiFetch).toHaveBeenCalledWith("/api/usuarios");
  });

  it("criarUsuario chama /api/usuarios", async () => {
    await criarUsuario({ nome: "Ana", email: "ana@x.com", senha: "Senha@123", perfilId: "pf1" });
    expect(apiFetch).toHaveBeenCalledWith("/api/usuarios", { method: "POST", body: { nome: "Ana", email: "ana@x.com", senha: "Senha@123", perfilId: "pf1" } });
  });

  it("atualizarUsuario chama /api/usuarios/u1", async () => {
    await atualizarUsuario("u1", { nome: "Ana", email: "ana@x.com", perfilId: "pf1" });
    expect(apiFetch).toHaveBeenCalledWith("/api/usuarios/u1", { method: "PUT", body: { nome: "Ana", email: "ana@x.com", perfilId: "pf1" } });
  });

  it("excluirUsuario chama /api/usuarios/u1", async () => {
    await excluirUsuario("u1");
    expect(apiFetch).toHaveBeenCalledWith("/api/usuarios/u1", { method: "DELETE" });
  });

  it("resetarSenhaUsuario chama /api/usuarios/u1/resetar-senha", async () => {
    await resetarSenhaUsuario("u1", "Nova@123");
    expect(apiFetch).toHaveBeenCalledWith("/api/usuarios/u1/resetar-senha", { method: "POST", body: { novaSenha: "Nova@123" } });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(listarUsuarios()).resolves.toBe("resposta");
  });
});
