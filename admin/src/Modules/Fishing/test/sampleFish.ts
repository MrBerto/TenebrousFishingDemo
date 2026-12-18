import contractSample from '../../../../../contracts/fish-list.sample.json'
import type { Fish, FishList } from '../fish.ts'

/** contracts/fish-list.sample.json, the JSON of GET /fish; typed here, so the build fails if fish.ts drifts from it. */
const typedContractSample: FishList = contractSample

/** A fresh copy of the contract sample: every default fish, one edited, and the custom Golden Carp. */
export function sampleFishList(): FishList {
  return structuredClone(typedContractSample)
}

/** One fish of the contract sample, by id. */
export function sampleFish(id: string): Fish {
  const found = sampleFishList().fish.find(f => f.id === id)
  if (!found) throw new Error(`The contract sample has no fish '${id}'.`)
  return found
}

/** A custom fish on `baseId`, as FishEditRulesTests.CustomOn builds one. */
export function customFishOn(baseId: string, changes: Partial<Fish> = {}): Fish {
  return {
    id: 'custom-0000abcd',
    name: 'Gold Chub',
    baseId,
    isCustom: true,
    categories: ['lakesAndRivers'],
    tint: '#FFFFFF',
    minSize: 1,
    maxSize: 1,
    updatedAt: '2026-12-12T18:05:00Z',
    ...changes,
  }
}
