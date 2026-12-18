import { describe, expect, it, vi } from 'vitest'
import { saveChoice, savedChoice } from './savedChoice.ts'

const views = ['cards', 'grid'] as const

function blockedStorage() {
  return new DOMException('The storage is blocked.', 'SecurityError')
}

describe('savedChoice', () => {
  it('gives back the saved value when it is still a choice', () => {
    localStorage.setItem('view', 'grid')
    expect(savedChoice('view', views, 'cards', 'view')).toBe('grid')
  })

  it('gives the fallback when nothing is saved, without warning', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined)
    expect(savedChoice('view', views, 'cards', 'view')).toBe('cards')
    expect(warn).not.toHaveBeenCalled()
  })

  it('gives the fallback and warns when the saved value no longer exists', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined)
    localStorage.setItem('view', 'table')
    expect(savedChoice('view', views, 'cards', 'view')).toBe('cards')
    expect(warn).toHaveBeenCalledWith('Ignoring the saved view "table", which no longer exists.')
  })

  it('gives the fallback and warns when storage throws on read, then reads again on the next call', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined)
    localStorage.setItem('view', 'grid')
    const getItem = vi.spyOn(Storage.prototype, 'getItem').mockImplementationOnce(() => {
      throw blockedStorage()
    })

    expect(savedChoice('view', views, 'cards', 'view')).toBe('cards')
    expect(warn).toHaveBeenCalledWith('Could not read the saved view.', expect.any(DOMException))

    expect(savedChoice('view', views, 'cards', 'view')).toBe('grid')
    expect(getItem).toHaveBeenCalledTimes(2)
  })
})

describe('saveChoice', () => {
  it('keeps the value for the next visit', () => {
    saveChoice('view', 'grid', 'view')
    expect(localStorage.getItem('view')).toBe('grid')
  })

  it('warns and carries on when storage throws on save, then saves again on the next call', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined)
    const setItem = vi.spyOn(Storage.prototype, 'setItem').mockImplementationOnce(() => {
      throw new DOMException('The quota is exceeded.', 'QuotaExceededError')
    })

    expect(() => saveChoice('view', 'grid', 'view')).not.toThrow()
    expect(warn).toHaveBeenCalledWith(
      'Could not save the view; it will reset on the next visit.',
      expect.any(DOMException),
    )
    expect(localStorage.getItem('view')).toBeNull()

    saveChoice('view', 'grid', 'view')
    expect(setItem).toHaveBeenCalledTimes(2)
    expect(localStorage.getItem('view')).toBe('grid')
  })
})
