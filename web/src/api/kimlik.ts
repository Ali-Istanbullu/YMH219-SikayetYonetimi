// Hesap ve oturum uclari.
import { api, erisimAnahtariniAyarla } from './istemci'
import type { EpostaDogrulaIstegi, GirisIstegi, KayitIstegi, OturumDto, SifreBelirleIstegi } from './tipler'

export const kimlikApi = {
  kayitOl: (istek: KayitIstegi) => api.gonder<void>('/kimlik/kayit', istek),
  epostaDogrula: (istek: EpostaDogrulaIstegi) => api.gonder<void>('/kimlik/eposta-dogrulama', istek),
  dogrulamaMailiniTekrarGonder: (eposta: string) => api.gonder<void>('/kimlik/dogrulama-maili', { eposta }),
  sifreSifirlamaIste: (eposta: string) => api.gonder<void>('/kimlik/sifre-sifirlama', { eposta }),
  sifreBelirle: (istek: SifreBelirleIstegi) => api.gonder<void>('/kimlik/sifre', istek),

  // cerez=true: yenileme anahtari HttpOnly cereze yazilir, govdede donmez.
  async girisYap(istek: GirisIstegi): Promise<OturumDto> {
    const oturum = await api.gonder<OturumDto>('/kimlik/giris?cerez=true', istek)
    erisimAnahtariniAyarla(oturum.erisimAnahtari)
    return oturum
  },

  async cikisYap(): Promise<void> {
    try {
      await api.gonder<void>('/kimlik/cikis', { yenilemeAnahtari: null })
    } finally {
      erisimAnahtariniAyarla(null)   // sunucuya ulasilamasa da bu sekmede oturum biter
    }
  },
}
