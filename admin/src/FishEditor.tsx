import { useState, type FormEvent } from 'react'
import { EditRefused, editFish } from './api.ts'
import { FishPreview } from './FishPreview.tsx'
import { FishSize, problemsWith, type FieldProblems, type FishEdit, type LakeFish } from './fish.ts'

interface Props {
  token: string
  fish: LakeFish
  onSaved: (fish: LakeFish) => void
  onFailed: (failure: unknown) => void
}

export function FishEditor({ token, fish, onSaved, onFailed }: Props) {
  const [edit, setEdit] = useState<FishEdit>({ tint: fish.tint, minSize: fish.minSize, maxSize: fish.maxSize })
  const [problems, setProblems] = useState<FieldProblems>({})
  const [saving, setSaving] = useState(false)

  const changed = edit.tint.toUpperCase() !== fish.tint || edit.minSize !== fish.minSize || edit.maxSize !== fish.maxSize

  async function save(event: FormEvent) {
    event.preventDefault()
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

  const sizeInput = (field: 'minSize' | 'maxSize', label: string) => (
    <label>
      {label}
      <input
        type="number"
        step={0.05}
        min={FishSize.smallest}
        max={FishSize.largest}
        value={edit[field]}
        onChange={e => setEdit({ ...edit, [field]: e.target.valueAsNumber })}
        aria-invalid={Boolean(problems[field])}
      />
      {problems[field]?.map(p => <span key={p} className="error">{p}</span>)}
    </label>
  )

  return (
    <form className="card fish" onSubmit={save}>
      <header>
        <h3>{fish.name}</h3>
        <small>edited {new Date(fish.updatedAt).toLocaleString()}</small>
      </header>
      <FishPreview tint={edit.tint} minSize={edit.minSize} maxSize={edit.maxSize} />
      <div className="fields">
        <label>
          Tint
          <span className="tint">
            <input type="color" value={edit.tint.toLowerCase()} onChange={e => setEdit({ ...edit, tint: e.target.value })} />
            <code>{edit.tint.toUpperCase()}</code>
            <button type="button" className="link" onClick={() => setEdit({ ...edit, tint: '#FFFFFF' })}>
              no tint
            </button>
          </span>
          {problems.tint?.map(p => <span key={p} className="error">{p}</span>)}
        </label>
        {sizeInput('minSize', 'Smallest size (× normal)')}
        {sizeInput('maxSize', 'Largest size (× normal)')}
      </div>
      <button type="submit" disabled={!changed || saving}>{saving ? 'Saving…' : 'Save'}</button>
    </form>
  )
}
