// API'nin OpenAPI belgesinden TypeScript tiplerini uretir: src/api/sema.d.ts.
// Kullanim: API gelistirmede calisirken  npm run api-tipleri   (adres degisecekse: API_ADRESI=https://... )
// API'nin gelistirme sertifikasi kendinden imzali; sertifika dogrulamasi SADECE bu betikte ve sadece yerel adres icin kapatilir.
import fs from 'node:fs'
import openapiTS, { astToString } from 'openapi-typescript'

const adres = new URL('/openapi/v1.json', process.env.API_ADRESI ?? 'https://localhost:7180')
if (!['localhost', '127.0.0.1'].includes(adres.hostname)) {
  throw new Error(`Sadece yerel API'den uretilir: ${adres}`)
}
process.env.NODE_TLS_REJECT_UNAUTHORIZED = '0'

const ast = await openapiTS(adres)
const baslik = '// Bu dosya UYGULAMA TARAFINDAN URETILIR (npm run api-tipleri); elle degistirmeyin.\n'
fs.writeFileSync(new URL('../src/api/sema.d.ts', import.meta.url), baslik + astToString(ast))
console.log(`src/api/sema.d.ts uretildi (${adres})`)
