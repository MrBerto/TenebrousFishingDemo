import { useCallback, useRef, useState, type ReactElement } from 'react'
import { ConfirmDialog, type ConfirmRequest } from './ConfirmDialog.tsx'

interface PendingQuestion {
  request: ConfirmRequest
  answer: (confirmed: boolean) => void
}

/**
 * Asks with the site's own dialog instead of window.confirm. Render `dialog` once in the component, then
 * `if (!(await confirm({...}))) return`. A new question while one is open answers the open one no, so no caller
 * waits forever.
 */
export function useConfirm(): { confirm: (request: ConfirmRequest) => Promise<boolean>; dialog: ReactElement } {
  const [pending, setPending] = useState<PendingQuestion | null>(null)
  const openQuestion = useRef<PendingQuestion | null>(null)

  const confirm = useCallback(
    (request: ConfirmRequest) =>
      new Promise<boolean>(answer => {
        openQuestion.current?.answer(false)
        const question = { request, answer }
        openQuestion.current = question
        setPending(question)
      }),
    [],
  )

  const dialog = (
    <ConfirmDialog
      request={pending?.request ?? null}
      onAnswer={confirmed => {
        pending?.answer(confirmed)
        openQuestion.current = null
        setPending(null)
      }}
    />
  )

  return { confirm, dialog }
}
