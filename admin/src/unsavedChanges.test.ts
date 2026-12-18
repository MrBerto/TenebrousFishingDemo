import { act, renderHook } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { useUnsavedForms } from './unsavedChanges.ts'

function renderUnsavedForms() {
  const tellSite = vi.fn<(unsaved: boolean) => void>()
  const { result, rerender } = renderHook(({ onUnsavedChange }) => useUnsavedForms(onUnsavedChange), {
    initialProps: { onUnsavedChange: tellSite },
  })
  const report = (formKey: string, unsaved: boolean) => act(() => result.current.reporterFor(formKey)(unsaved))
  return { result, rerender, tellSite, report }
}

describe('useUnsavedForms', () => {
  it('has nothing unsaved at first', () => {
    const { result, tellSite } = renderUnsavedForms()
    expect(result.current.hasUnsaved()).toBe(false)
    expect(tellSite).not.toHaveBeenCalled()
  })

  it('tells the site when one form has unsaved changes', () => {
    const { result, tellSite, report } = renderUnsavedForms()
    report('fish1', true)
    expect(tellSite).toHaveBeenLastCalledWith(true)
    expect(result.current.hasUnsaved()).toBe(true)
  })

  it('stays unsaved until every form has saved or closed', () => {
    const { result, tellSite, report } = renderUnsavedForms()
    report('fish1', true)
    report('new', true)

    report('fish1', false)
    expect(tellSite).toHaveBeenLastCalledWith(true)
    expect(result.current.hasUnsaved()).toBe(true)

    report('new', false)
    expect(tellSite).toHaveBeenLastCalledWith(false)
    expect(result.current.hasUnsaved()).toBe(false)
  })

  it('counts a form once however often it reports', () => {
    const { result, report } = renderUnsavedForms()
    report('fish1', true)
    report('fish1', true)
    report('fish1', false)
    expect(result.current.hasUnsaved()).toBe(false)
  })

  it('gives each form the same reporter on every render', () => {
    const { result, rerender, tellSite } = renderUnsavedForms()
    const first = result.current.reporterFor('fish1')
    rerender({ onUnsavedChange: tellSite })
    expect(result.current.reporterFor('fish1')).toBe(first)
    expect(result.current.reporterFor('fish2')).not.toBe(first)
  })

  it('tells the newest site callback after it changes', () => {
    const { rerender, tellSite, report } = renderUnsavedForms()
    const newerSite = vi.fn<(unsaved: boolean) => void>()
    rerender({ onUnsavedChange: newerSite })

    report('fish1', true)

    expect(newerSite).toHaveBeenCalledWith(true)
    expect(tellSite).not.toHaveBeenCalled()
  })
})
