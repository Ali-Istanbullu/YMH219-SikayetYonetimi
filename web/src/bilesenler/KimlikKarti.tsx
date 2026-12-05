import { Card, CardContent, Stack, Typography } from '@mui/material'
import type { ReactNode } from 'react'

// Giris, kayit, sifre sayfalarinin ortak dar karti.
export function KimlikKarti({ baslik, children }: { baslik: string; children: ReactNode }) {
  return (
    <Card sx={{ maxWidth: 440, mx: 'auto' }} variant="outlined">
      <CardContent>
        <Stack spacing={2}>
          <Typography variant="h5" component="h1">{baslik}</Typography>
          {children}
        </Stack>
      </CardContent>
    </Card>
  )
}
