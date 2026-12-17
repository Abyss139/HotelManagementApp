import { defineConfig } from '@playwright/test';

export default defineConfig({
  globalSetup: './setup.js',
  use: {
    baseURL: process.env.E2E_BASE_URL || 'http://localhost:5173',
    channel: process.env.PLAYWRIGHT_CHANNEL || undefined,
    trace: process.env.E2E_BOOTSTRAP ? 'off' : 'retain-on-failure',
  },
});
