import { act } from '@testing-library/react'

/**
 * jsdom's matchMedia never matches and never changes. This one answers `(max-width: …px)` and `(min-width: …px)`
 * against a screen width the test sets, and sends `change` to every list whose answer a resize flips, as a browser does.
 */
const wideScreenWidth = 1280

let screenWidth = wideScreenWidth
const openMediaLists = new Set<FakeMediaQueryList>()

function matches(query: string): boolean {
  const widthLimit = /^\((max|min)-width:\s*(\d+)px\)$/.exec(query.trim())
  if (!widthLimit) throw new Error(`The fake screen does not understand the media query "${query}".`)
  const limit = Number(widthLimit[2])
  return widthLimit[1] === 'max' ? screenWidth <= limit : screenWidth >= limit
}

class FakeMediaQueryList extends EventTarget implements MediaQueryList {
  readonly media: string
  onchange: ((this: MediaQueryList, event: MediaQueryListEvent) => unknown) | null = null

  constructor(media: string) {
    super()
    this.media = media
  }

  get matches(): boolean {
    return matches(this.media)
  }

  /** Deprecated in browsers, and the site listens with addEventListener, so a call means new code to fake. */
  addListener(): never {
    throw new Error('The fake screen does not support the deprecated addListener; use addEventListener.')
  }

  /** As addListener. */
  removeListener(): never {
    throw new Error('The fake screen does not support the deprecated removeListener; use removeEventListener.')
  }
}

export function installFakeScreen() {
  window.matchMedia = (query: string) => {
    const mediaList = new FakeMediaQueryList(query)
    openMediaLists.add(mediaList)
    return mediaList
  }
}

/** Resizes the fake screen, sending `change` to every media list whose answer changes. */
export function setScreenWidth(width: number) {
  const matchedBefore = new Map([...openMediaLists].map(mediaList => [mediaList, mediaList.matches]))
  screenWidth = width
  act(() => {
    for (const [mediaList, matched] of matchedBefore)
      if (mediaList.matches !== matched) mediaList.dispatchEvent(new Event('change'))
  })
}

/** A phone's width: below the site's narrow-screen breakpoint. */
export const phoneWidth = 390

export function resetScreenWidth() {
  screenWidth = wideScreenWidth
  openMediaLists.clear()
}
