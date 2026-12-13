import { useEffect, useRef, useState } from 'react'
import { FishSize, FishTint, type BaseFish } from './fish.ts'

interface Props {
  baseFish: BaseFish
  tint: string
  minSize: number
  maxSize: number
}

/**
 * The base fish's picture in the chosen tint, at its smallest and largest size. Every picture is drawn on the same
 * scale (FishSize.largestOfAll fills the slot), so the sizes compare across fish as they do in the game.
 */
export function FishPreview({ baseFish, tint, minSize, maxSize }: Props) {
  const picture = useFishPicture(baseFish.id)
  const label = `Preview: ${baseFish.name} in ${tint.toUpperCase()}, ${minSize} to ${maxSize} times normal size`

  return (
    <div className="preview" role="img" aria-label={label}>
      {picture.state === 'missing' && <p className="preview-missing">No picture of the {baseFish.name} yet.</p>}
      {picture.state === 'loading' && <p className="preview-missing">Loading picture…</p>}
      {picture.state === 'ready' && (
        <>
          <SizedFish image={picture.image} tint={tint} size={minSize} />
          <SizedFish image={picture.image} tint={tint} size={maxSize} />
        </>
      )}
    </div>
  )
}

function SizedFish({ image, tint, size }: { image: HTMLImageElement; tint: string; size: number }) {
  return (
    <figure className="preview-fish">
      <figcaption>×{size}</figcaption>
      <div className="preview-slot">
        <TintedPicture image={image} tint={tint} widthPercent={(size / FishSize.largestOfAll) * 100} />
      </div>
    </figure>
  )
}

/**
 * Multiplies the tint into every pixel and leaves its alpha alone, as the game's shader multiplies the tint into the
 * texture: white keeps the picture as it is, and the transparent background stays transparent.
 */
function TintedPicture({ image, tint, widthPercent }: { image: HTMLImageElement; tint: string; widthPercent: number }) {
  const canvasRef = useRef<HTMLCanvasElement>(null)

  useEffect(() => {
    const canvas = canvasRef.current
    const context = canvas?.getContext('2d', { willReadFrequently: true })
    if (!canvas || !context) {
      console.error('The browser could not give a 2D canvas for the fish preview.')
      return
    }
    canvas.width = image.naturalWidth
    canvas.height = image.naturalHeight
    context.clearRect(0, 0, canvas.width, canvas.height)
    context.drawImage(image, 0, 0)

    const [red, green, blue] = tintChannels(tint)
    const pixels = context.getImageData(0, 0, canvas.width, canvas.height)
    const data = pixels.data
    for (let i = 0; i < data.length; i += 4) {
      data[i] = (data[i] * red) / 255
      data[i + 1] = (data[i + 1] * green) / 255
      data[i + 2] = (data[i + 2] * blue) / 255
    }
    context.putImageData(pixels, 0, 0)
  }, [image, tint])

  const clamped = Math.min(Math.max(widthPercent, 0), 100)
  return <canvas ref={canvasRef} style={{ width: `${clamped}%` }} aria-hidden="true" />
}

/** 0..255 per channel. A half-typed tint draws untinted until it is a whole #RRGGBB. */
function tintChannels(tint: string): [number, number, number] {
  const valid = /^#[0-9A-Fa-f]{6}$/.test(tint) ? tint : FishTint.none
  return [1, 3, 5].map(start => parseInt(valid.slice(start, start + 2), 16)) as [number, number, number]
}

type Picture =
  | { state: 'loading' }
  | { state: 'ready'; image: HTMLImageElement }
  | { state: 'missing' }

/** One download per picture for the whole page, however many fish share the base. */
const pictures = new Map<string, Promise<HTMLImageElement>>()

function loadPicture(baseId: string): Promise<HTMLImageElement> {
  let loading = pictures.get(baseId)
  if (!loading) {
    const url = `${import.meta.env.BASE_URL}fish/${encodeURIComponent(baseId)}.png`
    loading = new Promise((resolve, reject) => {
      const image = new Image()
      image.onload = () => resolve(image)
      image.onerror = () => reject(new Error(`Could not load the fish picture ${url}.`))
      image.src = url
    })
    pictures.set(baseId, loading)
  }
  return loading
}

function useFishPicture(baseId: string): Picture {
  const [picture, setPicture] = useState<{ baseId: string; picture: Picture }>({ baseId, picture: { state: 'loading' } })

  useEffect(() => {
    let current = true
    loadPicture(baseId)
      .then(image => current && setPicture({ baseId, picture: { state: 'ready', image } }))
      .catch(failure => {
        console.error(failure)
        if (current) setPicture({ baseId, picture: { state: 'missing' } })
      })
    return () => {
      current = false
    }
  }, [baseId])

  return picture.baseId === baseId ? picture.picture : { state: 'loading' }
}
