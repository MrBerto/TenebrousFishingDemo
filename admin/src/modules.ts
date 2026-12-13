import type { ComponentType } from 'react'
import type { Session } from './Login/session.ts'
import { FishingModule } from './Modules/Fishing/FishingModule.tsx'

/** What the site gives every module's page. */
export interface ModuleProps {
  session: Session
  /** Shows the failure in the page's banner, and signs the user out when their session has ended. */
  onFailed: (failure: unknown) => void
  /** Clears the banner once something has worked again. */
  onSucceeded: () => void
}

/**
 * One part of Tenebrous Lands that the site manages. A new module is a folder under Modules/ with its page, its types
 * and its endpoints, and an entry in `modules`; the site gives it a tab, the sign-in and the error banner.
 */
export interface AdminModule {
  /** In the address, as #<id>, so a module can be linked to. */
  id: string
  name: string
  /** One line under the name: what an admin does here. */
  summary: string
  Page: ComponentType<ModuleProps>
}

/** In tab order. The first is the one a visitor lands on. */
export const modules: readonly [AdminModule, ...AdminModule[]] = [
  {
    id: 'fishing',
    name: 'Fishing',
    summary: 'Change a lake fish or add a custom one, then tap Refresh in the game.',
    Page: FishingModule,
  },
]

export function moduleFromAddress(): AdminModule {
  const id = window.location.hash.replace(/^#/, '')
  return modules.find(m => m.id === id) ?? modules[0]
}
