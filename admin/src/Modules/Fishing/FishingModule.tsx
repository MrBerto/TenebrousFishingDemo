import { useEffect, useState } from 'react'
import { canEdit } from '../../Login/session.ts'
import type { ModuleProps } from '../../modules.ts'
import { FishEditor } from './FishEditor.tsx'
import { loadFish } from './fishApi.ts'
import { baseFishCatalog, categoriesFor, FishCategory, type FishList, type Fish } from './fish.ts'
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

/** The fishing module: every lake fish, each in its own editor, and the form for a custom fish. */
export function FishingModule({ session, onFailed, onSucceeded }: ModuleProps) {
  const [list, setList] = useState<FishList | null>(null)
  const [loadFailed, setLoadFailed] = useState(false)
  /** Counts the loads asked for; Try again moves it on, which loads the list again. */
  const [loadAttempt, setLoadAttempt] = useState(0)
  const { token } = session
  const readOnly = !canEdit(session)

  useEffect(() => {
    let current = true
    loadFish(token)
      .then(loaded => {
        if (!current) return
        setList(loaded)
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

  function tryAgain() {
    setLoadFailed(false)
    setLoadAttempt(attempt => attempt + 1)
  }

  function replace(saved: Fish) {
    onSucceeded()
    setList(previous => previous && {
      version: saved.updatedAt,
      fish: previous.fish.map(f => (f.id === saved.id ? saved : f)),
    })
  }

  function add(added: Fish) {
    onSucceeded()
    setList(previous => previous && { version: added.updatedAt, fish: [...previous.fish, added] })
  }

  /** The API does not answer a delete with the new version; the site never shows it, so the old one stays. */
  function remove(id: string) {
    onSucceeded()
    setList(previous => previous && { ...previous, fish: previous.fish.filter(f => f.id !== id) })
  }

  if (!list) {
    if (!loadFailed) return <p role="status">Loading fish…</p>
    return (
      <p>
        The fish could not be loaded. <button type="button" className="link" onClick={tryAgain}>Try again</button>
      </p>
    )
  }

  return (
    <>
      <h2 className="category-heading">Lakes and rivers</h2>
      <div className="grid">
        {inShownOrder(list.fish).map(fish => (
          <FishEditor
            key={`${fish.id}-${fish.updatedAt}`}
            token={token}
            fish={fish}
            readOnly={readOnly}
            onSaved={replace}
            onDeleted={remove}
            onFailed={onFailed}
          />
        ))}
        {!readOnly && (
          <NewFishForm
            token={token}
            bases={shownBases}
            customCount={list.fish.filter(f => f.isCustom).length}
            onAdded={add}
            onFailed={onFailed}
          />
        )}
      </div>
    </>
  )
}
