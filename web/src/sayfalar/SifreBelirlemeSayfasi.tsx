import { useState } from 'react'
import { Alert, Button, Link, Stack, TextField, Typography } from '@mui/material'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link as RouterLink, useSearchParams } from 'react-router'
import { kimlikApi } from '../api/kimlik'
import { KimlikKarti } from '../bilesenler/KimlikKarti'
import { sifreTekrarli } from '../ortak/kurallar'
import { formAlani } from '../ortak/formAlani'
import { sunucuHatalariniYaz } from '../ortak/sunucuHatalari'
import type { z } from 'zod'

type Form = z.infer<typeof sifreTekrarli>

// Maildeki baglanti: /sifre-belirle?kullanici=...&kod=...  Hem "sifremi unuttum" hem yeni calisanin ilk sifresi.
export function SifreBelirlemeSayfasi() {
  const [parametreler] = useSearchParams()
  const kullaniciId = parametreler.get('kullanici')
  const kod = parametreler.get('kod')
  const [tamam, setTamam] = useState(false)
  const [hata, setHata] = useState<string | null>(null)
  const { register, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm<Form>({ resolver: zodResolver(sifreTekrarli) })

  if (!kullaniciId || !kod) {
    return <KimlikKarti baslik="Şifre belirle"><Alert severity="error">Bağlantı eksik ya da bozuk.</Alert></KimlikKarti>
  }

  async function gonder(veri: Form) {
    setHata(null)
    try {
      await kimlikApi.sifreBelirle({ kullaniciId: kullaniciId!, kod: kod!, yeniSifre: veri.sifre })
      setTamam(true)
    } catch (e) {
      setHata(sunucuHatalariniYaz(e, ['sifre'], setError, { YeniSifre: 'sifre' }))
    }
  }

  if (tamam) {
    return (
      <KimlikKarti baslik="Şifreniz belirlendi">
        <Typography>Yeni şifrenizle giriş yapabilirsiniz. Çalışansanız masaüstü uygulamasından giriş yapın.</Typography>
        <Button variant="contained" component={RouterLink} to="/giris">Giriş yap</Button>
      </KimlikKarti>
    )
  }

  return (
    <KimlikKarti baslik="Şifre belirle">
      <Stack component="form" spacing={2} onSubmit={handleSubmit(gonder)} noValidate>
        {hata && <Alert severity="error">{hata}</Alert>}
        <TextField label="Yeni şifre" type="password" autoComplete="new-password" autoFocus {...formAlani(register('sifre'), errors.sifre)}
          helperText={errors.sifre?.message ?? 'En az 8 karakter; büyük harf, küçük harf, rakam ve özel karakter.'} />
        <TextField label="Yeni şifre (tekrar)" type="password" autoComplete="new-password" {...formAlani(register('sifreTekrar'), errors.sifreTekrar)} />
        <Button type="submit" variant="contained" disabled={isSubmitting}>Şifreyi kaydet</Button>
        <Link component={RouterLink} to="/sifremi-unuttum">Yeni bağlantı iste</Link>
      </Stack>
    </KimlikKarti>
  )
}
