import { saveChoice, savedChoice } from '../../savedChoice.ts'

/** How the fishing page lays out its fish: a card each, or one grid with the chosen fish's card beside it. */
export const fishViews = [
  { id: 'cards', name: 'Cards' },
  { id: 'grid', name: 'Grid' },
] as const

export type FishViewId = (typeof fishViews)[number]['id']

const fishViewKey = 'admin-fishing-view'
const fishViewIds = fishViews.map(view => view.id)

export function savedFishView(): FishViewId {
  return savedChoice(fishViewKey, fishViewIds, 'cards', 'fish view')
}

/** Remembers the view for the next visit. */
export function saveFishView(view: FishViewId) {
  saveChoice(fishViewKey, view, 'fish view')
}
