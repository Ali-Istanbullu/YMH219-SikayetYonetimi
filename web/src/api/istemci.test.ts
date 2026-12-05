import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { api, ApiHatasi, erisimAnahtariniAyarla, oturumDusunceCagir } from './istemci'

// fetch sahtesi: cagrilari kaydeder, sirayla verilen cevaplari doner.
function sahteFetch(cevaplar: Array<() => Response>) {
  const cagrilar: { adres: string; yetki: string | null }[] = []
  const fetchSahte = vi.fn(async (adres: string, secenek?: RequestInit) => {
    cagrilar.push({ adres, yetki: new Headers(secenek?.headers).get('Authorization') })
    const sonraki = cevaplar.shift()
    if (!sonraki) throw new Error('Beklenmeyen istek: ' + adres)
    return sonraki()
  })
  vi.stubGlobal('fetch', fetchSahte)
  return cagrilar
}

const json = (govde: unknown, durum = 200) => () =>
  new Response(JSON.stringify(govde), { status: durum, headers: { 'Content-Type': 'application/json' } })
const oturum = (anahtar: string) => json({ erisimAnahtari: anahtar, kullanici: { id: '1', rol: 'Vatandas' } })

describe('API istemcisi', () => {
  beforeEach(() => erisimAnahtariniAyarla('eski'))
  afterEach(() => {
    vi.unstubAllGlobals()
    erisimAnahtariniAyarla(null)
  })

  it('erisim anahtarini Bearer basligiyla gonderir', async () => {
    const cagrilar = sahteFetch([json({ a: 1 })])
    await api.getir('/sikayetler')
    expect(cagrilar[0]).toEqual({ adres: '/api/v1/sikayetler', yetki: 'Bearer eski' })
  })

  it('401 gelince oturumu yeniler ve istegi yeni anahtarla tekrarlar', async () => {
    const cagrilar = sahteFetch([json({}, 401), oturum('yeni'), json({ tamam: true })])
    await expect(api.getir('/sikayetler')).resolves.toEqual({ tamam: true })
    expect(cagrilar.map((c) => c.adres)).toEqual(['/api/v1/sikayetler', '/api/v1/kimlik/oturum-yenileme', '/api/v1/sikayetler'])
    expect(cagrilar[2].yetki).toBe('Bearer yeni')
  })

  it('ayni anda gelen iki 401 icin tek yenileme yapilir', async () => {
    const cagrilar = sahteFetch([json({}, 401), json({}, 401), oturum('yeni'), json(1), json(2)])
    await Promise.all([api.getir('/a'), api.getir('/b')])
    expect(cagrilar.filter((c) => c.adres.endsWith('oturum-yenileme'))).toHaveLength(1)
  })

  it('yenileme de basarisizsa oturum dusme geri cagirmasi calisir ve 401 hatasi doner', async () => {
    const dustu = vi.fn()
    oturumDusunceCagir(dustu)
    sahteFetch([json({ title: 'Giriş yapmanız gerekiyor' }, 401), json({}, 401)])
    await expect(api.getir('/sikayetler')).rejects.toMatchObject({ durum: 401 })
    expect(dustu).toHaveBeenCalledOnce()
  })

  it('kimlik uclarinin 401i (yanlis sifre) yenileme tetiklemez', async () => {
    const cagrilar = sahteFetch([json({ title: 'Giriş yapılamadı', detail: 'E-posta ya da şifre hatalı.' }, 401)])
    await expect(api.gonder('/kimlik/giris', {})).rejects.toThrow('E-posta ya da şifre hatalı.')
    expect(cagrilar).toHaveLength(1)
  })

  it('ProblemDetails alan hatalarini ve kota yenilenme zamanini tasir', async () => {
    sahteFetch([json({ title: 'Geçersiz istek', errors: { Sifre: ['Kısa.'] } }, 400)])
    const hata = await api.gonder('/kimlik/kayit', {}).catch((e: unknown) => e) as ApiHatasi
    expect(hata.alanHatalari).toEqual({ Sifre: ['Kısa.'] })

    sahteFetch([json({ title: 'Hak doldu', detail: 'Hakkınız doldu.', yenilenmeZamani: '2026-12-06T10:00:00Z' }, 429)])
    const kota = await api.gonder('/sikayet-analizleri', {}).catch((e: unknown) => e) as ApiHatasi
    expect(kota.durum).toBe(429)
    expect(kota.yenilenmeZamani).toBe('2026-12-06T10:00:00Z')
  })

  it('ag hatasini anlasilir mesaja cevirir', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => { throw new TypeError('Failed to fetch') }))
    await expect(api.getir('/sikayetler')).rejects.toMatchObject({ durum: 0, message: expect.stringMatching(/bağlanılamadı/) })
  })

  it('JSON olmayan hata govdesinde (API kapali) genel mesaj verir', async () => {
    sahteFetch([() => new Response('Bad Gateway', { status: 502 })])
    await expect(api.getir('/sikayetler')).rejects.toThrow(/Sunucuya ulaşılamadı/)
  })
})
