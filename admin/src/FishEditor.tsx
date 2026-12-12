import { useId, useState, type FormEvent } from 'react'
import { EditRefused, editFish } from './api.ts'
import { FishPreview } from './FishPreview.tsx'
import { GroupBox } from './GroupBox.tsx'
import { FishSize, FishTint, problemsWith, type FieldProblems, type FishEdit, type LakeFish } from './fish.ts'

interface Props {
  token: string
  fish: LakeFish
  /** A guest's view: the same fish, nothing to change. The API refuses a guest's edit regardless. */
  readOnly: boolean
  onSaved: (fish: LakeFish) => void
  onFailed: (failure: unknown) => void
}

export function FishEditor({ token, fish, readOnly, onSaved, onFailed }: Props) {
  const [edit, setEdit] = useState<FishEdit>({ tint: fish.tint, minSize: fish.minSize, maxSize: fish.maxSize })
  const [problems, setProblems] = useState<FieldProblems>({})
  const [saving, setSaving] = useState(false)
  const formId = useId()

  const changed = edit.tint.toUpperCase() !== fish.tint || edit.minSize !== fish.minSize || edit.maxSize !== fish.maxSize

  async function save(event: FormEvent) {
    event.preventDefault()
    if (readOnly) return
    const found = problemsWith(edit)
    setProblems(found)
    if (Object.keys(found).length > 0) return

    setSaving(true)
    try {
      onSaved(await editFish(token, fish.id, edit))
    } catch (failure) {
      if (failure instanceof EditRefused) setProblems(failure.problems)
      else onFailed(failure)
    } finally {
      setSaving(false)
    }
  }

  /** Ids that tie each input to its label and to its problems, which screen readers then read as its description. */
  const inputId = (field: keyof FishEdit) => `${formId}-${field}`
  const problemsId = (field: keyof FishEdit) => `${formId}-${field}-problems`
  const problemProps = (field: keyof FishEdit) => ({
    'aria-invalid': Boolean(problems[field]),
    'aria-describedby': problems[field] ? problemsId(field) : undefined,
  })
  const problemList = (field: keyof FishEdit) =>
    problems[field] && (
      <span id={problemsId(field)} className="problems">
        {problems[field].map(p => <span key={p} className="error">{p}</span>)}
      </span>
    )

  /** While a size box is empty or half typed it holds NaN; the preview keeps the saved size until it is a number. */
  const previewSize = (field: 'minSize' | 'maxSize') => (Number.isNaN(edit[field]) ? fish[field] : edit[field])

  const sizeInput = (field: 'minSize' | 'maxSize', label: string) => (
    <div className="field">
      <label htmlFor={inputId(field)}>{label}</label>
      <input
        id={inputId(field)}
        type="number"
        step={0.05}
        min={FishSize.smallest}
        max={FishSize.largest}
        value={edit[field]}
        onChange={e => setEdit({ ...edit, [field]: e.target.valueAsNumber })}
        {...problemProps(field)}
      />
      {problemList(field)}
    </div>
  )

  return (
    <GroupBox as="form" className="fish" title={fish.name} note={`edited ${new Date(fish.updatedAt).toLocaleString()}`} onSubmit={save}>
      <FishPreview tint={edit.tint} minSize={previewSize('minSize')} maxSize={previewSize('maxSize')} />
      <fieldset className="fields" disabled={readOnly}>
        <div className="field">
          <label htmlFor={inputId('tint')}>Tint</label>
          <span className="tint">
            <input
              id={inputId('tint')}
              type="color"
              value={edit.tint.toLowerCase()}
              onChange={e => setEdit({ ...edit, tint: e.target.value })}
              {...problemProps('tint')}
            />
            <code>{edit.tint.toUpperCase()}</code>
            <button type="button" className="link" onClick={() => setEdit({ ...edit, tint: FishTint.none })}>
              no tint
            </button>
          </span>
          {problemList('tint')}
        </div>
        {sizeInput('minSize', 'Smallest size (× normal)')}
        {sizeInput('maxSize', 'Largest size (× normal)')}
      </fieldset>
      {readOnly
        ? <p className="read-only-note">Read only. Sign in as the admin to change this fish.</p>
        : <button type="submit" disabled={!changed || saving}>{saving ? 'Saving…' : 'Save'}</button>}
    </GroupBox>
  )
}
