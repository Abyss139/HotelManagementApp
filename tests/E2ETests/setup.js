import { request, expect } from "@playwright/test";
import { randomUUID } from "node:crypto";

export default async function setup(config) {
  if (!process.env.E2E_BOOTSTRAP) return;
  const api = await request.newContext({
    baseURL: config.projects[0].use.baseURL,
    extraHTTPHeaders: { "X-Hotel-Request": "1" },
  });
  const post = async (path, data) => {
    const result = await api.post("/api/" + path, { data });
    expect(result.ok(), path + " " + result.status()).toBeTruthy();
    return result;
  };
  const password = randomUUID();
  const temporary = randomUUID();
  const login = (username, password) => post("session", { username, password });
  const change = current => post("session/password", { current, password });
  await login("admin", process.env.E2E_BOOTSTRAP);
  expect((await api.get("/api/rooms")).status()).toBe(403);
  await change(process.env.E2E_BOOTSTRAP);
  await login("admin", password);
  await post("access/accounts", { username:"reception", name:"Lễ tân", password:temporary, roles:[3] });
  await login("reception", temporary);
  await change(temporary);
  await api.dispose();
  process.env.E2E_PASSWORD = password;
}
