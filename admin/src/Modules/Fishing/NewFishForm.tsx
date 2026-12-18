import { useEffect, useId, useState, type FormEvent } from 'react'
import { addCustomFish } from './fishApi.ts'
import { EditRefused } from '../../http.ts'
import { ProblemList } from '../../CustomControls/ProblemList.tsx'
import { FishFields } from './FishFields.tsx'
import { FishPreview } from './FishPreview.tsx'
import { GroupBox } from '../../CustomControls/GroupBox.tsx'
import {
  FishEditLimits,
  FishSize,
  FishTint,
  findBaseFish,
  normalizedName,
  problemsWithNew,
  type BaseFish,
  type FieldProblems,
  type Fish,
  type NewCustomFish,
} from './fish.ts'

interface Props {
  token: string
  /** The base fish a custom fish may be built on: those of the category the site shows. */
  bases: readonly BaseFish[]
  customCount: number
  onAdded: (fish: Fish) => void
  onFailed: (failure: unknown) => void
  /** Shows Close in the card's corner, for a form opened from the grid. */
  onClose?: () => void
  /** Told whether a fish was started but not added, each time that changes, and false when the form closes. */
  onUnsavedChange?: (unsaved: boolean) => void
}

function blankFish(baseId: string): NewCustomFish {
  return { baseId, name: '', tint: FishTint.none, minSize: FishSize.normal, maxSize: FishSize.normal }
}

/** An editor's form for a custom fish: a base fish's model with its own name, sizes within the base's limits, and tint. */
export function NewFishForm({ token, bases, customCount, onAdded, onFailed, onClose, onUnsavedChange }: Props) {
  const [fish, setFish] = useState<NewCustomFish>(() => blankFish(bases[0]?.id ?? ''))
  const [problems, setProblems] = useState<FieldProblems>({})
  const [adding, setAdding] = useState(false)
  const formId = useId()
  const baseFish = findBaseFish(fish.baseId)
  const full = customCount >= FishEditLimits.mostCustomFish
  const started =
    normalizedName(fish.name) !== '' ||
    fish.tint.toUpperCase() !== FishTint.none ||
    fish.minSize !== FishSize.normal ||
    fish.maxSize !== FishSize.normal

  useEffect(() => {
    onUnsavedChange?.(started)
    return () => onUnsavedChange?.(false)
  }, [started, onUnsavedChange])

  async function add(event: FormEvent) {
    event.preventDefault()
    const found = problemsWithNew(fish)
    setProblems(found)
    if (Object.keys(found).length > 0) return

    setAdding(true)
    try {
      onAdded(await addCustomFish(token, fish))
      setFish(blankFish(fish.baseId))
    } catch (failure) {
      if (failure instanceof EditRefused) setProblems(failure.problems)
      else onFailed(failure)
    } finally {
      setAdding(false)
    }
  }

  const previewSize = (field: 'minSize' | 'maxSize') => (Number.isNaN(fish[field]) ? FishSize.normal : fish[field])

  return (
    <GroupBox
      as="form"
      className="fish new-fish"
      title="Add a custom fish"
      note="based on a default fish"
      onClose={onClose}
      onSubmit={add}
    >
      {baseFish && (
        <FishPreview baseFish={baseFish} tint={fish.tint} minSize={previewSize('minSize')} maxSize={previewSize('maxSize')} />
      )}
      <fieldset className="fields" disabled={full}>
        {baseFish && (
          <FishFields
            formId={formId}
            edit={fish}
            onChange={edit => setFish({ ...fish, ...edit })}
            problems={problems}
            baseFish={baseFish}
            nameEditable
          >
            <div className="field">
              <label htmlFor={`${formId}-baseId`}>Based on</label>
              <select
                id={`${formId}-baseId`}
                value={fish.baseId}
                onChange={e => setFish({ ...fish, baseId: e.target.value })}
                aria-invalid={Boolean(problems.baseId)}
                aria-describedby={problems.baseId ? `${formId}-baseId-problems` : undefined}
              >
                {bases.map(b => <option key={b.id} value={b.id}>{b.name}</option>)}
              </select>
              <ProblemList id={`${formId}-baseId-problems`} problems={problems.baseId} />
            </div>
          </FishFields>
        )}
      </fieldset>
      {full ? (
        <p className="read-only-note">
          There are already {FishEditLimits.mostCustomFish} custom fish. Delete one before adding another.
        </p>
      ) : (
        <button type="submit" disabled={adding}>{adding ? 'Adding…' : 'Add fish'}</button>
      )}
    </GroupBox>
  )
}
