import { useEffect, useState } from 'react'
import { useConfirm } from '../../CustomControls/useConfirm.tsx'
import { canEdit } from '../../Login/session.ts'
import type { ModuleProps } from '../../modules.ts'
import { discardChangesQuestion, useUnsavedForms } from '../../unsavedChanges.ts'
import { FishEditor } from './FishEditor.tsx'
import { FishGrid } from './FishGrid.tsx'
import { loadFish } from './fishApi.ts'
import { baseFishCatalog, categoriesFor, FishCategory, type FishList, type Fish } from './fish.ts'
import { fishViews, savedFishView, saveFishView, type FishViewId } from './fishView.ts'
import { NewFishForm } from './NewFishForm.tsx'
import './fishing.css'

/** The category the site shows, as the lake scene does. Sea fish are in the data, for a sea scene later. */
const shownCategory = FishCategory.lakesAndRivers
const shownBases = baseFishCatalog.filter(b => categoriesFor(b.water).includes(shownCategory))

/** Each base fish's default fish, then its custom fish by name. A fish on a base the site does not know comes last. */
function inShownOrder(allFish: Fish[]): Fish[] {
  const baseOrder = (f: Fish) => {
    const index = baseFishCatalog.findIndex(b => b.id === f.baseId)
    return index === -1 ? baseFishCatalog.length : index
  }
  return allFish
    .filter(f => f.categories.includes(shownCategory))
    .toSorted((a, b) =>
      baseOrder(a) - baseOrder(b) || Number(a.isCustom) - Number(b.isCustom) || a.name.localeCompare(b.name))
}

/**
 * The fishing module: every lake fish and the form for a custom fish, as a card each, or as one grid with the chosen
 * fish's card beside it.
 */
export function FishingModule({ session, onFailed, onSucceeded, onUnsavedChange }: ModuleProps) {
  const [fishList, setFishList] = useState<FishList | null>(null)
  const [loadFailed, setLoadFailed] = useState(false)
  const [loadAttempt, setLoadAttempt] = useState(0)
  const [view, setView] = useState<FishViewId>(savedFishView)
  const { token } = session
  const readOnly = !canEdit(session)
  const { reporterFor, hasUnsaved } = useUnsavedForms(onUnsavedChange)
  const { confirm, dialog } = useConfirm()

  useEffect(() => {
    let current = true
    loadFish(token)
      .then(loaded => {
        if (!current) return
        setFishList(loaded)
        if (loadAttempt > 0) onSucceeded()
      })
      .catch(failure => {
        if (!current) return
        setLoadFailed(true)
        onFailed(failure)
      })
    return () => {
      current = false
    }
  }, [token, loadAttempt, onFailed, onSucceeded])

  /** Switching view closes every open form, so it asks first when any holds unsaved changes. */
  async function showView(chosen: FishViewId) {
    if (chosen === view) return
    if (hasUnsaved() && !(await confirm(discardChangesQuestion))) return
    setView(chosen)
    saveFishView(chosen)
  }

  function tryAgain() {
    setLoadFailed(false)
    setLoadAttempt(attempt => attempt + 1)
  }

  function replace(saved: Fish) {
    onSucceeded()
    setFishList(previous => previous && {
      version: saved.updatedAt,
      fish: previous.fish.map(f => (f.id === saved.id ? saved : f)),
    })
  }

  function add(added: Fish) {
    onSucceeded()
    setFishList(previous => previous && { version: added.updatedAt, fish: [...previous.fish, added] })
  }

  function remove(id: string) {
    onSucceeded()
    setFishList(previous => previous && { ...previous, fish: previous.fish.filter(f => f.id !== id) })
  }

  if (!fishList) {
    if (!loadFailed) return <p role="status">Loading fish…</p>
    return (
      <p>
        The fish could not be loaded. <button type="button" className="link" onClick={tryAgain}>Try again</button>
      </p>
    )
  }

  const shownFish = inShownOrder(fishList.fish)
  const customCount = fishList.fish.filter(f => f.isCustom).length

  return (
    <>
      <div className="fish-toolbar">
        <h2 className="category-heading">Lakes and rivers</h2>
        <div className="view-toggle" role="group" aria-label="Show the fish as">
          {fishViews.map(choice => (
            <button key={choice.id} type="button" aria-pressed={view === choice.id} onClick={() => showView(choice.id)}>
              {choice.name}
            </button>
          ))}
        </div>
      </div>
      {view === 'grid' ? (
        <FishGrid
          token={token}
          shownFish={shownFish}
          readOnly={readOnly}
          bases={shownBases}
          customCount={customCount}
          onSaved={replace}
          onAdded={add}
          onDeleted={remove}
          onFailed={onFailed}
          onUnsavedChange={reporterFor('grid')}
        />
      ) : (
        <div className="grid">
          {shownFish.map(fish => (
            <FishEditor
              key={`${fish.id}-${fish.updatedAt}`}
              token={token}
              fish={fish}
              readOnly={readOnly}
              onSaved={replace}
              onDeleted={remove}
              onFailed={onFailed}
              onUnsavedChange={reporterFor(fish.id)}
            />
          ))}
          {!readOnly && (
            <NewFishForm
              token={token}
              bases={shownBases}
              customCount={customCount}
              onAdded={add}
              onFailed={onFailed}
              onUnsavedChange={reporterFor('new')}
            />
          )}
        </div>
      )}
      {dialog}
    </>
  )
}
