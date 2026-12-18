import { screen } from '@testing-library/react'
import { discardChangesQuestion } from '../unsavedChanges.ts'

/** The open "Discard your changes?" question, or null when none is open. */
export function discardQuestion(): HTMLElement | null {
  return screen.queryByRole('dialog', { name: discardChangesQuestion.title })
}
