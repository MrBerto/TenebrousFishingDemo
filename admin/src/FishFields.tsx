import type { ReactNode } from 'react'
import { FishEditLimits, FishTint, type BaseFish, type FieldProblems, type FishEdit } from './fish.ts'

interface Props {
  /** Unique per form, from useId: ties each input to its label and its problems. */
  formId: string
  edit: FishEdit
  onChange: (edit: FishEdit) => void
  problems: FieldProblems
  baseFish: BaseFish
  /** False for a default fish, which keeps its species name. */
  nameEditable: boolean
  /** Fields that come before these, such as the base fish picker of a new fish. */
  children?: ReactNode
}

/** The name, tint and size fields shared by a fish's editor and the new custom fish form. */
export function FishFields({ formId, edit, onChange, problems, baseFish, nameEditable, children }: Props) {
  /** Ids that tie each input to its label and to its problems, which screen readers then read as its description. */
  const inputId = (field: keyof FishEdit) => `${formId}-${field}`
  const problemProps = (field: keyof FishEdit) => ({
    'aria-invalid': Boolean(problems[field]),
    'aria-describedby': problems[field] ? `${formId}-${field}-problems` : undefined,
  })

  const sizeInput = (field: 'minSize' | 'maxSize', label: string) => (
    <div className="field">
      <label htmlFor={inputId(field)}>{label}</label>
      <input
        id={inputId(field)}
        type="number"
        step={0.05}
        min={baseFish.smallestSize}
        max={baseFish.largestSize}
        value={edit[field]}
        onChange={e => onChange({ ...edit, [field]: e.target.valueAsNumber })}
        {...problemProps(field)}
      />
      <ProblemList id={`${formId}-${field}-problems`} problems={problems[field]} />
    </div>
  )

  return (
    <>
      {children}
      {nameEditable && (
        <div className="field">
          <label htmlFor={inputId('name')}>Name</label>
          <input
            id={inputId('name')}
            value={edit.name}
            maxLength={FishEditLimits.longestName}
            onChange={e => onChange({ ...edit, name: e.target.value })}
            {...problemProps('name')}
          />
          <ProblemList id={`${formId}-name-problems`} problems={problems.name} />
        </div>
      )}
      <div className="field">
        <label htmlFor={inputId('tint')}>Tint</label>
        <span className="tint">
          <input
            id={inputId('tint')}
            type="color"
            value={edit.tint.toLowerCase()}
            onChange={e => onChange({ ...edit, tint: e.target.value })}
            {...problemProps('tint')}
          />
          <code>{edit.tint.toUpperCase()}</code>
          <button type="button" className="link" onClick={() => onChange({ ...edit, tint: FishTint.none })}>
            no tint
          </button>
        </span>
        <ProblemList id={`${formId}-tint-problems`} problems={problems.tint} />
      </div>
      <p className="size-limits">
        A {baseFish.name} may be {baseFish.smallestSize} to {baseFish.largestSize} times its normal size.
      </p>
      {sizeInput('minSize', 'Smallest size (× normal)')}
      {sizeInput('maxSize', 'Largest size (× normal)')}
    </>
  )
}

export function ProblemList({ id, problems }: { id: string; problems: string[] | undefined }) {
  if (!problems) return null
  return (
    <span id={id} className="problems">
      {problems.map(p => <span key={p} className="error">{p}</span>)}
    </span>
  )
}
