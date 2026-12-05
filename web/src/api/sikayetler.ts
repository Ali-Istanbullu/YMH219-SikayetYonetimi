// Vatandasin sikayet uclari.
import { api } from './istemci'
import type {
  AnalizSonucuDto, EkDto, KotaDurumuDto, MesajDto, OlusturulanKayitDto, SikayetDetayDto, SikayetDurumu,
  SikayetOlusturIstegi, SikayetSayfasi,
} from './tipler'

export const SAYFA_BOYUTU = 10

export const sikayetApi = {
  listele(sayfa: number, durum: SikayetDurumu | null): Promise<SikayetSayfasi> {
    const sorgu = new URLSearchParams({ sayfa: String(sayfa), sayfaBoyutu: String(SAYFA_BOYUTU) })
    if (durum) sorgu.set('durum', durum)
    return api.getir(`/sikayetler?${sorgu}`)
  },
  detay: (id: string) => api.getir<SikayetDetayDto>(`/sikayetler/${id}`),
  kota: () => api.getir<KotaDurumuDto>('/sikayet-analizleri/kota'),
  analizEt: (metin: string) => api.gonder<AnalizSonucuDto>('/sikayet-analizleri', { metin }),
  olustur: (istek: SikayetOlusturIstegi) => api.gonder<OlusturulanKayitDto>('/sikayetler', istek),
  otoCozumCevapla: (id: string, cozdu: boolean) => api.gonder<void>(`/sikayetler/${id}/oto-cozum-cevabi`, { cozdu }),
  mesajYaz: (id: string, metin: string) => api.gonder<MesajDto>(`/sikayetler/${id}/mesajlar`, { metin }),
  ekYukle(id: string, dosya: File): Promise<EkDto> {
    const form = new FormData()
    form.append('dosya', dosya)
    return api.dosyaGonder(`/sikayetler/${id}/ekler`, form)
  },
  ekIndir: (id: string, ekId: string) => api.indir(`/sikayetler/${id}/ekler/${ekId}`),
}
