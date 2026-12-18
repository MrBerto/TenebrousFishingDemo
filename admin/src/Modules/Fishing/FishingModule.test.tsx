import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { discardQuestion } from '../../test/dialogs.ts'
import { changeSmallestSizeOf, fishCard } from './test/fishForms.ts'
import { sampleFishList } from './test/sampleFish.ts'
import { loadFish } from './fishApi.ts'
import { FishingModule } from './FishingModule.tsx'

vi.mock('./fishApi.ts')

async function renderModule() {
  const onUnsavedChange = vi.fn<(unsaved: boolean) => void>()
  render(
    <FishingModule
      session={{ token: 'editor-token', role: 'editor' }}
      onFailed={failure => {
        throw failure
      }}
      onSucceeded={() => undefined}
      onUnsavedChange={onUnsavedChange}
    />,
  )
  await screen.findByRole('group', { name: 'Show the fish as' })
  return { onUnsavedChange }
}

const viewButton = (name: 'Cards' | 'Grid') => screen.getByRole('button', { name })
const gridShown = () => screen.queryByRole('table') !== null

beforeEach(() => {
  vi.mocked(loadFish).mockResolvedValue(sampleFishList())
})

describe('FishingModule view switch', () => {
  it('starts on the cards, or on the view saved last time', async () => {
    await renderModule()
    expect(viewButton('Cards')).toHaveAttribute('aria-pressed', 'true')
  })

  it('opens on the grid when the grid was the view saved last time', async () => {
    localStorage.setItem('admin-fishing-view', 'grid')
    await renderModule()
    expect(viewButton('Grid')).toHaveAttribute('aria-pressed', 'true')
    expect(gridShown()).toBe(true)
  })

  it('switches at once, and remembers the view, when no form has unsaved changes', async () => {
    await renderModule()
    await userEvent.click(viewButton('Grid'))

    expect(discardQuestion()).not.toBeInTheDocument()
    expect(gridShown()).toBe(true)
    expect(localStorage.getItem('admin-fishing-view')).toBe('grid')
  })

  it('asks before switching from Cards to Grid when a card has unsaved changes, and stays on Cards on Cancel', async () => {
    await renderModule()
    await changeSmallestSizeOf('Chub', '0.8')

    await userEvent.click(viewButton('Grid'))
    expect(discardQuestion()).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(viewButton('Cards')).toHaveAttribute('aria-pressed', 'true')
    expect(gridShown()).toBe(false)
    expect(localStorage.getItem('admin-fishing-view')).toBeNull()
  })

  it('switches once the user discards the changes, and tells the site nothing is unsaved', async () => {
    const { onUnsavedChange } = await renderModule()
    await changeSmallestSizeOf('Chub', '0.8')
    expect(onUnsavedChange).toHaveBeenLastCalledWith(true)

    await userEvent.click(viewButton('Grid'))
    await userEvent.click(screen.getByRole('button', { name: 'Discard changes' }))

    expect(gridShown()).toBe(true)
    expect(onUnsavedChange).toHaveBeenLastCalledWith(false)
  })

  it('asks before switching from Grid to Cards when the open card has unsaved changes', async () => {
    localStorage.setItem('admin-fishing-view', 'grid')
    await renderModule()
    await userEvent.click(screen.getByRole('button', { name: 'Chub' }))
    await changeSmallestSizeOf('Chub', '0.8')

    await userEvent.click(viewButton('Cards'))
    expect(discardQuestion()).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(gridShown()).toBe(true)
  })

  it('asks when only the new custom fish form has been started', async () => {
    await renderModule()
    await userEvent.type(within(fishCard('Add a custom fish')).getByLabelText('Name'), 'Silver Chub')

    await userEvent.click(viewButton('Grid'))
    expect(discardQuestion()).toBeInTheDocument()
  })

  it('does not ask when the view already on show is chosen again', async () => {
    await renderModule()
    await changeSmallestSizeOf('Chub', '0.8')

    await userEvent.click(viewButton('Cards'))
    expect(discardQuestion()).not.toBeInTheDocument()
  })
})
