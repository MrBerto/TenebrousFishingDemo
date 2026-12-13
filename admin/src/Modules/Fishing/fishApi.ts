import { get, post, put, remove } from '../../http.ts'
import { fishFormFields, type FishEdit, type FishList, type Fish, type NewCustomFish } from './fish.ts'

/** The fishing module's admin endpoints. How a request is sent and how its failures become errors is in http.ts. */

export function loadFish(token: string): Promise<FishList> {
  return get<FishList>('/admin/fish', token)
}

export function addCustomFish(token: string, newFish: NewCustomFish): Promise<Fish> {
  return post<Fish>('/admin/fish', token, newFish, fishFormFields)
}

export function editFish(token: string, id: string, edit: FishEdit): Promise<Fish> {
  return put<Fish>(fishPath(id), token, edit, fishFormFields)
}

/** Only a custom fish can be deleted; the API answers 409 for a default one. */
export function deleteCustomFish(token: string, id: string): Promise<void> {
  return remove(fishPath(id), token)
}

function fishPath(id: string): string {
  return `/admin/fish/${encodeURIComponent(id)}`
}
