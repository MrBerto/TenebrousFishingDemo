import { useCallback, useEffect, useRef, useState } from 'react'
import { GroupBox } from '../../CustomControls/GroupBox.tsx'
import { useConfirm } from '../../CustomControls/useConfirm.tsx'
import { discardChangesQuestion } from '../../unsavedChanges.ts'
import { FishEditor } from './FishEditor.tsx'
import { fishKind, type BaseFish, type Fish } from './fish.ts'
import { NewFishForm } from './NewFishForm.tsx'
import { useMediaQuery } from '../../useMediaQuery.ts'

interface Props {
  token: string
  /** In the order the grid lists them. */
  shownFish: Fish[]
  readOnly: boolean
  /** The base fish a custom fish may be built on. */
  bases: readonly BaseFish[]
  customCount: number
  onSaved: (fish: Fish) => void
  onAdded: (fish: Fish) => void
  onDeleted: (id: string) => void
  onFailed: (failure: unknown) => void
  /** Told whether the open card holds changes that are not saved yet. */
  onUnsavedChange: (unsaved: boolean) => void
}

/** What the side panel shows: a fish's card, the new custom fish form, or nothing. */
type Selection = { kind: 'fish'; id: string } | { kind: 'new' } | null

/** Below this width the card takes the grid's place instead of sitting beside it. */
const narrowScreen = '(max-width: 800px)'

/**
 * Every fish in one row each; choosing a row opens that fish's card beside the grid, to edit it there. On a narrow
 * screen the card replaces the grid until it is saved or closed.
 */
export function FishGrid(props: Props) {
  const { token, shownFish, readOnly, bases, customCount, onSaved, onAdded, onDeleted, onFailed, onUnsavedChange } = props
  const [selection, setSelection] = useState<Selection>(null)
  const hasUnsavedChanges = useRef(false)
  const layoutRef = useRef<HTMLDivElement>(null)
  const narrow = useMediaQuery(narrowScreen)
  const { confirm, dialog } = useConfirm()
  const selectedFish = selection?.kind === 'fish' ? shownFish.find(f => f.id === selection.id) : undefined
  const panelOpen = selectedFish !== undefined || selection?.kind === 'new'

  const trackUnsavedChanges = useCallback(
    (unsaved: boolean) => {
      hasUnsavedChanges.current = unsaved
      onUnsavedChange(unsaved)
    },
    [onUnsavedChange],
  )

  useEffect(() => {
    const layout = layoutRef.current
    if (narrow && layout && layout.getBoundingClientRect().top < 0) layout.scrollIntoView({ block: 'start' })
  }, [selection, narrow])

  function open(next: Selection) {
    hasUnsavedChanges.current = false
    setSelection(next)
  }

  /** Moves to another fish, the new fish form or nothing, once the user agrees to lose what they have not saved. */
  async function choose(next: Selection) {
    const sameFish = next?.kind === 'fish' && selection?.kind === 'fish' && next.id === selection.id
    if (sameFish || (next?.kind === 'new' && selection?.kind === 'new')) return
    if (hasUnsavedChanges.current) {
      const confirmed = await confirm({
        ...discardChangesQuestion,
        message: selectedFish
          ? `Your changes to ${selectedFish.name} are not saved. They are lost if you go on.`
          : 'The custom fish you started is not added yet. It is lost if you go on.',
      })
      if (!confirmed) return
    }
    open(next)
  }

  function saved(fish: Fish) {
    onSaved(fish)
    if (narrow) open(null)
  }

  function added(fish: Fish) {
    onAdded(fish)
    open(narrow ? null : { kind: 'fish', id: fish.id })
  }

  function deleted(id: string) {
    open(null)
    onDeleted(id)
  }

  const layoutClasses = ['fish-grid-layout', narrow && 'narrow', panelOpen && 'with-side-panel'].filter(Boolean)

  return (
    <div ref={layoutRef} className={layoutClasses.join(' ')}>
      <GroupBox
        className="fish-grid"
        title="Fish"
        note={`${shownFish.length} fish · choose one to ${readOnly ? 'see' : 'edit'} it`}
      >
        <div className="fish-table-scroller">
          <table className="fish-table">
            <thead>
              <tr>
                <th scope="col">Name</th>
                <th scope="col" className="wide-only">Kind</th>
                <th scope="col">Tint</th>
                <th scope="col">Size (× normal)</th>
                <th scope="col" className="wide-only">Edited</th>
              </tr>
            </thead>
            <tbody>
              {shownFish.map(fish => {
                const selected = selectedFish?.id === fish.id
                return (
                  <tr
                    key={fish.id}
                    className={selected ? 'selected' : undefined}
                    onClick={() => choose({ kind: 'fish', id: fish.id })}
                  >
                    <th scope="row">
                      <button type="button" className="link" aria-current={selected || undefined}>
                        {fish.name}
                      </button>
                    </th>
                    <td className="wide-only">{fishKind(fish)}</td>
                    <td>
                      <span className="tint">
                        <span className="tint-swatch" style={{ backgroundColor: fish.tint }} aria-hidden="true" />
                        <code>{fish.tint.toUpperCase()}</code>
                      </span>
                    </td>
                    <td>{fish.minSize} – {fish.maxSize}</td>
                    <td className="wide-only">{new Date(fish.updatedAt).toLocaleDateString()}</td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
        {!readOnly && (
          <div className="actions">
            <button type="button" onClick={() => choose({ kind: 'new' })} disabled={selection?.kind === 'new'}>
              Add a custom fish
            </button>
          </div>
        )}
      </GroupBox>
      {(panelOpen || !narrow) && (
        <aside className="fish-side-panel" aria-label="Chosen fish">
          {selectedFish ? (
            <FishEditor
              key={`${selectedFish.id}-${selectedFish.updatedAt}`}
              token={token}
              fish={selectedFish}
              readOnly={readOnly}
              onSaved={saved}
              onDeleted={deleted}
              onFailed={onFailed}
              onClose={() => choose(null)}
              onUnsavedChange={trackUnsavedChanges}
            />
          ) : selection?.kind === 'new' ? (
            <NewFishForm
              token={token}
              bases={bases}
              customCount={customCount}
              onAdded={added}
              onFailed={onFailed}
              onClose={() => choose(null)}
              onUnsavedChange={trackUnsavedChanges}
            />
          ) : (
            <GroupBox className="fish-side-placeholder" title="No fish chosen">
              <p className="read-only-note">
                Choose a fish in the grid to {readOnly ? 'see' : 'edit'} it here{readOnly ? '' : ', or add a custom fish'}.
              </p>
            </GroupBox>
          )}
        </aside>
      )}
      {dialog}
    </div>
  )
}
