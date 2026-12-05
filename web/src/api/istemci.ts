// API istemcisi: butun istekler buradan gecer.
//  - Erisim anahtari (JWT, 15 dk) SADECE bellekte (bu modulde). localStorage'a yazilmaz: XSS ile calinamaz.
//  - Yenileme anahtari HttpOnly cerezde; JavaScript goremez. 401 gelirse bir kez sessizce yenilenir, istek tekrarlanir.
//  - Ayni anda birkac istek 401 alirsa tek yenileme yapilir (hepsi onu bekler).
//  - Hata cevabi (ProblemDetails) ApiHatasi'na cevrilir: sayfalar Turkce mesaji ve alan hatalarini gosterir.
import type { OturumDto } from './tipler'

const TABAN = '/api/v1'

export class ApiHatasi extends Error {
  readonly durum: number
  readonly baslik: string
  readonly alanHatalari: Record<string, string[]>
  readonly yenilenmeZamani: string | null

  constructor(durum: number, baslik: string, ayrinti: string | undefined, alanHatalari: Record<string, string[]>,
    yenilenmeZamani: string | null) {
    super(ayrinti ?? baslik)
    this.name = 'ApiHatasi'
    this.durum = durum
    this.baslik = baslik
    this.alanHatalari = alanHatalari
    this.yenilenmeZamani = yenilenmeZamani
  }
}

let erisimAnahtari: string | null = null
let yenilemeSuruyor: Promise<OturumDto | null> | null = null
let oturumDustu: () => void = () => {}

export function erisimAnahtariniAyarla(anahtar: string | null): void {
  erisimAnahtari = anahtar
}

// Yenileme de basarisiz olursa (oturum gercekten bitti) cagrilir: uygulama kullaniciyi giris sayfasina yollar.
export function oturumDusunceCagir(geriCagirma: () => void): void {
  oturumDustu = geriCagirma
}

// Cerezdeki yenileme anahtariyla yeni oturum. Sayfa yenilenince (bellek bosalir) oturumu geri getirmek icin de kullanilir.
export function oturumuYenile(): Promise<OturumDto | null> {
  yenilemeSuruyor ??= (async () => {
    try {
      const cevap = await fetch(`${TABAN}/kimlik/oturum-yenileme`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ yenilemeAnahtari: null }),
      })
      if (!cevap.ok) {
        erisimAnahtari = null
        return null
      }
      const oturum = (await cevap.json()) as OturumDto
      erisimAnahtari = oturum.erisimAnahtari
      return oturum
    } finally {
      yenilemeSuruyor = null
    }
  })()
  return yenilemeSuruyor
}

type Govde = { json: unknown } | { form: FormData } | undefined

async function gonder(yontem: string, yol: string, govde: Govde): Promise<Response> {
  const basliklar: Record<string, string> = {}
  if (erisimAnahtari) basliklar.Authorization = `Bearer ${erisimAnahtari}`
  let icerik: BodyInit | undefined
  if (govde && 'json' in govde) {
    basliklar['Content-Type'] = 'application/json'
    icerik = JSON.stringify(govde.json)
  } else if (govde && 'form' in govde) {
    icerik = govde.form   // Content-Type'i (sinir dahil) tarayici koyar
  }
  return fetch(`${TABAN}${yol}`, { method: yontem, headers: basliklar, body: icerik })
}

async function hataOlustur(cevap: Response): Promise<ApiHatasi> {
  try {
    const p = (await cevap.json()) as { title?: string; detail?: string; errors?: Record<string, string[]>; yenilenmeZamani?: string }
    return new ApiHatasi(cevap.status, p.title ?? 'Hata', p.detail, p.errors ?? {}, p.yenilenmeZamani ?? null)
  } catch {
    // Govde JSON degil (ornegin API kapali, proxy 502/504 dondu).
    return new ApiHatasi(cevap.status, 'Sunucuya ulaşılamadı', 'Sunucuya ulaşılamadı. Biraz sonra tekrar deneyin.', {}, null)
  }
}

async function istek(yontem: string, yol: string, govde?: Govde): Promise<Response> {
  let cevap: Response
  try {
    cevap = await gonder(yontem, yol, govde)
  } catch {
    throw new ApiHatasi(0, 'Bağlantı yok', 'Sunucuya bağlanılamadı. İnternet bağlantınızı kontrol edin.', {}, null)
  }
  // Kimlik uclarinin 401'i "sifre yanlis" demektir; yenileme denenmez.
  if (cevap.status === 401 && erisimAnahtari && !yol.startsWith('/kimlik/')) {
    if (await oturumuYenile()) {
      cevap = await gonder(yontem, yol, govde)
    } else {
      oturumDustu()
    }
  }
  if (!cevap.ok) throw await hataOlustur(cevap)
  return cevap
}

export const api = {
  async getir<T>(yol: string): Promise<T> {
    return (await istek('GET', yol)).json() as Promise<T>
  },
  async gonder<T>(yol: string, json?: unknown): Promise<T> {
    const cevap = await istek('POST', yol, { json: json ?? {} })
    return (cevap.status === 204 ? undefined : await cevap.json()) as T
  },
  async dosyaGonder<T>(yol: string, form: FormData): Promise<T> {
    return (await istek('POST', yol, { form })).json() as Promise<T>
  },
  async indir(yol: string): Promise<Blob> {
    return (await istek('GET', yol)).blob()
  },
}
