import type { ReactNode } from 'react'

export interface PageGreetingProps {
  /** The small line above the greeting (today's date). */
  eyebrow?: string
  /** The page title and greeting (`Good to see you, Nelson`); the page's one `h1`. */
  title: string
  /** Lines under the title (the parish name and a welcome sentence). */
  children?: ReactNode
  /** Id of the `h1`. */
  titleId?: string
}

/** The opening of a portal page, set straight on the page background (no panel, no border): a small eyebrow, a warm headline and the lines under it. */
export function PageGreeting({ eyebrow, title, children, titleId }: PageGreetingProps) {
  return (
    <header className="flex min-w-0 flex-col gap-0.5">
      {eyebrow ? <p className="text-sm font-semibold tracking-wide text-primary-700 uppercase dark:text-primary-300">{eyebrow}</p> : null}
      <h1 id={titleId} className="font-sans text-2xl leading-tight font-bold! tracking-tight text-fg sm:text-3xl">{title}</h1>
      {children}
    </header>
  )
}
