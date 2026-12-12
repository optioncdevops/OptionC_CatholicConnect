import { cn } from '@app/utilities/cn'

export interface ScriptureVerse {
  number: number
  text: string
}

export interface ScripturePassageProps {
  id?: string
  verses: readonly ScriptureVerse[]
  /** The text size, smallest first; the reader steps through them with A- and A+. */
  size?: 'sm' | 'md' | 'lg' | 'xl'
}

const SIZE = { sm: 'text-base', md: 'text-[1.125rem]', lg: 'text-[1.375rem]', xl: 'text-[1.625rem]' }

/** A passage of scripture as one paragraph in serif type, each verse started by a small violet number. */
export function ScripturePassage({ id, verses, size = 'md' }: ScripturePassageProps) {
  return (
    <p id={id} className={cn('my-3 font-heading leading-[1.8] text-fg', SIZE[size])}>
      {verses.map((verse) => (
        <span key={verse.number}>
          <sup className="mr-0.5 font-sans text-[0.6875rem] font-bold text-primary-700 dark:text-primary-300">{verse.number}</sup>
          {verse.text}{' '}
        </span>
      ))}
    </p>
  )
}
