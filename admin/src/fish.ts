/** Mirrors src/FishingDemo.Contracts. The JSON sample in /contracts is the source of truth for both. */
export interface LakeFish {
  id: string
  name: string
  tint: string
  minSize: number
  maxSize: number
  updatedAt: string
}

export interface FishList {
  version: string
  fish: LakeFish[]
}

export interface FishEdit {
  tint: string
  minSize: number
  maxSize: number
}

/** Keyed by the JSON field, as FishEditRules and the API's validation problem both report them. */
export type FieldProblems = Partial<Record<keyof FishEdit, string[]>>

export const FishSize = { normal: 1, smallest: 0.25, largest: 4 } as const

/** Mirrors FishTint.cs: white leaves the fish's texture as it is. */
export const FishTint = { none: '#FFFFFF' } as const

/** The same rules as FishEditRules.cs, so most mistakes are caught before a round trip. The API still decides. */
export function problemsWith(edit: FishEdit): FieldProblems {
  const problems: FieldProblems = {}
  if (!/^#[0-9A-Fa-f]{6}$/.test(edit.tint)) problems.tint = ['Tint must be a colour written #RRGGBB.']

  const sizeProblem = `Size must be between ${FishSize.smallest} and ${FishSize.largest} times the normal size.`
  const outOfBounds = (size: number) => Number.isNaN(size) || size < FishSize.smallest || size > FishSize.largest
  if (outOfBounds(edit.minSize)) problems.minSize = [sizeProblem]
  if (outOfBounds(edit.maxSize)) problems.maxSize = [sizeProblem]
  if (!problems.minSize && !problems.maxSize && edit.minSize > edit.maxSize)
    problems.minSize = ['The smallest size cannot be larger than the largest size.']

  return problems
}
