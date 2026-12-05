// Uctan uca (smoke) testler: gercek tarayicida web + gercek API + Mailpit.
// Once API ve docker compose (PostgreSQL + Mailpit) calisiyor olmali; web'i Playwright kendisi baslatir.
//   docker compose -f docker/compose.yaml up -d
//   dotnet run --project src/SikayetYonetimi.Api --launch-profile https
//   cd web && npm run e2e
import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  fullyParallel: false,
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: 'http://localhost:5173',
    locale: 'tr-TR',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:5173',
    reuseExistingServer: !process.env.CI,
    timeout: 60_000,
  },
})
