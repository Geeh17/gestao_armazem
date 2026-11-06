import { beforeEach, describe, expect, it, vi } from "vitest";
import { apiFetch } from "./client";
import { alterarSenha, login, logout, refresh } from "./auth";

vi.mock("./client", () => ({ apiFetch: vi.fn() }));

beforeEach(() => {
  vi.mocked(apiFetch).mockReset();
  vi.mocked(apiFetch).mockResolvedValue(undefined);
});

describe("api/auth", () => {
  it("login chama /api/auth/login", async () => {
    await login({ email: "a@b.com", senha: "x" });
    expect(apiFetch).toHaveBeenCalledWith("/api/auth/login", { method: "POST", body: { email: "a@b.com", senha: "x" }, auth: false });
  });

  it("refresh chama /api/auth/refresh", async () => {
    await refresh("rt");
    expect(apiFetch).toHaveBeenCalledWith("/api/auth/refresh", { method: "POST", body: { refreshToken: "rt" }, auth: false });
  });

  it("logout chama /api/auth/logout", async () => {
    await logout("rt");
    expect(apiFetch).toHaveBeenCalledWith("/api/auth/logout", { method: "POST", body: { refreshToken: "rt" }, auth: false });
  });

  it("alterarSenha chama /api/auth/alterar-senha", async () => {
    await alterarSenha({ senhaAtual: "a", novaSenha: "b" });
    expect(apiFetch).toHaveBeenCalledWith("/api/auth/alterar-senha", { method: "POST", body: { senhaAtual: "a", novaSenha: "b" } });
  });

  it("devolve o que o apiFetch devolve", async () => {
    vi.mocked(apiFetch).mockResolvedValueOnce("resposta" as never);
    await expect(login({ email: "a@b.com", senha: "x" })).resolves.toBe("resposta");
  });
});
