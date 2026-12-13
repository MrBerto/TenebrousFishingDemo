/** The problems with one field, under it. Give the field `aria-describedby={id}` so screen readers read them too. */
export function ProblemList({ id, problems }: { id: string; problems: string[] | undefined }) {
  if (!problems) return null
  return (
    <span id={id} className="problems">
      {problems.map(p => <span key={p} className="error">{p}</span>)}
    </span>
  )
}
