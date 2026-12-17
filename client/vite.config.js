import { readFileSync } from "node:fs";
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

const mockRooms = {
  name: "demo-rooms",
  configureServer(server) {
    const file = new URL(
      "../src/HotelManagementApp.DAL/Data/rooms.json",
      import.meta.url,
    );
    const rooms = readFileSync(file, "utf8");
    server.middlewares.use("/api/rooms", (_req, res) => {
      res.setHeader("Content-Type", "application/json");
      res.end(rooms);
    });
  },
};

export default defineConfig(({ mode }) => ({
  plugins: [react(), tailwindcss(), mode === "mock" && mockRooms],
  server: {
    port: 5173,
    strictPort: true,
    proxy: mode === "mock" ? {} : { "/api": "http://127.0.0.1:5080" },
  },
}));
