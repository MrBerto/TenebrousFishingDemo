import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import type { ConfirmRequest } from './ConfirmDialog.tsx'
import { useConfirm } from './useConfirm.tsx'

const deleteQuestion: ConfirmRequest = {
  title: 'Delete Gold Chub?',
  message: 'The game drops it on its next Refresh.',
  confirmLabel: 'Delete',
  danger: true,
}

/** Renders the hook's dialog and hands the test its `confirm`. */
function renderConfirm() {
  const asker: { confirm: (request: ConfirmRequest) => Promise<boolean> } = {
    confirm: () => Promise.reject(new Error('Not rendered yet.')),
  }
  function Asker() {
    const { confirm, dialog } = useConfirm()
    asker.confirm = confirm
    return dialog
  }
  render(<Asker />)
  return {
    ask: (request: ConfirmRequest) => {
      let answer!: Promise<boolean>
      act(() => {
        answer = asker.confirm(request)
      })
      return answer
    },
  }
}

describe('useConfirm', () => {
  it('shows nothing until it asks', () => {
    renderConfirm()
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('answers yes when the yes button is chosen, and closes', async () => {
    const { ask } = renderConfirm()
    const answer = ask(deleteQuestion)

    await userEvent.click(screen.getByRole('button', { name: 'Delete' }))

    await expect(answer).resolves.toBe(true)
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('answers no when Cancel is chosen, and closes', async () => {
    const { ask } = renderConfirm()
    const answer = ask(deleteQuestion)

    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))

    await expect(answer).resolves.toBe(false)
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('answers no when Escape is pressed', async () => {
    const { ask } = renderConfirm()
    const answer = ask(deleteQuestion)

    await userEvent.keyboard('{Escape}')

    await expect(answer).resolves.toBe(false)
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('answers the open question no when a second one is asked, and shows the second', async () => {
    const { ask } = renderConfirm()
    const first = ask(deleteQuestion)
    const second = ask({ title: 'Discard your changes?', message: 'They are lost.', confirmLabel: 'Discard changes' })

    await expect(first).resolves.toBe(false)
    expect(screen.getByRole('dialog', { name: 'Discard your changes?' })).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Discard changes' }))
    await expect(second).resolves.toBe(true)
  })

  it('shows only the yes button for a message to acknowledge', async () => {
    const { ask } = renderConfirm()
    const answer = ask({ title: 'Welcome, guest', message: 'You can look around.', confirmLabel: 'OK', acknowledgeOnly: true })

    expect(screen.queryByRole('button', { name: 'Cancel' })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'OK' })).toHaveFocus()

    await userEvent.click(screen.getByRole('button', { name: 'OK' }))
    await expect(answer).resolves.toBe(true)
  })

  it('puts the focus on Cancel for a question, so Enter does not lose anything', () => {
    const { ask } = renderConfirm()
    void ask(deleteQuestion)

    expect(screen.getByRole('button', { name: 'Cancel' })).toHaveFocus()
  })

  it('draws the yes button as a danger button only when asked to', () => {
    const { ask } = renderConfirm()
    void ask(deleteQuestion)
    expect(screen.getByRole('button', { name: 'Delete' })).toHaveClass('danger')

    void ask({ ...deleteQuestion, danger: false, confirmLabel: 'Save' })
    expect(screen.getByRole('button', { name: 'Save' })).not.toHaveClass('danger')
  })

  it('names the dialog by its title and describes it by its message', () => {
    const { ask } = renderConfirm()
    void ask(deleteQuestion)

    const dialog = screen.getByRole('dialog')
    expect(dialog).toHaveAccessibleName('Delete Gold Chub?')
    expect(dialog).toHaveAccessibleDescription('The game drops it on its next Refresh.')
    expect(document.getElementById(dialog.getAttribute('aria-labelledby') ?? '')).toHaveTextContent('Delete Gold Chub?')
    expect(document.getElementById(dialog.getAttribute('aria-describedby') ?? '')).toHaveTextContent(
      'The game drops it on its next Refresh.',
    )
  })
})
