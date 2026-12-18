import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'

/** The card (a form titled with the fish's name) of one fish on the page. */
export function fishCard(fishName: string): HTMLElement {
  const card = screen.getByRole('heading', { level: 2, name: fishName }).closest('form')
  if (!card) throw new Error(`The heading "${fishName}" is not inside a fish card.`)
  return card
}

/** Types a new smallest size into a fish's card, which every fish has, so the card holds an unsaved change. */
export async function changeSmallestSizeOf(fishName: string, to: string) {
  const smallest = within(fishCard(fishName)).getByLabelText('Smallest size (× normal)')
  await userEvent.clear(smallest)
  await userEvent.type(smallest, to)
}
