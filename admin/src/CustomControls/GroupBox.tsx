import type { ComponentPropsWithoutRef, ReactNode } from 'react'
import './GroupBox.css'

type Props = Omit<ComponentPropsWithoutRef<'form'>, 'title'> & {
  /** A form for a box of fields that are saved together; a section otherwise. */
  as?: 'section' | 'form'
  /** The box's heading. */
  title: ReactNode
  /** Small text on the heading's right, such as when the fish was last edited. */
  note?: ReactNode
  children: ReactNode
}

/**
 * A titled box for a group of controls. The theme decides how it looks: a plain card in the Teal theme, a knotwork
 * frame (Theme/medieval/frame.png) with an ornament on the top and bottom bands in the Medieval theme.
 */
export function GroupBox({ title, note, children, as = 'section', className, ...rest }: Props) {
  const content = (
    <>
      <span className="group-box-ornament group-box-ornament-top" aria-hidden="true" />
      <span className="group-box-ornament group-box-ornament-bottom" aria-hidden="true" />
      <header className="group-box-header">
        <h2>{title}</h2>
        {note && <small>{note}</small>}
      </header>
      {children}
    </>
  )
  const classes = className ? `group-box ${className}` : 'group-box'
  return as === 'form'
    ? <form className={classes} {...rest}>{content}</form>
    : <section className={classes} {...(rest as ComponentPropsWithoutRef<'section'>)}>{content}</section>
}
