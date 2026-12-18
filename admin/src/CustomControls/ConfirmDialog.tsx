import { useEffect, useId, useRef, type ReactNode } from 'react'
import { GroupBox } from './GroupBox.tsx'
import './ConfirmDialog.css'

/** A question that needs a yes or no before the site goes on, or a message to acknowledge. */
export interface ConfirmRequest {
  title: string
  message: ReactNode
  /** The yes button's words, such as "Delete". The no button always says "Cancel". */
  confirmLabel: string
  /** Draws the yes button as a danger button, for an answer that loses something. */
  danger?: boolean
  /** Shows only the yes button, for a message the user just acknowledges, such as a welcome. */
  acknowledgeOnly?: boolean
}

interface Props {
  /** The question on show; null keeps the dialog closed. */
  request: ConfirmRequest | null
  onAnswer: (confirmed: boolean) => void
}

/**
 * The site's own confirmation: a modal native dialog holding a GroupBox, so it takes the theme. Escape and Cancel
 * answer no. The dialog is named by its title and described by its message, for screen readers. Use it through
 * useConfirm rather than on its own.
 */
export function ConfirmDialog({ request, onAnswer }: Props) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  const messageId = useId()

  useEffect(() => {
    const dialog = dialogRef.current
    if (!dialog) return
    if (request && !dialog.open) dialog.showModal()
    else if (!request && dialog.open) dialog.close()
  }, [request])

  return (
    <dialog
      ref={dialogRef}
      className="confirm-dialog"
      aria-labelledby={titleId}
      aria-describedby={messageId}
      onCancel={event => {
        event.preventDefault()
        onAnswer(false)
      }}
    >
      {request && (
        <GroupBox title={request.title} titleId={titleId}>
          <p id={messageId} className="confirm-message">{request.message}</p>
          <div className={request.acknowledgeOnly ? 'actions acknowledge-only' : 'actions'}>
            {!request.acknowledgeOnly && (
              <button type="button" autoFocus onClick={() => onAnswer(false)}>Cancel</button>
            )}
            <button
              type="button"
              className={request.danger ? 'danger' : undefined}
              autoFocus={request.acknowledgeOnly}
              onClick={() => onAnswer(true)}
            >
              {request.confirmLabel}
            </button>
          </div>
        </GroupBox>
      )}
    </dialog>
  )
}
