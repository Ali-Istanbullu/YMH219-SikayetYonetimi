import { Button, Stack, Typography } from '@mui/material'
import { Link as RouterLink } from 'react-router'

export function BulunamadiSayfasi() {
  return (
    <Stack spacing={2} sx={{ mt: 6, alignItems: 'center' }}>
      <Typography variant="h5" component="h1">Sayfa bulunamadı</Typography>
      <Button variant="contained" component={RouterLink} to="/">Ana sayfaya dön</Button>
    </Stack>
  )
}
