import { useState } from 'react'
import { Alert, Button, Link, Stack, TextField } from '@mui/material'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link as RouterLink } from 'react-router'
import { z } from 'zod'
import { kimlikApi } from '../api/kimlik'
import { KimlikKarti } from '../bilesenler/KimlikKarti'
import { eposta } from '../ortak/kurallar'
import { formAlani } from '../ortak/formAlani'
import { hataMesaji } from '../ortak/sunucuHatalari'

const sema = z.object({ eposta })
type Form = z.infer<typeof sema>

export function SifremiUnuttumSayfasi() {
  const [gonderildi, setGonderildi] = useState(false)
  const [hata, setHata] = useState<string | null>(null)
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<Form>({ resolver: zodResolver(sema) })

  async function gonder(veri: Form) {
    setHata(null)
    try {
      await kimlikApi.sifreSifirlamaIste(veri.eposta)
      setGonderildi(true)
    } catch (e) {
      setHata(hataMesaji(e))
    }
  }

  return (
    <KimlikKarti baslik="Şifremi unuttum">
      {gonderildi ? (
        // Hesap olsun olmasin ayni mesaj (kayitli e-postalar yoklanamaz).
        <Alert severity="success">Bu adresle bir hesap varsa şifre belirleme bağlantısı gönderdik. Gelen kutunuzu kontrol edin.</Alert>
      ) : (
        <Stack component="form" spacing={2} onSubmit={handleSubmit(gonder)} noValidate>
          {hata && <Alert severity="error">{hata}</Alert>}
          <TextField label="E-posta" type="email" autoComplete="email" autoFocus {...formAlani(register('eposta'), errors.eposta)} />
          <Button type="submit" variant="contained" disabled={isSubmitting}>Bağlantı gönder</Button>
        </Stack>
      )}
      <Link component={RouterLink} to="/giris">Giriş sayfasına dön</Link>
    </KimlikKarti>
  )
}
