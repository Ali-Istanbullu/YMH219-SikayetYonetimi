// Giris yapmis kullanici (uygulama genelinde). Sayfa yenilenince bellek bosalir; acilista cerezdeki yenileme anahtariyla
// oturum sessizce geri getirilir (kullanici tekrar giris yapmaz, 14 gun).
import { createContext, useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { oturumDusunceCagir, oturumuYenile } from '../api/istemci'
import { kimlikApi } from '../api/kimlik'
import type { GirisIstegi, KullaniciDto } from '../api/tipler'

export interface OturumDegeri {
  kullanici: KullaniciDto | null
  yukleniyor: boolean
  girisYap: (istek: GirisIstegi) => Promise<KullaniciDto>
  cikisYap: () => Promise<void>
}

// eslint-disable-next-line react-refresh/only-export-components
export const OturumBaglami = createContext<OturumDegeri | null>(null)

export function OturumSaglayici({ children }: { children: ReactNode }) {
  const [kullanici, setKullanici] = useState<KullaniciDto | null>(null)
  const [yukleniyor, setYukleniyor] = useState(true)
  const sorgular = useQueryClient()

  // Oturum bitince (cikis ya da yenileme basarisiz) baska kullanicinin verisi ekranda/onbellekte kalmasin.
  const oturumuKapat = useCallback(() => {
    setKullanici(null)
    sorgular.clear()
  }, [sorgular])

  useEffect(() => {
    oturumDusunceCagir(oturumuKapat)
    let iptal = false
    oturumuYenile()
      .then((oturum) => {
        if (!iptal) setKullanici(oturum?.kullanici ?? null)
      })
      .catch(() => {
        // Ag hatasi: giris yapilmamis say; kullanici giris sayfasinda tekrar dener.
      })
      .finally(() => {
        if (!iptal) setYukleniyor(false)
      })
    return () => {
      iptal = true
    }
  }, [oturumuKapat])

  const girisYap = useCallback(async (istek: GirisIstegi) => {
    const oturum = await kimlikApi.girisYap(istek)
    setKullanici(oturum.kullanici)
    return oturum.kullanici
  }, [])

  const cikisYap = useCallback(async () => {
    try {
      await kimlikApi.cikisYap()
    } finally {
      oturumuKapat()
    }
  }, [oturumuKapat])

  const deger = useMemo(() => ({ kullanici, yukleniyor, girisYap, cikisYap }), [kullanici, yukleniyor, girisYap, cikisYap])
  return <OturumBaglami.Provider value={deger}>{children}</OturumBaglami.Provider>
}
