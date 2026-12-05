// API'nin veri sekilleri. Elle YAZILMAZ: sema.d.ts API'nin OpenAPI belgesinden uretilir (npm run api-tipleri).
// API'de bir alan degisirse web derlemesi hata verir; sessizce bozulmaz.
import type { components } from './sema'

type Sema = components['schemas']

export type OturumDto = Sema['OturumDto']
export type KullaniciDto = Sema['KullaniciDto']
export type SikayetOzetiDto = Sema['SikayetOzetiDto']
export type SikayetDetayDto = Sema['SikayetDetayDto']
export type MesajDto = Sema['MesajDto']
export type EkDto = Sema['EkDto']
export type HareketDto = Sema['HareketDto']
export type AnalizSonucuDto = Sema['AnalizSonucuDto']
export type KotaDurumuDto = Sema['KotaDurumuDto']
export type OlusturulanKayitDto = Sema['OlusturulanKayitDto']
export type SikayetSayfasi = Sema['SayfaDtoOfSikayetOzetiDto']

export type KayitIstegi = Sema['KayitIstegi']
export type GirisIstegi = Sema['GirisIstegi']
export type SifreBelirleIstegi = Sema['SifreBelirleIstegi']
export type EpostaDogrulaIstegi = Sema['EpostaDogrulaIstegi']
export type SikayetOlusturIstegi = Sema['SikayetOlusturIstegi']

// Sunucudaki enum degerleri (metin olarak gelir).
export type SikayetDurumu = 'OtoCozumBekliyor' | 'Yonlendirilmemis' | 'Departmanda' | 'Cozuldu'
