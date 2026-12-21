import { spawn, execFileSync } from "node:child_process";
import { randomUUID } from "node:crypto";
import { once } from "node:events";
import { preview } from "../../client/node_modules/vite/dist/node/index.js";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";
process.chdir(fileURLToPath(new URL("../../", import.meta.url)));
const sqlServer = "(localdb)\\MSSQLLocalDB";
const sql = (...args) =>
  execFileSync("sqlcmd", ["-S", sqlServer, "-E", "-b", ...args], {
    windowsHide: true,
    encoding: "utf8",
  });
async function run(mode, channel = "chrome", options = []) {
  const base = "HotelManagementApp_E2E_" + randomUUID().replaceAll("-", "");
  const demo = mode === "demo",
    db = base + (demo ? "_Demo" : "");
  if (
    sql(
      "-Q",
      "SET NOCOUNT ON; SELECT DB_ID(N'" + db + "')",
      "-h",
      "-1",
    ).trim() !== "NULL"
  )
    throw Error("not a fresh db");
  const password = randomUUID(),
    temporary = randomUUID();
  const api = spawn(
    "dotnet",
    [
      "bin/Release/net10.0/HotelManagementApp.Api.dll",
      "--urls",
      "http://127.0.0.1:0",
    ],
    {
      cwd: resolve("src/HotelManagementApp.Api"),
      windowsHide: true,
      env: {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: "Development",
        ConnectionStrings__DefaultConnection:
          "Server=" +
          sqlServer +
          ";Database=" +
          base +
          ";Integrated Security=true;TrustServerCertificate=True",
        Database__SeedDemoData: String(demo),
        Database__Initialize: "true",
        Bootstrap__Password: password,
        Bootstrap__DemoPassword: temporary,
        Logging__LogLevel__Default: "Warning",
        "Logging__LogLevel__Microsoft.Hosting.Lifetime": "Information",
      },
    },
  );
  let ui,
    out = "";
  api.stdout.on("data", (b) => {
    out = (out + b).slice(-3000);
  });
  api.stderr.on("data", (b) => {
    out = (out + b).slice(-3000);
  });
  try {
    for (
      let i = 0;
      i < 450 &&
      api.exitCode == null &&
      !out.match(/Now listening on: http:\/\/127\.0\.0\.1:\d+/);
      i++
    )
      await new Promise((r) => setTimeout(r, 150));
    const url = out.match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/)?.[1];
    if (!url) throw Error(out.slice(-1200));
    const health = await (await fetch(url + "/api/health")).json();
    if (
      health.mode !== (demo ? "demo" : "production") ||
      health.database !== "connected"
    )
      throw Error("unexpected mode");
    if (mode === "perf")
      sql("-d", db, "-i", "scripts/Seed-Demo.sql", "-f", "65001");
    ui = await preview({
      root: resolve("client"),
      configFile: false,
      envDir: false,
      build: { outDir: "dist/audit" },
      preview: { host: "127.0.0.1", port: 0, proxy: { "/api": url } },
    });
    const origin = "http://127.0.0.1:" + ui.httpServer.address().port;
    console.log(mode, channel, origin);
    const child = spawn(
      process.execPath,
      [
        "node_modules/@playwright/test/cli.js",
        "test",
        "--workers=1",
        "--output=test-results/" + mode + "-" + channel,
        ...options,
      ],
      {
        cwd: resolve("tests/E2ETests"),
        windowsHide: true,
        stdio: "inherit",
        env: {
          ...process.env,
          HOTEL_AUDIT_LOCAL: origin,
          E2E_BASE_URL: origin,
          E2E_BOOTSTRAP: demo ? "" : password,
          HOTEL_DEMO_SMOKE: demo ? "1" : "0",
          HOTEL_DEMO_PASSWORD: temporary,
          HOTEL_ACCEPTANCE: mode === "perf" ? "1" : "0",
          PLAYWRIGHT_CHANNEL: channel,
        },
      },
    );
    const [code] = await once(child, "exit");
    if (code) process.exitCode = 1;
  } finally {
    await ui?.close();
    if (api.exitCode === null) {
      api.kill();
      await once(api, "exit");
    }
    if (/^HotelManagementApp_E2E_[a-f0-9]{32}(_Demo)?$/.test(db))
      sql(
        "-d",
        "master",
        "-Q",
        "IF DB_ID(N'" + db + "') IS NOT NULL DROP DATABASE [" + db + "]",
      );
    console.log("closed", mode, channel);
  }
}

const [mode = "audit", channel = "chrome", ...options] = process.argv.slice(2);
if (
  !["main", "demo", "perf", "audit"].includes(mode) ||
  !["chrome", "msedge"].includes(channel)
)
  throw Error("Use main|demo|perf|audit and chrome|msedge");
await run(
  mode,
  channel,
  mode === "audit" ? ["--config=audit.config.js", ...options] : [],
);
