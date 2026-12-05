// Vitest: jest-dom eslestiricileri (toBeInTheDocument vb.) ve her testten sonra temizlik.
import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'

afterEach(() => cleanup())
