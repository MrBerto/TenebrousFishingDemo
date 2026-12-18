import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'
import { installFakeDialog } from './fakeDialog.ts'
import { installFakeScreen, resetScreenWidth } from './fakeScreen.ts'

installFakeDialog()
installFakeScreen()

afterEach(() => {
  cleanup()
  localStorage.clear()
  sessionStorage.clear()
  window.history.replaceState(null, '', '/')
  resetScreenWidth()
})
