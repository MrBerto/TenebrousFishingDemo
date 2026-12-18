import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { changeSmallestSizeOf } from './test/fishForms.ts'
import { discardQuestion } from '../../test/dialogs.ts'
import { phoneWidth, setScreenWidth } from '../../test/fakeScreen.ts'
import { sampleFish, sampleFishList } from './test/sampleFish.ts'
import { baseFishCatalog } from './fish.ts'
import { addCustomFish, editFish } from './fishApi.ts'
import { FishGrid } from './FishGrid.tsx'

vi.mock('./fishApi.ts')

const lakeFish = sampleFishList().fish
const chub = sampleFish('fish1')
const pike = sampleFish('fish8')

/** The grid as FishingModule holds it: the list it shows takes in what was saved or added. */
function GridWithList({ onUnsavedChange }: { onUnsavedChange: (unsaved: boolean) => void }) {
  const [shownFish, setShownFish] = useState(lakeFish)
  return (
    <FishGrid
      token="editor-token"
      shownFish={shownFish}
      readOnly={false}
      bases={baseFishCatalog}
      customCount={1}
      onSaved={saved => setShownFish(previous => previous.map(f => (f.id === saved.id ? saved : f)))}
      onAdded={added => setShownFish(previous => [...previous, added])}
      onDeleted={id => setShownFish(previous => previous.filter(f => f.id !== id))}
      onFailed={failure => {
        throw failure
      }}
      onUnsavedChange={onUnsavedChange}
    />
  )
}

function renderGrid() {
  const onUnsavedChange = vi.fn<(unsaved: boolean) => void>()
  render(<GridWithList onUnsavedChange={onUnsavedChange} />)
  return { onUnsavedChange }
}

const grid = () => screen.queryByRole('table')
const sidePanel = () => screen.queryByRole('complementary', { name: 'Chosen fish' })
const cardHeading = (title: string) => screen.queryByRole('heading', { level: 2, name: title })

async function chooseRow(fishName: string) {
  await userEvent.click(within(screen.getByRole('table')).getByRole('button', { name: fishName }))
}

beforeEach(() => {
  vi.mocked(editFish).mockReset()
  vi.mocked(addCustomFish).mockReset()
})

describe('FishGrid', () => {
  it('opens the chosen row as a card beside the grid', async () => {
    renderGrid()
    expect(cardHeading('No fish chosen')).toBeInTheDocument()

    await chooseRow('Northern Pike')

    expect(cardHeading('Northern Pike')).toBeInTheDocument()
    expect(grid()).toBeInTheDocument()
    expect(within(screen.getByRole('table')).getByRole('button', { name: 'Northern Pike' }))
      .toHaveAttribute('aria-current', 'true')
  })

  it('opens a row when any cell of it is clicked, not only the name', async () => {
    renderGrid()
    await userEvent.click(screen.getByText('#C8E0B0'))
    expect(cardHeading('Northern Pike')).toBeInTheDocument()
  })

  it('moves to another fish without asking when nothing is changed', async () => {
    renderGrid()
    await chooseRow('Chub')
    await chooseRow('Northern Pike')

    expect(discardQuestion()).not.toBeInTheDocument()
    expect(cardHeading('Northern Pike')).toBeInTheDocument()
  })

  it('tells the page when the open card holds an unsaved change, and when it no longer does', async () => {
    const { onUnsavedChange } = renderGrid()
    await chooseRow('Chub')

    await changeSmallestSizeOf('Chub', '0.8')
    expect(onUnsavedChange).toHaveBeenLastCalledWith(true)

    await changeSmallestSizeOf('Chub', '1')
    expect(onUnsavedChange).toHaveBeenLastCalledWith(false)
  })

  describe('with an unsaved change in the open card', () => {
    async function renderWithChangedChub() {
      const rendered = renderGrid()
      await chooseRow('Chub')
      await changeSmallestSizeOf('Chub', '0.8')
      return rendered
    }

    it('asks before moving to another fish, naming the fish whose change is lost', async () => {
      await renderWithChangedChub()
      await chooseRow('Northern Pike')

      expect(discardQuestion()).toHaveAccessibleDescription('Your changes to Chub are not saved. They are lost if you go on.')
    })

    it('keeps the card and its change when the user cancels', async () => {
      await renderWithChangedChub()
      await chooseRow('Northern Pike')

      await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))

      expect(discardQuestion()).not.toBeInTheDocument()
      expect(cardHeading('Chub')).toBeInTheDocument()
      expect(screen.getByLabelText('Smallest size (× normal)')).toHaveValue(0.8)
    })

    it('opens the other fish once the user discards the change', async () => {
      const { onUnsavedChange } = await renderWithChangedChub()
      await chooseRow('Northern Pike')

      await userEvent.click(screen.getByRole('button', { name: 'Discard changes' }))

      expect(cardHeading('Northern Pike')).toBeInTheDocument()
      expect(cardHeading('Chub')).not.toBeInTheDocument()
      expect(onUnsavedChange).toHaveBeenLastCalledWith(false)
    })

    it('asks before opening the new custom fish form', async () => {
      await renderWithChangedChub()
      await userEvent.click(screen.getByRole('button', { name: 'Add a custom fish' }))

      expect(discardQuestion()).toBeInTheDocument()
      await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
      expect(cardHeading('Chub')).toBeInTheDocument()
    })

    it('asks before closing the card', async () => {
      await renderWithChangedChub()
      await userEvent.click(within(sidePanel() ?? document.body).getByRole('button', { name: 'Close' }))

      expect(discardQuestion()).toBeInTheDocument()
      await userEvent.click(screen.getByRole('button', { name: 'Discard changes' }))
      expect(cardHeading('No fish chosen')).toBeInTheDocument()
    })

    it('does not ask when the same row is chosen again', async () => {
      await renderWithChangedChub()
      await chooseRow('Chub')

      expect(discardQuestion()).not.toBeInTheDocument()
      expect(screen.getByLabelText('Smallest size (× normal)')).toHaveValue(0.8)
    })
  })

  describe('on a narrow screen', () => {
    beforeEach(() => {
      setScreenWidth(phoneWidth)
    })

    it('shows the grid alone until a fish is chosen', () => {
      renderGrid()
      expect(grid()).toBeInTheDocument()
      expect(sidePanel()).not.toBeInTheDocument()
    })

    it('shows the chosen fish card in place of the grid, and the grid again when it closes', async () => {
      renderGrid()
      await chooseRow('Northern Pike')

      expect(cardHeading('Northern Pike')).toBeInTheDocument()
      expect(grid()).toBeInTheDocument()
      expect(screen.getByRole('table').closest('.fish-grid-layout')).toHaveClass('narrow', 'with-side-panel')

      await userEvent.click(within(sidePanel() ?? document.body).getByRole('button', { name: 'Close' }))

      expect(sidePanel()).not.toBeInTheDocument()
      expect(screen.getByRole('table').closest('.fish-grid-layout')).not.toHaveClass('with-side-panel')
    })

    it('brings the grid back once the card is saved, showing the saved fish', async () => {
      vi.mocked(editFish).mockImplementation(async (_token, id, edit) => ({
        ...pike,
        ...edit,
        id,
        updatedAt: '2026-12-17T10:00:00Z',
      }))
      renderGrid()
      await chooseRow('Northern Pike')
      await changeSmallestSizeOf('Northern Pike', '0.9')

      await userEvent.click(screen.getByRole('button', { name: 'Save' }))

      await waitFor(() => expect(sidePanel()).not.toBeInTheDocument())
      expect(editFish).toHaveBeenCalledWith('editor-token', pike.id, expect.objectContaining({ minSize: 0.9 }))
      expect(within(screen.getByRole('table')).getByText('0.9 – 1.4')).toBeInTheDocument()
    })

    it('follows the window as it is resized', async () => {
      setScreenWidth(1280)
      renderGrid()
      expect(sidePanel()).toBeInTheDocument()

      setScreenWidth(phoneWidth)
      expect(sidePanel()).not.toBeInTheDocument()
    })
  })

  it('keeps the card open beside the grid after saving on a wide screen', async () => {
    vi.mocked(editFish).mockImplementation(async (_token, id, edit) => ({ ...chub, ...edit, id, updatedAt: '2026-12-17T10:00:00Z' }))
    renderGrid()
    await chooseRow('Chub')
    await changeSmallestSizeOf('Chub', '0.8')

    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    await waitFor(() => expect(editFish).toHaveBeenCalled())
    expect(cardHeading('Chub')).toBeInTheDocument()
  })
})
