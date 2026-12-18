/** The same cases as FishEditRulesTests.cs, so the site and the API refuse the same edits. */

import { describe, expect, it } from 'vitest'
import { customFishOn, sampleFish } from './test/sampleFish.ts'
import {
  categoriesFor,
  fishKind,
  normalizedName,
  problemsWith,
  problemsWithNew,
  type Fish,
  type FishEdit,
  type NewCustomFish,
} from './fish.ts'

const chub = sampleFish('fish1')
const carp = sampleFish('fish9')

function editOf(fish: Fish, changes: Partial<FishEdit> = {}): FishEdit {
  return { name: fish.name, tint: fish.tint, minSize: fish.minSize, maxSize: fish.maxSize, ...changes }
}

function newFish(changes: Partial<NewCustomFish>): NewCustomFish {
  return { baseId: 'fish1', name: 'New Fish', tint: '#FFFFFF', minSize: 1, maxSize: 1, ...changes }
}

const fieldsOf = (problems: object) => Object.keys(problems).sort()

describe('problemsWith', () => {
  it.each(['fish1', 'fish2', 'fish3', 'fish8', 'fish9'] as const)('accepts every default fish of the contract sample as it stands (%s)', id => {
    const fish = sampleFish(id)
    expect(problemsWith(editOf(fish), fish)).toEqual({})
  })

  it.each(['#FF8800', '#ff8800', '#000000'])('accepts the six-digit hex tint %s', tint => {
    expect(problemsWith(editOf(chub, { tint }), chub)).toEqual({})
  })

  it.each(['', 'FF8800', '#FF880', '#FF88000', '#GG8800', 'red'])('refuses "%s" as a tint', tint => {
    expect(problemsWith(editOf(chub, { tint }), chub)).toEqual({ tint: ['Tint must be a colour written #RRGGBB.'] })
  })

  it.each([
    [0.5, 0.5],
    [1.5, 1.5],
    [0.75, 1.25],
  ])('lets a small fish be half to one and a half times normal (%s to %s)', (minSize, maxSize) => {
    expect(problemsWith(editOf(chub, { minSize, maxSize }), chub)).toEqual({})
  })

  it.each([
    [0.5, 3],
    [2, 2.5],
  ])('lets a carp grow to three times normal (%s to %s)', (minSize, maxSize) => {
    expect(problemsWith(editOf(carp, { minSize, maxSize }), carp)).toEqual({})
  })

  it.each([
    ['fish1', 0.4, 1, 'minSize'],
    ['fish1', 1, 1.6, 'maxSize'],
    ['fish8', 1, 3, 'maxSize'],
    ['fish9', 1, 3.1, 'maxSize'],
    ['fish9', 0.25, 1, 'minSize'],
    ['fish1', Number.NaN, 1, 'minSize'],
    ['fish1', 1, Number.POSITIVE_INFINITY, 'maxSize'],
  ] as const)('refuses sizes outside the base fish limits (%s, %s to %s)', (id, minSize, maxSize, field) => {
    const fish = sampleFish(id)
    expect(fieldsOf(problemsWith(editOf(fish, { minSize, maxSize }), fish))).toEqual([field])
  })

  it('names the fish and its limits in the size problem', () => {
    expect(problemsWith(editOf(chub, { maxSize: 2 }), chub).maxSize).toEqual([
      "A Chub's size must be between 0.5 and 1.5 times the normal size.",
    ])
  })

  it('refuses a smallest size larger than the largest', () => {
    expect(problemsWith(editOf(chub, { minSize: 1.4, maxSize: 1 }), chub)).toEqual({
      minSize: ['The smallest size cannot be larger than the largest size.'],
    })
  })

  it('keeps a default fish on its species name', () => {
    expect(problemsWith(editOf(chub, { name: 'Gold Chub' }), chub)).toEqual({
      name: ['A default fish keeps its species name.'],
    })
  })

  it('lets a default fish send its own name with spaces around it', () => {
    expect(problemsWith(editOf(chub, { name: '  Chub ' }), chub)).toEqual({})
  })

  it('lets a custom fish be renamed', () => {
    const fish = customFishOn('fish1')
    expect(problemsWith(editOf(fish, { name: '  Silver Chub  ' }), fish)).toEqual({})
  })

  it.each(['', '   ', 'A name that is far too long for any fish to carry'])(
    'refuses "%s" as a custom fish name: it needs one of at most forty characters',
    name => {
      const fish = customFishOn('fish1')
      expect(fieldsOf(problemsWith(editOf(fish, { name }), fish))).toEqual(['name'])
    },
  )

  it('accepts a name of exactly forty characters', () => {
    const fish = customFishOn('fish1')
    expect(problemsWith(editOf(fish, { name: 'x'.repeat(40) }), fish)).toEqual({})
  })

  it('refuses any edit to a fish on an unknown base', () => {
    const fish = customFishOn('fish4')
    expect(problemsWith(editOf(fish), fish)).toEqual({ baseId: ["There is no base fish 'fish4'."] })
  })
})

describe('problemsWithNew', () => {
  it('accepts a new custom fish within its base limits', () => {
    expect(problemsWithNew(newFish({ baseId: 'fish9', name: 'Giant Carp', tint: '#C08040', minSize: 2, maxSize: 3 })))
      .toEqual({})
  })

  it('does not let a new custom fish borrow the carp limits', () => {
    expect(fieldsOf(problemsWithNew(newFish({ baseId: 'fish1', name: 'Giant Chub', minSize: 2, maxSize: 3 }))))
      .toEqual(['maxSize', 'minSize'])
  })

  it('needs a known base fish', () => {
    expect(problemsWithNew(newFish({ baseId: 'fish4', name: 'Mystery' }))).toEqual({
      baseId: ["There is no base fish 'fish4'."],
    })
  })

  it('needs a name', () => {
    expect(problemsWithNew(newFish({ name: ' ' }))).toEqual({ name: ['A fish needs a name.'] })
  })
})

describe('normalizedName', () => {
  it('drops the spaces around a name and keeps those inside', () => {
    expect(normalizedName('  Silver   Chub \t')).toBe('Silver   Chub')
  })
})

describe('fishKind', () => {
  it('calls a default fish Default', () => {
    expect(fishKind(chub)).toBe('Default')
  })

  it('names the base fish of a custom fish', () => {
    expect(fishKind(customFishOn('fish9'))).toBe('Custom Common Carp')
  })

  it('falls back to the base id of a custom fish on an unknown base', () => {
    expect(fishKind(customFishOn('fish4'))).toBe('Custom fish4')
  })
})

describe('categoriesFor', () => {
  it('puts a freshwater fish in lakes and rivers only', () => {
    expect(categoriesFor('freshwater')).toEqual(['lakesAndRivers'])
  })

  it('puts a saltwater fish in the sea only', () => {
    expect(categoriesFor('saltwater')).toEqual(['sea'])
  })

  it('puts an anadromous fish in both', () => {
    expect(categoriesFor('anadromous')).toEqual(['lakesAndRivers', 'sea'])
  })
})
