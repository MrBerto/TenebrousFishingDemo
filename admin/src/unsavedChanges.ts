import { useCallback, useEffect, useRef } from 'react'
import type { ConfirmRequest } from './CustomControls/ConfirmDialog.tsx'

/**
 * Keeps count of a module page's forms that hold changes not saved yet, and tells the site whenever the page as a whole
 * goes from none to some or back, so it asks before signing out, leaving the module or closing the tab.
 *
 * Give each form `reporterFor(<a key unique to that form>)` as its unsaved-change callback; a form reports false when
 * it closes. Ask `hasUnsaved()` before the page itself throws its forms away, such as switching views.
 */
export function useUnsavedForms(onUnsavedChange: (unsaved: boolean) => void) {
  const unsavedForms = useRef(new Set<string>())
  const reporters = useRef(new Map<string, (unsaved: boolean) => void>())
  const tellSite = useRef(onUnsavedChange)

  useEffect(() => {
    tellSite.current = onUnsavedChange
  }, [onUnsavedChange])

  /** One callback per form key, kept the same between renders so a form's effect doesn't run again for nothing. */
  const reporterFor = useCallback((formKey: string) => {
    let report = reporters.current.get(formKey)
    if (!report) {
      report = (unsaved: boolean) => {
        if (unsaved) unsavedForms.current.add(formKey)
        else unsavedForms.current.delete(formKey)
        tellSite.current(unsavedForms.current.size > 0)
      }
      reporters.current.set(formKey, report)
    }
    return report
  }, [])

  const hasUnsaved = useCallback(() => unsavedForms.current.size > 0, [])

  return { reporterFor, hasUnsaved }
}

/** The question every page asks before throwing away changes that are not saved. */
export const discardChangesQuestion = {
  title: 'Discard your changes?',
  message: 'Some changes are not saved yet. They are lost if you go on.',
  confirmLabel: 'Discard changes',
  danger: true,
} as const satisfies ConfirmRequest
