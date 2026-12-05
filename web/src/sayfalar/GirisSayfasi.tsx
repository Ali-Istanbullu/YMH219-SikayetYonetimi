import { useState } from 'react'
import { Alert, Button, Link, Stack, TextField } from '@mui/material'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link as RouterLink, Navigate, useLocation, useNavigate } from 'react-router'
import { z } from 'zod'
import { KimlikKarti } from '../bilesenler/KimlikKarti'
import { eposta } from '../ortak/kurallar'
import { formAlani } from '../ortak/formAlani'
import { hataMesaji } from '../ortak/sunucuHatalari'
import { useOturum } from '../oturum/useOturum'

// Giriste sifre kurali uygulanmaz: eski kurallarla acilmis hesap da girebilsin; sadece bos olmasin.
const sema = z.object({ eposta, sifre: z.string().min(1, 'Şifre boş olamaz.') })
type Form = z.infer<typeof sema>

export function GirisSayfasi() {
  const { kullanici, girisYap } = useOturum()
  const git = useNavigate()
  const konum = useLocation()
  const donus = (konum.state as { donus?: string } | null)?.donus ?? '/sikayetler'
  const [hata, setHata] = useState<string | null>(null)
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<Form>({ resolver: zodResolver(sema) })

  if (kullanici) return <Navigate to={donus} replace />

  async function gonder(veri: Form) {
    setHata(null)
    try {
      await girisYap({ eposta: veri.eposta, sifre: veri.sifre })
      git(donus, { replace: true })
    } catch (e) {
      setHata(hataMesaji(e))
    }
  }

  return (
    <KimlikKarti baslik="Giriş yap">
      <Stack component="form" spacing={2} onSubmit={handleSubmit(gonder)} noValidate>
        {hata && <Alert severity="error">{hata}</Alert>}
        <TextField label="E-posta" type="email" autoComplete="email" autoFocus {...formAlani(register('eposta'), errors.eposta)} />
        <TextField label="Şifre" type="password" autoComplete="current-password" {...formAlani(register('sifre'), errors.sifre)} />
        <Button type="submit" variant="contained" disabled={isSubmitting}>Giriş yap</Button>
        <Stack direction="row" sx={{ justifyContent: 'space-between' }}>
          <Link component={RouterLink} to="/kayit">Hesap oluştur</Link>
          <Link component={RouterLink} to="/sifremi-unuttum">Şifremi unuttum</Link>
        </Stack>
      </Stack>
    </KimlikKarti>
  )
}
