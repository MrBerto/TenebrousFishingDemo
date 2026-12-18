/**
 * Mirrors the Fishing folder of src/TenebrousLands.Management.Contracts. The JSON sample in /contracts is the source of
 * truth for the shapes; the base fish catalog and the edit rules are owned by BaseFishCatalog.cs and FishEditRules.cs,
 * so change both together.
 */
export interface Fish {
  id: string
  name: string
  baseId: string
  isCustom: boolean
  categories: string[]
  tint: string
  minSize: number
  maxSize: number
  updatedAt: string
}

export interface FishList {
  version: string
  fish: Fish[]
}

/** The body of PUT /admin/fish/{id}. A default fish sends its own name unchanged. */
export interface FishEdit {
  name: string
  tint: string
  minSize: number
  maxSize: number
}

/** The body of POST /admin/fish. */
export interface NewCustomFish extends FishEdit {
  baseId: string
}

/** Keyed by the JSON field, as FishEditRules and the API's validation problem both report them. */
export type FieldProblems = Partial<Record<keyof NewCustomFish, string[]>>

/** The fields the fish forms show problems beside; a problem on any other field goes to the page's banner. */
export const fishFormFields: readonly (keyof NewCustomFish)[] = ['baseId', 'name', 'tint', 'minSize', 'maxSize']

/** Mirrors FishCategory.cs. The site shows lakesAndRivers only, as the lake scene does. */
export const FishCategory = { lakesAndRivers: 'lakesAndRivers', sea: 'sea' } as const

/** Mirrors FishWater.cs. */
export type FishWater = 'freshwater' | 'saltwater' | 'anadromous'

/** Mirrors FishCategory.For in FishCategory.cs. */
export function categoriesFor(water: FishWater): string[] {
  const categories: string[] = []
  if (water !== 'saltwater') categories.push(FishCategory.lakesAndRivers)
  if (water !== 'freshwater') categories.push(FishCategory.sea)
  return categories
}

/** Mirrors BaseFish.cs. The site's picture of it is public/fish/<id>.png. */
export interface BaseFish {
  id: string
  name: string
  water: FishWater
  smallestSize: number
  largestSize: number
}

/** Mirrors BaseFishCatalog.cs. */
export const baseFishCatalog: readonly BaseFish[] = [
  { id: 'fish1', name: 'Chub', water: 'freshwater', smallestSize: 0.5, largestSize: 1.5 },
  { id: 'fish2', name: 'Rainbow Trout', water: 'freshwater', smallestSize: 0.5, largestSize: 1.5 },
  { id: 'fish3', name: 'Sea Trout', water: 'anadromous', smallestSize: 0.5, largestSize: 1.5 },
  { id: 'fish8', name: 'Northern Pike', water: 'freshwater', smallestSize: 0.5, largestSize: 1.5 },
  { id: 'fish9', name: 'Common Carp', water: 'freshwater', smallestSize: 0.5, largestSize: 3 },
]

export function findBaseFish(id: string): BaseFish | undefined {
  return baseFishCatalog.find(baseFish => baseFish.id === id)
}

/** "Default", or "Custom" and the base fish's name, as the cards and the grid label a fish. */
export function fishKind(fish: Fish): string {
  return fish.isCustom ? `Custom ${findBaseFish(fish.baseId)?.name ?? fish.baseId}` : 'Default'
}

export const FishSize = {
  normal: 1,
  /** The largest size any fish may have; the previews share this one scale, so a big carp looks big next to a chub. */
  largestOfAll: Math.max(...baseFishCatalog.map(baseFish => baseFish.largestSize)),
} as const

/** Mirrors FishTint.cs: white leaves the fish's texture as it is. */
export const FishTint = { none: '#FFFFFF' } as const

/** Mirrors the constants in FishEditRules.cs. */
export const FishEditLimits = { longestName: 40, mostCustomFish: 30 } as const

/** Mirrors FishEditRules.NormalizedName. */
export function normalizedName(name: string): string {
  return name.trim()
}

/** The same rules as FishEditRules.Problems(edit, current), so most mistakes are caught before a round trip. */
export function problemsWith(edit: FishEdit, current: Fish): FieldProblems {
  const baseFish = findBaseFish(current.baseId)
  if (!baseFish) return unknownBase(current.baseId)

  const problems = editProblems(edit, baseFish)
  if (!current.isCustom && !problems.name && normalizedName(edit.name) !== current.name)
    problems.name = ['A default fish keeps its species name.']
  return problems
}

/** The same rules as FishEditRules.Problems(newFish). */
export function problemsWithNew(newFish: NewCustomFish): FieldProblems {
  const baseFish = findBaseFish(newFish.baseId)
  return baseFish ? editProblems(newFish, baseFish) : unknownBase(newFish.baseId)
}

function editProblems(edit: FishEdit, baseFish: BaseFish): FieldProblems {
  const problems: FieldProblems = {}

  const name = normalizedName(edit.name)
  if (name.length === 0) problems.name = ['A fish needs a name.']
  else if (name.length > FishEditLimits.longestName)
    problems.name = [`A name can be at most ${FishEditLimits.longestName} characters.`]

  if (!/^#[0-9A-Fa-f]{6}$/.test(edit.tint)) problems.tint = ['Tint must be a colour written #RRGGBB.']

  const sizeProblem =
    `A ${baseFish.name}'s size must be between ${baseFish.smallestSize} and ${baseFish.largestSize} times the normal size.`
  const outOfBounds = (size: number) =>
    Number.isNaN(size) || size < baseFish.smallestSize || size > baseFish.largestSize
  if (outOfBounds(edit.minSize)) problems.minSize = [sizeProblem]
  if (outOfBounds(edit.maxSize)) problems.maxSize = [sizeProblem]
  if (!problems.minSize && !problems.maxSize && edit.minSize > edit.maxSize)
    problems.minSize = ['The smallest size cannot be larger than the largest size.']

  return problems
}

function unknownBase(baseId: string): FieldProblems {
  return { baseId: [`There is no base fish '${baseId}'.`] }
}
