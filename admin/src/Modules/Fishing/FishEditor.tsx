import { useId, useState, type FormEvent } from 'react'
import { deleteCustomFish, editFish } from './fishApi.ts'
import { EditRefused } from '../../http.ts'
import { FishFields } from './FishFields.tsx'
import { FishPreview } from './FishPreview.tsx'
import { GroupBox } from '../../CustomControls/GroupBox.tsx'
import { findBaseFish, normalizedName, problemsWith, type FieldProblems, type FishEdit, type Fish } from './fish.ts'

interface Props {
  token: string
  fish: Fish
  /** A guest's view: the same fish, nothing to change. The API refuses a guest's change regardless. */
  readOnly: boolean
  onSaved: (fish: Fish) => void
  onDeleted: (id: string) => void
  onFailed: (failure: unknown) => void
}

export function FishEditor({ token, fish, readOnly, onSaved, onDeleted, onFailed }: Props) {
  const [edit, setEdit] = useState<FishEdit>({
    name: fish.name,
    tint: fish.tint,
    minSize: fish.minSize,
    maxSize: fish.maxSize,
  })
  const [problems, setProblems] = useState<FieldProblems>({})
  const [busy, setBusy] = useState<'saving' | 'deleting' | null>(null)
  const formId = useId()
  const baseFish = findBaseFish(fish.baseId)

  if (!baseFish) {
    return (
      <GroupBox className="fish" title={fish.name}>
        <p className="error">
          This fish is based on '{fish.baseId}', which this site does not know. Update the site's fish.ts.
        </p>
      </GroupBox>
    )
  }

  const changed =
    normalizedName(edit.name) !== fish.name ||
    edit.tint.toUpperCase() !== fish.tint ||
    edit.minSize !== fish.minSize ||
    edit.maxSize !== fish.maxSize

  async function save(event: FormEvent) {
    event.preventDefault()
    if (readOnly) return
    const found = problemsWith(edit, fish)
    setProblems(found)
    if (Object.keys(found).length > 0) return

    setBusy('saving')
    try {
      onSaved(await editFish(token, fish.id, edit))
    } catch (failure) {
      if (failure instanceof EditRefused) setProblems(failure.problems)
      else onFailed(failure)
    } finally {
      setBusy(null)
    }
  }

  async function remove() {
    if (readOnly || !fish.isCustom) return
    if (!window.confirm(`Delete ${fish.name}? The game drops it on its next Refresh.`)) return

    setBusy('deleting')
    try {
      await deleteCustomFish(token, fish.id)
      onDeleted(fish.id)
    } catch (failure) {
      onFailed(failure)
      setBusy(null)
    }
  }

  /** While a size box is empty or half typed it holds NaN; the preview keeps the saved size until it is a number. */
  const previewSize = (field: 'minSize' | 'maxSize') => (Number.isNaN(edit[field]) ? fish[field] : edit[field])
  const kind = fish.isCustom ? `Custom ${baseFish.name}` : 'Default'

  return (
    <GroupBox
      as="form"
      className="fish"
      title={fish.name}
      note={`${kind} · edited ${new Date(fish.updatedAt).toLocaleString()}`}
      onSubmit={save}
    >
      <FishPreview baseFish={baseFish} tint={edit.tint} minSize={previewSize('minSize')} maxSize={previewSize('maxSize')} />
      <fieldset className="fields" disabled={readOnly}>
        <FishFields
          formId={formId}
          edit={edit}
          onChange={setEdit}
          problems={problems}
          baseFish={baseFish}
          nameEditable={fish.isCustom}
        />
      </fieldset>
      {readOnly ? (
        <p className="read-only-note">Read only. Sign in as the admin to change this fish.</p>
      ) : (
        <div className="actions">
          <button type="submit" disabled={!changed || busy !== null}>{busy === 'saving' ? 'Saving…' : 'Save'}</button>
          {fish.isCustom && (
            <button type="button" className="danger" disabled={busy !== null} onClick={remove}>
              {busy === 'deleting' ? 'Deleting…' : 'Delete'}
            </button>
          )}
        </div>
      )}
    </GroupBox>
  )
}
