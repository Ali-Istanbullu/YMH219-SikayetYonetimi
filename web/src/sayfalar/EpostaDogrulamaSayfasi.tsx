import { useEffect, useRef, useState } from 'react'
import { Alert, Button, CircularProgress, Link, Stack, TextField } from '@mui/material'
import { Link as RouterLink, useSearchParams } from 'react-router'
import { kimlikApi } from '../api/kimlik'
import { KimlikKarti } from '../bilesenler/KimlikKarti'
import { hataMesaji } from '../ortak/sunucuHatalari'

type Durum = { tur: 'bekliyor' } | { tur: 'tamam' } | { tur: 'hata'; mesaj: string }

// Maildeki baglanti: /eposta-dogrula?kullanici=...&kod=...  Sayfa acilinca kendiliginden dogrular.
export function EpostaDogrulamaSayfasi() {
  const [parametreler] = useSearchParams()
  const kullaniciId = parametreler.get('kullanici')
  const kod = parametreler.get('kod')
  const [durum, setDurum] = useState<Durum>(kullaniciId && kod ? { tur: 'bekliyor' } : { tur: 'hata', mesaj: 'Bağlantı eksik ya da bozuk.' })
  const gonderildi = useRef(false)   // React gelistirme modunda efekt iki kez calisir; istek bir kez gitsin

  useEffect(() => {
    if (!kullaniciId || !kod || gonderildi.current) return
    gonderildi.current = true
    kimlikApi.epostaDogrula({ kullaniciId, kod })
      .then(() => setDurum({ tur: 'tamam' }))
      .catch((e: unknown) => setDurum({ tur: 'hata', mesaj: hataMesaji(e) }))
  }, [kullaniciId, kod])

  return (
    <KimlikKarti baslik="E-posta doğrulama">
      {durum.tur === 'bekliyor' && <CircularProgress aria-label="Doğrulanıyor" />}
      {durum.tur === 'tamam' && (
        <>
          <Alert severity="success">E-posta adresiniz doğrulandı.</Alert>
          <Button variant="contained" component={RouterLink} to="/giris">Giriş yap</Button>
        </>
      )}
      {durum.tur === 'hata' && (
        <>
          <Alert severity="error">{durum.mesaj}</Alert>
          <YeniBaglantiIste />
        </>
      )}
    </KimlikKarti>
  )
}

function YeniBaglantiIste() {
  const [eposta, setEposta] = useState('')
  const [gonderildi, setGonderildi] = useState(false)
  if (gonderildi) return <Alert severity="info">Hesabınız doğrulanmamışsa yeni bir bağlantı gönderdik.</Alert>
  return (
    <Stack component="form" spacing={1} onSubmit={async (e) => {
      e.preventDefault()
      await kimlikApi.dogrulamaMailiniTekrarGonder(eposta).catch(() => {})
      setGonderildi(true)
    }}>
      <TextField label="E-posta" type="email" value={eposta} onChange={(e) => setEposta(e.target.value)} required size="small" />
      <Button type="submit" variant="outlined">Yeni bağlantı gönder</Button>
      <Link component={RouterLink} to="/giris">Giriş sayfasına dön</Link>
    </Stack>
  )
}
