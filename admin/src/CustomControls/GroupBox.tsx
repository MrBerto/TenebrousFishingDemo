import type { ComponentPropsWithoutRef, ReactNode } from 'react'
import './GroupBox.css'

type Props = Omit<ComponentPropsWithoutRef<'form'>, 'title'> & {
  /** A form for a box of fields that are saved together; a section otherwise. */
  as?: 'section' | 'form'
  title: ReactNode
  /** The heading's id, for an element named by it, such as a dialog's aria-labelledby. */
  titleId?: string
  /** Small text on the heading's right, such as when the fish was last edited. */
  note?: ReactNode
  /** Shows a Close button in the top right corner, for a box that can be put away. */
  onClose?: () => void
  children: ReactNode
}

/**
 * A titled box for a group of controls. The theme decides how it looks: a plain card in the Teal theme, a knotwork
 * frame (Theme/medieval/frame.png) with an ornament on the top and bottom bands in the Medieval theme. Close comes
 * after the heading in the page's order, so a screen reader reads the title first; its position puts it in the corner.
 */
export function GroupBox({ title, titleId, note, onClose, children, as = 'section', className, ...rest }: Props) {
  const content = (
    <>
      <span className="group-box-ornament group-box-ornament-top" aria-hidden="true" />
      <span className="group-box-ornament group-box-ornament-bottom" aria-hidden="true" />
      <header className="group-box-header">
        <h2 id={titleId}>{title}</h2>
        {note && <small>{note}</small>}
      </header>
      {onClose && (
        <button type="button" className="link group-box-close" onClick={onClose}>
          Close
        </button>
      )}
      {children}
    </>
  )
  const classes = ['group-box', onClose && 'group-box-closable', className].filter(Boolean).join(' ')
  return as === 'form'
    ? <form className={classes} {...rest}>{content}</form>
    : <section className={classes} {...(rest as ComponentPropsWithoutRef<'section'>)}>{content}</section>
}
